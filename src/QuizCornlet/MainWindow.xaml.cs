using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;

namespace QuizCornlet;

public partial class MainWindow : Window
{
    private const double CornerMargin = 16;
    private const double ExpandedWidth = 280;
    private const double ExpandedHeight = 232;
    private const double DetailWidth = 360;
    private const double DetailHeight = 410;
    private const double SettingsHeight = 340;
    private const double CollapsedSize = 44;
    private const string PersonalizationKey = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private readonly WidgetController _controller = new();
    private readonly QuizController _quizController;
    private readonly DispatcherTimer _countdownTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private ResourceDictionary? _activePalette;
    private Point? _draggedBottomRight;
    private bool _isDragging;

    public MainWindow()
    {
        InitializeComponent();
        _quizController = new QuizController(QuizView);
        _quizController.PhaseChanged += OnQuizPhaseChanged;
        _quizController.TimedOut += OnQuizTimedOut;
        QuizView.AnswerSelected += _quizController.SubmitAnswer;
        _countdownTimer.Tick += OnCountdownTick;
        AddSettingsOptions(BackgroundIntervals, QuizSettingsStore.BackgroundIntervals, "minutes");
        AddSettingsOptions(AnswerTimeouts, QuizSettingsStore.AnswerTimeouts, "seconds");

        ApplySystemPalette();
        Render();
    }

    private static void AddSettingsOptions(Panel panel, IReadOnlyList<int> values, string unit)
    {
        foreach (int value in values)
        {
            panel.Children.Add(new RadioButton
            {
                Content = $"{value} {unit}",
                Tag = value,
                GroupName = panel.Name,
                Margin = new Thickness(6, 1, 6, 1)
            });
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
    }

    protected override void OnClosed(EventArgs e)
    {
        _countdownTimer.Stop();
        _quizController.Reset();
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
            Resources.Remove(typeof(ScrollBar));
            return;
        }

        Resources[typeof(RadioButton)] = Resources["WarmRadioButton"];
        Resources[typeof(TextBox)] = Resources["WarmTextBox"];
        Resources[typeof(ScrollBar)] = Resources["SubtleScrollBar"];
    }

    private void Render()
    {
        PhaseTitle.Text = _controller.Phase switch
        {
            WidgetPhase.Quiz => "Exhibition Quiz",
            WidgetPhase.BackgroundQuiz => "Background Quiz",
            WidgetPhase.Settings => "Settings",
            WidgetPhase.AddQuizCard => "Add Quiz Card",
            _ => "QuizCornlet"
        };

        bool isLauncher = _controller.Phase == WidgetPhase.Launcher;
        bool isEditingCard = _controller.Phase == WidgetPhase.AddQuizCard;
        bool isQuiz = _controller.Phase is WidgetPhase.Quiz or WidgetPhase.BackgroundQuiz;
        bool isShowingCard = isQuiz && _quizController.Phase == QuizPhase.Card;
        LauncherActions.Visibility = isLauncher ? Visibility.Visible : Visibility.Collapsed;
        BackButton.Visibility = isLauncher ? Visibility.Collapsed : Visibility.Visible;
        CardEditor.Visibility = isEditingCard ? Visibility.Visible : Visibility.Collapsed;
        QuizView.Visibility = isQuiz ? Visibility.Visible : Visibility.Collapsed;
        SettingsView.Visibility = _controller.Phase == WidgetPhase.Settings ? Visibility.Visible : Visibility.Collapsed;

        bool isCollapsed = _controller.IsCollapsed;
        ExpandedView.Visibility = isCollapsed ? Visibility.Collapsed : Visibility.Visible;
        ExpandButton.Visibility = isCollapsed ? Visibility.Visible : Visibility.Collapsed;

        bool useLargerWindow = isEditingCard || isShowingCard;
        double expandedWidth = useLargerWindow ? DetailWidth : ExpandedWidth;
        double expandedHeight = useLargerWindow ? DetailHeight : ExpandedHeight;
        if (_controller.Phase == WidgetPhase.Settings)
        {
            expandedHeight = SettingsHeight;
        }

        ApplyWindowBounds(isCollapsed ? CollapsedSize : expandedWidth, isCollapsed ? CollapsedSize : expandedHeight);
        UpdateBackgroundCountdown();
    }

