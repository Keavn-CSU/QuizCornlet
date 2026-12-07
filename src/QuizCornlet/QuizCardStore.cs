using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace QuizCornlet;

internal sealed record QuizCard(string Prompt, string[] Choices, int CorrectChoiceIndex)
{
    internal static int FindDuplicateChoiceIndex(string[] choices)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 0; index < choices.Length; index++)
        {
            if (!seen.Add(choices[index].Trim()))
            {
                return index;
            }
        }

        return -1;
    }
}

internal static class QuizCardStore
{
    private const int MaxPromptFileNameLength = 100;
    private static readonly char[] InvalidFileNameCharacters = Path.GetInvalidFileNameChars();
    private static readonly Regex ReservedDeviceName = new(
        @"^(?:CON|PRN|AUX|NUL|CONIN\$|CONOUT\$|CLOCK\$|(?:COM|LPT)[1-9¹²³])$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectRequiredConstructorParameters = true,
        WriteIndented = true
    };

    public static IReadOnlyList<QuizCard> Load()
    {
        string[] paths;
        try
        {
            paths = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Cards"), "*.json");
        }
        catch (DirectoryNotFoundException)
        {
            return [];
        }

        Array.Sort(paths, StringComparer.OrdinalIgnoreCase);
        var cards = new List<QuizCard>(paths.Length);
        foreach (string path in paths)
        {
            try
            {
                using FileStream stream = File.OpenRead(path);
                QuizCard? card = JsonSerializer.Deserialize<QuizCard>(stream, JsonOptions);
                if (card is not null && !string.IsNullOrWhiteSpace(card.Prompt) &&
                    card.Choices is { Length: >= 2 } choices && Array.TrueForAll(choices, choice => !string.IsNullOrWhiteSpace(choice)) &&
                    card.CorrectChoiceIndex >= 0 && card.CorrectChoiceIndex < choices.Length &&
                    QuizCard.FindDuplicateChoiceIndex(choices) < 0)
                {
                    cards.Add(card);
                }
            }
            catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
            {
                // An invalid or unreadable card should not stop the rest of the deck from loading.
            }
        }

        return cards;
    }

    public static void Save(QuizCard card)
    {
        string directory = Path.Combine(AppContext.BaseDirectory, "Cards");
        Directory.CreateDirectory(directory);

        string fileName = GetPromptFileName(card.Prompt);
        string pendingPath = Path.Combine(directory, $"{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(pendingPath, FileMode.CreateNew, FileAccess.Write))
            {
                JsonSerializer.Serialize(stream, card, JsonOptions);
            }

            MoveToAvailableFileName(pendingPath, directory, fileName);
        }
        finally
        {
            File.Delete(pendingPath);
        }
    }

    private static string GetPromptFileName(string prompt)
    {
        string fileName = string.Join(' ', prompt.Split(InvalidFileNameCharacters,
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).Trim(' ', '.');

        if (fileName.Length > MaxPromptFileNameLength)
        {
            int length = MaxPromptFileNameLength;
            if (char.IsHighSurrogate(fileName[length - 1]))
            {
                length--;
            }

            fileName = fileName[..length].TrimEnd(' ', '.');
        }

        if (fileName.Length == 0)
        {
            return "Quiz card";
        }

        string firstNamePart = fileName.Split('.', 2)[0].TrimEnd();
        return ReservedDeviceName.IsMatch(firstNamePart) ? $"Quiz card - {fileName}" : fileName;
    }

    private static void MoveToAvailableFileName(string pendingPath, string directory, string fileName)
    {
        for (int number = 1; ; number++)
        {
            string name = number == 1 ? $"{fileName}.json" : $"{fileName} ({number}).json";
            string cardPath = Path.Combine(directory, name);

            try
            {
                File.Move(pendingPath, cardPath);
                return;
            }
            catch (Exception exception) when ((exception is IOException or UnauthorizedAccessException) && Path.Exists(cardPath))
            {
                // Keep the existing card and try the next suffix.
            }
        }
    }
}
