using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;

namespace PDFPass2.Avalonia;

public sealed class App : Application
{
    private readonly DevelopmentPreferences _preferences;

    public App() : this(new DevelopmentPreferences()) { }

    internal App(DevelopmentPreferences preferences) => _preferences = preferences;

    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
            desktop.MainWindow = new MainWindow(_preferences);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
