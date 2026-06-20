using Win10BottomMenu.Infrastructure;
using Win10BottomMenu.Services;
using Win10BottomMenu.UI.Controls;

namespace Win10BottomMenu.UI;

public sealed class QuickSettingsForm : Form
{
    private const int WmHotKey = 0x0312;
    private const int PlayPauseHotKeyId = 1;

    private readonly AudioPanel _audioPanel;
    private readonly NetworkPanel _networkPanel;
    private readonly MediaPanel _mediaPanel;
    private readonly Button _menuButton;
    private readonly KeyboardFocusTarget _keyboardFocusTarget;
    private readonly SystemActionsMenu _actionsMenu;
    private bool _actionsMenuOpen;
    private bool _playPauseHotKeyRegistered;

    public event EventHandler? ExitRequested;

    public QuickSettingsForm(
        IAudioService audioService,
        INetworkService networkService,
        IMediaService mediaService,
        IWindowsSettingsService settingsService,
        IAppLogger logger)
    {
        Text = "Quick Settings";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        ClientSize = new Size(460, 554);
        BackColor = Theme.Background;
        Font = Theme.CreateFont(9);
        _audioPanel = new AudioPanel(audioService, logger) { Dock = DockStyle.Fill };
        _networkPanel = new NetworkPanel(networkService) { Dock = DockStyle.Fill };
        _mediaPanel = new MediaPanel(mediaService, logger) { Dock = DockStyle.Fill };
        _actionsMenu = new SystemActionsMenu(this, settingsService);
        _actionsMenu.ExitRequested += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);
        _actionsMenu.Closed += OnActionsMenuClosed;

        _menuButton = Theme.IconButton(FluentGlyph.More, "Weitere Aktionen");
        _menuButton.Dock = DockStyle.Right;
        _menuButton.TabStop = false;
        _menuButton.Click += (_, _) => ShowActionsMenu();

        var header = CreateHeader();
        _keyboardFocusTarget = new KeyboardFocusTarget();

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            GrowStyle = TableLayoutPanelGrowStyle.FixedSize,
            BackColor = Theme.Background,
            Margin = Padding.Empty,
            Padding = new Padding(14, 0, 14, 14)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 190));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 142));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(header, 0, 0);
        layout.Controls.Add(_audioPanel, 0, 1);
        layout.Controls.Add(_mediaPanel, 0, 3);
        layout.Controls.Add(_networkPanel, 0, 5);
        Controls.Add(layout);
        Controls.Add(_keyboardFocusTarget);
        _keyboardFocusTarget.BringToFront();
        RegisterMouseFocusReset(layout);

        Deactivate += (_, _) => BeginInvoke(() =>
        {
            if (!_actionsMenuOpen && !_audioPanel.IsDeviceDropDownOpen &&
                Visible && !ContainsFocus)
            {
                Hide();
            }
        });
        KeyPreview = true;
        KeyDown += (_, args) =>
        {
            if (args.KeyCode == Keys.Escape)
            {
                Hide();
                return;
            }

        };
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmHotKey && m.WParam.ToInt32() == PlayPauseHotKeyId)
        {
            _mediaPanel.TryTogglePlayPause();
            return;
        }

        base.WndProc(ref m);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        _ = NativeMethods.TryEnableRoundedCorners(Handle);
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);

        if (Visible && IsHandleCreated && !_playPauseHotKeyRegistered)
        {
            _playPauseHotKeyRegistered = NativeMethods.TryRegisterHotKey(
                Handle, PlayPauseHotKeyId, Keys.Space);
        }
        else if (!Visible && IsHandleCreated && _playPauseHotKeyRegistered)
        {
            NativeMethods.UnregisterHotKey(Handle, PlayPauseHotKeyId);
            _playPauseHotKeyRegistered = false;
        }
    }

    public void ShowNear(Point anchor)
    {
        _audioPanel.RefreshState();
        _mediaPanel.RefreshState();
        _networkPanel.RefreshState();

        var workingArea = Screen.FromPoint(anchor).WorkingArea;
        const int margin = 12;
        Location = new Point(
            Math.Max(workingArea.Left + margin, workingArea.Right - Width - margin),
            Math.Max(workingArea.Top + margin, workingArea.Bottom - Height - margin));

        Show();
        Activate();
        ActiveControl = _keyboardFocusTarget;
        _keyboardFocusTarget.Focus();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (IsHandleCreated && _playPauseHotKeyRegistered)
            {
                NativeMethods.UnregisterHotKey(Handle, PlayPauseHotKeyId);
                _playPauseHotKeyRegistered = false;
            }
            _actionsMenu.Dispose();
        }
        base.Dispose(disposing);
    }

    private Panel CreateHeader()
    {
        var header = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Background,
            Margin = Padding.Empty
        };
        var title = Theme.Label("Schnelleinstellungen", 14, FontStyle.Bold);
        title.Dock = DockStyle.Fill;
        title.TextAlign = ContentAlignment.MiddleLeft;
        title.AccessibleRole = AccessibleRole.StaticText;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = new Padding(2, 10, 0, 8),
            BackColor = Theme.Background
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42));
        layout.Controls.Add(title, 0, 0);
        layout.Controls.Add(_menuButton, 1, 0);
        header.Controls.Add(layout);
        return header;
    }

    private void ShowActionsMenu()
    {
        _actionsMenuOpen = true;
        var location = new Point(_menuButton.Width - _actionsMenu.PreferredSize.Width, _menuButton.Height + 4);
        _actionsMenu.Show(_menuButton, location);
    }

    private void OnActionsMenuClosed(object? sender, ToolStripDropDownClosedEventArgs e)
    {
        _actionsMenuOpen = false;
        BeginInvoke(() =>
        {
            if (Visible && !ContainsFocus)
            {
                Hide();
                return;
            }
            ClearChildFocus();
        });
    }

    private void RegisterMouseFocusReset(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            if (child is Button or DirectTrackBar)
            {
                child.MouseUp += (_, _) => BeginInvoke(ClearChildFocus);
            }
            else if (child is ComboBox comboBox)
            {
                comboBox.DropDownClosed += (_, _) => BeginInvoke(ClearChildFocus);
            }

            if (child.HasChildren) RegisterMouseFocusReset(child);
        }
    }

    private void ClearChildFocus()
    {
        if (IsDisposed || Disposing || !Visible) return;
        ActiveControl = _keyboardFocusTarget;
        _keyboardFocusTarget.Focus();
    }

    private sealed class KeyboardFocusTarget : Control
    {
        internal KeyboardFocusTarget()
        {
            SetStyle(ControlStyles.Selectable, true);
            TabStop = false;
            Size = new Size(1, 1);
            Location = Point.Empty;
            AccessibleRole = AccessibleRole.None;
        }
    }

}
