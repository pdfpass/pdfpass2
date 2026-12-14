using System;
using Avalonia;

namespace PDFPass2.Avalonia;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (!TryParseDevelopmentOptions(args, out var mode, out var name))
        {
            Console.Error.WriteLine($"Usage: PDFPass2.Avalonia [{LocalPdfSelection.Option} | {LocalPdfSelection.LockOption}] " +
                $"[{DevelopmentPreferences.ProfileOption} <name>]");
            return 2;
        }

        DevelopmentPreferences preferences;
        try
        {
            preferences = DevelopmentPreferences.ForProfile(name);
        }
        catch (ArgumentException exception)
        {
            Console.Error.WriteLine(exception.Message);
            return 2;
        }

        return AppBuilder.Configure(() => new App(preferences, mode))
            .UsePlatformDetect().StartWithClassicDesktopLifetime([]);
    }

    internal static bool TryParseDevelopmentOptions(string[] args, out DevelopmentPdfMode mode, out string? profile)
    {
        mode = args switch
        {
            [LocalPdfSelection.Option, ..] => DevelopmentPdfMode.Inspect,
            [LocalPdfSelection.LockOption, ..] => DevelopmentPdfMode.Lock,
            _ => DevelopmentPdfMode.Simulated
        };
        var options = mode == DevelopmentPdfMode.Simulated ? args.AsSpan() : args.AsSpan(1);
        profile = options is [DevelopmentPreferences.ProfileOption, var name] ? name : null;
        return options.IsEmpty || profile is not null;
    }
}
