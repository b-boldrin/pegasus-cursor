using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;

namespace PegasusCursor;

/// <summary>Carrega a arte do Pegasus e gera as versões coloridas.</summary>
internal static class PegasusArt
{
    private const string ArrowResourceName = "PegasusCursor.pegasus.png";
    private const string HandResourceName = "PegasusCursor.pegasus-hand.png";

    public static Bitmap Load() => LoadResource(ArrowResourceName, "Pegasus");

    /// <summary>Arte da mão usada no cursor de link (pointer/hand).</summary>
    public static Bitmap LoadHand() => LoadResource(HandResourceName, "mão");

    private static Bitmap LoadResource(string resourceName, string label)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)
                           ?? throw new InvalidOperationException($"Arte do {label} nao encontrada no executavel.");

        using var raw = new Bitmap(stream);
        var copy = new Bitmap(raw.Width, raw.Height, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(copy))
        {
            graphics.CompositingMode = CompositingMode.SourceCopy;
            graphics.DrawImage(raw, 0, 0, raw.Width, raw.Height);
        }

        return copy;
    }

    /// <summary>Desenha a arte no tamanho pedido e pinta apenas os pixels opacos com a cor.</summary>
    public static Bitmap Render(Bitmap art, Color color, int size)
    {
        var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.Transparent);
            graphics.CompositingMode = CompositingMode.SourceCopy;
            graphics.CompositingQuality = CompositingQuality.HighQuality;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.SmoothingMode = SmoothingMode.HighQuality;
            graphics.DrawImage(art, new Rectangle(0, 0, size, size));
        }

        Tint(bitmap, color);
        return bitmap;
    }

    private static void Tint(Bitmap bitmap, Color color)
    {
        var data = bitmap.LockBits(
            new Rectangle(0, 0, bitmap.Width, bitmap.Height),
            ImageLockMode.ReadWrite,
            PixelFormat.Format32bppArgb);

        try
        {
            var length = Math.Abs(data.Stride) * bitmap.Height;
            var buffer = new byte[length];
            Marshal.Copy(data.Scan0, buffer, 0, length);

            for (var i = 0; i < length; i += 4)
            {
                if (buffer[i + 3] == 0) continue;
                buffer[i] = color.B;
                buffer[i + 1] = color.G;
                buffer[i + 2] = color.R;
            }

            Marshal.Copy(buffer, 0, data.Scan0, length);
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
    }

    /// <summary>Icone do app/bandeja: disco escuro com a asa na cor atual.</summary>
    public static Icon CreateAppIcon(Bitmap art, Color color, int size, out IntPtr handle)
    {
        using var canvas = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(canvas))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Color.Transparent);

            using (var background = new SolidBrush(Color.FromArgb(255, 13, 17, 23)))
            {
                graphics.FillEllipse(background, 0.5f, 0.5f, size - 1.5f, size - 1.5f);
            }

            using (var border = new Pen(Color.FromArgb(255, 48, 54, 61), Math.Max(1f, size / 22f)))
            {
                graphics.DrawEllipse(border, 0.5f, 0.5f, size - 1.5f, size - 1.5f);
            }

            var inner = Math.Max(8, (int)Math.Round(size * 0.64));
            using var wing = Render(art, color, inner);
            graphics.DrawImage(wing, (size - inner) / 2, (size - inner) / 2, inner, inner);
        }

        handle = canvas.GetHicon();
        return Icon.FromHandle(handle);
    }
}
