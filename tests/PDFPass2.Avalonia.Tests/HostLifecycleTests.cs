using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Headless;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Xunit;

namespace PDFPass2.Avalonia.Tests;

public sealed class HostLifecycleTests
{
    [Fact]
    public void DesktopLifetimeOpensMainWindowAndExitsWhenItCloses()
    {
        using var lifetime = new ClassicDesktopStyleApplicationLifetime();
        var builder = AppBuilder.Configure<App>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions())
            .SetupWithLifetime(lifetime);

        var app = Assert.IsType<App>(builder.Instance);
        Assert.Contains(app.Styles, style => style is FluentTheme);
        var mainWindow = Assert.IsType<MainWindow>(lifetime.MainWindow);
        Assert.Equal("PDFPass 2 (Avalonia Development)", mainWindow.Title);
        Assert.Equal(ShutdownMode.OnMainWindowClose, lifetime.ShutdownMode);
        Assert.False(mainWindow.IsVisible);

        var opened = false;
        var closed = false;
        var exited = false;
        mainWindow.Opened += (_, _) => opened = true;
        mainWindow.Closed += (_, _) => closed = true;
        lifetime.Exit += (_, _) => exited = true;

        Dispatcher.UIThread.Post(mainWindow.Close);
        var exitCode = lifetime.Start([]);

        Assert.True(opened);
        Assert.True(closed);
        Assert.True(exited);
        Assert.False(mainWindow.IsVisible);
        Assert.Equal(0, exitCode);
    }
}
