namespace Win10BottomMenu.Models;

public sealed record MediaState(
    bool IsAvailable,
    string Title,
    string Artist,
    string Source,
    bool IsPlaying,
    bool CanPlayPause,
    bool CanPrevious,
    bool CanNext)
{
    public static MediaState Unavailable { get; } = new(
        false, "Keine aktive Wiedergabe", "Starte Spotify oder einen anderen Player.",
        string.Empty, false, false, false, false);
}
