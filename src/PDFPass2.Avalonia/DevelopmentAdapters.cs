using System;
using System.IO;
using System.Threading.Tasks;
using PDFPass2.Main;
using PDFPass2.Pdf;

namespace PDFPass2.Avalonia;

/// <summary>Simulates two samples without reading or writing any files or invoking native services.</summary>
internal sealed class DevelopmentAdapters(MainViewModel view) : IPdfOperations, IMainDialogs, IOutputShell
{
    internal const string UnlockedSample = "sample.pdf";
    internal const string LockedSample = "sample-locked.pdf";

    public bool FileExists(string path) => Path.GetFileName(path) is UnlockedSample or LockedSample;
    public bool IsLocked(string inputFile) => Path.GetFileName(inputFile) == LockedSample;

    public bool AreEquivalentPaths(string inputFile, string outputFile) => throw Unavailable();
    public bool IsPasswordCorrect(string inputFile, string password) => throw Unavailable();
    public bool IsPasswordWithFullPermissions(string inputFile, string password) => throw Unavailable();
    public void Lock(string inputFile, string outputFile, string userPassword, string? ownerPassword,
        PdfLockOptions options, string watermarkText, float watermarkOpacity, bool overwrite) => throw Unavailable();
    public void Unlock(string inputFile, string outputFile, string password, bool recovery, bool overwrite) =>
        throw Unavailable();

    public Task ShowErrorAsync(string message, string? statusMessage = null)
    {
        view.SetStatus(statusMessage ?? message);
        return Task.CompletedTask;
    }

    public Task ShowInfoAsync(string message, string? statusMessage = null) => ShowErrorAsync(message, statusMessage);
    public Task<bool> ShowWarningAsync(string message) => Task.FromResult(false);
    public Task<bool> ConfirmOverwriteAsync() => Task.FromResult(false);
    public Task<string?> PromptForPasswordAsync(string title, string prompt, bool allowPasswordReveal = false) =>
        Task.FromResult<string?>(null);
    public Task ShowSettingsAsync() => throw Unavailable();

    public void RunCommand(string fileName, string arguments) => throw Unavailable();
    public void OpenFile(string path) => throw Unavailable();
    public void RevealFile(string path) => throw Unavailable();

    private static NotSupportedException Unavailable() =>
        new("This operation is not available in the Avalonia development host.");
}
