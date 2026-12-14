using System;
using System.Collections.Generic;
using System.IO;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using PDFPass2.Localization;
using PDFPass2.Preferences;

namespace PDFPass2.Avalonia;

internal sealed class SettingsDialog : Window
{
    private bool _saving;

    public SettingsDialog(SettingsState target, LocalizationService localization, DevelopmentPreferences preferences)
    {
        var baseline = target.SnapshotPreferences();
        var settings = new SettingsState();
        settings.ApplyPreferences(baseline);
        var strings = localization.Strings;
        Title = strings.SettingsTitle;
        Width = 520;
        SizeToContent = SizeToContent.Height;
        ShowInTaskbar = false;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        // Controls are the draft; only Save can write the explicitly editable fields.
        var applyFlags = new List<Action>();
        CheckBox Flag(string id, string label, bool initial, Action<bool> apply)
        {
            var check = new CheckBox { Content = label, IsChecked = initial };
            AutomationProperties.SetAutomationId(check, id);
            applyFlags.Add(() => apply(check.IsChecked == true));
            return check;
        }

        var algorithms = new[] { LockAlgorithm.AES_256, LockAlgorithm.AES_128, LockAlgorithm.RC4_128 };
        var algorithm = new ComboBox
        {
            ItemsSource = new[] { strings.AES256Recommended, strings.AES128, strings.RC4128 },
            SelectedIndex = Array.IndexOf(algorithms, settings.lock_algorithm)
        };
        var lockOptions = Section(strings.LockOptions, FieldLabel(strings.Algorithm, algorithm, "LockAlgorithm"), algorithm,
            Flag("LockMetadata", strings.LockMetadata, settings.lock_metadata, value => settings.lock_metadata = value),
            Flag("ConfirmPassword", strings.ConfirmPassword, settings.password_confirm, value => settings.password_confirm = value));

        TextBox? password = null;
        if (preferences.HasSecretStore)
        {
            var input = new TextBox
            {
                Text = target.owner_password,
                PasswordChar = '*',
                IsUndoEnabled = false,
                PlaceholderText = strings.PermanentOwnerPassword
            };
            password = input;
            var reveal = new Button { Content = strings.ShowPassword };
            reveal.Click += (_, _) =>
            {
                input.RevealPassword = !input.RevealPassword;
                reveal.Content = input.RevealPassword ? strings.HidePassword : strings.ShowPassword;
            };
            Closed += (_, _) =>
            {
                input.RevealPassword = false;
                input.Clear();
            };
            lockOptions.Children.Add(FieldLabel(strings.OwnerPassword, input, "OwnerPassword"));
            lockOptions.Children.Add(input);
            lockOptions.Children.Add(reveal);
            lockOptions.Children.Add(Flag("AlwaysDefaultOwnerPassword", strings.SetAutomatically,
                settings.always_default_owner_password, value => settings.always_default_owner_password = value));
        }

        var permissions = Section(strings.Permissions,
            WrappedText(strings.PermissionsIgnoredWarning),
            Flag("PrintHigh", strings.AllowPrintingHighRes, settings.allow_printing, value => settings.allow_printing = value),
            Flag("PrintLow", strings.AllowPrintingLowRes, settings.allow_degraded_printing, value => settings.allow_degraded_printing = value),
            Flag("Modify", strings.AllowDocumentModification, settings.allow_modifying, value => settings.allow_modifying = value),
            Flag("Annotate", strings.AllowAddAnnotations, settings.allow_modifying_annotations, value => settings.allow_modifying_annotations = value),
            Flag("Copy", strings.AllowContentCopy, settings.allow_copying, value => settings.allow_copying = value),
            Flag("FillForms", strings.AllowFillForm, settings.allow_form_fill, value => settings.allow_form_fill = value),
            Flag("Assemble", strings.AllowPageArrangement, settings.allow_assembly, value => settings.allow_assembly = value),
            Flag("ScreenReaders", strings.AllowAccessTechnologies, settings.allow_screenreaders, value => settings.allow_screenreaders = value));

        var run = Flag("RunProgram", strings.RunProgram, settings.run_after, value => settings.run_after = value);
        var path = new TextBox { Text = settings.run_after_file };
        var arguments = new TextBox { Text = settings.run_after_arguments, PlaceholderText = strings.ParametersPlaceholder };
        var pathError = WrappedText(strings.RunFileNotExists);
        pathError.IsVisible = false;
        AutomationProperties.SetAutomationId(pathError, "ProgramPathError");
        AutomationProperties.SetLiveSetting(pathError, AutomationLiveSetting.Assertive);
        path.TextChanged += (_, _) => pathError.IsVisible = false;
        run.IsCheckedChanged += (_, _) => pathError.IsVisible = false;
        var afterLocking = Section(strings.AfterLocking,
            Flag("OpenOutput", strings.OpenOutputFile, settings.open_after, value => settings.open_after = value),
            Flag("ShowFolder", strings.OpenFileInExplorer, settings.show_folder_after, value => settings.show_folder_after = value),
            Flag("CloseAfter", strings.ClosePDFPass, settings.close_after, value => settings.close_after = value),
            Flag("ShowSuccess", strings.ShowLockSuccessDialog, settings.confirmation_dialog_after, value => settings.confirmation_dialog_after = value),
            run, FieldLabel(strings.ProgramPathPlaceholder, path, "ProgramPath"), path, pathError,
            FieldLabel(strings.Parameters, arguments, "ProgramArguments"), arguments, WrappedText(strings.OutputFilePathAdded));

        var save = new Button { Content = strings.Confirm, IsDefault = true };
        var cancel = new Button { Content = strings.Cancel, IsCancel = true };
        var saveError = new TextBlock { TextWrapping = TextWrapping.Wrap };
        saveError.IsVisible = false;
        AutomationProperties.SetAutomationId(saveError, "PreferencesSaveError");
        AutomationProperties.SetLiveSetting(saveError, AutomationLiveSetting.Assertive);
        var credentialCommitted = false;

        save.Click += async (_, _) =>
        {
            if (_saving)
                return;

            saveError.IsVisible = false;
            saveError.Text = null;
            if (run.IsChecked == true && !File.Exists(path.Text))
            {
                pathError.IsVisible = true;
                path.Focus();
                path.SelectAll();
                pathError.BringIntoView();
                return;
            }

            if (algorithm.SelectedIndex >= 0)
                settings.lock_algorithm = algorithms[algorithm.SelectedIndex];
            foreach (var apply in applyFlags)
                apply();
            settings.run_after_file = path.Text ?? string.Empty;
            settings.run_after_arguments = arguments.Text ?? string.Empty;

            var content = (DockPanel)Content!;
            _saving = true;
            content.IsEnabled = false;
            try
            {
                if (password is not null && (password.Text ?? string.Empty) != target.owner_password)
                {
                    if (!await preferences.TrySaveOwnerPasswordAsync(target, password.Text ?? string.Empty))
                    {
                        saveError.Text = strings.OwnerPasswordStorageUnavailable;
                        return;
                    }
                    credentialCommitted = true;
                }

                if (!await preferences.TrySaveAsync(target, baseline, settings.SnapshotPreferences()))
                {
                    saveError.Text = credentialCommitted
                        ? strings.OwnerPasswordSavedPreferencesFailed
                        : strings.PreferencesSaveFailed;
                    return;
                }
            }
            finally
            {
                _saving = false;
                content.IsEnabled = true;
                if (saveError.Text is not null)
                {
                    saveError.IsVisible = true;
                    save.Focus();
                }
            }

            Close();
        };
        cancel.Click += (_, _) => Close();
        Opened += (_, _) => algorithm.Focus();

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
            Margin = new Thickness(0, 12, 0, 0),
            Children = { save, cancel }
        };
        DockPanel.SetDock(actions, Dock.Bottom);
        DockPanel.SetDock(saveError, Dock.Bottom);
        Content = new DockPanel
        {
            Margin = new Thickness(20),
            Children =
            {
                actions,
                saveError,
                new ScrollViewer
                {
                    MaxHeight = 500,
                    Content = new StackPanel { Spacing = 16, Children = { lockOptions, permissions, afterLocking } }
                }
            }
        };
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        if (_saving)
            e.Cancel = true;
    }

    private static TextBlock WrappedText(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap };

    private static Label FieldLabel(string text, Control target, string id)
    {
        var label = new Label { Content = text, Target = target, Padding = new Thickness(0) };
        AutomationProperties.SetAutomationId(target, id);
        AutomationProperties.SetLabeledBy(target, label);
        return label;
    }

    private static StackPanel Section(string title, params Control[] controls)
    {
        var section = new StackPanel { Spacing = 2 };
        section.Children.Add(new TextBlock { Text = title, FontWeight = FontWeight.Bold });
        section.Children.AddRange(controls);
        return section;
    }
}
