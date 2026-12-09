using System.Text;

namespace PegasusCursor.Linux;

/// <summary>
/// Um frame de cursor. O delay, em milissegundos, permite animação: vários
/// frames com o mesmo <see cref="NominalSize"/> formam um ciclo.
/// </summary>
internal sealed record XcursorFrame(
    int NominalSize,
    int Width,
    int Height,
    int HotspotX,
    int HotspotY,
    byte[] Rgba,
    uint DelayMs = 0);

/// <summary>Escreve arquivos .cursor no formato Xcursor usado pelo Linux.</summary>
internal static class XcursorWriter
{
    private const uint ImageType = 0xfffd0002;
    private const uint ImageVersion = 1;
    private const uint FileVersion = 0x00010000;
    private const uint FileHeaderLength = 16;
    private const uint TocLength = 12;
    private const uint ImageHeaderLength = 36;

    public static void Write(string path, IReadOnlyList<XcursorFrame> frames)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);

        var chunks = frames.Select(BuildChunk).ToList();
        var offset = FileHeaderLength + (uint)(frames.Count * TocLength);

        using var stream = File.Create(path);
        using var writer = new BinaryWriter(stream, Encoding.ASCII);

        writer.Write(Encoding.ASCII.GetBytes("Xcur"));
        writer.Write(FileHeaderLength);
        writer.Write(FileVersion);
        writer.Write((uint)frames.Count);

        for (var i = 0; i < frames.Count; i++)
        {
            writer.Write(ImageType);
            writer.Write((uint)frames[i].NominalSize);
            writer.Write(offset);
            offset += (uint)chunks[i].Length;
        }

        foreach (var chunk in chunks)
        {
            writer.Write(chunk);
        }
    }

    private static byte[] BuildChunk(XcursorFrame frame)
    {
        using var memory = new MemoryStream();
        using var writer = new BinaryWriter(memory, Encoding.ASCII);

        writer.Write(ImageHeaderLength);
        writer.Write(ImageType);
        writer.Write((uint)frame.NominalSize);
        writer.Write(ImageVersion);
        writer.Write((uint)frame.Width);
        writer.Write((uint)frame.Height);
        writer.Write((uint)frame.HotspotX);
        writer.Write((uint)frame.HotspotY);
        writer.Write(frame.DelayMs); // 0 = frame unico; > 0 = animacao

        var pixels = frame.Rgba;
        for (var i = 0; i < pixels.Length; i += 4)
        {
            var alpha = pixels[i + 3];
            // Xcursor usa ARGB premultiplicado.
            var r = (uint)(pixels[i] * alpha / 255);
            var g = (uint)(pixels[i + 1] * alpha / 255);
            var b = (uint)(pixels[i + 2] * alpha / 255);
            writer.Write(((uint)alpha << 24) | (r << 16) | (g << 8) | b);
        }

        return memory.ToArray();
    }
}
