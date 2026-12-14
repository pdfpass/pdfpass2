using System;
using System.IO;
using System.Linq;
using System.Text.Json;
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

internal static class PreferencePersistenceChecks
{
    internal static async Task RunAsync(MainWindow owner, CancellationToken token)
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(directory.FullName, "preferences.json");
            var store = new JsonSettingsStore(path);
            var profile = new DevelopmentPreferences(store);
            var locale = new LocalizationService("fi-FI");
            var strings = locale.Strings;
            var view = new MainViewModel();
            var missing = profile.Load();
            Assert.Equal(new SettingsPreferences().language, missing.language);
            Assert.True(missing.always_default_owner_password);
            Assert.False(File.Exists(path));
            Assert.Equal("en", DevelopmentPreferences.ForProfile(null).Load().language);
            Assert.Throws<ArgumentException>(() => DevelopmentPreferences.ForProfile("../PDFPass2"));

            const string seed = """
                {"schema_version":1,"legacy_preferences_imported":false,"preferences":{
                  "language":"fi-FI","encryption_type":2,"always_default_owner_password":true,
                  "allow_copying":true,"run_after_arguments":"initial"}}
                """;
            File.WriteAllText(path, seed);
            var settings = profile.Load();
            Assert.Equal("fi-FI", settings.language);
            Assert.Empty(settings.owner_password);
            settings.owner_password = "synthetic secret not for JSON";
            var dialogs = new MainDialogs(owner, view, locale, settings, profile);

            var (pending, dialog) = Open();
            Field<TextBox>(dialog, "ProgramArguments").Text = "cancelled";
            Click(dialog, strings.Cancel);
            await pending.WaitAsync(token);
            Assert.Equal(seed, File.ReadAllText(path));
            Assert.Equal("initial", settings.run_after_arguments);

            (pending, dialog) = Open();
            Field<CheckBox>(dialog, "RunProgram").IsChecked = true;
            Field<TextBox>(dialog, "ProgramPath").Text = path + ".missing";
            Click(dialog, strings.Confirm);
            Assert.True(Field<TextBlock>(dialog, "ProgramPathError").IsVisible);
            Assert.Equal(seed, File.ReadAllText(path));
            Assert.False(settings.run_after);
            Field<CheckBox>(dialog, "RunProgram").IsChecked = false;
            Field<TextBox>(dialog, "ProgramPath").Text = "";
            Field<TextBox>(dialog, "ProgramArguments").Text = "saved";
            Field<ComboBox>(dialog, "LockAlgorithm").SelectedIndex = 2;
            store.Write("allow_copying", false);
            store.Write("language", "en");
            store.Write("always_default_owner_password", false);
            Click(dialog, strings.Confirm);
            await pending.WaitAsync(token);
            Assert.Equal("saved", settings.run_after_arguments);
            Assert.Equal("en", settings.language);
            Assert.False(settings.allow_copying);
            Assert.False(settings.always_default_owner_password);
            Assert.Equal("synthetic secret not for JSON", settings.owner_password);
            var serialized = File.ReadAllText(path);
            Assert.DoesNotContain("\"owner_password\"", serialized);
            Assert.DoesNotContain(settings.owner_password, serialized);
            using (var json = JsonDocument.Parse(serialized))
            {
                Assert.False(json.RootElement.GetProperty("legacy_preferences_imported").GetBoolean());
                Assert.Equal(1, json.RootElement.GetProperty("preferences").GetProperty("encryption_type").GetInt32());
            }
            var reopened = new DevelopmentPreferences(new JsonSettingsStore(path)).Load();
            Assert.Equal("saved", reopened.run_after_arguments);
            Assert.Equal(LockAlgorithm.RC4_128, reopened.lock_algorithm);
            Assert.False(reopened.allow_copying);
            Assert.Empty(reopened.owner_password);

            store.Write("language", "fi-FI");
            var restarted = new MainWindow(new DevelopmentPreferences(new JsonSettingsStore(path)));
            restarted.Show();
            try
            {
                await HostLifecycleTests.WaitForIdleAsync((MainViewModel)restarted.DataContext!, token);
                Click(restarted, strings.Settings);
                var reloadedDialog = Assert.Single(restarted.OwnedWindows);
                Assert.Equal(strings.SettingsTitle, reloadedDialog.Title);
                Assert.Equal("saved", Field<TextBox>(reloadedDialog, "ProgramArguments").Text);
                Assert.Equal(strings.RC4128, Field<ComboBox>(reloadedDialog, "LockAlgorithm").SelectedItem);
                reloadedDialog.Close();
                await HostLifecycleTests.WaitForIdleAsync((MainViewModel)restarted.DataContext!, token);
            }
            finally
            {
                foreach (var window in restarted.OwnedWindows.ToArray())
                    window.Close();
                restarted.Close();
            }

            const string unsupported = "{\"schema_version\":999,\"preferences\":{}}";
            File.WriteAllText(path, unsupported);
            Assert.Equal(new SettingsPreferences().language, profile.Load().language);
            (pending, dialog) = Open();
            Field<TextBox>(dialog, "ProgramArguments").Text = "retry draft";
            Click(dialog, strings.Confirm);
            var error = Field<TextBlock>(dialog, "PreferencesSaveError");
            while (!error.IsVisible)
                await Task.Delay(10, token);
            Assert.Equal(strings.PreferencesSaveFailed, error.Text);
            Assert.False(pending.IsCompleted);
            Assert.True(dialog.IsVisible);
            Assert.Equal("retry draft", Field<TextBox>(dialog, "ProgramArguments").Text);
            Assert.Equal("saved", settings.run_after_arguments);
            Assert.Equal(unsupported, File.ReadAllText(path));

            File.WriteAllText(path, "invalid JSON");
            Assert.Equal(new SettingsPreferences().language, profile.Load().language);
            Click(dialog, strings.Confirm);
            await pending.WaitAsync(token);
            Assert.Equal("retry draft", profile.Load().run_after_arguments);
            Assert.False(File.Exists(path + ".migrated"));
            Assert.False(File.Exists(Path.Combine(directory.FullName, "owner-password.bin")));

            File.Delete(path);
            (pending, dialog) = Open();
            Field<TextBox>(dialog, "ProgramArguments").Text = "new file";
            Click(dialog, strings.Confirm);
            await pending.WaitAsync(token);
            Assert.Equal("new file", profile.Load().run_after_arguments);

            (Task Pending, Window Dialog) Open()
            {
                var task = dialogs.ShowSettingsAsync();
                var window = Assert.Single(owner.OwnedWindows);
                Assert.Equal(strings.SettingsTitle, window.Title);
                return (task, window);
            }
        }
        finally
        {
            foreach (var dialog in owner.OwnedWindows.ToArray())
                dialog.Close();
            directory.Delete(recursive: true);
        }
    }

    private static T Field<T>(Window window, string id) where T : Control =>
        Assert.Single(window.GetLogicalDescendants().OfType<T>(), control => AutomationProperties.GetAutomationId(control) == id);

    private static void Click(Window window, string label) =>
        Assert.Single(window.GetLogicalDescendants().OfType<Button>(), button => Equals(button.Content, label))
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
}
