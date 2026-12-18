using System;
using System.Collections.Generic;
using System.IO;
using System.Media;

namespace SimpleReminders.Services;

/// <summary>
/// Generates original WAV soundbanks for short notification cues and longer,
/// melodic reminder alarms. No external audio files or system sound themes are required.
/// </summary>
public sealed class AlarmSoundLibrary : IDisposable
{
    private const int SampleRate = 44100;
    private readonly Dictionary<string, SoundPlayer> _notificationPlayers = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SoundPlayer> _alarmPlayers = new(StringComparer.OrdinalIgnoreCase);

    public AlarmSoundLibrary()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SimpleReminders",
            "SoundLibraryV4");

        Directory.CreateDirectory(folder);

        LoadPlayers(Path.Combine(folder, "Notifications"), CreateNotificationDefinitions(), _notificationPlayers);
        LoadPlayers(Path.Combine(folder, "Alarms"), CreateAlarmDefinitions(), _alarmPlayers);
    }

    private static void LoadPlayers(
        string folder,
        IReadOnlyList<SoundDefinition> definitions,
        IDictionary<string, SoundPlayer> players)
    {
        Directory.CreateDirectory(folder);

        foreach (var definition in definitions)
        {
            var path = Path.Combine(folder, definition.Id + ".wav");
            if (!File.Exists(path))
            {
                WriteWaveFile(path, definition);
            }

            var player = new SoundPlayer(path);
            player.Load();
            players.Add(definition.Id, player);
        }
    }

    public void PlayNotification(string soundId) => PlayFrom(_notificationPlayers, soundId);

    public bool IsAlarmLooping { get; private set; }

    public void PlayAlarm(string soundId)
    {
        IsAlarmLooping = false;
        PlayFrom(_alarmPlayers, soundId);
    }

    public void PlayAlarmLooping(string soundId)
    {
        StopPlayers(_alarmPlayers);
        IsAlarmLooping = false;

        if (_alarmPlayers.TryGetValue(soundId, out var player))
        {
            player.PlayLooping();
            IsAlarmLooping = true;
        }
    }

    // Backward-compatible alias.
    public void Play(string soundId) => PlayAlarm(soundId);

    private static void PlayFrom(IDictionary<string, SoundPlayer> players, string soundId)
    {
        StopPlayers(players);

        if (players.TryGetValue(soundId, out var player))
        {
            player.Play();
        }
    }

    public void StopAlarm()
    {
        StopPlayers(_alarmPlayers);
        IsAlarmLooping = false;
    }

    public void Stop()
    {
        StopPlayers(_notificationPlayers);
        StopPlayers(_alarmPlayers);
    }

    private static void StopPlayers(IDictionary<string, SoundPlayer> players)
    {
        foreach (var player in players.Values)
        {
            player.Stop();
        }
    }

    public void Dispose()
    {
        Stop();

        foreach (var player in _notificationPlayers.Values)
        {
            player.Dispose();
        }

        foreach (var player in _alarmPlayers.Values)
        {
            player.Dispose();
        }

        _notificationPlayers.Clear();
        _alarmPlayers.Clear();
    }

    private static IReadOnlyList<SoundDefinition> CreateNotificationDefinitions() =>
    [
        new("aurora", 1.55,
        [
            new(0.00, 0.92, 659.25, 0.30, 0.16, 0.08, 0.015, 0.34, 1.7),
            new(0.17, 1.00, 830.61, 0.25, 0.16, 0.08, 0.015, 0.36, 1.6),
            new(0.36, 1.08, 987.77, 0.22, 0.15, 0.07, 0.012, 0.38, 1.5)
        ]),
        new("pulse", 1.55,
        [
            new(0.00, 0.17, 523.25, 0.38, 0.10, 0.025, 0.008, 0.075, 3.4),
            new(0.22, 0.17, 659.25, 0.36, 0.10, 0.025, 0.008, 0.075, 3.4),
            new(0.78, 0.17, 523.25, 0.38, 0.10, 0.025, 0.008, 0.075, 3.4),
            new(1.00, 0.17, 659.25, 0.36, 0.10, 0.025, 0.008, 0.075, 3.4)
        ]),
        new("digital", 1.55,
        [
            new(0.00, 0.19, 587.33, 0.26, 0.48, 0.18, 0.004, 0.075, 2.8),
            new(0.14, 0.19, 739.99, 0.26, 0.48, 0.18, 0.004, 0.075, 2.8),
            new(0.28, 0.19, 880.00, 0.26, 0.48, 0.18, 0.004, 0.075, 2.8),
            new(0.42, 0.26, 1174.66, 0.28, 0.48, 0.18, 0.004, 0.11, 2.5)
        ]),
        new("bloom", 1.75,
        [
            new(0.00, 1.15, 392.00, 0.22, 0.035, 0.015, 0.16, 0.58, 0.55),
            new(0.08, 1.15, 493.88, 0.19, 0.035, 0.015, 0.18, 0.60, 0.52),
            new(0.26, 1.18, 587.33, 0.17, 0.035, 0.015, 0.20, 0.62, 0.48),
            new(0.54, 0.92, 783.99, 0.10, 0.08, 0.04, 0.12, 0.48, 0.65)
        ]),
        new("orbit", 1.65,
        [
            new(0.00, 0.48, 1046.50, 0.24, 0.24, 0.12, 0.008, 0.18, 2.0),
            new(0.24, 0.48, 880.00, 0.25, 0.24, 0.12, 0.008, 0.18, 2.0),
            new(0.48, 0.48, 698.46, 0.26, 0.24, 0.12, 0.008, 0.18, 2.0),
            new(0.72, 0.64, 523.25, 0.26, 0.22, 0.10, 0.008, 0.23, 1.8)
        ]),
        new("signal", 1.55,
        [
            new(0.00, 0.18, 932.33, 0.31, 0.35, 0.14, 0.004, 0.07, 3.0),
            new(0.22, 0.18, 698.46, 0.31, 0.35, 0.14, 0.004, 0.07, 3.0),
            new(0.72, 0.18, 987.77, 0.31, 0.35, 0.14, 0.004, 0.07, 3.0),
            new(0.94, 0.18, 740.00, 0.31, 0.35, 0.14, 0.004, 0.07, 3.0)
        ])
    ];

    private static IReadOnlyList<SoundDefinition> CreateAlarmDefinitions() =>
    [
        // Grand Bell: five measured strikes with warm, resonant overtones.
        ExtendAlarmDefinition(new("grand", 7.4,
        [
            new(0.05, 2.1, 523.25, 0.18, 0.22, 0.10, 0.025, 0.85, 0.72),
            new(0.08, 2.0, 659.25, 0.12, 0.12, 0.05, 0.025, 0.82, 0.78),
            new(1.42, 1.9, 659.25, 0.17, 0.20, 0.08, 0.025, 0.82, 0.72),
            new(1.45, 1.8, 783.99, 0.11, 0.12, 0.05, 0.025, 0.78, 0.76),
            new(2.82, 1.9, 783.99, 0.16, 0.18, 0.08, 0.025, 0.82, 0.70),
            new(2.85, 1.8, 987.77, 0.10, 0.12, 0.05, 0.025, 0.78, 0.75),
            new(4.22, 2.4, 659.25, 0.16, 0.20, 0.08, 0.025, 1.10, 0.65),
            new(4.25, 2.5, 783.99, 0.12, 0.12, 0.06, 0.025, 1.15, 0.63)
        ]), 60.0, 7.5),

        // Classic: an original clock-style phrase, not a Windows system sound.
        ExtendAlarmDefinition(new("classic", 7.4,
        [
            new(0.10, 1.25, 784.00, 0.17, 0.16, 0.06, 0.012, 0.48, 1.00),
            new(0.56, 1.25, 659.25, 0.17, 0.16, 0.06, 0.012, 0.48, 1.00),
            new(1.72, 1.35, 698.46, 0.18, 0.17, 0.07, 0.012, 0.52, 0.95),
            new(2.20, 1.35, 587.33, 0.17, 0.15, 0.06, 0.012, 0.52, 0.95),
            new(3.42, 1.45, 659.25, 0.18, 0.16, 0.07, 0.012, 0.55, 0.88),
            new(4.05, 1.45, 523.25, 0.17, 0.15, 0.06, 0.012, 0.55, 0.88),
            new(5.36, 1.65, 587.33, 0.16, 0.15, 0.06, 0.015, 0.70, 0.82),
            new(5.90, 1.50, 783.99, 0.12, 0.13, 0.05, 0.015, 0.68, 0.82)
        ]), 60.0, 7.5),

        // Serenity: sustained, overlapping harmony with a slow melodic top line.
        ExtendAlarmDefinition(new("serene", 7.4,
        [
            new(0.00, 3.2, 261.63, 0.13, 0.10, 0.04, 0.55, 1.25, 0.35),
            new(0.10, 3.0, 329.63, 0.11, 0.08, 0.04, 0.60, 1.15, 0.36),
            new(0.22, 3.1, 392.00, 0.10, 0.08, 0.03, 0.62, 1.20, 0.35),
            new(2.15, 2.8, 493.88, 0.12, 0.12, 0.05, 0.45, 1.15, 0.38),
            new(3.35, 3.0, 587.33, 0.11, 0.10, 0.04, 0.55, 1.20, 0.34),
            new(4.35, 2.8, 392.00, 0.10, 0.08, 0.03, 0.50, 1.10, 0.34)
        ]), 60.0, 7.5),

        // Crescendo: deliberate rising notes leading into a confident chord.
        ExtendAlarmDefinition(new("crescendo", 7.4,
        [
            new(0.15, 1.3, 392.00, 0.10, 0.10, 0.04, 0.08, 0.55, 0.82),
            new(1.20, 1.4, 440.00, 0.13, 0.12, 0.05, 0.08, 0.58, 0.78),
            new(2.25, 1.5, 523.25, 0.15, 0.15, 0.06, 0.08, 0.62, 0.74),
            new(3.35, 1.6, 659.25, 0.17, 0.16, 0.07, 0.08, 0.70, 0.72),
            new(4.50, 2.5, 783.99, 0.18, 0.18, 0.08, 0.10, 1.20, 0.66),
            new(4.55, 2.4, 987.77, 0.12, 0.12, 0.05, 0.10, 1.15, 0.66),
            new(4.60, 2.3, 1174.66, 0.08, 0.10, 0.04, 0.12, 1.10, 0.65)
        ]), 60.0, 7.5),

        // Celeste: a spacious, bell-like arpeggio with long overlapping tails.
        ExtendAlarmDefinition(new("celeste", 7.4,
        [
            new(0.10, 2.0, 659.25, 0.16, 0.30, 0.15, 0.015, 0.95, 0.60),
            new(0.82, 2.0, 783.99, 0.15, 0.28, 0.14, 0.015, 0.95, 0.60),
            new(1.55, 2.1, 987.77, 0.14, 0.26, 0.13, 0.015, 1.00, 0.58),
            new(2.30, 2.2, 1174.66, 0.13, 0.24, 0.12, 0.015, 1.05, 0.56),
            new(3.20, 2.4, 987.77, 0.14, 0.24, 0.12, 0.015, 1.15, 0.54),
            new(4.12, 2.6, 783.99, 0.14, 0.26, 0.13, 0.015, 1.25, 0.52),
            new(5.10, 2.2, 659.25, 0.13, 0.22, 0.10, 0.015, 1.20, 0.52)
        ]), 60.0, 7.5),

        // Deep Resonance: lower, fuller notes with a ceremonial cadence.
        ExtendAlarmDefinition(new("deep", 7.4,
        [
            new(0.05, 2.4, 196.00, 0.23, 0.32, 0.15, 0.025, 1.10, 0.60),
            new(0.08, 2.3, 293.66, 0.13, 0.22, 0.10, 0.025, 1.00, 0.62),
            new(1.82, 2.2, 220.00, 0.22, 0.30, 0.14, 0.025, 1.00, 0.62),
            new(1.85, 2.1, 329.63, 0.13, 0.20, 0.09, 0.025, 0.95, 0.62),
            new(3.62, 2.5, 261.63, 0.23, 0.30, 0.14, 0.025, 1.15, 0.58),
            new(3.66, 2.4, 392.00, 0.14, 0.20, 0.09, 0.025, 1.10, 0.58),
            new(5.12, 2.2, 196.00, 0.18, 0.28, 0.12, 0.025, 1.25, 0.55),
            new(5.15, 2.2, 261.63, 0.13, 0.18, 0.08, 0.025, 1.20, 0.55)
        ]), 60.0, 7.5)
    ];

    private static SoundDefinition ExtendAlarmDefinition(
        SoundDefinition source,
        double totalDurationSeconds,
        double repeatIntervalSeconds)
    {
        var tones = new List<Tone>();

        for (var offset = 0.0; offset < totalDurationSeconds; offset += repeatIntervalSeconds)
        {
            foreach (var tone in source.Tones)
            {
                var start = offset + tone.StartSeconds;
                if (start >= totalDurationSeconds)
                {
                    continue;
                }

                var duration = Math.Min(tone.DurationSeconds, totalDurationSeconds - start);
                tones.Add(tone with
                {
                    StartSeconds = start,
                    DurationSeconds = duration
                });
            }
        }

        return new SoundDefinition(source.Id, totalDurationSeconds, [.. tones]);
    }

    private static void WriteWaveFile(string path, SoundDefinition definition)
    {
        var sampleCount = (int)Math.Ceiling(definition.DurationSeconds * SampleRate);
        var mix = new double[sampleCount];

        foreach (var tone in definition.Tones)
        {
            var firstSample = Math.Max(0, (int)(tone.StartSeconds * SampleRate));
            var lastSample = Math.Min(sampleCount, (int)((tone.StartSeconds + tone.DurationSeconds) * SampleRate));

            for (var index = firstSample; index < lastSample; index++)
            {
                var elapsed = (index / (double)SampleRate) - tone.StartSeconds;
                var attackProgress = tone.AttackSeconds <= 0
                    ? 1.0
                    : Math.Clamp(elapsed / tone.AttackSeconds, 0.0, 1.0);
                var releaseProgress = tone.ReleaseSeconds <= 0
                    ? 1.0
                    : Math.Clamp((tone.DurationSeconds - elapsed) / tone.ReleaseSeconds, 0.0, 1.0);

                var attack = 0.5 - (0.5 * Math.Cos(Math.PI * attackProgress));
                var release = 0.5 - (0.5 * Math.Cos(Math.PI * releaseProgress));
                var envelope = attack * release * Math.Exp(-tone.Decay * elapsed);
                var phase = 2.0 * Math.PI * tone.Frequency * elapsed;

                var wave =
                    Math.Sin(phase) +
                    (tone.Harmonic2 * Math.Sin(phase * 2.01)) +
                    (tone.Harmonic3 * Math.Sin(phase * 3.97));

                mix[index] += wave * envelope * tone.Gain;
            }
        }

        var peak = 0.0;
        foreach (var value in mix)
        {
            peak = Math.Max(peak, Math.Abs(value));
        }

        var volumeScale = peak > 0.0001 ? 0.72 / peak : 1.0;
        var dataLength = sampleCount * sizeof(short);

        using var stream = File.Create(path);
        using var writer = new BinaryWriter(stream);
        writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + dataLength);
        writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
        writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(SampleRate);
        writer.Write(SampleRate * sizeof(short));
        writer.Write((short)sizeof(short));
        writer.Write((short)16);
        writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
        writer.Write(dataLength);

        foreach (var value in mix)
        {
            var normalized = Math.Clamp(value * volumeScale, -1.0, 1.0);
            writer.Write((short)Math.Round(normalized * short.MaxValue));
        }
    }

    private sealed record SoundDefinition(string Id, double DurationSeconds, Tone[] Tones);

    private readonly record struct Tone(
        double StartSeconds,
        double DurationSeconds,
        double Frequency,
        double Gain,
        double Harmonic2,
        double Harmonic3,
        double AttackSeconds,
        double ReleaseSeconds,
        double Decay);
}
