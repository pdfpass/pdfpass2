using Avalonia;
using Avalonia.Controls;

namespace PDFPass2.Avalonia;

public sealed class MainWindow : Window
{
    public MainWindow()
    {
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
}
