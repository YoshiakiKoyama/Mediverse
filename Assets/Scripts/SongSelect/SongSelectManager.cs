using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SongSelectManager : MonoBehaviour
{
    [SerializeField] private Transform songListContent;
    [SerializeField] private Button songButtonPrefab;
    private bool loading;

    private void Awake() => SongSelection.Reset();

    private void Start()
    {
        var songs = Resources.LoadAll<TextAsset>("Midi");
        Array.Sort(songs, (a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
        foreach (var song in songs)
        {
            var button = Instantiate(songButtonPrefab, songListContent);
            var label = button.transform.Find("Text (TMP)")?.GetComponent<TMP_Text>();
            if (label) label.text = SongSelection.Title(song);
            button.onClick.AddListener(() => PlaySong(song, GameplayMode.Play));

            var watch = button.transform.Find("WatchButton")?.GetComponent<Button>();
            if (watch) watch.onClick.AddListener(() => PlaySong(song, GameplayMode.Watch));
        }
        if (songs.Length == 0) Debug.LogWarning("No MIDI songs in Resources/Midi.");
    }

    private void PlaySong(TextAsset song, GameplayMode mode)
    {
        if (loading) return;
        loading = true;
        SongSelection.Select(song, mode);
        SceneManager.LoadSceneAsync("GameplayScene");
    }

    public void BackToMenu()
    {
        if (!loading) SceneManager.LoadScene("MainMenuScene");
    }
}
