using System;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using PDFPass2.Localization;
using PDFPass2.Preferences;
using Xunit;

namespace PDFPass2.Avalonia.Tests;

public sealed class HostLifecycleTests
{
    [Fact]
    public async Task DevelopmentWindowInspectsSamplesShowsModalNoticesAndExitsOnAdapterRequest()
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

        var view = Assert.IsType<MainViewModel>(mainWindow.DataContext);
        var opened = false;
        var closed = false;
        var exited = false;
        var initializedWithoutInput = false;
        view.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName == nameof(view.IsBusy) && view is { IsBusy: true, InputFile: "" })
                initializedWithoutInput = true;
        };
        mainWindow.Opened += (_, _) => opened = true;
        mainWindow.Closed += (_, _) => closed = true;
        lifetime.Exit += (_, _) => exited = true;

        var exercise = Dispatcher.UIThread.InvokeAsync(ExerciseWindowAsync);
        var exitCode = lifetime.Start([]);

        Assert.True(exercise.IsCompleted, "The desktop exited before the integration checks completed.");
        await exercise;
        Assert.True(opened);
        Assert.True(initializedWithoutInput);
        Assert.True(closed);
        Assert.True(exited);
        Assert.False(mainWindow.IsVisible);
        Assert.Equal(0, exitCode);
        return;

        async Task ExerciseWindowAsync()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            try
            {
                await AssertSampleCommandsAsync(mainWindow, view, timeout.Token);
                await AssertMessageDialogsAsync(mainWindow, view, timeout.Token);
                await ConfirmationChecks.RunAsync(mainWindow, timeout.Token);
                await PasswordPromptChecks.RunAsync(mainWindow, timeout.Token);
                await SettingsChecks.RunAsync(mainWindow, view, timeout.Token);
                await PreferencePersistenceChecks.RunAsync(mainWindow, timeout.Token);
                await OwnerPasswordChecks.RunAsync(mainWindow, timeout.Token);
                await LocalPdfInspectionChecks.RunAsync(mainWindow, timeout.Token);
                await LocalPdfLockingChecks.RunAsync(timeout.Token);
                await LocalPdfUnlockingChecks.RunAsync(timeout.Token);
                await LocalPdfUnlockingChecks.RunRecoveryAsync(timeout.Token);
                await LocalPdfInputSafetyChecks.RunAsync(timeout.Token);

                view.SetBusy(true);
                mainWindow.Close();
                Assert.True(mainWindow.IsVisible);
                Assert.False(closed);

                view.SetBusy(false);
                view.Close();
                Assert.True(closed);
            }
            finally
            {
                if (!closed)
                {
                    view.SetBusy(false);
                    mainWindow.Close();
                }
            }
        }
    }

    private static async Task AssertSampleCommandsAsync(MainWindow window, MainViewModel view,
        CancellationToken cancellationToken)
    {
        await WaitForIdleAsync(view, cancellationToken);
        Assert.Empty(view.InputFile);
        Assert.Empty(view.OutputFile);
        Assert.Null(view.OwnerPassword);
        Assert.False(view.LockOnStart);

        var buttons = window.GetLogicalDescendants().OfType<Button>().ToArray();
        Assert.Equal(7, buttons.Length);
        var unlocked = Assert.Single(buttons, b => Equals(b.Content, "Inspect unlocked sample"));
        var locked = Assert.Single(buttons, b => Equals(b.Content, "Inspect locked sample"));
        var attemptedReentry = false;
        var controlsDisabledWhileBusy = false;
        PropertyChangedEventHandler observe = (_, change) =>
        {
            switch (change.PropertyName)
            {
                case nameof(view.InputFile) when !attemptedReentry:
                    attemptedReentry = true;
                    Click(locked);
                    break;
                case nameof(view.IsBusy) when view.IsBusy:
                    controlsDisabledWhileBusy = !unlocked.IsEffectivelyEnabled && !locked.IsEffectivelyEnabled;
                    break;
            }
        };
        view.PropertyChanged += observe;
        try
        {
            Click(unlocked);
            await WaitForIdleAsync(view, cancellationToken);
        }
        finally
        {
            view.PropertyChanged -= observe;
        }

        Assert.True(attemptedReentry);
        Assert.True(controlsDisabledWhileBusy);
        Assert.True(locked.IsEffectivelyEnabled);
        Assert.Equal("sample.pdf", view.InputFile);
        Assert.False(view.IsInputLocked);
        AssertPreview("sample-locked.pdf");

        Click(locked);
        await WaitForIdleAsync(view, cancellationToken);
        Assert.Equal("sample-locked.pdf", view.InputFile);
        Assert.True(view.IsInputLocked);
        AssertPreview("sample-unlocked.pdf");
        Assert.Empty(view.Status);
        return;

        void AssertPreview(string output)
        {
            Assert.Equal(output, view.OutputFile);
            Assert.Contains(window.GetLogicalDescendants().OfType<TextBlock>(),
                text => text.Text == $"Suggested output (preview): {output}");
        }
    }

    private static async Task AssertMessageDialogsAsync(MainWindow owner, MainViewModel view,
        CancellationToken cancellationToken)
    {
        var localization = new LocalizationService("fi-FI");
        var strings = localization.Strings;
        var dialogs = new MainDialogs(owner, view, localization, new SettingsState());

        await CheckNoticeAsync(() => dialogs.ShowErrorAsync("Error details", "Error status"),
            strings.ErrorTitle, "Error details", "Error status", (window, _) => window.Close());
        await CheckNoticeAsync(() => dialogs.ShowInfoAsync("Information details"),
            strings.Information, "Information details", "Information details",
            (window, _) => window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None));
        await CheckNoticeAsync(() => dialogs.ShowInfoAsync("More information", ""),
            strings.Information, "More information", "",
            (window, _) => window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None));
        await CheckNoticeAsync(() => dialogs.ShowErrorAsync("Another error"),
            strings.ErrorTitle, "Another error", "Another error", (_, ok) => Click(ok));
        return;

        async Task CheckNoticeAsync(Func<Task> show, string title, string message, string status,
            Action<Window, Button> dismiss)
        {
            var pending = show();
            var dialog = Assert.Single(owner.OwnedWindows);
            try
            {
                Assert.Same(owner, dialog.Owner);
                Assert.True(dialog.IsVisible);
                Assert.True(owner.IsVisible);
                Assert.False(pending.IsCompleted);
                Assert.Equal(status, view.Status);
                Assert.Equal(title, dialog.Title);
                Assert.Contains(dialog.GetLogicalDescendants().OfType<TextBlock>(), text => text.Text == message);
                var ok = Assert.Single(dialog.GetLogicalDescendants().OfType<Button>());
                Assert.Equal(strings.DialogOk, ok.Content);

                dismiss(dialog, ok);
                await pending.WaitAsync(cancellationToken);
                Assert.False(dialog.IsVisible);
                Assert.Empty(owner.OwnedWindows);
                Assert.True(owner.IsVisible);
                Assert.Equal(status, view.Status);
            }
            finally
            {
                if (dialog.IsVisible)
                    dialog.Close();
            }
        }
    }

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    internal static async Task WaitForIdleAsync(MainViewModel view, CancellationToken cancellationToken)
    {
        if (!view.IsBusy)
            return;

        var idle = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        PropertyChangedEventHandler observe = (_, change) =>
        {
            if (change.PropertyName == nameof(view.IsBusy) && !view.IsBusy)
                idle.TrySetResult();
        };
        view.PropertyChanged += observe;
        try
        {
            await idle.Task.WaitAsync(cancellationToken);
        }
        finally
        {
            view.PropertyChanged -= observe;
        }
    }
}
