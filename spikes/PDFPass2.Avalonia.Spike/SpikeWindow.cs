using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;

namespace PDFPass2.Avalonia.Spike;

internal sealed class SpikeWindow : Window
{
    private readonly TextBlock modalStatus = new() { Text = "Modal ready." };
    private readonly TextBlock pickerStatus = new() { Text = "Picker ready.", TextWrapping = TextWrapping.Wrap };

    public SpikeWindow()
    {
        Title = "PDFPass 2 Avalonia Spike";
        Width = 560;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var showModal = new Button { Content = "Show owner-modal dialog" };
        showModal.Click += ShowModal;
        var pickFile = new Button { Content = "Open native file picker" };
        pickFile.Click += PickFile;

        Content = new StackPanel
        {
            Margin = new Thickness(24),
            Spacing = 12,
            Children = { showModal, modalStatus, pickFile, pickerStatus }
        };
    }

    private async void ShowModal(object? sender, RoutedEventArgs args)
    {
        var complete = new Button { Content = "Complete", IsDefault = true };
        var dialog = new Window
        {
            Title = "Owner-modal dialog",
            Width = 340,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new StackPanel
            {
                Margin = new Thickness(24),
                Spacing = 12,
                Children =
                {
                    new TextBlock { Text = "Close this dialog to return to the main window.", TextWrapping = TextWrapping.Wrap },
                    complete
                }
            }
        };
        complete.Click += (_, _) => dialog.Close(true);

        modalStatus.Text = "Waiting for dialog to close.";
        bool completed = await dialog.ShowDialog<bool>(this);
        modalStatus.Text = completed ? "Dialog completed." : "Dialog dismissed.";
    }

    private async void PickFile(object? sender, RoutedEventArgs args)
    {
        if (!StorageProvider.CanOpen)
        {
            pickerStatus.Text = "File picker unavailable.";
            return;
        }

        pickerStatus.Text = "Waiting for file selection.";
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Select a local test file",
            AllowMultiple = false
        });

        if (files.Count == 0)
        {
            pickerStatus.Text = "Selection canceled.";
            return;
        }

        string? path = files[0].TryGetLocalPath();
        pickerStatus.Text = path is null ? "The selection has no local path." : $"Local path: {path}";
    }
}
