using System.Drawing;
using System.Globalization;

namespace PegasusCursor.Core;

/// <summary>Preferencias compartilhadas entre o app do Windows e o app do Linux.</summary>
public sealed class AppConfig
{
    public const string DefaultColor = "#e6edf3";

    public bool Enabled { get; set; } = true;

    /// <summary>Cor base, usada quando o Rainbow Mode esta desligado.</summary>
    public string Color { get; set; } = DefaultColor;

    public bool Rainbow { get; set; } = true;

    /// <summary>Graus de matiz por segundo (padrão: 30).</summary>
    public int RainbowSpeed { get; set; } = 30;

    /// <summary>Aplica a arte da mão no cursor de link (pointer/hand).</summary>
    public bool PointerEnabled { get; set; } = true;

    public bool StartWithSystem { get; set; }

    public bool RestoreOnExit { get; set; } = true;

    public AppConfig Clone() => (AppConfig)MemberwiseClone();

    public void Normalize()
    {
        Color = ToHex(ParseColor(Color));
        RainbowSpeed = Math.Clamp(RainbowSpeed, 5, 240);
    }

    public static Color ParseColor(string? value) =>
        TryParseColor(value, out var color) ? color : System.Drawing.Color.FromArgb(0xe6, 0xed, 0xf3);

    public static bool TryParseColor(string? value, out Color color)
    {
        color = System.Drawing.Color.FromArgb(0xe6, 0xed, 0xf3);
        if (string.IsNullOrWhiteSpace(value)) return false;

        var text = value.Trim();
        if (!text.StartsWith('#')) text = "#" + text;
        if (text.Length == 4)
        {
            text = string.Concat("#", text[1], text[1], text[2], text[2], text[3], text[3]);
        }

        if (text.Length != 7) return false;
        foreach (var c in text.AsSpan(1))
        {
            if (!Uri.IsHexDigit(c)) return false;
        }

        color = System.Drawing.Color.FromArgb(
            int.Parse(text.Substring(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture),
            int.Parse(text.Substring(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture),
            int.Parse(text.Substring(5, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
        return true;
    }

    public static string ToHex(Color color) => $"#{color.R:x2}{color.G:x2}{color.B:x2}";

    /// <summary>Conversão HSL para RGB usada pelo Rainbow Mode.</summary>
    public static Color FromHsl(double hue, double saturation = 0.9, double lightness = 0.62)
    {
        var h = ((hue % 360) + 360) % 360 / 60.0;
        var c = (1 - Math.Abs(2 * lightness - 1)) * saturation;
        var x = c * (1 - Math.Abs(h % 2 - 1));
        double r = 0, g = 0, b = 0;

        if (h < 1) (r, g, b) = (c, x, 0);
        else if (h < 2) (r, g, b) = (x, c, 0);
        else if (h < 3) (r, g, b) = (0, c, x);
        else if (h < 4) (r, g, b) = (0, x, c);
        else if (h < 5) (r, g, b) = (x, 0, c);
        else (r, g, b) = (c, 0, x);

        var m = lightness - c / 2;
        return System.Drawing.Color.FromArgb(
            (int)Math.Round((r + m) * 255),
            (int)Math.Round((g + m) * 255),
            (int)Math.Round((b + m) * 255));
    }
}
