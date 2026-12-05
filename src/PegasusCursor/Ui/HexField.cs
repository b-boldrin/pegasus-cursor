using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PegasusCursor.Ui;

/// <summary>Campo de cor em hexadecimal com aparencia de input do EasyWork.</summary>
internal sealed class HexField : Control
{
    private readonly TextBox _box;

    public event EventHandler? Committed;
    public event EventHandler? ValueEdited;

    public HexField()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);

        BackColor = Theme.Card;

        _box = new TextBox
        {
            BorderStyle = BorderStyle.None,
            BackColor = Theme.Background,
            ForeColor = Theme.Text,
            Font = Theme.Body,
            MaxLength = 7,
        };

        Size = new Size(110, 30);

        _box.TextChanged += (_, _) => ValueEdited?.Invoke(this, EventArgs.Empty);
        _box.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            e.Handled = true;
            Committed?.Invoke(this, EventArgs.Empty);
        };
        _box.Enter += (_, _) => Invalidate();
        _box.Leave += (_, _) =>
        {
            Invalidate();
            Committed?.Invoke(this, EventArgs.Empty);
        };

        Controls.Add(_box);
        AccessibleRole = AccessibleRole.Text;
        AccessibleName = "Cor em hexadecimal";
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Value
    {
        get => _box.Text;
        set => _box.Text = value;
    }

    public void FocusBox() => _box.Focus();

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var border = _box.Focused ? Theme.Accent : Theme.Border;
        Theme.FillRounded(g, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 8f, Theme.Background, border);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        _box.Left = 10;
        _box.Top = Math.Max(1, (Height - _box.Height) / 2);
        _box.Width = Math.Max(20, Width - 20);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        FocusBox();
        base.OnMouseDown(e);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        FocusBox();
        base.OnGotFocus(e);
    }
}
