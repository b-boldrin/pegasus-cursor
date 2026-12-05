using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PegasusCursor.Ui;

internal sealed class ColorSwatch : Control
{
    private bool _hover;
    private bool _selected;

    public ColorSwatch(Color color, string tooltip)
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw |
            ControlStyles.Selectable,
            true);

        SwatchColor = color;
        Text = tooltip;
        AccessibleName = tooltip;
        AccessibleRole = AccessibleRole.RadioButton;
        Size = new Size(26, 26);
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    public Color SwatchColor { get; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Selected
    {
        get => _selected;
        set
        {
            if (_selected == value) return;
            _selected = value;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var size = Math.Min(Width, Height);
        var outer = new RectangleF((Width - size) / 2f + 1, (Height - size) / 2f + 1, size - 2, size - 2);

        if (_selected)
        {
            using var ring = new Pen(Theme.Text, 1.5f);
            g.DrawEllipse(ring, outer);
            outer.Inflate(-3.5f, -3.5f);
        }
        else if (_hover || Focused)
        {
            using var ring = new Pen(Color.FromArgb(160, Theme.Text), 1f);
            g.DrawEllipse(ring, outer);
            outer.Inflate(-3.5f, -3.5f);
        }

        using var brush = new SolidBrush(SwatchColor);
        g.FillEllipse(brush, outer);

        using var edge = new Pen(Color.FromArgb(60, 0, 0, 0), 1f);
        g.DrawEllipse(edge, outer);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Space or Keys.Enter)
        {
            OnClick(EventArgs.Empty);
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        Invalidate();
        base.OnGotFocus(e);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        Invalidate();
        base.OnLostFocus(e);
    }
}
