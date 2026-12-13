using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using PDFPass2.Localization;
using PDFPass2.Main;
using PDFPass2.Preferences;

namespace PDFPass2.Avalonia;

public sealed class MainWindow : Window
{
    private readonly MainViewModel _view = new();
    private readonly MainPresenter _presenter;
    private bool _runningCommand;

    public MainWindow()
    {
        var settings = new SettingsState { language = "en", always_default_owner_password = false };
        var localization = new LocalizationService(settings.language);
        var adapters = new DevelopmentAdapters(_view);
        _presenter = new MainPresenter(_view, new MainModel(), adapters, adapters, settings, localization, adapters);

        DataContext = _view;
        _view.CloseRequested += (_, _) => Close();
        Title = "PDFPass 2 (Avalonia Development)";
        Width = 480;
        Height = 260;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Opened += async (_, _) => await RunCommandAsync(_presenter.InitializeAsync);

        var commands = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Children =
            {
                InspectButton("Inspect unlocked sample", DevelopmentAdapters.UnlockedSample),
                InspectButton("Inspect locked sample", DevelopmentAdapters.LockedSample)
            }
        };
        commands.Bind(IsEnabledProperty, new ReflectionBinding($"!{nameof(MainViewModel.IsBusy)}"));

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
                commands,
                Readout(nameof(MainViewModel.InputFile), "Sample: {0}"),
                Readout(nameof(MainViewModel.IsInputLocked), "Locked: {0}"),
                Readout(nameof(MainViewModel.OutputFile), "Suggested output (preview): {0}"),
                Readout(nameof(MainViewModel.Status), "{0}")
            }
        };
    }

    private Button InspectButton(string label, string sample)
    {
        var button = new Button { Content = label };
        button.Click += async (_, _) => await RunCommandAsync(() =>
        {
            _view.InputFile = sample;
            return _presenter.InputFileChangedAsync();
        });
        return button;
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
        if (_view.IsBusy)
            e.Cancel = true;
    }
}
