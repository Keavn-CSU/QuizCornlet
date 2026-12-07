using System;
using System.IO;
using System.Linq;
using System.Security;
using System.Windows;
using System.Windows.Controls;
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
    private const double SettingsHeight = 272;
    private const double CollapsedSize = 44;
    private const string PersonalizationKey = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private readonly WidgetController _controller = new();
    private readonly QuizController _quizController;
    private readonly DispatcherTimer _countdownTimer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private ResourceDictionary? _activePalette;

    public MainWindow()
    {
        InitializeComponent();
        _quizController = new QuizController(QuizView);
        _quizController.PhaseChanged += OnQuizPhaseChanged;
        QuizView.AnswerSelected += _quizController.SubmitAnswer;
        _countdownTimer.Tick += OnCountdownTick;
        foreach (int minutes in QuizSettingsStore.BackgroundIntervals)
        {
            BackgroundIntervals.Children.Add(new RadioButton
            {
                Content = $"{minutes} minutes",
                Tag = minutes,
                GroupName = "BackgroundInterval",
                Margin = new Thickness(6, 1, 6, 1)
            });
        }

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
            return;
        }

        Resources[typeof(RadioButton)] = Resources["WarmRadioButton"];
        Resources[typeof(TextBox)] = Resources["WarmTextBox"];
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

        Width = isCollapsed ? CollapsedSize : expandedWidth;
        Height = isCollapsed ? CollapsedSize : expandedHeight;

        Rect workArea = SystemParameters.WorkArea;
        Left = workArea.Right - Width - CornerMargin;
        Top = workArea.Bottom - Height - CornerMargin;

        UpdateBackgroundCountdown();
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
            TimeSpan interval = mode == QuizMode.Background
                ? TimeSpan.FromMinutes(QuizSettingsStore.LoadBackgroundInterval())
                : TimeSpan.Zero;
            _quizController.Start(mode, QuizCardStore.Load(), interval);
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

    private void LoadSettings()
    {
        int minutes = QuizSettingsStore.LoadBackgroundInterval();
        foreach (RadioButton option in BackgroundIntervals.Children)
        {
            option.IsChecked = Equals(option.Tag, minutes);
        }

        SettingsStatus.Text = string.Empty;
    }

    private void OnSaveSettingsClicked(object sender, RoutedEventArgs e)
    {
        RadioButton? selected = BackgroundIntervals.Children.OfType<RadioButton>().FirstOrDefault(option => option.IsChecked == true);
        if (selected?.Tag is not int minutes)
        {
            return;
        }

        try
        {
            QuizSettingsStore.SaveBackgroundInterval(minutes);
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
