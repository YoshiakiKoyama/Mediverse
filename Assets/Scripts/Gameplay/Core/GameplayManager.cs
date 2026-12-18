using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Process Escape before SongClock samples time and the gameplay systems update.
[DefaultExecutionOrder(-150)]
public sealed class GameplayManager : MonoBehaviour
{
    [Header("Song")]
    [SerializeField] private MidiSongReader midiReader;
    [SerializeField] private SongClock songClock;
    [SerializeField] private MidiAutoPlayer autoPlayer;
    [SerializeField] private AudioSource pianoAudio;
    [SerializeField, Min(0)] private float resultsDelay = 2f;

    [Header("Gameplay")]
    [SerializeField] private RhythmJudge judge;
    [SerializeField] private MidiKeyboardInput midiInput;
    [SerializeField] private GameplayUI ui;

    public GameplayMode Mode { get; private set; }
    public GameplayState State { get; private set; } = GameplayState.Preparing;
    public bool IsPlaying => State == GameplayState.Playing;
    private bool previousAudioPause;
    private int lastJudged;

    private void Awake()
    {
        Mode = SongSelection.SelectedMode;
        previousAudioPause = AudioListener.pause;
    }

    private void Start()
    {
        ui.Initialize(SongSelection.Title(midiReader.LoadedSong), Mode);
        State = GameplayState.Playing;
        ui.ShowGameplay();
    }

    private void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            TogglePause();
    }

    private void LateUpdate()
    {
        if (!IsPlaying) return;

        if (lastJudged != judge.TotalJudged)
        {
            lastJudged = judge.TotalJudged;
            ui.SetLiveAccuracy(judge.LiveAccuracy);
        }

        if (songClock.SongTime >= midiReader.SongDuration + resultsDelay)
            EndSong();
    }

    public void TogglePause()
    {
        if (IsPlaying) PauseGame();
        else if (State == GameplayState.Paused) ResumeGame();
    }

    public void PauseGame()
    {
        if (!IsPlaying) return;
        State = GameplayState.Paused;
        // Unity freezes DSP time, including the remaining delay on scheduled voices.
        AudioListener.pause = true;
        midiInput.SetPaused(true);
        ui.ShowPause();
    }

    public void ResumeGame()
    {
        if (State != GameplayState.Paused) return;
        midiInput.SetPaused(false);
        State = GameplayState.Playing;
        AudioListener.pause = previousAudioPause;
        ui.ShowGameplay();
    }

    private void EndSong()
    {
        if (!IsPlaying) return;
        State = GameplayState.Results;
        judge.Finish();
        if (lastJudged != judge.TotalJudged) ui.SetLiveAccuracy(judge.LiveAccuracy);
        ui.ShowResults(judge);

        if (Mode == GameplayMode.Play && judge.Total > 0 && !judge.IsC4Only)
            SongRecordManager.Submit(midiReader.LoadedSong, judge.Accuracy, judge.Rank);
    }

    public void Retry() => Navigate(true);
    public void BackToSongSelect() => Navigate(false);

    private void Navigate(bool retry)
    {
        if (State != GameplayState.Paused && State != GameplayState.Results) return;
        State = GameplayState.Loading;
        autoPlayer.StopPlayback();
        pianoAudio.Stop();
        AudioListener.pause = previousAudioPause;
        if (retry) SongSelection.Select(midiReader.LoadedSong, Mode);
        SceneManager.LoadSceneAsync(retry ? "GameplayScene" : "SongSelectScene");
    }

    private void OnDisable()
    {
        if (State == GameplayState.Paused) AudioListener.pause = previousAudioPause;
    }
}
