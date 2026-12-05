using System.Drawing;

namespace PegasusCursor.Linux;

internal static class ThemeWriter
{
    public static readonly int[] Sizes = { 24, 32, 48, 64 };

    private static readonly string[] Aliases =
    {
        "default", "arrow", "top_left_arrow",
    };

    public static void Write(string themeDirectory, RgbaImage art, Color color, string inherits)
    {
        var cursors = Path.Combine(themeDirectory, "cursors");
        Directory.CreateDirectory(cursors);

        var frames = new List<XcursorFrame>(Sizes.Length);
        foreach (var size in Sizes)
        {
            var image = PegasusImage.Render(art, color, size);
            var hotspot = (int)Math.Round(3.0 * size / 32.0);
            frames.Add(new XcursorFrame(size, size, size, hotspot, hotspot, image.Pixels));
        }

        var leftPtr = Path.Combine(cursors, "left_ptr");
        XcursorWriter.Write(leftPtr, frames);

        foreach (var alias in Aliases)
        {
            var destination = Path.Combine(cursors, alias);
            File.Copy(leftPtr, destination, overwrite: true);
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

            var destination = Path.Combine(legacyRoot, Path.GetFileName(themeDirectory));
            var info = new DirectoryInfo(destination);
            if (info.Exists)
            {
                if (info.LinkTarget is not null) info.Delete();
                else info.Delete(recursive: true);
            }

            CopyDirectory(themeDirectory, destination);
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
