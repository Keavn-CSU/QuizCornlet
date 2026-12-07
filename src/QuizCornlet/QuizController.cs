using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows.Threading;

namespace QuizCornlet;

internal enum QuizMode { Exhibition, Background }
internal enum QuizPhase { Idle, Waiting, Card }

internal interface IQuizDisplay
{
    void ShowStatus(string message);
    void ShowCard(QuizCard card);
    void ShowFeedback(QuizCard card, bool isCorrect);
}

internal sealed class QuizController
{
    private static readonly TimeSpan FeedbackDuration = TimeSpan.FromSeconds(2);
    private readonly IQuizDisplay _display;
    private readonly DispatcherTimer _timer = new();
    private QuizCard[] _cards = [];
    private int _nextCardIndex;
    private CardState? _currentCard;
    private QuizMode _mode;
    private TimeSpan _backgroundInterval;
    private TimeSpan _answerTimeout;
    private long _backgroundWaitStartedAt;

    public QuizPhase Phase { get; private set; }

    public TimeSpan? BackgroundTimeRemaining
    {
        get
        {
            if (Phase != QuizPhase.Waiting)
            {
                return null;
            }

            TimeSpan remaining = _backgroundInterval - Stopwatch.GetElapsedTime(_backgroundWaitStartedAt);
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }
    }

    public event Action? PhaseChanged;
    public event Action? TimedOut;

    public QuizController(IQuizDisplay display)
    {
        _display = display;
        _timer.Tick += OnTimerElapsed;
    }

    public void Start(QuizMode mode, IReadOnlyList<QuizCard> cards, TimeSpan backgroundInterval, TimeSpan answerTimeout)
    {
        Reset();
        _mode = mode;
        _backgroundInterval = backgroundInterval;
        _answerTimeout = answerTimeout;
        _cards = cards.ToArray();

        if (_cards.Length == 0)
        {
            _display.ShowStatus("No quiz cards available.");
            SetPhase(QuizPhase.Idle);
        }
        else if (_mode == QuizMode.Background)
        {
            Random.Shared.Shuffle(_cards.AsSpan());
            WaitForBackgroundCard();
        }
        else
        {
            ShowNextCard();
        }
    }

    public void Reset()
    {
        _timer.Stop();
        _cards = [];
        _nextCardIndex = 0;
        _currentCard = null;
        Phase = QuizPhase.Idle;
    }

    public void SubmitAnswer(int choiceIndex)
    {
        if (_currentCard is not { SelectedChoiceIndex: null } current ||
            choiceIndex < 0 || choiceIndex >= current.Card.Choices.Length)
        {
            return;
        }

        if (Stopwatch.GetElapsedTime(current.ShownAt) >= _answerTimeout)
        {
            ExpireQuestion();
            return;
        }

        _timer.Stop();
        current.SelectedChoiceIndex = choiceIndex;
        _display.ShowFeedback(current.Card, choiceIndex == current.Card.CorrectChoiceIndex);
        StartTimer(FeedbackDuration);
    }

    private void ExpireQuestion()
    {
        Reset();
        _display.ShowStatus(string.Empty);
        TimedOut?.Invoke();
    }

    private void WaitForBackgroundCard()
    {
        _currentCard = null;
        _display.ShowStatus(string.Empty);
        _backgroundWaitStartedAt = Stopwatch.GetTimestamp();
        StartTimer(_backgroundInterval);
        SetPhase(QuizPhase.Waiting);
    }

    private void ShowNextCard()
    {
        if (_nextCardIndex == _cards.Length)
        {
            Random.Shared.Shuffle(_cards.AsSpan());
            _nextCardIndex = 0;
        }

        QuizCard card = _cards[_nextCardIndex++];
        _display.ShowCard(card);
        _currentCard = new CardState(card);
        StartTimer(_answerTimeout);
        SetPhase(QuizPhase.Card);
    }

    private void SetPhase(QuizPhase phase)
    {
        Phase = phase;
        PhaseChanged?.Invoke();
    }

    private void StartTimer(TimeSpan interval)
    {
        _timer.Interval = interval;
        _timer.Start();
    }

    private void OnTimerElapsed(object? sender, EventArgs e)
    {
        _timer.Stop();
        if (Phase == QuizPhase.Waiting)
        {
            ShowNextCard();
        }
        else if (_currentCard is { SelectedChoiceIndex: null })
        {
            ExpireQuestion();
        }
        else if (_currentCard is not null)
        {
            if (_mode == QuizMode.Background)
            {
                WaitForBackgroundCard();
            }
            else
            {
                ShowNextCard();
            }
        }
    }

    private sealed class CardState(QuizCard card)
    {
        public QuizCard Card { get; } = card;
        public long ShownAt { get; } = Stopwatch.GetTimestamp();
        public int? SelectedChoiceIndex { get; set; }
    }
}
