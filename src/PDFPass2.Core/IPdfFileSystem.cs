using System;
using System.IO;

namespace PDFPass2.Pdf;

public interface IPdfFileSystem
{
    bool AreEquivalentPaths(string input, string output);

    // An alias-aware filesystem may resolve the parent so validation, staging and publication use one path.
    string GetPublicationPath(string output) => output;

    // Publish a sibling staging file only after writing and closing it successfully.
    // An existing destination may be replaced only when overwrite is true.
    void WriteStaged(string output, bool overwrite, Action<Stream> write);
}
