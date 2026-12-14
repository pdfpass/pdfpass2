using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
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

    internal MainWindow(DevelopmentPreferences preferences, bool inspectLocalPdf = false,
        Func<Task<string?>>? selectLocalPdf = null)
    {
        var settings = preferences.Load();
        var localization = new LocalizationService(settings.language);
        var strings = localization.Strings;
        var adapters = new DevelopmentAdapters(inspectLocalPdf
            ? new DesktopPdfOperations(new PdfUtils(new PdfFileSystem())) : null);
        var dialogs = new MainDialogs(this, _view, localization, settings, preferences);
        _presenter = new MainPresenter(_view, new MainModel(), dialogs, adapters, settings, localization, adapters);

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
            Content = InspectionPanel(strings, selectLocalPdf ?? (() => LocalPdfSelection.PickAsync(this, strings)),
                settingsButton);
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

    private Control InspectionPanel(Strings strings, Func<Task<string?>> selectLocalPdf, Button settingsButton)
    {
        var selected = InspectionReadout("SelectedLocalPdf");
        var mode = InspectionReadout("LocalPdfLockState");
        var output = InspectionReadout("LocalPdfSuggestedOutput");
        output.Bind(TextBlock.TextProperty, new ReflectionBinding(nameof(MainViewModel.OutputFile))
            { StringFormat = $"{strings.InspectionSuggestion}: {{0}}" });
        var status = InspectionReadout("LocalPdfStatus");
        status.Bind(TextBlock.TextProperty, new ReflectionBinding(nameof(MainViewModel.Status)));
        var pick = CommandButton(strings.SelectLocalPdf, () => RunHostBusyAsync(PickAndInspectAsync));
        AutomationProperties.SetAutomationId(pick, "SelectLocalPdf");
        BindCommandEnabled(pick);
        selected.Text = $"{strings.InputFile}:";
        mode.Text = $"{strings.InspectionLockState}:";

        return new ScrollViewer
        {
            Content = new StackPanel
            {
                Margin = new Thickness(24), Spacing = 8,
                Children =
                {
                    new TextBlock { Text = strings.InspectionDescription, TextWrapping = TextWrapping.Wrap },
                    pick, selected, mode, output, settingsButton, status
                }
            }
        };

        async Task PickAndInspectAsync()
        {
            string? path;
            bool supported;
            try
            {
                path = await selectLocalPdf();
                if (path is null)
                    return;
                supported = await Task.Run(() => LocalPdfSelection.IsSupportedPath(path));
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

            if (!supported)
            {
                _view.SetStatus(strings.LocalPdfSelectionRejected);
                return;
            }

            _view.SetStatus("");
            _view.OutputFile = "";
            _view.UpdateView(false);
            selected.Text = $"{strings.InputFile}: {path}";
            mode.Text = $"{strings.InspectionLockState}:";
            _view.InputFile = path;
            await _presenter.InputFileChangedAsync();
            if (_view.OutputFile.Length > 0)
                mode.Text = $"{strings.InspectionLockState}: {(_view.IsInputLocked ? strings.Locked : strings.Unlocked)}";
            else if (_view.Status.Length == 0)
                _view.SetStatus(strings.FileNotExist);
        }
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
