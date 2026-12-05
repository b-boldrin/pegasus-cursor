using System.Drawing;
using PegasusCursor.Core;

namespace PegasusCursor.Linux;

/// <summary>Modos sem interface: autostart, instalacao manual e testes.</summary>
internal static class Cli
{
    public static bool TryRun(string[] args, out int exitCode)
    {
        exitCode = 0;
        if (args.Length == 0) return false;

        switch (args[0])
        {
            case "--apply":
                exitCode = Apply();
                return true;
            case "--restore":
                exitCode = Restore();
                return true;
            case "--generate-theme":
                exitCode = Generate(args);
                return true;
            case "--self-test":
                exitCode = SelfTest();
                return true;
            default:
                return false;
        }
    }

    private static int Apply()
    {
        var config = ConfigStore.Load();
        if (!config.Enabled)
        {
            Console.WriteLine("Pegasus Cursor esta desligado na configuracao.");
            return 0;
        }

        if (!LinuxDesktop.IsLinux)
        {
            Console.Error.WriteLine("--apply so funciona no Linux.");
            return 2;
        }

        var outcome = new LinuxCursorTheme(config).Apply(AppConfig.ParseColor(config.Color));
        Console.WriteLine(outcome.Message);
        return outcome.Installed ? 0 : 1;
    }

    private static int Restore()
    {
        if (!LinuxDesktop.IsLinux)
        {
            Console.Error.WriteLine("--restore so funciona no Linux.");
            return 2;
        }

        var restored = new LinuxCursorTheme(ConfigStore.Load()).Restore();
        Console.WriteLine(restored ? "Tema anterior restaurado." : "Nada para restaurar.");
        return restored ? 0 : 1;
    }

    private static int Generate(string[] args)
    {
        string? directory = null;
        var color = AppConfig.ParseColor(ConfigStore.Load().Color);
        var inherits = "Adwaita";

        for (var i = 1; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--color" when i + 1 < args.Length:
                    color = AppConfig.ParseColor(args[++i]);
                    break;
                case "--inherits" when i + 1 < args.Length:
                    inherits = args[++i];
                    break;
                default:
                    directory = args[i];
                    break;
            }
        }

        if (directory is null)
        {
            Console.Error.WriteLine("uso: --generate-theme <pasta> [--color #rrggbb] [--inherits Tema]");
            return 2;
        }

        var art = PegasusImage.LoadArt();
        ThemeWriter.Write(directory, art, color, inherits);
        Console.WriteLine(directory);
        return 0;
    }

    private static int SelfTest()
    {
        var root = Path.Combine(Path.GetTempPath(), "pegasus-cursor-theme-test");
        var theme = Path.Combine(root, "PegasusCursor-1");

        try
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);

            var color = AppConfig.ParseColor("#58a6ff");
            var art = PegasusImage.LoadArt();
            ThemeWriter.Write(theme, art, color, "Adwaita");

            var ok = ThemeVerifier.Verify(theme, color, out var report);
            Console.WriteLine(report);
            Console.WriteLine(ok ? "self-test: ok" : "self-test: falhou");
            return ok ? 0 : 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 12;
        }
    }
}
