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
using SimpleReminders.Data;
using SimpleReminders.Models;

namespace SimpleReminders;

public partial class MainWindow : Window
{
    private readonly ReminderStorage _storage = new();
    private readonly ICollectionView _reminderView;

    public ObservableCollection<Reminder> Reminders { get; } = [];
    public ObservableCollection<ReminderList> CustomLists { get; } = [];
    public ObservableCollection<Reminder> CalendarDayReminders { get; } = [];
    private Guid? _selectedListId;
    private Reminder? _pendingCompletionReminder;
    private DateTime _calendarMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateTime _selectedCalendarDate = DateTime.Today;
    public MainWindow()
    {
        InitializeComponent();

        _reminderView = CollectionViewSource.GetDefaultView(Reminders);
        _reminderView.Filter = FilterReminder;

        LoadData();

        ReminderList.ItemsSource = _reminderView;
        CustomListsList.ItemsSource = CustomLists;
        CalendarRemindersList.ItemsSource = CalendarDayReminders;

        ListsList.SelectedIndex = 0;
        ShowRemindersView();
        RefreshView();
        RefreshCalendar();
    }
    private void LoadData()
    {
        var data = _storage.Load();

        foreach (var reminder in data.Reminders)
        {
            AddReminderToCollection(reminder);
        }

        foreach (var list in data.Lists)
        {
            CustomLists.Add(list);
        }
    }

    private void AddReminderToCollection(Reminder reminder)
    {
        reminder.PropertyChanged += Reminder_PropertyChanged;
        Reminders.Add(reminder);
    }

    private void Reminder_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        _storage.Save(Reminders, CustomLists);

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

        var search = SearchInput.Text.Trim();

        if (string.IsNullOrWhiteSpace(search))
        {
            return true;
        }

        return reminder.Title.Contains(search, StringComparison.OrdinalIgnoreCase) ||
               reminder.Notes.Contains(search, StringComparison.OrdinalIgnoreCase);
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

    private void RefreshCalendar()
    {
        CalendarMonthText.Text = _calendarMonth.ToString("MMMM yyyy");
        var monthReminderCount = Reminders.Count(r =>
            r.DueDate.HasValue &&
            r.DueDate.Value.Year == _calendarMonth.Year &&
            r.DueDate.Value.Month == _calendarMonth.Month);
        CalendarMonthSummaryText.Text =
            $"{monthReminderCount} reminder{(monthReminderCount == 1 ? "" : "s")} scheduled";
        CalendarDaysGrid.Children.Clear();

        var firstVisibleDay = _calendarMonth.AddDays(-(int)_calendarMonth.DayOfWeek);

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
            var isCurrentMonth = day.Month == _calendarMonth.Month;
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
                Text = day.Day.ToString(),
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
                    ? $"{day:dddd, MMM d}"
                    : $"{day:dddd, MMM d} • {reminders.Count} reminder{(reminders.Count == 1 ? "" : "s")}"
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

        CalendarSelectedDateText.Text = _selectedCalendarDate.Date == DateTime.Today
            ? "Today"
            : _selectedCalendarDate.ToString("dddd, MMM d");
        CalendarSelectedCountText.Text = reminders.Count.ToString();
        var completedCount = reminders.Count(r => r.IsCompleted);
        var pendingCount = reminders.Count - completedCount;
        CalendarSelectedMetaText.Text = reminders.Count == 0
            ? "No reminders scheduled"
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
        _calendarMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        _selectedCalendarDate = DateTime.Today;
        RefreshCalendar();
    }

    private void PreviousMonth_Click(object sender, RoutedEventArgs e)
    {
        _calendarMonth = _calendarMonth.AddMonths(-1);
        RefreshCalendar();
    }

    private void NextMonth_Click(object sender, RoutedEventArgs e)
    {
        _calendarMonth = _calendarMonth.AddMonths(1);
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
                    "I couldn't understand that date. Try something like \"tomorrow\", \"12 of November\", \"Oct 12\", or \"12/10/2026\".",
                    "Invalid Due Date",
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
        DueDateCalendar.SelectedDate = null;
        DueDateInput.Clear();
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

    private void DueDateInput_LostFocus(object sender, RoutedEventArgs e)
    {
        if (TryParseDueDate(DueDateInput.Text, out var parsedDate) && parsedDate.HasValue)
        {
            DueDateInput.Text = parsedDate.Value.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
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
            DueDateCalendar.SelectedDate = parsedDate.Value;
            DueDateCalendar.DisplayDate = parsedDate.Value;
        }
        else
        {
            DueDateCalendar.SelectedDate = null;
            DueDateCalendar.DisplayDate = DateTime.Today;
        }

        DueDatePopup.IsOpen = true;
    }

    private void DueDateCalendar_SelectedDatesChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (DueDateCalendar.SelectedDate is not DateTime selectedDate)
        {
            return;
        }

        DueDateInput.Text = selectedDate.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
        DueDateInput.CaretIndex = DueDateInput.Text.Length;
        DueDatePopup.IsOpen = false;
    }

    private void DueDateToday_Click(object sender, RoutedEventArgs e)
    {
        DueDateCalendar.SelectedDate = DateTime.Today;
        DueDateCalendar.DisplayDate = DateTime.Today;
    }

    private void DueDateTomorrow_Click(object sender, RoutedEventArgs e)
    {
        var tomorrow = DateTime.Today.AddDays(1);
        DueDateCalendar.SelectedDate = tomorrow;
        DueDateCalendar.DisplayDate = tomorrow;
    }

    private void ClearDueDate_Click(object sender, RoutedEventArgs e)
    {
        DueDateCalendar.SelectedDate = null;
        DueDateInput.Clear();
        DueDatePopup.IsOpen = false;
    }

    private static bool TryParseDueDate(string input, out DateTime? date)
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
            ? "Delete this completed reminder?"
            : "What happened? Got tired already and gave up so quickly?";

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

    private void SearchInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        RefreshView();
    }

    private void NewListButton_Click(object sender, RoutedEventArgs e)
    {
        NewListPanel.Visibility = Visibility.Visible;
        NewListInput.Clear();
        NewListInput.Focus();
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
                "A list with this name already exists.",
                "Simple Reminders",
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

        var result = MessageBox.Show(
            $"Delete the list \"{list.Name}\"? Reminders inside it will be kept in All Reminders.",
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
            PageTitleText.Text = "All Reminders";
        }

        RefreshView();
    }

    private void ListsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ListsList.SelectedIndex == 0)
        {
            _selectedListId = null;
            PageTitleText.Text = "All Reminders";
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
    }
    private void ShowCalendarView()
    {
        ReminderContentPanel.Visibility = Visibility.Collapsed;
        CalendarContentPanel.Visibility = Visibility.Visible;

        _calendarMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        _selectedCalendarDate = DateTime.Today;

        RefreshCalendar();
    }
    private void SaveAll()
    {
        _storage.Save(Reminders, CustomLists);
    }
}
