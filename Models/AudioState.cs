namespace Win10BottomMenu.Models;

public sealed record AudioState(
    string DefaultDeviceName,
    float MasterVolume,
    bool IsMuted,
    IReadOnlyList<AudioDeviceInfo> PlaybackDevices);
