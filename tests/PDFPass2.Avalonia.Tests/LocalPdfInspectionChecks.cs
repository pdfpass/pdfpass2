using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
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
        var destinationFolder = directory.CreateSubdirectory("output folder");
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
        var folderSelection = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var folderCalls = 0;
        MainWindow? window = null;
        try
        {
            store.Write("language", "fi-FI");
            WritePdf(unlocked, new WriterProperties());
            WritePdf(encrypted, PdfUtils.CreateLockWriterProperties("fixture-reader", "fixture-owner", 0,
                EncryptionConstants.ENCRYPTION_AES_128));
            File.WriteAllText(damaged, "Not a PDF.");
            File.WriteAllText(encryptedSuggestion, "Keep existing destination.");
            var custom = Path.Combine(destinationFolder.FullName, "ö custom.pdf");
            File.WriteAllText(custom, "Keep this existing destination too.");
            var sources = new[] { unlocked, encrypted, damaged, encryptedSuggestion, profilePath, custom };
            var originals = sources.Select(File.ReadAllBytes).ToArray();
            var originalFiles = Directory.GetFiles(directory.FullName, "*", SearchOption.AllDirectories).Order().ToArray();

            var adapters = new DevelopmentAdapters(new DesktopPdfOperations(new PdfUtils(new PdfFileSystem())));
            Assert.Throws<NotSupportedException>(() => adapters.Lock(unlocked, unlockedSuggestion, "", null,
                default, "", 0, false));
            Assert.Throws<NotSupportedException>(() => adapters.Unlock(encrypted, encryptedSuggestion, "", false, true));
            Assert.Throws<NotSupportedException>(() => adapters.Unlock(encrypted, encryptedSuggestion, "fixture-owner",
                false, false));
            Assert.Throws<NotSupportedException>(() => adapters.Unlock(encrypted, encryptedSuggestion, "",
                recovery: true, overwrite: true));
            Assert.Throws<NotSupportedException>(() => adapters.CheckUnlockPassword(encrypted, "", recovery: true));
            Assert.Throws<NotSupportedException>(() => adapters.IsPasswordCorrect(encrypted, "fixture-owner"));
            Assert.Throws<NotSupportedException>(() =>
                adapters.IsPasswordWithFullPermissions(encrypted, "fixture-owner"));
            Assert.Throws<NotSupportedException>(() => adapters.OpenFile(unlockedSuggestion));
            Assert.Throws<NotSupportedException>(() => adapters.RevealFile(encryptedSuggestion));
            Assert.Throws<NotSupportedException>(() => adapters.RunCommand("not-run", ""));

            window = new MainWindow(new DevelopmentPreferences(store), DevelopmentPdfMode.Inspect, selectLocalPdf: () =>
            {
                Assert.True(Dispatcher.UIThread.CheckAccess());
                calls++;
                return selection.Task.WaitAsync(pickerCleanup.Token);
            }, selectOutputFolder: () =>
            {
                Assert.True(Dispatcher.UIThread.CheckAccess());
                folderCalls++;
                return folderSelection.Task.WaitAsync(pickerCleanup.Token);
            });
            window.Show(owner);
            var view = Assert.IsType<MainViewModel>(window.DataContext);
            await HostLifecycleTests.WaitForIdleAsync(view, token);
            var pick = Control<Button>("SelectLocalPdf");
            var settings = Control<Button>("DevelopmentSettings");
            var inputDraft = Control<TextBox>("LocalPdfInputPath");
            var outputDraft = Control<TextBox>("LocalPdfOutputPath");
            var applyInput = Control<Button>("ApplyInputPath");
            var applyOutput = Control<Button>("ApplyOutputPath");
            var pickFolder = Control<Button>("SelectOutputFolder");
            var reset = Control<Button>("UseSuggestedOutput");
            var outputStatus = Control<TextBlock>("LocalPdfOutputStatus");
            var selected = Control<TextBlock>("SelectedLocalPdf");
            var mode = Control<TextBlock>("LocalPdfLockState");
            var output = Control<TextBlock>("LocalPdfSuggestedOutput");
            var status = Control<TextBlock>("LocalPdfStatus");
            Assert.Equal(strings.SelectLocalPdf, pick.Content);
            Assert.Equal(6, window.GetLogicalDescendants().OfType<Button>().Count());
            Assert.Equal(strings.InputFile, AutomationProperties.GetName(inputDraft));
            Assert.Equal(strings.OutputFile, AutomationProperties.GetName(outputDraft));
            Assert.False(reset.IsEffectivelyEnabled);
            Assert.Empty(view.InputFile);
            Assert.Empty(view.OutputFile);
            Assert.StartsWith(strings.ProposedOutput, output.Text);

            await SelectFolderAsync(directory.FullName);
            Assert.Equal(Path.TrimEndingDirectorySeparator(directory.FullName) + Path.DirectorySeparatorChar,
                outputDraft.Text);
            Assert.Equal(strings.EnterOutputFilename, outputStatus.Text);
            Assert.Empty(view.OutputFile);
            Press(outputDraft, Key.Escape);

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

            var relative = Path.GetRelativePath(Environment.CurrentDirectory, encrypted);
            inputDraft.Text = relative;
            AssertResult(unlocked, unlockedSuggestion, false);
            Press(inputDraft, Key.Escape);
            Assert.Equal(unlocked, inputDraft.Text);
            inputDraft.Text = relative;
            outputDraft.Text = "uncommitted draft.pdf";
            Press(inputDraft, Key.Enter);
            await HostLifecycleTests.WaitForIdleAsync(view, token);
            Assert.Equal(encrypted, view.InputFile);
            Assert.Equal(relative, inputDraft.Text);
            Assert.Equal(encryptedSuggestion, view.OutputFile);
            Assert.Equal("uncommitted draft.pdf", outputDraft.Text);
            Press(outputDraft, Key.Escape);
            Assert.Equal(encryptedSuggestion, outputDraft.Text);

            outputDraft.Text = "retained draft.pdf";
            folderSelection = new(TaskCreationOptions.RunContinuationsAsynchronously);
            Click(pickFolder);
            Assert.True(view.IsBusy);
            Assert.False(inputDraft.IsEffectivelyEnabled);
            Assert.False(outputDraft.IsEffectivelyEnabled);
            Click(pickFolder);
            Click(pick);
            Click(applyInput);
            Click(settings);
            window.Close();
            Assert.True(window.IsVisible);
            Assert.Empty(window.OwnedWindows);
            Assert.Equal(2, folderCalls);
            Assert.Equal(9, calls);
            folderSelection.SetCanceled();
            await HostLifecycleTests.WaitForIdleAsync(view, token);
            Assert.Equal(encryptedSuggestion, view.OutputFile);
            await SelectFolderAsync(null);
            Assert.Equal(encryptedSuggestion, view.OutputFile);
            Assert.Equal("retained draft.pdf", outputDraft.Text);
            await SelectFolderAsync("https://example.invalid/folder/");
            Assert.Equal(strings.OutputPathRejected, outputStatus.Text);
            Assert.Equal(encryptedSuggestion, view.OutputFile);

            outputDraft.Text = Path.GetFileName(custom);
            await SelectFolderAsync(destinationFolder.FullName);
            Assert.Equal(custom, outputDraft.Text);
            Assert.Equal(custom, view.OutputFile);
            Assert.Empty(outputStatus.Text!);
            outputDraft.Text = Path.GetRelativePath(Environment.CurrentDirectory, damaged);
            Press(outputDraft, Key.Enter);
            await HostLifecycleTests.WaitForIdleAsync(view, token);
            Assert.Equal(damaged, view.OutputFile);
            outputDraft.Text = "file://remote.example/target.pdf";
            Click(applyOutput);
            await HostLifecycleTests.WaitForIdleAsync(view, token);
            Assert.Equal(strings.OutputPathRejected, outputStatus.Text);
            Assert.Equal(damaged, view.OutputFile);
            Press(outputDraft, Key.Escape);
            Assert.Equal(damaged, outputDraft.Text);

            await ApplyInputAsync(unlocked);
            AssertResult(unlocked, damaged, false);
            await ApplyInputAsync("https://example.invalid/input.pdf");
            Assert.Empty(view.InputFile);
            Assert.Equal(strings.LocalPdfSelectionRejected, status.Text);
            Assert.Equal($"{strings.InspectionLockState}:", mode.Text);
            Assert.False(reset.IsEffectivelyEnabled);
            Assert.Equal(damaged, view.OutputFile);
            await ApplyInputAsync("");
            Assert.Equal(strings.LocalPdfSelectionRejected, status.Text);
            await ApplyInputAsync("bad\0name.pdf");
            Assert.Equal(strings.LocalPdfSelectionRejected, status.Text);
            await ApplyInputAsync(missing);
            Assert.Equal(strings.FileNotExist, status.Text);
            Assert.Equal(damaged, view.OutputFile);
            await ApplyInputAsync(unlocked);
            Click(reset);
            AssertResult(unlocked, unlockedSuggestion, false);
            outputDraft.Text = encrypted;
            Click(applyOutput);
            await HostLifecycleTests.WaitForIdleAsync(view, token);
            await ApplyInputAsync(encrypted);
            AssertResult(encrypted, encryptedSuggestion, true);
            await ApplyInputAsync(encrypted);
            AssertResult(encrypted, encryptedSuggestion, true);
            Assert.Equal(9, calls);

            if (OperatingSystem.IsWindows())
            {
                using var held = File.Open(unlocked, FileMode.Open, FileAccess.Read, FileShare.None);
                inputDraft.Text = unlocked;
                Click(applyInput);
                while (!window.OwnedWindows.Any() && view.IsBusy)
                    await Task.Delay(10, token);
                Assert.Equal(strings.FileNotPdfOrDamaged, status.Text);
                Assert.Equal($"{strings.InspectionLockState}:", mode.Text);
                Assert.Single(window.OwnedWindows).Close();
                await HostLifecycleTests.WaitForIdleAsync(view, token);
                Assert.Empty(view.OutputFile);
            }
            window.Close();
            Assert.False(window.IsVisible);
            Assert.False(File.Exists(unlockedSuggestion));
            Assert.Equal(originalFiles, Directory.GetFiles(directory.FullName, "*", SearchOption.AllDirectories).Order());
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

            async Task SelectFolderAsync(string? path)
            {
                folderSelection = new(TaskCreationOptions.RunContinuationsAsynchronously);
                Click(pickFolder);
                Assert.True(view.IsBusy);
                folderSelection.SetResult(path);
                await HostLifecycleTests.WaitForIdleAsync(view, token);
                Assert.True(pickFolder.IsEffectivelyEnabled);
            }

            async Task ApplyInputAsync(string path)
            {
                inputDraft.Text = path;
                Click(applyInput);
                await HostLifecycleTests.WaitForIdleAsync(view, token);
            }

            void AssertResult(string input, string suggestion, bool locked)
            {
                Assert.Equal(input, view.InputFile);
                Assert.Equal(suggestion, view.OutputFile);
                Assert.Equal(locked, view.IsInputLocked);
                Assert.Equal($"{strings.InputFile}: {input}", selected.Text);
                Assert.Equal($"{strings.InspectionLockState}: {(locked ? strings.Locked : strings.Unlocked)}", mode.Text);
                Assert.Equal($"{strings.ProposedOutput}: {suggestion}", output.Text);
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

    private static void Press(TextBox field, Key key) =>
        field.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key });
}
