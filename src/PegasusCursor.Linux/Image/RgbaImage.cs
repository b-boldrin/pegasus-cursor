using System.Drawing;

namespace PegasusCursor.Linux;

/// <summary>Imagem RGBA (alpha reto) usada para gerar o cursor e a previa.</summary>
internal sealed class RgbaImage
{
    public RgbaImage(int width, int height, byte[] pixels)
    {
        Width = width;
        Height = height;
        Pixels = pixels;
    }

    public int Width { get; }

    public int Height { get; }

    public byte[] Pixels { get; }

    public Color PixelAt(int x, int y)
    {
        var i = (y * Width + x) * 4;
        return Color.FromArgb(Pixels[i], Pixels[i + 1], Pixels[i + 2], Pixels[i + 3]);
    }
}
