using System.Drawing;
using System.Text;
using PegasusCursor.Core;

namespace PegasusCursor.Linux;

/// <summary>Confere o .cursor gerado lendo o arquivo de volta (usado pelo --self-test).</summary>
internal static class ThemeVerifier
{
    private sealed record Entry(uint Type, uint Subtype, uint Position);

    private sealed record ImageInfo(
        int Size,
        int Width,
        int Height,
        int HotspotX,
        int HotspotY,
        uint Delay,
        Color? SolidColor);

    public static bool Verify(string themeDirectory, AppConfig config, out string report)
    {
        var lines = new List<string>();
        var ok = true;

        void Check(bool condition, string message)
        {
            lines.Add($"{(condition ? "ok" : "falhou")}: {message}");
            if (!condition) ok = false;
        }

        var index = Path.Combine(themeDirectory, "index.theme");
        Check(File.Exists(index), "index.theme existe");
        if (File.Exists(index))
        {
            var text = File.ReadAllText(index);
            Check(text.Contains("Inherits="), "index.theme tem Inherits");
        }

        var cursors = Path.Combine(themeDirectory, "cursors");
        Check(!File.Exists(Path.Combine(cursors, "hand1")), "cursors/hand1 nao e sobrescrito");

        var expectedFrames = config.Rainbow ? ThemeWriter.RainbowFrames : 1;
        var delay = config.Rainbow ? ThemeWriter.FrameDelayMs(config.RainbowSpeed) : 0u;

        VerifyCursor(
            themeDirectory,
            "left_ptr",
            ThemeWriter.ArrowAliases,
            ArtMetrics.ArrowHotspotX,
            ArtMetrics.ArrowHotspotY,
            AppConfig.ParseColor(config.Color),
            expectedFrames,
            delay,
            config.Rainbow,
            Check);

        VerifyCursor(
            themeDirectory,
            "pointer",
            ThemeWriter.HandAliases,
            ArtMetrics.HandHotspotX,
            ArtMetrics.HandHotspotY,
            AppConfig.ParseColor(config.Color),
            expectedFrames,
            delay,
            config.Rainbow,
            Check,
            required: config.PointerEnabled);

        report = string.Join(Environment.NewLine, lines);
        return ok;
    }

    private static void VerifyCursor(
        string themeDirectory,
        string primaryName,
        IReadOnlyList<string> aliases,
        double hotspotX,
        double hotspotY,
        Color expectedColor,
        int expectedFrames,
        uint expectedDelay,
        bool rainbow,
        Action<bool, string> check,
        bool required = true)
    {
        var cursors = Path.Combine(themeDirectory, "cursors");
        var path = Path.Combine(cursors, primaryName);

        if (!required)
        {
            foreach (var name in aliases)
            {
                check(!File.Exists(Path.Combine(cursors, name)), $"cursors/{name} removido");
            }

            return;
        }

        check(Resolves(path), $"cursors/{primaryName} existe");
        if (!Resolves(path)) return;

        foreach (var alias in aliases)
        {
            if (string.Equals(alias, primaryName, StringComparison.Ordinal)) continue;
            var aliasPath = Path.Combine(cursors, alias);
            check(Resolves(aliasPath), $"cursors/{alias} aponta para arquivo existente");
        }

        var (entries, images) = ReadCursor(path);
        check(images.Count == ThemeWriter.Sizes.Length * expectedFrames,
            $"{primaryName}: {images.Count} frames (esperado {ThemeWriter.Sizes.Length * expectedFrames})");
        check(entries.All(entry => ThemeWriter.Sizes.Contains((int)entry.Subtype)),
            $"{primaryName}: subtypes do TOC conhecidos");
        check(entries.Select(entry => entry.Position).Distinct().Count() == entries.Count,
            $"{primaryName}: offsets do TOC unicos");

        foreach (var size in ThemeWriter.Sizes)
        {
            var sizeFrames = images.Where(image => image.Size == size).ToList();
            check(sizeFrames.Count == expectedFrames, $"{primaryName} {size}px: {sizeFrames.Count} frames");

            var hotspot = (
                ArtMetrics.Scale(hotspotX, size),
                ArtMetrics.Scale(hotspotY, size));

            check(sizeFrames.All(frame =>
                    frame.Width == size && frame.Height == size &&
                    frame.HotspotX == hotspot.Item1 && frame.HotspotY == hotspot.Item2),
                $"{primaryName} {size}px: dimensoes e hot spot");

            check(sizeFrames.All(frame => frame.Delay == expectedDelay),
                $"{primaryName} {size}px: delay {expectedDelay} ms");

            var colors = sizeFrames
                .Select(frame => frame.SolidColor)
                .Where(color => color is not null)
                .Select(color => color!.Value.ToArgb())
                .Distinct()
                .Count();

            if (rainbow)
            {
                check(colors == expectedFrames,
                    $"{primaryName} {size}px: {colors} cores distintas (esperado {expectedFrames})");
            }
            else
            {
                check(sizeFrames.All(frame => frame.SolidColor == expectedColor),
                    $"{primaryName} {size}px: cor aplicada");
            }
        }

        check(images.All(image => image.Width == image.Height && image.Width == image.Size),
            $"{primaryName}: imagens quadradas");
    }

