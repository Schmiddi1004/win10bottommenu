using Win10BottomMenu.Infrastructure;
using Win10BottomMenu.Services;
using Win10BottomMenu.UI;

namespace Win10BottomMenu.App;

internal static class AppBootstrapper
{
    public static MainTrayApplicationContext Create(IAppLogger logger)
    {
        IAudioService audio = new AudioService();
        INetworkService network = new NetworkService();
        IMediaService media = new MediaService();
        IWindowsSettingsService settings = new WindowsSettingsService();

        return new MainTrayApplicationContext(audio, network, media, settings, logger);
    }
}
