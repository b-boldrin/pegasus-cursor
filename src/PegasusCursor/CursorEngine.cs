using System.Drawing;
using PegasusCursor.Core;

namespace PegasusCursor;

/// <summary>
/// Mantem o cursor do sistema com a arte do Pegasus, aplicando a cor fixa ou
/// girando a matiz (Rainbow Mode) no mesmo ritmo do cursor original.
/// </summary>
internal sealed class CursorEngine : IDisposable
{
    // Passo de 150 ms, 30 graus/s, matiz com saturação 90% e luminosidade 62%.
    private const int StepMs = 150;

    private readonly Bitmap _arrowArt;
    private readonly Bitmap _handArt;
    private readonly System.Windows.Forms.Timer _timer;
    private AppConfig _config = new();
    private double _hue;
    private DateTime _lastTick = DateTime.UtcNow;
    private bool _applied;
    private bool _handApplied;
    private bool _pointerDisabledReset;
    private bool _disposed;

    public event EventHandler? Frame;

    public CursorEngine(Bitmap arrowArt, Bitmap handArt)
    {
        _arrowArt = arrowArt;
        _handArt = handArt;
        _timer = new System.Windows.Forms.Timer { Interval = StepMs };
        _timer.Tick += (_, _) => AdvanceRainbow();
    }

    public Color CurrentColor { get; private set; } = AppConfig.ParseColor(AppConfig.DefaultColor);

    public bool IsApplied => _applied;

    /// <summary>Usado pelo modo --ui-preview: mostra uma cor sem trocar o cursor.</summary>
    public void SetPreviewColor(Color color) => CurrentColor = color;

    public void Update(AppConfig config, bool restartHue = false)
    {
        if (_disposed) return;

        _config = config.Clone();
        if (!_config.Enabled)
        {
            _timer.Stop();
            Restore();
            return;
        }

        if (_config.Rainbow)
        {
            if (restartHue) _hue = 0;
            _lastTick = DateTime.UtcNow;
            Apply(AppConfig.FromHsl(_hue));
            if (!_timer.Enabled) _timer.Start();
        }
        else
        {
            _timer.Stop();
            Apply(AppConfig.ParseColor(_config.Color));
        }
    }

    private void AdvanceRainbow()
    {
        if (_disposed || !_config.Enabled || !_config.Rainbow)
        {
            _timer.Stop();
            return;
        }

        var now = DateTime.UtcNow;
        var seconds = Math.Clamp((now - _lastTick).TotalSeconds, 0, 1);
        _lastTick = now;
        _hue = (_hue + seconds * _config.RainbowSpeed) % 360;
        Apply(AppConfig.FromHsl(_hue));
    }

    private void Apply(Color color)
    {
        try
        {
            // Sem a mão, restaura o esquema antes de reaplicar a seta: o Windows
            // não tem uma API para devolver só o cursor de link ao padrão. O
            // reset inicial também limpa uma mão que tenha ficado de uma sessão
            // anterior encerrada sem restaurar.
            if (!_config.PointerEnabled)
            {
                if (!_pointerDisabledReset && NativeMethods.RestoreSystemCursors())
                {
                    _applied = false;
                    _handApplied = false;
                    _pointerDisabledReset = true;
                }
            }
            else
            {
                _pointerDisabledReset = false;
            }

            var size = NativeMethods.CursorSize;

            using (var bitmap = PegasusArt.Render(_arrowArt, color, size))
            {
                var hotspot = ArtMetrics.Scale(ArtMetrics.ArrowHotspotX, size);
                var icon = NativeMethods.CreateCursorHandle(bitmap, hotspot, hotspot);

                if (NativeMethods.ApplyCursor(icon)) _applied = true;
                else NativeMethods.DestroyIcon(icon);
            }

            if (_config.PointerEnabled)
            {
                using var bitmap = PegasusArt.Render(_handArt, color, size);
                var hotspotX = ArtMetrics.Scale(ArtMetrics.HandHotspotX, size);
                var hotspotY = ArtMetrics.Scale(ArtMetrics.HandHotspotY, size);
                var icon = NativeMethods.CreateCursorHandle(bitmap, hotspotX, hotspotY);

                if (NativeMethods.ApplyHandCursor(icon)) _handApplied = true;
                else NativeMethods.DestroyIcon(icon);
            }

            CurrentColor = color;
        }
        catch
        {
            // Se a troca falhar (sessao bloqueada, por exemplo) tentamos de novo no
            // proximo frame ou na proxima atualizacao de configuracao.
            return;
        }

        Frame?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Devolve o esquema de cursores do Windows.</summary>
    public void Restore()
    {
        _timer.Stop();
        if (!_applied && !_handApplied) return;

        NativeMethods.RestoreSystemCursors();
        _applied = false;
        _handApplied = false;
    }

    /// <summary>Pausa a animacao (sessao bloqueada), mantendo o cursor aplicado.</summary>
    public void Suspend() => _timer.Stop();

    public void Resume()
    {
        if (_disposed || !_config.Enabled || !_config.Rainbow) return;
        _lastTick = DateTime.UtcNow;
        if (!_timer.Enabled) _timer.Start();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _timer.Stop();
        _timer.Dispose();
        // A restauracao e responsabilidade do TrayApp, que respeita RestoreOnExit.
    }
}
