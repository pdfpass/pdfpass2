using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using PDFPass2.Localization;
using PDFPass2.Main;

namespace PDFPass2.Avalonia;

internal sealed class MainDialogs(Window owner, IMainView view, LocalizationService localization) : IMainDialogs
{
    public Task ShowInfoAsync(string message, string? statusMessage = null) =>
        ShowNoticeAsync(localization.Strings.Information, message, statusMessage);

    public Task ShowErrorAsync(string message, string? statusMessage = null) =>
        ShowNoticeAsync(localization.Strings.ErrorTitle, message, statusMessage);

    private Task ShowNoticeAsync(string title, string message, string? statusMessage)
    {
        view.SetStatus(statusMessage ?? message);

        var ok = new Button
        {
            Content = localization.Strings.DialogOk,
            IsDefault = true,
            IsCancel = true,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        var dialog = new Window
        {
            Title = title,
            Width = 440,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new StackPanel
            {
                Margin = new Thickness(24),
                Spacing = 16,
                Children =
                {
                    new ScrollViewer
                    {
                        MaxHeight = 280,
                        Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap }
                    },
                    ok
                }
            }
        };
        ok.Click += (_, _) => dialog.Close();
        dialog.Opened += (_, _) => ok.Focus();
        return dialog.ShowDialog(owner);
    }

    // Not available in the development host; never implicitly approve an action.
    public Task<bool> ShowWarningAsync(string message) => Task.FromResult(false);
    public Task<bool> ConfirmOverwriteAsync() => Task.FromResult(false);
    public Task<string?> PromptForPasswordAsync(string title, string prompt, bool allowPasswordReveal = false) =>
        Task.FromResult<string?>(null);
    public Task ShowSettingsAsync() => throw new NotSupportedException(
        "Settings are not available in the Avalonia development host.");
}
