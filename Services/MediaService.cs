using Windows.Media.Control;
using Win10BottomMenu.Models;
using System.Runtime.InteropServices;

namespace Win10BottomMenu.Services;

public sealed class MediaService : IMediaService
{
    private readonly SemaphoreSlim _initializationLock = new(1, 1);
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private GlobalSystemMediaTransportControlsSession? _session;
    private bool _disposed;

    public event EventHandler<MediaState>? StateChanged;

    public async Task<MediaState> GetStateAsync()
    {
        if (_disposed) return MediaState.Unavailable;
        await EnsureInitializedAsync().ConfigureAwait(false);
        return await ReadStateAsync().ConfigureAwait(false);
    }

    public Task<bool> TogglePlayPauseAsync() => RunCommandAsync(
        session => session.TryTogglePlayPauseAsync().AsTask());

    public Task<bool> PreviousAsync() => RunCommandAsync(
        session => session.TrySkipPreviousAsync().AsTask());

    public Task<bool> NextAsync() => RunCommandAsync(
        session => session.TrySkipNextAsync().AsTask());

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        DetachSession();
        if (_manager is not null)
        {
            _manager.CurrentSessionChanged -= OnCurrentSessionChanged;
            _manager.SessionsChanged -= OnSessionsChanged;
        }
        _initializationLock.Dispose();
    }

    private async Task EnsureInitializedAsync()
    {
        if (_manager is not null || _disposed) return;
        await _initializationLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_manager is not null || _disposed) return;
            _manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            _manager.CurrentSessionChanged += OnCurrentSessionChanged;
            _manager.SessionsChanged += OnSessionsChanged;
            AttachSession(_manager.GetCurrentSession());
        }
        finally
        {
            _initializationLock.Release();
        }
    }

    private async Task<MediaState> ReadStateAsync()
    {
        var session = _session;
        if (session is null) return MediaState.Unavailable;

        try
        {
            var properties = await session.TryGetMediaPropertiesAsync();
            var playback = session.GetPlaybackInfo();
            var controls = playback.Controls;
            var source = GetSourceName(session.SourceAppUserModelId);
            return new MediaState(
                true,
                string.IsNullOrWhiteSpace(properties.Title) ? "Unbekannter Titel" : properties.Title,
                string.IsNullOrWhiteSpace(properties.Artist) ? source : properties.Artist,
                source,
                playback.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing,
                controls.IsPlayPauseToggleEnabled,
                controls.IsPreviousEnabled,
                controls.IsNextEnabled);
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException or UnauthorizedAccessException)
        {
            return MediaState.Unavailable;
        }
    }

    private async Task<bool> RunCommandAsync(
        Func<GlobalSystemMediaTransportControlsSession, Task<bool>> command)
    {
        if (_disposed) return false;
        await EnsureInitializedAsync().ConfigureAwait(false);
        var session = _session;
        if (session is null) return false;

        try
        {
            var result = await command(session).ConfigureAwait(false);
            await PublishStateAsync().ConfigureAwait(false);
            return result;
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private void AttachSession(GlobalSystemMediaTransportControlsSession? session)
    {
        if (ReferenceEquals(_session, session)) return;
        DetachSession();
        _session = session;
        if (_session is null) return;
        _session.MediaPropertiesChanged += OnMediaPropertiesChanged;
        _session.PlaybackInfoChanged += OnPlaybackInfoChanged;
    }

    private void DetachSession()
    {
        if (_session is null) return;
        _session.MediaPropertiesChanged -= OnMediaPropertiesChanged;
        _session.PlaybackInfoChanged -= OnPlaybackInfoChanged;
        _session = null;
    }

    private void OnCurrentSessionChanged(
        GlobalSystemMediaTransportControlsSessionManager sender,
        CurrentSessionChangedEventArgs args)
    {
        AttachSession(sender.GetCurrentSession());
        _ = PublishStateAsync();
    }

    private void OnSessionsChanged(
        GlobalSystemMediaTransportControlsSessionManager sender,
        SessionsChangedEventArgs args)
    {
        AttachSession(sender.GetCurrentSession());
        _ = PublishStateAsync();
    }

    private void OnMediaPropertiesChanged(
        GlobalSystemMediaTransportControlsSession sender,
        MediaPropertiesChangedEventArgs args) => _ = PublishStateAsync();

    private void OnPlaybackInfoChanged(
        GlobalSystemMediaTransportControlsSession sender,
        PlaybackInfoChangedEventArgs args) => _ = PublishStateAsync();

    private async Task PublishStateAsync()
    {
        if (_disposed) return;
        var state = await ReadStateAsync().ConfigureAwait(false);
        StateChanged?.Invoke(this, state);
    }

    private static string GetSourceName(string sourceAppUserModelId)
    {
        if (string.IsNullOrWhiteSpace(sourceAppUserModelId)) return "Media Player";
        if (sourceAppUserModelId.Contains("Spotify", StringComparison.OrdinalIgnoreCase)) return "Spotify";
        if (sourceAppUserModelId.Contains("Chrome", StringComparison.OrdinalIgnoreCase)) return "Google Chrome";
        if (sourceAppUserModelId.Contains("Edge", StringComparison.OrdinalIgnoreCase)) return "Microsoft Edge";
        if (sourceAppUserModelId.Contains("Firefox", StringComparison.OrdinalIgnoreCase)) return "Firefox";
        return Path.GetFileNameWithoutExtension(sourceAppUserModelId);
    }
}
