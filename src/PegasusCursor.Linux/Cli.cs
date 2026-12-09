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

        try
        {
            var outcome = new LinuxCursorTheme().Apply(config);
            Console.WriteLine(outcome.Message);
            return outcome.Installed ? 0 : 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Falha ao instalar o tema: {ex.Message}");
            return 1;
        }
    }

    private static int Restore()
    {
        if (!LinuxDesktop.IsLinux)
        {
            Console.Error.WriteLine("--restore so funciona no Linux.");
            return 2;
        }

        var restored = new LinuxCursorTheme().Restore();
        Console.WriteLine(restored ? "Tema anterior restaurado." : "Nada para restaurar.");
        return restored ? 0 : 1;
    }

    private static int Generate(string[] args)
    {
        string? directory = null;
        var config = ConfigStore.Load();

        // O gerador avulso comeca estatico e com a mao; os flags ligam o resto.
        config.Rainbow = false;
        config.PointerEnabled = true;

        var inherits = "Adwaita";

        for (var i = 1; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--color" when i + 1 < args.Length:
                    config.Color = AppConfig.ToHex(AppConfig.ParseColor(args[++i]));
                    break;
                case "--speed" when i + 1 < args.Length && int.TryParse(args[++i], out var speed):
                    config.RainbowSpeed = Math.Clamp(speed, 5, 240);
                    break;
                case "--rainbow":
                    config.Rainbow = true;
                    break;
                case "--no-rainbow":
                    config.Rainbow = false;
                    break;
                case "--hand":
                    config.PointerEnabled = true;
                    break;
                case "--no-hand":
                    config.PointerEnabled = false;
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
            Console.Error.WriteLine(
                "uso: --generate-theme <pasta> [--color #rrggbb] [--speed 5..240] " +
                "[--rainbow|--no-rainbow] [--hand|--no-hand] [--inherits Tema]");
            return 2;
        }

        var art = PegasusImage.LoadArt();
        var hand = config.PointerEnabled ? PegasusImage.LoadHandArt() : null;
        ThemeWriter.Write(
            directory,
            art,
            hand,
            AppConfig.ParseColor(config.Color),
            config.Rainbow,
            config.RainbowSpeed,
            inherits);
        Console.WriteLine(directory);
        return 0;
    }

    private static int SelfTest()
    {
        var root = Path.Combine(Path.GetTempPath(), "pegasus-cursor-theme-test");
        var staticTheme = Path.Combine(root, "PegasusCursor-1");
        var rainbowTheme = Path.Combine(root, "PegasusCursor-2");

        try
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);

            var art = PegasusImage.LoadArt();
            var hand = PegasusImage.LoadHandArt();

            var staticConfig = new AppConfig
            {
                Color = "#58a6ff",
                Rainbow = false,
                PointerEnabled = true,
            };

            ThemeWriter.Write(
                staticTheme,
                art,
                hand,
                AppConfig.ParseColor(staticConfig.Color),
                rainbow: false,
                staticConfig.RainbowSpeed,
                "Adwaita");

            var okStatic = ThemeVerifier.Verify(staticTheme, staticConfig, out var staticReport);

            var rainbowConfig = new AppConfig
            {
                Color = "#58a6ff",
                Rainbow = true,
                RainbowSpeed = 90,
                PointerEnabled = false,
            };

            ThemeWriter.Write(
                rainbowTheme,
                art,
                handArt: null,
                AppConfig.ParseColor(rainbowConfig.Color),
                rainbow: true,
                rainbowConfig.RainbowSpeed,
                "Adwaita");

            var okRainbow = ThemeVerifier.Verify(rainbowTheme, rainbowConfig, out var rainbowReport);

            Console.WriteLine("tema estatico:");
            Console.WriteLine(staticReport);
            Console.WriteLine("tema rainbow:");
            Console.WriteLine(rainbowReport);

            var ok = okStatic && okRainbow;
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
