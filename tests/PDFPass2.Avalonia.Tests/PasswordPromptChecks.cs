using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using PDFPass2.Localization;
using PDFPass2.Preferences;
using Xunit;

namespace PDFPass2.Avalonia.Tests;

internal static class PasswordPromptChecks
{
    public static async Task RunAsync(Window owner, CancellationToken cancellationToken)
    {
        const string title = "Confirm test password";
        const string prompt = "Enter the test password again.";
        const string sample = "  test only  ";
        var localization = new LocalizationService("fi-FI");
        var strings = localization.Strings;
        var view = new MainViewModel();
        view.SetStatus("Unchanged status");
        var dialogs = new MainDialogs(owner, view, localization, new SettingsState());

        await CheckAsync(false, sample, (dialog, password, _, _) =>
        {
            password.Text = sample;
            AssertMaskedAutomationValue(password);
            Press(dialog, PhysicalKey.Enter);
        });
        await CheckAsync(false, string.Empty, (_, _, confirm, _) => Click(confirm));
        await CheckAsync(false, null, (dialog, password, _, _) =>
        {
            password.Text = sample;
            Press(dialog, PhysicalKey.Escape);
        });
        await CheckAsync(false, null, (_, password, _, cancel) =>
        {
            password.Text = sample;
            Click(cancel);
        });
        await CheckAsync(true, null, (dialog, password, _, _) =>
        {
            password.Text = sample;
            AssertMaskedAutomationValue(password);
            var reveal = Assert.Single(dialog.GetLogicalDescendants().OfType<Button>(),
                b => Equals(b.Content, strings.ShowPassword));
            Click(reveal);
            Assert.True(password.RevealPassword);
            Assert.Equal(strings.HidePassword, reveal.Content);
            Assert.Equal(sample, ReadAutomationValue(password));
            Click(reveal);
            Assert.False(password.RevealPassword);
            Assert.Equal(strings.ShowPassword, reveal.Content);
            AssertMaskedAutomationValue(password);
            Click(reveal);
            dialog.Close();
        });
        return;

        async Task CheckAsync(bool allowReveal, string? expected, Action<Window, TextBox, Button, Button> dismiss)
        {
            var pending = allowReveal
                ? dialogs.PromptForPasswordAsync(title, prompt, allowPasswordReveal: true)
                : dialogs.PromptForPasswordAsync(title, prompt);
            var dialog = Assert.Single(owner.OwnedWindows);
            try
            {
                Assert.Same(owner, dialog.Owner);
                Assert.True(dialog.IsVisible);
                Assert.False(pending.IsCompleted);
                Assert.Equal(title, dialog.Title);
                Assert.Contains(dialog.GetLogicalDescendants().OfType<TextBlock>(), text => text.Text == prompt);

                var password = Assert.Single(dialog.GetLogicalDescendants().OfType<TextBox>());
                Assert.Equal(prompt, AutomationProperties.GetName(password));
                Assert.Equal(strings.EnterPassword, password.PlaceholderText);
                Assert.True(password.IsFocused);
                Assert.True(string.IsNullOrEmpty(password.Text));
                Assert.NotEqual('\0', password.PasswordChar);
                Assert.False(password.RevealPassword);
                Assert.False(password.IsUndoEnabled);

                var buttons = dialog.GetLogicalDescendants().OfType<Button>().ToArray();
                Assert.Equal(allowReveal ? 3 : 2, buttons.Length);
                var confirm = Assert.Single(buttons, b => b.IsDefault);
                var cancel = Assert.Single(buttons, b => b.IsCancel);
                Assert.Equal(strings.Confirm, confirm.Content);
                Assert.Equal(strings.Cancel, cancel.Content);

                dismiss(dialog, password, confirm, cancel);
                Assert.Equal(expected, await pending.WaitAsync(cancellationToken));
                Assert.False(dialog.IsVisible);
                Assert.Empty(owner.OwnedWindows);
                Assert.True(owner.IsVisible);
                Assert.True(string.IsNullOrEmpty(password.Text));
                Assert.False(password.RevealPassword);
                Assert.Equal("Unchanged status", view.Status);
            }
            finally
            {
                if (dialog.IsVisible)
                    dialog.Close();
            }
        }
    }

    private static void AssertMaskedAutomationValue(TextBox password)
    {
        var value = ReadAutomationValue(password);
        Assert.True(value is null || value.All(character => character == password.PasswordChar),
            "UI Automation exposed an unmasked value for a masked password field.");
    }

    private static string? ReadAutomationValue(TextBox password) =>
        Assert.IsAssignableFrom<AutomationPeer>(ControlAutomationPeer.CreatePeerForElement(password))
            .GetProvider<IValueProvider>()?.Value;

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static void Press(Window window, PhysicalKey key) => window.KeyPressQwerty(key, RawInputModifiers.None);
}
