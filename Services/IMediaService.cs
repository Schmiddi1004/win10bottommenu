using Win10BottomMenu.Models;

namespace Win10BottomMenu.Services;

public interface IMediaService : IDisposable
{
    event EventHandler<MediaState>? StateChanged;
    Task<MediaState> GetStateAsync();
    Task<bool> TogglePlayPauseAsync();
    Task<bool> PreviousAsync();
    Task<bool> NextAsync();
}
