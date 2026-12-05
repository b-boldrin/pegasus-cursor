using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PegasusCursor.Ui;

internal static class Theme
{
    public static readonly Color Background = Color.FromArgb(13, 17, 23);
    public static readonly Color Card = Color.FromArgb(22, 27, 34);
    public static readonly Color CardHover = Color.FromArgb(31, 36, 44);
    public static readonly Color Border = Color.FromArgb(48, 54, 61);
    public static readonly Color BorderSoft = Color.FromArgb(33, 38, 45);
    public static readonly Color Text = Color.FromArgb(230, 237, 243);
    public static readonly Color Muted = Color.FromArgb(139, 148, 158);
    public static readonly Color Accent = Color.FromArgb(88, 166, 255);
    public static readonly Color Danger = Color.FromArgb(248, 81, 73);

    public static readonly Font Title = new("Segoe UI Semibold", 15.5f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font Section = new("Segoe UI Semibold", 10f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font Body = new("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font Small = new("Segoe UI", 8.25f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font Value = new("Segoe UI Semibold", 8.75f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font Pill = new("Segoe UI Semibold", 8f, FontStyle.Regular, GraphicsUnit.Point);

    public static GraphicsPath Round(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        var diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
        if (diameter <= 0)
        {
            path.AddRectangle(bounds);
            return path;
        }

        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void FillRounded(
        Graphics graphics,
        RectangleF bounds,
        float radius,
        Color fill,
        Color? border = null,
        float borderWidth = 1f)
    {
        using var path = Round(bounds, radius);
        using var brush = new SolidBrush(fill);
        graphics.FillPath(brush, path);

        if (border is null) return;

        var inset = bounds;
        inset.Inflate(-0.5f, -0.5f);
        using var borderPath = Round(inset, radius);
        using var pen = new Pen(border.Value, borderWidth);
        graphics.DrawPath(pen, borderPath);
    }

    public static Color Mix(Color a, Color b, double amount)
    {
        amount = Math.Clamp(amount, 0, 1);
        return Color.FromArgb(
            (int)Math.Round(a.R + (b.R - a.R) * amount),
            (int)Math.Round(a.G + (b.G - a.G) * amount),
            (int)Math.Round(a.B + (b.B - a.B) * amount));
    }
}

/// <summary>Menu de bandeja escuro, alinhado com o resto do app.</summary>
internal sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
{
    public DarkMenuRenderer() : base(new DarkColors())
    {
        RoundedEdges = false;
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var box = e.ImageRectangle;
        var x = box.Left + 3f;
        var y = box.Top + box.Height / 2f - 1f;

        using var pen = new Pen(Theme.Accent, 2f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };

        g.DrawLines(pen, new[]
        {
            new PointF(x, y),
            new PointF(x + 3.5f, y + 4f),
            new PointF(x + 9f, y - 5f),
        });
    }

    private sealed class DarkColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Theme.Card;
        public override Color ImageMarginGradientBegin => Theme.Card;
        public override Color ImageMarginGradientMiddle => Theme.Card;
        public override Color ImageMarginGradientEnd => Theme.Card;
        public override Color MenuBorder => Theme.Border;
        public override Color MenuItemBorder => Theme.Border;
        public override Color MenuItemSelected => Theme.CardHover;
        public override Color MenuItemSelectedGradientBegin => Theme.CardHover;
        public override Color MenuItemSelectedGradientEnd => Theme.CardHover;
        public override Color MenuItemPressedGradientBegin => Theme.CardHover;
        public override Color MenuItemPressedGradientMiddle => Theme.CardHover;
        public override Color MenuItemPressedGradientEnd => Theme.CardHover;
        public override Color SeparatorDark => Theme.BorderSoft;
        public override Color SeparatorLight => Theme.BorderSoft;
        public override Color CheckBackground => Theme.CardHover;
        public override Color CheckSelectedBackground => Theme.CardHover;
        public override Color CheckPressedBackground => Theme.CardHover;
    }
}
