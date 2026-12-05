using System.Drawing;
using System.Text;

namespace PegasusCursor.Linux;

/// <summary>Confere o .cursor gerado lendo o arquivo de volta (usado pelo --self-test).</summary>
internal static class ThemeVerifier
{
    public static bool Verify(string themeDirectory, Color color, out string report)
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

        var cursorPath = Path.Combine(themeDirectory, "cursors", "left_ptr");
        Check(File.Exists(cursorPath), "cursors/left_ptr existe");
        Check(File.Exists(Path.Combine(themeDirectory, "cursors", "default")), "cursors/default existe");

        if (!File.Exists(cursorPath))
        {
            report = string.Join(Environment.NewLine, lines);
            return false;
        }

        using var stream = File.OpenRead(cursorPath);
        using var reader = new BinaryReader(stream, Encoding.ASCII);
        Check(new string(reader.ReadChars(4)) == "Xcur", "magic Xcur");
        Check(reader.ReadUInt32() == 16, "cabecalho de 16 bytes");
        Check(reader.ReadUInt32() == 0x00010000, "versao do arquivo");
        var tocCount = reader.ReadUInt32();

        var entries = new List<(uint Type, uint Subtype, uint Position)>();
        for (var i = 0; i < tocCount; i++)
        {
            entries.Add((reader.ReadUInt32(), reader.ReadUInt32(), reader.ReadUInt32()));
        }

        Check(tocCount == ThemeWriter.Sizes.Length, "uma imagem por tamanho");
        Check(entries.All(e => e.Type == 0xfffd0002), "entradas sao imagens");
        Check(entries.All(e => e.Position < stream.Length), "offsets dentro do arquivo");

        foreach (var size in ThemeWriter.Sizes)
        {
            var entry = entries.FirstOrDefault(e => e.Subtype == size);
            Check(entry.Type == 0xfffd0002, $"tamanho {size} presente");
            if (entry.Type != 0xfffd0002) continue;

            stream.Position = entry.Position;
            var header = reader.ReadUInt32();
            var type = reader.ReadUInt32();
            var subtype = reader.ReadUInt32();
            var version = reader.ReadUInt32();
            var width = reader.ReadUInt32();
            var height = reader.ReadUInt32();
            var hotspotX = reader.ReadUInt32();
            var hotspotY = reader.ReadUInt32();
            _ = reader.ReadUInt32(); // delay

            Check(header == 36, $"{size}: cabecalho de imagem");
            Check(type == 0xfffd0002 && subtype == size && version == 1, $"{size}: tipo/subtipo/versao");
            Check(width == (uint)size && height == (uint)size, $"{size}: dimensoes");

            var expectedHotspot = (uint)Math.Round(3.0 * size / 32.0);
            Check(hotspotX == expectedHotspot && hotspotY == expectedHotspot, $"{size}: hot spot");

            var count = (int)(width * height);
            var foundColor = false;
            var premultipliedOk = true;
            for (var i = 0; i < count; i++)
            {
                var pixel = reader.ReadUInt32();
                var alpha = (byte)(pixel >> 24);
                var r = (byte)(pixel >> 16);
                var g = (byte)(pixel >> 8);
                var b = (byte)pixel;

                if (r > alpha || g > alpha || b > alpha) premultipliedOk = false;
                if (alpha == 255 && r == color.R && g == color.G && b == color.B) foundColor = true;
            }

            Check(premultipliedOk, $"{size}: alpha premultiplicado");
            Check(foundColor, $"{size}: cor aplicada");
        }

        report = string.Join(Environment.NewLine, lines);
        return ok;
    }
}
