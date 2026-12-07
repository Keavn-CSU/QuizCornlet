using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace QuizCornlet;

internal static class QuizSettingsStore
{
    private const int DefaultBackgroundIntervalMinutes = 30;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public static IReadOnlyList<int> BackgroundIntervals { get; } = Array.AsReadOnly(new[] { 20, 30, 45, 60 });

    public static int LoadBackgroundInterval()
    {
        try
        {
            using FileStream stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "settings.json"));
            Settings? settings = JsonSerializer.Deserialize<Settings>(stream, JsonOptions);
            if (settings is not null && BackgroundIntervals.Contains(settings.BackgroundIntervalMinutes))
            {
                return settings.BackgroundIntervalMinutes;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            // Fall back to the default when no usable interval has been saved.
        }

        return DefaultBackgroundIntervalMinutes;
    }

    public static void SaveBackgroundInterval(int minutes)
    {
        if (!BackgroundIntervals.Contains(minutes))
        {
            throw new ArgumentOutOfRangeException(nameof(minutes));
        }

        string settingsPath = Path.Combine(AppContext.BaseDirectory, "settings.json");
        string pendingPath = Path.Combine(AppContext.BaseDirectory, $"{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(pendingPath, FileMode.CreateNew, FileAccess.Write))
            {
                JsonSerializer.Serialize(stream, new Settings(minutes), JsonOptions);
            }

            File.Move(pendingPath, settingsPath, overwrite: true);
        }
        finally
        {
            File.Delete(pendingPath);
        }
    }

    private sealed record Settings(int BackgroundIntervalMinutes);
}
