using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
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
        var appDataFolder = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var folder = Path.Combine(appDataFolder, "Noto");
        var legacyFolder = Path.Combine(appDataFolder, "SimpleReminders");

        Directory.CreateDirectory(folder);
        _filePath = Path.Combine(folder, "data.json");
        _preferencesFilePath = Path.Combine(folder, "preferences.json");

        // Migrate existing installations without deleting or overwriting their
        // original files. New Noto data takes precedence when it already exists.
        CopyLegacyFileIfNeeded(Path.Combine(legacyFolder, "data.json"), _filePath);
        CopyLegacyFileIfNeeded(Path.Combine(legacyFolder, "preferences.json"), _preferencesFilePath);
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

    private static void CopyLegacyFileIfNeeded(string legacyPath, string destinationPath)
    {
        if (File.Exists(destinationPath) || !File.Exists(legacyPath))
        {
            return;
        }

        File.Copy(legacyPath, destinationPath);
    }

    private static void WriteAtomically(string path, string content)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        // A unique temporary file prevents stale or concurrent writes from
        // colliding. The final rename stays within the same directory.
        var temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";

        try
        {
            File.WriteAllText(temporaryPath, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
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
