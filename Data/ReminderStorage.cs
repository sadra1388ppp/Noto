using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using SimpleReminders.Models;

namespace SimpleReminders.Data;

public sealed class ReminderStorage
{
    private readonly string _filePath;
    private readonly string _preferencesFilePath;
    private readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public ReminderStorage()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SimpleReminders");

        Directory.CreateDirectory(folder);
        _filePath = Path.Combine(folder, "data.json");
        _preferencesFilePath = Path.Combine(folder, "preferences.json");
    }

    public StorageData Load()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                return new StorageData();
            }

            var json = File.ReadAllText(_filePath);

            return JsonSerializer.Deserialize<StorageData>(json, _options)
                   ?? new StorageData();
        }
        catch
        {
            return new StorageData();
        }
    }

    public void Save(
        IEnumerable<Reminder> reminders,
        IEnumerable<ReminderList> lists,
        string themeId, string calendarType, string language)
    {
        var data = new StorageData
        {
            Reminders = reminders.ToList(),
            Lists = lists.ToList(),
            ThemeId = themeId,
            CalendarType = calendarType,
            Language = language
        };

        var json = JsonSerializer.Serialize(data, _options);
        WriteAtomically(_filePath, json);
        SavePreferences(themeId, calendarType, language);
    }

    public AppPreferences? LoadPreferences()
    {
        try
        {
            if (!File.Exists(_preferencesFilePath))
            {
                return null;
            }

            var json = File.ReadAllText(_preferencesFilePath);
            return JsonSerializer.Deserialize<AppPreferences>(json, _options);
        }
        catch
        {
            return null;
        }
    }

    public void SavePreferences(string themeId, string calendarType, string language)
    {
        var preferences = new AppPreferences
        {
            ThemeId = themeId,
            CalendarType = calendarType,
            Language = language
        };

        var json = JsonSerializer.Serialize(preferences, _options);
        WriteAtomically(_preferencesFilePath, json);
    }

    private static void WriteAtomically(string path, string content)
    {
        var temporaryPath = path + ".tmp";
        File.WriteAllText(temporaryPath, content);
        File.Move(temporaryPath, path, overwrite: true);
    }
}

public sealed class AppPreferences
{
    public string ThemeId { get; set; } = "warm-sand";
    public string CalendarType { get; set; } = "jalali";
    public string Language { get; set; } = "fa";
}

public sealed class StorageData
{
    public List<Reminder> Reminders { get; set; } = [];

    public List<ReminderList> Lists { get; set; } = [];

    public string ThemeId { get; set; } = "warm-sand";
    public string CalendarType { get; set; } = "jalali";
    public string Language { get; set; } = "fa";
}
