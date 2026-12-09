using System.Drawing;
using System.Reflection;
using StbImageSharp;

namespace PegasusCursor.Linux;

/// <summary>
/// Decodifica a arte do Pegasus, redimensiona e pinta os pixels opacos.
/// A arte e branca, entao a interpolacao so precisa cuidar do canal alpha.
/// </summary>
internal static class PegasusImage
{
    private const string ResourceName = "PegasusCursor.Linux.pegasus.png";
    private const string HandResourceName = "PegasusCursor.Linux.pegasus-hand.png";

    public static RgbaImage LoadArt() => Load(ResourceName, "Pegasus");

    /// <summary>Arte da mão usada no cursor de link (pointer/hand).</summary>
    public static RgbaImage LoadHandArt() => Load(HandResourceName, "mão");

    private static RgbaImage Load(string resource, string label)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource)
                           ?? throw new InvalidOperationException($"Arte do {label} nao encontrada.");

        var image = ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha)
                    ?? throw new InvalidOperationException($"Nao foi possivel decodificar a arte do {label}.");

        return new RgbaImage(image.Width, image.Height, image.Data);
    }

    /// <summary>Gera a arte no tamanho pedido, com a cor aplicada.</summary>
    public static RgbaImage Render(RgbaImage art, Color color, int size)
    {
        var scaled = Scale(art, size);
        Tint(scaled, color);
        return scaled;
    }

    public static Stream OpenIconStream() =>
        Assembly.GetExecutingAssembly().GetManifestResourceStream("PegasusCursor.Linux.icon.png")
        ?? throw new InvalidOperationException("Icone nao encontrado.");

    private static void Tint(RgbaImage image, Color color)
    {
        var pixels = image.Pixels;
        for (var i = 0; i < pixels.Length; i += 4)
        {
            if (pixels[i + 3] == 0) continue;
            pixels[i] = color.R;
            pixels[i + 1] = color.G;
            pixels[i + 2] = color.B;
        }
    }

    private static RgbaImage Scale(RgbaImage source, int size)
    {
        if (size == source.Width && size == source.Height) return Clone(source);
        return size < source.Width
            ? Downscale(source, size)
            : Upscale(source, size);
    }

    private static RgbaImage Clone(RgbaImage source) =>
        new(source.Width, source.Height, (byte[])source.Pixels.Clone());

    /// <summary>Media por area: nitida para reduzir 64 para 32/24 e sem serrilhado.</summary>
    private static RgbaImage Downscale(RgbaImage source, int size)
    {
        var destination = new RgbaImage(size, size, new byte[size * size * 4]);
        var factor = (double)source.Width / size;

        for (var y = 0; y < size; y++)
        {
            var sourceY0 = y * factor;
            var sourceY1 = (y + 1) * factor;

            for (var x = 0; x < size; x++)
            {
                var sourceX0 = x * factor;
                var sourceX1 = (x + 1) * factor;

                double alpha = 0;
                double area = 0;

                for (var sy = (int)Math.Floor(sourceY0); sy < Math.Ceiling(sourceY1); sy++)
                {
                    if (sy < 0 || sy >= source.Height) continue;
                    var overlapY = Math.Min(sourceY1, sy + 1) - Math.Max(sourceY0, sy);
                    if (overlapY <= 0) continue;

                    for (var sx = (int)Math.Floor(sourceX0); sx < Math.Ceiling(sourceX1); sx++)
                    {
                        if (sx < 0 || sx >= source.Width) continue;
                        var overlapX = Math.Min(sourceX1, sx + 1) - Math.Max(sourceX0, sx);
                        if (overlapX <= 0) continue;

                        var weight = overlapX * overlapY;
                        alpha += source.Pixels[(sy * source.Width + sx) * 4 + 3] * weight;
                        area += weight;
                    }
                }

                var index = (y * size + x) * 4;
                destination.Pixels[index] = 255;
                destination.Pixels[index + 1] = 255;
                destination.Pixels[index + 2] = 255;
                destination.Pixels[index + 3] = area > 0
                    ? (byte)Math.Round(Math.Clamp(alpha / area, 0, 255))
                    : (byte)0;
            }
        }

        return destination;
    }

    /// <summary>Bilinear no alpha, para previas maiores que a arte original.</summary>
    private static RgbaImage Upscale(RgbaImage source, int size)
    {
        var destination = new RgbaImage(size, size, new byte[size * size * 4]);
        var scaleX = (double)source.Width / size;
        var scaleY = (double)source.Height / size;

        for (var y = 0; y < size; y++)
        {
            var sourceY = (y + 0.5) * scaleY - 0.5;
            var y0 = Math.Clamp((int)Math.Floor(sourceY), 0, source.Height - 1);
            var y1 = Math.Clamp(y0 + 1, 0, source.Height - 1);
            var fy = sourceY - Math.Floor(sourceY);

            for (var x = 0; x < size; x++)
            {
                var sourceX = (x + 0.5) * scaleX - 0.5;
                var x0 = Math.Clamp((int)Math.Floor(sourceX), 0, source.Width - 1);
                var x1 = Math.Clamp(x0 + 1, 0, source.Width - 1);
                var fx = sourceX - Math.Floor(sourceX);

                var a00 = source.Pixels[(y0 * source.Width + x0) * 4 + 3];
                var a10 = source.Pixels[(y0 * source.Width + x1) * 4 + 3];
                var a01 = source.Pixels[(y1 * source.Width + x0) * 4 + 3];
                var a11 = source.Pixels[(y1 * source.Width + x1) * 4 + 3];

                var top = a00 + (a10 - a00) * fx;
                var bottom = a01 + (a11 - a01) * fx;
                var alpha = top + (bottom - top) * fy;

                var index = (y * size + x) * 4;
                destination.Pixels[index] = 255;
                destination.Pixels[index + 1] = 255;
                destination.Pixels[index + 2] = 255;
                destination.Pixels[index + 3] = (byte)Math.Round(Math.Clamp(alpha, 0, 255));
            }
        }

        return destination;
    }
}
