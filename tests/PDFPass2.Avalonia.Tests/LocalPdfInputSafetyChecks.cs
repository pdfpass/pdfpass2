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
using PDFPass2.Pdf;
using Xunit;

namespace PDFPass2.Avalonia.Tests;

internal static class LocalPdfInputSafetyChecks
{
    internal static async Task RunAsync(CancellationToken token)
    {
        const string unlockPassword = "synthetic unlock credential";
        var directory = Directory.CreateTempSubdirectory();
        var plain = Path.Combine(directory.FullName, "plain.pdf");
        var locked = Path.Combine(directory.FullName, "locked.pdf");
        WritePdf(plain, new WriterProperties());
        WritePdf(locked, PdfUtils.CreateLockWriterProperties(null, unlockPassword,
            EncryptionConstants.ALLOW_PRINTING, EncryptionConstants.ENCRYPTION_AES_128));
        string? selection = null;
        var window = new MainWindow(new DevelopmentPreferences(), DevelopmentPdfMode.Lock,
            () => Task.FromResult(selection));
        var view = (MainViewModel)window.DataContext!;
        var strings = new LocalizationService("en").Strings;
        window.Show();
        try
        {
            await Idle();
            var input = Find<TextBox>("LocalPdfInputPath");
            var output = Find<TextBox>("LocalPdfOutputPath");
            var password = Find<TextBox>("ReadingPassword");
            var reveal = Find<Button>("ReadingPasswordReveal");
            var lockButton = Find<Button>("LockLocalPdf");
            var unlockButton = Find<Button>("UnlockLocalPdf");
            var pick = Find<Button>("SelectLocalPdf");

            await ApplyInput(plain);
            password.Text = "synthetic lock draft";
            await YieldUi();
            Click(reveal);
            await ApplyInput(locked);
            Assert.True(unlockButton.IsEffectivelyEnabled);
            AssertClearedAndMasked(strings.Password);

            await EnterUnlockPassword();
            Click(pick); // Cancelling a picker is not a transition.
            await Idle();
            Assert.Equal(unlockPassword, view.UserPassword);
            Assert.True(password.RevealPassword);

            await ApplyInput(locked); // A reinspection can pick up another file at the same path.
            Assert.True(unlockButton.IsEffectivelyEnabled);
            AssertClearedAndMasked(strings.Password);

            await EnterUnlockPassword();
            selection = plain;
            Click(pick);
            await Idle();
            Assert.True(lockButton.IsEffectivelyEnabled);
            AssertClearedAndMasked(strings.UserPassword);
            var suggested = view.OutputFile;
            Click(lockButton);
            while (view.IsBusy && window.OwnedWindows.Count == 0)
                await Task.Delay(10, token);
            var error = Assert.Single(window.OwnedWindows);
            Assert.Contains(error.GetLogicalDescendants().OfType<TextBlock>(),
                text => text.Text == strings.NoPasswordEntered);
            Click(Assert.Single(error.GetLogicalDescendants().OfType<Button>()));
            await Idle();
            Assert.False(File.Exists(suggested));

            if (!OperatingSystem.IsWindows())
            {
                await ApplyInput(locked);
                var committed = view.OutputFile;
                var trimmed = Path.Combine(directory.FullName, "other.pdf");
                var whitespace = trimmed + " ";
                var sentinel = "must not replace"u8.ToArray();
                File.WriteAllBytes(trimmed, sentinel);
                output.Text = whitespace;
                Click(Find<Button>("ApplyOutputPath"));
                await Idle();
                Assert.Equal(strings.OutputPathRejected, Find<TextBlock>("LocalPdfOutputStatus").Text);
                Assert.Equal(committed, view.OutputFile);
                Assert.Equal(whitespace, output.Text);
                Assert.False(unlockButton.IsEffectivelyEnabled);
                Click(unlockButton);
                Assert.False(view.IsBusy);
                Assert.Empty(window.OwnedWindows);
                Assert.False(File.Exists(whitespace));
                Assert.False(File.Exists(committed));
                Assert.Equal(sentinel, File.ReadAllBytes(trimmed));
            }

            Task Idle() => HostLifecycleTests.WaitForIdleAsync(view, token);
            async Task YieldUi() => await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            T Find<T>(string id) where T : Control => Assert.Single(window.GetLogicalDescendants().OfType<T>(),
                control => AutomationProperties.GetAutomationId(control) == id);

            async Task ApplyInput(string path)
            {
                input.Text = path;
                Click(Find<Button>("ApplyInputPath"));
                await Idle();
            }

            async Task EnterUnlockPassword()
            {
                password.Text = unlockPassword;
                await YieldUi();
                Assert.Equal(unlockPassword, view.UserPassword);
                Click(reveal);
                Assert.True(password.RevealPassword);
            }

            void AssertClearedAndMasked(string label)
            {
                Assert.Empty(view.UserPassword);
                Assert.Equal("", password.Text);
                Assert.False(password.RevealPassword);
                Assert.Equal(label, AutomationProperties.GetName(password));
                Assert.Contains(window.GetLogicalDescendants().OfType<TextBlock>(), text => text.Text == label);
                Assert.Equal($"{strings.ShowPassword} — {label}", AutomationProperties.GetName(reveal));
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

    private static void WritePdf(string path, WriterProperties properties)
    {
        using var document = new PdfDocument(new PdfWriter(path, properties));
        document.AddNewPage();
    }

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
}
