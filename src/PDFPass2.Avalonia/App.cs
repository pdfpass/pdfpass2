using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;

namespace PDFPass2.Avalonia;

public sealed class App : Application
{
    private readonly DevelopmentPreferences _preferences;
    private readonly bool _inspectLocalPdf;

    public App() : this(new DevelopmentPreferences()) { }

    internal App(DevelopmentPreferences preferences, bool inspectLocalPdf = false)
    {
        _preferences = preferences;
        _inspectLocalPdf = inspectLocalPdf;
    }

    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
            desktop.MainWindow = new MainWindow(_preferences, _inspectLocalPdf);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
