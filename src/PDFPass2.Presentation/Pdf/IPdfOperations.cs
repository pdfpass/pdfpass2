namespace PDFPass2.Pdf;

/// <summary>Local-path PDF operations invoked by the presenter on a worker thread.</summary>
public interface IPdfOperations
{
    bool FileExists(string path);
    bool AreEquivalentPaths(string inputFile, string outputFile);
    bool IsLocked(string inputFile);
    bool IsPasswordCorrect(string inputFile, string password);
    bool IsPasswordWithFullPermissions(string inputFile, string password);

    (bool Correct, bool FullPermissions) CheckUnlockPassword(string inputFile, string password, bool recovery)
    {
        if (!recovery && string.IsNullOrEmpty(password))
            return (false, false);
        var correct = IsPasswordCorrect(inputFile, password);
        return (correct, correct && (recovery || IsPasswordWithFullPermissions(inputFile, password)));
    }

    void Lock(string inputFile, string outputFile, string userPassword, string? ownerPassword,
        PdfLockOptions options, string watermarkText, float watermarkOpacity, bool overwrite);

    void Unlock(string inputFile, string outputFile, string password, bool recovery, bool overwrite);
}
