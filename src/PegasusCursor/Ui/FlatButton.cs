using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PegasusCursor.Ui;

internal enum ButtonStyle
{
    Secondary,
    Primary,
    Danger,
}

internal sealed class FlatButton : Control
{
    private bool _hover;
    private bool _pressed;

    public FlatButton()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw |
            ControlStyles.Selectable,
            true);

        Height = 32;
        Font = Theme.Value;
        Cursor = Cursors.Hand;
        TabStop = true;
        AccessibleRole = AccessibleRole.PushButton;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ButtonStyle Style { get; set; } = ButtonStyle.Secondary;

    public void PerformClick()
    {
        if (!Enabled) return;
        OnClick(EventArgs.Empty);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var fill = Theme.Background;
        var border = Theme.Border;
        var text = Theme.Text;

        switch (Style)
        {
            case ButtonStyle.Primary:
                fill = _pressed ? Theme.Mix(Theme.Accent, Theme.Background, 0.18) : Theme.Accent;
                border = fill;
                text = Theme.Background;
                break;
            case ButtonStyle.Danger:
                text = Theme.Danger;
                if (_hover || _pressed) border = Color.FromArgb(150, Theme.Danger);
                break;
            default:
                if (_hover) fill = Theme.CardHover;
                if (_pressed) fill = Theme.Mix(Theme.CardHover, Theme.Background, 0.25);
                break;
        }

        Theme.FillRounded(g, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 8f, fill, border);

        TextRenderer.DrawText(
            g,
            Text,
            Font,
            new Rectangle(0, 0, Width, Height),
            Enabled ? text : Theme.Muted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

        if (Focused)
        {
            Theme.FillRounded(g, new RectangleF(2.5f, 2.5f, Width - 5f, Height - 5f), 6f, Color.Transparent,
                Color.FromArgb(90, Theme.Text));
        }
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
        _pressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            Focus();
            _pressed = true;
            Invalidate();
        }

        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Space or Keys.Enter)
        {
            PerformClick();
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

    protected override void OnEnabledChanged(EventArgs e)
    {
        Invalidate();
        base.OnEnabledChanged(e);
    }
}