    private void ApplyWindowBounds(double width, double height)
    {
        Rect workArea = _draggedBottomRight.HasValue ? WindowPlacement.GetWorkArea(this) : SystemParameters.WorkArea;
        Width = width;
        Height = height;
        if (_isDragging)
        {
            return;
        }

        Point anchor = _draggedBottomRight ?? new Point(workArea.Right - CornerMargin, workArea.Bottom - CornerMargin);
        Left = Math.Clamp(anchor.X - width, workArea.Left, Math.Max(workArea.Left, workArea.Right - width));
        Top = Math.Clamp(anchor.Y - height, workArea.Top, Math.Max(workArea.Top, workArea.Bottom - height));
    }

    private void OnDragHandleMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        e.Handled = true;
        _isDragging = true;
        try
        {
            DragMove();
        }
        finally
        {
            _isDragging = false;
        }

        if (IsVisible)
        {
            _draggedBottomRight = new Point(Left + Width, Top + Height);
            ApplyWindowBounds(Width, Height);
        }
    }

    private void OnCountdownTick(object? sender, EventArgs e)
    {
        UpdateBackgroundCountdown();
    }

    private void UpdateBackgroundCountdown()
    {
        if (_controller.Phase != WidgetPhase.BackgroundQuiz || _controller.IsCollapsed ||
            _quizController.BackgroundTimeRemaining is not TimeSpan remaining)
        {
            _countdownTimer.Stop();
            return;
        }

        QuizView.ShowCountdown(remaining);
        _countdownTimer.Start();
    }

    private void OnNavigateClicked(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: WidgetPhase phase })
        {
            if (_controller.Phase == WidgetPhase.AddQuizCard && phase != WidgetPhase.AddQuizCard)
            {
                CardEditor.ResetEditor();
            }

            _controller.NavigateTo(phase);
            if (phase is WidgetPhase.Quiz or WidgetPhase.BackgroundQuiz)
            {
                StartQuiz(phase == WidgetPhase.Quiz ? QuizMode.Exhibition : QuizMode.Background);
                return;
            }

            _quizController.Reset();
            if (phase == WidgetPhase.Settings)
            {
                LoadSettings();
            }

            Render();
        }
    }

    private void StartQuiz(QuizMode mode)
    {
        try
        {
            QuizSettings settings = QuizSettingsStore.Load();
            _quizController.Start(mode, QuizCardStore.Load(), TimeSpan.FromMinutes(settings.BackgroundIntervalMinutes),
                TimeSpan.FromSeconds(settings.AnswerTimeoutSeconds));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _quizController.Reset();
            QuizView.ShowStatus("Could not load quiz cards.");
            Render();
        }
    }

    private void OnQuizPhaseChanged()
    {
        if (_controller.Phase == WidgetPhase.BackgroundQuiz)
        {
            _controller.SetCollapsed(_quizController.Phase == QuizPhase.Waiting);
        }

        Render();
    }

    private void OnQuizTimedOut()
    {
        _controller.NavigateTo(WidgetPhase.Launcher);
        _controller.SetCollapsed(true);
        Render();
    }

    private void LoadSettings()
    {
        QuizSettings settings = QuizSettingsStore.Load();
        SelectSettingsOption(BackgroundIntervals, settings.BackgroundIntervalMinutes);
        SelectSettingsOption(AnswerTimeouts, settings.AnswerTimeoutSeconds);
        SettingsStatus.Text = string.Empty;
    }

    private static void SelectSettingsOption(Panel panel, int value)
    {
        foreach (RadioButton option in panel.Children)
        {
            option.IsChecked = Equals(option.Tag, value);
        }
    }

    private static int? GetSelectedSettingsValue(Panel panel)
    {
        return panel.Children.OfType<RadioButton>().FirstOrDefault(option => option.IsChecked == true)?.Tag as int?;
    }

    private void OnSaveSettingsClicked(object sender, RoutedEventArgs e)
    {
        if (GetSelectedSettingsValue(BackgroundIntervals) is not int minutes ||
            GetSelectedSettingsValue(AnswerTimeouts) is not int seconds)
        {
            return;
        }

        try
        {
            QuizSettingsStore.Save(new QuizSettings(minutes, seconds));
            SettingsStatus.Text = "Settings saved.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            SettingsStatus.Text = "Could not save settings.";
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
