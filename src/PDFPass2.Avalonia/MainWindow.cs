using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using PDFPass2.Localization;
using PDFPass2.Main;

namespace PDFPass2.Avalonia;

public sealed class MainWindow : Window
{
    private readonly MainViewModel _view = new();
    private readonly MainPresenter _presenter;
    private bool _runningCommand;
    private bool _initializing;

    public MainWindow() : this(new DevelopmentPreferences()) { }

    internal MainWindow(DevelopmentPreferences preferences)
    {
        var settings = preferences.Load();
        var localization = new LocalizationService(settings.language);
        var adapters = new DevelopmentAdapters();
        var dialogs = new MainDialogs(this, _view, localization, settings, preferences);
        _presenter = new MainPresenter(_view, new MainModel(), dialogs, adapters, settings, localization, adapters);

        DataContext = _view;
        _view.CloseRequested += (_, _) => Close();
        Title = "PDFPass 2 (Avalonia Development)";
        Width = 480;
        Height = 340;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Opened += async (_, _) => await RunCommandAsync(async () =>
        {
            _initializing = true;
            _view.SetBusy(true);
            try
            {
                var passwordLoaded = await preferences.TryLoadOwnerPasswordAsync(settings);
                await _presenter.InitializeAsync();
                if (!passwordLoaded)
                    await dialogs.ShowErrorAsync(localization.Strings.OwnerPasswordStorageUnavailable);
            }
            finally
            {
                _initializing = false;
                _view.SetBusy(false);
            }
        });

        var samples = CommandRow(
            InspectButton("Inspect unlocked sample", DevelopmentAdapters.UnlockedSample),
            InspectButton("Inspect locked sample", DevelopmentAdapters.LockedSample));
        var notices = CommandRow(
            CommandButton("Preview information", () => dialogs.ShowInfoAsync("This is an information preview.")),
            CommandButton("Preview error", () => dialogs.ShowErrorAsync("This is an error preview.")));
        var confirmations = CommandRow(
            CommandButton("Preview warning", () => dialogs.ShowWarningAsync(localization.Strings.NoReadingPasswordWarning)),
            CommandButton("Preview overwrite", () => dialogs.ConfirmOverwriteAsync()));

        var settingsButton = CommandButton(localization.Strings.Settings, _presenter.ShowSettingsAsync);
        settingsButton.Bind(IsEnabledProperty, new ReflectionBinding($"!{nameof(MainViewModel.IsBusy)}"));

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
        panel.Bind(IsEnabledProperty, new ReflectionBinding($"!{nameof(MainViewModel.IsBusy)}"));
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
        if (_view.IsBusy || _initializing)
            e.Cancel = true;
    }
}
