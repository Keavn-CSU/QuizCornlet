using System.Windows;
using System.Windows.Controls;

namespace QuizCornlet;

public partial class MainWindow : Window
{
    private const double CornerMargin = 16;
    private const double ExpandedWidth = 280;
    private const double ExpandedHeight = 232;
    private const double EditorWidth = 360;
    private const double EditorHeight = 410;
    private const double CollapsedSize = 44;
    private readonly WidgetController _controller = new();

    public MainWindow()
    {
        InitializeComponent();
        Render();
    }

    private void Render()
    {
        PhaseTitle.Text = _controller.Phase switch
        {
            WidgetPhase.Quiz => "Begin Quiz",
            WidgetPhase.BackgroundQuiz => "Background Quiz",
            WidgetPhase.Settings => "Settings",
            WidgetPhase.AddQuizCard => "Add Quiz Card",
            _ => "QuizCornlet"
        };

        bool isLauncher = _controller.Phase == WidgetPhase.Launcher;
        bool isEditingCard = _controller.Phase == WidgetPhase.AddQuizCard;
        LauncherActions.Visibility = isLauncher ? Visibility.Visible : Visibility.Collapsed;
        BackButton.Visibility = isLauncher ? Visibility.Collapsed : Visibility.Visible;
        CardEditor.Visibility = isEditingCard ? Visibility.Visible : Visibility.Collapsed;

        bool isCollapsed = _controller.IsCollapsed;
        ExpandedView.Visibility = isCollapsed ? Visibility.Collapsed : Visibility.Visible;
        ExpandButton.Visibility = isCollapsed ? Visibility.Visible : Visibility.Collapsed;

        double expandedWidth = isEditingCard ? EditorWidth : ExpandedWidth;
        double expandedHeight = isEditingCard ? EditorHeight : ExpandedHeight;
        Width = isCollapsed ? CollapsedSize : expandedWidth;
        Height = isCollapsed ? CollapsedSize : expandedHeight;

        Rect workArea = SystemParameters.WorkArea;
        Left = workArea.Right - Width - CornerMargin;
        Top = workArea.Bottom - Height - CornerMargin;
    }

    private void OnNavigateClicked(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: WidgetPhase phase })
        {
            _controller.NavigateTo(phase);
            Render();
        }
    }

    private void OnToggleCollapseClicked(object sender, RoutedEventArgs e)
    {
        _controller.ToggleCollapsed();
        Render();
    }

    private void OnCloseClicked(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
