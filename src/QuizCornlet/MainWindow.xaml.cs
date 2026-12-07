using System;
using System.IO;
using System.Security;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace QuizCornlet;

public partial class MainWindow : Window
{
    private const double CornerMargin = 16;
    private const double ExpandedWidth = 280;
    private const double ExpandedHeight = 232;
    private const double EditorWidth = 360;
    private const double EditorHeight = 410;
    private const double CollapsedSize = 44;
    private const string PersonalizationKey = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private readonly WidgetController _controller = new();
    private ResourceDictionary? _activePalette;

    public MainWindow()
    {
        InitializeComponent();
        ApplySystemPalette();
        Render();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
    }

    protected override void OnClosed(EventArgs e)
    {
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        base.OnClosed(e);
    }

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        Dispatcher.InvokeAsync(ApplySystemPalette);
    }

    private void ApplySystemPalette()
    {
        bool highContrast = SystemParameters.HighContrast;
        ApplyPalette(isDark: !highContrast && UsesDarkAppTheme(), highContrast);
    }

    private static bool UsesDarkAppTheme()
    {
        try
        {
            return Registry.GetValue(PersonalizationKey, "AppsUseLightTheme", 1) is 0;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            return false;
        }
    }

    private void ApplyPalette(bool isDark, bool highContrast)
    {
        string paletteKey = highContrast ? "HighContrastPopupPalette" : isDark ? "DarkPopupPalette" : "LightPopupPalette";
        var palette = (ResourceDictionary)Resources[paletteKey];
        if (ReferenceEquals(palette, _activePalette))
        {
            return;
        }

        if (_activePalette is not null)
        {
            Resources.MergedDictionaries.Remove(_activePalette);
        }

        Resources.MergedDictionaries.Add(palette);
        _activePalette = palette;
        Resources[typeof(Button)] = Resources[highContrast ? "DefaultButton" : "WarmButton"];

        if (highContrast)
        {
            Resources.Remove(typeof(RadioButton));
            Resources.Remove(typeof(TextBox));
            return;
        }

        Resources[typeof(RadioButton)] = Resources["WarmRadioButton"];
        Resources[typeof(TextBox)] = Resources["WarmTextBox"];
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
