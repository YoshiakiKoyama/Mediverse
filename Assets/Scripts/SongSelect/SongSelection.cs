using System;
using UnityEngine;

public enum GameplayMode { Play, Watch }

public static class SongSelection
{
    public static TextAsset SelectedSong { get; private set; }
    public static GameplayMode SelectedMode { get; private set; } = GameplayMode.Play;
    public static bool IsWatching => SelectedMode == GameplayMode.Watch;

    public static void Select(TextAsset song, GameplayMode mode)
    {
        SelectedSong = song;
        SelectedMode = mode;
    }

    public static string Title(TextAsset song)
    {
        if (!song) return "Unknown Song";
        string name = song.name;
        return name.EndsWith(".mid", StringComparison.OrdinalIgnoreCase)
            ? name.Substring(0, name.Length - 4) : name;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset() => Select(null, GameplayMode.Play);
}
