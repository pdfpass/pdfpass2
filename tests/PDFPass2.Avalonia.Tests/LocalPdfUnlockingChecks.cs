using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using iText.IO.Font.Constants;
using iText.Kernel.Font;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas;
using iText.Kernel.Pdf.Canvas.Parser;
using PDFPass2.Infrastructure;
using PDFPass2.Localization;
using PDFPass2.Pdf;
using PDFPass2.Preferences;
using Xunit;

namespace PDFPass2.Avalonia.Tests;

internal static class LocalPdfUnlockingChecks
{
    private const string DefaultOwner = "synthetic default";
    private const string OwnerPassword = "synthetic unlocking owner";
    private const string ReaderPassword = "synthetic restricted reader";
    private const string WrongPassword = "synthetic wrong password";
    private const string PageText = "Synthetic unlocking fixture page ";
    private static readonly byte[] Sentinel = "unapproved destination"u8.ToArray();
    private static readonly byte[][] Passwords =
    [
        System.Text.Encoding.UTF8.GetBytes(OwnerPassword),
        System.Text.Encoding.UTF8.GetBytes(ReaderPassword),
        System.Text.Encoding.UTF8.GetBytes(WrongPassword)
    ];

    internal static async Task RunAsync(CancellationToken token)
    {
        var directory = Directory.CreateTempSubdirectory();
        var source = Path.Combine(directory.FullName, "source.pdf");
        var ownerOnly = Path.Combine(directory.FullName, "owner-only.pdf");
        var plain = Path.Combine(directory.FullName, "plain.pdf");
        var settingsPath = Path.Combine(directory.FullName, "settings.json");
        var unlocked = Path.Combine(directory.FullName, "source-unlocked.pdf");
        var ownerOnlyUnlocked = Path.Combine(directory.FullName, "owner-only-unlocked.pdf");
        var store = new JsonSettingsStore(settingsPath);
        store.Write("language", "en");
        store.Write("password_confirm", true);
        store.Write("confirmation_dialog_after", true);
        store.Write("always_default_owner_password", true);
        store.Write("run_after", true);
        store.Write("open_after", true);
        store.Write("show_folder_after", true);
        store.Write("close_after", true);
        var preferences = File.ReadAllBytes(settingsPath);
        var secret = new FixtureSecretStore();
        var window = new MainWindow(new DevelopmentPreferences(store, secret), DevelopmentPdfMode.Lock,
            () => Task.FromResult<string?>(source), () => Task.FromResult<string?>(directory.FullName));
        var view = (MainViewModel)window.DataContext!;
        var strings = new LocalizationService("en").Strings;
        WriteLocked(source, ReaderPassword, 3);
        WriteLocked(ownerOnly, null, 1);
        WritePlain(plain);
        var originalSource = File.ReadAllBytes(source);
        string? createOnUnlock = null;
        var statuses = new List<string>();
        var completedOutputs = new List<string>();
        view.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName != nameof(MainViewModel.Status))
                return;
            if (view.Status == strings.StatusUnlocking && createOnUnlock is { } late)
            {
                // Validation has passed; the destination appears before the write starts.
                createOnUnlock = null;
                File.WriteAllBytes(late, Sentinel);
            }
            else if (view.Status == strings.StatusCompleted)
            {
                CheckUnlocked(view.OutputFile, view.InputFile == source ? 3 : 1);
                completedOutputs.Add(view.OutputFile);
            }
            statuses.Add(view.Status);
        };
        window.Show();
        try
        {
            await Idle();
            var applyInput = Find<Button>("ApplyInputPath");
            var applyOutput = Find<Button>("ApplyOutputPath");
            var inputEdit = Find<TextBox>("LocalPdfInputPath");
            var outputEdit = Find<TextBox>("LocalPdfOutputPath");
            var lockButton = Find<Button>("LockLocalPdf");
            var unlockButton = Find<Button>("UnlockLocalPdf");
            var password = Find<TextBox>("ReadingPassword");
            var owner = Find<TextBox>("OperationOwnerPassword");
            var generate = Find<Button>("ReadingPasswordAction");
            var settings = Find<Button>("DevelopmentSettings");
            var mode = Find<TextBlock>("LocalPdfLockState");
            var hint = Find<TextBlock>("LocalPdfUnlockHint");
            Assert.Equal(strings.DevelopmentUnlockHint, hint.Text);
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Button>(),
                button => Equals(button.Content, strings.Recover));
            AssertActions(locked: false, enabled: false);

            // Only a committed, successfully inspected locked source enables standard unlocking.
            Click(Find<Button>("SelectLocalPdf"));
            await Idle();
            Assert.Equal(source, view.InputFile);
            Assert.Equal(unlocked, view.OutputFile);
            AssertActions(locked: true, enabled: true);
            inputEdit.Text = source + ".draft";
            await YieldUi();
            AssertActions(locked: true, enabled: false);
            Click(unlockButton);
            Assert.False(view.IsBusy);
            inputEdit.Text = source;
            await YieldUi();
            AssertActions(locked: true, enabled: true);

            // The supplied password is masked by default and revealed only on request.
            Assert.Equal('*', password.PasswordChar);
            Assert.False(password.RevealPassword);
            Click(Find<Button>("ReadingPasswordReveal"));
            Assert.True(password.RevealPassword);
            Click(Find<Button>("ReadingPasswordReveal"));
            Assert.False(password.RevealPassword);

            // Empty, incorrect and restricted passwords never publish an output.
            await EnterAsync("");
            Click(unlockButton);
            ClickDialog(await Dialog(strings.ErrorTitle, strings.NoPasswordEntered), strings.DialogOk);
            await Idle();
            AssertNoOutput();
            await EnterAsync(WrongPassword);
            Click(unlockButton);
            ClickDialog(await Dialog(strings.ErrorTitle, strings.IncorrectPassword), strings.DialogOk);
            await Idle();
            AssertNoOutput();
            await EnterAsync(ReaderPassword);
            Click(unlockButton);
            ClickDialog(await Dialog(strings.Information, strings.OwnerPasswordRequired), strings.DialogOk);
            Assert.Equal(strings.OwnerPasswordRequiredStatus, view.Status);
            await Idle();
            AssertNoOutput();
            Assert.Equal(originalSource, File.ReadAllBytes(source));

            // The full-permission password publishes an unencrypted copy and nothing else.
            await EnterAsync(OwnerPassword);
            Click(Find<Button>("ReadingPasswordReveal"));
            Click(unlockButton);
            Assert.False(password.RevealPassword);
            await Idle();
            Assert.Equal(strings.StatusCompleted, view.Status);
            AssertIdleOpenWindow();
            CheckUnlocked(unlocked, 3);
            Assert.Equal(originalSource, File.ReadAllBytes(source));
            Assert.Equal(DefaultOwner, view.OwnerPassword);
            AssertActions(locked: true, enabled: true);

            // Replacing an existing destination needs affirmative approval while the window stays busy.
            File.WriteAllBytes(unlocked, Sentinel);
            Click(unlockButton);
            var overwrite = await Dialog(strings.Warning, strings.ConfirmOverwriteFile);
            Assert.True(view.IsBusy);
            Assert.All(new Control[] { inputEdit, outputEdit, password, settings, unlockButton },
                control => Assert.False(control.IsEffectivelyEnabled));
            Click(unlockButton);
            Click(settings);
            window.Close();
            Assert.True(window.IsVisible);
            Assert.Same(overwrite, Assert.Single(window.OwnedWindows));
            ClickDialog(overwrite, strings.DialogCancel);
            await Idle();
            Assert.Equal(Sentinel, File.ReadAllBytes(unlocked));
            Assert.Single(completedOutputs);
            Click(unlockButton);
            ClickDialog(await Dialog(strings.Warning, strings.ConfirmOverwriteFile), strings.DialogReplace);
            await Idle();
            CheckUnlocked(unlocked, 3);
            AssertIdleOpenWindow();

            // The destination may not be the source, even through an equivalent path.
            await CommitOutput(Path.Combine(directory.FullName, ".", "source.pdf"));
            Click(unlockButton);
            ClickDialog(await Dialog(strings.ErrorTitle, strings.SourceAndDestinationSame), strings.DialogOk);
            await Idle();
            Assert.Equal(originalSource, File.ReadAllBytes(source));

            if (!OperatingSystem.IsWindows())
            {
                // The same directory entry through a symlinked parent must not even prompt for overwrite.
                var alias = Path.Combine(directory.FullName, "alias");
                Directory.CreateSymbolicLink(alias, directory.FullName);
                try
                {
                    await CommitOutput(Path.Combine(alias, "source.pdf"));
                    Click(unlockButton);
                    ClickDialog(await Dialog(strings.ErrorTitle, strings.SourceAndDestinationSame), strings.DialogOk);
                    await Idle();
                    Assert.Equal(originalSource, File.ReadAllBytes(source));
                }
                finally
                {
                    Directory.Delete(alias);
                }
                Assert.Empty(Staging());
            }

            // A destination that appears after the absent-file check is never replaced.
            var late = Path.Combine(directory.FullName, "late.pdf");
            await CommitOutput(late);
            createOnUnlock = late;
            Click(unlockButton);
            ClickDialog(await Dialog(strings.ErrorTitle), strings.DialogOk);
            await Idle();
            Assert.Equal(Sentinel, File.ReadAllBytes(late));
            Assert.Empty(Staging());

            // A failed write leaves no output or staging behind.
            var missing = Path.Combine(directory.FullName, "missing", "output.pdf");
            await CommitOutput(missing);
            Click(unlockButton);
            ClickDialog(await Dialog(strings.ErrorTitle), strings.DialogOk);
            await Idle();
            Assert.False(Directory.Exists(Path.GetDirectoryName(missing)));
            Assert.Empty(Staging());
            Assert.Equal(2, completedOutputs.Count);

            // A source replaced after inspection is refused before any dialog or write.
            await CommitOutput(Path.Combine(directory.FullName, "stale.pdf"));
            WriteLocked(source, ReaderPassword, 2);
            var replaced = File.ReadAllBytes(source);
            Click(unlockButton);
            ClickDialog(await Dialog(strings.ErrorTitle, strings.UnlockSourceChanged), strings.DialogOk);
            await Idle();
            Assert.False(File.Exists(Path.Combine(directory.FullName, "stale.pdf")));
            Assert.Equal(replaced, File.ReadAllBytes(source));
            AssertActions(locked: true, enabled: false);
            Assert.Equal($"{strings.InspectionLockState}:", mode.Text);

            // A source replaced while the overwrite prompt is open is refused before staging.
            Click(applyInput);
            await Idle();
            AssertActions(locked: true, enabled: true);
            var existing = Path.Combine(directory.FullName, "existing.pdf");
            File.WriteAllBytes(existing, Sentinel);
            await CommitOutput(existing);
            await EnterAsync(OwnerPassword);
            Click(unlockButton);
            overwrite = await Dialog(strings.Warning, strings.ConfirmOverwriteFile);
            var replacement = Path.Combine(directory.FullName, "replacement.pdf");
            WriteLocked(replacement, ReaderPassword, 1, ownerPassword: "synthetic replacement owner");
            File.Move(replacement, source, overwrite: true);
            replaced = File.ReadAllBytes(source);
            ClickDialog(overwrite, strings.DialogReplace);
            ClickDialog(await Dialog(strings.ErrorTitle, strings.UnlockSourceChanged), strings.DialogOk);
            await Idle();
            Assert.Equal(Sentinel, File.ReadAllBytes(existing));
            Assert.Equal(replaced, File.ReadAllBytes(source));
            AssertActions(locked: true, enabled: false);
            Assert.Equal(2, completedOutputs.Count);
            Assert.Empty(Staging());

            // Switching to a source protected only by an owner password keeps the same command.
            Click(applyInput);
            await Idle();
            await SelectAsync(ownerOnly);
            AssertActions(locked: true, enabled: true);
            Click(Find<Button>("UseSuggestedOutput"));
            Assert.Equal(ownerOnlyUnlocked, view.OutputFile);
            await EnterAsync(WrongPassword);
            Click(unlockButton);
            ClickDialog(await Dialog(strings.ErrorTitle, strings.IncorrectPassword), strings.DialogOk);
            await Idle();
            Assert.False(File.Exists(ownerOnlyUnlocked));
            await EnterAsync(OwnerPassword);
            Click(unlockButton);
            await Idle();
            CheckUnlocked(ownerOnlyUnlocked, 1);
            AssertIdleOpenWindow();

            // An unlocked source offers locking instead; a missing source offers neither action.
            await SelectAsync(plain);
            AssertActions(locked: false, enabled: true);
            Click(unlockButton);
            Assert.False(view.IsBusy);
            await SelectAsync(Path.Combine(directory.FullName, "missing.pdf"));
            Assert.Equal(strings.FileNotExist, view.Status);
            AssertActions(locked: false, enabled: false);

            // Other sources and shell actions stay refused even for an inspected locked source.
            var adapters = new DevelopmentAdapters(new DesktopPdfOperations(new PdfUtils(new PdfFileSystem())),
                allowLock: true);
            Assert.True(adapters.IsLocked(ownerOnly));
            Assert.True(adapters.IsPasswordWithFullPermissions(ownerOnly, OwnerPassword));
            Assert.Throws<PdfSourceChangedException>(() =>
                adapters.Unlock(source, late, OwnerPassword, recovery: true, overwrite: true));
            Assert.Throws<PdfSourceChangedException>(() =>
                adapters.Unlock(source, late, OwnerPassword, recovery: false, overwrite: false));
            Assert.Throws<PdfSourceChangedException>(() =>
                adapters.Lock(ownerOnly, late, "", DefaultOwner, default, "", 0, false));
            Assert.Throws<NotSupportedException>(() => adapters.OpenFile(late));
            Assert.Throws<NotSupportedException>(() => adapters.RevealFile(late));
            Assert.Throws<NotSupportedException>(() => adapters.RunCommand("not-run", ""));
            Assert.Equal(Sentinel, File.ReadAllBytes(late));

            // Completion is reported only after publication.
            Assert.Equal([unlocked, unlocked, ownerOnlyUnlocked], completedOutputs);

            // Nothing was persisted, leaked or left behind.
            Assert.Equal(preferences, File.ReadAllBytes(settingsPath));
            Assert.Equal(0, secret.Writes);
            Assert.Equal(DefaultOwner, view.OwnerPassword);
            Assert.DoesNotContain(statuses, status => Passwords.Any(bytes =>
                Contains(System.Text.Encoding.UTF8.GetBytes(status), bytes)));
            // Only the fixtures, the intended outputs and the isolated settings profile remain.
            var files = Directory.GetFiles(directory.FullName).Select(file => Path.GetFileName(file)!)
                .Order(StringComparer.Ordinal).ToArray();
            Assert.Equal(
                new[] { "existing.pdf", "late.pdf", "owner-only-unlocked.pdf", "owner-only.pdf", "plain.pdf",
                    "source-unlocked.pdf", "source.pdf" },
                files.Where(name => name.EndsWith(".pdf", StringComparison.Ordinal)));
            Assert.Equal(["settings.json", "settings.json.lock"],
                files.Where(name => !name.EndsWith(".pdf", StringComparison.Ordinal)));
            foreach (var file in Directory.GetFiles(directory.FullName))
                Assert.DoesNotContain(Passwords, bytes => Contains(File.ReadAllBytes(file), bytes));
            Assert.Equal(replaced, File.ReadAllBytes(source));
            window.Close();
            Assert.False(window.IsVisible);

            Task Idle() => HostLifecycleTests.WaitForIdleAsync(view, token);
            async Task YieldUi() => await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            T Find<T>(string id) where T : Control => Assert.Single(window.GetLogicalDescendants().OfType<T>(),
                element => AutomationProperties.GetAutomationId(element) == id);
            string[] Staging() => Directory.GetFiles(directory.FullName, ".pdfpass-*.tmp", SearchOption.AllDirectories);

            async Task EnterAsync(string value)
            {
                password.Text = value;
                await YieldUi();
                Assert.Equal(value, view.UserPassword);
            }

            async Task SelectAsync(string path)
            {
                inputEdit.Text = path;
                Click(applyInput);
                await Idle();
            }

            async Task CommitOutput(string output)
            {
                outputEdit.Text = output;
                Click(applyOutput);
                await Idle();
            }

            void AssertActions(bool locked, bool enabled)
            {
                Assert.Equal(locked, view.IsInputLocked);
                Assert.Equal(!locked, lockButton.IsEffectivelyVisible);
                Assert.Equal(locked, unlockButton.IsEffectivelyVisible);
                Assert.Equal(locked, hint.IsEffectivelyVisible);
                Assert.Equal(!locked, generate.IsEffectivelyVisible);
                Assert.Equal(!locked, owner.IsEffectivelyVisible);
                Assert.Equal(!locked && enabled, lockButton.IsEffectivelyEnabled);
                Assert.Equal(locked && enabled, unlockButton.IsEffectivelyEnabled);
            }

            void AssertNoOutput()
            {
                Assert.False(File.Exists(unlocked));
                Assert.Empty(Staging());
            }

            void AssertIdleOpenWindow()
            {
                Assert.True(window.IsVisible);
                Assert.False(view.IsBusy);
                Assert.Empty(window.OwnedWindows);
                Assert.True(unlockButton.IsEffectivelyEnabled);
            }

            async Task<Window> Dialog(string title, string? message = null)
            {
                while (view.IsBusy && window.OwnedWindows.Count == 0)
                    await Task.Delay(10, token);
                var dialog = Assert.Single(window.OwnedWindows);
                Assert.Equal(title, dialog.Title);
                if (message is not null)
                    Assert.Contains(dialog.GetLogicalDescendants().OfType<TextBlock>(), block => block.Text == message);
                return dialog;
            }
        }
        finally
        {
            foreach (var pending in window.OwnedWindows.ToArray())
                pending.Close();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await HostLifecycleTests.WaitForIdleAsync(view, timeout.Token);
            window.Close();
            directory.Delete(recursive: true);
        }
    }

    internal static async Task RunRecoveryAsync(CancellationToken token)
    {
        var directory = Directory.CreateTempSubdirectory();
        var source = Path.Combine(directory.FullName, "protected.pdf");
        var noOpenPassword = Path.Combine(directory.FullName, "owner-only.pdf");
        var destination = Path.Combine(directory.FullName, "protected-unlocked.pdf");
        var settings = new JsonSettingsStore(Path.Combine(directory.FullName, "settings.json"));
        settings.Write("language", "en");
        foreach (var preference in new[] { "run_after", "open_after", "show_folder_after", "close_after", "always_default_owner_password" })
            settings.Write(preference, true);
        var settingsPath = Path.Combine(directory.FullName, "settings.json");
        var preferences = File.ReadAllBytes(settingsPath);
        var secret = new FixtureSecretStore();
        WriteLocked(source, ReaderPassword, 2);
        WriteLocked(noOpenPassword, null, 1);
        var original = File.ReadAllBytes(source);
        var originalOwnerOnly = File.ReadAllBytes(noOpenPassword);
        var window = new MainWindow(new DevelopmentPreferences(settings, secret), DevelopmentPdfMode.Lock);
        var view = (MainViewModel)window.DataContext!;
        var strings = new LocalizationService("en").Strings;
        var statuses = new List<string>();
        view.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName == nameof(MainViewModel.Status))
                statuses.Add(view.Status);
        };
        window.Show();
        try
        {
            await Idle();
            var standard = Find<RadioButton>("StandardUnlockMode");
            var recovery = Find<RadioButton>("RecoveryUnlockMode");
            var action = Find<Button>("UnlockLocalPdf");
            var password = Find<TextBox>("ReadingPassword");
            Assert.False(recovery.IsEffectivelyVisible);
            await Apply("LocalPdfInputPath", "ApplyInputPath", source);
            Assert.True(standard.IsChecked);
            Assert.Equal(strings.Unlock, action.Content);
            await Enter(ReaderPassword);
            Click(action);
            await Dismiss(strings.Information, strings.OwnerPasswordRequired);
            Assert.True(standard.IsChecked);
            Assert.False(File.Exists(destination));
            Assert.DoesNotContain(strings.StatusRecovering, statuses);

            recovery.IsChecked = true;
            Assert.False(standard.IsChecked);
            Assert.Equal(strings.Recover, action.Content);
            Assert.Contains(strings.DevelopmentRecoveryHint, Find<TextBlock>("LocalPdfUnlockHint").Text);
            Assert.Empty(view.UserPassword);
            Assert.False(File.Exists(destination));
            Assert.DoesNotContain(strings.StatusRecovering, statuses);
            foreach (var rejected in new[] { "", WrongPassword })
            {
                await Enter(rejected);
                Click(action);
                await Dismiss(strings.ErrorTitle, strings.IncorrectPassword);
                Assert.False(File.Exists(destination));
            }

            File.WriteAllBytes(destination, Sentinel);
            await Enter(ReaderPassword);
            Click(action);
            var overwrite = await Dialog(strings.Warning, strings.ConfirmOverwriteFile);
            var settingsButton = Find<Button>("DevelopmentSettings");
            Assert.All(new Control[] { standard, recovery, action, password, settingsButton,
                Find<TextBox>("LocalPdfInputPath"), Find<TextBox>("LocalPdfOutputPath") },
                control => Assert.False(control.IsEffectivelyEnabled));
            Click(action);
            Click(settingsButton);
            window.Close();
            Assert.True(window.IsVisible);
            Assert.Same(overwrite, Assert.Single(window.OwnedWindows));
            ClickDialog(overwrite, strings.DialogCancel);
            await Idle();
            Assert.Equal(Sentinel, File.ReadAllBytes(destination));
            Assert.True(recovery.IsChecked);
            Assert.DoesNotContain(strings.StatusRecovering, statuses);
            Click(action);
            await Dismiss(strings.Warning, strings.ConfirmOverwriteFile, strings.DialogReplace);
            Assert.Equal(strings.StatusCompleted, view.Status);
            Assert.Contains(strings.StatusRecovering, statuses);
            CheckUnlocked(destination, 2);
            Assert.True(window.IsVisible);
            Assert.Equal(original, File.ReadAllBytes(source));

            await Apply("LocalPdfOutputPath", "ApplyOutputPath", Path.Combine(directory.FullName, ".", "protected.pdf"));
            Click(action);
            await Dismiss(strings.ErrorTitle, strings.SourceAndDestinationSame);
            Assert.Equal(original, File.ReadAllBytes(source));

            // Source replacement after the overwrite decision is pending invalidates the inspected source.
            await Apply("LocalPdfOutputPath", "ApplyOutputPath", destination);
            var published = File.ReadAllBytes(destination);
            Click(action);
            overwrite = await Dialog(strings.Warning, strings.ConfirmOverwriteFile);
            File.Copy(noOpenPassword, source, overwrite: true);
            ClickDialog(overwrite, strings.DialogReplace);
            await Dismiss(strings.ErrorTitle, strings.UnlockSourceChanged);
            Assert.Equal(published, File.ReadAllBytes(destination));
            Assert.Equal(originalOwnerOnly, File.ReadAllBytes(source));
            Assert.False(recovery.IsEffectivelyVisible);
            Assert.False(action.IsEffectivelyEnabled);

            await Apply("LocalPdfInputPath", "ApplyInputPath", noOpenPassword);
            Assert.True(standard.IsChecked);
            Click(Find<Button>("UseSuggestedOutput"));
            recovery.IsChecked = true;
            Assert.Empty(view.UserPassword);
            Click(action);
            await Idle();
            Assert.Equal(strings.StatusCompleted, view.Status);
            CheckUnlocked(Path.Combine(directory.FullName, "owner-only-unlocked.pdf"), 1);
            Assert.Equal(originalOwnerOnly, File.ReadAllBytes(noOpenPassword));
            Assert.Equal(preferences, File.ReadAllBytes(settingsPath));
            Assert.Equal(0, secret.Writes);
            Assert.Empty(Directory.GetFiles(directory.FullName, ".pdfpass-*.tmp"));
            Assert.DoesNotContain(statuses, status => status.Contains(ReaderPassword, StringComparison.Ordinal)
                || status.Contains(WrongPassword, StringComparison.Ordinal));
            window.Close();
            Assert.False(window.IsVisible);

            Task Idle() => HostLifecycleTests.WaitForIdleAsync(view, token);
            T Find<T>(string id) where T : Control => Assert.Single(window.GetLogicalDescendants().OfType<T>(),
                element => AutomationProperties.GetAutomationId(element) == id);

            async Task Enter(string value)
            {
                password.Text = value;
                await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
                Assert.Equal(value, view.UserPassword);
            }

            async Task Apply(string field, string button, string path)
            {
                Find<TextBox>(field).Text = path;
                Click(Find<Button>(button));
                await Idle();
            }

            async Task<Window> Dialog(string title, string message)
            {
                while (view.IsBusy && window.OwnedWindows.Count == 0)
                    await Task.Delay(10, token);
                var dialog = Assert.Single(window.OwnedWindows);
                Assert.Equal(title, dialog.Title);
                Assert.Contains(dialog.GetLogicalDescendants().OfType<TextBlock>(), block => block.Text == message);
                return dialog;
            }

            async Task Dismiss(string title, string message, string? button = null)
            {
                ClickDialog(await Dialog(title, message), button ?? strings.DialogOk);
                await Idle();
            }
        }
        finally
        {
            foreach (var pending in window.OwnedWindows.ToArray())
                pending.Close();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await HostLifecycleTests.WaitForIdleAsync(view, timeout.Token);
            window.Close();
            directory.Delete(recursive: true);
        }
    }

    private static bool Contains(byte[] haystack, byte[] needle) => haystack.AsSpan().IndexOf(needle) >= 0;

    private static void WriteLocked(string path, string? userPassword, int pages, string ownerPassword = OwnerPassword)
    {
        var properties = PdfUtils.CreateLockWriterProperties(userPassword, ownerPassword,
            EncryptionConstants.ALLOW_PRINTING, EncryptionConstants.ENCRYPTION_AES_128);
        using var document = new PdfDocument(new PdfWriter(path, properties));
        for (var i = 1; i <= pages; i++)
            WritePage(document, i);
    }

    private static void WritePlain(string path)
    {
        using var document = new PdfDocument(new PdfWriter(path));
        WritePage(document, 1);
    }

    private static void WritePage(PdfDocument document, int number)
    {
        var canvas = new PdfCanvas(document.AddNewPage());
        canvas.BeginText().SetFontAndSize(PdfFontFactory.CreateFont(StandardFonts.HELVETICA), 12).MoveText(50, 100)
            .ShowText(PageText + number).EndText();
        canvas.Release();
    }

    private static void CheckUnlocked(string path, int pages)
    {
        using var reader = new PdfReader(path);
        using var document = new PdfDocument(reader);
        Assert.False(reader.IsEncrypted());
        Assert.Equal(pages, document.GetNumberOfPages());
        for (var i = 1; i <= pages; i++)
            Assert.Equal(PageText + i, PdfTextExtractor.GetTextFromPage(document.GetPage(i)));
    }

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static void ClickDialog(Window dialog, string label) => Click(Assert.Single(dialog.GetLogicalDescendants()
        .OfType<Button>(), button => Equals(button.Content, label.Replace('&', '_'))));

    private sealed class FixtureSecretStore : ISecretStore
    {
        internal int Writes { get; private set; }
        public string ReadOwnerPassword() => DefaultOwner;
        public string UpdateOwnerPassword(Func<string?, string> update)
        {
            Writes++;
            return update(DefaultOwner);
        }
    }
}
