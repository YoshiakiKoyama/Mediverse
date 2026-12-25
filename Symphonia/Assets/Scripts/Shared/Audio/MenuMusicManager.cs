using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Maintains menu shuffle, previews and song history across scenes.</summary>
public sealed class MenuMusicManager : MonoBehaviour
{
    [Header("Piano Samples")]
    [Tooltip("Piano samples in ascending MIDI order, starting at A0 (21).")]
    [SerializeField] private AudioClip[] samples;

    [Header("Playback Settings")]
    [Tooltip("Seconds after the final note before shuffle or preview playback resumes.")]
    [SerializeField, Min(0f)] private float songEndDelay = 2f;

    public static MenuMusicManager Instance { get; private set; }
    public SongData CurrentSong => isPlaying ? currentSong : null;
    public bool IsPaused { get; private set; }
    public bool CanGoBack => isPlaying;
    private double previousDeadline = -1;
    public double Duration => isPlaying ? duration : 0;
    public double Elapsed => isPlaying ? Math.Clamp(Position, 0, duration) : 0;

    private readonly List<SongData> playlist = new();
    private readonly List<SongData> history = new();
    private MidiAudioPlayer player;
    private SongData currentSong;
    private double dspOrigin;
    private double duration;
    private double pausedAt;
    private bool isPlaying;
    private bool isPreviewing;

    private double Position => IsPaused ? pausedAt : AudioSettings.dspTime - dspOrigin;

    private void Awake()
    {
        if (Instance && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Long scheduling windows reserve voices before the notes sound.
        player = CreatePlayer(gameObject);

        SongLibrary.Refresh();
        playlist.AddRange(SongLibrary.Songs);
        SongLibrary.Refreshed += RefreshPlaylist;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Update()
    {
        if (!isPlaying || IsPaused)
        {
            return;
        }

        // The same DSP timeline owns the delay. Replacing the song cancels it.
        double pastEnd = Position - duration;
        if (pastEnd < MidiAudioPlayer.ReleaseSeconds)
        {
            player.Tick(dspOrigin, SettingsManager.MenuMusicVolume);
        }
        else if (pastEnd >= songEndDelay)
        {
            if (isPreviewing)
            {
                StartSong(currentSong, remember: false, preview: true);
            }
            else
            {
                PlayRandom();
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance != this)
        {
            return;
        }

        SongLibrary.Refreshed -= RefreshPlaylist;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Instance = null;
    }

    /// <summary>Shares the same piano samples without adding draft songs to menu history.</summary>
    internal MidiAudioPlayer CreatePlayer(GameObject owner)
    {
        return new MidiAudioPlayer(owner, pitch => samples[pitch - 21]);
    }

    /// <summary>Cancels menu playback and any pending preview or shuffle restart.</summary>
    public void Stop()
    {
        previousDeadline = -1;
        isPlaying = false;
        isPreviewing = false;
        IsPaused = false;
        player.Stop();
    }

    /// <summary>Switches between playback and pause without advancing the song during the pause.</summary>
    public void TogglePause()
    {
        if (!isPlaying)
        {
            return;
        }

        if (IsPaused)
        {
            dspOrigin = AudioSettings.dspTime - pausedAt;
            if (pausedAt < duration)
            {
                player.Tick(dspOrigin, SettingsManager.MenuMusicVolume, resuming: true);
            }

            IsPaused = false;
        }
        else
        {
            // Keep time spent in the end delay even though the UI stops at 100%.
            pausedAt = Position;
            player.Stop();
            IsPaused = true;
        }
    }

    /// <summary>Restart immediately, or go back on a second press within half a second.</summary>
    public void Previous()
    {
        if (!isPlaying) return;

        double now = Time.unscaledTimeAsDouble;
        if (now > previousDeadline || history.Count == 0)
        {
            StartSong(currentSong, remember: false);
            previousDeadline = now + 0.5;
            return;
        }

        int index = history.Count - 1;
        var song = history[index];
        history.RemoveAt(index);

        StartSong(song, remember: false);
    }

    /// <summary>Starts a playable track immediately, avoiding consecutive repeats when possible.</summary>
    public void PlayRandom()
    {
        if (playlist.Count == 0)
        {
            return;
        }

        // Skip the current slot without retrying random guesses.
        int previous = playlist.Count > 1 ? playlist.IndexOf(currentSong) : -1;
        int choices = previous >= 0 ? playlist.Count - 1 : playlist.Count;
        int index = UnityEngine.Random.Range(0, choices);
        if (previous >= 0 && index >= previous)
        {
            index++;
        }

        StartSong(playlist[index], remember: true);
    }

    /// <summary>Loops a selection until another song starts or shuffle resumes.</summary>
    public void PlayTrack(SongData song) => StartSong(song, remember: true);

    public void Preview(SongData song) => StartSong(song, remember: true, preview: true);

    private void RefreshPlaylist()
    {
        playlist.Clear();
        playlist.AddRange(SongLibrary.Songs);
        for (int i = history.Count - 1; i >= 0; i--)
        {
            var updated = SongLibrary.Find(history[i].Id);
            if (updated == null)
            {
                history.RemoveAt(i);
            }
            else
            {
                history[i] = updated;
            }
        }

        // Keep the DSP origin when only metadata or folder names changed.
        currentSong = SongLibrary.Find(currentSong?.Id);
        if (currentSong == null)
        {
            Stop();
            if (IsMenuScene(SceneManager.GetActiveScene().name))
            {
                PlayRandom();
            }
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        if (!Instance)
        {
            Instantiate(Resources.Load<MenuMusicManager>("MenuMusicManager"));
        }
    }

    private static bool IsMenuScene(string name)
    {
        return name == "ImportScene" || name == "MainMenuScene" || name == "SettingsScene" || name == "SongSelectScene";
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!IsMenuScene(scene.name))
        {
            Stop();
            return;
        }

        bool selecting = scene.name == "SongSelectScene";
        if (selecting && !isPlaying)
        {
            // Resolve the gameplay selection before shuffle can schedule any audio.
            var returning = SongLibrary.Find(SongSelection.SelectedSong?.Id);
            if (returning != null)
            {
                Preview(returning);
                return;
            }
        }

        if (!isPlaying)
        {
            PlayRandom();
        }

        // Change only what happens at the end. Keep the current DSP origin and pause state.
        isPreviewing = selecting;
    }

    private void StartSong(SongData song, bool remember, bool preview = false)
    {
        if (song.Notes.Count == 0)
        {
            playlist.Remove(song);
            return;
        }
        // Keep a maximum of 100 history entries.
        if (remember && currentSong != null && currentSong != song)
        {
            if (history.Count == 100)
            {
                history.RemoveAt(0);
            }

            history.Add(currentSong);
        }

        Stop();
        isPreviewing = preview;
        currentSong = song;
        duration = song.Duration;
        player.Prepare(song.Notes);

        // Only previews use the optional offset. Shuffle still skips leading silence.
        double firstNote = song.Notes[0].startTime;
        double offset = preview ? Math.Max(firstNote, song.Metadata.previewTime) : firstNote;
        dspOrigin = AudioSettings.dspTime + 0.05 - offset;
        isPlaying = true;
        player.Tick(dspOrigin, SettingsManager.MenuMusicVolume, resuming: offset > firstNote);
    }
}
