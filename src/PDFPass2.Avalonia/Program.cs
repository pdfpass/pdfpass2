using System;
using Avalonia;

namespace PDFPass2.Avalonia;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (!TryParseDevelopmentOptions(args, out var inspectLocalPdf, out var name))
        {
            Console.Error.WriteLine($"Usage: PDFPass2.Avalonia [{LocalPdfSelection.Option}] " +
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

        return AppBuilder.Configure(() => new App(preferences, inspectLocalPdf))
            .UsePlatformDetect().StartWithClassicDesktopLifetime([]);
    }

    internal static bool TryParseDevelopmentOptions(string[] args, out bool inspectLocalPdf, out string? profile)
    {
        inspectLocalPdf = args is [LocalPdfSelection.Option, ..];
        var options = inspectLocalPdf ? args.AsSpan(1) : args.AsSpan();
        profile = options is [DevelopmentPreferences.ProfileOption, var name] ? name : null;
        return options.IsEmpty || profile is not null;
    }
}
