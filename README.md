# QuizCornlet

QuizCornlet is a small, always-on-top quiz widget for Windows. It displays quiz cards in a movable corner window and supports both immediate quizzes and timed background quizzes.

## Features

- **Exhibition Quiz:** show cards one after another, then shuffle the deck for another pass.
- **Background Quiz:** wait for the configured interval between cards. The widget collapses while waiting and expands when a card appears.
- **Answer feedback:** select a choice to see whether it is correct and what the correct answer was. The card advances after a short pause.
- **Add Quiz Card:** create cards in the widget, with any number of answer choices and one marked correct.
- **Settings:** choose a background interval of 20, 30, 45, or 60 minutes and an answer time limit of 30, 60, or 120 seconds.
- **Movable and collapsible window:** drag the handle in the upper-left corner to move the widget. Use Collapse and the expand control to switch between the full widget and its compact form.
- **System-aware colors:** the widget follows the Windows app light/dark preference and respects Windows high-contrast mode.

If a question times out, the current quiz ends and the widget returns to the launcher in its collapsed state. If there are no usable cards, the widget displays a status message instead.

## Requirements

- Windows (the application uses WPF and targets `net10.0-windows`).
- .NET SDK 11.0.100 or a later feature release of SDK 11. `global.json` selects this SDK line.
- .NET 10 Windows Desktop Runtime to run the built application.

## Build and run

From the repository root, run:

```powershell
dotnet build .\src\QuizCornlet\QuizCornlet.csproj
dotnet run --project .\src\QuizCornlet\QuizCornlet.csproj
```

## Quiz cards

Use **Add Quiz Card** in the widget to create a card. Enter a question, add or remove choices as needed (at least two are required), and mark one choice as correct before saving. Questions and choices must not be blank, and choices cannot be identical after trimming surrounding whitespace.

Cards are JSON files in a `Cards` folder beside the running application. A card has this shape; `correctChoiceIndex` is zero-based:

```json
{
  "prompt": "Which planet is the largest in the Solar System?",
  "choices": ["Earth", "Jupiter", "Saturn"],
  "correctChoiceIndex": 1
}
```

When saving from the widget, the filename is based on the question. If a file with that name already exists, QuizCornlet adds a numbered suffix instead of replacing it. Invalid or unreadable card files are skipped when the deck is loaded.

When launched with `dotnet run`, cards are stored under the build output directory, typically `src\QuizCornlet\bin\Debug\net10.0-windows\Cards`. Keep a backup before cleaning or replacing that output folder.

## Settings and saved data

The Settings screen saves `settings.json` beside the running application. If no valid settings file exists, QuizCornlet uses a 30-minute background interval and a 60-second answer limit.

Example:

```json
{
  "backgroundIntervalMinutes": 30,
  "answerTimeoutSeconds": 60
}
```

Settings and cards are runtime data; they are not stored in the repository's source folders by default. In particular, card files created while running from the project are kept in the build output directory.

## Project layout

- `src/QuizCornlet/MainWindow.xaml` and `MainWindow.xaml.cs` — widget shell, navigation, settings, and system palette.
- `QuizController.cs` — quiz modes, card sequencing, answer timing, and feedback timing.
- `QuizCardEditor.xaml` and `QuizCardEditor.xaml.cs` — card creation and validation.
- `QuizCardView.xaml` and `QuizCardView.xaml.cs` — question, answer, and feedback display.
- `QuizCardStore.cs` and `QuizSettingsStore.cs` — JSON persistence for cards and settings.
- `WarmControls.xaml` — light, dark, and high-contrast palettes and control styles.
