using System.Runtime.InteropServices;
using Win10BottomMenu.Infrastructure;
using Win10BottomMenu.Models;
using Win10BottomMenu.Services;

namespace Win10BottomMenu.UI.Controls;

public sealed class AudioPanel : RoundedCard
{
    private readonly IAudioService _audioService;
    private readonly IAppLogger _logger;
    private readonly Label _deviceLabel;
    private readonly Label _volumeLabel;
    private readonly DirectTrackBar _volumeSlider;
    private readonly Button _muteButton;
    private readonly DarkComboBox _devices;
    private bool _isMuted;
    private bool _updating;

    public AudioPanel(IAudioService audioService, IAppLogger logger)
    {
        _audioService = audioService;
        _logger = logger;
        BackColor = Theme.Panel;
        Padding = new Padding(18, 14, 18, 14);

        var title = CreateSectionTitle(FluentGlyph.Speaker, "Audio");

        _deviceLabel = Theme.Label("Audiogerät wird geladen …", 9);
        _deviceLabel.Dock = DockStyle.Fill;
        _deviceLabel.TextAlign = ContentAlignment.MiddleLeft;
        _deviceLabel.AutoEllipsis = true;
        _deviceLabel.AccessibleName = "Aktuelles Ausgabegerät";

        _volumeSlider = new DirectTrackBar
        {
            Dock = DockStyle.Fill,
            Minimum = 0,
            Maximum = 100,
            BackColor = Theme.Panel,
            Margin = new Padding(0, 8, 10, 8)
        };
        _volumeSlider.AccessibleName = "Lautstärke";
        _volumeSlider.ValueChanged += (_, _) => SetVolume();

        _volumeLabel = Theme.Label("– %", 9);
        _volumeLabel.Dock = DockStyle.Fill;
        _volumeLabel.TextAlign = ContentAlignment.MiddleRight;

        _muteButton = Theme.IconButton(FluentGlyph.Speaker, "Stummschaltung umschalten");
        _muteButton.AccessibleName = "Stummschaltung umschalten";
        _muteButton.Dock = DockStyle.Fill;
        _muteButton.Margin = new Padding(8, 5, 0, 5);
        _muteButton.Click += (_, _) => ToggleMute();

        _devices = new DarkComboBox
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 4, 0, 0)
        };
        _devices.AccessibleName = "Ausgabegerät auswählen";
        _devices.SelectionChangeCommitted += (_, _) => ChangeDevice();

        var volumeLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = Theme.Panel
        };
        volumeLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        volumeLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 56));
        volumeLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 46));
        volumeLayout.Controls.Add(_volumeSlider, 0, 0);
        volumeLayout.Controls.Add(_volumeLabel, 1, 0);
        volumeLayout.Controls.Add(_muteButton, 2, 0);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = Theme.Panel
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(title, 0, 0);
        layout.Controls.Add(_deviceLabel, 0, 1);
        layout.Controls.Add(volumeLayout, 0, 2);
        layout.Controls.Add(_devices, 0, 3);
        Controls.Add(layout);
    }

    public void RefreshState()
    {
        try
        {
            _updating = true;
            var state = _audioService.GetState();
            var volume = (int)Math.Round(state.MasterVolume * 100);

            _volumeSlider.Value = Math.Clamp(volume, 0, 100);
            _volumeLabel.Text = $"{volume} %";
            _isMuted = state.IsMuted;
            _muteButton.Text = _isMuted ? FluentGlyph.SpeakerMute : FluentGlyph.Speaker;
            _muteButton.BackColor = _isMuted ? Theme.ButtonPressed : Theme.ButtonColor;
            _deviceLabel.Text = state.DefaultDeviceName;
            BindDevices(state.PlaybackDevices);
            Enabled = true;
        }
        catch (Exception ex) when (IsRecoverableAudioError(ex))
        {
            _logger.LogError("Der Audiozustand konnte nicht geladen werden.", ex);
            _deviceLabel.Text = "Audio nicht verfügbar";
            _deviceLabel.AccessibleDescription = ex.Message;
            Enabled = false;
        }
        finally
        {
            _updating = false;
        }
    }

    internal bool IsDeviceDropDownOpen => _devices.IsDropDownOpen;

    private void BindDevices(IReadOnlyList<AudioDeviceInfo> devices)
    {
        _devices.BeginUpdate();
        try
        {
            _devices.Items.Clear();
            foreach (var device in devices) _devices.Items.Add(device);
            _devices.SelectedItem = devices.FirstOrDefault(device => device.IsDefault);
        }
        finally
        {
            _devices.EndUpdate();
        }
    }

    private void SetVolume()
    {
        if (_updating) return;
        try
        {
            _audioService.SetMasterVolume(_volumeSlider.Value / 100f);
            _volumeLabel.Text = $"{_volumeSlider.Value} %";
        }
        catch (Exception ex) when (IsRecoverableAudioError(ex))
        {
            _logger.LogError("Die Lautstärke konnte nicht geändert werden.", ex);
            RefreshState();
        }
    }

    private void ToggleMute()
    {
        try
        {
            _audioService.SetMuted(!_isMuted);
            RefreshState();
        }
        catch (Exception ex) when (IsRecoverableAudioError(ex))
        {
            _logger.LogError("Der Mute-Zustand konnte nicht geändert werden.", ex);
            RefreshState();
        }
    }

    private void ChangeDevice()
    {
        if (_updating || _devices.SelectedItem is not AudioDeviceInfo device) return;
        if (!_audioService.TrySetDefaultDevice(device.Id, out var errorMessage))
        {
            MessageBox.Show(this, $"Das Standardgerät konnte nicht geändert werden.\n\n{errorMessage}",
                "Audio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        RefreshState();
    }

    private static bool IsRecoverableAudioError(Exception exception) =>
        exception is COMException or InvalidCastException or InvalidOperationException;

    private static TableLayoutPanel CreateSectionTitle(string glyph, string text)
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Margin = Padding.Empty,
            BackColor = Theme.Panel
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 30));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var icon = Theme.Label(glyph, 11);
        icon.Font = Theme.CreateIconFont(11);
        icon.ForeColor = Theme.Accent;
        icon.Dock = DockStyle.Fill;
        icon.TextAlign = ContentAlignment.MiddleLeft;

        var label = Theme.Label(text, 11, FontStyle.Bold);
        label.Dock = DockStyle.Fill;
        label.TextAlign = ContentAlignment.MiddleLeft;
        panel.Controls.Add(icon, 0, 0);
        panel.Controls.Add(label, 1, 0);
        return panel;
    }
}
