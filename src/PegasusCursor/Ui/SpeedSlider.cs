using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PegasusCursor.Ui;

internal sealed class SpeedSlider : Control
{
    private int _value = 30;
    private bool _dragging;
    private bool _hover;

    public event EventHandler? ValueChanged;

    public SpeedSlider()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw |
            ControlStyles.Selectable,
            true);

        Size = new Size(196, 24);
        BackColor = Theme.Card;
        Cursor = Cursors.Hand;
        TabStop = true;
        AccessibleRole = AccessibleRole.Slider;
        AccessibleName = "Velocidade do Rainbow Mode";
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Minimum { get; set; } = 5;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Maximum { get; set; } = 240;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Value
    {
        get => _value;
        set
        {
            var clamped = Math.Clamp(value, Minimum, Maximum);
            if (_value == clamped) return;
            _value = clamped;
            AccessibleName = $"Velocidade do Rainbow Mode: {_value} graus por segundo";
            ValueChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    private float Ratio => (float)(_value - Minimum) / (Maximum - Minimum);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var left = 7f;
        var right = Width - 7f;
        var center = Height / 2f;
        var trackHeight = 6f;
        var track = new RectangleF(left, center - trackHeight / 2, right - left, trackHeight);

        using (var path = Theme.Round(track, trackHeight / 2))
        using (var brush = new SolidBrush(Theme.BorderSoft))
        {
            g.FillPath(brush, path);
        }

        var filledWidth = Math.Max(trackHeight, (right - left) * Ratio);
        var filled = new RectangleF(left, track.Y, filledWidth, trackHeight);
        using (var path = Theme.Round(filled, trackHeight / 2))
        using (var brush = new SolidBrush(Theme.Accent))
        {
            g.FillPath(brush, path);
        }

        var knobX = left + (right - left) * Ratio;
        var knobRadius = _dragging || _hover || Focused ? 7f : 6f;
        using (var shadow = new SolidBrush(Color.FromArgb(60, 0, 0, 0)))
        {
            g.FillEllipse(shadow, knobX - knobRadius, center - knobRadius + 1, knobRadius * 2, knobRadius * 2);
        }

        using (var knob = new SolidBrush(Color.White))
        {
            g.FillEllipse(knob, knobX - knobRadius, center - knobRadius, knobRadius * 2, knobRadius * 2);
        }
    }

    private void SetFromX(int x)
    {
        var ratio = Math.Clamp((x - 7f) / Math.Max(1f, Width - 14f), 0f, 1f);
        Value = Minimum + (int)Math.Round(ratio * (Maximum - Minimum));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            Focus();
            _dragging = true;
            Capture = true;
            SetFromX(e.X);
        }

        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_dragging) SetFromX(e.X);
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (_dragging)
        {
            _dragging = false;
            Capture = false;
            Invalidate();
        }

        base.OnMouseUp(e);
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
        switch (e.KeyCode)
        {
            case Keys.Left:
            case Keys.Down:
                Value -= 5;
                e.Handled = true;
                break;
            case Keys.Right:
            case Keys.Up:
                Value += 5;
                e.Handled = true;
                break;
            case Keys.Home:
                Value = Minimum;
                e.Handled = true;
                break;
            case Keys.End:
                Value = Maximum;
                e.Handled = true;
                break;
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
