using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameplayManager : MonoBehaviour
{
    [Header("Song")]
    [SerializeField] private MidiSongReader midiReader;
    [SerializeField] private SongClock songClock;
    [SerializeField] private RhythmJudge judge;
    [SerializeField, Min(0)] private float resultsDelay = 2f;

    [Header("Presentation")]
    [SerializeField] private TMP_Text songTitleText;
    [SerializeField] private TMP_Text modeText;
    [SerializeField] private ResultsUI results;

    public GameplayMode Mode { get; private set; }

    private bool finished;
    private bool loading;

    private void Awake()
    {
        Mode = SongSelection.SelectedMode;
        if (results) results.gameObject.SetActive(false);
    }

    private void Start()
    {
        if (!midiReader || !songClock || !judge || !results || !results.IsConfigured || !songTitleText || !modeText)
        {
            Debug.LogError("Missing gameplay or results references.", this);
            enabled = false;
            return;
        }
        modeText.text = Mode == GameplayMode.Watch ? "WATCH MODE" : "PLAY MODE";
        songTitleText.text = SongSelection.Title(midiReader.LoadedSong);
    }

    private void Update()
    {
        if (finished || songClock.SongTime < midiReader.SongDuration + resultsDelay) return;
        finished = true;
        judge.Finish();
        songTitleText.gameObject.SetActive(false);
        modeText.gameObject.SetActive(false);
        results.Show(songTitleText.text, modeText.text, judge);
    }

    public void Retry() => Navigate(true);
    public void BackToSongSelect() => Navigate(false);

    private void Navigate(bool retry)
    {
        if (!finished || loading) return;
        loading = true;
        if (retry) SongSelection.Select(midiReader.LoadedSong, Mode);
        SceneManager.LoadSceneAsync(retry ? "GameplayScene" : "SongSelectScene");
    }
}
