using Win10BottomMenu.Services;

namespace Win10BottomMenu.UI.Controls;

internal sealed class SystemActionsMenu : ContextMenuStrip
{
    private readonly IWin32Window _owner;

    internal SystemActionsMenu(IWin32Window owner, IWindowsSettingsService settingsService)
    {
        _owner = owner;
        BackColor = Theme.Elevated;
        ForeColor = Theme.Text;
        Font = Theme.CreateFont(9);
        Renderer = new DarkMenuRenderer();
        ShowImageMargin = true;
        Padding = new Padding(4);

        AddAction("Sound-Einstellungen", FluentGlyph.SoundSettings, settingsService.OpenSoundSettings);
        AddAction("Netzwerk-Einstellungen", FluentGlyph.Wifi, settingsService.OpenNetworkSettings);
        AddAction("Bluetooth-Einstellungen", FluentGlyph.Bluetooth, settingsService.OpenBluetoothSettings);
        AddAction("Anzeige-Einstellungen", FluentGlyph.Display, settingsService.OpenDisplaySettings);
        AddAction("Taskleisten-Einstellungen", FluentGlyph.Taskbar, settingsService.OpenTaskbarSettings);
        Items.Add(new ToolStripSeparator());
        AddAction("Geräte-Manager", FluentGlyph.Device, settingsService.OpenDeviceManager);
        Items.Add(new ToolStripSeparator());

        var exitItem = new ToolStripMenuItem("Win10BottomMenu beenden", FluentIcon.CreateBitmap(FluentGlyph.Power));
        exitItem.Click += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);
        Items.Add(exitItem);
    }

    internal event EventHandler? ExitRequested;

    private void AddAction(string text, string glyph, Func<bool> action)
    {
        var item = new ToolStripMenuItem(text, FluentIcon.CreateBitmap(glyph));
        item.Padding = new Padding(2, 3, 8, 3);
        item.Click += (_, _) => SettingsActionRunner.Run(_owner, action, text);
        Items.Add(item);
    }

    private sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        internal DarkMenuRenderer() : base(new DarkColorTable())
        {
            RoundedEdges = true;
        }
    }

    private sealed class DarkColorTable : ProfessionalColorTable
    {
        public override Color MenuItemSelected => Theme.ButtonHover;
        public override Color MenuItemBorder => Theme.ButtonHover;
        public override Color ToolStripDropDownBackground => Theme.Elevated;
        public override Color ImageMarginGradientBegin => Theme.Elevated;
        public override Color ImageMarginGradientMiddle => Theme.Elevated;
        public override Color ImageMarginGradientEnd => Theme.Elevated;
        public override Color MenuBorder => Theme.Border;
        public override Color SeparatorDark => Theme.Border;
        public override Color SeparatorLight => Theme.Border;
    }
}
