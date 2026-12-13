using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using PDFPass2.Localization;
using PDFPass2.Preferences;
using Xunit;

namespace PDFPass2.Avalonia.Tests;

internal static class SettingsChecks
{
    public static async Task RunAsync(MainWindow owner, MainViewModel view, CancellationToken token)
    {
        var localization = new LocalizationService("fi-FI");
        var strings = localization.Strings;
        var settings = new SettingsState
        {
            language = "sk-SK", owner_password = "synthetic test value", always_default_owner_password = false,
            lock_algorithm = LockAlgorithm.AES_128, allow_screenreaders = true,
            run_after_file = "original program", run_after_arguments = "original arguments"
        };
        var dialogs = new MainDialogs(owner, view, localization, settings);
        (string Id, Func<bool> Read)[] flags =
        [
            ("LockMetadata", () => settings.lock_metadata), ("ConfirmPassword", () => settings.password_confirm),
            ("PrintHigh", () => settings.allow_printing), ("PrintLow", () => settings.allow_degraded_printing),
            ("Modify", () => settings.allow_modifying), ("Annotate", () => settings.allow_modifying_annotations),
            ("Copy", () => settings.allow_copying), ("FillForms", () => settings.allow_form_fill),
            ("Assemble", () => settings.allow_assembly), ("ScreenReaders", () => settings.allow_screenreaders),
            ("OpenOutput", () => settings.open_after), ("ShowFolder", () => settings.show_folder_after),
            ("CloseAfter", () => settings.close_after), ("ShowSuccess", () => settings.confirmation_dialog_after)
        ];
        var initial = flags.Select(flag => flag.Read()).ToArray();
        using var fixture = new TemporaryFile();
        foreach (var dismiss in new Action<Window>[]
        {
            dialog => Click(FindButton(dialog, strings.Cancel)),
            dialog => dialog.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None),
            dialog => dialog.Close()
        })
        {
            var (pending, dialog) = Open();
            try
            {
                Edit(dialog);
                dismiss(dialog);
                await pending.WaitAsync(token);
                AssertOriginal();
                Assert.Empty(owner.OwnedWindows);
            }
            finally
            {
                if (dialog.IsVisible)
                    dialog.Close();
            }
        }

        var (savePending, saving) = Open();
        try
        {
            Edit(saving);
            var path = Field<TextBox>(saving, "ProgramPath");
            path.Text = fixture.Path + ".missing";
            Click(FindButton(saving, strings.Confirm));
            Assert.True(saving.IsVisible);
            Assert.False(savePending.IsCompleted);
            Assert.True(path.IsFocused);
            Assert.Equal(strings.RunFileNotExists, Field<TextBlock>(saving, "ProgramPathError").Text);
            Assert.True(Field<TextBlock>(saving, "ProgramPathError").IsVisible);
            AssertOriginal();

            path.Text = fixture.Path;
            saving.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            await savePending.WaitAsync(token);
            Assert.Empty(owner.OwnedWindows);
            Assert.Equal(LockAlgorithm.RC4_128, settings.lock_algorithm);
            Assert.Equal(1, (int)settings.lock_algorithm);
            Assert.True(settings.run_after);
            Assert.Equal(fixture.Path, settings.run_after_file);
            Assert.Equal("--test only", settings.run_after_arguments);
            Assert.Equal(initial.Select(value => !value), flags.Select(flag => flag.Read()));
            Assert.Equal("sk-SK", settings.language);
            Assert.Equal("synthetic test value", settings.owner_password);
            Assert.False(settings.always_default_owner_password);
        }
        finally
        {
            if (saving.IsVisible)
                saving.Close();
        }

        var (reopened, current) = Open();
        try
        {
            Assert.Equal(strings.RC4128, Field<ComboBox>(current, "LockAlgorithm").SelectedItem);
            Assert.Equal(fixture.Path, Field<TextBox>(current, "ProgramPath").Text);
            Field<CheckBox>(current, "RunProgram").IsChecked = false;
            Field<TextBox>(current, "ProgramPath").Text = fixture.Path + ".missing";
            Click(FindButton(current, strings.Confirm));
            await reopened.WaitAsync(token);
            Assert.False(settings.run_after);
            Assert.Equal(fixture.Path + ".missing", settings.run_after_file);
        }
        finally
        {
            if (current.IsVisible)
                current.Close();
        }

