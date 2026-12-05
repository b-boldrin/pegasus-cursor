using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PegasusCursor.Ui;

/// <summary>Chave liga/desliga desenhada a mao, no estilo do EasyWork.</summary>
internal sealed class ToggleSwitch : Control
{
    private readonly System.Windows.Forms.Timer _animation;
    private bool _checked;
    private bool _hover;
    private double _position;

    public event EventHandler? CheckedChanged;

    public ToggleSwitch()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw |
            ControlStyles.Selectable,
            true);

        Size = new Size(44, 24);
        Cursor = Cursors.Hand;
        TabStop = true;
        AccessibleRole = AccessibleRole.CheckButton;

        _animation = new System.Windows.Forms.Timer { Interval = 15 };
        _animation.Tick += (_, _) => Animate();
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value) return;
            _checked = value;
            AccessibleName = $"{Text} ({(value ? "ligado" : "desligado")})";
            _animation.Start();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    private void Animate()
    {
        var target = _checked ? 1 : 0;
        var delta = target - _position;
        if (Math.Abs(delta) < 0.06)
        {
            _position = target;
            _animation.Stop();
        }
        else
        {
            _position += delta * 0.35;
        }

        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var track = new RectangleF(1, 1, Width - 2, Height - 2);
        var trackColor = Theme.Mix(Color.FromArgb(48, 54, 61), Theme.Accent, _position);

        using (var path = Theme.Round(track, track.Height / 2))
        using (var brush = new SolidBrush(trackColor))
        {
            g.FillPath(brush, path);
            if (_hover || Focused)
            {
                using var pen = new Pen(Color.FromArgb(120, Theme.Text), 1f);
                g.DrawPath(pen, path);
            }
        }

        var knobSize = Height - 6;
        var knobX = 3 + (float)((Width - knobSize - 6) * _position);
        using (var knob = new SolidBrush(_checked ? Color.White : Color.FromArgb(201, 209, 217)))
        {
            g.FillEllipse(knob, knobX, 3, knobSize, knobSize);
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
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            Focus();
            Checked = !Checked;
        }

        base.OnMouseDown(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Space or Keys.Enter)
        {
            Checked = !Checked;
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

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _animation.Stop();
            _animation.Dispose();
        }

        base.Dispose(disposing);
    }
}
