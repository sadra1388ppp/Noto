using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace SimpleReminders.Localization;

public static class LanguageService
{
    private static readonly IReadOnlyDictionary<string, string> PersianTranslations =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["REMINDERS"] = "یادآورها",
            ["Minimize"] = "کوچک‌کردن",
            ["Maximize"] = "بزرگ‌نمایی",
            ["Restore Down"] = "بازگردانی پنجره",
            ["Close"] = "بستن",
            ["Reminders"] = "یادآورها",
            ["All Reminders"] = "همهٔ یادآورها",
            ["Calendar"] = "تقویم",
            ["＋  New List"] = "＋ فهرست جدید",
            ["MY LISTS"] = "فهرست‌های من",
            ["Delete List"] = "حذف فهرست",
            ["No custom lists"] = "هنوز فهرستی نساخته‌اید",
            ["Save"] = "ذخیره",
            ["⚙  Settings"] = "⚙  تنظیمات",
            ["Everything you want to remember, in one place."] = "هر چیزی را که می‌خواهید به خاطر بسپارید، در یک جا.",
            ["Search reminders"] = "جست‌وجوی یادآورها",
            ["Reminder title"] = "عنوان یادآور",
            ["NEW REMINDER"] = "یادآور جدید",
            ["Add a task and choose when to be reminded."] = "یک کار اضافه کنید و زمان یادآوری آن را مشخص کنید.",
            ["NEW REMINDER"] = "یادآور جدید",
            ["Add a task and choose when to be reminded."] = "یک کار اضافه کنید و زمان یادآوری را مشخص کنید.",
            ["SCHEDULE"] = "زمان‌بندی",
            ["TIME"] = "ساعت",
            ["NOTIFY BEFORE"] = "اعلان پیش از موعد",
            ["minutes before"] = "دقیقه قبل",
            ["What do you need to remember?"] = "چه چیزی را باید به خاطر بسپارید؟",
            ["SCHEDULE"] = "زمان‌بندی",
            ["Optional time and advance alert"] = "تعیین زمان و اعلان پیش از موعد (اختیاری)",
            ["TIME"] = "ساعت",
            ["NOTIFY BEFORE"] = "اعلان پیش از موعد",
            ["minutes before"] = "دقیقه زودتر",
            ["Choose date"] = "انتخاب تاریخ",
            ["Type a date, for example: tomorrow, Oct 12, or 12/10/2026"] = "تاریخ را وارد کنید؛ مثلاً فردا، ۱۲ آبان یا ۱۴۰۵/۰۸/۱۲",
            ["Choose a date from the calendar"] = "انتخاب تاریخ از تقویم",
            ["Choose a due date"] = "انتخاب تاریخ سررسید",
            ["Pick a date or type one directly above."] = "تاریخ را از تقویم انتخاب کنید یا در کادر بالا بنویسید.",
            ["Choose a date in the selected calendar."] = "تاریخ را بر اساس تقویم انتخاب‌شده مشخص کنید.",
            ["Select time"] = "انتخاب ساعت",
            ["SELECT TIME"] = "انتخاب ساعت",
            ["Use a 24-hour clock"] = "از قالب ۲۴ ساعته استفاده کنید",
            ["24-hour format"] = "قالب ۲۴ ساعته",
            ["Hour"] = "ساعت",
            ["Minute"] = "دقیقه",
            ["Now"] = "اکنون",
            ["Done"] = "تأیید",
            ["At reminder time"] = "در زمان یادآور",
            ["1 minute before"] = "۱ دقیقه قبل",
            ["5 minutes before"] = "۵ دقیقه قبل",
            ["10 minutes before"] = "۱۰ دقیقه قبل",
            ["15 minutes before"] = "۱۵ دقیقه قبل",
            ["30 minutes before"] = "۳۰ دقیقه قبل",
            ["1 hour before"] = "۱ ساعت قبل",
            ["1 day before"] = "۱ روز قبل",
            ["Time"] = "زمان",
            ["Notify before"] = "اعلان پیش از موعد",
            ["minutes"] = "دقیقه",
            ["Enter a valid time between 00:00 and 23:59."] = "زمان معتبری بین ۰۰:۰۰ تا ۲۳:۵۹ وارد کنید.",
            ["Invalid Time"] = "زمان نامعتبر",
            ["Choose a date before setting a time."] = "پیش از تعیین زمان، یک تاریخ انتخاب کنید.",
            ["Enter a number between 0 and 10080."] = "عددی بین ۰ تا ۱۰۰۸۰ وارد کنید.",
            ["Invalid Notification Lead"] = "زمان اعلان نامعتبر",
            ["Noto reminder"] = "یادآور Noto",
            ["REMINDER ALARM"] = "آلارم یادآور",
            ["Your reminder is due."] = "زمان یادآور فرا رسیده است.",
            ["Stop alarm"] = "توقف آلارم",
            ["Stop all"] = "توقف همه آلارم‌ها",
            ["Due now"] = "موعد فرا رسیده",
            ["Use 24-hour time, for example 09:30"] = "زمان را به قالب ۲۴ ساعته وارد کنید؛ مثلاً ۰۹:۳۰",
            ["Minutes before the reminder"] = "چند دقیقه پیش از زمان یادآور",
            ["Your reminder is due now."] = "زمان یادآور فرا رسیده است.",
            ["Today"] = "امروز",
            ["Tomorrow"] = "فردا",
            ["Clear"] = "پاک‌کردن",
            ["Add Reminder"] = "افزودن یادآور",
            ["Delete reminder"] = "حذف یادآور",
            ["No reminders"] = "یادآوری‌ای وجود ندارد",
            ["No reminders scheduled"] = "هیچ یادآوری‌ای برای این روز زمان‌بندی نشده است.",
            ["Add your first reminder above."] = "اولین یادآور خود را از قسمت بالا اضافه کنید.",
            ["Plan ahead, see your workload, and jump between dates with ease."] = "برنامه‌ریزی کنید، کارهایتان را ببینید و به‌راحتی بین تاریخ‌ها جابه‌جا شوید.",
            ["MONTH VIEW"] = "نمای ماهانه",
            ["October 2026"] = "اکتبر ۲۰۲۶",
            ["0 reminders scheduled"] = "۰ یادآوری زمان‌بندی‌شده",
            ["SUN"] = "ی",
            ["MON"] = "د",
            ["TUE"] = "س",
            ["WED"] = "چ",
            ["THU"] = "پ",
            ["FRI"] = "ج",
            ["SAT"] = "ش",
            ["SELECTED DAY"] = "روز انتخاب‌شده",
            ["Your plan for this day"] = "برنامهٔ شما برای این روز",
            ["scheduled"] = "زمان‌بندی‌شده",
            ["Completed"] = "انجام‌شده",
            ["Pending"] = "در انتظار",
            ["Nothing scheduled for this day."] = "برای این روز چیزی زمان‌بندی نشده است.",
            ["Settings"] = "تنظیمات",
            ["Manage your Noto workspace preferences."] = "تنظیمات و ترجیحات برنامهٔ Noto را مدیریت کنید.",
            ["Open theme settings"] = "باز کردن تنظیمات تم",
            ["Theme"] = "تم",
            ["Choose the colors and mood of Noto."] = "رنگ‌ها و حس‌وحال Noto را انتخاب کنید.",
            ["WARM SAND"] = "شن گرم",
            ["Open calendar settings"] = "باز کردن تنظیمات تقویم",
            ["Choose between Gregorian and Persian dates."] = "تقویم میلادی یا شمسی را انتخاب کنید.",
            ["Gregorian"] = "میلادی",
            ["‹  Settings"] = "‹  تنظیمات",
            ["Choose the look that works best for you."] = "ظاهر دلخواه خود را انتخاب کنید.",
            ["Professional Light"] = "روشن حرفه‌ای",
            ["Clean and balanced"] = "ساده و متعادل",
            ["Graphite Dark"] = "گرافیتی تیره",
            ["Focused dark mode"] = "حالت تیره و متمرکز",
            ["Rose Quartz"] = "کوارتز صورتی",
            ["Soft rose and blush"] = "صورتی ملایم",
            ["Midnight Indigo"] = "نیلی شبانه",
            ["Deep indigo tones"] = "طیف نیلی عمیق",
            ["Warm Sand"] = "شن گرم",
            ["Warm neutral palette"] = "رنگ‌های گرم و خنثی",
            ["Your choice is saved automatically."] = "انتخاب شما به‌صورت خودکار ذخیره می‌شود.",
            ["Choose the calendar used in your calendar view."] = "تقویمی را که در نمای تقویم استفاده می‌شود انتخاب کنید.",
            ["Gregorian calendar"] = "تقویم میلادی",
            ["Persian calendar"] = "تقویم شمسی",
            ["Persian (Solar Hijri) calendar"] = "تقویم هجری شمسی",
            ["One quick question"] = "یک سؤال کوتاه",
            ["Did you actually finish this, or are you trying to fool me?"] = "این یادآور را واقعاً انجام داده‌اید؟",
            ["This reminder will be marked as completed."] = "این یادآور به‌عنوان انجام‌شده علامت‌گذاری می‌شود.",
            ["Not yet"] = "هنوز نه",
            ["Yes, complete"] = "بله، انجام شد",
            ["Open language settings"] = "باز کردن تنظیمات زبان",
            ["Language"] = "زبان",
            ["Choose the app language."] = "زبان برنامه را انتخاب کنید.",
            ["Alarm"] = "آلارم",
            ["Choose a longer sound for due-time alarms."] = "برای آلارم زمان سررسید، صدایی طولانی‌تر انتخاب کنید.",
            ["Choose a longer melody for due-time alarms. Each preview plays its full tone."] = "برای آلارم زمان سررسید یک ملودی طولانی انتخاب کنید؛ پیش‌نمایش، صدای کامل را پخش می‌کند.",
            ["Notification"] = "اعلان",
            ["Choose the sound used for notifications."] = "صدایی را که هنگام نمایش اعلان پخش می‌شود انتخاب کنید.",
            ["Choose the short sound played when a reminder notification appears."] = "صدای کوتاهی را برای زمان نمایش اعلان یادآور انتخاب کنید.",
            ["Choose a sound and tap it to preview."] = "برای شنیدن و انتخاب هر صدا، روی آن بزنید.",
            ["Aurora"] = "شفق",
            ["A rising, layered bell chime"] = "زنگ چندلایه با اوج‌گیری تدریجی",
            ["Pulse"] = "ضربان",
            ["A calm, rhythmic double beat"] = "دو ضرباهنگ آرام و منظم",
            ["Digital"] = "دیجیتال",
            ["A crisp electronic arpeggio"] = "توالی الکترونیکی شفاف و سریع",
            ["Bloom"] = "شکوفه",
            ["A warm, soft layered tone"] = "صدایی گرم، نرم و چندلایه",
            ["Orbit"] = "مدار",
            ["A smooth, falling bell sequence"] = "زنجیره‌ای نرم از نت‌های نزولی",
            ["Signal"] = "سیگنال",
            ["A focused two-tone alert"] = "هشداری واضح با دو تُن متفاوت",
            ["▶  Preview & select"] = "▶  شنیدن و انتخاب",
            ["Grand Bell"] = "زنگ باشکوه",
            ["A rich, layered ceremonial chime"] = "زنگی باشکوه، چندلایه و پرطنین",
            ["Classic"] = "کلاسیک",
            ["A measured, clock-style melody"] = "ملودی منظم با حال‌وهوای ساعت",
            ["Serenity"] = "آرامش",
            ["A warm, slow harmonic progression"] = "ملودی آرام و هماهنگ با صدایی گرم",
            ["Crescendo"] = "اوج‌گیر",
            ["A rising sequence with a confident finish"] = "نت‌هایی رو به اوج با پایانی قدرتمند",
            ["Celeste"] = "آسمانی",
            ["A bright, spacious bell melody"] = "ملودی زنگی روشن و کشیده",
            ["Deep Resonance"] = "طنین عمیق",
            ["A low, resonant multi-note call"] = "صدایی بم، پرطنین و چندنتی",
            ["English"] = "انگلیسی",
            ["Persian"] = "فارسی",
            ["Choose how Noto appears across the app."] = "زبان نمایش تمام بخش‌های Noto را انتخاب کنید.",
            ["Use Noto in English."] = "استفاده از Noto به زبان انگلیسی.",
            ["Use Noto in Persian."] = "استفاده از Noto به زبان فارسی.",
            ["Invalid Due Date"] = "تاریخ نامعتبر",
            ["Delete this completed reminder?"] = "یادآور انجام‌شده حذف شود؟",
            ["What happened? Got tired already and gave up so quickly?"] = "این یادآور هنوز انجام نشده است. آیا از حذف آن مطمئن هستید؟",
            ["Delete Reminder"] = "حذف یادآور",
            ["A list with this name already exists."] = "فهرستی با این نام از قبل وجود دارد.",
            ["Simple Reminders"] = "یادآور"
        };

    private static readonly IReadOnlyDictionary<string, string> EnglishTranslations =
        PersianTranslations
            .GroupBy(pair => pair.Value, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First().Key, StringComparer.Ordinal);

    private sealed class OriginalText
    {
        public bool TextCaptured;
        public string? Text;
        public bool ContentCaptured;
        public string? Content;
        public bool HeaderCaptured;
        public string? Header;
        public bool ToolTipCaptured;
        public string? ToolTip;
    }

    private static readonly ConditionalWeakTable<DependencyObject, OriginalText> OriginalTexts = new();

    public static bool IsPersian(string? languageId) =>
        string.Equals(languageId, "fa", StringComparison.OrdinalIgnoreCase);

    public static string NormalizeLanguageId(string? languageId) =>
        IsPersian(languageId) ? "fa" : "en";

    public static string Translate(string value, string? languageId)
    {
        if (string.IsNullOrEmpty(value) || !IsPersian(languageId))
        {
            return value;
        }

        return PersianTranslations.TryGetValue(value, out var persian) ? persian : value;
    }

    private static string GetSourceText(string value) =>
        EnglishTranslations.TryGetValue(value, out var english) ? english : value;

    public static void Apply(DependencyObject root, string? languageId)
    {
        var persian = IsPersian(languageId);
        var culture = CultureInfo.GetCultureInfo(persian ? "fa-IR" : "en-US");
        Thread.CurrentThread.CurrentCulture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;

        var direction = persian ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        var language = XmlLanguage.GetLanguage(culture.IetfLanguageTag);

        if (root is FrameworkElement rootElement)
        {
            rootElement.FlowDirection = direction;
            rootElement.Language = language;
        }
        else if (root is FrameworkContentElement rootContentElement)
        {
            rootContentElement.Language = language;
        }

        ApplyNode(root, root, persian, culture, new HashSet<DependencyObject>());
    }

    private static void ApplyNode(
        DependencyObject node,
        DependencyObject root,
        bool persian,
        CultureInfo culture,
        HashSet<DependencyObject> visited)
    {
        if (!visited.Add(node))
        {
            return;
        }

        var state = OriginalTexts.GetValue(node, _ => new OriginalText());

        if (node is FrameworkElement element)
        {
            if (!ReferenceEquals(node, root))
            {
                element.ClearValue(FrameworkElement.FlowDirectionProperty);
                element.ClearValue(FrameworkElement.LanguageProperty);
            }

            if (!BindingOperations.IsDataBound(element, FrameworkElement.ToolTipProperty))
            {
                if (!state.ToolTipCaptured)
                {
                    state.ToolTip = element.ToolTip is string toolTip ? GetSourceText(toolTip) : null;
                    state.ToolTipCaptured = true;
                }
                if (state.ToolTip is not null)
                {
                    element.ToolTip = Translate(state.ToolTip, persian ? "fa" : "en");
                }
            }
        }
        else if (node is FrameworkContentElement contentElement)
        {
            if (!ReferenceEquals(node, root))
            {
                contentElement.ClearValue(FrameworkContentElement.LanguageProperty);
            }
        }

        if (node is TextBlock textBlock)
        {
            if (textBlock.Tag as string != "UserContent" &&
                !BindingOperations.IsDataBound(textBlock, TextBlock.TextProperty))
            {
                if (!state.TextCaptured)
                {
                    state.Text = GetSourceText(textBlock.Text);
                    state.TextCaptured = true;
                }
                textBlock.Text = Translate(state.Text ?? string.Empty, persian ? "fa" : "en");
            }
            if (textBlock.TextAlignment != TextAlignment.Center)
            {
                textBlock.TextAlignment = persian ? TextAlignment.Right : TextAlignment.Left;
            }
        }
        else if (node is AccessText accessText)
        {
            if (!state.TextCaptured)
            {
                state.Text = GetSourceText(accessText.Text);
                state.TextCaptured = true;
            }
            accessText.Text = Translate(state.Text ?? string.Empty, persian ? "fa" : "en");
        }
        else if (node is Run run)
        {
            if (!state.TextCaptured)
            {
                state.Text = GetSourceText(run.Text);
                state.TextCaptured = true;
            }
            run.Text = Translate(state.Text ?? string.Empty, persian ? "fa" : "en");
        }
        else if (node is TextBox textBox)
        {
            textBox.TextAlignment = persian ? TextAlignment.Right : TextAlignment.Left;
        }

        if (node is ButtonBase button &&
            button.HorizontalContentAlignment is HorizontalAlignment.Left or HorizontalAlignment.Right)
        {
            button.HorizontalContentAlignment = persian ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        }

        if (node is ContentControl contentControl &&
            !BindingOperations.IsDataBound(contentControl, ContentControl.ContentProperty) &&
            contentControl.Content is string content)
        {
            if (!state.ContentCaptured)
            {
                state.Content = GetSourceText(content);
                state.ContentCaptured = true;
            }
            contentControl.Content = Translate(state.Content ?? string.Empty, persian ? "fa" : "en");
        }

        if (node is HeaderedContentControl headeredContent &&
            !BindingOperations.IsDataBound(headeredContent, HeaderedContentControl.HeaderProperty) &&
            headeredContent.Header is string header)
        {
            if (!state.HeaderCaptured)
            {
                state.Header = GetSourceText(header);
                state.HeaderCaptured = true;
            }
            headeredContent.Header = Translate(state.Header ?? string.Empty, persian ? "fa" : "en");
        }
        else if (node is HeaderedItemsControl headeredItems &&
                 !BindingOperations.IsDataBound(headeredItems, HeaderedItemsControl.HeaderProperty) &&
                 headeredItems.Header is string itemsHeader)
        {
            if (!state.HeaderCaptured)
            {
                state.Header = GetSourceText(itemsHeader);
                state.HeaderCaptured = true;
            }
            headeredItems.Header = Translate(state.Header ?? string.Empty, persian ? "fa" : "en");
        }

        if (node is Popup popup && popup.Child is DependencyObject popupChild)
        {
            ApplyNode(popupChild, root, persian, culture, visited);
        }

        if (node is Visual or Visual3D)
        {
            var childCount = VisualTreeHelper.GetChildrenCount(node);
            for (var index = 0; index < childCount; index++)
            {
                ApplyNode(VisualTreeHelper.GetChild(node, index), root, persian, culture, visited);
            }
        }

        try
        {
            foreach (var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>())
            {
                ApplyNode(child, root, persian, culture, visited);
            }
        }
        catch (InvalidOperationException)
        {
            // Some visual-only WPF nodes do not expose logical children.
        }
    }
}
