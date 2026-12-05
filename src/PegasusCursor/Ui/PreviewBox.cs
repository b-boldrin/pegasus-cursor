using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace PegasusCursor.Ui;

internal sealed class PreviewBox : Control
{
    private readonly Bitmap _art;
    private Bitmap? _frame;
    private Color _color = Color.White;
    private bool _dim;

    public PreviewBox(Bitmap art)
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);

        _art = art;
        Size = new Size(68, 68);
        BackColor = Theme.Background;
        Rebuild();
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Dim
    {
        get => _dim;
        set
        {
            if (_dim == value) return;
            _dim = value;
            Invalidate();
        }
    }

    public void SetColor(Color color)
    {
        if (_color == color && _frame is not null) return;
        _color = color;
        Rebuild();
        Invalidate();
    }

    private int TargetSize => Math.Max(16, Math.Min(Width, Height) - 6);

    private void Rebuild()
    {
        _frame?.Dispose();
        _frame = PegasusArt.Render(_art, _color, TargetSize);
    }

    protected override void OnResize(EventArgs e)
    {
        Rebuild();
        base.OnResize(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (_frame is null) return;

        var g = e.Graphics;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        var x = (Width - _frame.Width) / 2;
        var y = (Height - _frame.Height) / 2;

        if (!_dim)
        {
            g.DrawImageUnscaled(_frame, x, y);
            return;
        }

        using var attributes = new ImageAttributes();
        attributes.SetColorMatrix(new ColorMatrix { Matrix33 = 0.35f });
        g.DrawImage(
            _frame,
            new Rectangle(x, y, _frame.Width, _frame.Height),
            0,
            0,
            _frame.Width,
            _frame.Height,
            GraphicsUnit.Pixel,
            attributes);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _frame?.Dispose();
        base.Dispose(disposing);
    }
}
