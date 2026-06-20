namespace Win10BottomMenu.Services;

public interface IWindowsSettingsService
{
    bool OpenSoundSettings();
    bool OpenNetworkSettings();
    bool OpenBluetoothSettings();
    bool OpenDisplaySettings();
    bool OpenTaskbarSettings();
    bool OpenDeviceManager();
}
