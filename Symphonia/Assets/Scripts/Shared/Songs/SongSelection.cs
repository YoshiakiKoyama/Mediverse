using UnityEngine;

/// <summary>Selects manual judgment or automatic demonstration playback.</summary>
public enum GameplayMode
{
    Play,
    Watch
}

/// <summary>Carries the chosen song and mode into gameplay and retries.</summary>
public static class SongSelection
{
    public static SongData SelectedSong { get; private set; }
    public static GameplayMode SelectedMode { get; private set; } = GameplayMode.Play;
    public static bool IsWatching => SelectedMode == GameplayMode.Watch;

    /// <summary>Stores the chosen song and mode for the next gameplay scene.</summary>
    public static void Select(SongData song, GameplayMode mode)
    {
        SelectedSong = song;
        SelectedMode = mode;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset() => Select(null, GameplayMode.Play);
}
