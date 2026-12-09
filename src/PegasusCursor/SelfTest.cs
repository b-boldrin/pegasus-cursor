using System.Drawing;
using PegasusCursor.Core;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace PegasusCursor;

/// <summary>Modos de linha de comando usados para testar o app e gerar imagens.</summary>
internal static class SelfTest
{
    public static bool TryRun(string[] args, out int exitCode)
    {
        exitCode = 0;
        if (args.Length == 0) return false;

        switch (args[0])
        {
            case "--self-test":
                exitCode = RunSelfTest();
                return true;
            case "--render":
                exitCode = Render(args);
                return true;
            default:
                return false;
        }
    }

    private static int RunSelfTest()
    {
        var report = new List<string>();
        var log = Path.Combine(Path.GetTempPath(), "pegasus-selftest.txt");

        try
        {
            using var art = PegasusArt.Load();
            using var handArt = PegasusArt.LoadHand();
            report.Add($"arte: {art.Width}x{art.Height}, mao: {handArt.Width}x{handArt.Height}");

            var tint = Color.FromArgb(0x58, 0xa6, 0xff);
            using var bitmap = PegasusArt.Render(art, tint, 32);
            using var handBitmap = PegasusArt.Render(handArt, tint, 32);
            report.Add($"render: {bitmap.Width}x{bitmap.Height}");

            var tinted = ContainsTint(bitmap, tint) && ContainsTint(handBitmap, tint);
            report.Add($"cor aplicada: {tinted}");

            var handHotspot = handBitmap.GetPixel(
                ArtMetrics.Scale(ArtMetrics.HandHotspotX, 32),
                ArtMetrics.Scale(ArtMetrics.HandHotspotY, 32));
            var handHotspotInk = handHotspot.A > 0;
            report.Add($"hotspot da mao com tinta: {handHotspotInk}");

            // Em CI/sessao sem desktop interativo nao existe cursor de sistema para
            // trocar; nesse caso o teste valida so a arte e a renderizacao.
            var interactive = Environment.UserInteractive;
            report.Add($"desktop interativo: {interactive}");

            var applied = false;
            var handApplied = false;
            var restored = true;

            if (interactive)
            {
                var cursor = NativeMethods.CreateCursorHandle(
                    bitmap,
                    ArtMetrics.Scale(ArtMetrics.ArrowHotspotX, 32),
                    ArtMetrics.Scale(ArtMetrics.ArrowHotspotY, 32));
                report.Add($"hicon: 0x{cursor.ToInt64():X}");

                if (cursor == IntPtr.Zero) return 11;

                try
                {
                    applied = NativeMethods.ApplyCursor(cursor);
                    report.Add($"set-system-cursor: {applied}");
                }
                finally
                {
                    if (!applied) NativeMethods.DestroyIcon(cursor);
                }

                var handCursor = NativeMethods.CreateCursorHandle(
                    handBitmap,
                    ArtMetrics.Scale(ArtMetrics.HandHotspotX, 32),
                    ArtMetrics.Scale(ArtMetrics.HandHotspotY, 32));
                report.Add($"hicon mao: 0x{handCursor.ToInt64():X}");

                if (handCursor == IntPtr.Zero) return 11;

                try
                {
                    handApplied = NativeMethods.ApplyHandCursor(handCursor);
                    report.Add($"set-hand-cursor: {handApplied}");
                }
                finally
                {
                    if (!handApplied) NativeMethods.DestroyIcon(handCursor);
                }

                restored = NativeMethods.RestoreSystemCursors();
                report.Add($"restore: {restored}");
            }

            File.WriteAllLines(log, report);
            return tinted && handHotspotInk && (!interactive || (applied && handApplied && restored))
                ? 0
                : 11;
        }
        catch (Exception ex)
        {
            report.Add("erro: " + ex);
            File.WriteAllLines(log, report);
            return 12;
        }
    }

    private static bool ContainsTint(Bitmap bitmap, Color expected)
    {
        var data = bitmap.LockBits(
            new Rectangle(0, 0, bitmap.Width, bitmap.Height),
            ImageLockMode.ReadOnly,
            PixelFormat.Format32bppArgb);

        try
        {
            var length = Math.Abs(data.Stride) * bitmap.Height;
            var buffer = new byte[length];
            Marshal.Copy(data.Scan0, buffer, 0, length);

            for (var i = 0; i < length; i += 4)
            {
                if (buffer[i + 3] < 200) continue;
                if (buffer[i] == expected.B && buffer[i + 1] == expected.G && buffer[i + 2] == expected.R)
                {
                    return true;
                }
            }

            return false;
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
    }

    private static int Render(string[] args)
    {
        string? output = null;
        var color = Color.White;
        var size = 64;
        var hand = false;

        for (var i = 1; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--hand":
                    hand = true;
                    break;
                case "--color":
                    if (i + 1 < args.Length) color = AppConfig.ParseColor(args[++i]);
                    break;
                case "--size":
                    if (i + 1 < args.Length && int.TryParse(args[++i], out var parsed))
                    {
                        size = Math.Clamp(parsed, 8, 512);
                    }
                    break;
                default:
                    output = args[i];
                    break;
            }
        }

        if (output is null) return 2;

        using var art = hand ? PegasusArt.LoadHand() : PegasusArt.Load();
        using var bitmap = PegasusArt.Render(art, color, size);
        bitmap.Save(Path.GetFullPath(output), ImageFormat.Png);
        return 0;
    }
}
