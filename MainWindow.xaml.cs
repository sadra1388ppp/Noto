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
using SimpleReminders.Models;

namespace SimpleReminders;

public partial class MainWindow : Window, INotifyPropertyChanged
{
    private readonly ReminderStorage _storage = new();
    private readonly ICollectionView _reminderView;
    private const string DefaultThemeId = "warm-sand";
    private string _selectedThemeId = DefaultThemeId;
    private string _calendarType = "jalali";
    private string _language = "fa";
    private readonly PersianCalendar _persianCalendar = new();
    private readonly Dictionary<TextBlock, string> _sourceTextBlocks = new();
    private readonly Dictionary<TextBlock, string> _lastAppliedTextBlockValues = new();
    private readonly Dictionary<ContentControl, string> _sourceContentControls = new();
    private readonly Dictionary<ContentControl, string> _lastAppliedContentValues = new();
    private readonly Dictionary<FrameworkElement, string> _sourceToolTips = new();
    private readonly Dictionary<FrameworkElement, string> _lastAppliedToolTipValues = new();
    private readonly Dictionary<FrameworkElement, HorizontalAlignment> _sourceHorizontalAlignments = new();
    private readonly Dictionary<Control, HorizontalAlignment> _sourceHorizontalContentAlignments = new();
    private readonly Dictionary<TextBlock, TextAlignment> _sourceTextBlockAlignments = new();
    private readonly Dictionary<FrameworkElement, Thickness> _sourceMargins = new();
    private readonly Dictionary<Control, Thickness> _sourceControlPaddings = new();
    private readonly Dictionary<Control, Thickness> _sourceControlBorderThicknesses = new();
    private readonly Dictionary<Border, Thickness> _sourceBorderPaddings = new();
    private readonly Dictionary<Border, Thickness> _sourceBorderThicknesses = new();
    private bool _languageDirectionRefreshQueued;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string CompletedLabel => _language == "fa" ? "انجام‌شده" : "Completed";
    public string PendingLabel => _language == "fa" ? "در انتظار" : "Pending";

    public ObservableCollection<Reminder> Reminders { get; } = [];
    public ObservableCollection<ReminderList> CustomLists { get; } = [];
    public ObservableCollection<Reminder> CalendarDayReminders { get; } = [];
    private Guid? _selectedListId;
    private Reminder? _pendingCompletionReminder;
    private DateTime _dueDateCalendarMonth = DateTime.Today;
    private DateTime? _dueDateCalendarSelectedDate;
    private DateTime _calendarMonth = DateTime.Today;
    private DateTime _selectedCalendarDate = DateTime.Today;

