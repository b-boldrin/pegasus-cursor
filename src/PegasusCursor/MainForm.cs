using System.ComponentModel;
using System.Drawing;
using PegasusCursor.Core;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using PegasusCursor.Ui;

namespace PegasusCursor;

internal sealed class MainForm : Form
{
    private static readonly string[] Presets =
    {
        "#e6edf3", "#58a6ff", "#a371f7", "#3fb950", "#f778ba", "#ffa657",
    };

    private readonly CursorEngine _engine;
    private readonly AppConfig _config;
    private readonly List<Rectangle> _cards = new();
    private readonly List<ColorSwatch> _swatches = new();

    private readonly PreviewBox _preview;
    private readonly PreviewBox _handPreview;
    private readonly StatusPill _status;
    private readonly ToggleSwitch _enabled;
    private readonly ToggleSwitch _rainbow;
    private readonly ToggleSwitch _pointer;
    private readonly ToggleSwitch _startWithWindows;
    private readonly ToggleSwitch _restoreOnExit;
    private readonly SpeedSlider _speed;
    private readonly Label _speedValue;
    private readonly HexField _hex;
    private readonly FlatButton _choose;
    private readonly FlatButton _restoreCursor;
    private readonly FlatButton _quit;

    private readonly Label _title;
    private readonly Label _subtitle;
    private readonly Label _enabledTitle;
    private readonly Label _enabledHint;
    private readonly Label _colorTitle;
    private readonly Label _colorHint;
    private readonly Label _rainbowTitle;
    private readonly Label _rainbowHint;
    private readonly Label _pointerTitle;
    private readonly Label _speedCaption;
    private readonly Label _startTitle;
    private readonly Label _restoreTitle;
    private readonly Label _footerHint;

    private Rectangle _avatar;
    private float _scale = 1f;
    private bool _syncing;
    private bool _allowClose;

    public event EventHandler<AppConfig>? ConfigChanged;
    public event EventHandler? QuitRequested;

    /// <summary>Modo somente-leitura para gerar screenshots sem tocar no cursor.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool PreviewMode { get; set; }

    public MainForm(AppConfig config, CursorEngine engine, Bitmap art, Bitmap handArt)
    {
        _config = config.Clone();
        _engine = engine;

        Text = "Pegasus Cursor";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
        Font = Theme.Body;
        DoubleBuffered = true;
        KeyPreview = true;
        AutoScaleMode = AutoScaleMode.None;

        try
        {
            var exe = Environment.ProcessPath;
            if (!string.IsNullOrWhiteSpace(exe)) Icon = System.Drawing.Icon.ExtractAssociatedIcon(exe);
        }
        catch
        {
            // Sem icone associado: o Windows usa o padrao.
        }

        _preview = new PreviewBox(art);
        _handPreview = new PreviewBox(handArt);
        _status = new StatusPill();
        _enabled = new ToggleSwitch { Text = "Ativar Pegasus Cursor" };
        _rainbow = new ToggleSwitch { Text = "Rainbow Mode" };
        _pointer = new ToggleSwitch { Text = "Cursor de link (mão)" };
        _startWithWindows = new ToggleSwitch { Text = "Iniciar com o Windows" };
        _restoreOnExit = new ToggleSwitch { Text = "Restaurar o cursor ao sair" };
        _speed = new SpeedSlider();
        _speedValue = MakeLabel(string.Empty, Theme.Value, Theme.Text, Theme.Card);
        _speedValue.TextAlign = ContentAlignment.MiddleRight;
        _hex = new HexField();
        _choose = new FlatButton { Text = "Escolher cor...", Height = 30 };
        _restoreCursor = new FlatButton { Text = "Restaurar cursor" };
        _quit = new FlatButton { Text = "Sair", Style = ButtonStyle.Danger };

        _title = MakeLabel("Pegasus Cursor", Theme.Title, Theme.Text, Theme.Background);
        _subtitle = MakeLabel("O cursor do Pegasus, agora no Windows.", Theme.Small, Theme.Muted, Theme.Background);
        _enabledTitle = MakeLabel("Ativar Pegasus Cursor", Theme.Section, Theme.Text, Theme.Card);
        _enabledHint = MakeLabel("Aplica a asa do Pegasus em todo o Windows.", Theme.Small, Theme.Muted, Theme.Card);
        _colorTitle = MakeLabel("Cor padrão", Theme.Section, Theme.Text, Theme.Card);
        _colorHint = MakeLabel("Usada quando o Rainbow Mode está desligado.", Theme.Small, Theme.Muted, Theme.Card);
        _rainbowTitle = MakeLabel("Rainbow Mode", Theme.Section, Theme.Text, Theme.Card);
        _rainbowHint = MakeLabel("A cor gira pelo espectro, em tempo real.", Theme.Small, Theme.Muted, Theme.Card);
        _pointerTitle = MakeLabel("Cursor de link (mão)", Theme.Section, Theme.Text, Theme.Card);
        _speedCaption = MakeLabel("Velocidade", Theme.Small, Theme.Muted, Theme.Card);
        _startTitle = MakeLabel("Iniciar com o Windows", Theme.Section, Theme.Text, Theme.Card);
        _restoreTitle = MakeLabel("Restaurar o cursor ao sair", Theme.Section, Theme.Text, Theme.Card);
        _footerHint = MakeLabel("Ao fechar, o Pegasus continua na bandeja.", Theme.Small, Theme.Muted, Theme.Background);

        Controls.AddRange(new Control[]
        {
            _preview, _handPreview, _status, _enabled, _rainbow, _pointer,
            _startWithWindows, _restoreOnExit,
            _speed, _speedValue, _hex, _choose, _restoreCursor, _quit,
            _title, _subtitle, _enabledTitle, _enabledHint, _colorTitle, _colorHint,
            _rainbowTitle, _rainbowHint, _pointerTitle,
            _speedCaption, _startTitle, _restoreTitle, _footerHint,
        });

        for (var i = 0; i < Presets.Length; i++)
        {
            var color = AppConfig.ParseColor(Presets[i]);
            var swatch = new ColorSwatch(color, $"Usar {Presets[i]}");
            swatch.Click += (_, _) => SetColor(color);
            _swatches.Add(swatch);
            Controls.Add(swatch);
        }

        WireEvents();
        LayoutUi();
        ApplyToUi();
        _engine.Frame += OnEngineFrame;
    }

