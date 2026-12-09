using System.ComponentModel;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace PegasusCursor;

/// <summary>
/// Chamadas Win32 usadas para trocar o cursor do sistema. O Windows nao oferece
/// uma API de cursor por aplicativo, entao o Pegasus substitui o cursor OCR_NORMAL
/// (a seta) da sessao inteira, como fazem os apps de cursor personalizado.
/// </summary>
internal static class NativeMethods
{
    public const uint OcrNormal = 32512;
    public const uint OcrHand = 32649;
    public const uint SpiSetCursors = 0x0057;
    public const uint SpifSendChange = 0x02;
    public const int SmCxCursor = 13;

    [StructLayout(LayoutKind.Sequential)]
    private struct IconInfo
    {
        [MarshalAs(UnmanagedType.Bool)] public bool IsIcon;
        public int HotspotX;
        public int HotspotY;
        public IntPtr MaskBitmap;
        public IntPtr ColorBitmap;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfoHeader
    {
        public int Size;
        public int Width;
        public int Height;
        public short Planes;
        public short BitCount;
        public int Compression;
        public int SizeImage;
        public int XPelsPerMeter;
        public int YPelsPerMeter;
        public int ColorsUsed;
        public int ColorsImportant;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RgbQuad
    {
        public byte Blue;
        public byte Green;
        public byte Red;
        public byte Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfo
    {
        public BitmapInfoHeader Header;
        public RgbQuad Colors;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetSystemCursor(IntPtr cursor, uint id);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint param, IntPtr value, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr CreateIconIndirect(ref IconInfo info);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool DestroyIcon(IntPtr icon);

    [DllImport("user32.dll")]
    public static extern int GetSystemMetrics(int index);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern IntPtr CreateDIBSection(
        IntPtr deviceContext,
        ref BitmapInfo info,
        uint usage,
        out IntPtr bits,
        IntPtr section,
        uint offset);

    [DllImport("gdi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr handle);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    /// <summary>Barra de titulo escura no Windows 10/11.</summary>
    public static void UseDarkTitleBar(IntPtr window)
    {
        var enabled = 1;
        if (DwmSetWindowAttribute(window, 20, ref enabled, sizeof(int)) != 0)
        {
            DwmSetWindowAttribute(window, 19, ref enabled, sizeof(int));
        }
    }

    /// <summary>Cria um HICON 32bpp a partir do bitmap, com o hot spot informado.</summary>
    public static IntPtr CreateCursorHandle(Bitmap bitmap, int hotspotX, int hotspotY)
    {
        var width = bitmap.Width;
        var height = bitmap.Height;

        var header = new BitmapInfoHeader
        {
            Size = Marshal.SizeOf<BitmapInfoHeader>(),
            Width = width,
            Height = -height, // top-down, igual ao buffer do GDI+
            Planes = 1,
            BitCount = 32,
            Compression = 0, // BI_RGB
            SizeImage = width * height * 4,
        };

        var colorInfo = new BitmapInfo { Header = header };
        var colorBitmap = CreateDIBSection(IntPtr.Zero, ref colorInfo, 0, out var colorBits, IntPtr.Zero, 0);
        if (colorBitmap == IntPtr.Zero) throw new Win32Exception();

        try
        {
            var pixels = bitmap.LockBits(
                new Rectangle(0, 0, width, height),
                ImageLockMode.ReadOnly,
                PixelFormat.Format32bppArgb);

            try
            {
                var row = new byte[width * 4];
                for (var y = 0; y < height; y++)
                {
                    Marshal.Copy(IntPtr.Add(pixels.Scan0, y * pixels.Stride), row, 0, row.Length);
                    Marshal.Copy(row, 0, IntPtr.Add(colorBits, y * row.Length), row.Length);
                }
            }
            finally
            {
                bitmap.UnlockBits(pixels);
            }

            // Mascara AND: irrelevante para cursores 32bpp (o alpha manda), mas
            // precisa existir e ficar zerada.
            var maskHeader = header;
            maskHeader.BitCount = 1;
            maskHeader.SizeImage = (width + 31) / 32 * 4 * height;

            var maskInfo = new BitmapInfo { Header = maskHeader };
            var maskBitmap = CreateDIBSection(IntPtr.Zero, ref maskInfo, 0, out var maskBits, IntPtr.Zero, 0);
            if (maskBitmap == IntPtr.Zero) throw new Win32Exception();

            try
            {
                Marshal.Copy(new byte[maskHeader.SizeImage], 0, maskBits, maskHeader.SizeImage);

                var info = new IconInfo
                {
                    IsIcon = false,
                    HotspotX = hotspotX,
                    HotspotY = hotspotY,
                    MaskBitmap = maskBitmap,
                    ColorBitmap = colorBitmap,
                };

                var icon = CreateIconIndirect(ref info);
                if (icon == IntPtr.Zero) throw new Win32Exception();
                return icon;
            }
            finally
            {
                DeleteObject(maskBitmap);
            }
        }
        finally
        {
            DeleteObject(colorBitmap);
        }
    }

    /// <summary>Troca a seta do sistema. Em caso de sucesso o handle e consumido pela API.</summary>
    public static bool ApplyCursor(IntPtr icon) => SetSystemCursor(icon, OcrNormal);

    /// <summary>Troca a mão (cursor de link). Em caso de sucesso o handle e consumido pela API.</summary>
    public static bool ApplyHandCursor(IntPtr icon) => SetSystemCursor(icon, OcrHand);

    /// <summary>Recarrega o esquema de cursores atual do Windows.</summary>
    public static bool RestoreSystemCursors() =>
        SystemParametersInfo(SpiSetCursors, 0, IntPtr.Zero, SpifSendChange);

    public static int CursorSize => Math.Clamp(GetSystemMetrics(SmCxCursor), 16, 256);
}
