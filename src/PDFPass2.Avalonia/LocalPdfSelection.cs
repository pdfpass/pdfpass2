using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using PDFPass2.Resources;

namespace PDFPass2.Avalonia;

internal enum DevelopmentPdfMode { Simulated, Inspect, Lock }

internal static class LocalPdfSelection
{
    internal const string Option = "--inspect-local-pdf";
    internal const string LockOption = "--lock-local-pdf";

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
                1 => LocalPath(files[0]),
                _ => ""
            };
        }
        finally
        {
            foreach (var file in files)
                file.Dispose();
        }
    }

    internal static async Task<string?> PickOutputFolderAsync(Window owner, Strings strings)
    {
        var storage = owner.StorageProvider;
        if (!storage.CanPickFolder)
            return "";

        var folders = await storage.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = strings.SelectOutputFolder,
            AllowMultiple = false
        });
        try
        {
            return folders.Count switch { 0 => null, 1 => LocalPath(folders[0]), _ => "" };
        }
        finally
        {
            foreach (var folder in folders)
                folder.Dispose();
        }
    }

    private static string LocalPath(IStorageItem item) =>
        item.Path is { IsFile: true, IsUnc: false } uri && string.IsNullOrEmpty(uri.Host)
            ? item.TryGetLocalPath() ?? "" : "";

    internal static string? ResolveLocalPath(string path, string basePath, bool requireAbsolute = false,
        bool requirePdf = false, bool folder = false)
    {
        if (string.IsNullOrWhiteSpace(path) || path.IndexOfAny(Path.GetInvalidPathChars()) >= 0 ||
            path.StartsWith("//", StringComparison.Ordinal) || path.StartsWith("\\\\", StringComparison.Ordinal) ||
            (requireAbsolute && !Path.IsPathFullyQualified(path)))
            return null;

        var windows = OperatingSystem.IsWindows();
        var colon = path.IndexOf(':');
        var drivePath = windows && colon == 1 && char.IsAsciiLetter(path[0]);
        if ((!drivePath && colon > 0 && Uri.CheckSchemeName(path[..colon])) ||
            (drivePath && !Path.IsPathFullyQualified(path)) ||
            (!folder && (Path.EndsInDirectorySeparator(path) || Path.GetFileName(path) is "." or "..")))
            return null;

        try
        {
            var separators = new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar };
            var unrooted = path[(Path.GetPathRoot(path)?.Length ?? 0)..];
            foreach (var part in unrooted.Split(separators, StringSplitOptions.RemoveEmptyEntries))
            {
                if (part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                    (windows && part is not ("." or "..") && IsWindowsDeviceName(part)))
                    return null;
            }

            var resolved = Path.GetFullPath(path, basePath);
            if (requirePdf && !string.Equals(Path.GetExtension(resolved), ".pdf", StringComparison.OrdinalIgnoreCase))
                return null;

            var root = Path.GetPathRoot(resolved)!;
            if (windows && (root.Length != 3 || root[1] != ':' || new DriveInfo(root).DriveType == DriveType.Network))
                return null;

            return !folder && resolved.Length == root.Length ? null : resolved;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static bool IsWindowsDeviceName(string part)
    {
        if (part.EndsWith(' ') || part.EndsWith('.'))
            return true;
        var stem = part.Split('.', 2)[0].TrimEnd().ToUpperInvariant();
        return stem is "CON" or "PRN" or "AUX" or "NUL" or "CONIN$" or "CONOUT$" ||
               (stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) ||
                   stem.StartsWith("LPT", StringComparison.Ordinal)) && "0123456789¹²³".Contains(stem[3]));
    }
}
