using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PegasusCursor.Ui;

internal sealed class StatusPill : Control
{
    private string _status = "Ativo";
    private Color _dot = Theme.Accent;

    public StatusPill()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);

        Size = new Size(152, 24);
        BackColor = Theme.Background;
        Font = Theme.Pill;
        AccessibleRole = AccessibleRole.StaticText;
    }

    public void SetStatus(string text, Color dot)
    {
        _status = text;
        _dot = dot;
        AccessibleName = text;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        Theme.FillRounded(g, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), Height / 2f, Theme.Card, Theme.BorderSoft);

        var radius = Math.Max(2.5f, Height / 8f);
        var centerY = Height / 2f;
        using (var dot = new SolidBrush(_dot))
        {
            g.FillEllipse(dot, 11f, centerY - radius, radius * 2, radius * 2);
        }

        TextRenderer.DrawText(
            g,
            _status,
            Font,
            new Rectangle(24, 0, Width - 30, Height),
            Theme.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
    }
}
