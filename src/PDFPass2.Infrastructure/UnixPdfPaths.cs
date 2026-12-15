using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace PDFPass2.Infrastructure;

internal static class UnixPdfPaths
{
    private const string MacLibSystem = "/usr/lib/libSystem.B.dylib";
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    internal static bool AreSameFile(string input, string output) =>
        GetIdentity(output) is { } destination && GetIdentity(input) == destination;

    internal static string ResolveOutputParent(string output)
    {
        var parent = Path.GetDirectoryName(output) ?? throw new IOException("The output must name a file.");
        // Resolve parent aliases once for the writer; do not follow the final entry that rename will replace.
        var mac = OperatingSystem.IsMacOS();
        var resolved = mac ? MacRealPath(parent, 0) : LinuxRealPath(parent, 0);
        if (resolved == 0)
            throw new IOException($"Could not resolve the output directory (errno {Marshal.GetLastPInvokeError()}).");
        try
        {
            var resolvedParent = mac ? Marshal.PtrToStringUTF8(resolved)! : DecodeLinuxPath(resolved);
            return Path.Combine(resolvedParent, Path.GetFileName(output));
        }
        finally
        {
            if (mac)
                MacFree(resolved);
            else
                LinuxFree(resolved);
        }
    }

    private static string DecodeLinuxPath(nint path)
    {
        // Linux permits non-UTF-8 names; replacement characters could address a different directory.
        var length = 0;
        while (Marshal.ReadByte(path, length) != 0)
            length++;
        var bytes = new byte[length];
        Marshal.Copy(path, bytes, 0, length);
        try
        {
            return StrictUtf8.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            throw new IOException("The resolved output directory is not valid UTF-8.");
        }
    }

    private static (ulong Device, ulong Inode)? GetIdentity(string path)
    {
        if (OperatingSystem.IsLinux())
        {
            const int atFdcwd = -100;
            const uint statxIno = 0x100;
            if (Statx(atFdcwd, path, 0, statxIno, out var stat) == 0)
            {
                if ((stat.Mask & statxIno) == 0)
                    throw new IOException("The filesystem did not provide a file identity.");
                return (((ulong)stat.DeviceMajor << 32) | stat.DeviceMinor, stat.Inode);
            }
        }
        else if (OperatingSystem.IsMacOS())
        {
            const uint attrCmnDevId = 0x00000002;
            const uint attrCmnFileId = 0x02000000;
            var attributes = new AttributeList { BitmapCount = 5, Common = attrCmnDevId | attrCmnFileId };
            if (GetAttrList(path, ref attributes, out var result, 16, 0) == 0)
            {
                if (result.Length != 16)
                    throw new IOException("The filesystem did not provide a file identity.");
                return (result.Device, result.Inode);
            }
        }
        else
        {
            throw new IOException("File identity checks are unavailable on this platform.");
        }

        const int enoent = 2;
        var error = Marshal.GetLastPInvokeError();
        return error == enoent ? null : throw new IOException($"Could not verify the file identity (errno {error}).");
    }

    // Linux's statx structure has a fixed UAPI layout across architectures.
    [StructLayout(LayoutKind.Explicit, Size = 256)]
    private struct LinuxStatx
    {
        [FieldOffset(0)] internal uint Mask;
        [FieldOffset(32)] internal ulong Inode;
        [FieldOffset(136)] internal uint DeviceMajor;
        [FieldOffset(140)] internal uint DeviceMinor;
    }

    [StructLayout(LayoutKind.Explicit, Size = 24)]
    private struct AttributeList
    {
        [FieldOffset(0)] internal ushort BitmapCount;
        [FieldOffset(4)] internal uint Common;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct MacFileIdentity
    {
        internal uint Length;
        internal uint Device;
        internal ulong Inode;
    }

    [DllImport("libc", EntryPoint = "realpath", SetLastError = true)]
    private static extern nint LinuxRealPath([MarshalAs(UnmanagedType.LPUTF8Str)] string path, nint resolved);

    [DllImport("libc", EntryPoint = "free")]
    private static extern void LinuxFree(nint buffer);

    [DllImport("libc", EntryPoint = "statx", SetLastError = true)]
    private static extern int Statx(int directory, [MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags,
        uint mask, out LinuxStatx status);

    [DllImport(MacLibSystem, EntryPoint = "realpath", SetLastError = true)]
    private static extern nint MacRealPath([MarshalAs(UnmanagedType.LPUTF8Str)] string path, nint resolved);

    [DllImport(MacLibSystem, EntryPoint = "free")]
    private static extern void MacFree(nint buffer);

    [DllImport(MacLibSystem, EntryPoint = "getattrlist", SetLastError = true)]
    private static extern int GetAttrList([MarshalAs(UnmanagedType.LPUTF8Str)] string path,
        ref AttributeList attributes, out MacFileIdentity result, nuint size, nuint options);
}
