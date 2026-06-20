using Win10BottomMenu.Infrastructure;
using Win10BottomMenu.Services;
using Win10BottomMenu.UI.Controls;

namespace Win10BottomMenu.UI;

public sealed class MainTrayApplicationContext : ApplicationContext
{
    private readonly IAppLogger _logger;
    private readonly NotifyIcon _trayIcon;
    private readonly ContextMenuStrip _trayMenu;
    private readonly Icon _applicationIcon;
    private readonly QuickSettingsForm _popup;
    private readonly IMediaService _mediaService;
    private bool _openPopupAfterMenuClose;
    private bool _exiting;
    private bool _resourcesDisposed;

    public MainTrayApplicationContext(
        IAudioService audioService,
        INetworkService networkService,
        IMediaService mediaService,
        IWindowsSettingsService settingsService,
        IAppLogger logger)
    {
        _logger = logger;
        _mediaService = mediaService;
        _popup = new QuickSettingsForm(audioService, networkService, mediaService, settingsService, logger);
        _popup.ExitRequested += (_, _) => ExitApplication();

        _trayMenu = CreateTrayMenu();

        _applicationIcon = FluentIcon.CreateTrayIcon();
        _trayIcon = new NotifyIcon
        {
            Icon = _applicationIcon,
            Text = "Windows Quick Settings",
            Visible = true,
            ContextMenuStrip = _trayMenu
        };
        _trayIcon.MouseClick += OnTrayMouseClick;
    }

    private void OnTrayMouseClick(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        if (_popup.Visible) _popup.Hide();
        else ShowPopup();
    }

    private void ShowPopup()
    {
        try
        {
            _popup.ShowNear(Cursor.Position);
        }
        catch (Exception ex)
        {
            _logger.LogError("Das Quick-Settings-Popup konnte nicht geöffnet werden.", ex);
            _trayIcon.ShowBalloonTip(4000, "Quick Settings",
                $"Das Popup konnte nicht geöffnet werden: {ex.Message}", ToolTipIcon.Warning);
        }
    }

    private ContextMenuStrip CreateTrayMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Quick Settings öffnen", null, (_, _) => _openPopupAfterMenuClose = true);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Beenden", null, (_, _) => ExitApplication());
        menu.Closed += OnTrayMenuClosed;
        return menu;
    }

    private void OnTrayMenuClosed(object? sender, ToolStripDropDownClosedEventArgs e)
    {
        if (!_openPopupAfterMenuClose || _exiting) return;

        _openPopupAfterMenuClose = false;
        ShowPopup();
    }

    private void ExitApplication()
    {
        if (_exiting) return;
        _exiting = true;
        ExitThread();
    }

    protected override void ExitThreadCore()
    {
        DisposeResources();
        base.ExitThreadCore();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) DisposeResources();
        base.Dispose(disposing);
    }

    private void DisposeResources()
    {
        if (_resourcesDisposed) return;

        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _applicationIcon.Dispose();
        _trayMenu.Dispose();
        _popup.Dispose();
        _mediaService.Dispose();
        _resourcesDisposed = true;
    }
}
