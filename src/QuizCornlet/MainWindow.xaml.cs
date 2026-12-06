using System.Windows;

namespace QuizCornlet;

public partial class MainWindow : Window
{
    private const double CornerMargin = 16;

    public MainWindow()
    {
        InitializeComponent();

        Rect workArea = SystemParameters.WorkArea;
        Left = workArea.Right - Width - CornerMargin;
        Top = workArea.Bottom - Height - CornerMargin;
    }

    private void OnCloseClicked(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
