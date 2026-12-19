using System.IO;

namespace PDFPass2.Pdf;

public sealed class DesktopPdfOperations(PdfUtils pdf) : IPdfOperations
{
    public bool FileExists(string path) => File.Exists(path);

    public bool AreEquivalentPaths(string inputFile, string outputFile) =>
        pdf.AreEquivalentPaths(inputFile, outputFile);

    public bool IsLocked(string inputFile) => PdfUtils.GetLockStatus(inputFile) != PdfLockStatus.Unlocked;

    public bool IsPasswordCorrect(string inputFile, string password) =>
        PdfUtils.IsPasswordCorrect(inputFile, password);

    public bool IsPasswordWithFullPermissions(string inputFile, string password) =>
        PdfUtils.IsPasswordWithFullPermissions(inputFile, password);

    public void Lock(string inputFile, string outputFile, string userPassword, string? ownerPassword,
        PdfLockOptions options, string watermarkText, float watermarkOpacity, bool overwrite) =>
        Lock(inputFile, outputFile, userPassword, ownerPassword, options, watermarkText, watermarkOpacity, overwrite, null);

    public void Lock(string inputFile, string outputFile, string userPassword, string? ownerPassword,
        PdfLockOptions options, string watermarkText, float watermarkOpacity, bool overwrite, byte[]? expectedFingerprint)
    {
        var writerProperties = PdfUtils.CreateLockWriterProperties(userPassword, ownerPassword,
            options.Permissions, options.LockFlags);
        pdf.WriteLockedPdf(inputFile, outputFile, writerProperties, watermarkText, watermarkOpacity, overwrite,
            expectedFingerprint);
    }

    public void Unlock(string inputFile, string outputFile, string password, bool recovery, bool overwrite)
    {
        if (recovery)
        {
            pdf.WriteRecoveredPdf(inputFile, outputFile, password, overwrite);
        }
        else
        {
            pdf.WriteUnlockedPdf(inputFile, outputFile, password, overwrite);
        }
    }

    /// <summary>Recovery that refuses a source whose bytes no longer match the inspected fingerprint.</summary>
    public void RecoverInspected(string inputFile, string outputFile, string password, bool overwrite,
        byte[] expectedFingerprint) =>
        pdf.WriteRecoveredPdf(inputFile, outputFile, password, overwrite, expectedFingerprint);

    /// <summary>Standard unlocking that refuses a source whose bytes no longer match the inspected fingerprint.</summary>
    public void UnlockStandard(string inputFile, string outputFile, string password, bool overwrite,
        byte[] expectedFingerprint) =>
        pdf.WriteUnlockedPdf(inputFile, outputFile, password, overwrite, expectedFingerprint);
}
