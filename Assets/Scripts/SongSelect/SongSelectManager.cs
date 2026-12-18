using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SongSelectManager : MonoBehaviour
{
    [SerializeField] private Transform songListContent;
    [SerializeField] private Button songButtonPrefab;
    [SerializeField] private SongSelectUI ui;

    private TextAsset selected;
    private bool loading;

    private void Awake() => SongSelection.Reset();

    private void Start()
    {
        ui.ClearSelection();
        var songs = MenuMusicManager.Instance.Songs;
        foreach (var song in songs)
        {
            var button = Instantiate(songButtonPrefab, songListContent);
            button.transform.Find("Text (TMP)").GetComponent<TMP_Text>().text = SongSelection.Title(song);
            button.onClick.AddListener(() => SelectSong(song, button));

            var watch = button.transform.Find("WatchButton").GetComponent<Button>();
            watch.onClick.AddListener(() => PlaySong(song, GameplayMode.Watch));
        }
        if (songs.Count == 0) Debug.LogWarning("No MIDI songs in Resources/Midi.");
    }

    private void SelectSong(TextAsset song, Button button)
    {
        if (loading) return;
        if (selected == song)
        {
            PlaySong(song, GameplayMode.Play);
            return;
        }

        var info = MenuMusicManager.Instance.Preview(song);
        selected = info.count > 0 ? song : null;
        ui.ShowSong(button, song, info.duration, info.count, SongRecordManager.Load(song));
    }

    private void PlaySong(TextAsset song, GameplayMode mode)
    {
        if (loading) return;
        if (MidiSongReader.ReadSong(song).notes.Count == 0) return;
        loading = true;
        MenuMusicManager.Instance.Stop();
        SongSelection.Select(song, mode);
        SceneManager.LoadSceneAsync("GameplayScene");
    }

    public void BackToMenu()
    {
        if (loading) return;
        loading = true;
        SceneManager.LoadSceneAsync("MainMenuScene");
    }
}
