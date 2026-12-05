using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using PegasusCursor.Core;
using AColor = Avalonia.Media.Color;

namespace PegasusCursor.Linux;

public partial class MainWindow : Window
{
    private static readonly string[] Presets =
    {
        "#e6edf3", "#58a6ff", "#a371f7", "#3fb950", "#f778ba", "#ffa657",
    };

    private readonly AppConfig _config;
    private readonly LinuxCursorTheme _cursor;
    private readonly RgbaImage _art;
    private readonly List<(Border Border, string Hex)> _swatches = new();

    private WriteableBitmap? _preview;
    private string _selectedHex = AppConfig.DefaultColor;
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

        var firstRun = !File.Exists(ConfigStore.FilePath);
        _config = LinuxDesktop.IsLinux ? ConfigStore.Load() : new AppConfig { RestoreOnExit = false };
        if (LinuxDesktop.IsLinux && firstRun) _config.RestoreOnExit = false;

        _cursor = new LinuxCursorTheme(_config);
        _art = PegasusImage.LoadArt();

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
            if (_config.Enabled) ApplyColor(_config.Color);
        }
        else
        {
            UpdateStatus(_config.Enabled ? StatusKind.Preview : StatusKind.Off);
        }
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
        AutostartToggle.IsChecked = _config.StartWithSystem;
        RestoreToggle.IsChecked = _config.RestoreOnExit;
        HexBox.Text = _config.Color;
        UpdatePreview(_config.Color);
        UpdateSwatches(_config.Color);
        UpdateStatus(StatusKind.Off);
        _loading = false;
    }

    private void SetEnabled(bool enabled)
    {
        _config.Enabled = enabled;
        Save();

        if (!LinuxDesktop.IsLinux)
        {
            UpdateStatus(enabled ? StatusKind.Preview : StatusKind.Off);
            ShowMessage("A aplicação do tema só funciona no Linux.", false);
            return;
        }

        if (!enabled)
        {
            var restored = _cursor.Restore();
            UpdateStatus(StatusKind.Off);
            ShowMessage(
                restored ? "Tema anterior restaurado." : "Nao havia um tema do Pegasus aplicado para restaurar.",
                false);
            return;
        }

        ApplyColor(_config.Color);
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

        UpdatePreview(_config.Color);
        UpdateSwatches(_config.Color);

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

        var outcome = _cursor.Apply(color);
        UpdateStatus(outcome.Applied ? StatusKind.Applied : StatusKind.Pending);
        ShowMessage(outcome.Message, false);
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

    private void UpdatePreview(string hex)
    {
        var color = AppConfig.ParseColor(hex);
        var bitmap = ToBitmap(PegasusImage.Render(_art, color, 56));
        PreviewImage.Source = bitmap;
        _preview?.Dispose();
        _preview = bitmap;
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

        StatusDot.Fill = new SolidColorBrush(AColor.Parse(color));
        StatusText.Text = kind switch
        {
            StatusKind.Applied => $"Aplicado • {_config.Color}",
            StatusKind.Pending => $"Instalado • {_config.Color}",
            StatusKind.Preview => $"Prévia • {_config.Color}",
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
        if (_config.RestoreOnExit && _config.Enabled && LinuxDesktop.IsLinux)
        {
            _cursor.Restore();
        }

        base.OnClosing(e);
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
