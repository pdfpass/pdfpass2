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

        var ok = new Button { Content = localization.Strings.DialogOk, IsDefault = true, IsCancel = true };
        var dialog = CreateDialog(title, message, ok);
        ok.Click += (_, _) => dialog.Close();
        dialog.Opened += (_, _) => ok.Focus();
        return dialog.ShowDialog(owner);
    }

    public Task<bool> ShowWarningAsync(string message) => ShowConfirmationAsync(message,
        localization.Strings.DialogYes, localization.Strings.DialogNo);

    public Task<bool> ConfirmOverwriteAsync() => ShowConfirmationAsync(localization.Strings.ConfirmOverwriteFile,
        localization.Strings.DialogReplace, localization.Strings.DialogCancel);

    private Task<bool> ShowConfirmationAsync(string message, string approveLabel, string declineLabel)
    {
        // Shared labels use WinForms mnemonics; Avalonia expects an underscore.
        var approve = new Button { Content = approveLabel.Replace('&', '_') };
        var decline = new Button { Content = declineLabel.Replace('&', '_'), IsDefault = true, IsCancel = true };
        var dialog = CreateDialog(localization.Strings.Warning, message, decline, approve);
        approve.Click += (_, _) => dialog.Close(true);
        decline.Click += (_, _) => dialog.Close(false);
        dialog.Opened += (_, _) => decline.Focus();
        // Closing without a result also yields false.
        return dialog.ShowDialog<bool>(owner);
    }

    private static Window CreateDialog(string title, string message, params Button[] buttons)
    {
        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8
        };
        foreach (var button in buttons)
            actions.Children.Add(button);

        return new Window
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
                    actions
                }
            }
        };
    }

    // Password and settings UI are not available in the development host.
    public Task<string?> PromptForPasswordAsync(string title, string prompt, bool allowPasswordReveal = false) =>
        Task.FromResult<string?>(null);
    public Task ShowSettingsAsync() => throw new NotSupportedException(
        "Settings are not available in the Avalonia development host.");
}
