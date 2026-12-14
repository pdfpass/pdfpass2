using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using PDFPass2.Preferences;

namespace PDFPass2.Credentials;

/// <summary>Composes the desktop credential store for the current user.</summary>
public static class SecretStores
{
    private const string ServiceId = "com.pdfpass.PDFPass2";

    public static ISecretStore ForCurrentUser()
    {
        if (OperatingSystem.IsWindows())
        {
            return new DpapiSecretStore(
                Path.Combine(JsonSettingsStore.CurrentUserDirectory(), "owner-password.bin"));
        }

        var lockPath = Path.Combine(JsonSettingsStore.CurrentUserDirectory(), "owner-password.lock");
        if (OperatingSystem.IsMacOS())
            return new MacKeychainSecretStore(lockPath, ServiceId);
        if (OperatingSystem.IsLinux())
            return new LinuxSecretServiceStore(lockPath, ServiceId);

        throw new PlatformNotSupportedException("No native credential store is available for this platform.");
    }

    /// <summary>Composes a native store under the reserved Avalonia development namespace.</summary>
    public static ISecretStore ForAvaloniaDevelopmentProfile(string profileDirectory)
    {
        var directory = Path.GetFullPath(profileDirectory);
        if (OperatingSystem.IsWindows())
            return new DpapiSecretStore(Path.Combine(directory, "owner-password.bin"));

        // An identical profile name under two temporary roots must not share credentials.
        var id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(directory)));
        var service = "com.pdfpass.PDFPass2.AvaloniaDevelopment." + id;
        var lockPath = Path.Combine(directory, "owner-password.lock");
        if (OperatingSystem.IsMacOS())
            return new MacKeychainSecretStore(lockPath, service);
        if (OperatingSystem.IsLinux())
            return new LinuxSecretServiceStore(lockPath, service);

        throw new PlatformNotSupportedException("No native credential store is available for this platform.");
    }
}
