using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using PDFPass2.Localization;
using PDFPass2.Preferences;
using Xunit;

namespace PDFPass2.Avalonia.Tests;

internal static class OwnerPasswordChecks
{
    internal static async Task RunAsync(MainWindow owner, CancellationToken token)
    {
        var directory = Directory.CreateTempSubdirectory();
        using var releaseWrite = new ManualResetEventSlim();
        const string fixture = "synthetic-owner-91";
        var path = Path.Combine(directory.FullName, "settings.json");
        var store = new JsonSettingsStore(path);
        var secret = new FakeSecretStore();
        var profile = new DevelopmentPreferences(store, secret);
        var settings = profile.Load();
        var locale = new LocalizationService("en");
        var strings = locale.Strings;
        var dialogs = new MainDialogs(owner, new MainViewModel(), locale, settings, profile);

        try
        {
            Assert.True(await profile.TryLoadOwnerPasswordAsync(settings));
            Assert.Empty(settings.owner_password);
            Assert.Equal(0, secret.Writes);
            var (pending, window) = Open();
            var password = Field<TextBox>(window, "OwnerPassword");
            Assert.NotEqual('\0', password.PasswordChar);
            Assert.False(password.RevealPassword);
            password.Text = fixture;
            Click(window, strings.ShowPassword);
            Assert.True(password.RevealPassword);
            Click(window, strings.HidePassword);
            Assert.False(password.RevealPassword);
            Click(window, strings.Cancel);
            await pending.WaitAsync(token);
            Assert.True(string.IsNullOrEmpty(password.Text));
            Assert.Equal(0, secret.Writes);
            Assert.False(File.Exists(path));

            (pending, window) = Open();
            password = Field<TextBox>(window, "OwnerPassword");
            password.Text = fixture;
            Field<CheckBox>(window, "AlwaysDefaultOwnerPassword").IsChecked = false;
            Field<CheckBox>(window, "RunProgram").IsChecked = true;
            Click(window, strings.Confirm);
            Assert.True(Field<TextBlock>(window, "ProgramPathError").IsVisible);
            Assert.Equal(0, secret.Writes);
            Field<CheckBox>(window, "RunProgram").IsChecked = false;

            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            secret.BeforeWrite = () =>
            {
                entered.SetResult();
                if (!releaseWrite.Wait(TimeSpan.FromSeconds(10)))
                    throw new IOException("Fixture timed out.");
            };
            Click(window, strings.Confirm);
            await entered.Task.WaitAsync(token);
            Click(window, strings.Confirm);
            Click(window, strings.Cancel);
            window.Close();
            Assert.False(pending.IsCompleted);
            Assert.Empty(settings.owner_password);
            Assert.False(File.Exists(path));
            releaseWrite.Set();
            await pending.WaitAsync(token);
            secret.BeforeWrite = null;
            Assert.Equal(1, secret.Writes);
            Assert.Equal(fixture, settings.owner_password);
            Assert.False(settings.always_default_owner_password);
            Assert.False(new JsonSettingsStore(path).ReadPreferences().always_default_owner_password);
            Assert.DoesNotContain(fixture, File.ReadAllText(path));
            Assert.DoesNotContain("\"owner_password\"", File.ReadAllText(path));

            secret.Fail = true;
            Assert.False(await profile.TryLoadOwnerPasswordAsync(settings));
            Assert.Equal(fixture, settings.owner_password);
            (pending, window) = Open();
            password = Field<TextBox>(window, "OwnerPassword");
            Assert.Equal(fixture, password.Text);
            Assert.False(password.RevealPassword);
            password.Text = "other fixture";
            Field<CheckBox>(window, "AlwaysDefaultOwnerPassword").IsChecked = true;
            Click(window, strings.Confirm);
            await ExpectErrorAsync(window, strings.OwnerPasswordStorageUnavailable, token);
            Assert.False(settings.always_default_owner_password);
            Assert.Equal(fixture, settings.owner_password);

            // Commit the password while an unsupported JSON version blocks ordinary preferences.
            const string unsupported = "{\"schema_version\":999,\"preferences\":{}}";
            File.WriteAllText(path, unsupported);
            secret.Fail = false;
            password.Text = "";
            Click(window, strings.Confirm);
            await ExpectErrorAsync(window, strings.OwnerPasswordSavedPreferencesFailed, token);
            Assert.Empty(settings.owner_password);
            Assert.Empty(secret.Value!);
            Assert.False(settings.always_default_owner_password);
            Assert.Equal(unsupported, File.ReadAllText(path));
            var writes = secret.Writes;
            File.Delete(path);
            Click(window, strings.Confirm);
            await pending.WaitAsync(token);
            Assert.Equal(writes, secret.Writes);
            Assert.True(settings.always_default_owner_password);

            secret.Value = fixture;
            var restarted = new MainWindow(new DevelopmentPreferences(new JsonSettingsStore(path), secret));
            restarted.Show();
            try
            {
                var view = (MainViewModel)restarted.DataContext!;
                await HostLifecycleTests.WaitForIdleAsync(view, token);
                Assert.Equal(fixture, view.OwnerPassword);
            }
            finally
            {
                restarted.Close();
            }

            (Task, Window) Open() => (dialogs.ShowSettingsAsync(), Assert.Single(owner.OwnedWindows));
        }
        finally
        {
            releaseWrite.Set();
            foreach (var window in owner.OwnedWindows.ToArray())
                window.Close();
            directory.Delete(recursive: true);
        }
    }

    private static async Task ExpectErrorAsync(Window window, string expected, CancellationToken token)
    {
        var error = Field<TextBlock>(window, "PreferencesSaveError");
        while (!error.IsVisible)
            await Task.Delay(10, token);
        Assert.Equal(expected, error.Text);
    }

    private static T Field<T>(Window window, string id) where T : Control =>
        Assert.Single(window.GetLogicalDescendants().OfType<T>(), control => AutomationProperties.GetAutomationId(control) == id);

    private static void Click(Window window, string label) =>
        Assert.Single(window.GetLogicalDescendants().OfType<Button>(), button => Equals(button.Content, label))
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private sealed class FakeSecretStore : ISecretStore
    {
        internal string? Value { get; set; }
        internal bool Fail { get; set; }
        internal int Writes { get; private set; }
        internal Action? BeforeWrite { get; set; }

        public string? ReadOwnerPassword() => Fail ? throw new IOException("Fixture unavailable.") : Value;

        public string UpdateOwnerPassword(Func<string?, string> update)
        {
            Writes++;
            BeforeWrite?.Invoke();
            return Value = update(ReadOwnerPassword());
        }
    }
}
