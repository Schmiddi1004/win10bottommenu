using Win10BottomMenu.Models;

namespace Win10BottomMenu.Services;

public interface IAudioService
{
    AudioState GetState();
    void SetMasterVolume(float volume);
    void SetMuted(bool muted);
    bool TrySetDefaultDevice(string deviceId, out string? errorMessage);
}