    private static readonly IReadOnlyDictionary<string, string> PersianTranslations =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["REMINDERS"] = "یادآورها",
            ["Reminders"] = "یادآورها",
            ["All Reminders"] = "همه یادآورها",
            ["Calendar"] = "تقویم",
            ["＋  New List"] = "＋  فهرست جدید",
            ["MY LISTS"] = "فهرست‌های من",
            ["Delete List"] = "حذف فهرست",
            ["No custom lists"] = "فهرست سفارشی وجود ندارد",
            ["Save"] = "ذخیره",
            ["⚙  Settings"] = "⚙  تنظیمات",
            ["Everything you want to remember, in one place."] = "همه چیزهایی که می‌خواهید به خاطر بسپارید، یک‌جا.",
            ["Reminder title"] = "عنوان یادآور",
            ["Choose date"] = "انتخاب تاریخ",
            ["Choose a date from the calendar"] = "یک تاریخ از تقویم انتخاب کنید",
            ["Choose a due date"] = "انتخاب موعد",
            ["Today"] = "امروز",
            ["Tomorrow"] = "فردا",
            ["Clear"] = "پاک کردن",
            ["Add Reminder"] = "افزودن یادآور",
            ["Delete reminder"] = "حذف یادآور",
            ["No reminders"] = "یادآوری وجود ندارد",
            ["Add your first reminder above."] = "اولین یادآور خود را از بالا اضافه کنید.",
            ["MONTH VIEW"] = "نمای ماه",
            ["SELECTED DAY"] = "روز انتخاب‌شده",
            ["Your plan for this day"] = "برنامه شما برای این روز",
            ["Completed"] = "انجام‌شده",
            ["Pending"] = "در انتظار",
            ["Nothing scheduled for this day."] = "برای این روز چیزی برنامه‌ریزی نشده است.",
            ["Settings"] = "تنظیمات",
            ["Open theme settings"] = "تنظیمات پوسته",
            ["Open calendar settings"] = "تنظیمات تقویم",
            ["Open language settings"] = "تنظیمات زبان",
            ["Gregorian"] = "میلادی",
            ["Theme"] = "پوسته",
            ["Choose the colors and mood of Noto."] = "رنگ و ظاهر نوتو را انتخاب کنید.",
            ["Gregorian Calendar"] = "تقویم میلادی",
            ["Gregorian calendar"] = "تقویم میلادی",
            ["Solar Hijri Calendar"] = "تقویم شمسی",
            ["Jalali calendar"] = "تقویم شمسی",
            ["Language"] = "زبان",
            ["English"] = "انگلیسی",
            ["Persian"] = "فارسی",
            ["‹  Settings"] = "تنظیمات  ›",
            ["Choose the look that works best for you."] = "ظاهر دلخواه خود را انتخاب کنید.",
            ["Professional Light"] = "روشن حرفه‌ای",
            ["Clean and balanced"] = "ساده و متعادل",
            ["Graphite Dark"] = "ذغالی تیره",
            ["Focused dark mode"] = "حالت تیره",
            ["Rose Quartz"] = "رز کوارتز",
            ["Soft rose and blush"] = "صورتی ملایم",
            ["Midnight Indigo"] = "نیلی نیمه‌شب",
            ["Deep indigo tones"] = "طیف نیلی عمیق",
            ["Warm Sand"] = "شن گرم",
            ["Warm neutral palette"] = "رنگ‌های گرم و خنثی",
            ["Your choice is saved automatically."] = "انتخاب شما به‌صورت خودکار ذخیره می‌شود.",
            ["One quick question"] = "یک سؤال کوتاه",
            ["Did you actually finish this, or are you trying to fool me?"] = "واقعاً این کار را تمام کردی یا می‌خواهی من را گول بزنی؟",
            ["This reminder will be marked as completed."] = "این یادآور تکمیل‌شده علامت‌گذاری می‌شود.",
            ["Not yet"] = "هنوز نه",
            ["Yes, complete"] = "بله، تکمیل شد",
            ["Plan ahead, see your workload, and jump between dates with ease."] = "برنامه‌ریزی کنید، یادآورها را ببینید و به‌آسانی بین تاریخ‌ها جابه‌جا شوید.",
            ["Choose how dates are displayed."] = "نوع تقویم مورد استفاده را انتخاب کنید.",
            ["Choose the app display language."] = "زبان نمایش برنامه را انتخاب کنید.",
            ["Choose the calendar system used in Noto."] = "تقویم مورد استفاده در نوتو را انتخاب کنید.",
            ["January to December"] = "از ژانویه تا دسامبر",
            ["Farvardin to Esfand"] = "از فروردین تا اسفند",
            ["Choose the language used across Noto."] = "زبان نمایش بخش‌های مختلف نوتو را انتخاب کنید.",
            ["English interface"] = "رابط کاربری انگلیسی",
            ["Persian interface"] = "رابط کاربری فارسی",
            ["No reminders scheduled"] = "برای این روز یادآوری‌ای ثبت نشده است",
            ["scheduled"] = "زمان‌بندی‌شده",
            ["Minimize"] = "کوچک‌کردن",
            ["Maximize"] = "بزرگ‌کردن",
            ["Restore Down"] = "بازگردانی",
            ["Close"] = "بستن",
            ["Type a date, for example: tomorrow, Oct 12, or 12/10/2026"] = "تاریخ را وارد کنید؛ مثلاً فردا، ۱۲ اکتبر یا ۱۴۰۵/۰۷/۲۰",
            [@"I couldn't understand that date. Try something like ""tomorrow"", ""12 of November"", ""Oct 12"", or ""12/10/2026""."] = "این تاریخ قابل تشخیص نیست. نمونه‌هایی مانند tomorrow، ۱۲ نوامبر یا ۱۴۰۵/۰۷/۲۰ را امتحان کنید.",
            ["Invalid Due Date"] = "تاریخ نامعتبر",
            ["Delete this completed reminder?"] = "این یادآور انجام‌شده حذف شود؟",
            ["What happened? Got tired already and gave up so quickly?"] = "چه اتفاقی افتاد؟ این‌قدر زود منصرف شدی؟",
            ["A list with this name already exists."] = "فهرستی با این نام از قبل وجود دارد.",
            ["GRAPHITE DARK"] = "ذغالی تیره",
            ["About"] = "درباره",
            ["About Noto"] = "درباره نوتو",
            ["Learn more about Noto."] = "اطلاعات بیشتر درباره نوتو.",
            ["Noto helps you keep everyday tasks in one place."] = "نوتو کمک می‌کند کارهای روزمره‌تان را در یک مکان نگه دارید.",
            ["ROSE QUARTZ"] = "رز کوارتز",
            ["MIDNIGHT INDIGO"] = "نیلی نیمه‌شب",
            ["WARM SAND"] = "شن گرم",
            ["PROFESSIONAL LIGHT"] = "روشن حرفه‌ای"
        };

    // Some controls may be materialized after Persian translation has already
    // been applied. Keep a reverse lookup so those captured Persian labels can
    // still be restored to English when the user switches the language.
    private static readonly IReadOnlyDictionary<string, string> EnglishTranslations =
        PersianTranslations
            .GroupBy(entry => entry.Value, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.First().Key,
                StringComparer.Ordinal);

    private static readonly IReadOnlyDictionary<string, ThemePalette> ThemePalettes =
        new Dictionary<string, ThemePalette>(StringComparer.OrdinalIgnoreCase)
        {
            ["graphite-dark"] = new(
                "#E879A9", "#D95E91", "#48283A",
                "#0D1218", "#151C25", "#1B2531", "#111922",
                "#2A3746", "#3B4A5C", "#202C39",
                "#F4F7FB", "#E3EAF3", "#C6D0DD", "#A1AFBF", "#8494A6", "#718195"),

            ["rose-quartz"] = new(
                "#D46A98", "#BF527F", "#FBE5EE",
                "#FBF5F8", "#FFFFFF", "#FFF9FC", "#FCF2F6",
                "#EBD9E2", "#DEC6D2", "#F7EAF0",
                "#30212A", "#44313B", "#57414D", "#765F6A", "#947F89", "#A28E98"),

            ["warm-sand"] = new(
                "#B47B45", "#996438", "#F2E4D0",
                "#F5F0E8", "#FFFCF7", "#FBF6EE", "#F6F0E7",
                "#E7DCCB", "#D7C8B3", "#F0E7DA",
                "#2D261F", "#40372E", "#574B3F", "#756657", "#968675", "#A79786")
        };

    public MainWindow()
    {
        InitializeComponent();
        CaptureOriginalLanguageText();
        Loaded += MainWindow_Loaded;

        _reminderView = CollectionViewSource.GetDefaultView(Reminders);
        _reminderView.Filter = FilterReminder;

        LoadData();
        ApplyTheme(_selectedThemeId);
        RefreshThemeCardSelection();

        ReminderList.ItemsSource = _reminderView;
        CustomListsList.ItemsSource = CustomLists;
        CalendarRemindersList.ItemsSource = CalendarDayReminders;

        ListsList.SelectedIndex = 0;
        ShowRemindersView();
        RefreshView();
        ApplyLanguage();
        UpdateSettingsSelectionLabels();
        RefreshCalendarTypeSelection();
        RefreshLanguageSelection();
        RefreshCalendar();
    }
    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        // Templates and popup controls are fully materialized only after the
        // window is loaded. Capture and localize them once they exist.
        CaptureOriginalLanguageText();
        ApplyLanguage();
        UpdateSettingsSelectionLabels();
        RefreshCalendarTypeSelection();
        RefreshLanguageSelection();
        RefreshCalendar();
    }

    private void LoadData()
    {
        var data = _storage.Load();
        var preferences = _storage.LoadPreferences();

        // Preferences are stored independently from reminders so later data
        // updates cannot accidentally replace the user's selected settings.
        var storedThemeId = string.IsNullOrWhiteSpace(preferences?.ThemeId)
            ? data.ThemeId
            : preferences!.ThemeId;
        var storedCalendarType = string.IsNullOrWhiteSpace(preferences?.CalendarType)
            ? data.CalendarType
            : preferences!.CalendarType;
        var storedLanguage = string.IsNullOrWhiteSpace(preferences?.Language)
            ? data.Language
            : preferences!.Language;

        _calendarType = NormalizeCalendarType(storedCalendarType);
        _language = NormalizeLanguage(storedLanguage);
        _calendarMonth = GetCalendarMonthStart(DateTime.Today);
        _dueDateCalendarMonth = GetCalendarMonthStart(DateTime.Today);
        var shouldUseNewDefault =
            string.IsNullOrWhiteSpace(storedThemeId) ||
            !ThemePalettes.ContainsKey(storedThemeId);

        _selectedThemeId = shouldUseNewDefault
            ? DefaultThemeId
            : storedThemeId!;

        foreach (var reminder in data.Reminders)
        {
            AddReminderToCollection(reminder);
        }

        foreach (var list in data.Lists)
        {
            CustomLists.Add(list);
        }

        // Migrate existing installations and normalize preferences on startup.
        _storage.SavePreferences(_selectedThemeId, _calendarType, _language);
        if (shouldUseNewDefault)
        {
            SaveAll();
        }
    }

    private static string NormalizeLanguage(string? language)
    {
        return language?.Trim().ToLowerInvariant() switch
        {
            "fa" or "fa-ir" => "fa",
            "en" or "en-us" => "en",
            _ => "fa"
        };
    }

    private static string NormalizeCalendarType(string? calendarType)
    {
        return calendarType?.Trim().ToLowerInvariant() switch
        {
            "gregorian" => "gregorian",
            "jalali" => "jalali",
            _ => "jalali"
        };
    }

    private void MainWindow_Closing(object? sender, CancelEventArgs e)
    {
        SaveAll();
    }

    private void AddReminderToCollection(Reminder reminder)
    {
        reminder.PropertyChanged += Reminder_PropertyChanged;
        reminder.FormattedDueDate = reminder.DueDate.HasValue
            ? FormatDueDate(reminder.DueDate.Value)
            : string.Empty;
        Reminders.Add(reminder);
    }

    private void Reminder_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // This is a presentation-only value and must not trigger disk writes.
        if (e.PropertyName == nameof(Reminder.FormattedDueDate))
        {
            return;
        }

        if (sender is Reminder reminder && e.PropertyName == nameof(Reminder.DueDate))
        {
            reminder.FormattedDueDate = reminder.DueDate.HasValue
                ? FormatDueDate(reminder.DueDate.Value)
                : string.Empty;
        }

        _storage.Save(Reminders, CustomLists, _selectedThemeId, _calendarType, _language);

        if (e.PropertyName == nameof(Reminder.IsCompleted) ||
            e.PropertyName == nameof(Reminder.DueDate))
        {
            _reminderView.Refresh();
            RefreshView();

            if (CalendarContentPanel.Visibility == Visibility.Visible)
            {
                RefreshCalendar();
            }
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

        ReminderCountText.Text = FormatCalendarNumber(visibleCount);
        SidebarAllCountText.Text = FormatCalendarNumber(Reminders.Count);

        EmptyStatePanel.Visibility = visibleCount == 0
            ? Visibility.Visible
            : Visibility.Collapsed;

        NoListsText.Visibility = CustomLists.Count == 0
            ? Visibility.Visible
            : Visibility.Collapsed;

        ApplyDirectionalLayout(RootLayout,
            _language == "fa" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight);
        if (DueDatePopup.Child is DependencyObject popupRoot)
        {
            ApplyDirectionalLayout(popupRoot,
                _language == "fa" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight);
        }
    }

    private void RefreshCalendar()
    {
        var displayYear = _calendarType == "jalali" ? _persianCalendar.GetYear(_calendarMonth) : _calendarMonth.Year;
        var displayMonth = _calendarType == "jalali" ? _persianCalendar.GetMonth(_calendarMonth) : _calendarMonth.Month;
        CalendarMonthText.Text = _calendarType == "jalali"
            ? $"{GetJalaliMonthName(displayMonth)} {FormatCalendarNumber(displayYear)}"
            : FormatGregorianMonthYear(_calendarMonth);
        var monthReminderCount = Reminders.Count(r => r.DueDate.HasValue &&
            (_calendarType == "jalali"
                ? _persianCalendar.GetYear(r.DueDate.Value) == displayYear && _persianCalendar.GetMonth(r.DueDate.Value) == displayMonth
                : r.DueDate.Value.Year == displayYear && r.DueDate.Value.Month == displayMonth));
        CalendarMonthSummaryText.Text = _language == "fa"
            ? $"{FormatCalendarNumber(monthReminderCount)} یادآور در این ماه"
            : $"{monthReminderCount} reminder{(monthReminderCount == 1 ? "" : "s")} scheduled";
        CalendarDaysGrid.Children.Clear();

        var monthStart = GetCalendarMonthStart(_calendarMonth);
        var firstVisibleDay = _calendarType == "jalali"
            ? monthStart.AddDays(-(((int)monthStart.DayOfWeek + 1) % 7))
            : monthStart.AddDays(-(int)monthStart.DayOfWeek);
        UpdateCalendarWeekdayLabels();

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
            var isCurrentMonth = _calendarType == "jalali"
                ? _persianCalendar.GetYear(day) == displayYear && _persianCalendar.GetMonth(day) == displayMonth
                : day.Year == displayYear && day.Month == displayMonth;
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
                Text = FormatCalendarNumber(
                    _calendarType == "jalali"
                        ? _persianCalendar.GetDayOfMonth(day)
                        : day.Day),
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

            var dayToolTip = reminders.Count == 0
                ? FormatDueDate(day)
                : _language == "fa"
                    ? $"{FormatDueDate(day)} • {FormatCalendarNumber(reminders.Count)} یادآور"
                    : $"{FormatDueDate(day)} • {reminders.Count} reminder{(reminders.Count == 1 ? "" : "s")}";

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
                ToolTip = dayToolTip
            };

            dayButton.Click += (_, _) =>
            {
                _selectedCalendarDate = day;
                RefreshCalendar();
            };

            CalendarDaysGrid.Children.Add(dayButton);
        }

        RefreshCalendarDayDetails();
        ApplyDirectionalLayout(CalendarContentPanel,
            _language == "fa" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight);
    }

    private void RefreshCalendarDayDetails()
    {
        var reminders = Reminders
            .Where(r => r.DueDate?.Date == _selectedCalendarDate.Date)
            .OrderBy(r => r.IsCompleted)
            .ThenBy(r => r.CreatedAt)
            .ToList();

        CalendarSelectedDateText.Text = _selectedCalendarDate.Date == DateTime.Today
            ? (_language == "fa" ? "امروز" : "Today")
            : FormatDueDate(_selectedCalendarDate);
        CalendarSelectedCountText.Text = FormatCalendarNumber(reminders.Count);
        var completedCount = reminders.Count(r => r.IsCompleted);
        var pendingCount = reminders.Count - completedCount;
        CalendarSelectedMetaText.Text = reminders.Count == 0
            ? (_language == "fa" ? "برای این روز یادآوری‌ای ثبت نشده است" : "No reminders scheduled")
            : _language == "fa"
                ? $"{FormatCalendarNumber(completedCount)} انجام‌شده · {FormatCalendarNumber(pendingCount)} در انتظار"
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
        _calendarMonth = _calendarType == "jalali"
            ? _persianCalendar.ToDateTime(_persianCalendar.GetYear(DateTime.Today), _persianCalendar.GetMonth(DateTime.Today), 1, 0, 0, 0, 0)
            : new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        _selectedCalendarDate = DateTime.Today;
        RefreshCalendar();
    }

    private void PreviousMonth_Click(object sender, RoutedEventArgs e)
    {
        _calendarMonth = _calendarType == "jalali" ? _persianCalendar.AddMonths(_calendarMonth, -1) : _calendarMonth.AddMonths(-1);
        RefreshCalendar();
    }

    private void NextMonth_Click(object sender, RoutedEventArgs e)
    {
        _calendarMonth = _calendarType == "jalali" ? _persianCalendar.AddMonths(_calendarMonth, 1) : _calendarMonth.AddMonths(1);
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
                MessageBox.Show(
                    TranslateText("I couldn't understand that date. Try something like \"tomorrow\", \"12 of November\", \"Oct 12\", or \"12/10/2026\"."),
                    TranslateText("Invalid Due Date"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                DueDateInput.Focus();
                return;
            }
        }

        var reminder = new Reminder
        {
            Title = title,
            DueDate = dueDate,
            ListId = _selectedListId?.ToString()
        };

        AddReminderToCollection(reminder);
        SaveAll();

        ReminderInput.Clear();
        _dueDateCalendarSelectedDate = null;
        _dueDateCalendarMonth = GetCalendarMonthStart(DateTime.Today);
        RefreshDueDateCalendar();
        DueDateInput.Clear();
        DueDatePopup.IsOpen = false;
        ReminderInput.Focus();

        RefreshView();
    }

    private void DueDateInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        var input = DueDateInput.Text;
        DueDatePlaceholderText.Visibility = string.IsNullOrWhiteSpace(input)
            ? Visibility.Visible
            : Visibility.Collapsed;

        // Keep the selected value as a DateTime, independent from the text
        // format currently shown in the input.
        if (string.IsNullOrWhiteSpace(input))
        {
            _dueDateCalendarSelectedDate = null;
        }
        else if (TryParseDueDate(input, out var parsedDate))
        {
            _dueDateCalendarSelectedDate = parsedDate?.Date;
        }
        else
        {
            _dueDateCalendarSelectedDate = null;
        }
    }

    private void DueDateInput_LostFocus(object sender, RoutedEventArgs e)
    {
        if (TryParseDueDate(DueDateInput.Text, out var parsedDate) && parsedDate.HasValue)
        {
            _dueDateCalendarSelectedDate = parsedDate.Value.Date;
            _dueDateCalendarMonth = GetCalendarMonthStart(parsedDate.Value);
            DueDateInput.Text = FormatDueDate(parsedDate.Value);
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
        var initialDate = DateTime.Today;
        if (TryParseDueDate(DueDateInput.Text, out var parsedDate) && parsedDate.HasValue)
        {
            initialDate = parsedDate.Value.Date;
        }

        SetDueDateCalendarDate(initialDate, commitToInput: false);
        DueDatePopup.IsOpen = true;
    }

    private void DueDatePreviousMonth_Click(object sender, RoutedEventArgs e)
    {
        _dueDateCalendarMonth = _calendarType == "jalali"
            ? _persianCalendar.AddMonths(_dueDateCalendarMonth, -1)
            : _dueDateCalendarMonth.AddMonths(-1);
        RefreshDueDateCalendar();
    }

    private void DueDateNextMonth_Click(object sender, RoutedEventArgs e)
    {
        _dueDateCalendarMonth = _calendarType == "jalali"
            ? _persianCalendar.AddMonths(_dueDateCalendarMonth, 1)
            : _dueDateCalendarMonth.AddMonths(1);
        RefreshDueDateCalendar();
    }

    private void DueDateTomorrow_Click(object sender, RoutedEventArgs e)
    {
        SetDueDateCalendarDate(DateTime.Today.AddDays(1), commitToInput: true);
    }

    private string FormatGregorianMonthYear(DateTime date)
    {
        if (_language == "fa")
        {
            string[] monthNames =
            [
                "ژانویه", "فوریه", "مارس", "آوریل", "مه", "ژوئن",
                "ژوئیه", "اوت", "سپتامبر", "اکتبر", "نوامبر", "دسامبر"
            ];
            return $"{monthNames[date.Month - 1]} {FormatCalendarNumber(date.Year)}";
        }

        return date.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
    }

    private string FormatGregorianSelectedDate(DateTime date)
    {
        if (_language == "fa")
        {
            string[] weekdayNames =
            [
                "یکشنبه", "دوشنبه", "سه‌شنبه", "چهارشنبه",
                "پنجشنبه", "جمعه", "شنبه"
            ];
            string[] monthNames =
            [
                "ژانویه", "فوریه", "مارس", "آوریل", "مه", "ژوئن",
                "ژوئیه", "اوت", "سپتامبر", "اکتبر", "نوامبر", "دسامبر"
            ];

            return $"{weekdayNames[(int)date.DayOfWeek]}، {FormatCalendarNumber(date.Day)} {monthNames[date.Month - 1]}";
        }

        return date.ToString("dddd, MMM d", CultureInfo.InvariantCulture);
    }

    private DateTime GetCalendarMonthStart(DateTime date)
    {
        return _calendarType == "jalali"
            ? _persianCalendar.ToDateTime(
                _persianCalendar.GetYear(date),
                _persianCalendar.GetMonth(date),
                1, 0, 0, 0, 0)
            : new DateTime(date.Year, date.Month, 1);
    }

    private void SetDueDateCalendarDate(DateTime date, bool commitToInput)
    {
        var selectedDate = date.Date;
        _dueDateCalendarSelectedDate = selectedDate;
        _dueDateCalendarMonth = GetCalendarMonthStart(selectedDate);
        RefreshDueDateCalendar();

        if (!commitToInput)
        {
            return;
        }

        DueDateInput.Text = FormatDueDate(selectedDate);
        DueDateInput.CaretIndex = DueDateInput.Text.Length;
        DueDatePopup.IsOpen = false;
    }

    private void RefreshDueDateCalendar()
    {
        var displayYear = _calendarType == "jalali"
            ? _persianCalendar.GetYear(_dueDateCalendarMonth)
            : _dueDateCalendarMonth.Year;
        var displayMonth = _calendarType == "jalali"
            ? _persianCalendar.GetMonth(_dueDateCalendarMonth)
            : _dueDateCalendarMonth.Month;

        DueDateCalendarMonthText.Text = _calendarType == "jalali"
            ? $"{GetJalaliMonthName(displayMonth)} {FormatCalendarNumber(displayYear)}"
            : FormatGregorianMonthYear(_dueDateCalendarMonth);

        DueDateCalendarWeekdaysGrid.Children.Clear();
        string[] weekdays = _calendarType == "jalali"
            ? (_language == "fa"
                ? ["ش", "ی", "د", "س", "چ", "پ", "ج"]
                : ["SAT", "SUN", "MON", "TUE", "WED", "THU", "FRI"])
            : (_language == "fa"
                ? ["ی", "د", "س", "چ", "پ", "ج", "ش"]
                : ["SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT"]);

        foreach (var weekday in weekdays)
        {
            DueDateCalendarWeekdaysGrid.Children.Add(new TextBlock
            {
                Text = weekday,
                FontSize = 9,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)FindResource("MutedTextBrush"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 5)
            });
        }

        DueDateCalendarDaysGrid.Children.Clear();
        var monthStart = GetCalendarMonthStart(_dueDateCalendarMonth);
        var firstDayOffset = _calendarType == "jalali"
            ? ((int)monthStart.DayOfWeek + 1) % 7
            : (int)monthStart.DayOfWeek;
        var firstVisibleDay = monthStart.AddDays(-firstDayOffset);

        var accentBrush = (Brush)FindResource("AccentBrush");
        var accentSoftBrush = (Brush)FindResource("AccentSoftBrush");
        var textBrush = (Brush)FindResource("TextBrush");
        var mutedBrush = (Brush)FindResource("MutedTextBrush");
        var borderBrush = (Brush)FindResource("BorderBrush");

        for (var index = 0; index < 42; index++)
        {
            var day = firstVisibleDay.AddDays(index);
            var isCurrentMonth = _calendarType == "jalali"
                ? _persianCalendar.GetYear(day) == displayYear &&
                  _persianCalendar.GetMonth(day) == displayMonth
                : day.Year == displayYear && day.Month == displayMonth;
            var isToday = day.Date == DateTime.Today;
            var isSelected = _dueDateCalendarSelectedDate?.Date == day.Date;
            var foreground = isSelected
                ? Brushes.White
                : isCurrentMonth ? textBrush : mutedBrush;

            var dayButton = new Button
            {
                Content = new TextBlock
                {
                    Text = FormatCalendarNumber(
                        _calendarType == "jalali"
                            ? _persianCalendar.GetDayOfMonth(day)
                            : day.Day),
                    FontSize = 12,
                    FontWeight = isSelected || isToday ? FontWeights.SemiBold : FontWeights.Normal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                },
                Tag = day,
                Height = 36,
                Margin = new Thickness(1),
                Padding = new Thickness(0),
                BorderThickness = isSelected ? new Thickness(0) : new Thickness(1),
                BorderBrush = isSelected ? accentBrush : isToday ? accentBrush : borderBrush,
                Background = isSelected ? accentBrush : isToday ? accentSoftBrush : Brushes.Transparent,
                Foreground = foreground,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                Focusable = false,
                Cursor = System.Windows.Input.Cursors.Hand,
                Style = (Style)FindResource("CalendarDayButtonStyle"),
                ToolTip = FormatDueDate(day)
            };

            dayButton.Click += (_, _) => SetDueDateCalendarDate(day, commitToInput: true);
            DueDateCalendarDaysGrid.Children.Add(dayButton);
        }

        if (DueDatePopup.Child is DependencyObject popupRoot)
        {
            ApplyDirectionalLayout(popupRoot,
                _language == "fa" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight);
        }
    }

    private string FormatCalendarNumber(int value)
    {
        var digits = value.ToString(CultureInfo.InvariantCulture);
        return _language == "fa" ? ToPersianDigits(digits) : digits;
    }

    private string FormatDueDate(DateTime date)
    {
        if (_calendarType == "jalali")
        {
            var day = _persianCalendar.GetDayOfMonth(date);
            var month = _persianCalendar.GetMonth(date);
            var year = _persianCalendar.GetYear(date);
            return _language == "fa"
                ? $"{FormatCalendarNumber(day)} {GetJalaliMonthName(month)} {FormatCalendarNumber(year)}"
                : $"{GetJalaliMonthName(month)} {day}, {year}";
        }

        if (_language == "fa")
        {
            string[] monthNames =
            [
                "ژانویه", "فوریه", "مارس", "آوریل", "مه", "ژوئن",
                "ژوئیه", "اوت", "سپتامبر", "اکتبر", "نوامبر", "دسامبر"
            ];
            return $"{FormatCalendarNumber(date.Day)} {monthNames[date.Month - 1]} {FormatCalendarNumber(date.Year)}";
        }

        return date.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
    }

    private static string ToPersianDigits(string value)
    {
        return value
            .Replace('0', '۰').Replace('1', '۱').Replace('2', '۲')
            .Replace('3', '۳').Replace('4', '۴').Replace('5', '۵')
            .Replace('6', '۶').Replace('7', '۷').Replace('8', '۸')
            .Replace('9', '۹');
    }

    private void ClearDueDate_Click(object sender, RoutedEventArgs e)
    {
        _dueDateCalendarSelectedDate = null;
        _dueDateCalendarMonth = GetCalendarMonthStart(DateTime.Today);
        RefreshDueDateCalendar();
        DueDateInput.Clear();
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
                date = DateTime.Today;
                return true;

            case "tomorrow":
                date = DateTime.Today.AddDays(1);
                return true;

            case "yesterday":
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

        if (_calendarType == "jalali" && TryParseJalaliDate(value, out var jalaliDate))
        {
            date = jalaliDate;
            return true;
        }

        if (_calendarType == "gregorian" && _language == "fa" &&
            TryParsePersianGregorianDate(value, out var persianGregorianDate))
        {
            date = persianGregorianDate;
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

    private bool TryParseJalaliDate(string value, out DateTime? date)
    {
        date = null;

        var numericParts = value.Replace('-', '/').Replace('.', '/')
            .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (numericParts.Length == 3 &&
            numericParts.All(part => int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out _)))
        {
            var numbers = numericParts.Select(part => int.Parse(part, CultureInfo.InvariantCulture)).ToArray();
            int year, month, day;
            if (numbers[0] is >= 1200 and <= 1700)
            {
                (year, month, day) = (numbers[0], numbers[1], numbers[2]);
            }
            else if (numbers[2] is >= 1200 and <= 1700)
            {
                (day, month, year) = (numbers[0], numbers[1], numbers[2]);
            }
            else
            {
                return false;
            }

            try
            {
                date = _persianCalendar.ToDateTime(year, month, day, 0, 0, 0, 0).Date;
                return true;
            }
            catch (ArgumentOutOfRangeException)
            {
                return false;
            }
        }

        var parts = value.Replace(",", " ", StringComparison.Ordinal)
            .Replace("،", " ", StringComparison.Ordinal)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length is < 2 or > 3)
        {
            return false;
        }

        int dayNumber;
        string monthText;
        int yearNumber = _persianCalendar.GetYear(DateTime.Today);

        if (int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var firstNumber))
        {
            dayNumber = firstNumber;
            monthText = parts[1];
            if (parts.Length == 3 &&
                int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var suppliedYear))
            {
                yearNumber = suppliedYear;
            }
        }
        else if (int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var secondNumber))
        {
            monthText = parts[0];
            dayNumber = secondNumber;
            if (parts.Length == 3 &&
                int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var suppliedYear))
            {
                yearNumber = suppliedYear;
            }
        }
        else
        {
            return false;
        }

        var monthNames = new[]
        {
            "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور",
            "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند"
        };
        var englishMonthNames = new[]
        {
            "farvardin", "ordibehesht", "khordad", "tir", "mordad", "shahrivar",
            "mehr", "aban", "azar", "dey", "bahman", "esfand"
        };

        var monthIndex = Array.FindIndex(monthNames,
            name => string.Equals(name, monthText, StringComparison.OrdinalIgnoreCase));
        if (monthIndex < 0)
        {
            monthIndex = Array.FindIndex(englishMonthNames,
                name => string.Equals(name, monthText, StringComparison.OrdinalIgnoreCase));
        }
        if (monthIndex < 0)
        {
            return false;
        }

        try
        {
            date = _persianCalendar.ToDateTime(yearNumber, monthIndex + 1, dayNumber, 0, 0, 0, 0).Date;
            if (parts.Length == 2 && date.Value.Date < DateTime.Today)
            {
                date = _persianCalendar.AddYears(date.Value, 1).Date;
            }
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    private string GetJalaliMonthName(int month)
    {
        if (_language == "fa")
        {
            return GetPersianMonthName(month);
        }

        return month switch
        {
            1 => "Farvardin", 2 => "Ordibehesht", 3 => "Khordad", 4 => "Tir",
            5 => "Mordad", 6 => "Shahrivar", 7 => "Mehr", 8 => "Aban",
            9 => "Azar", 10 => "Dey", 11 => "Bahman", 12 => "Esfand", _ => ""
        };
    }

    private static bool TryParsePersianGregorianDate(string value, out DateTime? date)
    {
        date = null;

        string[] monthNames =
        [
            "ژانویه", "فوریه", "مارس", "آوریل", "مه", "ژوئن",
            "ژوئیه", "اوت", "سپتامبر", "اکتبر", "نوامبر", "دسامبر"
        ];

        var parts = value.Replace(",", " ", StringComparison.Ordinal)
            .Replace("،", " ", StringComparison.Ordinal)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (parts.Length is < 2 or > 3)
        {
            return false;
        }

        var monthName = parts.FirstOrDefault(x =>
            !int.TryParse(x, NumberStyles.Integer, CultureInfo.InvariantCulture, out _));

        var monthIndex = Array.FindIndex(monthNames,
            month => string.Equals(month, monthName, StringComparison.Ordinal));

        if (monthIndex < 0)
        {
            return false;
        }

        var numbers = parts
            .Where(x => int.TryParse(x, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
            .Select(x => int.Parse(x, NumberStyles.Integer, CultureInfo.InvariantCulture))
            .ToArray();

        if (numbers.Length is < 1 or > 2)
        {
            return false;
        }

        var day = numbers[0];
        var year = numbers.Length == 2 ? numbers[1] : DateTime.Today.Year;

        try
        {
            var parsedDate = new DateTime(year, monthIndex + 1, day);
            if (numbers.Length == 1 && parsedDate.Date < DateTime.Today)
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
            ? TranslateText("Delete this completed reminder?")
            : TranslateText("What happened? Got tired already and gave up so quickly?");

        var result = MessageBox.Show(
            deleteMessage,
            "Delete Reminder",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        reminder.PropertyChanged -= Reminder_PropertyChanged;
        Reminders.Remove(reminder);

        SaveAll();
        RefreshView();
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
        SetLocalizedToolTip(MaximizeButton, isMaximized ? "Restore Down" : "Maximize");
    }

    private void NewListButton_Click(object sender, RoutedEventArgs e)
    {
        ListsList.SelectedIndex = 0;
        CustomListsList.SelectedItem = null;
        _selectedListId = null;
        SetLocalizedText(PageTitleText, "All Reminders");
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

        // Re-capture and localize controls that are materialized only when
        // the settings view is first shown.
        ApplyLanguage();
        UpdateSettingsSelectionLabels();
        ShowSettingsHome();
        SetSettingsButtonState(true);
    }


    private static string GetPersianMonthName(int month) => month switch
    {
        1 => "فروردین", 2 => "اردیبهشت", 3 => "خرداد", 4 => "تیر", 5 => "مرداد", 6 => "شهریور",
        7 => "مهر", 8 => "آبان", 9 => "آذر", 10 => "دی", 11 => "بهمن", 12 => "اسفند", _ => ""
    };

    private void UpdateCalendarWeekdayLabels()
    {
        if (CalendarWeekdayGrid is null) return;
        var labels = _calendarType == "jalali"
            ? (_language == "fa"
                ? new[] { "ش", "ی", "د", "س", "چ", "پ", "ج" }
                : new[] { "SAT", "SUN", "MON", "TUE", "WED", "THU", "FRI" })
            : _language == "fa" ? new[] { "ی", "د", "س", "چ", "پ", "ج", "ش" }
            : new[] { "SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT" };
        for (var i = 0; i < CalendarWeekdayGrid.Children.Count && i < labels.Length; i++)
            if (CalendarWeekdayGrid.Children[i] is TextBlock label) label.Text = labels[i];
    }

    private void OpenCalendarSettings_Click(object sender, RoutedEventArgs e)
    {
        SettingsHomePanel.Visibility = Visibility.Collapsed;
        AboutPickerPanel.Visibility = Visibility.Collapsed;
        ThemePickerPanel.Visibility = Visibility.Collapsed;
        LanguagePickerPanel.Visibility = Visibility.Collapsed;
        CalendarPickerPanel.Visibility = Visibility.Visible;
        RefreshCalendarTypeSelection();
    }

    private void OpenLanguageSettings_Click(object sender, RoutedEventArgs e)
    {
        SettingsHomePanel.Visibility = Visibility.Collapsed;
        AboutPickerPanel.Visibility = Visibility.Collapsed;
        ThemePickerPanel.Visibility = Visibility.Collapsed;
        CalendarPickerPanel.Visibility = Visibility.Collapsed;
        LanguagePickerPanel.Visibility = Visibility.Visible;
        RefreshLanguageSelection();
    }

    private void CalendarOption_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not string calendarType ||
            calendarType is not ("gregorian" or "jalali"))
        {
            return;
        }

        var visibleCalendarDate = _calendarMonth;
        var visibleDueDateCalendarDate = _dueDateCalendarMonth;
        var hasDueDateInput = !string.IsNullOrWhiteSpace(DueDateInput.Text);
        DateTime? dueDate = null;

        // Parse the existing input using the OLD calendar system before
        // switching. Parsing it after changing _calendarType interprets a
        // Jalali year as Gregorian (or the reverse).
        if (hasDueDateInput)
        {
            if (_dueDateCalendarSelectedDate.HasValue)
            {
                dueDate = _dueDateCalendarSelectedDate.Value.Date;
            }
            else if (TryParseDueDate(DueDateInput.Text, out var parsedDueDate))
            {
                dueDate = parsedDueDate?.Date;
            }
        }

        _calendarType = NormalizeCalendarType(calendarType);

        // Preserve the month currently being browsed, not only the selected
        // day. Browsing forward/backward is independent of the selected date.
        _calendarMonth = GetCalendarMonthStart(visibleCalendarDate);
        _dueDateCalendarSelectedDate = dueDate;
        _dueDateCalendarMonth = GetCalendarMonthStart(visibleDueDateCalendarDate);

        if (hasDueDateInput && dueDate.HasValue)
        {
            DueDateInput.Text = FormatDueDate(dueDate.Value);
        }

        SaveAll();
        UpdateSettingsSelectionLabels();
        RefreshCalendarTypeSelection();
        RefreshCalendar();
        RefreshDueDateCalendar();
        RefreshReminderDateLabels();

    }

    private void LanguageOption_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not string language ||
            language is not ("en" or "fa"))
        {
            return;
        }

        var hasDueDateInput = !string.IsNullOrWhiteSpace(DueDateInput.Text);
        DateTime? dueDate = null;

        if (hasDueDateInput)
        {
            dueDate = _dueDateCalendarSelectedDate;
            if (!dueDate.HasValue && TryParseDueDate(DueDateInput.Text, out var parsedDate))
            {
                dueDate = parsedDate?.Date;
            }
        }

        _language = NormalizeLanguage(language);

        if (hasDueDateInput && dueDate.HasValue)
        {
            _dueDateCalendarSelectedDate = dueDate.Value.Date;
            DueDateInput.Text = FormatDueDate(dueDate.Value);
        }

        SaveAll();
        ApplyLanguage();
        UpdateSettingsSelectionLabels();
        RefreshCalendarTypeSelection();
        RefreshLanguageSelection();
        RefreshCalendar();
    }

    private void RefreshCalendarTypeSelection()
    {
        SetSettingsOptionCardState(CalendarGregorianCard, _calendarType == "gregorian");
        SetSettingsOptionCardState(CalendarJalaliCard, _calendarType == "jalali");
        CalendarGregorianSelectedMark.Visibility = _calendarType == "gregorian" ? Visibility.Visible : Visibility.Collapsed;
        CalendarJalaliSelectedMark.Visibility = _calendarType == "jalali" ? Visibility.Visible : Visibility.Collapsed;
    }

    private void RefreshLanguageSelection()
    {
        SetSettingsOptionCardState(LanguageEnglishCard, _language == "en");
        SetSettingsOptionCardState(LanguagePersianCard, _language == "fa");
        LanguageEnglishSelectedMark.Visibility = _language == "en" ? Visibility.Visible : Visibility.Collapsed;
        LanguagePersianSelectedMark.Visibility = _language == "fa" ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SetSettingsOptionCardState(Button button, bool selected)
    {
        button.BorderBrush = (Brush)FindResource(selected ? "AccentBrush" : "BorderBrush");
        button.BorderThickness = new Thickness(selected ? 2 : 1);
        button.Background = (Brush)FindResource(selected ? "AccentSoftBrush" : "SurfaceSoftBrush");
    }

    private void CaptureOriginalLanguageText()
    {
        var visited = new HashSet<DependencyObject>();

        void Visit(DependencyObject parent)
        {
            if (!visited.Add(parent))
            {
                return;
            }

            // Do not register bound text: reminder titles and custom list names
            // are user data, not UI labels.
            if (parent is TextBlock textBlock &&
                !BindingOperations.IsDataBound(textBlock, TextBlock.TextProperty))
            {
                _sourceTextBlocks.TryAdd(textBlock, textBlock.Text);
            }

            if (parent is ContentControl contentControl &&
                !BindingOperations.IsDataBound(contentControl, ContentControl.ContentProperty) &&
                contentControl.Content is string content)
            {
                _sourceContentControls.TryAdd(contentControl, content);
            }

            if (parent is FrameworkElement element && element.ToolTip is string toolTip)
            {
                _sourceToolTips.TryAdd(element, toolTip);
            }

            foreach (var logicalChild in LogicalTreeHelper.GetChildren(parent))
            {
                if (logicalChild is DependencyObject child)
                {
                    Visit(child);
                }
            }

            if (parent is Visual || parent is System.Windows.Media.Media3D.Visual3D)
            {
                var childCount = VisualTreeHelper.GetChildrenCount(parent);
                for (var index = 0; index < childCount; index++)
                {
                    Visit(VisualTreeHelper.GetChild(parent, index));
                }
            }
        }

        Visit(this);
    }

    private string TranslateText(string sourceText)
    {
        if (_language == "fa")
        {
            return PersianTranslations.TryGetValue(sourceText, out var persianText)
                ? persianText
                : sourceText;
        }

        return EnglishTranslations.TryGetValue(sourceText, out var englishText)
            ? englishText
            : sourceText;
    }

    private void SetLocalizedText(TextBlock control, string sourceText)
    {
        _sourceTextBlocks[control] = sourceText;
        control.Text = TranslateText(sourceText);
        _lastAppliedTextBlockValues[control] = control.Text;
    }

    private void SetLanguageSource(TextBlock control, string sourceText)
    {
        _sourceTextBlocks[control] = sourceText;
        _lastAppliedTextBlockValues.Remove(control);
        control.Text = sourceText;
    }

    private void SetLanguageSource(ContentControl control, string sourceText)
    {
        _sourceContentControls[control] = sourceText;
        _lastAppliedContentValues.Remove(control);
        control.Content = sourceText;
    }

    private void SetLocalizedToolTip(FrameworkElement control, string sourceText)
    {
        _sourceToolTips[control] = sourceText;
        control.ToolTip = TranslateText(sourceText);
        _lastAppliedToolTipValues[control] = control.ToolTip as string ?? string.Empty;
    }

    private void ApplyLanguage()
    {
        // These controls are set from code, so give them stable source strings.
        SetLanguageSource(SettingsHeaderText, "Settings");
        SetLanguageSource(AboutSettingsTitleText, "About");
        SetLanguageSource(AboutSettingsDescriptionText, "Learn more about Noto.");
        SetLanguageSource(AboutPickerTitleText, "About Noto");
        SetLanguageSource(AboutDescriptionText, "Noto helps you keep everyday tasks in one place.");
        SetLanguageSource(CalendarPageTitleText, "Calendar");
        SetLanguageSource(CalendarPageDescriptionText, "Plan ahead, see your workload, and jump between dates with ease.");
        SetLanguageSource(CalendarTodayButton, "Today");
        SetLanguageSource(ThemeSettingsTitleText, "Theme");
        SetLanguageSource(ThemeSettingsDescriptionText, "Choose the colors and mood of Noto.");
        SetLanguageSource(CalendarMonthCaptionText, "MONTH VIEW");
        SetLanguageSource(CalendarSelectedCaptionText, "SELECTED DAY");
        SetLanguageSource(CalendarEmptyText, "Nothing scheduled for this day.");
        SetLanguageSource(CalendarSettingsTitleText, "Calendar");
        SetLanguageSource(CalendarSettingsDescriptionText, "Choose how dates are displayed.");
        SetLanguageSource(LanguageSettingsTitleText, "Language");
        SetLanguageSource(LanguageSettingsDescriptionText, "Choose the app display language.");
        SetLanguageSource(CalendarPickerTitleText, "Calendar");
        SetLanguageSource(CalendarPickerDescriptionText, "Choose the calendar system used in Noto.");
        SetLanguageSource(GregorianOptionTitleText, "Gregorian calendar");
        SetLanguageSource(GregorianOptionDescriptionText, "January to December");
        SetLanguageSource(JalaliOptionTitleText, "Solar Hijri Calendar");
        SetLanguageSource(JalaliOptionDescriptionText, "Farvardin to Esfand");
        SetLanguageSource(LanguagePickerTitleText, "Language");
        SetLanguageSource(LanguagePickerDescriptionText, "Choose the language used across Noto.");
        SetLanguageSource(EnglishOptionTitleText, "English");
        SetLanguageSource(EnglishOptionDescriptionText, "English interface");
        SetLanguageSource(PersianOptionTitleText, "Persian");
        SetLanguageSource(PersianOptionDescriptionText, "Persian interface");
        SetLanguageSource(DueDatePopupTitleText, "Choose a due date");
        SetLanguageSource(NewListButton, "＋  New List");
        SetLanguageSource(SettingsButton, "⚙  Settings");
        SetLanguageSource(AddReminderButton, "Add Reminder");
        SetLanguageSource(DueDatePlaceholderText, "Choose date");
        SetLanguageSource(DueDatePopupTomorrowButton, "Tomorrow");
        SetLanguageSource(DueDatePopupClearButton, "Clear");

        CaptureOriginalLanguageText();

        foreach (var entry in _sourceTextBlocks.ToArray())
        {
            var control = entry.Key;
            var sourceText = entry.Value;

            // Adopt genuine run-time changes, while keeping the original source
            // for a value that was translated by this method on an earlier pass.
            if (_lastAppliedTextBlockValues.TryGetValue(control, out var lastApplied))
            {
                if (!string.Equals(control.Text, lastApplied, StringComparison.Ordinal))
                {
                    sourceText = control.Text;
                    _sourceTextBlocks[control] = sourceText;
                }
            }
            else if (!string.Equals(control.Text, sourceText, StringComparison.Ordinal))
            {
                sourceText = control.Text;
                _sourceTextBlocks[control] = sourceText;
            }

            control.Text = TranslateText(sourceText);
            _lastAppliedTextBlockValues[control] = control.Text;
        }

        foreach (var entry in _sourceContentControls.ToArray())
        {
            var control = entry.Key;
            var sourceText = entry.Value;

            if (_lastAppliedContentValues.TryGetValue(control, out var lastApplied))
            {
                if (control.Content is string currentContent &&
                    !string.Equals(currentContent, lastApplied, StringComparison.Ordinal))
                {
                    sourceText = currentContent;
                    _sourceContentControls[control] = sourceText;
                }
                else if (control.Content is not string)
                {
                    _sourceContentControls.Remove(control);
                    _lastAppliedContentValues.Remove(control);
                    continue;
                }
            }
            else if (control.Content is string currentContent &&
                     !string.Equals(currentContent, sourceText, StringComparison.Ordinal))
            {
                sourceText = currentContent;
                _sourceContentControls[control] = sourceText;
            }
            else if (control.Content is not string)
            {
                continue;
            }

            control.Content = TranslateText(sourceText);
            _lastAppliedContentValues[control] = control.Content as string ?? string.Empty;
        }

        foreach (var entry in _sourceToolTips.ToArray())
        {
            var element = entry.Key;
            var sourceText = entry.Value;
            var currentToolTip = element.ToolTip as string;

            if (_lastAppliedToolTipValues.TryGetValue(element, out var lastApplied))
            {
                if (!string.Equals(currentToolTip, lastApplied, StringComparison.Ordinal))
                {
                    if (currentToolTip is not null)
                    {
                        sourceText = currentToolTip;
                        _sourceToolTips[element] = sourceText;
                    }
                }
            }
            else if (currentToolTip is not null &&
                     !string.Equals(currentToolTip, sourceText, StringComparison.Ordinal))
            {
                sourceText = currentToolTip;
                _sourceToolTips[element] = sourceText;
            }

            element.ToolTip = TranslateText(sourceText);
            _lastAppliedToolTipValues[element] = element.ToolTip as string ?? string.Empty;
        }

        var direction = _language == "fa"
            ? FlowDirection.RightToLeft
            : FlowDirection.LeftToRight;

        // FlowDirection is inheritable in WPF. Set it only on the window root;
        // setting it again on nested panels can create nested mirroring transforms.
        FlowDirection = direction;
        Grid.SetColumn(ReminderInput, 0);
        Grid.SetColumn(DueDateEntryPanel, 1);
        Grid.SetColumn(AddReminderButton, 2);
        DueDatePopup.HorizontalOffset = _language == "fa" ? 12 : -12;

        var settingsArrow = _language == "fa" ? "‹" : "›";
        ThemeSettingsArrow.Text = settingsArrow;
        CalendarSettingsArrow.Text = settingsArrow;
        LanguageSettingsArrow.Text = settingsArrow;

        // Previous/next controls are repositioned by FlowDirection; reverse their
        // glyphs as well so their visual meaning remains correct.
        CalendarPreviousMonthButton.Content = _language == "fa" ? "›" : "‹";
        CalendarNextMonthButton.Content = _language == "fa" ? "‹" : "›";
        DueDatePreviousMonthButton.Content = _language == "fa" ? "›" : "‹";
        DueDateNextMonthButton.Content = _language == "fa" ? "‹" : "›";

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CompletedLabel)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PendingLabel)));

        UpdateCalendarWeekdayLabels();
        RefreshDueDateCalendar();
        ApplyCurrentLanguageDirection();
        QueueLanguageDirectionRefresh();
        RefreshReminderDateLabels();
    }

    private void ApplyCurrentLanguageDirection()
    {
        var direction = _language == "fa"
            ? FlowDirection.RightToLeft
            : FlowDirection.LeftToRight;

        // Main content inherits from the Window. A Popup is hosted in a
        // separate visual tree, so give its root element the direction once.
        FlowDirection = direction;

        ApplyDirectionalLayout(RootLayout, direction);

        // Anchor the page heading itself to the right edge in Persian.
        // TextAlignment alone only changes the text inside its current position.
        PageTitleText.HorizontalAlignment = direction == FlowDirection.RightToLeft
            ? HorizontalAlignment.Right
            : HorizontalAlignment.Left;
        PageTitleText.TextAlignment = direction == FlowDirection.RightToLeft
            ? TextAlignment.Right
            : TextAlignment.Left;

        if (DueDatePopup.Child is FrameworkElement popupRoot)
        {
            popupRoot.FlowDirection = direction;
            ApplyDirectionalLayout(popupRoot, direction);
        }
    }

    private void QueueLanguageDirectionRefresh()
    {
        if (!IsLoaded || _languageDirectionRefreshQueued)
        {
            return;
        }

        _languageDirectionRefreshQueued = true;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            _languageDirectionRefreshQueued = false;
            ApplyCurrentLanguageDirection();
        }), DispatcherPriority.ContextIdle);
    }

    private void DueDatePopup_Opened(object? sender, EventArgs e)
    {
        ApplyCurrentLanguageDirection();
        QueueLanguageDirectionRefresh();
    }

    private static HorizontalAlignment MirrorAlignment(
        HorizontalAlignment alignment,
        bool isRightToLeft)
    {
        if (!isRightToLeft)
        {
            return alignment;
        }

        return alignment switch
        {
            HorizontalAlignment.Left => HorizontalAlignment.Right,
            HorizontalAlignment.Right => HorizontalAlignment.Left,
            _ => alignment
        };
    }

    private static TextAlignment MirrorTextAlignment(
        TextAlignment alignment,
        bool isRightToLeft)
    {
        if (!isRightToLeft)
        {
            return alignment;
        }

        return alignment switch
        {
            TextAlignment.Left => TextAlignment.Right,
            TextAlignment.Right => TextAlignment.Left,
            _ => alignment
        };
    }

    private static Thickness MirrorThickness(Thickness value, bool isRightToLeft)
    {
        return isRightToLeft
            ? new Thickness(value.Right, value.Top, value.Left, value.Bottom)
            : value;
    }

    private void DirectionalLayoutElement_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is DependencyObject element)
        {
            ApplyDirectionalLayout(
                element,
                _language == "fa" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight);
        }

        QueueLanguageDirectionRefresh();
    }

    private void ApplyDirectionalLayout(DependencyObject root, FlowDirection direction)
    {
        var isRightToLeft = direction == FlowDirection.RightToLeft;
        var visited = new HashSet<DependencyObject>();

        void Visit(DependencyObject parent)
        {
            if (!visited.Add(parent))
            {
                return;
            }

            if (parent is FrameworkElement element)
            {
                if (!_sourceHorizontalAlignments.TryGetValue(element, out var sourceAlignment))
                {
                    sourceAlignment = element.HorizontalAlignment;
                    _sourceHorizontalAlignments[element] = sourceAlignment;
                }

                if (!_sourceMargins.TryGetValue(element, out var sourceMargin))
                {
                    sourceMargin = element.Margin;
                    _sourceMargins[element] = sourceMargin;
                }

                // Preserve spatial mirroring for the layout itself.
                element.HorizontalAlignment = MirrorAlignment(sourceAlignment, isRightToLeft);
                element.Margin = MirrorThickness(sourceMargin, isRightToLeft);
            }

            if (parent is Control control)
            {
                if (!_sourceHorizontalContentAlignments.TryGetValue(control, out var sourceContentAlignment))
                {
                    sourceContentAlignment = control.HorizontalContentAlignment;
                    _sourceHorizontalContentAlignments[control] = sourceContentAlignment;
                }

                var hasTextContent =
                    parent is ContentControl contentControl &&
                    contentControl.Content is string content &&
                    !string.IsNullOrWhiteSpace(content);

                var hasTextHeader =
                    parent is HeaderedItemsControl headeredItemsControl &&
                    headeredItemsControl.Header is string header &&
                    !string.IsNullOrWhiteSpace(header);

                // In Persian, textual button/control content must align to the
                // right edge, not merely inherit a mirrored left/center default.
                control.HorizontalContentAlignment = isRightToLeft && (hasTextContent || hasTextHeader)
                    ? HorizontalAlignment.Right
                    : MirrorAlignment(sourceContentAlignment, isRightToLeft);

                if (!_sourceControlPaddings.TryGetValue(control, out var sourcePadding))
                {
                    sourcePadding = control.Padding;
                    _sourceControlPaddings[control] = sourcePadding;
                }

                control.Padding = MirrorThickness(sourcePadding, isRightToLeft);

                if (!_sourceControlBorderThicknesses.TryGetValue(control, out var sourceBorderThickness))
                {
                    sourceBorderThickness = control.BorderThickness;
                    _sourceControlBorderThicknesses[control] = sourceBorderThickness;
                }

                control.BorderThickness = MirrorThickness(sourceBorderThickness, isRightToLeft);
            }

            if (parent is Border border)
            {
                if (!_sourceBorderPaddings.TryGetValue(border, out var sourcePadding))
                {
                    sourcePadding = border.Padding;
                    _sourceBorderPaddings[border] = sourcePadding;
                }

                if (!_sourceBorderThicknesses.TryGetValue(border, out var sourceBorderThickness))
                {
                    sourceBorderThickness = border.BorderThickness;
                    _sourceBorderThicknesses[border] = sourceBorderThickness;
                }

                border.Padding = MirrorThickness(sourcePadding, isRightToLeft);
                border.BorderThickness = MirrorThickness(sourceBorderThickness, isRightToLeft);
            }

            if (parent is TextBlock textBlock)
            {
                if (!_sourceTextBlockAlignments.TryGetValue(textBlock, out var sourceTextAlignment))
                {
                    // Ignore the language-triggered style value when capturing
                    // the original alignment, otherwise the first RTL pass would
                    // incorrectly remember "Right" as the English baseline.
                    var localAlignment = textBlock.ReadLocalValue(TextBlock.TextAlignmentProperty);
                    sourceTextAlignment = localAlignment == DependencyProperty.UnsetValue
                        ? TextAlignment.Left
                        : textBlock.TextAlignment;
                    _sourceTextBlockAlignments[textBlock] = sourceTextAlignment;
                }

                // Make each label use the available width so right alignment is
                // visible even when the original label was auto-sized or centered.
                textBlock.HorizontalAlignment = isRightToLeft
                    ? HorizontalAlignment.Stretch
                    : MirrorAlignment(_sourceHorizontalAlignments[textBlock], false);
                textBlock.TextAlignment = isRightToLeft
                    ? TextAlignment.Right
                    : sourceTextAlignment;
            }

            if (parent is TextBox textBox)
            {
                // Text inputs must follow the selected language explicitly.
                textBox.TextAlignment = isRightToLeft
                    ? TextAlignment.Right
                    : TextAlignment.Left;
            }

            foreach (var logicalChild in LogicalTreeHelper.GetChildren(parent))
            {
                if (logicalChild is DependencyObject child)
                {
                    Visit(child);
                }
            }

            if (parent is Visual || parent is System.Windows.Media.Media3D.Visual3D)
            {
                var childCount = VisualTreeHelper.GetChildrenCount(parent);
                for (var index = 0; index < childCount; index++)
                {
                    Visit(VisualTreeHelper.GetChild(parent, index));
                }
            }
        }

        Visit(root);
    }

    private void RefreshReminderDateLabels()
    {
        foreach (var reminder in Reminders)
        {
            reminder.FormattedDueDate = reminder.DueDate.HasValue
                ? FormatDueDate(reminder.DueDate.Value)
                : string.Empty;
        }
    }

    private void UpdateSettingsSelectionLabels()
    {
        CurrentCalendarText.Text = _language == "fa"
            ? (_calendarType == "jalali" ? "شمسی" : "میلادی")
            : (_calendarType == "jalali" ? "Solar Hijri Calendar" : "Gregorian Calendar");

        CurrentLanguageText.Text = _language == "fa" ? "فارسی" : "English";
        UpdateCurrentThemeLabel();
    }

    private void OpenAbout_Click(object sender, RoutedEventArgs e)
    {
        SettingsHomePanel.Visibility = Visibility.Collapsed;
        ThemePickerPanel.Visibility = Visibility.Collapsed;
        CalendarPickerPanel.Visibility = Visibility.Collapsed;
        LanguagePickerPanel.Visibility = Visibility.Collapsed;
        AboutPickerPanel.Visibility = Visibility.Visible;
    }

    private void OpenThemes_Click(object sender, RoutedEventArgs e)
    {
        SettingsHomePanel.Visibility = Visibility.Collapsed;
        AboutPickerPanel.Visibility = Visibility.Collapsed;
        CalendarPickerPanel.Visibility = Visibility.Collapsed;
        LanguagePickerPanel.Visibility = Visibility.Collapsed;
        ThemePickerPanel.Visibility = Visibility.Visible;
        RefreshThemeCardSelection();
    }

    private void BackToSettings_Click(object sender, RoutedEventArgs e)
    {
        ShowSettingsHome();
    }

    private void ShowSettingsHome()
    {
        SettingsHomePanel.Visibility = Visibility.Visible;
        AboutPickerPanel.Visibility = Visibility.Collapsed;
        ThemePickerPanel.Visibility = Visibility.Collapsed;
        CalendarPickerPanel.Visibility = Visibility.Collapsed;
        LanguagePickerPanel.Visibility = Visibility.Collapsed;
        UpdateSettingsSelectionLabels();
    }

    private void UpdateCurrentThemeLabel()
    {
        var themeName = _selectedThemeId switch
        {
            "graphite-dark" => "GRAPHITE DARK",
            "rose-quartz" => "ROSE QUARTZ",
            "warm-sand" => "WARM SAND",
            _ => "WARM SAND"
        };

        CurrentThemeText.Text = _language == "fa"
            ? TranslateText(themeName)
            : themeName;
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
        SetThemeCardState(ThemeCardGraphite, "graphite-dark");
        SetThemeCardState(ThemeCardRose, "rose-quartz");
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
        Resources[key] = new SolidColorBrush(ParseThemeColor(hex));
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
            MessageBox.Show(
                TranslateText("A list with this name already exists."),
                "Noto",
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

    private void ListContextMenu_Opened(object sender, RoutedEventArgs e)
    {
        if (sender is not ContextMenu contextMenu)
        {
            return;
        }

        contextMenu.FlowDirection = FlowDirection;
        foreach (var menuItem in contextMenu.Items.OfType<MenuItem>())
        {
            if (string.Equals(menuItem.Header?.ToString(), "Delete List", StringComparison.Ordinal) ||
                string.Equals(menuItem.Header?.ToString(), "حذف فهرست", StringComparison.Ordinal))
            {
                menuItem.Header = TranslateText("Delete List");
            }
        }

        ApplyDirectionalLayout(
            contextMenu,
            _language == "fa" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight);
    }

    private void DeleteList_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem menuItem ||
            menuItem.DataContext is not ReminderList list)
        {
            return;
        }

        var result = MessageBox.Show(
            _language == "fa"
                ? $"حذف فهرست «{list.Name}»؟ یادآورهای آن در بخش همه یادآورها باقی می‌مانند."
                : $"Delete the list \"{list.Name}\"? Reminders inside it will be kept in All Reminders.",
            "Delete List",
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
            SetLocalizedText(PageTitleText, "All Reminders");
        }

        RefreshView();
    }

    private void ListsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ListsList.SelectedIndex == 0)
        {
            _selectedListId = null;
            SetLocalizedText(PageTitleText, "All Reminders");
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

        // Keep the user's selected date and visible month when navigating away
        // and returning to the calendar.
        RefreshCalendar();
    }
    private void SaveAll()
    {
        // Persist preferences first and independently from reminder data.
        _storage.SavePreferences(_selectedThemeId, _calendarType, _language);
        _storage.Save(Reminders, CustomLists, _selectedThemeId, _calendarType, _language);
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
