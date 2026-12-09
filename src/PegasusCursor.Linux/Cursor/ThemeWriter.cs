using System.Drawing;
using PegasusCursor.Core;

namespace PegasusCursor.Linux;

internal static class ThemeWriter
{
    public static readonly int[] Sizes = { 24, 32, 48, 64 };

    /// <summary>
    /// Frames de um ciclo completo do Rainbow. O Xcursor anima varios frames com
    /// o mesmo tamanho nominal, cada um com seu delay em milissegundos.
    /// </summary>
    public const int RainbowFrames = 60;

    public static readonly string[] ArrowAliases =
    {
        "default", "arrow", "top_left_arrow",
    };

    // Nos temas do GNOME/Yaru, hand1 e o cursor de agarrar; o link usa
    // pointer/hand2. Por isso a mao alada entra em pointer (principal) e nos
    // aliases de link, sem sobrescrever hand1.
    public static readonly string[] HandAliases =
    {
        "pointer", "hand", "hand2", "pointing_hand",
    };

    public static void Write(
        string themeDirectory,
        RgbaImage arrowArt,
        RgbaImage? handArt,
        Color color,
        bool rainbow,
        int rainbowSpeed,
        string inherits)
    {
        var cursors = Path.Combine(themeDirectory, "cursors");
        Directory.CreateDirectory(cursors);

        var delay = rainbow ? FrameDelayMs(rainbowSpeed) : 0u;

        WriteCursor(cursors, "left_ptr", ArrowAliases, arrowArt, color, rainbow, delay,
            ArtMetrics.ArrowHotspotX, ArtMetrics.ArrowHotspotY);

        if (handArt is null)
        {
            RemoveCursor(cursors, HandAliases);
        }
        else
        {
            WriteCursor(cursors, "pointer", HandAliases, handArt, color, rainbow, delay,
                ArtMetrics.HandHotspotX, ArtMetrics.HandHotspotY);
        }

        var inherited = SanitizeInherits(inherits);
        File.WriteAllText(
            Path.Combine(themeDirectory, "index.theme"),
            $"""
             [Icon Theme]
             Name=Pegasus Cursor
             Comment=Cursor do Pegasus
             Inherits={inherited}
             """);
    }

    /// <summary>Delay de cada frame para completar 360 graus na velocidade escolhida.</summary>
    public static uint FrameDelayMs(int rainbowSpeed)
    {
        var speed = Math.Clamp(rainbowSpeed, 5, 240);
        var delay = 360_000.0 / (speed * RainbowFrames);
        // 25..1200 ms cobre exatamente 240..5 graus/s com 60 frames.
        return (uint)Math.Clamp(Math.Round(delay), 25, 1200);
    }

    private static void WriteCursor(
        string cursors,
        string primaryName,
        IReadOnlyList<string> aliases,
        RgbaImage art,
        Color color,
        bool rainbow,
        uint delay,
        double hotspotX,
        double hotspotY)
    {
        var frames = BuildFrames(art, color, rainbow, delay, hotspotX, hotspotY);
        var primary = Path.Combine(cursors, primaryName);
        XcursorWriter.Write(primary, frames);

        foreach (var alias in aliases)
        {
            if (string.Equals(alias, primaryName, StringComparison.Ordinal)) continue;
            LinkOrCopy(primary, Path.Combine(cursors, alias), primaryName);
        }
    }

    /// <summary>
    /// Temas Xcursor usam links para os aliases; economiza varios MB no Rainbow.
    /// Se o filesystem nao permitir symlink, cai para copia.
    /// </summary>
    private static void LinkOrCopy(string source, string destination, string linkTarget)
    {
        try
        {
            var existing = new FileInfo(destination);
            if (existing.Exists || existing.LinkTarget is not null) existing.Delete();

            File.CreateSymbolicLink(destination, linkTarget);
        }
        catch
        {
            File.Copy(source, destination, overwrite: true);
        }
    }

    private static List<XcursorFrame> BuildFrames(
        RgbaImage art,
        Color color,
        bool rainbow,
        uint delay,
        double hotspotX,
        double hotspotY)
    {
        var count = rainbow ? RainbowFrames : 1;
        var frames = new List<XcursorFrame>(Sizes.Length * count);

        // Agrupa por tamanho nominal: o libXcursor escolhe o tamanho mais proximo
        // e usa todos os frames daquele tamanho como animacao.
        foreach (var size in Sizes)
        {
            var x = ArtMetrics.Scale(hotspotX, size);
            var y = ArtMetrics.Scale(hotspotY, size);

            for (var i = 0; i < count; i++)
            {
                var frameColor = rainbow
                    ? AppConfig.FromHsl(360.0 * i / count)
                    : color;
                var image = PegasusImage.Render(art, frameColor, size);
                frames.Add(new XcursorFrame(size, size, size, x, y, image.Pixels, delay));
            }
        }

        return frames;
    }

    /// <summary>Remove a mão de um tema existente (usado ao desligar o cursor de link).</summary>
    public static void RemoveHand(string themeDirectory)
    {
        var cursors = Path.Combine(themeDirectory, "cursors");
        if (Directory.Exists(cursors)) RemoveCursor(cursors, HandAliases);
    }

    private static void RemoveCursor(string cursors, IEnumerable<string> names)
    {
        foreach (var name in names)
        {
            try
            {
                var path = Path.Combine(cursors, name);
                if (File.Exists(path)) File.Delete(path);
            }
            catch
            {
                // Se o arquivo estiver em uso, o proximo Apply tenta de novo.
            }
        }
    }

    public static string SanitizeInherits(string? inherits)
    {
        if (string.IsNullOrWhiteSpace(inherits)) return "Adwaita";
        if (inherits.Contains('\n') || inherits.Contains('\r') ||
            inherits.Contains(':') || inherits.Contains(';')) return "Adwaita";
        if (inherits.StartsWith("PegasusCursor", StringComparison.Ordinal)) return "Adwaita";
        return inherits.Trim();
    }

    /// <summary>
    /// Copia o tema para ~/.icons tambem: o libXcursor procura ali, enquanto
    /// GTK/KDE modernos leem ~/.local/share/icons.
    /// </summary>
    public static void CopyToLegacyPath(string themeDirectory)
    {
        try
        {
            var legacyRoot = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".icons");
            Directory.CreateDirectory(legacyRoot);

            var destination = Path.Combine(legacyRoot, Path.GetFileName(themeDirectory));
            var info = new DirectoryInfo(destination);
            if (info.LinkTarget is not null)
            {
                info.Delete();
            }
            else if (info.Exists)
            {
                info.Delete(recursive: true);
            }

            try
            {
                // Um link para o tema real evita duplicar os frames do Rainbow.
                Directory.CreateSymbolicLink(destination, themeDirectory);
            }
            catch
            {
                CopyDirectory(themeDirectory, destination);
            }
        }
        catch
        {
            // O tema continua disponivel em ~/.local/share/icons.
        }
    }

    private static void CopyDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);

        foreach (var directory in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(source, directory);
            Directory.CreateDirectory(Path.Combine(destination, relative));
        }

        foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(source, file);
            File.Copy(file, Path.Combine(destination, relative), overwrite: true);
        }
    }
}
