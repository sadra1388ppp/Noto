using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using SimpleReminders.Data;
using SimpleReminders.Services;
using SimpleReminders.Models;
using SimpleReminders.Localization;

namespace SimpleReminders;

public partial class MainWindow : Window
{
    private readonly ReminderStorage _storage = new();
    private readonly ICollectionView _reminderView;
    private const string DefaultThemeId = "warm-sand";
    private const string DefaultCalendarSystemId = "gregorian";
    private const string DefaultLanguageId = "en";
    private string _selectedThemeId = DefaultThemeId;
    private string _selectedCalendarSystemId = DefaultCalendarSystemId;
    private string _selectedLanguageId = DefaultLanguageId;
    private string _selectedNotificationSoundId = "aurora";
    private string _selectedAlarmSoundId = "grand";
    private static readonly string[] NotificationSoundIds = ["aurora", "pulse", "digital", "bloom", "orbit", "signal"];
    private static readonly string[] AlarmSoundIds = ["grand", "classic", "serene", "crescendo", "celeste", "deep"];
    private readonly AlarmSoundLibrary _alarmSoundLibrary = new();
    private static readonly PersianCalendar PersianCalendarInstance = new();
    private static readonly string[] PersianMonthNames =
    [
        "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور",
        "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند"
    ];
    private static readonly string[] PersianWeekdayHeaders = ["ش", "ی", "د", "س", "چ", "پ", "ج"];
    private static readonly string[] EnglishPersianMonthNames =
    [
        "Farvardin", "Ordibehesht", "Khordad", "Tir", "Mordad", "Shahrivar",
        "Mehr", "Aban", "Azar", "Dey", "Bahman", "Esfand"
    ];
    private static readonly string[] PersianGregorianMonthNames =
    [
        "ژانویه", "فوریه", "مارس", "آوریل", "مه", "ژوئن",
        "ژوئیه", "اوت", "سپتامبر", "اکتبر", "نوامبر", "دسامبر"
    ];
    private static readonly string[] EnglishWeekdayHeaders = ["SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT"];
    private static readonly string[] PersianWeekdayHeadersSundayFirst = ["ی", "د", "س", "چ", "پ", "ج", "ش"];
    private static readonly string[] EnglishWeekdayNames =
    [
        "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"
    ];
    private static readonly string[] PersianWeekdayNames =
    [
        "یکشنبه", "دوشنبه", "سه‌شنبه", "چهارشنبه", "پنجشنبه", "جمعه", "شنبه"
    ];

    public ObservableCollection<Reminder> Reminders { get; } = [];
    public ObservableCollection<ReminderList> CustomLists { get; } = [];
    public ObservableCollection<Reminder> CalendarDayReminders { get; } = [];
    private Guid? _selectedListId;
    private Reminder? _pendingCompletionReminder;
    private DateTime _calendarMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateTime _selectedCalendarDate = DateTime.Today;
    private DateTime _dueDatePickerMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private readonly DispatcherTimer _notificationTimer = new()
    {
        Interval = TimeSpan.FromSeconds(1)
    };
    private readonly HashSet<Guid> _ringingAlarmIds = [];
    private Window? _alarmWindow;
    private StackPanel? _alarmItemsPanel;
    private bool _closingAlarmWindowProgrammatically;
    private bool _isShuttingDown;

    private static readonly IReadOnlyDictionary<string, ThemePalette> ThemePalettes =
        new Dictionary<string, ThemePalette>(StringComparer.OrdinalIgnoreCase)
        {
            ["professional-light"] = new(
                "#356AE6", "#2856C4", "#EAF0FF",
                "#F4F6FA", "#FFFFFF", "#FAFBFD", "#F6F8FB",
                "#E0E5ED", "#CBD3DF", "#EEF1F6",
                "#141C2E", "#202A3C", "#344054", "#667085", "#8792A2", "#98A2B3"),

            ["graphite-dark"] = new(
                "#88A9F5", "#6F91E0", "#263653",
                "#0D1218", "#151C25", "#1B2531", "#111922",
                "#2A3746", "#3B4A5C", "#202C39",
                "#F4F7FB", "#E3EAF3", "#C6D0DD", "#A1AFBF", "#8494A6", "#718195"),

            ["rose-quartz"] = new(
                "#D46A98", "#BF527F", "#FBE5EE",
                "#FBF5F8", "#FFFFFF", "#FFF9FC", "#FCF2F6",
                "#EBD9E2", "#DEC6D2", "#F7EAF0",
                "#30212A", "#44313B", "#57414D", "#765F6A", "#947F89", "#A28E98"),

            ["midnight-indigo"] = new(
                "#A6A1FF", "#8982F0", "#343154",
                "#101020", "#19192C", "#202039", "#151528",
                "#343452", "#48486B", "#282844",
                "#F5F4FF", "#E6E4FA", "#CDCBEA", "#A9A7CB", "#8A88AC", "#777595"),

            ["warm-sand"] = new(
                "#B47B45", "#996438", "#F2E4D0",
                "#F5F0E8", "#FFFCF7", "#FBF6EE", "#F6F0E7",
                "#E7DCCB", "#D7C8B3", "#F0E7DA",
                "#2D261F", "#40372E", "#574B3F", "#756657", "#968675", "#A79786")
        };

    public MainWindow()
    {
        InitializeComponent();
        InitializeReminderTimePicker();
        DataObject.AddPastingHandler(ReminderLeadTimeInput, ReminderLeadTimeInput_Pasting);

        _reminderView = CollectionViewSource.GetDefaultView(Reminders);
        _reminderView.Filter = FilterReminder;

        LoadData();
        ApplyLanguage(_selectedLanguageId);
        _calendarMonth = GetCalendarMonthStart(DateTime.Today);
        ApplyTheme(_selectedThemeId);
        RefreshThemeCardSelection();
        RefreshCalendarCardSelection();
        UpdateCurrentCalendarLabel();
        RefreshLanguageCardSelection();
        UpdateCurrentLanguageLabel();

        ReminderList.ItemsSource = _reminderView;
        CustomListsList.ItemsSource = CustomLists;
        CalendarRemindersList.ItemsSource = CalendarDayReminders;

        ListsList.SelectedIndex = 0;
        ShowRemindersView();
        RefreshView();
        RefreshCalendar();
        RefreshDueDatePicker();

        _notificationTimer.Tick += NotificationTimer_Tick;
        _notificationTimer.Start();
        Closed += (_, _) =>
        {
            _isShuttingDown = true;
            _notificationTimer.Stop();
            _alarmSoundLibrary.Stop();
            _alarmSoundLibrary.Dispose();
            CloseAlarmWindowProgrammatically();
        };
    }
    private void LoadData()
    {
        var data = _storage.Load();
        var storedThemeId = data.ThemeId;
        var shouldUseNewDefault =
            string.IsNullOrWhiteSpace(storedThemeId) ||
            !ThemePalettes.ContainsKey(storedThemeId) ||
            string.Equals(storedThemeId, "professional-light", StringComparison.OrdinalIgnoreCase);

        _selectedThemeId = shouldUseNewDefault
            ? DefaultThemeId
            : storedThemeId!;

        var storedCalendarSystem = data.CalendarSystem;
        var shouldUseDefaultCalendar = !IsSupportedCalendarSystem(storedCalendarSystem);
        _selectedCalendarSystemId = shouldUseDefaultCalendar
            ? DefaultCalendarSystemId
            : storedCalendarSystem!;

        var storedLanguageId = data.LanguageId;
        var shouldUseDefaultLanguage = !IsSupportedLanguage(storedLanguageId);
        _selectedLanguageId = shouldUseDefaultLanguage
            ? DefaultLanguageId
            : storedLanguageId!;

        _selectedNotificationSoundId =
            NotificationSoundIds.Contains(data.NotificationSoundId, StringComparer.OrdinalIgnoreCase)
                ? data.NotificationSoundId!
                : NotificationSoundIds.Contains(data.AlarmSoundId, StringComparer.OrdinalIgnoreCase)
                    ? data.AlarmSoundId
                    : "aurora";

        _selectedAlarmSoundId = AlarmSoundIds.Contains(data.AlarmSoundId, StringComparer.OrdinalIgnoreCase)
            ? data.AlarmSoundId
            : "grand";

        foreach (var reminder in data.Reminders)
        {
            AddReminderToCollection(reminder);
        }

        foreach (var list in data.Lists)
        {
            CustomLists.Add(list);
        }

        if (shouldUseNewDefault || shouldUseDefaultCalendar || shouldUseDefaultLanguage ||
            !NotificationSoundIds.Contains(data.NotificationSoundId, StringComparer.OrdinalIgnoreCase) ||
            !AlarmSoundIds.Contains(data.AlarmSoundId, StringComparer.OrdinalIgnoreCase))
        {
            SaveAll();
        }
    }

    private void AddReminderToCollection(Reminder reminder)
    {
        reminder.PropertyChanged += Reminder_PropertyChanged;
        Reminders.Add(reminder);
    }

    private void Reminder_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        var refreshAlarmWindow = false;

        if (sender is Reminder changedReminder)
        {
            var scheduleChanged =
                e.PropertyName == nameof(Reminder.DueDate) ||
                e.PropertyName == nameof(Reminder.DueTime);

            var notificationSettingsChanged =
                scheduleChanged ||
                e.PropertyName == nameof(Reminder.NotificationMinutesBefore);

            if (notificationSettingsChanged && changedReminder.NotificationSentAt.HasValue)
            {
                changedReminder.NotificationSentAt = null;
            }

            if (scheduleChanged)
            {
                changedReminder.AlarmDismissed = false;
                refreshAlarmWindow = _ringingAlarmIds.Remove(changedReminder.Id);
            }
            else if (e.PropertyName == nameof(Reminder.IsCompleted))
            {
                if (changedReminder.IsCompleted)
                {
                    changedReminder.AlarmDismissed = true;
                    refreshAlarmWindow = _ringingAlarmIds.Remove(changedReminder.Id);
                }
                else
                {
                    changedReminder.AlarmDismissed = false;
                }
            }
            else if (e.PropertyName == nameof(Reminder.Title) &&
                     _ringingAlarmIds.Contains(changedReminder.Id))
            {
                refreshAlarmWindow = true;
            }
        }

        _storage.Save(Reminders, CustomLists, _selectedThemeId, _selectedCalendarSystemId, _selectedLanguageId,
            _selectedNotificationSoundId, _selectedAlarmSoundId);

        if (e.PropertyName == nameof(Reminder.IsCompleted) ||
            e.PropertyName == nameof(Reminder.DueDate) ||
            e.PropertyName == nameof(Reminder.DueTime))
        {
            _reminderView.Refresh();
            RefreshView();

            if (CalendarContentPanel.Visibility == Visibility.Visible)
            {
                RefreshCalendar();
            }
        }