    public void SyncFrom(AppConfig config)
    {
        _config.Color = config.Color;
        _config.Enabled = config.Enabled;
        _config.Rainbow = config.Rainbow;
        _config.RainbowSpeed = config.RainbowSpeed;
        _config.PointerEnabled = config.PointerEnabled;
        _config.StartWithSystem = config.StartWithSystem;
        _config.RestoreOnExit = config.RestoreOnExit;
        ApplyToUi();
    }

    public void CloseForReal()
    {
        _allowClose = true;
        Close();
    }

    private void WireEvents()
    {
        _enabled.CheckedChanged += (_, _) =>
        {
            if (_syncing) return;
            _config.Enabled = _enabled.Checked;
            Commit();
            RefreshDerived();
        };

        _rainbow.CheckedChanged += (_, _) =>
        {
            if (_syncing) return;
            _config.Rainbow = _rainbow.Checked;
            Commit();
            RefreshDerived();
        };

        _pointer.CheckedChanged += (_, _) =>
        {
            if (_syncing) return;
            _config.PointerEnabled = _pointer.Checked;
            Commit();
            RefreshDerived();
        };

        _startWithWindows.CheckedChanged += (_, _) =>
        {
            if (_syncing) return;
            _config.StartWithSystem = _startWithWindows.Checked;
            Autostart.SetEnabled(_config.StartWithSystem);
            Commit();
        };

        _restoreOnExit.CheckedChanged += (_, _) =>
        {
            if (_syncing) return;
            _config.RestoreOnExit = _restoreOnExit.Checked;
            Commit();
        };

        _speed.ValueChanged += (_, _) =>
        {
            if (_syncing) return;
            _config.RainbowSpeed = _speed.Value;
            _speedValue.Text = $"{_speed.Value} graus/s";
            Commit();
        };

        _hex.Committed += (_, _) =>
        {
            if (_syncing) return;
            if (AppConfig.TryParseColor(_hex.Value, out var color)) SetColor(color);
            else _hex.Value = _config.Color;
        };

        _choose.Click += (_, _) =>
        {
            using var dialog = new ColorDialog
            {
                FullOpen = true,
                AnyColor = true,
                Color = AppConfig.ParseColor(_config.Color),
            };

            if (dialog.ShowDialog(this) == DialogResult.OK) SetColor(dialog.Color);
        };

        _restoreCursor.Click += (_, _) =>
        {
            if (!_enabled.Checked) return;
            _enabled.Checked = false;
        };

        _quit.Click += (_, _) => QuitRequested?.Invoke(this, EventArgs.Empty);
    }

    private void SetColor(Color color)
    {
        _config.Color = AppConfig.ToHex(color);
        _syncing = true;
        _hex.Value = _config.Color;
        _syncing = false;
        Commit();
        RefreshDerived();
    }

    private void Commit() => ConfigChanged?.Invoke(this, _config.Clone());

    private void ApplyToUi()
    {
        _syncing = true;
        _enabled.Checked = _config.Enabled;
        _rainbow.Checked = _config.Rainbow;
        _pointer.Checked = _config.PointerEnabled;
        _startWithWindows.Checked = _config.StartWithSystem;
        _restoreOnExit.Checked = _config.RestoreOnExit;
        _speed.Value = _config.RainbowSpeed;
        _hex.Value = _config.Color;
        _syncing = false;
        RefreshDerived();
    }

