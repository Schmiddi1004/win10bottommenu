using System.Diagnostics;

namespace Win10BottomMenu.Services;

public sealed class WindowsSettingsService : IWindowsSettingsService
{
    public bool OpenSoundSettings() => Open("ms-settings:sound");
    public bool OpenNetworkSettings() => Open("ms-settings:network");
    public bool OpenBluetoothSettings() => Open("ms-settings:bluetooth");
    public bool OpenDisplaySettings() => Open("ms-settings:display");
    public bool OpenTaskbarSettings() => Open("ms-settings:taskbar");
    public bool OpenDeviceManager() => Open("devmgmt.msc");

    private static bool Open(string target)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
            return process is not null;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return false;
        }
    }
}