        if (refreshAlarmWindow)
        {
            RefreshAlarmWindow();
        }
    }
    private bool FilterReminder(object item)
    {
        if (item is not Reminder reminder)
        {
            return false;
        }

        if (_selectedListId.HasValue &&
            reminder.ListId != _selectedListId.Value.ToString())
        {
            return false;
        }

        return true;
    }

    private void RefreshView()
    {
        _reminderView.Refresh();

        var visibleCount = _reminderView.Cast<Reminder>().Count();

        ReminderCountText.Text = visibleCount.ToString();
        SidebarAllCountText.Text = Reminders.Count.ToString();

        EmptyStatePanel.Visibility = visibleCount == 0
            ? Visibility.Visible
            : Visibility.Collapsed;

        NoListsText.Visibility = CustomLists.Count == 0
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private bool IsPersianCalendarSelected =>
        string.Equals(_selectedCalendarSystemId, "persian", StringComparison.OrdinalIgnoreCase);

    private bool IsPersianLanguage => LanguageService.IsPersian(_selectedLanguageId);

    private string T(string value) => LanguageService.Translate(value, _selectedLanguageId);

    private static bool IsSupportedLanguage(string? languageId) =>
        string.Equals(languageId, "en", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(languageId, "fa", StringComparison.OrdinalIgnoreCase);

    private void ApplyLanguage(string languageId)
    {
        _selectedLanguageId = LanguageService.NormalizeLanguageId(languageId);
        LanguageService.Apply(this, _selectedLanguageId);
        UpdateSettingsLayout();
        LanguageService.Apply(DueDatePopup, _selectedLanguageId);
        UpdateSidebarLayout();
        UpdateReminderEntryLayout();
        UpdateCalendarNavigationLayout();
        UpdateLanguagePickerLayout();
        RefreshDueDatePicker();

        var selectedList = _selectedListId.HasValue
            ? CustomLists.FirstOrDefault(list => list.Id == _selectedListId.Value)
            : null;
        PageTitleText.Text = selectedList?.Name ?? T("All Reminders");
        UpdatePageTitleLayout();

        UpdateCurrentThemeLabel();
        UpdateCurrentCalendarLabel();
        UpdateCurrentLanguageLabel();
        UpdateCurrentNotificationSoundLabel();
        UpdateCurrentAlarmSoundLabel();
        RefreshLanguageCardSelection();
    }

    private void UpdateSettingsLayout()
    {
        SettingsContentPanel.FlowDirection = FlowDirection.LeftToRight;
    }

    private void UpdateLanguagePickerLayout()
    {
        if (LanguagePickerPanel is null)
        {
            return;
        }

        LanguagePickerPanel.FlowDirection = FlowDirection.LeftToRight;
        LanguageSettingsTitleText.Text = T("Language");
        LanguageSettingsDescriptionText.Text = T("Choose how Noto appears across the app.");
        LanguageCardEnglish.FlowDirection = FlowDirection.LeftToRight;
        LanguageCardPersian.FlowDirection = FlowDirection.LeftToRight;
        LanguageEnglishNameText.Text = T("English");
        LanguageEnglishDescriptionText.Text = T("Use Noto in English.");
        LanguagePersianNameText.Text = T("Persian");
        LanguagePersianDescriptionText.Text = T("Use Noto in Persian.");

        foreach (var element in FindVisualChildren<FrameworkElement>(LanguagePickerPanel))
        {
            element.FlowDirection = FlowDirection.LeftToRight;
        }

        foreach (var textBlock in FindVisualChildren<TextBlock>(LanguagePickerPanel))
        {
            textBlock.FlowDirection = FlowDirection.LeftToRight;
            textBlock.TextAlignment = textBlock.HorizontalAlignment == HorizontalAlignment.Center
                ? TextAlignment.Center
                : TextAlignment.Left;
        }

        foreach (var button in FindVisualChildren<Button>(LanguagePickerPanel))
        {
            button.FlowDirection = FlowDirection.LeftToRight;
            button.HorizontalContentAlignment =
                button == LanguageCardEnglish || button == LanguageCardPersian
                    ? HorizontalAlignment.Stretch
                    : HorizontalAlignment.Left;
        }
    }

    private void UpdatePageTitleLayout()
    {
        PageTitleText.HorizontalAlignment = IsPersianLanguage
            ? HorizontalAlignment.Left
            : HorizontalAlignment.Stretch;
        PageTitleText.TextAlignment = TextAlignment.Left;
    }

    private void UpdateSidebarLayout()
    {
        if (!IsPersianLanguage)
        {
            return;
        }

        foreach (var textBlock in FindVisualChildren<TextBlock>(SidebarPanel))
        {
            textBlock.TextAlignment = TextAlignment.Left;
        }

        foreach (var button in FindVisualChildren<Button>(SidebarPanel))
        {
            button.HorizontalContentAlignment = HorizontalAlignment.Left;
        }
    }

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent)
        where T : DependencyObject
    {
        var childCount = VisualTreeHelper.GetChildrenCount(parent);

        for (var index = 0; index < childCount; index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);

            if (child is T typedChild)
            {
                yield return typedChild;
            }

            foreach (var descendant in FindVisualChildren<T>(child))
            {
                yield return descendant;
            }
        }
    }

    private void UpdateReminderEntryLayout()
    {
        ReminderEntryGrid.FlowDirection = FlowDirection.LeftToRight;
        DueDateEntryPanel.FlowDirection = FlowDirection.LeftToRight;
        DueDatePopup.FlowDirection = FlowDirection.LeftToRight;
        ReminderScheduleOptionsGrid.FlowDirection = FlowDirection.LeftToRight;
        DueDateInput.FlowDirection = FlowDirection.LeftToRight;
        DueDateInput.TextAlignment = TextAlignment.Left;
        DueDatePlaceholderText.FlowDirection = FlowDirection.LeftToRight;
        DueDatePlaceholderText.TextAlignment = TextAlignment.Left;
        DueDatePlaceholderText.HorizontalAlignment = HorizontalAlignment.Left;
        ReminderTimeInput.FlowDirection = FlowDirection.LeftToRight;
        ReminderTimeInput.TextAlignment = TextAlignment.Left;
        ReminderTimePickerButton.FlowDirection = FlowDirection.LeftToRight;
        ReminderLeadTimeInput.FlowDirection = FlowDirection.LeftToRight;
        ReminderLeadTimeInput.TextAlignment = TextAlignment.Center;
        ReminderTimePopup.FlowDirection = FlowDirection.LeftToRight;

        foreach (var element in FindVisualChildren<FrameworkElement>(ReminderScheduleOptionsGrid))
        {
            element.FlowDirection = FlowDirection.LeftToRight;
        }

        foreach (var textBlock in FindVisualChildren<TextBlock>(ReminderScheduleOptionsGrid))
        {
            textBlock.FlowDirection = FlowDirection.LeftToRight;
            if (textBlock.TextAlignment != TextAlignment.Center)
            {
                textBlock.TextAlignment = TextAlignment.Left;
            }
        }

        if (DueDatePopup.Child is FrameworkElement datePickerRoot)
        {
            datePickerRoot.FlowDirection = FlowDirection.LeftToRight;
            foreach (var element in FindVisualChildren<FrameworkElement>(datePickerRoot))
            {
                element.FlowDirection = FlowDirection.LeftToRight;
            }

            foreach (var textBlock in FindVisualChildren<TextBlock>(datePickerRoot))
            {
                if (textBlock.TextAlignment != TextAlignment.Center)
                {
                    textBlock.TextAlignment = TextAlignment.Left;
                }
            }
        }

        if (ReminderTimePopup.Child is FrameworkElement timePickerRoot)
        {
            timePickerRoot.FlowDirection = FlowDirection.LeftToRight;
            foreach (var element in FindVisualChildren<FrameworkElement>(timePickerRoot))
            {
                element.FlowDirection = FlowDirection.LeftToRight;
            }
        }

        UpdateNotificationLeadPresetSelection();
        UpdateReminderTimePickerDisplay();

        ReminderTitlePlaceholderText.FlowDirection = FlowDirection.LeftToRight;
        ReminderTitlePlaceholderText.TextAlignment = TextAlignment.Left;
        ReminderInput.FlowDirection = FlowDirection.LeftToRight;
        ReminderInput.TextAlignment = TextAlignment.Left;
        ReminderTimeLabel.FlowDirection = FlowDirection.LeftToRight;
        ReminderTimeLabel.TextAlignment = TextAlignment.Left;
        ReminderTimeDisplayText.FlowDirection = FlowDirection.LeftToRight;
        ReminderTimeDisplayText.TextAlignment = TextAlignment.Left;
        ReminderNotificationLabel.FlowDirection = FlowDirection.LeftToRight;
        ReminderNotificationLabel.TextAlignment = TextAlignment.Left;
        ReminderMinutesLabel.FlowDirection = FlowDirection.LeftToRight;
        ReminderMinutesLabel.TextAlignment = TextAlignment.Left;

        if (IsPersianLanguage)
        {
            ReminderEntryGrid.ColumnDefinitions[0].Width = GridLength.Auto;
            ReminderEntryGrid.ColumnDefinitions[1].Width = new GridLength(190);
            ReminderEntryGrid.ColumnDefinitions[2].Width = new GridLength(1, GridUnitType.Star);

            Grid.SetColumn(AddReminderButton, 0);
            Grid.SetColumn(DueDateEntryPanel, 1);
            Grid.SetColumn(ReminderInputPanel, 2);

            ReminderSectionHeadingText.TextAlignment = TextAlignment.Left;
            ReminderSectionHeadingText.HorizontalAlignment = HorizontalAlignment.Left;

            ReminderTitlePlaceholderText.HorizontalAlignment = HorizontalAlignment.Stretch;
            DueDateInput.FlowDirection = FlowDirection.LeftToRight;
            DueDateInput.TextAlignment = TextAlignment.Left;
            DueDatePlaceholderText.FlowDirection = FlowDirection.LeftToRight;
            DueDatePlaceholderText.TextAlignment = TextAlignment.Left;
            DueDatePlaceholderText.HorizontalAlignment = HorizontalAlignment.Left;
            AddReminderButton.HorizontalContentAlignment = HorizontalAlignment.Center;
            return;
        }

        ReminderEntryGrid.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star);
        ReminderEntryGrid.ColumnDefinitions[1].Width = new GridLength(190);
        ReminderEntryGrid.ColumnDefinitions[2].Width = GridLength.Auto;

        Grid.SetColumn(ReminderInputPanel, 0);
        Grid.SetColumn(DueDateEntryPanel, 1);
        Grid.SetColumn(AddReminderButton, 2);

        ReminderSectionHeadingText.ClearValue(TextBlock.TextAlignmentProperty);
        ReminderSectionHeadingText.ClearValue(FrameworkElement.HorizontalAlignmentProperty);

        ReminderInput.FlowDirection = FlowDirection.LeftToRight;
        ReminderInput.TextAlignment = TextAlignment.Left;
        ReminderTitlePlaceholderText.HorizontalAlignment = HorizontalAlignment.Stretch;
        DueDateInput.FlowDirection = FlowDirection.LeftToRight;
        DueDateInput.TextAlignment = TextAlignment.Left;
        DueDatePlaceholderText.FlowDirection = FlowDirection.LeftToRight;
        DueDatePlaceholderText.TextAlignment = TextAlignment.Left;
        DueDatePlaceholderText.ClearValue(FrameworkElement.HorizontalAlignmentProperty);
        AddReminderButton.ClearValue(Control.HorizontalContentAlignmentProperty);
    }

    private void UpdateCalendarNavigationLayout()
    {
        if (CalendarMonthNavigationBorder is null || CalendarMonthDetailsPanel is null)
        {
            return;
        }

        if (IsPersianLanguage)
        {
            CalendarMonthNavigationBorder.HorizontalAlignment = HorizontalAlignment.Left;
            CalendarMonthNavigationBorder.VerticalAlignment = VerticalAlignment.Top;

            CalendarMonthDetailsPanel.FlowDirection = FlowDirection.RightToLeft;
            CalendarMonthDetailsPanel.HorizontalAlignment = HorizontalAlignment.Right;
            CalendarMonthDetailsPanel.VerticalAlignment = VerticalAlignment.Top;
            CalendarMonthDetailsPanel.Margin = new Thickness(0);
        }
        else
        {
            CalendarMonthNavigationBorder.HorizontalAlignment = HorizontalAlignment.Right;
            CalendarMonthNavigationBorder.VerticalAlignment = VerticalAlignment.Center;

            CalendarMonthDetailsPanel.ClearValue(FrameworkElement.FlowDirectionProperty);
            CalendarMonthDetailsPanel.ClearValue(FrameworkElement.HorizontalAlignmentProperty);
            CalendarMonthDetailsPanel.ClearValue(FrameworkElement.VerticalAlignmentProperty);
            CalendarMonthDetailsPanel.Margin = new Thickness(0);
        }
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        ApplyLanguage(_selectedLanguageId);
        RefreshView();
        RefreshCalendar();
        RefreshDueDatePicker();
    }

    private void NotificationTimer_Tick(object? sender, EventArgs e)
    {
        var now = DateTime.Now;
        var alarmStateChanged = false;

        foreach (var reminder in Reminders.ToList())
        {
            if (reminder.IsCompleted || !reminder.DueDate.HasValue || !reminder.DueTime.HasValue)
            {
                alarmStateChanged |= _ringingAlarmIds.Remove(reminder.Id);
                continue;
            }

            var dueAt = reminder.DueDate.Value.Date.Add(reminder.DueTime.Value);

            // The due-time alarm is independent from the earlier notification.
            if (now >= dueAt && !reminder.AlarmDismissed && _ringingAlarmIds.Add(reminder.Id))
            {
                alarmStateChanged = true;
            }

            // Advance notifications remain a one-time toast before the due time.
            if (!reminder.NotificationMinutesBefore.HasValue || reminder.NotificationSentAt.HasValue)
            {
                continue;
            }

            var leadMinutes = reminder.NotificationMinutesBefore.Value;
            if (leadMinutes <= 0 || leadMinutes > 10080)
            {
                continue;
            }

            var notificationAt = dueAt.AddMinutes(-leadMinutes);
            if (now >= notificationAt && now < dueAt)
            {
                reminder.NotificationSentAt = now;
                ShowDesktopNotification(reminder, leadMinutes);
            }
        }

        if (alarmStateChanged)
        {
            RefreshAlarmWindow();
        }
    }

    private void PlaySelectedAlarmSound()
    {
        _alarmSoundLibrary.PlayAlarmLooping(_selectedAlarmSoundId);
    }

    private void RefreshAlarmWindow()
    {
        var activeAlarms = Reminders
            .Where(reminder => _ringingAlarmIds.Contains(reminder.Id) && !reminder.IsCompleted)
            .OrderBy(reminder => reminder.DueDate)
            .ThenBy(reminder => reminder.DueTime)
            .ToList();

        if (activeAlarms.Count == 0)
        {
            _ringingAlarmIds.Clear();
            _alarmSoundLibrary.StopAlarm();
            CloseAlarmWindowProgrammatically();
            return;
        }

        if (!_alarmSoundLibrary.IsAlarmLooping)
        {
            PlaySelectedAlarmSound();
        }

        if (_alarmWindow is null)
        {
            CreateAlarmWindow();
        }

        if (_alarmItemsPanel is null || _alarmWindow is null)
        {
            return;
        }

        _alarmItemsPanel.Children.Clear();

        foreach (var reminder in activeAlarms)
        {
            _alarmItemsPanel.Children.Add(CreateAlarmReminderCard(reminder));
        }

        if (!_alarmWindow.IsVisible)
        {
            _alarmWindow.Show();
        }
        else
        {
            _alarmWindow.Activate();
        }
    }

    private void CreateAlarmWindow()
    {
        var direction = IsPersianLanguage ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        _alarmItemsPanel = new StackPanel
        {
            FlowDirection = direction
        };

        var header = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            FlowDirection = direction,
            Margin = new Thickness(0, 0, 0, 8)
        };
        header.Children.Add(new Border
        {
            Width = 36,
            Height = 36,
            CornerRadius = new CornerRadius(10),
            Background = (Brush)FindResource("AccentSoftBrush"),
            Child = new TextBlock
            {
                Text = "◷",
                FontSize = 21,
                Foreground = (Brush)FindResource("AccentBrush"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        });
        var headerText = new StackPanel
        {
            Margin = new Thickness(11, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        headerText.Children.Add(new TextBlock
        {
            Text = T("REMINDER ALARM"),
            FontSize = 10,
            FontWeight = FontWeights.Bold,
            Foreground = (Brush)FindResource("AccentBrush"),
            FlowDirection = direction
        });
        headerText.Children.Add(new TextBlock
        {
            Text = T("Your reminder is due."),
            FontSize = 17,
            FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)FindResource("PrimaryTextBrush"),
            Margin = new Thickness(0, 2, 0, 0),
            FlowDirection = direction
        });
        header.Children.Add(headerText);

        var stopAllButton = new Button
        {
            Content = T("Stop all"),
            Height = 40,
            Margin = new Thickness(0, 16, 0, 0),
            Background = (Brush)FindResource("AccentBrush"),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Cursor = System.Windows.Input.Cursors.Hand,
            FlowDirection = direction
        };
        stopAllButton.Click += StopAllAlarms_Click;

        var content = new StackPanel
        {
            Margin = new Thickness(22),
            FlowDirection = direction
        };
        content.Children.Add(header);
        content.Children.Add(new Border
        {
            Height = 1,
            Background = (Brush)FindResource("BorderBrush"),
            Margin = new Thickness(0, 8, 0, 14)
        });

        var scrollViewer = new ScrollViewer
        {
            MaxHeight = 360,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = _alarmItemsPanel
        };
        content.Children.Add(scrollViewer);
        content.Children.Add(stopAllButton);

        _alarmWindow = new Window
        {
            Title = T("REMINDER ALARM"),
            Width = 460,
            MinHeight = 190,
            MaxHeight = 570,
            SizeToContent = SizeToContent.Height,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            ShowInTaskbar = true,
            ShowActivated = true,
            Topmost = true,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            FlowDirection = direction,
            Content = new Border
            {
                Background = (Brush)FindResource("SurfaceBrush"),
                BorderBrush = (Brush)FindResource("AccentBrush"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(18),
                Child = content,
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    BlurRadius = 28,
                    ShadowDepth = 7,
                    Opacity = 0.22
                }
            }
        };

        _alarmWindow.Closing += (_, _) =>
        {
            if (_closingAlarmWindowProgrammatically || _isShuttingDown)
            {
                return;
            }

            foreach (var reminder in Reminders.Where(reminder => _ringingAlarmIds.Contains(reminder.Id)))
            {
                reminder.AlarmDismissed = true;
            }

            _ringingAlarmIds.Clear();
            _alarmSoundLibrary.StopAlarm();
            _alarmWindow = null;
            _alarmItemsPanel = null;
        };
    }

    private Border CreateAlarmReminderCard(Reminder reminder)
    {
        var direction = IsPersianLanguage ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        var row = new Grid
        {
            FlowDirection = direction
        };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var textPanel = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 12, 0),
            FlowDirection = direction
        };
        textPanel.Children.Add(new TextBlock
        {
            Text = reminder.Title,
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)FindResource("PrimaryTextBrush"),
            TextWrapping = TextWrapping.Wrap,
            FlowDirection = direction
        });

        var dueTimeText = reminder.DueTime?.ToString(@"hh\:mm", CultureInfo.InvariantCulture) ?? string.Empty;
        textPanel.Children.Add(new TextBlock
        {
            Text = $"{T("Due now")}  ·  {dueTimeText}",
            FontSize = 10,
            Foreground = (Brush)FindResource("MutedTextBrush"),
            Margin = new Thickness(0, 4, 0, 0),
            FlowDirection = FlowDirection.LeftToRight,
            TextAlignment = TextAlignment.Left
        });
        Grid.SetColumn(textPanel, 0);
        row.Children.Add(textPanel);

        var stopButton = new Button
        {
            Content = T("Stop alarm"),
            Tag = reminder,
            MinWidth = 100,
            Height = 38,
            Padding = new Thickness(12, 0, 12, 0),
            Background = (Brush)FindResource("AccentSoftBrush"),
            Foreground = (Brush)FindResource("AccentBrush"),
            BorderBrush = (Brush)FindResource("AccentBrush"),
            BorderThickness = new Thickness(1),
            FontSize = 11,
            FontWeight = FontWeights.SemiBold,
            Cursor = System.Windows.Input.Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center,
            FlowDirection = direction
        };
        stopButton.Click += StopReminderAlarm_Click;
        Grid.SetColumn(stopButton, 1);
        row.Children.Add(stopButton);

        return new Border
        {
            Background = (Brush)FindResource("WindowBackgroundBrush"),
            BorderBrush = (Brush)FindResource("BorderBrush"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12),
            Margin = new Thickness(0, 0, 0, 9),
            Child = row
        };
    }

    private void StopReminderAlarm_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not Reminder reminder)
        {
            return;
        }

        reminder.AlarmDismissed = true;
        _ringingAlarmIds.Remove(reminder.Id);
        RefreshAlarmWindow();
    }

    private void StopAllAlarms_Click(object sender, RoutedEventArgs e)
    {
        foreach (var reminder in Reminders.Where(reminder => _ringingAlarmIds.Contains(reminder.Id)).ToList())
        {
            reminder.AlarmDismissed = true;
        }

        _ringingAlarmIds.Clear();
        RefreshAlarmWindow();
    }

    private void CloseAlarmWindowProgrammatically()
    {
        var alarmWindow = _alarmWindow;
        _alarmWindow = null;
        _alarmItemsPanel = null;

        if (alarmWindow is null || !alarmWindow.IsVisible)
        {
            return;
        }

        _closingAlarmWindowProgrammatically = true;
        try
        {
            alarmWindow.Close();
        }
        finally
        {
            _closingAlarmWindowProgrammatically = false;
        }
    }

    private void ShowDesktopNotification(Reminder reminder, int minutesBefore)
    {
        _alarmSoundLibrary.PlayNotification(_selectedNotificationSoundId);

        var message = minutesBefore == 0
            ? T("Your reminder is due now.")
            : IsPersianLanguage
                ? $"{FormatNumber(minutesBefore)} دقیقه تا زمان یادآور باقی مانده است."
                : $"Your reminder is due in {minutesBefore} minute{(minutesBefore == 1 ? "" : "s")}.";

        var heading = new TextBlock
        {
            Text = T("Noto reminder"),
            FontSize = 12,
            FontWeight = FontWeights.SemiBold
        };
        heading.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");

        var title = new TextBlock
        {
            Text = reminder.Title,
            Margin = new Thickness(0, 5, 0, 3),
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap
        };
        title.SetResourceReference(TextBlock.ForegroundProperty, "PrimaryTextBrush");

        var description = new TextBlock
        {
            Text = message,
            FontSize = 11,
            TextWrapping = TextWrapping.Wrap
        };
        description.SetResourceReference(TextBlock.ForegroundProperty, "MutedTextBrush");

        var content = new StackPanel();
        content.Children.Add(heading);
        content.Children.Add(title);
        content.Children.Add(description);

        var notificationBorder = new Border
        {
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(17),
            Child = content
        };
        notificationBorder.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
        notificationBorder.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");

        var notificationWindow = new Window
        {
            Title = "Noto reminder",
            Width = 350,
            FlowDirection = IsPersianLanguage ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
            SizeToContent = SizeToContent.Height,
            MinHeight = 112,
            MaxHeight = 180,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            ShowInTaskbar = false,
            ShowActivated = false,
            Topmost = true,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Content = notificationBorder
        };

        var workArea = SystemParameters.WorkArea;
        notificationWindow.Left = workArea.Right - notificationWindow.Width - 18;
        notificationWindow.Top = workArea.Top + 18;
        notificationWindow.Show();

        var dismissTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(7)
        };
        dismissTimer.Tick += (_, _) =>
        {
            dismissTimer.Stop();
            if (notificationWindow.IsVisible)
            {
                notificationWindow.Close();
            }
        };
        dismissTimer.Start();
    }

    private void LanguageOption_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not string languageId ||
            !IsSupportedLanguage(languageId))
        {
            return;
        }

        ApplyLanguage(languageId);
        RefreshView();
        RefreshCalendar();
        SaveAll();
    }

    private void RefreshLanguageCardSelection()
    {
        SetLanguageCardState(LanguageCardEnglish, "en");
        SetLanguageCardState(LanguageCardPersian, "fa");
    }

    private void SetLanguageCardState(Button button, string languageId)
    {
        var selected = _selectedLanguageId.Equals(languageId, StringComparison.OrdinalIgnoreCase);
        button.BorderBrush = (Brush)FindResource(selected ? "AccentBrush" : "BorderBrush");
        button.BorderThickness = new Thickness(selected ? 2 : 1);
        button.Background = (Brush)FindResource(selected ? "AccentSoftBrush" : "SurfaceSoftBrush");
    }

    private void UpdateCurrentLanguageLabel()
    {
        CurrentLanguageText.Text = T(IsPersianLanguage ? "Persian" : "English");
    }

    private static bool IsSupportedCalendarSystem(string? calendarSystemId) =>
        string.Equals(calendarSystemId, "gregorian", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(calendarSystemId, "persian", StringComparison.OrdinalIgnoreCase);

    private DateTime GetCalendarMonthStart(DateTime date)
    {
        if (!IsPersianCalendarSelected)
        {
            return new DateTime(date.Year, date.Month, 1);
        }

        return PersianCalendarInstance.ToDateTime(
            PersianCalendarInstance.GetYear(date),
            PersianCalendarInstance.GetMonth(date),
            1, 0, 0, 0, 0).Date;
    }

    private DateTime AddCalendarMonths(DateTime monthStart, int amount)
    {
        return IsPersianCalendarSelected
            ? PersianCalendarInstance.AddMonths(monthStart, amount).Date
            : monthStart.AddMonths(amount);
    }

    private bool IsInDisplayedCalendarMonth(DateTime date, DateTime monthStart)
    {
        if (IsPersianCalendarSelected)
        {
            return PersianCalendarInstance.GetYear(date) == PersianCalendarInstance.GetYear(monthStart) &&
                   PersianCalendarInstance.GetMonth(date) == PersianCalendarInstance.GetMonth(monthStart);
        }

        return date.Year == monthStart.Year && date.Month == monthStart.Month;
    }

    private string FormatCalendarMonth(DateTime date)
    {
        if (IsPersianCalendarSelected)
        {
            var monthIndex = PersianCalendarInstance.GetMonth(date) - 1;
            var monthName = IsPersianLanguage ? PersianMonthNames[monthIndex] : EnglishPersianMonthNames[monthIndex];
            return $"{monthName} {FormatNumber(PersianCalendarInstance.GetYear(date))}";
        }

        if (IsPersianLanguage)
        {
            return $"{PersianGregorianMonthNames[date.Month - 1]} {FormatNumber(date.Year)}";
        }

        return date.ToString("MMMM yyyy", CultureInfo.GetCultureInfo("en-US"));
    }

    private string FormatCalendarDayNumber(DateTime date)
    {
        var day = IsPersianCalendarSelected
            ? PersianCalendarInstance.GetDayOfMonth(date)
            : date.Day;
        return FormatNumber(day);
    }

    private string FormatCalendarSelectedDate(DateTime date)
    {
        if (date.Date == DateTime.Today)
        {
            return T("Today");
        }

        var weekday = IsPersianLanguage ? PersianWeekdayNames[(int)date.DayOfWeek] : EnglishWeekdayNames[(int)date.DayOfWeek];

        if (IsPersianCalendarSelected)
        {
            var monthIndex = PersianCalendarInstance.GetMonth(date) - 1;
            var month = IsPersianLanguage ? PersianMonthNames[monthIndex] : EnglishPersianMonthNames[monthIndex];
            var day = FormatNumber(PersianCalendarInstance.GetDayOfMonth(date));
            var year = FormatNumber(PersianCalendarInstance.GetYear(date));
            return IsPersianLanguage ? $"{weekday}، {day} {month} {year}" : $"{weekday}, {day} {month} {year}";
        }

        if (IsPersianLanguage)
        {
            return $"{weekday}، {FormatNumber(date.Day)} {PersianGregorianMonthNames[date.Month - 1]} {FormatNumber(date.Year)}";
        }

        return date.ToString("dddd, MMM d", CultureInfo.GetCultureInfo("en-US"));
    }

    private string FormatCalendarTooltip(DateTime date)
    {
        var weekday = IsPersianLanguage ? PersianWeekdayNames[(int)date.DayOfWeek] : EnglishWeekdayNames[(int)date.DayOfWeek];

        if (IsPersianCalendarSelected)
        {
            var monthIndex = PersianCalendarInstance.GetMonth(date) - 1;
            var month = IsPersianLanguage ? PersianMonthNames[monthIndex] : EnglishPersianMonthNames[monthIndex];
            return IsPersianLanguage
                ? $"{weekday}، {FormatNumber(PersianCalendarInstance.GetDayOfMonth(date))} {month} {FormatNumber(PersianCalendarInstance.GetYear(date))}"
                : $"{weekday}, {FormatNumber(PersianCalendarInstance.GetDayOfMonth(date))} {month} {FormatNumber(PersianCalendarInstance.GetYear(date))}";
        }

        if (IsPersianLanguage)
        {
            return $"{weekday}، {FormatNumber(date.Day)} {PersianGregorianMonthNames[date.Month - 1]} {FormatNumber(date.Year)}";
        }

        return date.ToString("dddd, MMMM d, yyyy", CultureInfo.GetCultureInfo("en-US"));
    }

    private string FormatNumber(int value)
    {
        var text = value.ToString(CultureInfo.InvariantCulture);
        return IsPersianLanguage ? ToPersianDigits(text) : text;
    }

    private string FormatTwoDigits(int value)
    {
        var text = value.ToString("D2", CultureInfo.InvariantCulture);
        return IsPersianLanguage ? ToPersianDigits(text) : text;
    }

    private string FormatDateForInput(DateTime date)
    {
        if (IsPersianCalendarSelected)
        {
            var year = PersianCalendarInstance.GetYear(date);
            var month = PersianCalendarInstance.GetMonth(date);
            var day = PersianCalendarInstance.GetDayOfMonth(date);
            return $"{FormatNumber(year)}/{FormatTwoDigits(month)}/{FormatTwoDigits(day)}";
        }

        return IsPersianLanguage
            ? $"{FormatNumber(date.Year)}/{FormatTwoDigits(date.Month)}/{FormatTwoDigits(date.Day)}"
            : date.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
    }

    private static string ToPersianDigits(string value)
    {
        return value
            .Replace('0', '۰')
            .Replace('1', '۱')
            .Replace('2', '۲')
            .Replace('3', '۳')
            .Replace('4', '۴')
            .Replace('5', '۵')
            .Replace('6', '۶')
            .Replace('7', '۷')
            .Replace('8', '۸')
            .Replace('9', '۹');
    }

    private void RefreshCalendarWeekdayHeaders()
    {
        if (IsPersianCalendarSelected)
        {
            var headers = IsPersianLanguage ? PersianWeekdayHeaders : new[] { "SAT", "SUN", "MON", "TUE", "WED", "THU", "FRI" };
            CalendarWeekdaySaturday.Text = headers[0];
            CalendarWeekdaySunday.Text = headers[1];
            CalendarWeekdayMonday.Text = headers[2];
            CalendarWeekdayTuesday.Text = headers[3];
            CalendarWeekdayWednesday.Text = headers[4];
            CalendarWeekdayThursday.Text = headers[5];
            CalendarWeekdayFriday.Text = headers[6];
        }
        else
        {
            var headers = IsPersianLanguage ? PersianWeekdayHeadersSundayFirst : EnglishWeekdayHeaders;
            CalendarWeekdaySunday.Text = headers[0];
            CalendarWeekdayMonday.Text = headers[1];
            CalendarWeekdayTuesday.Text = headers[2];
            CalendarWeekdayWednesday.Text = headers[3];
            CalendarWeekdayThursday.Text = headers[4];
            CalendarWeekdayFriday.Text = headers[5];
            CalendarWeekdaySaturday.Text = headers[6];
        }

        UIElement[] weekdayOrder = IsPersianCalendarSelected
            ? [CalendarWeekdaySaturday, CalendarWeekdaySunday, CalendarWeekdayMonday,
               CalendarWeekdayTuesday, CalendarWeekdayWednesday, CalendarWeekdayThursday,
               CalendarWeekdayFriday]
            : [CalendarWeekdaySunday, CalendarWeekdayMonday, CalendarWeekdayTuesday,
               CalendarWeekdayWednesday, CalendarWeekdayThursday, CalendarWeekdayFriday,
               CalendarWeekdaySaturday];

        CalendarWeekdayHeadersGrid.Children.Clear();
        foreach (var weekday in weekdayOrder)
        {
            CalendarWeekdayHeadersGrid.Children.Add(weekday);
        }
    }

    private void RefreshCalendar()
    {
        var monthStart = GetCalendarMonthStart(_calendarMonth);
        _calendarMonth = monthStart;
        var nextMonthStart = AddCalendarMonths(monthStart, 1);

        CalendarMonthText.Text = FormatCalendarMonth(monthStart);
        var monthReminderCount = Reminders.Count(r =>
            r.DueDate.HasValue &&
            r.DueDate.Value >= monthStart &&
            r.DueDate.Value < nextMonthStart);
        CalendarMonthSummaryText.Text = IsPersianLanguage
            ? $"{FormatNumber(monthReminderCount)} یادآوری زمان‌بندی‌شده"
            : $"{monthReminderCount} reminder{(monthReminderCount == 1 ? "" : "s")} scheduled";
        RefreshCalendarWeekdayHeaders();
        CalendarDaysGrid.Children.Clear();

        var firstDayOffset = IsPersianCalendarSelected
            ? ((int)monthStart.DayOfWeek + 1) % 7
            : (int)monthStart.DayOfWeek;
        var firstVisibleDay = monthStart.AddDays(-firstDayOffset);

        var remindersByDate = Reminders
            .Where(r => r.DueDate.HasValue)
            .GroupBy(r => r.DueDate!.Value.Date)
            .ToDictionary(group => group.Key, group => group.ToList());

        var accentBrush = (Brush)FindResource("AccentBrush");
        var accentSoftBrush = (Brush)FindResource("AccentSoftBrush");
        var textBrush = (Brush)FindResource("TextBrush");
        var mutedTextBrush = (Brush)FindResource("MutedTextBrush");
        var borderBrush = (Brush)FindResource("BorderBrush");

        for (var i = 0; i < 42; i++)
        {
            var day = firstVisibleDay.AddDays(i);
            var reminders = remindersByDate.TryGetValue(day.Date, out var dayReminders)
                ? dayReminders
                : [];
            var isCurrentMonth = IsInDisplayedCalendarMonth(day, monthStart);
            var isToday = day.Date == DateTime.Today;
            var isSelected = day.Date == _selectedCalendarDate.Date;

            var background = isSelected
                ? accentBrush
                : isToday
                    ? accentSoftBrush
                    : Brushes.Transparent;

            var foreground = isSelected
                ? Brushes.White
                : isCurrentMonth
                    ? textBrush
                    : mutedTextBrush;

            var content = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center
            };

            content.Children.Add(new TextBlock
            {
                Text = FormatCalendarDayNumber(day),
                FontSize = 13,
                FontWeight = isToday || isSelected
                    ? FontWeights.SemiBold
                    : FontWeights.Normal,
                Foreground = foreground,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center
            });

            if (reminders.Count > 0)
            {
                content.Children.Add(new Border
                {
                    Width = reminders.Count >= 10 ? 7 : 5,
                    Height = 5,
                    CornerRadius = new CornerRadius(3),
                    Background = isSelected ? Brushes.White : accentBrush,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 4, 0, 0)
                });
            }

            var dayButton = new Button
            {
                Content = content,
                Tag = day,
                Margin = new Thickness(3),
                Padding = new Thickness(0),
                BorderThickness = isSelected
                    ? new Thickness(0)
                    : new Thickness(1),
                BorderBrush = isSelected
                    ? Brushes.Transparent
                    : isToday
                        ? accentBrush
                        : borderBrush,
                Background = background,
                Foreground = foreground,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                FontSize = 13,
                Cursor = System.Windows.Input.Cursors.Hand,
                Focusable = false,
                Style = (Style)FindResource("CalendarDayButtonStyle"),
                ToolTip = reminders.Count == 0
                    ? FormatCalendarTooltip(day)
                    : $"{FormatCalendarTooltip(day)} • {reminders.Count} reminder{(reminders.Count == 1 ? "" : "s")}"
            };

            dayButton.Click += (_, _) =>
            {
                _selectedCalendarDate = day;
                RefreshCalendar();
            };

            CalendarDaysGrid.Children.Add(dayButton);
        }

        RefreshCalendarDayDetails();
    }

    private void RefreshCalendarDayDetails()
    {
        var reminders = Reminders
            .Where(r => r.DueDate?.Date == _selectedCalendarDate.Date)
            .OrderBy(r => r.IsCompleted)
            .ThenBy(r => r.CreatedAt)
            .ToList();

        CalendarSelectedDateText.Text = FormatCalendarSelectedDate(_selectedCalendarDate);
        CalendarSelectedCountText.Text = reminders.Count.ToString();
        var completedCount = reminders.Count(r => r.IsCompleted);
        var pendingCount = reminders.Count - completedCount;
        CalendarSelectedMetaText.Text = reminders.Count == 0
            ? T("No reminders scheduled")
            : IsPersianLanguage
                ? $"{FormatNumber(completedCount)} انجام‌شده · {FormatNumber(pendingCount)} در انتظار"
                : $"{completedCount} completed · {pendingCount} pending";
        CalendarDayReminders.Clear();
        foreach (var reminder in reminders)
        {
            CalendarDayReminders.Add(reminder);
        }

        CalendarEmptyText.Visibility = reminders.Count == 0
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void CalendarToday_Click(object sender, RoutedEventArgs e)
    {
        _calendarMonth = GetCalendarMonthStart(DateTime.Today);
        _selectedCalendarDate = DateTime.Today;
        RefreshCalendar();
    }

    private void PreviousMonth_Click(object sender, RoutedEventArgs e)
    {
        _calendarMonth = AddCalendarMonths(_calendarMonth, -1);
        RefreshCalendar();
    }

    private void NextMonth_Click(object sender, RoutedEventArgs e)
    {
        _calendarMonth = AddCalendarMonths(_calendarMonth, 1);
        RefreshCalendar();
    }

    private void AddReminder_Click(object sender, RoutedEventArgs e)
    {
        var title = ReminderInput.Text.Trim();

        if (string.IsNullOrWhiteSpace(title))
        {
            ReminderInput.Focus();
            return;
        }

        DateTime? dueDate = null;

        if (!string.IsNullOrWhiteSpace(DueDateInput.Text))
        {
            if (!TryParseDueDate(DueDateInput.Text, out dueDate))
            {
                ShowLocalizedMessageBox(
                    IsPersianLanguage
                        ? "فرمت تاریخ را متوجه نشدم. مثلاً «فردا»، «۱۲ آبان ۱۴۰۵» یا «۱۴۰۵/۰۸/۱۲» وارد کنید."
                        : "I couldn't understand that date. Try something like \"tomorrow\", \"12 of November\", \"Oct 12\", or \"12/10/2026\".",
                    T("Invalid Due Date"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                DueDateInput.Focus();
                return;
            }
        }

        TimeSpan? dueTime = null;
        var normalizedTime = NormalizeDateInput(ReminderTimeInput.Text);

        if (!string.IsNullOrWhiteSpace(normalizedTime))
        {
            if (!TimeSpan.TryParseExact(
                    normalizedTime,
                    new[] { @"h\:mm", @"hh\:mm" },
                    CultureInfo.InvariantCulture,
                    TimeSpanStyles.None,
                    out var parsedTime) ||
                parsedTime < TimeSpan.Zero ||
                parsedTime >= TimeSpan.FromDays(1))
            {
                ShowLocalizedMessageBox(
                    T("Enter a valid time between 00:00 and 23:59."),
                    T("Invalid Time"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                ReminderTimePickerButton.Focus();
                return;
            }

            if (!dueDate.HasValue)
            {
                ShowLocalizedMessageBox(
                    T("Choose a date before setting a time."),
                    T("Invalid Time"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                DueDateInput.Focus();
                return;
            }

            dueTime = parsedTime;
        }

        var notificationLeadMinutes = 10;
        if (dueTime.HasValue)
        {
            var leadText = NormalizeDateInput(ReminderLeadTimeInput.Text);
            if (!string.IsNullOrWhiteSpace(leadText) &&
                (!int.TryParse(leadText, NumberStyles.None, CultureInfo.InvariantCulture, out notificationLeadMinutes) ||
                 notificationLeadMinutes < 0 ||
                 notificationLeadMinutes > 10080))
            {
                ShowLocalizedMessageBox(
                    T("Enter a number between 0 and 10080."),
                    T("Invalid Notification Lead"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                ReminderLeadTimeInput.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(leadText))
            {
                notificationLeadMinutes = 10;
            }
        }

        var reminder = new Reminder
        {
            Title = title,
            DueDate = dueDate,
            DueTime = dueTime,
            NotificationMinutesBefore = dueTime.HasValue ? notificationLeadMinutes : null,
            ListId = _selectedListId?.ToString()
        };

        AddReminderToCollection(reminder);
        SaveAll();

        ReminderInput.Clear();
        DueDateInput.Clear();
        ReminderTimeInput.Clear();
        ReminderLeadTimeInput.Text = "10";
        DueDatePopup.IsOpen = false;
        ReminderInput.Focus();

        RefreshView();
    }

    private void DueDateInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        DueDatePlaceholderText.Visibility =
            string.IsNullOrWhiteSpace(DueDateInput.Text)
                ? Visibility.Visible
                : Visibility.Collapsed;
    }

    private void ReminderInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        ReminderTitlePlaceholderText.Visibility =
            string.IsNullOrWhiteSpace(ReminderInput.Text)
                ? Visibility.Visible
                : Visibility.Collapsed;
    }

    private void ReminderInput_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key != System.Windows.Input.Key.Enter)
        {
            return;
        }

        AddReminder_Click(sender, new RoutedEventArgs());
        e.Handled = true;
    }

    private void ReminderLeadTimeInput_PreviewTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
    {
        e.Handled = !e.Text.All(char.IsDigit);
    }

    private void ReminderLeadTimeInput_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        var pastedText = e.DataObject.GetData(DataFormats.UnicodeText) as string
                         ?? e.DataObject.GetData(DataFormats.Text) as string;
        if (string.IsNullOrWhiteSpace(pastedText) || pastedText.Any(character => !char.IsDigit(character)))
        {
            e.CancelCommand();
        }
    }

    private void ReminderLeadTimeInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        UpdateNotificationLeadPresetSelection();
    }

    private void ReminderLeadPreset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button &&
            int.TryParse(button.Tag?.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out var minutes))
        {
            ReminderLeadTimeInput.Text = minutes.ToString(CultureInfo.InvariantCulture);
        }
    }

    private void ReminderLeadTimeStep_Click(object sender, RoutedEventArgs e)
    {
        var currentText = NormalizeDateInput(ReminderLeadTimeInput.Text);
        var currentValue = int.TryParse(currentText, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : 10;
        var step = sender is Button button &&
                   int.TryParse(button.Tag?.ToString(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var direction)
            ? direction
            : 0;
        ReminderLeadTimeInput.Text = Math.Clamp(currentValue + step, 0, 10080)
            .ToString(CultureInfo.InvariantCulture);
    }

    private void UpdateNotificationLeadPresetSelection()
    {
        if (NotificationLeadPresetsPanel is null || ReminderLeadTimeInput is null)
        {
            return;
        }

        var currentText = NormalizeDateInput(ReminderLeadTimeInput.Text);
        var hasValue = int.TryParse(currentText, NumberStyles.None, CultureInfo.InvariantCulture, out var currentValue);
        foreach (var button in FindVisualChildren<Button>(NotificationLeadPresetsPanel))
        {
            var isSelected = hasValue &&
                             int.TryParse(button.Tag?.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out var presetValue) &&
                             presetValue == currentValue;
            button.SetResourceReference(
                Control.BackgroundProperty,
                isSelected ? "AccentSoftBrush" : "SurfaceSoftBrush");
            button.SetResourceReference(
                Control.BorderBrushProperty,
                isSelected ? "AccentBrush" : "BorderBrush");
            button.SetResourceReference(
                Control.ForegroundProperty,
                isSelected ? "AccentBrush" : "SecondaryTextBrush");
        }
    }

    private void InitializeReminderTimePicker()
    {
        ReminderHourPicker.ItemsSource = Enumerable.Range(0, 24)
            .Select(hour => hour.ToString("00", CultureInfo.InvariantCulture))
            .ToArray();
        ReminderMinutePicker.ItemsSource = Enumerable.Range(0, 60)
            .Select(minute => minute.ToString("00", CultureInfo.InvariantCulture))
            .ToArray();

        ReminderLeadTimeInput.Text = "10";
        SetReminderTimePickerSelection(DateTime.Now.TimeOfDay);
        UpdateReminderTimePickerDisplay();
    }

    private void ReminderTimePickerButton_Click(object sender, RoutedEventArgs e)
    {
        if (ReminderTimePopup.IsOpen)
        {
            ReminderTimePopup.IsOpen = false;
            return;
        }

        var initialTime = DateTime.Now.TimeOfDay;
        if (TimeSpan.TryParseExact(
                ReminderTimeInput.Text,
                new[] { @"h\:mm", @"hh\:mm" },
                CultureInfo.InvariantCulture,
                TimeSpanStyles.None,
                out var savedTime))
        {
            initialTime = savedTime;
        }

        SetReminderTimePickerSelection(initialTime);
        ReminderTimePopup.IsOpen = true;
    }

    private void ReminderTimePart_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ReminderHourPicker.SelectedItem is string hour &&
            ReminderMinutePicker.SelectedItem is string minute)
        {
            TimePickerPreviewText.Text = $"{hour}:{minute}";
        }
    }

    private void SetReminderTimePickerSelection(TimeSpan time)
    {
        ReminderHourPicker.SelectedItem = time.Hours.ToString("00", CultureInfo.InvariantCulture);
        ReminderMinutePicker.SelectedItem = time.Minutes.ToString("00", CultureInfo.InvariantCulture);
        TimePickerPreviewText.Text = time.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
    }

    private void ReminderTimePickerNow_Click(object sender, RoutedEventArgs e)
    {
        SetReminderTimePickerSelection(DateTime.Now.TimeOfDay);
    }

    private void ReminderTimePickerClear_Click(object sender, RoutedEventArgs e)
    {
        ReminderTimeInput.Clear();
        ReminderTimePopup.IsOpen = false;
    }

    private void ReminderTimePickerDone_Click(object sender, RoutedEventArgs e)
    {
        if (ReminderHourPicker.SelectedItem is not string hour ||
            ReminderMinutePicker.SelectedItem is not string minute)
        {
            return;
        }

        ReminderTimeInput.Text = $"{hour}:{minute}";
        ReminderTimePopup.IsOpen = false;
    }

    private void UpdateReminderTimePickerDisplay()
    {
        if (ReminderTimeInput is null || ReminderTimeDisplayText is null)
        {
            return;
        }

        if (TimeSpan.TryParseExact(
                ReminderTimeInput.Text,
                new[] { @"h\:mm", @"hh\:mm" },
                CultureInfo.InvariantCulture,
                TimeSpanStyles.None,
                out var selectedTime) &&
            selectedTime >= TimeSpan.Zero &&
            selectedTime < TimeSpan.FromDays(1))
        {
            ReminderTimeDisplayText.Text = selectedTime.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
            ReminderTimeDisplayText.Foreground = (Brush)FindResource("BodyTextBrush");
        }
        else
        {
            ReminderTimeDisplayText.Text = T("Select time");
            ReminderTimeDisplayText.Foreground = (Brush)FindResource("SubtleTextBrush");
        }
    }

    private void ReminderTimeInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        UpdateReminderTimePickerDisplay();
    }

    private void DueDateInput_LostFocus(object sender, RoutedEventArgs e)
    {
        if (TryParseDueDate(DueDateInput.Text, out var parsedDate) && parsedDate.HasValue)
        {
            DueDateInput.Text = FormatDateForInput(parsedDate.Value);
        }
    }
    private void DueDateInput_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key != System.Windows.Input.Key.Enter)
        {
            return;
        }

        AddReminder_Click(sender, new RoutedEventArgs());
        e.Handled = true;
    }
    private void DueDateButton_Click(object sender, RoutedEventArgs e)
    {
        if (TryParseDueDate(DueDateInput.Text, out var parsedDate) && parsedDate.HasValue)
        {
            _dueDatePickerMonth = GetCalendarMonthStart(parsedDate.Value);
        }
        else
        {
            _dueDatePickerMonth = GetCalendarMonthStart(DateTime.Today);
        }

        RefreshDueDatePicker();
        DueDatePopup.IsOpen = true;
    }

    private void PreviousDueDateMonth_Click(object sender, RoutedEventArgs e)
    {
        _dueDatePickerMonth = AddCalendarMonths(_dueDatePickerMonth, -1);
        RefreshDueDatePicker();
    }

    private void NextDueDateMonth_Click(object sender, RoutedEventArgs e)
    {
        _dueDatePickerMonth = AddCalendarMonths(_dueDatePickerMonth, 1);
        RefreshDueDatePicker();
    }

    private void RefreshDueDatePicker()
    {
        if (DueDatePickerMonthText is null ||
            DueDatePickerWeekdaysGrid is null ||
            DueDatePickerDaysGrid is null)
        {
            return;
        }

        var monthStart = GetCalendarMonthStart(_dueDatePickerMonth);
        _dueDatePickerMonth = monthStart;
        DueDatePickerMonthText.Text = FormatCalendarMonth(monthStart);

        DueDatePickerWeekdaysGrid.Children.Clear();
        DueDatePickerDaysGrid.Children.Clear();

        string[] weekdayHeaders = IsPersianCalendarSelected
            ? IsPersianLanguage
                ? PersianWeekdayHeaders
                : new[] { "SAT", "SUN", "MON", "TUE", "WED", "THU", "FRI" }
            : IsPersianLanguage
                ? PersianWeekdayHeadersSundayFirst
                : EnglishWeekdayHeaders;

        foreach (var header in weekdayHeaders)
        {
            DueDatePickerWeekdaysGrid.Children.Add(new TextBlock
            {
                Text = header,
                FontSize = 9,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)FindResource("MutedTextBrush"),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 5)
            });
        }

        DateTime? selectedDate = null;
        if (TryParseDueDate(DueDateInput.Text, out var parsedDate))
        {
            selectedDate = parsedDate?.Date;
        }

        var firstDayOffset = IsPersianCalendarSelected
            ? ((int)monthStart.DayOfWeek + 1) % 7
            : (int)monthStart.DayOfWeek;
        var firstVisibleDay = monthStart.AddDays(-firstDayOffset);

        var accentBrush = (Brush)FindResource("AccentBrush");
        var accentSoftBrush = (Brush)FindResource("AccentSoftBrush");
        var textBrush = (Brush)FindResource("TextBrush");
        var mutedTextBrush = (Brush)FindResource("MutedTextBrush");
        var borderBrush = (Brush)FindResource("BorderBrush");
        var dayButtonStyle = (Style)FindResource("CalendarDayButtonStyle");

        for (var index = 0; index < 42; index++)
        {
            var day = firstVisibleDay.AddDays(index);
            var isCurrentMonth = IsInDisplayedCalendarMonth(day, monthStart);
            var isToday = day.Date == DateTime.Today;
            var isSelected = selectedDate.HasValue && day.Date == selectedDate.Value;

            var dayButton = new Button
            {
                Content = FormatCalendarDayNumber(day),
                Tag = day,
                Style = dayButtonStyle,
                Width = 36,
                Height = 34,
                Margin = new Thickness(1),
                Padding = new Thickness(0),
                FontSize = 11,
                HorizontalAlignment = HorizontalAlignment.Center,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                Background = isSelected
                    ? accentBrush
                    : isToday
                        ? accentSoftBrush
                        : Brushes.Transparent,
                Foreground = isSelected
                    ? Brushes.White
                    : isCurrentMonth
                        ? textBrush
                        : mutedTextBrush,
                BorderBrush = isSelected || isToday ? accentBrush : borderBrush,
                BorderThickness = isSelected ? new Thickness(0) : new Thickness(1),
                Cursor = System.Windows.Input.Cursors.Hand,
                Focusable = false,
                ToolTip = FormatCalendarTooltip(day)
            };

            dayButton.Click += (_, _) => SelectDueDate(day);
            DueDatePickerDaysGrid.Children.Add(dayButton);
        }
    }

    private void SelectDueDate(DateTime date)
    {
        DueDateInput.Text = FormatDateForInput(date);
        DueDateInput.CaretIndex = DueDateInput.Text.Length;
        _dueDatePickerMonth = GetCalendarMonthStart(date);
        DueDatePopup.IsOpen = false;
    }

    private void DueDateToday_Click(object sender, RoutedEventArgs e)
    {
        SelectDueDate(DateTime.Today);
    }

    private void DueDateTomorrow_Click(object sender, RoutedEventArgs e)
    {
        SelectDueDate(DateTime.Today.AddDays(1));
    }

    private void ClearDueDate_Click(object sender, RoutedEventArgs e)
    {
        DueDateInput.Clear();
        ReminderTimeInput.Clear();
        DueDatePopup.IsOpen = false;
    }

    private bool TryParseDueDate(string input, out DateTime? date)
    {
        date = null;

        var value = NormalizeDateInput(input);
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        switch (value)
        {
            case "today":
            case "امروز":
                date = DateTime.Today;
                return true;

            case "tomorrow":
            case "فردا":
                date = DateTime.Today.AddDays(1);
                return true;

            case "yesterday":
            case "دیروز":
                date = DateTime.Today.AddDays(-1);
                return true;
        }

        if (value.StartsWith("in ", StringComparison.OrdinalIgnoreCase))
        {
            var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 3 &&
                int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var amount) &&
                amount >= 0)
            {
                if (parts[2].StartsWith("day", StringComparison.OrdinalIgnoreCase))
                {
                    date = DateTime.Today.AddDays(amount);
                    return true;
                }

                if (parts[2].StartsWith("week", StringComparison.OrdinalIgnoreCase))
                {
                    date = DateTime.Today.AddDays(amount * 7);
                    return true;
                }
            }
        }

        if (value.StartsWith("next ", StringComparison.OrdinalIgnoreCase))
        {
            var dayName = value[5..].Trim();
            if (Enum.TryParse<DayOfWeek>(dayName, true, out var nextDay))
            {
                date = NextOccurrence(nextDay);
                return true;
            }
        }

        if (Enum.TryParse<DayOfWeek>(value, true, out var day))
        {
            date = NextOccurrence(day);
            return true;
        }

        var persianWeekdayIndex = Array.FindIndex(PersianWeekdayNames,
            name => string.Equals(name, value, StringComparison.Ordinal));
        if (persianWeekdayIndex >= 0)
        {
            date = NextOccurrence((DayOfWeek)persianWeekdayIndex);
            return true;
        }

        if (IsPersianCalendarSelected && TryParsePersianNumericDate(value, out var solarDate))
        {
            date = solarDate;
            return true;
        }

        if (TryParsePersianMonthNameDate(value, out var persianNamedDate))
        {
            date = persianNamedDate;
            return true;
        }

        if (TryParseMonthNameDate(value, out var namedDate))
        {
            date = namedDate;
            return true;
        }

        var formats = new[]
        {
            "yyyy-MM-dd",
            "yyyy/MM/dd",
            "yyyy.MM.dd",
            "dd.MM.yyyy",
            "MM.dd.yyyy",
            "dd/MM/yyyy",
            "MM/dd/yyyy",
            "dd-MM-yyyy",
            "MM-dd-yyyy"
        };

        foreach (var format in formats)
        {
            if (DateTime.TryParseExact(
                    value,
                    format,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var exactDate))
            {
                date = exactDate.Date;
                return true;
            }
        }

        if (DateTime.TryParse(
                value,
                CultureInfo.CurrentCulture,
                DateTimeStyles.AllowWhiteSpaces,
                out var currentCultureDate))
        {
            date = currentCultureDate.Date;
            return true;
        }

        if (DateTime.TryParse(
                value,
                CultureInfo.GetCultureInfo("en-US"),
                DateTimeStyles.AllowWhiteSpaces,
                out var englishDate))
        {
            date = englishDate.Date;
            return true;
        }

        return false;
    }

    private bool TryParsePersianNumericDate(string value, out DateTime? date)
    {
        date = null;
        var parts = value.Split(new[] { '/', '-', '.' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 3 || !parts.All(part => int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out _)))
        {
            return false;
        }

        var numbers = parts.Select(part => int.Parse(part, CultureInfo.InvariantCulture)).ToArray();
        var year = parts[0].Length == 4 ? numbers[0] : numbers[2];
        var month = numbers[1];
        var day = parts[0].Length == 4 ? numbers[2] : numbers[0];
        try
        {
            date = PersianCalendarInstance.ToDateTime(year, month, day, 0, 0, 0, 0).Date;
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    private static bool TryParsePersianMonthNameDate(string value, out DateTime? date)
    {
        date = null;
        var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 2 || parts.Length > 3)
        {
            return false;
        }

        var firstIsDay = int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var firstNumber);
        var secondIsDay = int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var secondNumber);
        if (!firstIsDay && !secondIsDay)
        {
            return false;
        }

        var day = firstIsDay ? firstNumber : secondNumber;
        var monthName = firstIsDay ? parts[1] : parts[0];
        var month = Array.FindIndex(PersianMonthNames, name => string.Equals(name, monthName, StringComparison.Ordinal));
        if (month < 0)
        {
            return false;
        }

        var year = PersianCalendarInstance.GetYear(DateTime.Today);
        if (parts.Length == 3 && !int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out year))
        {
            return false;
        }

        try
        {
            var parsedDate = PersianCalendarInstance.ToDateTime(year, month + 1, day, 0, 0, 0, 0).Date;
            if (parts.Length == 2 && parsedDate < DateTime.Today)
            {
                parsedDate = PersianCalendarInstance.AddYears(parsedDate, 1).Date;
            }

            date = parsedDate;
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    private static bool TryParseMonthNameDate(string value, out DateTime? date)
    {
        date = null;

        var parts = value
            .Replace(",", " ", StringComparison.Ordinal)
            .Replace(" of ", " ", StringComparison.OrdinalIgnoreCase)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (parts.Length < 2 || parts.Length > 3)
        {
            return false;
        }

        static string RemoveOrdinalSuffix(string text)
        {
            if (text.Length < 3)
            {
                return text;
            }

            var suffix = text[^2..];
            if (suffix is "st" or "nd" or "rd" or "th")
            {
                return text[..^2];
            }

            return text;
        }

        var first = RemoveOrdinalSuffix(parts[0]);
        var second = RemoveOrdinalSuffix(parts[1]);

        int day;
        string monthName;
        int year = DateTime.Today.Year;

        if (int.TryParse(first, NumberStyles.Integer, CultureInfo.InvariantCulture, out var firstNumber))
        {
            day = firstNumber;
            monthName = second;

            if (parts.Length == 3 &&
                int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedYear))
            {
                year = parsedYear;
            }
        }
        else if (int.TryParse(second, NumberStyles.Integer, CultureInfo.InvariantCulture, out var secondNumber))
        {
            monthName = first;
            day = secondNumber;

            if (parts.Length == 3 &&
                int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedYear))
            {
                year = parsedYear;
            }
        }
        else
        {
            return false;
        }

        var monthNames = CultureInfo.GetCultureInfo("en-US").DateTimeFormat.MonthNames;

        var month = Array.FindIndex(
            monthNames,
            name => string.Equals(name, monthName, StringComparison.OrdinalIgnoreCase));

        if (month < 0)
        {
            var abbreviatedMonthNames = CultureInfo.GetCultureInfo("en-US").DateTimeFormat.AbbreviatedMonthNames;

            month = Array.FindIndex(
                abbreviatedMonthNames,
                name => string.Equals(name, monthName, StringComparison.OrdinalIgnoreCase));

            if (month < 0)
            {
                return false;
            }
        }

        try
        {
            var parsedDate = new DateTime(year, month + 1, day);

            if (parts.Length == 2 && parsedDate.Date < DateTime.Today)
            {
                parsedDate = parsedDate.AddYears(1);
            }

            date = parsedDate.Date;
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    private static DateTime NextOccurrence(DayOfWeek targetDay)
    {
        var daysAhead = ((int)targetDay - (int)DateTime.Today.DayOfWeek + 7) % 7;
        return DateTime.Today.AddDays(daysAhead == 0 ? 7 : daysAhead);
    }

    private static string NormalizeDateInput(string input)
    {
        var builder = new StringBuilder(input.Trim().ToLowerInvariant());

        for (var i = 0; i < builder.Length; i++)
        {
            builder[i] = builder[i] switch
            {
                '۰' => '0',
                '۱' => '1',
                '۲' => '2',
                '۳' => '3',
                '۴' => '4',
                '۵' => '5',
                '۶' => '6',
                '۷' => '7',
                '۸' => '8',
                '۹' => '9',
                '٠' => '0',
                '١' => '1',
                '٢' => '2',
                '٣' => '3',
                '٤' => '4',
                '٥' => '5',
                '٦' => '6',
                '٧' => '7',
                '٨' => '8',
                '٩' => '9',
                _ => builder[i]
            };
        }

        return builder.ToString();
    }

    private void ReminderCheckBox_PreviewMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is not CheckBox checkBox ||
            checkBox.DataContext is not Reminder reminder)
        {
            return;
        }

        if (!reminder.IsCompleted)
        {
            e.Handled = true;
            ShowCompletionConfirmation(reminder);
        }
    }

    private void ShowCompletionConfirmation(Reminder reminder)
    {
        _pendingCompletionReminder = reminder;
        ConfirmationReminderText.Text = reminder.Title;
        CompletionConfirmationOverlay.Visibility = Visibility.Visible;
    }

    private void CancelCompletionConfirmation_Click(object sender, RoutedEventArgs e)
    {
        _pendingCompletionReminder = null;
        CompletionConfirmationOverlay.Visibility = Visibility.Collapsed;
    }

    private void ConfirmCompletion_Click(object sender, RoutedEventArgs e)
    {
        var reminder = _pendingCompletionReminder;

        _pendingCompletionReminder = null;
        CompletionConfirmationOverlay.Visibility = Visibility.Collapsed;

        if (reminder is null || reminder.IsCompleted)
        {
            return;
        }

        reminder.IsCompleted = true;
        SaveAll();
        RefreshView();
    }
    private void DeleteReminder_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button ||
            button.Tag is not Reminder reminder)
        {
            return;
        }

        var deleteMessage = reminder.IsCompleted
            ? T("Delete this completed reminder?")
            : T("What happened? Got tired already and gave up so quickly?");

        var result = ShowLocalizedMessageBox(
            deleteMessage,
            T("Delete Reminder"),
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        reminder.PropertyChanged -= Reminder_PropertyChanged;
        Reminders.Remove(reminder);
        _ringingAlarmIds.Remove(reminder.Id);
        RefreshAlarmWindow();

        SaveAll();
        RefreshView();
    }

    private MessageBoxResult ShowLocalizedMessageBox(
        string message,
        string caption,
        MessageBoxButton buttons,
        MessageBoxImage image)
    {
        var options = IsPersianLanguage
            ? MessageBoxOptions.RightAlign | MessageBoxOptions.RtlReading
            : MessageBoxOptions.None;

        return MessageBox.Show(this, message, caption, buttons, image, MessageBoxResult.None, options);
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void MaximizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
        UpdateMaximizeButton();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void MainWindow_WindowStateChanged(object? sender, EventArgs e)
    {
        UpdateMaximizeButton();
    }

    private void UpdateMaximizeButton()
    {
        if (MaximizeIcon is null || MaximizeButton is null)
        {
            return;
        }

        var isMaximized = WindowState == WindowState.Maximized;
        MaximizeIcon.Data = Geometry.Parse(isMaximized
            ? "M 6,3 H 13 V 10 H 6 Z M 3,6 H 10 V 13 H 3 Z"
            : "M 3,3 H 13 V 13 H 3 Z");
        MaximizeButton.ToolTip = T(isMaximized ? "Restore Down" : "Maximize");
    }

    private void NewListButton_Click(object sender, RoutedEventArgs e)
    {
        ListsList.SelectedIndex = 0;
        CustomListsList.SelectedItem = null;
        _selectedListId = null;
        PageTitleText.Text = T("All Reminders");
        ShowRemindersView();

        NewListPanel.Visibility = Visibility.Visible;
        NewListInput.Clear();
        NewListInput.Focus();
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        ListsList.SelectedIndex = -1;
        CustomListsList.SelectedItem = null;
        _selectedListId = null;

        ReminderContentPanel.Visibility = Visibility.Collapsed;
        CalendarContentPanel.Visibility = Visibility.Collapsed;
        SettingsContentPanel.Visibility = Visibility.Visible;

        ShowSettingsHome();
        SetSettingsButtonState(true);
    }

    private void OpenThemes_Click(object sender, RoutedEventArgs e)
    {
        SettingsHomePanel.Visibility = Visibility.Collapsed;
        CalendarPickerPanel.Visibility = Visibility.Collapsed;
        LanguagePickerPanel.Visibility = Visibility.Collapsed;
        AlarmPickerPanel.Visibility = Visibility.Collapsed;
        NotificationPickerPanel.Visibility = Visibility.Collapsed;
        ThemePickerPanel.Visibility = Visibility.Visible;
        RefreshThemeCardSelection();
    }

    private void OpenCalendar_Click(object sender, RoutedEventArgs e)
    {
        SettingsHomePanel.Visibility = Visibility.Collapsed;
        ThemePickerPanel.Visibility = Visibility.Collapsed;
        LanguagePickerPanel.Visibility = Visibility.Collapsed;
        AlarmPickerPanel.Visibility = Visibility.Collapsed;
        NotificationPickerPanel.Visibility = Visibility.Collapsed;
        CalendarPickerPanel.Visibility = Visibility.Visible;
        RefreshCalendarCardSelection();
    }

    private void OpenLanguage_Click(object sender, RoutedEventArgs e)
    {
        SettingsHomePanel.Visibility = Visibility.Collapsed;
        ThemePickerPanel.Visibility = Visibility.Collapsed;
        CalendarPickerPanel.Visibility = Visibility.Collapsed;
        AlarmPickerPanel.Visibility = Visibility.Collapsed;
        NotificationPickerPanel.Visibility = Visibility.Collapsed;
        LanguagePickerPanel.Visibility = Visibility.Visible;
        UpdateLanguagePickerLayout();
        RefreshLanguageCardSelection();
    }

    private void OpenNotificationSettings_Click(object sender, RoutedEventArgs e)
    {
        SettingsHomePanel.Visibility = Visibility.Collapsed;
        ThemePickerPanel.Visibility = Visibility.Collapsed;
        CalendarPickerPanel.Visibility = Visibility.Collapsed;
        LanguagePickerPanel.Visibility = Visibility.Collapsed;
        AlarmPickerPanel.Visibility = Visibility.Collapsed;
        NotificationPickerPanel.Visibility = Visibility.Visible;
        RefreshNotificationSoundSelection();
    }

    private void NotificationSoundOption_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not string soundId ||
            !NotificationSoundIds.Contains(soundId, StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        _selectedNotificationSoundId = soundId;
        RefreshNotificationSoundSelection();
        UpdateCurrentNotificationSoundLabel();
        SaveAll();
        _alarmSoundLibrary.PlayNotification(_selectedNotificationSoundId);
    }

    private void RefreshNotificationSoundSelection()
    {
        SetSoundCardState(NotificationSoundAuroraCard, _selectedNotificationSoundId, "aurora");
        SetSoundCardState(NotificationSoundPulseCard, _selectedNotificationSoundId, "pulse");
        SetSoundCardState(NotificationSoundDigitalCard, _selectedNotificationSoundId, "digital");
        SetSoundCardState(NotificationSoundBloomCard, _selectedNotificationSoundId, "bloom");
        SetSoundCardState(NotificationSoundOrbitCard, _selectedNotificationSoundId, "orbit");
        SetSoundCardState(NotificationSoundSignalCard, _selectedNotificationSoundId, "signal");
    }

    private void OpenAlarmSettings_Click(object sender, RoutedEventArgs e)
    {
        SettingsHomePanel.Visibility = Visibility.Collapsed;
        ThemePickerPanel.Visibility = Visibility.Collapsed;
        CalendarPickerPanel.Visibility = Visibility.Collapsed;
        LanguagePickerPanel.Visibility = Visibility.Collapsed;
        NotificationPickerPanel.Visibility = Visibility.Collapsed;
        AlarmPickerPanel.Visibility = Visibility.Visible;
        RefreshAlarmSoundSelection();
    }

    private void AlarmSoundOption_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not string soundId ||
            !AlarmSoundIds.Contains(soundId, StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        _selectedAlarmSoundId = soundId;
        RefreshAlarmSoundSelection();
        UpdateCurrentAlarmSoundLabel();
        SaveAll();

        if (_ringingAlarmIds.Count > 0)
        {
            PlaySelectedAlarmSound();
        }
        else
        {
            _alarmSoundLibrary.PlayAlarm(soundId);
        }
    }

    private void RefreshAlarmSoundSelection()
    {
        SetSoundCardState(AlarmSoundGrandCard, _selectedAlarmSoundId, "grand");
        SetSoundCardState(AlarmSoundClassicCard, _selectedAlarmSoundId, "classic");
        SetSoundCardState(AlarmSoundSereneCard, _selectedAlarmSoundId, "serene");
        SetSoundCardState(AlarmSoundCrescendoCard, _selectedAlarmSoundId, "crescendo");
        SetSoundCardState(AlarmSoundCelesteCard, _selectedAlarmSoundId, "celeste");
        SetSoundCardState(AlarmSoundDeepCard, _selectedAlarmSoundId, "deep");
    }

    private void SetSoundCardState(Button button, string selectedSoundId, string soundId)
    {
        var selected = selectedSoundId.Equals(soundId, StringComparison.OrdinalIgnoreCase);
        button.BorderBrush = (Brush)FindResource(selected ? "AccentBrush" : "BorderBrush");
        button.BorderThickness = new Thickness(selected ? 2 : 1);
        button.Background = (Brush)FindResource(selected ? "AccentSoftBrush" : "SurfaceSoftBrush");
    }

    private void UpdateCurrentNotificationSoundLabel()
    {
        var name = _selectedNotificationSoundId switch
        {
            "pulse" => "Pulse",
            "digital" => "Digital",
            "bloom" => "Bloom",
            "orbit" => "Orbit",
            "signal" => "Signal",
            _ => "Aurora"
        };
        CurrentNotificationSoundText.Text = T(name);
    }

    private void UpdateCurrentAlarmSoundLabel()
    {
        var name = _selectedAlarmSoundId switch
        {
            "classic" => "Classic",
            "serene" => "Serenity",
            "crescendo" => "Crescendo",
            "celeste" => "Celeste",
            "deep" => "Deep Resonance",
            _ => "Grand Bell"
        };
        CurrentAlarmSoundText.Text = T(name);
    }

    private void BackToSettings_Click(object sender, RoutedEventArgs e)
    {
        ShowSettingsHome();
    }

    private void ShowSettingsHome()
    {
        SettingsHomePanel.Visibility = Visibility.Visible;
        ThemePickerPanel.Visibility = Visibility.Collapsed;
        CalendarPickerPanel.Visibility = Visibility.Collapsed;
        LanguagePickerPanel.Visibility = Visibility.Collapsed;
        AlarmPickerPanel.Visibility = Visibility.Collapsed;
        NotificationPickerPanel.Visibility = Visibility.Collapsed;
        UpdateCurrentThemeLabel();
        UpdateCurrentCalendarLabel();
        UpdateCurrentNotificationSoundLabel();
        UpdateCurrentAlarmSoundLabel();
    }

    private void UpdateCurrentThemeLabel()
    {
        var themeName = _selectedThemeId switch
        {
            "graphite-dark" => "Graphite Dark",
            "rose-quartz" => "Rose Quartz",
            "midnight-indigo" => "Midnight Indigo",
            "warm-sand" => "Warm Sand",
            _ => "Professional Light"
        };
        CurrentThemeText.Text = IsPersianLanguage ? T(themeName) : themeName.ToUpperInvariant();
    }

    private void UpdateCurrentCalendarLabel()
    {
        CurrentCalendarText.Text = T(_selectedCalendarSystemId == "persian" ? "Persian calendar" : "Gregorian");
    }

    private void CalendarOption_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not string calendarSystemId ||
            !IsSupportedCalendarSystem(calendarSystemId))
        {
            return;
        }

        _selectedCalendarSystemId = calendarSystemId;
        _calendarMonth = GetCalendarMonthStart(DateTime.Today);
        _selectedCalendarDate = DateTime.Today;
        RefreshCalendarCardSelection();
        UpdateCurrentCalendarLabel();
        RefreshCalendar();
        RefreshDueDatePicker();
        SaveAll();
    }

    private void RefreshCalendarCardSelection()
    {
        SetCalendarCardState(CalendarCardGregorian, "gregorian");
        SetCalendarCardState(CalendarCardPersian, "persian");
    }

    private void SetCalendarCardState(Button button, string calendarSystemId)
    {
        var selected = _selectedCalendarSystemId.Equals(calendarSystemId, StringComparison.OrdinalIgnoreCase);
        button.BorderBrush = (Brush)FindResource(selected ? "AccentBrush" : "BorderBrush");
        button.BorderThickness = new Thickness(selected ? 2 : 1);
        button.Background = (Brush)FindResource(selected ? "AccentSoftBrush" : "SurfaceSoftBrush");
    }

    private void ThemeOption_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not string themeId ||
            !ThemePalettes.ContainsKey(themeId))
        {
            return;
        }

        _selectedThemeId = themeId;
        ApplyTheme(_selectedThemeId);
        RefreshThemeCardSelection();
        UpdateCurrentThemeLabel();
        SaveAll();
    }

    private void RefreshThemeCardSelection()
    {
        SetThemeCardState(ThemeCardProfessional, "professional-light");
        SetThemeCardState(ThemeCardGraphite, "graphite-dark");
        SetThemeCardState(ThemeCardRose, "rose-quartz");
        SetThemeCardState(ThemeCardIndigo, "midnight-indigo");
        SetThemeCardState(ThemeCardSand, "warm-sand");
    }

    private void SetThemeCardState(Button button, string themeId)
    {
        var selected = _selectedThemeId.Equals(themeId, StringComparison.OrdinalIgnoreCase);
        button.BorderBrush = (Brush)FindResource(selected ? "AccentBrush" : "BorderBrush");
        button.BorderThickness = new Thickness(selected ? 2 : 1);
        button.Background = (Brush)FindResource(selected ? "AccentSoftBrush" : "SurfaceSoftBrush");
    }

    private void SetSettingsButtonState(bool selected)
    {
        SettingsButton.Tag = selected ? "Active" : null;
    }

    private static Color ParseThemeColor(string hex)
    {
        var value = hex.TrimStart('#');
        return Color.FromRgb(
            Convert.ToByte(value.Substring(0, 2), 16),
            Convert.ToByte(value.Substring(2, 2), 16),
            Convert.ToByte(value.Substring(4, 2), 16));
    }

    private void SetThemeBrush(string key, string hex)
    {
        var brush = new SolidColorBrush(ParseThemeColor(hex));
        if (brush.CanFreeze)
        {
            brush.Freeze();
        }

        Resources[key] = brush;

        // Separate notification windows resolve their theme from application resources.
        if (Application.Current is { } application)
        {
            application.Resources[key] = brush;
        }
    }

    private void ApplyTheme(string themeId)
    {
        if (!ThemePalettes.TryGetValue(themeId, out var palette))
        {
            palette = ThemePalettes[DefaultThemeId];
        }

        SetThemeBrush("AccentBrush", palette.Accent);
        SetThemeBrush("AccentHoverBrush", palette.AccentHover);
        SetThemeBrush("AccentSoftBrush", palette.AccentSoft);
        SetThemeBrush("WindowBackgroundBrush", palette.WindowBackground);
        SetThemeBrush("SurfaceBrush", palette.Surface);
        SetThemeBrush("SurfaceSoftBrush", palette.SurfaceSoft);
        SetThemeBrush("ContentSoftBrush", palette.ContentSoft);
        SetThemeBrush("BorderBrush", palette.Border);
        SetThemeBrush("InputBorderBrush", palette.InputBorder);
        SetThemeBrush("HoverSurfaceBrush", palette.HoverSurface);
        SetThemeBrush("PrimaryTextBrush", palette.PrimaryText);
        SetThemeBrush("TextBrush", palette.Text);
        SetThemeBrush("BodyTextBrush", palette.BodyText);
        SetThemeBrush("SecondaryTextBrush", palette.SecondaryText);
        SetThemeBrush("MutedTextBrush", palette.MutedText);
        SetThemeBrush("SubtleTextBrush", palette.SubtleText);
    }



    private void CreateList_Click(object sender, RoutedEventArgs e)
    {
        var name = NewListInput.Text.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            NewListInput.Focus();
            return;
        }

        if (CustomLists.Any(x =>
                x.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            ShowLocalizedMessageBox(
                T("A list with this name already exists."),
                T("Simple Reminders"),
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            NewListInput.Focus();
            return;
        }

        var list = new ReminderList
        {
            Name = name
        };

        CustomLists.Add(list);
        SaveAll();

        NewListPanel.Visibility = Visibility.Collapsed;
        NewListInput.Clear();

        CustomListsList.SelectedItem = list;
        RefreshView();
    }

    private void CancelNewList_Click(object sender, RoutedEventArgs e)
    {
        NewListPanel.Visibility = Visibility.Collapsed;
        NewListInput.Clear();
    }

    private void DeleteList_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem menuItem ||
            menuItem.DataContext is not ReminderList list)
        {
            return;
        }

        var deleteListMessage = IsPersianLanguage
            ? $"فهرست «{list.Name}» حذف شود؟ یادآورهای داخل آن به «همهٔ یادآورها» منتقل می‌شوند."
            : $"Delete the list \"{list.Name}\"? Reminders inside it will be kept in All Reminders.";

        var result = ShowLocalizedMessageBox(
            deleteListMessage,
            T("Delete List"),
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        var wasSelected = _selectedListId == list.Id;

        foreach (var reminder in Reminders.Where(
                     r => r.ListId == list.Id.ToString()))
        {
            reminder.ListId = null;
        }

        CustomLists.Remove(list);
        SaveAll();

        if (wasSelected)
        {
            _selectedListId = null;
            ListsList.SelectedIndex = 0;
            PageTitleText.Text = T("All Reminders");
        }

        RefreshView();
    }

    private void ListsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ListsList.SelectedIndex == 0)
        {
            _selectedListId = null;
            PageTitleText.Text = T("All Reminders");
            CustomListsList.SelectedItem = null;
            ShowRemindersView();
            RefreshView();
            return;
        }

        CustomListsList.SelectedItem = null;

        if (ListsList.SelectedIndex == 1)
        {
            ShowCalendarView();
        }
    }
    private void CustomListsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CustomListsList.SelectedItem is not ReminderList list)
        {
            return;
        }

        _selectedListId = list.Id;
        PageTitleText.Text = list.Name;
        ListsList.SelectedIndex = -1;

        ShowRemindersView();
        RefreshView();
    }

    private void ShowRemindersView()
    {
        ReminderContentPanel.Visibility = Visibility.Visible;
        CalendarContentPanel.Visibility = Visibility.Collapsed;
        SettingsContentPanel.Visibility = Visibility.Collapsed;
        SetSettingsButtonState(false);
    }
    private void ShowCalendarView()
    {
        ReminderContentPanel.Visibility = Visibility.Collapsed;
        CalendarContentPanel.Visibility = Visibility.Visible;
        SettingsContentPanel.Visibility = Visibility.Collapsed;
        SetSettingsButtonState(false);

        _calendarMonth = GetCalendarMonthStart(DateTime.Today);
        _selectedCalendarDate = DateTime.Today;

        RefreshCalendar();
    }
    private void SaveAll()
    {
        _storage.Save(Reminders, CustomLists, _selectedThemeId, _selectedCalendarSystemId, _selectedLanguageId,
            _selectedNotificationSoundId, _selectedAlarmSoundId);
    }

    private sealed record ThemePalette(
        string Accent,
        string AccentHover,
        string AccentSoft,
        string WindowBackground,
        string Surface,
        string SurfaceSoft,
        string ContentSoft,
        string Border,
        string InputBorder,
        string HoverSurface,
        string PrimaryText,
        string Text,
        string BodyText,
        string SecondaryText,
        string MutedText,
        string SubtleText);
}
