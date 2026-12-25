using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>Builds the song list and handles preview, Play and Watch navigation.</summary>
public class SongSelectManager : MonoBehaviour
{
    [Header("Song list")]
    [SerializeField] private Transform songListContent;
    [SerializeField] private Button songButtonPrefab;
    [FormerlySerializedAs("ui")]
    [SerializeField] private SongSelectUI songSelectUI;

    [Header("Library controls")]
    [SerializeField] private TMP_InputField searchInput;
    [SerializeField] private TMP_Dropdown difficultyFilter;
    [SerializeField] private TMP_Dropdown sortOrder;
    [SerializeField] private ScrollRect scrollView;
    [SerializeField] private SongBackgroundUI background;

    private readonly List<SongButtonUI> rows = new();
    private SongButtonUI selectedRow;
    private bool isLoading;

    private void Start()
    {
        // sceneLoaded has already restored the preview from the gameplay selection.
        SongSelection.Reset();
        searchInput.onValueChanged.AddListener(_ => Filter());
        difficultyFilter.onValueChanged.AddListener(_ => Filter());
        sortOrder.onValueChanged.AddListener(_ => Sort());
        SongLibrary.Refreshed += BuildList;
        ProfileManager.ActiveChanged += RefreshPlayerRecords;
        SongRecordManager.Changed += RefreshPlayerRecords;
        BuildList();
    }

    private void OnDestroy()
    {
        SongLibrary.Refreshed -= BuildList;
        ProfileManager.ActiveChanged -= RefreshPlayerRecords;
        SongRecordManager.Changed -= RefreshPlayerRecords;
    }

    private void RefreshPlayerRecords()
    {
        if (sortOrder.value == 4) Sort();
        if (selectedRow) songSelectUI.ShowSong(selectedRow.Song, selectedRow.Records);
    }

    private void BuildList()
    {
        foreach (Transform child in songListContent)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        string selectedId = MenuMusicManager.Instance.CurrentSong?.Id;
        selectedRow = null;
        rows.Clear();
        songSelectUI.ClearSelection();
        foreach (var song in SongLibrary.Songs)
        {
            var button = Instantiate(songButtonPrefab, songListContent);
            var row = button.GetComponent<SongButtonUI>();
            row.Bind(song, songSelectUI.DifficultyColor(song.Difficulty));
            rows.Add(row);
            button.onClick.AddListener(() => SelectSong(row));
            row.WatchButton.onClick.AddListener(() => PlaySong(song, GameplayMode.Watch));
            if (song.Id == selectedId)
            {
                Display(row);
            }
        }

        if (!selectedRow && selectedId != null)
        {
            background.Show(null);
        }

        Sort();
        RevealSelection();
        background.LoadThumbnails(rows.ToArray());
    }

    private void RevealSelection()
    {
        if (!selectedRow || !selectedRow.gameObject.activeSelf) return;

        Canvas.ForceUpdateCanvases();
        var content = scrollView.content;
        float height = scrollView.viewport.rect.height;
        float overflow = content.rect.height - height;
        if (overflow <= 0) return;

        var row = (RectTransform)selectedRow.transform;
        float center = content.rect.yMax - content.InverseTransformPoint(row.TransformPoint(row.rect.center)).y;
        scrollView.verticalNormalizedPosition = 1f - Mathf.Clamp01((center - height / 2) / overflow);
    }

    private void Sort()
    {
        rows.Sort((a, b) =>
        {
            int order = sortOrder.value switch
            {
                1 => a.Song.Difficulty.CompareTo(b.Song.Difficulty),
                2 => a.Song.Duration.CompareTo(b.Song.Duration),
                3 => a.Song.Bpm.CompareTo(b.Song.Bpm),
                4 => b.BestAccuracy.CompareTo(a.BestAccuracy),
                _ => 0
            };
            if (order != 0) return order;
            int title = StringComparer.OrdinalIgnoreCase.Compare(a.Song.Title, b.Song.Title);
            return title != 0 ? title : string.CompareOrdinal(a.Song.Id, b.Song.Id);
        });

        for (int i = 0; i < rows.Count; i++)
        {
            rows[i].transform.SetSiblingIndex(i);
        }

        Filter();
    }

    private void Filter()
    {
        string query = searchInput.text.Trim();
        bool Matches(string text) => text?.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        foreach (var row in rows)
        {
            var data = row.Song.Metadata;
            bool level = difficultyFilter.value == 0 || difficultyFilter.value == (int)row.Song.Difficulty + 1;
            bool match = Matches(data.title) || Matches(data.artist) || Matches(data.genre);
            row.gameObject.SetActive(level && match);
        }

        scrollView.StopMovement();
        ((RectTransform)songListContent).anchoredPosition = Vector2.zero;
    }

    /// <summary>Returns to the main menu while the current song continues.</summary>
    public void BackToMenu()
    {
        if (isLoading)
        {
            return;
        }

        isLoading = true;
        SceneManager.LoadSceneAsync("MainMenuScene");
    }

    private void SelectSong(SongButtonUI row)
    {
        if (isLoading)
        {
            return;
        }

        // The first click previews the song. A second click starts Play Mode.
        if (selectedRow == row && MenuMusicManager.Instance.CurrentSong?.Id == row.Song.Id)
        {
            PlaySong(row.Song, GameplayMode.Play);
            return;
        }

        MenuMusicManager.Instance.Preview(row.Song);
        Display(row);
    }

    private void Display(SongButtonUI row)
    {
        if (selectedRow) selectedRow.SetSelected(false);
        selectedRow = row;
        row.SetSelected(true);
        songSelectUI.ShowSong(row.Song, row.Records);
        ScoreSyncManager.Request(row.Song.Id);
        background.Show(row.Song.BackgroundPath);
    }

    private void PlaySong(SongData song, GameplayMode mode)
    {
        if (isLoading)
        {
            return;
        }

        isLoading = true;
        MenuMusicManager.Instance.Stop();
        SongSelection.Select(song, mode);
        SceneManager.LoadSceneAsync("GameplayScene");
    }
}
