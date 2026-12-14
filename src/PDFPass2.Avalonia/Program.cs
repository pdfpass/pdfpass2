using System;
using Avalonia;

namespace PDFPass2.Avalonia;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        var profile = Array.IndexOf(args, DevelopmentPreferences.ProfileOption);
        if (profile < 0)
            return AppBuilder.Configure<App>().UsePlatformDetect().StartWithClassicDesktopLifetime(args);

        if (args is not [DevelopmentPreferences.ProfileOption, var name])
        {
            Console.Error.WriteLine($"Usage: PDFPass2.Avalonia {DevelopmentPreferences.ProfileOption} <name>");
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

        return AppBuilder.Configure(() => new App(preferences)).UsePlatformDetect().StartWithClassicDesktopLifetime([]);
    }
}
