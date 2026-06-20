using Win10BottomMenu.Infrastructure;
using Win10BottomMenu.Models;
using Win10BottomMenu.Services;

namespace Win10BottomMenu.UI.Controls;

public sealed class MediaPanel : RoundedCard
{
    private readonly IMediaService _mediaService;
    private readonly IAppLogger _logger;
    private readonly Label _title;
    private readonly Label _artist;
    private readonly Label _source;
    private readonly Button _previousButton;
    private readonly Button _playPauseButton;
    private readonly Button _nextButton;
    private CancellationTokenSource? _settledRefreshCancellation;
    private bool? _expectedPlayingState;
    private DateTime _expectedPlayingStateExpiresUtc;
    private bool _commandRunning;

    public MediaPanel(IMediaService mediaService, IAppLogger logger)
    {
        _mediaService = mediaService;
        _logger = logger;
        BackColor = Theme.Panel;
        Padding = new Padding(18, 12, 14, 12);

        var icon = Theme.Label(FluentGlyph.Music, 11);
        icon.Font = Theme.CreateIconFont(11);
        icon.ForeColor = Theme.Accent;
        icon.Dock = DockStyle.Fill;
        icon.TextAlign = ContentAlignment.MiddleLeft;

        _title = Theme.Label("Keine aktive Wiedergabe", 10, FontStyle.Bold);
        _title.Dock = DockStyle.Fill;
        _title.TextAlign = ContentAlignment.BottomLeft;
        _title.AutoEllipsis = true;
        _title.AccessibleName = "Aktueller Titel";

        _artist = Theme.Label("Starte Spotify oder einen anderen Player.", 8.5f);
        _artist.ForeColor = Theme.Muted;
        _artist.Dock = DockStyle.Fill;
        _artist.TextAlign = ContentAlignment.TopLeft;
        _artist.AutoEllipsis = true;
        _artist.AccessibleName = "Künstler";

        _source = Theme.Label(string.Empty, 8);
        _source.ForeColor = Theme.Muted;
        _source.Dock = DockStyle.Fill;
        _source.TextAlign = ContentAlignment.MiddleLeft;

        _previousButton = CreateMediaButton(FluentGlyph.Previous, "Vorheriger Titel");
        _playPauseButton = CreateMediaButton(FluentGlyph.Play, "Wiedergabe starten oder pausieren");
        _nextButton = CreateMediaButton(FluentGlyph.Next, "Nächster Titel");
        _previousButton.Click += async (_, _) => await RunCommandAsync(_mediaService.PreviousAsync);
        _playPauseButton.Click += async (_, _) =>
            await RunCommandAsync(_mediaService.TogglePlayPauseAsync, togglePlaybackState: true);
        _nextButton.Click += async (_, _) => await RunCommandAsync(_mediaService.NextAsync);

        var controls = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = Padding.Empty,
            Padding = new Padding(0, 4, 0, 0),
            BackColor = Theme.Panel
        };
        controls.Controls.Add(_previousButton);
        controls.Controls.Add(_playPauseButton);
        controls.Controls.Add(_nextButton);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 3,
            Margin = Padding.Empty,
            BackColor = Theme.Panel
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 30));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 144));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        layout.Controls.Add(icon, 0, 0);
        layout.SetRowSpan(icon, 2);
        layout.Controls.Add(_title, 1, 0);
        layout.Controls.Add(_artist, 1, 1);
        layout.Controls.Add(controls, 2, 0);
        layout.SetRowSpan(controls, 2);
        layout.Controls.Add(_source, 1, 2);
        layout.SetColumnSpan(_source, 2);
        Controls.Add(layout);

        _mediaService.StateChanged += OnMediaStateChanged;
        ApplyState(MediaState.Unavailable);
    }

    public void RefreshState() => _ = RefreshStateAsync();

    internal bool TryTogglePlayPause()
    {
        if (_commandRunning) return false;
        _ = RunCommandAsync(_mediaService.TogglePlayPauseAsync, togglePlaybackState: true);
        return true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _mediaService.StateChanged -= OnMediaStateChanged;
            _settledRefreshCancellation?.Cancel();
            _settledRefreshCancellation?.Dispose();
        }
        base.Dispose(disposing);
    }

    private async Task RefreshStateAsync()
    {
        try
        {
            ApplyState(await _mediaService.GetStateAsync());
        }
        catch (Exception ex)
        {
            _logger.LogError("Der Medienstatus konnte nicht geladen werden.", ex);
            ApplyState(MediaState.Unavailable);
        }
    }

    private async Task RunCommandAsync(Func<Task<bool>> command, bool togglePlaybackState = false)
    {
        if (_commandRunning) return;
        var expectedPlayingState = togglePlaybackState ? !_playPauseButton.Text.Equals(FluentGlyph.Pause, StringComparison.Ordinal) : (bool?)null;
        _commandRunning = true;
        SetButtonsEnabled(false);
        try
        {
            var succeeded = await command();
            if (!succeeded)
            {
                _logger.LogError("Der Medienbefehl wurde vom Player nicht ausgeführt.",
                    new InvalidOperationException("Die aktive Mediensitzung hat den Befehl abgelehnt."));
            }

            if (succeeded && expectedPlayingState.HasValue)
            {
                _expectedPlayingState = expectedPlayingState.Value;
                _expectedPlayingStateExpiresUtc = DateTime.UtcNow.AddSeconds(2);
            }
            ApplyState(await _mediaService.GetStateAsync());
            QueueSettledRefresh();
        }
        catch (Exception ex)
        {
            _logger.LogError("Der Medienbefehl ist fehlgeschlagen.", ex);
        }
        finally
        {
            _commandRunning = false;
        }
    }

    private void QueueSettledRefresh()
    {
        _settledRefreshCancellation?.Cancel();
        _settledRefreshCancellation?.Dispose();
        _settledRefreshCancellation = new CancellationTokenSource();
        _ = RefreshAfterPlayerSettledAsync(_settledRefreshCancellation.Token);
    }

    private async Task RefreshAfterPlayerSettledAsync(CancellationToken cancellationToken)
    {
        try
        {
            // Spotify und Browser bestätigen Skip-Befehle häufig vor dem Update der
            // Media-Properties. Zwei kurze Abgleiche decken beide Updatephasen ab.
            await Task.Delay(250, cancellationToken);
            ApplyState(await _mediaService.GetStateAsync());
            await Task.Delay(650, cancellationToken);
            ApplyState(await _mediaService.GetStateAsync());
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            _logger.LogError("Der Medienstatus konnte nach dem Titelwechsel nicht aktualisiert werden.", ex);
        }
    }

    private void OnMediaStateChanged(object? sender, MediaState state)
    {
        if (IsDisposed || Disposing) return;
        if (InvokeRequired)
        {
            try { BeginInvoke(() => ApplyState(state)); }
            catch (InvalidOperationException) { }
            return;
        }
        ApplyState(state);
    }

    private void ApplyState(MediaState state)
    {
        if (IsDisposed) return;
        if (_expectedPlayingState.HasValue)
        {
            if (state.IsPlaying == _expectedPlayingState.Value ||
                DateTime.UtcNow >= _expectedPlayingStateExpiresUtc)
            {
                _expectedPlayingState = null;
            }
            else
            {
                state = state with { IsPlaying = _expectedPlayingState.Value };
            }
        }
        _title.Text = state.Title;
        _artist.Text = state.Artist;
        _source.Text = state.IsAvailable ? state.Source : string.Empty;
        _playPauseButton.Text = state.IsPlaying ? FluentGlyph.Pause : FluentGlyph.Play;
        _playPauseButton.AccessibleName = state.IsPlaying ? "Wiedergabe pausieren" : "Wiedergabe starten";
        _previousButton.Enabled = !_commandRunning && state.CanPrevious;
        _playPauseButton.Enabled = !_commandRunning && state.CanPlayPause;
        _nextButton.Enabled = !_commandRunning && state.CanNext;
    }

    private void SetButtonsEnabled(bool enabled)
    {
        _previousButton.Enabled = enabled;
        _playPauseButton.Enabled = enabled;
        _nextButton.Enabled = enabled;
    }

    private static Button CreateMediaButton(string glyph, string accessibleName)
    {
        var button = Theme.IconButton(glyph, accessibleName);
        button.Size = new Size(40, 40);
        button.Margin = new Padding(3, 0, 3, 0);
        button.BackColor = Theme.ButtonColor;
        return button;
    }
}
