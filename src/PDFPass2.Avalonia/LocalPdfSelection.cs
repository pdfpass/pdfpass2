using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using PDFPass2.Resources;

namespace PDFPass2.Avalonia;

internal static class LocalPdfSelection
{
    internal const string Option = "--inspect-local-pdf";

    // Null means the user cancelled; empty means the provider returned an unsupported selection.
    internal static async Task<string?> PickAsync(Window owner, Strings strings)
    {
        var storage = owner.StorageProvider;
        if (!storage.CanOpen)
            return "";

        var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = strings.SelectLocalPdf,
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType(strings.PDFFiles)
            {
                Patterns = ["*.pdf", "*.PDF"],
                MimeTypes = ["application/pdf"],
                AppleUniformTypeIdentifiers = ["com.adobe.pdf"]
            }]
        });
        try
        {
            return files.Count switch
            {
                0 => null,
                1 when files[0].Path is { IsFile: true, IsUnc: false } uri && string.IsNullOrEmpty(uri.Host)
                    => files[0].TryGetLocalPath() ?? "",
                _ => ""
            };
        }
        finally
        {
            foreach (var file in files)
                file.Dispose();
        }
    }

    internal static bool IsSupportedPath(string path)
    {
        if (!Path.IsPathFullyQualified(path) || path.IndexOf('\0') >= 0 ||
            !string.Equals(Path.GetExtension(path), ".pdf", StringComparison.OrdinalIgnoreCase))
            return false;

        if (!OperatingSystem.IsWindows())
            return true;

        // Accept only drive-letter paths, not UNC paths or Windows device namespaces.
        if (path.Length < 3 || !char.IsAsciiLetter(path[0]) || path[1] != ':')
            return false;

        return new DriveInfo(Path.GetPathRoot(path)!).DriveType != DriveType.Network;
    }
}
