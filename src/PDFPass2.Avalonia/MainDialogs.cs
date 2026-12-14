using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using PDFPass2.Localization;
using PDFPass2.Main;
using PDFPass2.Preferences;

namespace PDFPass2.Avalonia;

internal sealed class MainDialogs(Window owner, IMainView view, LocalizationService localization,
    SettingsState settings, DevelopmentPreferences? preferences = null) : IMainDialogs
{
    public Task ShowInfoAsync(string message, string? statusMessage = null) =>
        ShowNoticeAsync(localization.Strings.Information, message, statusMessage);

    public Task ShowErrorAsync(string message, string? statusMessage = null) =>
        ShowNoticeAsync(localization.Strings.ErrorTitle, message, statusMessage);

    private Task ShowNoticeAsync(string title, string message, string? statusMessage)
    {
        view.SetStatus(statusMessage ?? message);

        var ok = new Button { Content = localization.Strings.DialogOk, IsDefault = true, IsCancel = true };
        var dialog = CreateDialog(title, message, null, ok);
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
        var dialog = CreateDialog(localization.Strings.Warning, message, null, decline, approve);
        approve.Click += (_, _) => dialog.Close(true);
        decline.Click += (_, _) => dialog.Close(false);
        dialog.Opened += (_, _) => decline.Focus();
        // Closing without a result also yields false.
        return dialog.ShowDialog<bool>(owner);
    }

    private static Window CreateDialog(string title, string message, Control? input, params Button[] buttons)
    {
        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8
        };
        foreach (var button in buttons)
            actions.Children.Add(button);

        var content = new StackPanel
        {
            Margin = new Thickness(24),
            Spacing = 16,
            Children =
            {
                new ScrollViewer
                {
                    MaxHeight = 280,
                    Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap }
                }
            }
        };
        if (input is not null)
            content.Children.Add(input);
        content.Children.Add(actions);

        return new Window
        {
            Title = title,
            Width = 440,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = content
        };
    }

    public Task<string?> PromptForPasswordAsync(string title, string prompt, bool allowPasswordReveal = false)
    {
        var strings = localization.Strings;
        var password = new TextBox
        {
            PasswordChar = '*',
            PlaceholderText = strings.EnterPassword,
            IsUndoEnabled = false
        };
        AutomationProperties.SetName(password, prompt);

        Control input = password;
        if (allowPasswordReveal)
        {
            var reveal = new Button { Content = strings.ShowPassword };
            reveal.Click += (_, _) =>
            {
                password.RevealPassword = !password.RevealPassword;
                reveal.Content = password.RevealPassword ? strings.HidePassword : strings.ShowPassword;
            };
            input = new StackPanel { Spacing = 8, Children = { password, reveal } };
        }

        var confirm = new Button { Content = strings.Confirm, IsDefault = true };
        var cancel = new Button { Content = strings.Cancel, IsCancel = true };
        var dialog = CreateDialog(title, prompt, input, confirm, cancel);
        // WinForms returns an empty string on approval with no input, not null.
        confirm.Click += (_, _) => dialog.Close(password.Text ?? string.Empty);
        cancel.Click += (_, _) => dialog.Close();
        dialog.Opened += (_, _) => password.Focus();
        dialog.Closed += (_, _) =>
        {
            password.RevealPassword = false;
            password.Clear();
        };
        return dialog.ShowDialog<string?>(owner);
    }

    public Task ShowSettingsAsync() => new SettingsDialog(settings, localization, preferences ?? new DevelopmentPreferences()).ShowDialog(owner);
}
