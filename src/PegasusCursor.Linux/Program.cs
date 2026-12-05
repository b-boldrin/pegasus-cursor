using Avalonia;
using Avalonia.Fonts.Inter;

namespace PegasusCursor.Linux;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (Cli.TryRun(args, out var exitCode)) return exitCode;

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        return 0;
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
