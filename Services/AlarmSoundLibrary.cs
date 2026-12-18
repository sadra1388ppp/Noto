using System;
using System.Collections.Generic;
using System.IO;
using System.Media;

namespace SimpleReminders.Services;

/// <summary>
/// Creates original, distinct PCM alarm tones and plays them without relying
/// on the Windows system notification sound palette.
/// </summary>
public sealed class AlarmSoundLibrary : IDisposable
{
    private const int SampleRate = 44100;
    private readonly Dictionary<string, SoundPlayer> _players = new(StringComparer.OrdinalIgnoreCase);

    public AlarmSoundLibrary()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SimpleReminders",
            "AlarmSoundsV2");

        Directory.CreateDirectory(folder);

        foreach (var definition in CreateDefinitions())
        {
            var path = Path.Combine(folder, definition.Id + ".wav");
            if (!File.Exists(path))
            {
                WriteWaveFile(path, definition);
            }

            var player = new SoundPlayer(path);
            player.Load();
            _players.Add(definition.Id, player);
        }
    }

    public void Play(string soundId)
    {
        Stop();

        if (_players.TryGetValue(soundId, out var player))
        {
            player.Play();
        }
    }

    public void Stop()
    {
        foreach (var player in _players.Values)
        {
            player.Stop();
        }
    }

    public void Dispose()
    {
        Stop();

        foreach (var player in _players.Values)
        {
            player.Dispose();
        }

        _players.Clear();
    }

    private static IReadOnlyList<SoundDefinition> CreateDefinitions() =>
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
