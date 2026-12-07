using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace QuizCornlet;

public partial class QuizCardView : UserControl, IQuizDisplay
{
    internal event Action<int>? AnswerSelected;

    public QuizCardView()
    {
        InitializeComponent();
    }

    public void ShowStatus(string message)
    {
        Prompt.Text = message;
        PromptScroll.ScrollToTop();
        Answers.Children.Clear();
        AnswerScroll.Visibility = Visibility.Collapsed;
        Feedback.Text = string.Empty;
        FeedbackScroll.Visibility = Visibility.Collapsed;
    }

    internal void ShowCountdown(TimeSpan remaining)
    {
        int seconds = (int)Math.Ceiling(remaining.TotalSeconds);
        string countdown = $"Next card in... {seconds / 60}:{seconds % 60:00}";
        if (Prompt.Text != countdown)
        {
            Prompt.Text = countdown;
        }
    }

    void IQuizDisplay.ShowCard(QuizCard card)
    {
        Prompt.Text = card.Prompt;
        PromptScroll.ScrollToTop();
        Feedback.Text = string.Empty;
        FeedbackScroll.Visibility = Visibility.Visible;
        Answers.Children.Clear();

        for (int index = 0; index < card.Choices.Length; index++)
        {
            var button = new Button
            {
                Content = new TextBlock { Text = card.Choices[index], TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center },
                Tag = index,
                Focusable = false,
                IsTabStop = false
            };
            button.Click += OnAnswerClicked;
            Answers.Children.Add(new Border
            {
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(7),
                Margin = new Thickness(0, 1, 0, 1),
                Child = button
            });
        }

        AnswerScroll.Visibility = Visibility.Visible;
        AnswerScroll.ScrollToTop();
    }

    void IQuizDisplay.ShowFeedback(QuizCard card, bool isCorrect)
    {
        foreach (Border row in Answers.Children)
        {
            row.Child.IsEnabled = false;
        }

        var correctRow = (Border)Answers.Children[card.CorrectChoiceIndex];
        correctRow.SetResourceReference(Border.BorderBrushProperty, "ControlAccentBrush");
        correctRow.BringIntoView();
        Feedback.Text = isCorrect ? "Correct!" : $"Incorrect. The answer is {card.Choices[card.CorrectChoiceIndex]}.";
        FeedbackScroll.ScrollToTop();
    }

    private void OnAnswerClicked(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: int index })
        {
            AnswerSelected?.Invoke(index);
        }
    }
}
