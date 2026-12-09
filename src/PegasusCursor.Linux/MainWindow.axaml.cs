using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using PegasusCursor.Core;
using AColor = Avalonia.Media.Color;

namespace PegasusCursor.Linux;

public partial class MainWindow : Window
{
    private static readonly string[] Presets =
    {
        "#e6edf3", "#58a6ff", "#a371f7", "#3fb950", "#f778ba", "#ffa657",
    };

    private const int PreviewStepMs = 100;
    private const int ApplyDebounceMs = 350;

    private readonly AppConfig _config;
    private readonly LinuxCursorTheme _cursor;
    private readonly RgbaImage _art;
    private readonly RgbaImage _handArt;
    private readonly List<(Border Border, string Hex)> _swatches = new();
    private readonly DispatcherTimer _previewTimer;
    private readonly DispatcherTimer _applyDebounce;

    private WriteableBitmap? _preview;
    private WriteableBitmap? _handPreview;
    private string _selectedHex = AppConfig.DefaultColor;
    private double _hue;
    private DateTime _lastPreviewTick = DateTime.UtcNow;
    private bool _loading = true;

    private enum StatusKind
    {
        Off,
        Applied,
        Pending,
        Preview,
    }

    public MainWindow()
    {
        InitializeComponent();
        Opened += (_, _) => FitToScreen();

        var firstRun = !File.Exists(ConfigStore.FilePath);
        _config = LinuxDesktop.IsLinux ? ConfigStore.Load() : new AppConfig { RestoreOnExit = false };
        if (LinuxDesktop.IsLinux && firstRun) _config.RestoreOnExit = false;

        _cursor = new LinuxCursorTheme();
        _art = PegasusImage.LoadArt();
        _handArt = PegasusImage.LoadHandArt();

        _previewTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(PreviewStepMs) };
        _previewTimer.Tick += (_, _) => AdvanceRainbowPreview();

