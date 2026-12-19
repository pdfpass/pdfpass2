using System;
using System.IO;
using System.Security.Cryptography;
using PDFPass2.Main;
using PDFPass2.Pdf;

namespace PDFPass2.Avalonia;

/// <summary>Allows only the PDF operations explicitly enabled in the development host.</summary>
internal sealed class DevelopmentAdapters(DesktopPdfOperations? localPdf = null, bool allowLock = false) : IPdfOperations, IOutputShell
{
    internal const string UnlockedSample = "sample.pdf";
    internal const string LockedSample = "sample-locked.pdf";

    private (string Path, PdfLockStatus Status, byte[] Fingerprint)? _inspectedSource;

    internal bool HasInspectedSource => _inspectedSource.HasValue;

    public bool FileExists(string path) => localPdf?.FileExists(path) ??
        (Path.GetFileName(path) is UnlockedSample or LockedSample);
    public bool IsLocked(string inputFile)
    {
        if (!allowLock)
            return localPdf?.IsLocked(inputFile) ?? (Path.GetFileName(inputFile) == LockedSample);

        _inspectedSource = null;
        var (status, fingerprint) = PdfUtils.InspectForLock(inputFile);
        if (fingerprint is not null)
            _inspectedSource = (inputFile, status, fingerprint);
        return status != PdfLockStatus.Unlocked;
    }

    internal bool IsCurrentSource(string path)
    {
        if (_inspectedSource is not { } source || source.Path != path)
            return false;
        try
        {
            using var file = File.OpenRead(path);
            if (SHA256.HashData(file).AsSpan().SequenceEqual(source.Fingerprint))
                return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        _inspectedSource = null;
        return false;
    }

    public bool AreEquivalentPaths(string inputFile, string outputFile) => allowLock && localPdf is not null
        ? localPdf.AreEquivalentPaths(inputFile, outputFile) : throw Unavailable();

    public bool IsPasswordCorrect(string inputFile, string password) =>
        CheckUnlockPassword(inputFile, password, recovery: false).Correct;

    public bool IsPasswordWithFullPermissions(string inputFile, string password) =>
        CheckUnlockPassword(inputFile, password, recovery: false).FullPermissions;

    public (bool Correct, bool FullPermissions) CheckUnlockPassword(string inputFile, string password, bool recovery)
    {
        var fingerprint = InspectedLocked(inputFile);
        try
        {
            var result = PdfUtils.CheckInspectedPassword(inputFile, password, fingerprint);
            // The open reader can still refer to the inspected inode after the path has been replaced.
            if (!IsCurrentSource(inputFile))
                throw new PdfSourceChangedException();
            // Recovery still requires a valid open password; only Standard requires owner permissions.
            return (result.Correct, result.Correct && (recovery || result.FullPermissions));
        }
        catch (PdfSourceChangedException)
        {
            _inspectedSource = null;
            throw;
        }
        catch (Exception) when (!IsCurrentSource(inputFile))
        {
            throw new PdfSourceChangedException();
        }
    }

    public void Lock(string inputFile, string outputFile, string userPassword, string? ownerPassword,
        PdfLockOptions options, string watermarkText, float watermarkOpacity, bool overwrite)
    {
        if (!allowLock || localPdf is null || !string.IsNullOrEmpty(watermarkText))
            throw Unavailable();
        if (_inspectedSource is not { Status: PdfLockStatus.Unlocked } source || source.Path != inputFile)
            throw new PdfSourceChangedException();

        try
        {
            localPdf.Lock(inputFile, outputFile, userPassword, ownerPassword, options, "", watermarkOpacity,
                overwrite, source.Fingerprint);
        }
        catch (PdfSourceChangedException)
        {
            _inspectedSource = null;
            throw;
        }
        catch (Exception) when (!IsCurrentSource(inputFile))
        {
            throw new PdfSourceChangedException();
        }
    }

    public void Unlock(string inputFile, string outputFile, string password, bool recovery, bool overwrite)
    {
        if (!allowLock || localPdf is null)
            throw Unavailable();
        var fingerprint = InspectedLocked(inputFile);

        try
        {
            if (recovery)
                localPdf.RecoverInspected(inputFile, outputFile, password, overwrite, fingerprint);
            else
                localPdf.UnlockStandard(inputFile, outputFile, password, overwrite, fingerprint);
        }
        catch (PdfSourceChangedException)
        {
            _inspectedSource = null;
            throw;
        }
        catch (Exception) when (!IsCurrentSource(inputFile))
        {
            throw new PdfSourceChangedException();
        }
    }

    public void RunCommand(string fileName, string arguments) => throw Unavailable();
    public void OpenFile(string path) => throw Unavailable();
    public void RevealFile(string path) => throw Unavailable();

    // Both modes operate only on the inspected locked source.
    private byte[] InspectedLocked(string inputFile)
    {
        if (!allowLock || localPdf is null)
            throw Unavailable();
        if (_inspectedSource is not { Status: not PdfLockStatus.Unlocked } source || source.Path != inputFile)
            throw new PdfSourceChangedException();
        return source.Fingerprint;
    }

    private static NotSupportedException Unavailable() =>
        new("This operation is not available in the Avalonia development host.");
}
