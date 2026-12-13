using Avalonia;
using Avalonia.Controls;

namespace PDFPass2.Avalonia;

public sealed class MainWindow : Window
{
    private readonly MainViewModel _view = new();

    public MainWindow()
    {
        DataContext = _view;
        _view.CloseRequested += (_, _) => Close();
        Title = "PDFPass 2 (Avalonia Development)";
        Width = 480;
        Height = 240;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Content = new TextBlock
        {
            Margin = new Thickness(24),
            Text = "PDFPass workflows are unavailable in this development build."
        };
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        if (_view.IsBusy)
            e.Cancel = true;
    }
}