    /// <summary>
    /// File.Exists retorna true para symlink quebrado; aqui seguimos o link e
    /// confirmamos que o alvo existe.
    /// </summary>
    private static bool Resolves(string path)
    {
        if (!File.Exists(path)) return false;

        try
        {
            var info = new FileInfo(path);
            if (info.LinkTarget is null) return info.Length > 0;

            var resolved = Path.GetFullPath(Path.Combine(info.DirectoryName!, info.LinkTarget));
            return File.Exists(resolved) && new FileInfo(resolved).Length > 0;
        }
        catch
        {
            return false;
        }
    }

    private static (List<Entry> Entries, List<ImageInfo> Images) ReadCursor(string path)
    {
        using var stream = File.OpenRead(path);
        using var reader = new BinaryReader(stream, Encoding.ASCII);

        if (new string(reader.ReadChars(4)) != "Xcur") throw new InvalidDataException("magic Xcur");
        if (reader.ReadUInt32() != 16) throw new InvalidDataException("cabecalho");
        if (reader.ReadUInt32() != 0x00010000) throw new InvalidDataException("versao");
        var tocCount = reader.ReadUInt32();

        var entries = new List<Entry>((int)tocCount);
        for (var i = 0; i < tocCount; i++)
        {
            entries.Add(new Entry(reader.ReadUInt32(), reader.ReadUInt32(), reader.ReadUInt32()));
        }

        var images = new List<ImageInfo>((int)tocCount);
        foreach (var entry in entries)
        {
            if (entry.Type != 0xfffd0002) throw new InvalidDataException("entrada nao e imagem");
            if (entry.Position >= stream.Length) throw new InvalidDataException("offset fora do arquivo");

            stream.Position = entry.Position;
            var header = reader.ReadUInt32();
            var type = reader.ReadUInt32();
            var subtype = reader.ReadUInt32();
            var version = reader.ReadUInt32();
            var width = reader.ReadUInt32();
            var height = reader.ReadUInt32();
            var xhot = reader.ReadUInt32();
            var yhot = reader.ReadUInt32();
            var delay = reader.ReadUInt32();

            if (header != 36 || type != 0xfffd0002 || version != 1) throw new InvalidDataException("chunk invalido");
            if (entry.Subtype != subtype) throw new InvalidDataException("subtype do TOC difere do chunk");

            Color? solid = null;
            for (var i = 0; i < (int)(width * height); i++)
            {
                var pixel = reader.ReadUInt32();
                var alpha = (byte)(pixel >> 24);
                var r = (byte)(pixel >> 16);
                var g = (byte)(pixel >> 8);
                var b = (byte)pixel;

                if (r > alpha || g > alpha || b > alpha)
                {
                    throw new InvalidDataException("alpha nao premultiplicado");
                }

                if (solid is null && alpha == 255)
                {
                    solid = Color.FromArgb(r, g, b);
                }
            }

            images.Add(new ImageInfo((int)subtype, (int)width, (int)height,
                (int)xhot, (int)yhot, delay, solid));
        }

        return (entries, images);
    }
}
