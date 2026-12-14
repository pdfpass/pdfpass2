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
using PDFPass2.Localization;
using PDFPass2.Preferences;
using Xunit;

namespace PDFPass2.Avalonia.Tests;

internal static class LocalPdfLockingChecks
{
    private const string DefaultOwner = "synthetic default";
    private const string OperationOwner = "synthetic owner";
    private const string ReaderPassword = "synthetic reader";

    internal static async Task RunAsync(CancellationToken token)
    {
        var directory = Directory.CreateTempSubdirectory();
        var input = Path.Combine(directory.FullName, "source.pdf");
        var destination = Path.Combine(directory.FullName, "result.pdf");
        var path = Path.Combine(directory.FullName, "settings.json");
        var store = new JsonSettingsStore(path);
        store.Write("language", "en");
        store.Write("encryption_type", (int)LockAlgorithm.AES_128);
        store.Write("encrypt_metadata", false);
        store.Write("allow_copying", true);
        store.Write("password_confirm", true);
        store.Write("confirmation_dialog_after", true);
        store.Write("always_default_owner_password", true);
        store.Write("run_after", true);
        store.Write("open_after", true);
        store.Write("show_folder_after", true);
        store.Write("close_after", true);
        var preferences = File.ReadAllBytes(path);
        var secret = new FixtureSecretStore();
        var profile = new DevelopmentPreferences(store, secret);
        var window = new MainWindow(profile, DevelopmentPdfMode.Lock, () => Task.FromResult<string?>(input),
            () => Task.FromResult<string?>(directory.FullName));
        var view = (MainViewModel)window.DataContext!;
        var strings = new LocalizationService("en").Strings;
        WriteSource(input);
        var original = File.ReadAllBytes(input);
        window.Show();
        try
        {
            await Idle();
            var pick = Find<Button>("SelectLocalPdf");
            var applyInput = Find<Button>("ApplyInputPath");
            var applyOutput = Find<Button>("ApplyOutputPath");
            var inputEdit = Find<TextBox>("LocalPdfInputPath");
            var outputEdit = Find<TextBox>("LocalPdfOutputPath");
            var lockButton = Find<Button>("LockLocalPdf");
            var reader = Find<TextBox>("ReadingPassword");
            var owner = Find<TextBox>("OperationOwnerPassword");
            var settings = Find<Button>("DevelopmentSettings");
            Assert.False(lockButton.IsEffectivelyEnabled);
            Assert.True(reader.PasswordChar != '\0' && owner.PasswordChar != '\0');
            Assert.False(reader.RevealPassword || owner.RevealPassword);
            Assert.Equal(DefaultOwner, owner.Text);
            Click(Find<Button>("ReadingPasswordAction"));
            Assert.InRange(view.UserPassword.Length, 12, 24);
            Click(Find<Button>("ReadingPasswordReveal"));
            Assert.True(reader.RevealPassword);
            Click(Find<Button>("ReadingPasswordReveal"));
            Assert.False(reader.RevealPassword);
            owner.Text = OperationOwner;
            Click(Find<Button>("OperationOwnerPasswordAction"));
            Assert.Equal(DefaultOwner, owner.Text);

            Click(pick);
            await Idle();
            Assert.True(lockButton.IsEffectivelyEnabled);
            inputEdit.Text = input + ".draft";
            await YieldUi();
            Assert.False(lockButton.IsEffectivelyEnabled);
            Click(lockButton);
            Assert.False(view.IsBusy);
            inputEdit.Text = input;
            outputEdit.Text = destination;
            await YieldUi();
            Assert.False(lockButton.IsEffectivelyEnabled);
            Click(lockButton);
            Assert.False(view.IsBusy);
            Click(applyOutput);
            await Idle();
            Assert.True(lockButton.IsEffectivelyEnabled);

            reader.Text = "";
            owner.Text = "";
            Click(lockButton);
            ClickDialog(await Dialog(strings.ErrorTitle, strings.NoPasswordEntered), strings.DialogOk);
            await Idle();
            Assert.False(File.Exists(destination));

            owner.Text = OperationOwner;
            Click(lockButton);
            ClickDialog(await Dialog(strings.Warning, strings.NoReadingPasswordWarning), strings.DialogNo);
            await Idle();
            Assert.False(File.Exists(destination));
            reader.Text = OperationOwner;
            Click(lockButton);
            ClickDialog(await Dialog(strings.Warning, strings.MatchingPasswordsWarning), strings.DialogNo);
            await Idle();
            Assert.False(File.Exists(destination));

            reader.Text = ReaderPassword;
            Click(lockButton);
            var prompt = await Dialog(strings.ConfirmReadingPasswordTitle);
            Assert.True(view.IsBusy);
            Assert.All(new Control[] { inputEdit, outputEdit, reader, owner, settings, lockButton },
                c => Assert.False(c.IsEffectivelyEnabled));
            Click(lockButton);
            Click(settings);
            Assert.Same(prompt, Assert.Single(window.OwnedWindows));
            window.Close();
            Assert.True(window.IsVisible);
            ClickDialog(prompt, strings.Cancel);
            await Idle();
            Assert.False(File.Exists(destination));

            Click(lockButton);
            await Confirm(strings.ConfirmReadingPasswordTitle, "different fixture");
            ClickDialog(await Dialog(strings.ErrorTitle, strings.PasswordsMismatch), strings.DialogOk);
            await Idle();
            Assert.False(File.Exists(destination));

            var sentinel = "unchanged destination"u8.ToArray();
            File.WriteAllBytes(destination, sentinel);
            Click(lockButton);
            ClickDialog(await Dialog(strings.Warning, strings.ConfirmOverwriteFile), strings.DialogCancel);
            await Idle();
            Assert.Equal(sentinel, File.ReadAllBytes(destination));
            Click(lockButton);
            ClickDialog(await Dialog(strings.Warning, strings.ConfirmOverwriteFile), strings.DialogReplace);
            await Confirm(strings.ConfirmReadingPasswordTitle, ReaderPassword);
            Assert.Equal(sentinel, File.ReadAllBytes(destination));
            await Confirm(strings.ConfirmOwnerPasswordTitle, OperationOwner);
            await DismissSuccess();
            CheckEncrypted(destination, ReaderPassword, false);
            CheckEncrypted(destination, OperationOwner, true);

            // The configured default applies to this operation only when explicitly selected again.
            Click(Find<Button>("OperationOwnerPasswordAction"));
            await CommitOutput(Path.Combine(directory.FullName, "default.pdf"));
            Click(lockButton);
            await Confirm(strings.ConfirmReadingPasswordTitle, ReaderPassword);
            await Confirm(strings.ConfirmOwnerPasswordTitle, DefaultOwner);
            await DismissSuccess();
            CheckEncrypted(view.OutputFile, DefaultOwner, true);

            await CommitOutput(Path.Combine(directory.FullName, ".", "source.pdf"));
            Click(lockButton);
            ClickDialog(await Dialog(strings.ErrorTitle, strings.SourceAndDestinationSame), strings.DialogOk);
            await Idle();
            Assert.Equal(original, File.ReadAllBytes(input));

            var late = Path.Combine(directory.FullName, "late.pdf");
            await CommitOutput(late);
            Click(lockButton);
            await Confirm(strings.ConfirmReadingPasswordTitle, ReaderPassword);
            var ownerPrompt = await Dialog(strings.ConfirmOwnerPasswordTitle);
            File.WriteAllBytes(late, sentinel);
            Fill(ownerPrompt, DefaultOwner);
            ClickDialog(await Dialog(strings.ErrorTitle), strings.DialogOk);
            await Idle();
            Assert.Equal(sentinel, File.ReadAllBytes(late));
            Assert.Empty(directory.GetFiles(".pdfpass-*.tmp"));

            var missingDirectory = Path.Combine(directory.FullName, "missing", "output.pdf");
            await CommitOutput(missingDirectory);
            Click(lockButton);
            await Confirm(strings.ConfirmReadingPasswordTitle, ReaderPassword);
            await Confirm(strings.ConfirmOwnerPasswordTitle, DefaultOwner);
            ClickDialog(await Dialog(strings.ErrorTitle), strings.DialogOk);
            await Idle();
            Assert.False(File.Exists(missingDirectory));
            Assert.Empty(directory.GetFiles(".pdfpass-*.tmp"));

            // Replacement while confirmation is open must fail even for a readable, unlocked PDF.
            var stale = Path.Combine(directory.FullName, "stale.pdf");
            await CommitOutput(stale);
            Click(lockButton);
            await Confirm(strings.ConfirmReadingPasswordTitle, ReaderPassword);
            ownerPrompt = await Dialog(strings.ConfirmOwnerPasswordTitle);
            Assert.Equal(original, File.ReadAllBytes(input));
            WriteSource(input, 2);
            var replacement = File.ReadAllBytes(input);
            Fill(ownerPrompt, DefaultOwner);
            ClickDialog(await Dialog(strings.ErrorTitle, strings.LockSourceChanged), strings.DialogOk);
            await Idle();
            Assert.False(File.Exists(stale));
            Assert.Equal(replacement, File.ReadAllBytes(input));
            Assert.False(lockButton.IsEffectivelyEnabled);
            Click(applyInput);
            await Idle();
            Assert.True(lockButton.IsEffectivelyEnabled);
            File.Copy(destination, input, overwrite: true);
            Click(lockButton);
            ClickDialog(await Dialog(strings.ErrorTitle, strings.LockSourceChanged), strings.DialogOk);
            await Idle();
            Assert.False(lockButton.IsEffectivelyEnabled);
            Click(applyInput);
            await Idle();
            Assert.True(view.IsInputLocked);
            Assert.False(lockButton.IsEffectivelyEnabled);
            Assert.False(File.Exists(stale));

            Assert.Equal(preferences, File.ReadAllBytes(path));
            Assert.Equal(0, secret.Writes);
            Assert.Empty(directory.GetFiles(".pdfpass-*.tmp"));
            window.Close();
            Assert.False(window.IsVisible);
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

        Task Idle() => HostLifecycleTests.WaitForIdleAsync(view, token);
        async Task YieldUi() => await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
        T Find<T>(string id) where T : Control => Assert.Single(window.GetLogicalDescendants().OfType<T>(),
            element => AutomationProperties.GetAutomationId(element) == id);

        async Task CommitOutput(string output)
        {
            Find<TextBox>("LocalPdfOutputPath").Text = output;
            Click(Find<Button>("ApplyOutputPath"));
            await Idle();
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

        async Task Confirm(string title, string password) => Fill(await Dialog(title), password);
        void Fill(Window dialog, string password)
        {
            var entry = Assert.Single(dialog.GetLogicalDescendants().OfType<TextBox>());
            Assert.False(entry.RevealPassword);
            entry.Text = password;
            ClickDialog(dialog, strings.Confirm);
        }

        async Task DismissSuccess()
        {
            ClickDialog(await Dialog(strings.Information, strings.LockSuccessful), strings.DialogOk);
            await Idle();
            Assert.True(window.IsVisible);
            Assert.Empty(window.OwnedWindows);
            Assert.True(Find<Button>("LockLocalPdf").IsEffectivelyEnabled);
            Assert.Equal(original, File.ReadAllBytes(input));
        }
    }

    private static void WriteSource(string path, int pages = 1)
    {
        using var document = new PdfDocument(new PdfWriter(path));
        for (var i = 0; i < pages; i++)
            document.AddNewPage();
    }

    private static void CheckEncrypted(string path, string password, bool fullPermissions)
    {
        using var reader = new PdfReader(path, new ReaderProperties().SetPassword(System.Text.Encoding.UTF8.GetBytes(password)));
        using var document = new PdfDocument(reader);
        Assert.True(reader.IsEncrypted());
        Assert.Equal(fullPermissions, reader.IsOpenedWithFullPermission());
        Assert.Equal(1, document.GetNumberOfPages());
        Assert.Equal(EncryptionConstants.ENCRYPTION_AES_128 | EncryptionConstants.DO_NOT_ENCRYPT_METADATA, reader.GetCryptoMode());
        Assert.True((reader.GetPermissions() & EncryptionConstants.ALLOW_COPY) != 0);
        Assert.False((reader.GetPermissions() & EncryptionConstants.ALLOW_MODIFY_CONTENTS) != 0);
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
