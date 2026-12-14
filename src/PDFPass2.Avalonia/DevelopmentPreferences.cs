using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using PDFPass2.Preferences;

namespace PDFPass2.Avalonia;

internal sealed class DevelopmentPreferences
{
    internal const string ProfileOption = "--development-profile";
    private readonly JsonSettingsStore? _store;
    private readonly string? _isolatedPath;

    internal DevelopmentPreferences(JsonSettingsStore? store = null) => _store = store;

    private DevelopmentPreferences(string isolatedPath) : this(new JsonSettingsStore(isolatedPath)) =>
        _isolatedPath = isolatedPath;

    internal static DevelopmentPreferences ForProfile(string? profile)
    {
        if (profile is null)
            return new();

        if (!Regex.IsMatch(profile, @"\A[A-Za-z0-9_-]{1,48}\z"))
            throw new ArgumentException($"{ProfileOption} requires a name with 1–48 ASCII letters, digits, hyphens or underscores.");

        var path = Path.Combine(Path.GetTempPath(), "PDFPass2-Avalonia-Development", "profile-" + profile, "settings.json");
        return new(path);
    }

    internal SettingsState Load()
    {
        if (_store is null)
            return new SettingsState { language = "en", always_default_owner_password = false };

        var state = new SettingsState();
        try
        {
            EnsureProfileIsNotRedirected();
            state.Load(_store);
        }
        catch (Exception exception) when (PersistenceErrors.IsUnavailable(exception))
        {
            // Match the JSON store's defaults on unavailable reads. Saves still target this profile.
        }

        return state;
    }

    internal async Task<bool> TrySaveAsync(SettingsState target, SettingsPreferences baseline, SettingsPreferences draft)
    {
        try
        {
            var saved = draft;
            if (_store is not null)
            {
                saved = await Task.Run(() =>
                {
                    EnsureProfileIsNotRedirected();
                    return _store.WriteChanges(baseline, draft);
                });
            }

            target.ApplyPreferences(saved);
            return true;
        }
        catch (Exception exception) when (PersistenceErrors.IsUnavailable(exception))
        {
            return false;
        }
    }

    private void EnsureProfileIsNotRedirected()
    {
        if (_isolatedPath is not { } path)
            return;

        var profileDirectory = Path.GetDirectoryName(path)!;
        RejectLink(Path.GetDirectoryName(profileDirectory)!);
        RejectLink(profileDirectory);
        RejectLink(path);
        RejectLink(path + ".lock");
        RejectLink(path + ".migrated");
    }

    private static void RejectLink(string path)
    {
        try
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("The Avalonia development profile must not use linked files or directories.");
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
    }
}
