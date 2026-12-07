using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace QuizCornlet;

public partial class QuizCardEditor : UserControl
{
    private readonly List<AnswerRow> _answers = new();

    public QuizCardEditor()
    {
        InitializeComponent();
        ResetEditor();
    }

    private void OnAddAnswerClicked(object sender, RoutedEventArgs e)
    {
        AddAnswerRow(canRemove: true).Input.Focus();
        AnswerScroll.ScrollToBottom();
    }

    private void OnSaveClicked(object sender, RoutedEventArgs e)
    {
        string prompt = QuestionInput.Text.Trim();
        if (prompt.Length == 0)
        {
            EditorStatus.Text = "Enter a question.";
            QuestionInput.Focus();
            return;
        }

        string[] choices = _answers.Select(answer => answer.Input.Text.Trim()).ToArray();
        int blankChoice = Array.FindIndex(choices, string.IsNullOrWhiteSpace);
        if (blankChoice >= 0)
        {
            EditorStatus.Text = "Fill in each answer choice.";
            _answers[blankChoice].Input.Focus();
            return;
        }

        int duplicateChoice = QuizCard.FindDuplicateChoiceIndex(choices);
        if (duplicateChoice >= 0)
        {
            EditorStatus.Text = $"Answer {duplicateChoice + 1} repeats an earlier choice.";
            _answers[duplicateChoice].Input.Focus();
            return;
        }

        int correctChoiceIndex = _answers.FindIndex(answer => answer.Correct.IsChecked == true);
        if (correctChoiceIndex < 0)
        {
            EditorStatus.Text = "Select the correct answer.";
            return;
        }

        try
        {
            QuizCardStore.Save(new QuizCard(prompt, choices, correctChoiceIndex));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            EditorStatus.Text = "Could not save to the Cards folder beside QuizCornlet.";
            return;
        }

        ResetEditor();
        EditorStatus.Text = "Quiz card saved.";
        QuestionInput.Focus();
    }

    internal void ResetEditor()
    {
        // Discard the previous prompt's undo history along with its text.
        QuestionInput.IsUndoEnabled = false;
        QuestionInput.Clear();
        QuestionInput.IsUndoEnabled = true;
        AnswerRows.Children.Clear();
        _answers.Clear();
        AddAnswerRow(canRemove: false);
        AddAnswerRow(canRemove: false);
        AnswerScroll.ScrollToTop();
        EditorStatus.Text = string.Empty;
    }

    private AnswerRow AddAnswerRow(bool canRemove)
    {
        var panel = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
        var input = new TextBox
        {
            MinHeight = 28,
            Padding = new Thickness(4, 0, 4, 0),
            VerticalContentAlignment = VerticalAlignment.Center
        };
        var correct = new RadioButton
        {
            Content = "Correct",
            GroupName = "CorrectQuizAnswer",
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 2, 0)
        };
        var answer = new AnswerRow(input, correct);

        if (canRemove)
        {
            var remove = new Button { Content = "Remove", MinHeight = 28, Padding = new Thickness(6, 0, 6, 0) };
            remove.Click += (_, _) =>
            {
                _answers.Remove(answer);
                AnswerRows.Children.Remove(panel);
                UpdateAnswerNames();
            };
            DockPanel.SetDock(remove, Dock.Right);
            panel.Children.Add(remove);
        }

        DockPanel.SetDock(correct, Dock.Right);
        panel.Children.Add(correct);
        panel.Children.Add(input);
        AnswerRows.Children.Add(panel);
        _answers.Add(answer);
        UpdateAnswerNames();
        return answer;
    }

    private void UpdateAnswerNames()
    {
        for (int index = 0; index < _answers.Count; index++)
        {
            AnswerRow answer = _answers[index];
            AutomationProperties.SetName(answer.Input, $"Answer {index + 1}");
            AutomationProperties.SetName(answer.Correct, $"Mark answer {index + 1} correct");
        }
    }

    private sealed record AnswerRow(TextBox Input, RadioButton Correct);
}
