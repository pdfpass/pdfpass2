using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using PDFPass2.Infrastructure;
using PDFPass2.Localization;
using PDFPass2.Main;
using PDFPass2.Pdf;
using PDFPass2.Resources;

namespace PDFPass2.Avalonia;

public sealed class MainWindow : Window
{
    private readonly MainViewModel _view = new();
    private readonly MainPresenter _presenter;
    private bool _runningCommand;

    public MainWindow() : this(new DevelopmentPreferences()) { }

    internal MainWindow(DevelopmentPreferences preferences, DevelopmentPdfMode mode = DevelopmentPdfMode.Simulated,
        Func<Task<string?>>? selectLocalPdf = null, Func<Task<string?>>? selectOutputFolder = null)
    {
        var inspectLocalPdf = mode != DevelopmentPdfMode.Simulated;
        var allowLock = mode == DevelopmentPdfMode.Lock;
        var settings = preferences.Load();
        var localization = new LocalizationService(settings.language);
        var strings = localization.Strings;
        var adapters = new DevelopmentAdapters(inspectLocalPdf
            ? new DesktopPdfOperations(new PdfUtils(new PdfFileSystem(checkUnixAliases: allowLock))) : null, allowLock);
        var dialogs = new MainDialogs(this, _view, localization, settings, preferences);
        _presenter = new MainPresenter(_view, new MainModel(), dialogs, adapters, settings, localization, adapters,
            allowPostWriteActions: false);

        DataContext = _view;
        _view.CloseRequested += (_, _) => Close();
        Title = "PDFPass 2 (Avalonia Development)";
        Width = 480;
        Height = 340;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Opened += async (_, _) => await RunCommandAsync(() => RunHostBusyAsync(async () =>
        {
            var passwordLoaded = await preferences.TryLoadOwnerPasswordAsync(settings);
            await _presenter.InitializeAsync();
            if (!passwordLoaded)
                await dialogs.ShowErrorAsync(strings.OwnerPasswordStorageUnavailable);
        }));

        // Editing preferences must not reopen an already inspected file.
        var settingsButton = CommandButton(strings.Settings, inspectLocalPdf
            ? () => RunHostBusyAsync(dialogs.ShowSettingsAsync)
            : _presenter.ShowSettingsAsync);
        BindCommandEnabled(settingsButton);
        AutomationProperties.SetAutomationId(settingsButton, "DevelopmentSettings");

        if (inspectLocalPdf)
        {
            Height = allowLock ? 680 : 520;
            Content = InspectionPanel(strings, selectLocalPdf ?? (() => LocalPdfSelection.PickAsync(this, strings)),
                selectOutputFolder ?? (() => LocalPdfSelection.PickOutputFolderAsync(this, strings)), settingsButton,
                allowLock ? adapters : null, dialogs);
            return;
        }

        var samples = CommandRow(
            InspectButton("Inspect unlocked sample", DevelopmentAdapters.UnlockedSample),
            InspectButton("Inspect locked sample", DevelopmentAdapters.LockedSample));
        var notices = CommandRow(
            CommandButton("Preview information", () => dialogs.ShowInfoAsync("This is an information preview.")),
            CommandButton("Preview error", () => dialogs.ShowErrorAsync("This is an error preview.")));
        var confirmations = CommandRow(
            CommandButton("Preview warning", () => dialogs.ShowWarningAsync(localization.Strings.NoReadingPasswordWarning)),
            CommandButton("Preview overwrite", () => dialogs.ConfirmOverwriteAsync()));

        Content = new StackPanel
        {
            Margin = new Thickness(24),
            Spacing = 8,
            Children =
            {
                new TextBlock
                {
                    Text = "Simulated samples only. No PDFs are opened or written.",
                    TextWrapping = TextWrapping.Wrap
                },
                samples,
                Readout(nameof(MainViewModel.InputFile), "Sample: {0}"),
                Readout(nameof(MainViewModel.IsInputLocked), "Locked: {0}"),
                Readout(nameof(MainViewModel.OutputFile), "Suggested output (preview): {0}"),
                notices,
                confirmations,
                settingsButton,
                Readout(nameof(MainViewModel.Status), "{0}")
            }
        };
    }

