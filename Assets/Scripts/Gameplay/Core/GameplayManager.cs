using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

/// <summary>Coordinates gameplay, pause, results and scene transitions.</summary>
[DefaultExecutionOrder(-150)]
public sealed class GameplayManager : MonoBehaviour
{
    [Header("Playback")]
    [SerializeField] private MidiSongReader midiReader;
    [SerializeField] private SongClock songClock;
    [SerializeField] private MidiAutoPlayer autoPlayer;
    [SerializeField] private AudioSource pianoAudio;

    [Header("Gameplay")]
    [FormerlySerializedAs("judge")]
    [SerializeField] private RhythmJudge rhythmJudge;
    [SerializeField] private MidiKeyboardInput midiInput;
    [FormerlySerializedAs("ui")]
    [SerializeField] private GameplayUI gameplayUI;

    [Header("Results")]
    [Tooltip("Seconds to wait after the last note ends before showing results.")]
    [SerializeField, Min(0)] private float resultsDelay = 2f;

    public GameplayMode Mode { get; private set; }
    public GameplayState State { get; private set; } = GameplayState.Preparing;
    public bool IsPlaying => State == GameplayState.Playing;

    private string playerAtStart;
    private bool wasAudioPaused;
    private int lastJudgedCount;

    private void Awake()
    {
        Mode = SongSelection.SelectedMode;
        wasAudioPaused = AudioListener.pause;
    }

    private void Start()
    {
        if (midiReader.LoadedSong == null)
        {
            Debug.LogWarning("No playable songs found. Import a MIDI file from the main menu.");
            State = GameplayState.Loading;
            SceneManager.LoadSceneAsync("MainMenuScene");
            return;
        }

        if (Mode == GameplayMode.Play) playerAtStart = ProfileManager.BeginPlay();
        gameplayUI.Initialize(midiReader.LoadedSong, Mode);
        State = GameplayState.Playing;
        gameplayUI.ShowGameplay();
    }

    private void Update()
    {
        // Handle Escape before SongClock samples the frame so a pause cannot advance judgment.
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
        {
            TogglePause();
        }
    }

    private void LateUpdate()
    {
        if (!IsPlaying)
        {
            return;
        }

        if (lastJudgedCount != rhythmJudge.TotalJudged)
        {
            lastJudgedCount = rhythmJudge.TotalJudged;
            gameplayUI.SetLiveAccuracy(rhythmJudge.LiveAccuracy);
        }

        if (songClock.SongTime >= midiReader.SongDuration + resultsDelay)
        {
            EndSong();
        }
    }

    private void OnDisable()
    {
        if (State == GameplayState.Paused)
        {
            AudioListener.pause = wasAudioPaused;
        }
    }

    /// <summary>Switches between playback and pause without advancing the song during the pause.</summary>
    public void TogglePause()
    {
        if (IsPlaying)
        {
            PauseGame();
        }
        else if (State == GameplayState.Paused)
        {
            ResumeGame();
        }
    }

    /// <summary>Pauses audio scheduling and input while keeping the MIDI port open.</summary>
    public void PauseGame()
    {
        if (!IsPlaying)
        {
            return;
        }

        State = GameplayState.Paused;
        // Unity freezes DSP time, including the remaining delay on scheduled voices.
        AudioListener.pause = true;
        midiInput.SetPaused(true);
        gameplayUI.ShowPause();
    }

    /// <summary>Restores input and audio at the paused position.</summary>
    public void ResumeGame()
    {
        if (State != GameplayState.Paused)
        {
            return;
        }

        midiInput.SetPaused(false);
        State = GameplayState.Playing;
        AudioListener.pause = wasAudioPaused;
        gameplayUI.ShowGameplay();
    }

    /// <summary>Reloads the current song in the same mode.</summary>
    public void Retry() => Navigate(true);

    /// <summary>Leaves the current session and returns to the song list.</summary>
    public void BackToSongSelect() => Navigate(false);

    private void EndSong()
    {
        if (!IsPlaying)
        {
            return;
        }

        State = GameplayState.Results;
        midiInput.enabled = false;
        rhythmJudge.Finish();
        if (lastJudgedCount != rhythmJudge.TotalJudged)
        {
            gameplayUI.SetLiveAccuracy(rhythmJudge.LiveAccuracy);
        }

        gameplayUI.ShowResults(rhythmJudge);

        // Only completed Play runs qualify. The single-pitch C4 demo is excluded.
        if (Mode == GameplayMode.Play && rhythmJudge.Total > 0 && !rhythmJudge.IsC4Only)
        {
            SongRecordManager.Submit(playerAtStart, midiReader.LoadedSong, rhythmJudge.Accuracy, rhythmJudge.Rank);
        }
    }

    private void Navigate(bool retry)
    {
        if (State != GameplayState.Paused && State != GameplayState.Results)
        {
            return;
        }

        State = GameplayState.Loading;
        autoPlayer.StopPlayback();
        pianoAudio.Stop();
        AudioListener.pause = wasAudioPaused;
        // Carry direct scene launches back to the library as well as retries.
        SongSelection.Select(midiReader.LoadedSong, Mode);

        SceneManager.LoadSceneAsync(retry ? "GameplayScene" : "SongSelectScene");
    }
}
