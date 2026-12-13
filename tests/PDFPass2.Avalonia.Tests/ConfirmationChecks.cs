using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using iText.Kernel.Pdf;
using PDFPass2.Infrastructure;
using PDFPass2.Localization;
using PDFPass2.Main;
using PDFPass2.Pdf;
using PDFPass2.Preferences;
using Xunit;

namespace PDFPass2.Avalonia.Tests;

internal static class ConfirmationChecks
{
    public static async Task RunAsync(Window owner, CancellationToken cancellationToken)
    {
        var directory = Directory.CreateTempSubdirectory("PDFPass2-Avalonia-");
        try
        {
            var input = Path.Combine(directory.FullName, "input.pdf");
            using (var document = new PdfDocument(new PdfWriter(input)))
                document.AddNewPage();
            var original = File.ReadAllBytes(input);
            var localization = new LocalizationService("fi-FI");
            var strings = localization.Strings;

            foreach (var overwrite in new[] { false, true })
            {
                await CheckAsync(overwrite, false, (_, _, decline) => Click(decline));
                await CheckAsync(overwrite, false, (dialog, _, _) =>
                    dialog.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None));
                await CheckAsync(overwrite, false, (dialog, _, _) =>
                    dialog.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None));
                await CheckAsync(overwrite, false, (dialog, _, _) => dialog.Close());
                await CheckAsync(overwrite, true, (_, approve, _) => Click(approve));
            }

            async Task CheckAsync(bool overwrite, bool approved, Action<Window, Button, Button> dismiss)
            {
                var output = Path.Combine(directory.FullName, "output.pdf");
                if (overwrite)
                    File.Copy(input, output);

                var view = new MainViewModel
                {
                    InputFile = input,
                    OutputFile = output,
                    UserPassword = overwrite ? "test-reader" : "",
                    OwnerPassword = "test-owner"
                };
                var settings = new SettingsState
                {
                    password_confirm = false, confirmation_dialog_after = false,
                    open_after = false, show_folder_after = false, run_after = false, close_after = false
                };
                var dialogs = new MainDialogs(owner, view, localization, settings);
                var presenter = new MainPresenter(view, new MainModel(), dialogs, new DevelopmentAdapters(),
                    settings, localization, new DesktopPdfOperations(new PdfUtils(new PdfFileSystem())));

                var operation = presenter.LockAsync();
                try
                {
                    while (!owner.OwnedWindows.Any() && !operation.IsCompleted)
                        await Task.Delay(10, cancellationToken);

                    var dialog = Assert.Single(owner.OwnedWindows);
                    Assert.Same(owner, dialog.Owner);
                    Assert.Equal(strings.Warning, dialog.Title);
                    Assert.Contains(dialog.GetLogicalDescendants().OfType<TextBlock>(), text =>
                        text.Text == (overwrite ? strings.ConfirmOverwriteFile : strings.NoReadingPasswordWarning));
                    var buttons = dialog.GetLogicalDescendants().OfType<Button>().ToArray();
                    Assert.Equal(2, buttons.Length);
                    var approve = Assert.Single(buttons, b => Equals(b.Content, overwrite ? "_Korvaa" : "_Kyllä"));
                    var decline = Assert.Single(buttons, b => Equals(b.Content, overwrite ? "_Peruuta" : "_Ei"));

                    Assert.True(view.IsBusy);
                    Assert.False(operation.IsCompleted);
                    Assert.Empty(view.Status);
                    AssertDestinationUnchanged();
                    dismiss(dialog, approve, decline);
                    await operation.WaitAsync(cancellationToken);

                    Assert.Empty(owner.OwnedWindows);
                    Assert.False(view.IsBusy);
                    Assert.Equal(original, File.ReadAllBytes(input));
                    if (approved)
                    {
                        Assert.Equal(strings.StatusCompleted, view.Status);
                        using var reader = new PdfReader(output,
                            new ReaderProperties().SetPassword("test-owner"u8.ToArray()));
                        using var document = new PdfDocument(reader);
                        Assert.True(reader.IsEncrypted());
                        Assert.Equal(1, document.GetNumberOfPages());
                    }
                    else
                    {
                        Assert.Empty(view.Status);
                        AssertDestinationUnchanged();
                    }
                }
                finally
                {
                    foreach (var pending in owner.OwnedWindows.ToArray())
                        pending.Close();
                    await operation.WaitAsync(cancellationToken);
                    File.Delete(output);
                }

                void AssertDestinationUnchanged()
                {
                    if (overwrite)
                        Assert.Equal(original, File.ReadAllBytes(output));
                    else
                        Assert.False(File.Exists(output));
                }
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
}
