using System;
using System.IO;
using System.Text.Json;

namespace QuizCornlet;

internal sealed record QuizCard(string Prompt, string[] Choices, int CorrectChoiceIndex);

internal static class QuizCardStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public static void Save(QuizCard card)
    {
        string directory = Path.Combine(AppContext.BaseDirectory, "Cards");
        Directory.CreateDirectory(directory);

        string cardPath = Path.Combine(directory, $"{DateTime.UtcNow.Ticks:D19}-{Guid.NewGuid():N}.json");
        string pendingPath = Path.ChangeExtension(cardPath, ".tmp");
        try
        {
            using (var stream = new FileStream(pendingPath, FileMode.CreateNew, FileAccess.Write))
            {
                JsonSerializer.Serialize(stream, card, JsonOptions);
            }

            File.Move(pendingPath, cardPath);
        }
        finally
        {
            File.Delete(pendingPath);
        }
    }
}