    private Control InspectionPanel(Strings strings, Func<Task<string?>> selectLocalPdf,
        Func<Task<string?>> selectOutputFolder, Button settingsButton, DevelopmentAdapters? locking,
        MainDialogs dialogs)
    {
        var input = PathField(strings.InputFile, "LocalPdfInputPath");
        var output = PathField(strings.OutputFile, "LocalPdfOutputPath");
        var selected = InspectionReadout("SelectedLocalPdf");
        var mode = InspectionReadout("LocalPdfLockState");
        var proposed = InspectionReadout("LocalPdfSuggestedOutput");
        var outputStatus = InspectionReadout("LocalPdfOutputStatus");
        var status = InspectionReadout("LocalPdfStatus");
        status.Bind(TextBlock.TextProperty, new ReflectionBinding(nameof(MainViewModel.Status)));
        proposed.Bind(TextBlock.TextProperty, new ReflectionBinding(nameof(MainViewModel.OutputFile))
            { StringFormat = $"{strings.ProposedOutput}: {{0}}" });
        var reset = PathButton(strings.UseSuggestedOutput, "UseSuggestedOutput", () =>
        {
            _presenter.RestoreSuggestedOutputFile();
            output.Text = _view.OutputFile;
            outputStatus.Text = "";
            return Task.CompletedTask;
        });
        reset.IsEnabled = false;
        Action<bool>? resetPasswords = null;
        Action? resetMode = null;
        var pick = PathButton(strings.SelectLocalPdf, "SelectLocalPdf", PickAndInspectAsync);
        var applyInput = PathButton(strings.ApplyPath, "ApplyInputPath", ApplyInputAsync);
        var pickFolder = PathButton(strings.SelectOutputFolder, "SelectOutputFolder", PickFolderAsync);
        var applyOutput = PathButton(strings.ApplyPath, "ApplyOutputPath", ApplyOutputAsync);
        selected.Text = $"{strings.InputFile}:";
        mode.Text = $"{strings.InspectionLockState}:";
        var committedInputText = "";
        var lastOutput = "";

        var panel = new StackPanel
        {
            Margin = new Thickness(24), Spacing = 8,
            Children =
            {
                new TextBlock { Text = locking is null ? strings.InspectionDescription : strings.DevelopmentLockDescription,
                    TextWrapping = TextWrapping.Wrap },
                new TextBlock { Text = strings.InputFile }, input, CommandRow(pick, applyInput), selected, mode, status,
                new TextBlock { Text = strings.OutputFile }, output, CommandRow(pickFolder, applyOutput),
                BusyRow(reset), proposed, outputStatus
            }
        };
        Action updateActions = () => { };
        if (locking is not null)
        {
            var standard = new RadioButton { Content = strings.StandardMode, IsChecked = true };
            var recovery = new RadioButton { Content = strings.RecoveryMode };
            AutomationProperties.SetAutomationId(standard, "StandardUnlockMode");
            AutomationProperties.SetAutomationId(recovery, "RecoveryUnlockMode");
            var choices = CommandRow(standard, recovery);
            panel.Children.Add(choices);
            resetMode = () => standard.IsChecked = true;
            var hint = new TextBlock
            {
                Text = strings.DevelopmentUnlockHint, TextWrapping = TextWrapping.Wrap, IsVisible = false
            };
            AutomationProperties.SetAutomationId(hint, "LocalPdfUnlockHint");
            panel.Children.Add(hint);
            var (_, user, generate, setUserLabel) = AddPasswordField(panel, strings, strings.UserPassword, "ReadingPassword",
                nameof(MainViewModel.UserPassword), strings.Generate, _presenter.GeneratePassword);
            var (ownerGroup, owner, _, _) = AddPasswordField(panel, strings, strings.OwnerPassword, "OperationOwnerPassword",
                nameof(MainViewModel.OwnerPassword), strings.DefaultPassword, _presenter.UseDefaultOwnerPassword);
            var lockButton = PathButton(strings.Lock, "LockLocalPdf", () => WriteAsync(locked: false));
            var unlockButton = PathButton(strings.Unlock, "UnlockLocalPdf", () => WriteAsync(locked: true));
            panel.Children.Add(BusyRow(new StackPanel
            {
                Orientation = Orientation.Horizontal, Spacing = 8, Children = { lockButton, unlockButton }
            }));
            updateActions = () =>
            {
                var locked = _view.IsInputLocked;
                var recover = recovery.IsChecked == true;
                choices.IsVisible = locked && locking.HasInspectedSource && reset.IsEnabled;
                setUserLabel(locked ? strings.Password : strings.UserPassword);
                hint.Text = recover ? $"{strings.RecoveryModeDescription} {strings.DevelopmentRecoveryHint}" :
                    strings.DevelopmentUnlockHint;
                hint.IsVisible = locked && (!recover || choices.IsVisible);
                unlockButton.Content = recover ? strings.Recover : strings.Unlock;
                unlockButton.IsVisible = locked;
                lockButton.IsVisible = generate.IsVisible = ownerGroup.IsVisible = !locked;
                lockButton.IsEnabled = CanWrite(locked: false);
                unlockButton.IsEnabled = CanWrite(locked: true);
            };
            resetPasswords = clearUserPassword =>
            {
                user.RevealPassword = owner.RevealPassword = false;
                if (clearUserPassword)
                    _view.UserPassword = "";
            };
            recovery.IsCheckedChanged += (_, _) =>
            {
                resetPasswords(true);
                updateActions();
            };
            updateActions();
            input.TextChanged += (_, _) => updateActions();
            output.TextChanged += (_, _) => updateActions();

            // Only the inspected state selects the write action, and only for committed paths.
            bool CanWrite(bool locked) => _view.IsInputLocked == locked && reset.IsEnabled && locking.HasInspectedSource &&
                _view.InputFile.Length != 0 && _view.OutputFile.Length != 0 &&
                (input.Text ?? "") == committedInputText && (output.Text ?? "") == _view.OutputFile;

            async Task WriteAsync(bool locked)
            {
                if (!CanWrite(locked))
                    return;

                var recover = locked && recovery.IsChecked == true;
                user.RevealPassword = false;
                if (!locked)
                    owner.RevealPassword = false;
                var path = _view.InputFile;
                if (!await Task.Run(() => locking.IsCurrentSource(path)))
                    await dialogs.ShowErrorAsync(locked ? strings.UnlockSourceChanged : strings.LockSourceChanged);
                else if (locked)
                    await _presenter.UnlockAsync(recovery: recover);
                else
                    await _presenter.LockAsync();

                if (!locking.HasInspectedSource)
                {
                    resetMode();
                    mode.Text = $"{strings.InspectionLockState}:";
                    reset.IsEnabled = false;
                }
            }
        }
        panel.Children.Add(settingsButton);
        _view.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainViewModel.OutputFile))
            {
                // A presenter update owns the committed proposal, not an unrelated draft.
                if (string.Equals(output.Text ?? "", lastOutput, StringComparison.Ordinal))
                    output.Text = _view.OutputFile;
                lastOutput = _view.OutputFile;
            }
            else if (args.PropertyName == nameof(MainViewModel.IsInputLocked) && _view.IsInputLocked)
            {
                // A lock reading-password draft is not an unlock credential.
                resetPasswords?.Invoke(true);
            }
            updateActions();
        };
        WirePathKeys(input, ApplyInputAsync, () => input.Text = committedInputText);
        WirePathKeys(output, ApplyOutputAsync, () =>
        {
            output.Text = _view.OutputFile;
            outputStatus.Text = "";
        });

        return new ScrollViewer { Content = panel };

        Button PathButton(string label, string id, Func<Task> action)
        {
            var button = CommandButton(label, () => RunHostBusyAsync(action));
            AutomationProperties.SetAutomationId(button, id);
            return button;
        }

        void WirePathKeys(TextBox field, Func<Task> apply, Action cancel)
        {
            field.KeyDown += async (_, args) =>
            {
                if (args.Key is not (Key.Enter or Key.Escape) || args.KeyModifiers != KeyModifiers.None)
                    return;
                args.Handled = true;
                await RunCommandAsync(() => RunHostBusyAsync(args.Key == Key.Enter ? apply : () =>
                {
                    cancel();
                    return Task.CompletedTask;
                }));
            };
        }

        async Task ApplyInputAsync()
        {
            var draft = input.Text ?? "";
            var basePath = Environment.CurrentDirectory;
            var path = await Task.Run(() => LocalPdfSelection.ResolveLocalPath(draft, basePath, requirePdf: true));
            await CommitInputAsync(draft, path, basePath);
        }

        async Task PickAndInspectAsync()
        {
            var basePath = Environment.CurrentDirectory;
            string? path;
            try
            {
                var selection = await selectLocalPdf();
                if (selection is null)
                    return;
                path = await Task.Run(() => LocalPdfSelection.ResolveLocalPath(selection, basePath,
                    requireAbsolute: true, requirePdf: true));
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception)
            {
                _view.SetStatus(strings.LocalPdfSelectionFailed);
                return;
            }

            if (path is null)
            {
                _view.SetStatus(strings.LocalPdfSelectionRejected);
                return;
            }
            await CommitInputAsync(path, path, basePath);
        }

        async Task CommitInputAsync(string display, string? path, string basePath)
        {
            // Reapplying the same path can inspect another file; don't carry the unlock credential over.
            resetMode?.Invoke();
            resetPasswords?.Invoke(_view.IsInputLocked);
            _view.SetStatus("");
            input.Text = committedInputText = display;
            selected.Text = $"{strings.InputFile}: {display}";
            mode.Text = $"{strings.InspectionLockState}:";
            reset.IsEnabled = false;
            _view.InputFile = path ?? "";
            if (await _presenter.InspectCommittedInputAsync(basePath))
            {
                reset.IsEnabled = true;
                mode.Text = $"{strings.InspectionLockState}: {(_view.IsInputLocked ? strings.Locked : strings.Unlocked)}";
            }
            else if (_view.Status.Length == 0)
                _view.SetStatus(path is null ? strings.LocalPdfSelectionRejected : strings.FileNotExist);
        }

        async Task ApplyOutputAsync()
        {
            var draft = output.Text ?? "";
            var basePath = Environment.CurrentDirectory;
            var path = await Task.Run(() => ResolveOutput(draft, basePath));
            if (path is null)
                outputStatus.Text = strings.OutputPathRejected;
            else
                CommitOutput(path);
        }

        async Task PickFolderAsync()
        {
            var basePath = Environment.CurrentDirectory;
            try
            {
                var selection = await selectOutputFolder();
                if (selection is null)
                    return;
                var folder = await Task.Run(() => LocalPdfSelection.ResolveLocalPath(selection, basePath,
                    requireAbsolute: true, folder: true) is { } path && Directory.Exists(path) ? path : null);
                if (folder is null)
                {
                    outputStatus.Text = strings.OutputPathRejected;
                    return;
                }
                var name = Path.GetFileName(output.Text);
                var candidate = string.IsNullOrEmpty(name) ? null :
                    await Task.Run(() => ResolveOutput(Path.Combine(folder, name), basePath));
                if (candidate is not null)
                    CommitOutput(candidate);
                else
                {
                    output.Text = Path.Join(folder, Path.DirectorySeparatorChar.ToString());
                    outputStatus.Text = strings.EnterOutputFilename;
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception)
            {
                outputStatus.Text = strings.OutputPathRejected;
            }
        }

        void CommitOutput(string path)
        {
            _view.OutputFile = path;
            output.Text = path;
            outputStatus.Text = "";
        }

        string? ResolveOutput(string draft, string basePath)
        {
            var path = LocalPdfSelection.ResolveLocalPath(draft, basePath);
            // The shared presenter trims paths at write time. Never commit an output it would redirect.
            return path is not null && (locking is null || path == path.Trim()) && !Directory.Exists(path)
                ? path : null;
        }
    }

    private (StackPanel Group, TextBox Field, Button Action, Action<string> SetLabel) AddPasswordField(
        Panel panel, Strings strings, string label, string id, string property, string actionLabel, Action action)
    {
        var field = PathField(label, id);
        var fieldLabel = new TextBlock { Text = label };
        field.PasswordChar = '*';
        field.IsUndoEnabled = false;
        field.Bind(TextBox.TextProperty, new ReflectionBinding(property) { Mode = BindingMode.TwoWay });
        var reveal = CommandButton(strings.ShowPassword, () =>
        {
            field.RevealPassword = !field.RevealPassword;
            return Task.CompletedTask;
        });
        AutomationProperties.SetAutomationId(reveal, $"{id}Reveal");
        field.PropertyChanged += (_, args) =>
        {
            if (args.Property == TextBox.RevealPasswordProperty)
                UpdateRevealLabel();
        };
        UpdateRevealLabel();
        var apply = CommandButton(actionLabel, () =>
        {
            action();
            return Task.CompletedTask;
        });
        AutomationProperties.SetAutomationId(apply, $"{id}Action");
        var group = new StackPanel { Spacing = 8 };
        group.Children.Add(fieldLabel);
        group.Children.Add(field);
        group.Children.Add(CommandRow(reveal, apply));
        panel.Children.Add(group);
        return (group, field, apply, SetLabel);

        void SetLabel(string text)
        {
            if (fieldLabel.Text == text)
                return;

            fieldLabel.Text = text;
            AutomationProperties.SetName(field, text);
            UpdateRevealLabel();
        }

        void UpdateRevealLabel()
        {
            var text = field.RevealPassword ? strings.HidePassword : strings.ShowPassword;
            reveal.Content = text;
            AutomationProperties.SetName(reveal, $"{text} — {fieldLabel.Text}");
        }
    }

    private static TextBox PathField(string label, string id)
    {
        var field = new TextBox { Text = "" };
        AutomationProperties.SetName(field, label);
        AutomationProperties.SetAutomationId(field, id);
        BindCommandEnabled(field);
        return field;
    }

    private static StackPanel BusyRow(Control control)
    {
        var panel = new StackPanel { Children = { control } };
        BindCommandEnabled(panel);
        return panel;
    }

    private async Task RunHostBusyAsync(Func<Task> command)
    {
        try
        {
            _view.SetHostBusy(true);
            await command();
        }
        finally
        {
            _view.SetHostBusy(false);
        }
    }

    private static TextBlock InspectionReadout(string id)
    {
        var text = new TextBlock { TextWrapping = TextWrapping.Wrap };
        AutomationProperties.SetAutomationId(text, id);
        return text;
    }

    private static void BindCommandEnabled(Control control) =>
        control.Bind(IsEnabledProperty, new ReflectionBinding($"!{nameof(MainViewModel.IsBusy)}"));

    private Button InspectButton(string label, string sample) => CommandButton(label, () =>
    {
        _view.InputFile = sample;
        return _presenter.InputFileChangedAsync();
    });

    private Button CommandButton(string label, Func<Task> command)
    {
        var button = new Button { Content = label };
        button.Click += async (_, _) => await RunCommandAsync(command);
        return button;
    }

    private static StackPanel CommandRow(Button first, Button second)
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Children = { first, second }
        };
        BindCommandEnabled(panel);
        return panel;
    }

    private static TextBlock Readout(string property, string format)
    {
        var text = new TextBlock();
        text.Bind(TextBlock.TextProperty, new ReflectionBinding(property) { StringFormat = format });
        return text;
    }

    private async Task RunCommandAsync(Func<Task> command)
    {
        if (_runningCommand || _view.IsBusy)
            return;

        // Cover synchronous view notifications before the presenter sets IsBusy, too.
        _runningCommand = true;
        try
        {
            await command();
        }
        finally
        {
            _runningCommand = false;
        }
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        if (_view.IsBusy || _runningCommand)
            e.Cancel = true;
    }
}
