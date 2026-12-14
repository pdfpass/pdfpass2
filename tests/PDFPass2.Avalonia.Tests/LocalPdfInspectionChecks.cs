using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using iText.Kernel.Pdf;
using PDFPass2.Infrastructure;
using PDFPass2.Localization;
using PDFPass2.Pdf;
using PDFPass2.Preferences;
using Xunit;

namespace PDFPass2.Avalonia.Tests;

internal static class LocalPdfInspectionChecks
{
    internal static async Task RunAsync(Window owner, CancellationToken token)
    {
        var directory = Directory.CreateTempSubdirectory();
        using var pickerCleanup = new CancellationTokenSource();
        var strings = new LocalizationService("fi-FI").Strings;
        var profilePath = Path.Combine(directory.FullName, "settings.json");
        var store = new JsonSettingsStore(profilePath);
        var unlocked = Path.Combine(directory.FullName, "päivä one.PDF");
        var encrypted = Path.Combine(directory.FullName, $"ö two-{strings.Locked}.pdf");
        var damaged = Path.Combine(directory.FullName, "damaged.pdf");
        var missing = Path.Combine(directory.FullName, "missing.pdf");
        var unsupported = Path.ChangeExtension(unlocked, ".txt");
        var unlockedSuggestion = Path.Combine(directory.FullName, $"päivä one-{strings.Locked}.pdf");
        var encryptedSuggestion = Path.Combine(directory.FullName, $"ö two-{strings.Unlocked}.pdf");
        var selection = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        MainWindow? window = null;
        try
        {
            store.Write("language", "fi-FI");
            WritePdf(unlocked, new WriterProperties());
            WritePdf(encrypted, PdfUtils.CreateLockWriterProperties("fixture-reader", "fixture-owner", 0,
                EncryptionConstants.ENCRYPTION_AES_128));
            File.WriteAllText(damaged, "Not a PDF.");
            File.WriteAllText(encryptedSuggestion, "Keep existing destination.");
            var sources = new[] { unlocked, encrypted, damaged, encryptedSuggestion, profilePath };
            var originals = sources.Select(File.ReadAllBytes).ToArray();
            var originalFiles = Directory.GetFiles(directory.FullName).Order().ToArray();

            var adapters = new DevelopmentAdapters(new DesktopPdfOperations(new PdfUtils(new PdfFileSystem())));
            Assert.Throws<NotSupportedException>(() => adapters.Lock(unlocked, unlockedSuggestion, "", null,
                default, "", 0, false));
            Assert.Throws<NotSupportedException>(() => adapters.Unlock(encrypted, encryptedSuggestion, "", false, true));
            Assert.Throws<NotSupportedException>(() => adapters.OpenFile(unlockedSuggestion));
            Assert.Throws<NotSupportedException>(() => adapters.RevealFile(encryptedSuggestion));
            Assert.Throws<NotSupportedException>(() => adapters.RunCommand("not-run", ""));

            window = new MainWindow(new DevelopmentPreferences(store), inspectLocalPdf: true, selectLocalPdf: () =>
            {
                Assert.True(Dispatcher.UIThread.CheckAccess());
                calls++;
                return selection.Task.WaitAsync(pickerCleanup.Token);
            });
            window.Show(owner);
            var view = Assert.IsType<MainViewModel>(window.DataContext);
            await HostLifecycleTests.WaitForIdleAsync(view, token);
            var pick = Control<Button>("SelectLocalPdf");
            var settings = Control<Button>("DevelopmentSettings");
            var selected = Control<TextBlock>("SelectedLocalPdf");
            var mode = Control<TextBlock>("LocalPdfLockState");
            var output = Control<TextBlock>("LocalPdfSuggestedOutput");
            var status = Control<TextBlock>("LocalPdfStatus");
            Assert.Equal(strings.SelectLocalPdf, pick.Content);
            Assert.Equal(2, window.GetLogicalDescendants().OfType<Button>().Count());
            Assert.Empty(view.InputFile);
            Assert.Empty(view.OutputFile);
            Assert.StartsWith(strings.InspectionSuggestion, output.Text);

            var pending = BeginSelection();
            Click(pick);
            Click(settings);
            window.Close();
            Assert.True(window.IsVisible);
            Assert.Empty(window.OwnedWindows);
            Assert.Equal(1, calls);
            Assert.Empty(view.InputFile);
            selection.SetResult(unlocked);
            await pending;
            AssertResult(unlocked, unlockedSuggestion, false);
            Assert.False(File.Exists(unlockedSuggestion));

            await SelectAsync(encrypted);
            AssertResult(encrypted, encryptedSuggestion, true);
            await SelectAsync(null);
            AssertResult(encrypted, encryptedSuggestion, true);
            await SelectAsync("https://example.invalid/remote.pdf");
            Assert.Equal(strings.LocalPdfSelectionRejected, status.Text);
            Assert.Equal(encrypted, view.InputFile);
            Assert.Equal(encryptedSuggestion, view.OutputFile);
            Assert.True(view.IsInputLocked);
            await SelectAsync(unsupported);
            Assert.Equal(strings.LocalPdfSelectionRejected, status.Text);

            pending = BeginSelection();
            selection.SetException(new IOException("Synthetic picker failure"));
            await pending;
            Assert.Equal(strings.LocalPdfSelectionFailed, status.Text);

            await SelectAsync(missing);
            Assert.Contains(missing, selected.Text);
            Assert.Equal(strings.FileNotExist, status.Text);
            Assert.Equal($"{strings.InspectionLockState}:", mode.Text);
            Assert.Empty(view.OutputFile);

            pending = BeginSelection();
            selection.SetResult(damaged);
            while (!window.OwnedWindows.Any() && !pending.IsCompleted)
                await Task.Delay(10, token);
            var alert = Assert.Single(window.OwnedWindows);
            Assert.Same(window, alert.Owner);
            Assert.Equal(strings.FileNotPdfOrDamaged, status.Text);
            Assert.False(pick.IsEffectivelyEnabled);
            Assert.False(settings.IsEffectivelyEnabled);
            window.Close();
            Assert.True(window.IsVisible);
            alert.Close();
            await pending;
            Assert.Empty(view.InputFile);
            Assert.Contains(damaged, selected.Text);
            Assert.Empty(view.OutputFile);
            Assert.Equal($"{strings.InspectionLockState}:", mode.Text);

            await SelectAsync(unlocked);
            AssertResult(unlocked, unlockedSuggestion, false);
            Assert.Equal(9, calls);
            window.Close();
            Assert.False(window.IsVisible);
            Assert.False(File.Exists(unlockedSuggestion));
            Assert.Equal(originalFiles, Directory.GetFiles(directory.FullName).Order());
            for (var i = 0; i < sources.Length; i++)
                Assert.Equal(originals[i], File.ReadAllBytes(sources[i]));

            Task BeginSelection()
            {
                selection = new(TaskCreationOptions.RunContinuationsAsynchronously);
                Click(pick);
                Assert.True(view.IsBusy);
                Assert.False(pick.IsEffectivelyEnabled);
                Assert.False(settings.IsEffectivelyEnabled);
                return HostLifecycleTests.WaitForIdleAsync(view, token);
            }

            async Task SelectAsync(string? path)
            {
                var completed = BeginSelection();
                selection.SetResult(path);
                await completed;
                Assert.True(pick.IsEffectivelyEnabled);
                Assert.True(settings.IsEffectivelyEnabled);
            }

            void AssertResult(string input, string suggestion, bool locked)
            {
                Assert.Equal(input, view.InputFile);
                Assert.Equal(suggestion, view.OutputFile);
                Assert.Equal(locked, view.IsInputLocked);
                Assert.Equal($"{strings.InputFile}: {input}", selected.Text);
                Assert.Equal($"{strings.InspectionLockState}: {(locked ? strings.Locked : strings.Unlocked)}", mode.Text);
                Assert.Equal($"{strings.InspectionSuggestion}: {suggestion}", output.Text);
                Assert.Empty(view.Status);
            }

            T Control<T>(string id) where T : Control => Assert.Single(window.GetLogicalDescendants().OfType<T>(),
                element => AutomationProperties.GetAutomationId(element) == id);
        }
        finally
        {
            pickerCleanup.Cancel();
            if (window is not null && window.IsVisible)
            {
                foreach (var dialog in window.OwnedWindows.ToArray())
                    dialog.Close();
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await HostLifecycleTests.WaitForIdleAsync((MainViewModel)window.DataContext!, timeout.Token);
                window.Close();
            }
            directory.Delete(recursive: true);
        }
    }

    private static void WritePdf(string path, WriterProperties properties)
    {
        using var document = new PdfDocument(new PdfWriter(path, properties));
        document.AddNewPage();
    }

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
}
