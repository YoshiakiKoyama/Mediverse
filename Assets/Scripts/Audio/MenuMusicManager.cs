using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class MenuMusicManager : MonoBehaviour
{
    [Tooltip("Piano samples in MIDI order, starting at A0 (21).")]
    [SerializeField] private AudioClip[] samples;

    public static MenuMusicManager Instance { get; private set; }
    public IReadOnlyList<TextAsset> Songs { get; private set; }
    public TextAsset CurrentSong => playing ? current : null;
    public bool IsPaused { get; private set; }
    public bool CanGoBack => history.Count > 0;
    public double Duration => playing ? duration : 0;
    public double Elapsed => !playing ? 0 : IsPaused ? pausedAt :
        Math.Clamp(AudioSettings.dspTime - origin, 0, duration);

    private readonly List<TextAsset> playlist = new();
    private readonly List<TextAsset> history = new();
    private MidiAudioPlayer player;
    private TextAsset current;
    private double origin, duration, pausedAt;
    private bool playing;

    // Also initialize when entering Play Mode directly from any scene.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        if (!Instance) Instantiate(Resources.Load<MenuMusicManager>("MenuMusicManager"));
    }

    private void Awake()
    {
        if (Instance && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        // Keep notes queued while Unity activates the next menu scene.
        player = new MidiAudioPlayer(gameObject, pitch => samples[pitch - 21], lookAhead: 1.0);
        var songs = Resources.LoadAll<TextAsset>("Midi");
        Array.Sort(songs, (a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
        Songs = songs;
        playlist.AddRange(songs);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        switch (scene.name)
        {
            case "MainMenuScene":
            case "SongSelectScene":
            case "SettingsScene":
                if (!playing) PlayRandom();
                break;
            default:
                Stop();
                break;
        }
    }

    public void Stop()
    {
        playing = false;
        IsPaused = false;
        player.Stop();
    }

    public void TogglePause()
    {
        if (!playing) return;
        if (IsPaused)
        {
            origin = AudioSettings.dspTime - pausedAt;
            player.Tick(origin, resuming: true);
            IsPaused = false;
        }
        else
        {
            pausedAt = Elapsed;
            player.Stop();
            IsPaused = true;
        }
    }

    public void Previous()
    {
        if (!CanGoBack) return;
        int index = history.Count - 1;
        var song = history[index];
        history.RemoveAt(index);
        StartSong(song, remember: false);
    }

    private void Update()
    {
        if (!playing || IsPaused) return;
        if (AudioSettings.dspTime >= origin + duration + MidiAudioPlayer.ReleaseSeconds)
            PlayRandom();
        else
            player.Tick(origin);
    }

    public void PlayRandom()
    {
        var lastSong = current;
        while (playlist.Count > 0)
        {
            // Draw from all indices except the last song's slot.
            int previous = playlist.Count > 1 ? playlist.IndexOf(lastSong) : -1;
            int choices = previous >= 0 ? playlist.Count - 1 : playlist.Count;
            int index = UnityEngine.Random.Range(0, choices);
            if (previous >= 0 && index >= previous) index++;
            if (Preview(playlist[index]).count > 0) return;
            playlist.RemoveAt(index);
        }
    }

    public (double duration, int count) Preview(TextAsset song) => StartSong(song, remember: true);

    private (double duration, int count) StartSong(TextAsset song, bool remember)
    {
        var chart = MidiSongReader.ReadSong(song);
        var notes = chart.notes;
        if (notes.Count == 0) return (0, 0);

        if (remember && current && current != song)
        {
            if (history.Count == 100) history.RemoveAt(0);
            history.Add(current);
        }
        Stop();
        current = song;
        duration = chart.duration;
        player.Prepare(notes);
        // Skip leading MIDI silence so the selection is audible immediately.
        origin = AudioSettings.dspTime + 0.05 - notes[0].startTime;
        playing = true;
        player.Tick(origin);
        return (duration, notes.Count);
    }
}
