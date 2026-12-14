using System;
using System.IO;
using PDFPass2.Main;
using PDFPass2.Pdf;

namespace PDFPass2.Avalonia;

/// <summary>Exposes inspection only, with a simulated fallback for the default development host.</summary>
internal sealed class DevelopmentAdapters(DesktopPdfOperations? inspection = null) : IPdfOperations, IOutputShell
{
    internal const string UnlockedSample = "sample.pdf";
    internal const string LockedSample = "sample-locked.pdf";

    public bool FileExists(string path) => inspection?.FileExists(path) ??
        (Path.GetFileName(path) is UnlockedSample or LockedSample);
    public bool IsLocked(string inputFile) => inspection?.IsLocked(inputFile) ??
        (Path.GetFileName(inputFile) == LockedSample);

    public bool AreEquivalentPaths(string inputFile, string outputFile) => throw Unavailable();
    public bool IsPasswordCorrect(string inputFile, string password) => throw Unavailable();
    public bool IsPasswordWithFullPermissions(string inputFile, string password) => throw Unavailable();
    public void Lock(string inputFile, string outputFile, string userPassword, string? ownerPassword,
        PdfLockOptions options, string watermarkText, float watermarkOpacity, bool overwrite) => throw Unavailable();
    public void Unlock(string inputFile, string outputFile, string password, bool recovery, bool overwrite) =>
        throw Unavailable();

    public void RunCommand(string fileName, string arguments) => throw Unavailable();
    public void OpenFile(string path) => throw Unavailable();
    public void RevealFile(string path) => throw Unavailable();

    private static NotSupportedException Unavailable() =>
        new("This operation is not available in the Avalonia development host.");
}