        _applyDebounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ApplyDebounceMs) };
        _applyDebounce.Tick += (_, _) =>
        {
            _applyDebounce.Stop();
            ApplyTheme();
        };

        try
        {
            Icon = new WindowIcon(PegasusImage.OpenIconStream());
        }
        catch
        {
            // Sem icone na janela; o app continua.
        }

        BuildSwatches();
        LoadIntoUi();
        WireEvents();
        _loading = false;

        if (LinuxDesktop.IsLinux)
        {
            if (_config.StartWithSystem) LinuxAutostart.Write();
            if (_config.Enabled) ApplyTheme();
        }
        else
        {
            UpdateStatus(_config.Enabled ? StatusKind.Preview : StatusKind.Off);
        }

        UpdatePreviewMode(resetHue: true);
    }

    /// <summary>
    /// A janela e mais alta que o conteudo em telas pequenas; limita a altura a
    /// area util e deixa o ScrollViewer cuidar do resto.
    /// </summary>
    private void FitToScreen()
    {
        var screens = Screens;
        if (screens is null) return;

        var screen = screens.ScreenFromWindow(this) ?? screens.Primary;
        if (screen is null) return;

        var scale = Math.Max(screen.Scaling, 1.0);
        var available = screen.WorkingArea.Height / scale;
        var maxHeight = Math.Max(400, available - 48);
        if (Height <= maxHeight) return;

        Height = maxHeight;

        // Recentraliza na area util depois de encolher.
        var widthPx = (int)Math.Round(Width * scale);
        var heightPx = (int)Math.Round(Height * scale);
        Position = new PixelPoint(
            screen.WorkingArea.X + Math.Max(0, (screen.WorkingArea.Width - widthPx) / 2),
            screen.WorkingArea.Y + Math.Max(0, (screen.WorkingArea.Height - heightPx) / 2));
    }

    private void BuildSwatches()
    {
        foreach (var hex in Presets)
        {
            var color = AppConfig.ParseColor(hex);
            var border = new Border
            {
                Width = 30,
                Height = 30,
                CornerRadius = new CornerRadius(15),
                Background = new SolidColorBrush(AColor.FromRgb(color.R, color.G, color.B)),
                BorderThickness = new Thickness(2),
                BorderBrush = Brushes.Transparent,
                Margin = new Thickness(0, 0, 8, 8),
                Cursor = new Cursor(StandardCursorType.Hand),
            };

            ToolTip.SetTip(border, $"Usar {hex}");
            border.PointerEntered += (_, _) =>
            {
                if (!IsSelected(hex)) border.BorderBrush = new SolidColorBrush(AColor.Parse("#8b949e"));
            };
            border.PointerExited += (_, _) =>
            {
                if (!IsSelected(hex)) border.BorderBrush = Brushes.Transparent;
            };
            border.PointerPressed += (_, _) => ApplyColor(hex);

            SwatchesPanel.Children.Add(border);
            _swatches.Add((border, AppConfig.ToHex(color)));
        }
    }

    private void WireEvents()
    {
        EnabledToggle.IsCheckedChanged += (_, _) =>
        {
            if (_loading) return;
            SetEnabled(EnabledToggle.IsChecked == true);
        };

        RainbowToggle.IsCheckedChanged += (_, _) =>
        {
            if (_loading) return;
            _config.Rainbow = RainbowToggle.IsChecked == true;
            Save();
            UpdatePreviewMode(resetHue: true);

            if (_config.Enabled) ApplyTheme();
            else UpdateStatus(StatusKind.Off);
        };

        SpeedSlider.PropertyChanged += (_, e) =>
        {
            if (_loading || e.Property != Slider.ValueProperty) return;

            _config.RainbowSpeed = Math.Clamp((int)Math.Round(SpeedSlider.Value), 5, 240);
            SpeedValueText.Text = $"{_config.RainbowSpeed} graus/s";
            Save();
            UpdatePreviewMode(resetHue: false);

            if (LinuxDesktop.IsLinux && _config.Enabled && _config.Rainbow) ScheduleApply();
        };

        PointerToggle.IsCheckedChanged += (_, _) =>
        {
            if (_loading) return;
            _config.PointerEnabled = PointerToggle.IsChecked == true;
            Save();
            if (_config.Enabled) ApplyTheme();
        };

        AutostartToggle.IsCheckedChanged += (_, _) =>
        {
            if (_loading) return;
            SetAutostart(AutostartToggle.IsChecked == true);
        };

        RestoreToggle.IsCheckedChanged += (_, _) =>
        {
            if (_loading) return;
            _config.RestoreOnExit = RestoreToggle.IsChecked == true;
            Save();
        };

        HexBox.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            ApplyColor(HexBox.Text ?? string.Empty);
            e.Handled = true;
        };

        ApplyColorButton.Click += (_, _) => ApplyColor(HexBox.Text ?? string.Empty);
        RestoreButton.Click += (_, _) =>
        {
            if (EnabledToggle.IsChecked == true)
            {
                EnabledToggle.IsChecked = false;
            }
            else if (LinuxDesktop.IsLinux)
            {
                var restored = _cursor.Restore();
                ShowMessage(restored ? "Tema anterior restaurado." : "Nada para restaurar.", false);
            }
        };
        QuitButton.Click += (_, _) => Close();
    }

    private void LoadIntoUi()
    {
        _loading = true;
        EnabledToggle.IsChecked = _config.Enabled;
        RainbowToggle.IsChecked = _config.Rainbow;
        SpeedSlider.Value = _config.RainbowSpeed;
        SpeedValueText.Text = $"{_config.RainbowSpeed} graus/s";
        PointerToggle.IsChecked = _config.PointerEnabled;
        AutostartToggle.IsChecked = _config.StartWithSystem;
        RestoreToggle.IsChecked = _config.RestoreOnExit;
        HexBox.Text = _config.Color;
        UpdatePreviews(AppConfig.ParseColor(_config.Color));
        UpdateSwatches(_config.Color);
        UpdateStatus(StatusKind.Off);
        _loading = false;
    }

    private void SetEnabled(bool enabled)
    {
        _config.Enabled = enabled;
        Save();
        UpdatePreviewMode(resetHue: true);

        if (!LinuxDesktop.IsLinux)
        {
            UpdateStatus(enabled ? StatusKind.Preview : StatusKind.Off);
            ShowMessage("A aplicação do tema só funciona no Linux.", false);
            return;
        }

        if (!enabled)
        {
            _applyDebounce.Stop();
            var restored = _cursor.Restore();
            UpdateStatus(StatusKind.Off);
            ShowMessage(
                restored ? "Tema anterior restaurado." : "Nao havia um tema do Pegasus aplicado para restaurar.",
                false);
            return;
        }

        ApplyTheme();
    }

    private void ApplyColor(string hex)
    {
        if (!AppConfig.TryParseColor(hex, out var color))
        {
            ColorErrorText.Text = "Hexadecimal inválido. Use #rrggbb.";
            ColorErrorText.IsVisible = true;
            return;
        }

        ColorErrorText.IsVisible = false;
        _config.Color = AppConfig.ToHex(color);
        HexBox.Text = _config.Color;
        Save();

        UpdateSwatches(_config.Color);
        UpdatePreviewMode(resetHue: false);

        if (!LinuxDesktop.IsLinux)
        {
            UpdateStatus(_config.Enabled ? StatusKind.Preview : StatusKind.Off);
            ShowMessage("A aplicação do tema só funciona no Linux.", false);
            return;
        }

        if (!_config.Enabled)
        {
            UpdateStatus(StatusKind.Off);
            ShowMessage("Cor salva. Ligue o cursor do Pegasus para aplicar.", false);
            return;
        }

        ApplyTheme();
    }

    private void ApplyTheme()
    {
        if (!LinuxDesktop.IsLinux || !_config.Enabled) return;

        try
        {
            var outcome = _cursor.Apply(_config);
            UpdateStatus(outcome.Applied ? StatusKind.Applied : StatusKind.Pending);
            ShowMessage(outcome.Message, false);
        }
        catch (Exception ex)
        {
            UpdateStatus(StatusKind.Pending);
            ShowMessage($"Nao foi possivel instalar o tema: {ex.Message}", true);
        }
    }

    private void ScheduleApply()
    {
        _applyDebounce.Stop();
        _applyDebounce.Start();
    }

    private void SetAutostart(bool enabled)
    {
        _config.StartWithSystem = enabled;
        Save();

        if (!LinuxDesktop.IsLinux)
        {
            ShowMessage("O autostart do Linux só funciona no Linux.", false);
            return;
        }

        if (enabled) LinuxAutostart.Write();
        else LinuxAutostart.Remove();
    }

    /// <summary>Liga/desliga a previa animada do Rainbow e atualiza as imagens.</summary>
    private void UpdatePreviewMode(bool resetHue)
    {
        var animate = LinuxDesktop.IsLinux && _config.Enabled && _config.Rainbow;

        if (!animate)
        {
            _previewTimer.Stop();
            UpdatePreviews(AppConfig.ParseColor(_config.Color));
            return;
        }

        if (resetHue) _hue = 0;
        _lastPreviewTick = DateTime.UtcNow;

        if (!_previewTimer.IsEnabled) _previewTimer.Start();
        AdvanceRainbowPreview();
    }

    private void AdvanceRainbowPreview()
    {
        if (!_config.Enabled || !_config.Rainbow)
        {
            _previewTimer.Stop();
            return;
        }

        var now = DateTime.UtcNow;
        var seconds = Math.Clamp((now - _lastPreviewTick).TotalSeconds, 0, 1);
        _lastPreviewTick = now;
        _hue = (_hue + seconds * _config.RainbowSpeed) % 360;

        var color = AppConfig.FromHsl(_hue);
        UpdatePreviews(color);
        StatusDot.Fill = new SolidColorBrush(AColor.FromRgb(color.R, color.G, color.B));
    }

    private void UpdatePreviews(System.Drawing.Color color)
    {
        var arrow = ToBitmap(PegasusImage.Render(_art, color, 56));
        PreviewImage.Source = arrow;
        _preview?.Dispose();
        _preview = arrow;

        var hand = ToBitmap(PegasusImage.Render(_handArt, color, 30));
        HandPreviewImage.Source = hand;
        _handPreview?.Dispose();
        _handPreview = hand;

        PreviewImage.Opacity = _config.Enabled ? 1.0 : 0.4;
        HandPreviewImage.Opacity = _config.Enabled && _config.PointerEnabled ? 1.0 : 0.4;
    }

    private void UpdateSwatches(string hex)
    {
        _selectedHex = AppConfig.ToHex(AppConfig.ParseColor(hex));

        foreach (var (border, swatchHex) in _swatches)
        {
            border.BorderBrush = IsSelected(swatchHex)
                ? new SolidColorBrush(AColor.Parse("#e6edf3"))
                : Brushes.Transparent;
        }
    }

    private bool IsSelected(string hex) =>
        string.Equals(hex, _selectedHex, StringComparison.OrdinalIgnoreCase);

    private void UpdateStatus(StatusKind kind)
    {
        var color = kind switch
        {
            StatusKind.Applied => "#3fb950",
            StatusKind.Pending => "#d29922",
            StatusKind.Preview => "#d29922",
            _ => "#8b949e",
        };

        var label = _config.Rainbow ? "Rainbow" : _config.Color;

        StatusDot.Fill = new SolidColorBrush(AColor.Parse(color));
        StatusText.Text = kind switch
        {
            StatusKind.Applied => $"Aplicado • {label}",
            StatusKind.Pending => $"Instalado • {label}",
            StatusKind.Preview => $"Prévia • {label}",
            _ => "Desligado",
        };
    }

    private void ShowMessage(string message, bool isError)
    {
        MessageText.Text = message;
        MessageText.Foreground = new SolidColorBrush(AColor.Parse(isError ? "#f85149" : "#8b949e"));
        MessageText.IsVisible = !string.IsNullOrWhiteSpace(message);
    }

    private void Save() => ConfigStore.Save(_config);

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        _previewTimer.Stop();
        _applyDebounce.Stop();

        if (_config.RestoreOnExit && _config.Enabled && LinuxDesktop.IsLinux)
        {
            _cursor.Restore();
        }

        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        _preview?.Dispose();
        _handPreview?.Dispose();
        base.OnClosed(e);
    }

    private static WriteableBitmap ToBitmap(RgbaImage image)
    {
        var bitmap = new WriteableBitmap(
            new PixelSize(image.Width, image.Height),
            new Vector(96, 96),
            PixelFormat.Bgra8888,
            AlphaFormat.Unpremul);

        using var locked = bitmap.Lock();
        var rowBytes = image.Width * 4;
        var row = new byte[rowBytes];

        for (var y = 0; y < image.Height; y++)
        {
            for (var x = 0; x < image.Width; x++)
            {
                var source = (y * image.Width + x) * 4;
                var target = x * 4;
                row[target] = image.Pixels[source + 2];
                row[target + 1] = image.Pixels[source + 1];
                row[target + 2] = image.Pixels[source];
                row[target + 3] = image.Pixels[source + 3];
            }

            Marshal.Copy(row, 0, IntPtr.Add(locked.Address, y * locked.RowBytes), rowBytes);
        }

        return bitmap;
    }
}
