using System;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace QuizCornlet;

internal sealed record QuizCard(string Prompt, string[] Choices, int CorrectChoiceIndex);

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
        WriteIndented = true
    };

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