    private void RefreshDerived()
    {
        var color = AppConfig.ParseColor(_config.Color);
        var live = _config.Enabled ? (_config.Rainbow ? _engine.CurrentColor : color) : color;
        var dot = _config.Enabled ? live : Theme.Muted;

        _preview.Dim = !_config.Enabled;
        _preview.SetColor(live);
        _handPreview.Dim = !_config.Enabled || !_config.PointerEnabled;
        _handPreview.SetColor(live);
        _status.SetStatus(
            !_config.Enabled ? "Desligado" : _config.Rainbow ? "Ativo • Rainbow" : $"Ativo • {_config.Color}",
            dot);

        foreach (var swatch in _swatches)
        {
            swatch.Selected = swatch.SwatchColor.ToArgb() == color.ToArgb();
        }

        _speedValue.Text = $"{_config.RainbowSpeed} graus/s";
    }

    private void OnEngineFrame(object? sender, EventArgs e)
    {
        if (!_config.Enabled || !_config.Rainbow) return;
        _preview.SetColor(_engine.CurrentColor);
        _handPreview.SetColor(_engine.CurrentColor);
        _status.SetStatus("Ativo • Rainbow", _engine.CurrentColor);
    }

    private int S(int value) => (int)Math.Round(value * _scale);

    private Rectangle R(int x, int y, int width, int height) =>
        new(S(x), S(y), S(width), S(height));

    private void LayoutUi()
    {
        _scale = DeviceDpi / 96f;
        ClientSize = new Size(S(452), S(690));

        _cards.Clear();
        _cards.Add(R(20, 104, 412, 82));
        _cards.Add(R(20, 196, 412, 146));
        _cards.Add(R(20, 352, 412, 124));
        _cards.Add(R(20, 486, 412, 112));
        _avatar = R(20, 18, 72, 72);

        _preview.Bounds = R(22, 20, 68, 68);
        _title.Bounds = R(108, 22, 330, 26);
        _subtitle.Bounds = R(108, 52, 330, 18);
        _status.Bounds = R(108, 76, 152, 24);

        _enabledTitle.Bounds = R(36, 120, 330, 20);
        _enabledHint.Bounds = R(36, 142, 330, 16);
        _enabled.Bounds = R(372, 133, 44, 24);

        _colorTitle.Bounds = R(36, 212, 330, 20);
        _colorHint.Bounds = R(36, 232, 340, 16);
        for (var i = 0; i < _swatches.Count; i++)
        {
            _swatches[i].Bounds = R(36 + i * 34, 258, 26, 26);
        }

        _hex.Bounds = R(36, 296, 110, 30);
        _choose.Bounds = R(156, 296, 138, 30);

        _rainbowTitle.Bounds = R(36, 368, 300, 20);
        _rainbowHint.Bounds = R(36, 388, 330, 16);
        _rainbow.Bounds = R(372, 381, 44, 24);
        _speedCaption.Bounds = R(36, 428, 80, 18);
        _speed.Bounds = R(120, 424, 196, 24);
        _speedValue.Bounds = R(320, 428, 80, 18);

        _startTitle.Bounds = R(36, 492, 280, 20);
        _startWithWindows.Bounds = R(372, 501, 44, 24);
        _pointerTitle.Bounds = R(36, 528, 280, 20);
        _handPreview.Bounds = R(320, 534, 32, 32);
        _pointer.Bounds = R(372, 537, 44, 24);
        _restoreTitle.Bounds = R(36, 564, 280, 20);
        _restoreOnExit.Bounds = R(372, 573, 44, 24);

        _footerHint.Bounds = R(20, 612, 412, 18);
        _restoreCursor.Bounds = R(20, 636, 170, 34);
        _quit.Bounds = R(336, 636, 96, 34);

        Invalidate();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        NativeMethods.UseDarkTitleBar(Handle);
        LayoutUi();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        LayoutUi();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        foreach (var card in _cards)
        {
            Theme.FillRounded(g, card, S(12), Theme.Card, Theme.BorderSoft);
        }

        Theme.FillRounded(g, _avatar, S(18), Theme.Card, Theme.BorderSoft);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_allowClose && !PreviewMode && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        base.OnFormClosing(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            Hide();
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _engine.Frame -= OnEngineFrame;
        base.Dispose(disposing);
    }

    private static Label MakeLabel(string text, Font font, Color color, Color background) => new()
    {
        Text = text,
        Font = font,
        ForeColor = color,
        BackColor = background,
        AutoSize = false,
        UseMnemonic = false,
        TextAlign = ContentAlignment.MiddleLeft,
    };
}
