using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace QuizCornlet;

internal sealed record QuizSettings(int BackgroundIntervalMinutes, int AnswerTimeoutSeconds);

internal static class QuizSettingsStore
{
    private static readonly QuizSettings DefaultSettings = new(30, 60);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public static IReadOnlyList<int> BackgroundIntervals { get; } = Array.AsReadOnly(new[] { 20, 30, 45, 60 });
    public static IReadOnlyList<int> AnswerTimeouts { get; } = Array.AsReadOnly(new[] { 30, 60, 120 });

    public static QuizSettings Load()
    {
        try
        {
            using FileStream stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "settings.json"));
            using JsonDocument document = JsonDocument.Parse(stream);
            JsonElement settings = document.RootElement;
            if (settings.ValueKind == JsonValueKind.Object)
            {
                return new QuizSettings(
                    ReadOption(settings, "backgroundIntervalMinutes", BackgroundIntervals, DefaultSettings.BackgroundIntervalMinutes),
                    ReadOption(settings, "answerTimeoutSeconds", AnswerTimeouts, DefaultSettings.AnswerTimeoutSeconds));
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            // Fall back to defaults when no usable settings file has been saved.
        }

        return DefaultSettings;
    }

    public static void Save(QuizSettings settings)
    {
        if (!BackgroundIntervals.Contains(settings.BackgroundIntervalMinutes))
        {
            throw new ArgumentOutOfRangeException(nameof(settings), "Unsupported background interval.");
        }

        if (!AnswerTimeouts.Contains(settings.AnswerTimeoutSeconds))
        {
            throw new ArgumentOutOfRangeException(nameof(settings), "Unsupported answer time limit.");
        }

        string settingsPath = Path.Combine(AppContext.BaseDirectory, "settings.json");
        string pendingPath = Path.Combine(AppContext.BaseDirectory, $"{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(pendingPath, FileMode.CreateNew, FileAccess.Write))
            {
                JsonSerializer.Serialize(stream, settings, JsonOptions);
            }

            File.Move(pendingPath, settingsPath, overwrite: true);
        }
        finally
        {
            File.Delete(pendingPath);
        }
    }

    private static int ReadOption(JsonElement settings, string propertyName, IReadOnlyList<int> options, int defaultValue)
    {
        if (settings.TryGetProperty(propertyName, out JsonElement value) && value.ValueKind == JsonValueKind.Number &&
            value.TryGetInt32(out int number) && options.Contains(number))
        {
            return number;
        }

        return defaultValue;
    }
}
