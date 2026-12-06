namespace QuizCornlet;

internal enum WidgetPhase
{
    Launcher,
    Quiz,
    BackgroundQuiz,
    Settings,
    AddQuizCard
}

internal sealed class WidgetController
{
    public WidgetPhase Phase { get; private set; } = WidgetPhase.Launcher;
    public bool IsCollapsed { get; private set; }

    public void NavigateTo(WidgetPhase phase)
    {
        Phase = phase;
    }

    public void ToggleCollapsed()
    {
        IsCollapsed = !IsCollapsed;
    }
}