        var english = new LocalizationService("en").Strings;
        var command = FindButton(owner, english.Settings);
        Assert.True(view.IsInputLocked);
        view.InputFile = DevelopmentAdapters.UnlockedSample;
        Click(command);
        var hostDialog = Assert.Single(owner.OwnedWindows);
        try
        {
            Assert.True(view.IsBusy);
            Assert.True(view.IsInputLocked); // Refresh has not run while the dialog is open.
            Assert.False(command.IsEffectivelyEnabled);
            Field<CheckBox>(hostDialog, "CloseAfter").IsChecked = true;
            Click(FindButton(hostDialog, english.Confirm));
            await HostLifecycleTests.WaitForIdleAsync(view, token);
            Assert.False(view.IsInputLocked);
            Assert.True(owner.IsVisible); // Saving does not activate the post-lock behavior.
            Click(command);
            var hostReopened = Assert.Single(owner.OwnedWindows);
            Assert.True(Field<CheckBox>(hostReopened, "CloseAfter").IsChecked);
            hostReopened.Close();
            await HostLifecycleTests.WaitForIdleAsync(view, token);
        }
        finally
        {
            foreach (var dialog in owner.OwnedWindows.ToArray())
                dialog.Close();
        }
        return;

        (Task Pending, Window Dialog) Open()
        {
            var pending = dialogs.ShowSettingsAsync();
            var dialog = Assert.Single(owner.OwnedWindows);
            Assert.Same(owner, dialog.Owner);
            Assert.False(pending.IsCompleted);
            Assert.Equal(strings.SettingsTitle, dialog.Title);
            Assert.Equal(settings.run_after, Field<CheckBox>(dialog, "RunProgram").IsChecked);
            Assert.Equal(settings.run_after_file, Field<TextBox>(dialog, "ProgramPath").Text);
            Assert.Equal(settings.run_after_arguments, Field<TextBox>(dialog, "ProgramArguments").Text);
            Assert.Equal(flags.Select(flag => flag.Read()), flags.Select(flag => Field<CheckBox>(dialog, flag.Id).IsChecked == true));
            return (pending, dialog);
        }

        void Edit(Window dialog)
        {
            var algorithm = Field<ComboBox>(dialog, "LockAlgorithm");
            Assert.Equal(strings.AES128, algorithm.SelectedItem);
            algorithm.SelectedItem = strings.RC4128;
            foreach (var (id, read) in flags)
                Field<CheckBox>(dialog, id).IsChecked = !read();
            Field<CheckBox>(dialog, "RunProgram").IsChecked = true;
            Field<TextBox>(dialog, "ProgramPath").Text = fixture.Path;
            Field<TextBox>(dialog, "ProgramArguments").Text = "--test only";
            AssertOriginal();
        }

        void AssertOriginal()
        {
            Assert.Equal(LockAlgorithm.AES_128, settings.lock_algorithm);
            Assert.False(settings.run_after);
            Assert.Equal("original program", settings.run_after_file);
            Assert.Equal("original arguments", settings.run_after_arguments);
            Assert.Equal(initial, flags.Select(flag => flag.Read()));
        }
    }

    private static T Field<T>(Window window, string id) where T : Control =>
        Assert.Single(window.GetLogicalDescendants().OfType<T>(), field => AutomationProperties.GetAutomationId(field) == id);

    private static Button FindButton(Window window, string label) =>
        Assert.Single(window.GetLogicalDescendants().OfType<Button>(), button => Equals(button.Content, label));

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private sealed class TemporaryFile : IDisposable
    {
        public string Path { get; } = System.IO.Path.GetTempFileName();

        public void Dispose() => File.Delete(Path);
    }
}
