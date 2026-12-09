using System.Drawing;
using PegasusCursor.Core;
using System.Windows.Forms;
using Microsoft.Win32;
using PegasusCursor.Ui;

namespace PegasusCursor;

/// <summary>Dono da bandeja, da configuracao e do motor do cursor.</summary>
internal sealed class TrayApp : ApplicationContext
{
    private readonly Bitmap _art;
    private readonly Bitmap _handArt;
    private readonly CursorEngine _engine;
    private readonly NotifyIcon _tray;
    private readonly ContextMenuStrip _menu;
    private readonly Control _dispatcher;
    private readonly ToolStripMenuItem _enableItem;
    private readonly ToolStripMenuItem _rainbowItem;
    private readonly ToolStripMenuItem _pointerItem;

    private AppConfig _config;
    private MainForm? _form;
    private IntPtr _iconHandle;
    private bool _quitting;

    public TrayApp()
    {
        _config = ConfigStore.Load();
        _art = PegasusArt.Load();
        _handArt = PegasusArt.LoadHand();
        _engine = new CursorEngine(_art, _handArt);

        // Control sem janela visivel: permite voltar para a thread da UI a partir
        // do menu, do IPC e dos eventos do Windows.
        _dispatcher = new Control();
        _ = _dispatcher.Handle;

        _menu = new ContextMenuStrip
        {
            Renderer = new DarkMenuRenderer(),
            ShowImageMargin = false,
            ShowCheckMargin = true,
            Font = Theme.Body,
            BackColor = Theme.Card,
            ForeColor = Theme.Text,
            Padding = new Padding(0, 4, 0, 4),
        };

        _enableItem = Item("Ativar Pegasus Cursor", ToggleEnabled);
        _enableItem.Checked = _config.Enabled;
        _rainbowItem = Item("Rainbow Mode", ToggleRainbow);
        _rainbowItem.Checked = _config.Rainbow;
        _pointerItem = Item("Cursor de link (mão)", TogglePointer);
        _pointerItem.Checked = _config.PointerEnabled;

        _menu.Items.Add(_enableItem);
        _menu.Items.Add(_rainbowItem);
        _menu.Items.Add(_pointerItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(Item("Configurações...", ShowConfig));
        _menu.Items.Add(Item("Restaurar cursor do sistema", DisableCursor));
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(Item("Sair", Quit));

        _tray = new NotifyIcon
        {
            ContextMenuStrip = _menu,
            Visible = true,
        };
        _tray.DoubleClick += (_, _) => ShowConfig();

        Autostart.SetEnabled(_config.StartWithSystem);
        _engine.Update(_config, restartHue: true);
        UpdateTrayVisuals();

        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.SessionEnding += OnSessionEnding;
    }

    public void ShowConfig()
    {
        Dispatch(() =>
        {
            if (_quitting) return;

            if (_form is null || _form.IsDisposed)
            {
                _form = new MainForm(_config, _engine, _art, _handArt);
                _form.ConfigChanged += OnConfigChanged;
                _form.QuitRequested += (_, _) => Quit();
            }

            _form.SyncFrom(_config);
            if (!_form.Visible) _form.Show();
            if (_form.WindowState == FormWindowState.Minimized) _form.WindowState = FormWindowState.Normal;
            _form.Activate();
            _form.BringToFront();
        });
    }

    public void Quit()
    {
        Dispatch(() =>
        {
            if (_quitting) return;
            _quitting = true;

            if (_config.RestoreOnExit) _engine.Restore();
            _tray.Visible = false;
            _form?.CloseForReal();
            ExitThread();
        });
    }

    private static ToolStripMenuItem Item(string text, Action action)
    {
        var item = new ToolStripMenuItem(text)
        {
            ForeColor = Theme.Text,
            Padding = new Padding(0, 2, 0, 2),
        };
        item.Click += (_, _) => action();
        return item;
    }

    private void ToggleEnabled()
    {
        _config.Enabled = !_config.Enabled;
        Persist();
        _form?.SyncFrom(_config);
    }

    private void ToggleRainbow()
    {
        _config.Rainbow = !_config.Rainbow;
        Persist();
        _form?.SyncFrom(_config);
    }

    private void TogglePointer()
    {
        _config.PointerEnabled = !_config.PointerEnabled;
        Persist();
        _form?.SyncFrom(_config);
    }

    private void DisableCursor()
    {
        if (!_config.Enabled) return;
        _config.Enabled = false;
        Persist();
        _form?.SyncFrom(_config);
    }

    private void OnConfigChanged(object? sender, AppConfig config)
    {
        _config = config.Clone();
        Persist();
    }

    private void Persist()
    {
        ConfigStore.Save(_config);
        _engine.Update(_config);
        UpdateTrayVisuals();
    }

    private void UpdateTrayVisuals()
    {
        var color = _config.Enabled ? AppConfig.ParseColor(_config.Color) : Theme.Muted;
        var icon = PegasusArt.CreateAppIcon(_art, color, 32, out var handle);
        _tray.Icon = icon;
        if (_iconHandle != IntPtr.Zero) NativeMethods.DestroyIcon(_iconHandle);
        _iconHandle = handle;

        _tray.Text = !_config.Enabled
            ? "Pegasus Cursor: desligado"
            : _config.Rainbow
                ? "Pegasus Cursor: ativo (Rainbow)"
                : "Pegasus Cursor: ativo";

        _enableItem.Checked = _config.Enabled;
        _rainbowItem.Checked = _config.Rainbow;
        _pointerItem.Checked = _config.PointerEnabled;
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e) => Reapply();

    private void OnSessionSwitch(object? sender, SessionSwitchEventArgs e)
    {
        switch (e.Reason)
        {
            case SessionSwitchReason.SessionLock:
            case SessionSwitchReason.RemoteDisconnect:
                Dispatch(_engine.Suspend);
                break;
            case SessionSwitchReason.SessionUnlock:
            case SessionSwitchReason.ConsoleConnect:
                Reapply();
                break;
        }
    }

    private void OnSessionEnding(object? sender, SessionEndingEventArgs e) => _engine.Restore();

    private void Reapply() => Dispatch(() =>
    {
        if (_config.Enabled) _engine.Update(_config);
    });

    private void Dispatch(Action action)
    {
        try
        {
            if (_dispatcher.InvokeRequired) _dispatcher.BeginInvoke(new Action(action));
            else action();
        }
        catch
        {
            // Durante o encerramento do processo o handle pode sumir.
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (!_quitting && _config.RestoreOnExit) _engine.Restore();

            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            SystemEvents.SessionEnding -= OnSessionEnding;

            _tray.Visible = false;
            _tray.Dispose();
            _menu.Dispose();

            if (_iconHandle != IntPtr.Zero)
            {
                NativeMethods.DestroyIcon(_iconHandle);
                _iconHandle = IntPtr.Zero;
            }

            _form?.Dispose();
            _engine.Dispose();
            _dispatcher.Dispose();
            _art.Dispose();
            _handArt.Dispose();
        }

        base.Dispose(disposing);
    }
}
