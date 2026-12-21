using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;


/// <summary>Displays the selected song and personal records.</summary>
public sealed class SongSelectUI : MonoBehaviour
{
    /// <summary>Connects the accuracy and rank labels in one record row.</summary>
    [Serializable]
    private struct RecordRow
    {
        [FormerlySerializedAs("accuracy")]
        [SerializeField] private TMP_Text accuracyText;
        [FormerlySerializedAs("rank")]
        [SerializeField] private TMP_Text rankText;

        public TMP_Text AccuracyText => accuracyText;
        public TMP_Text RankText => rankText;
    }

    private const string Empty = "\u2014";

    [Header("Song information")]
    [FormerlySerializedAs("title")]
    [SerializeField] private TMP_Text songTitleText;
    [FormerlySerializedAs("duration")]
    [SerializeField] private TMP_Text durationText;
    [FormerlySerializedAs("totalNotes")]
    [SerializeField] private TMP_Text totalNotesText;
    [FormerlySerializedAs("bestAccuracy")]
    [SerializeField] private TMP_Text bestAccuracyText;

    [SerializeField] private TMP_Text artistText;
    [SerializeField] private TMP_Text arrangerText;
    [SerializeField] private TMP_Text genreText;
    [SerializeField] private TMP_Text difficultyText;
    [SerializeField] private TMP_Text bpmText;

    [Header("Difficulty colors")]
    [SerializeField] private Color beginner = Color.gray;
    [SerializeField] private Color easy = new(0.35f, 0.9f, 0.55f);
    [SerializeField] private Color normal = new(0.35f, 0.7f, 1f);
    [SerializeField] private Color hard = new(1f, 0.65f, 0.25f);
    [SerializeField] private Color expert = new(1f, 0.35f, 0.35f);
    [SerializeField] private Color master = new(0.8f, 0.55f, 1f);

    [Header("Personal records")]
    [Tooltip("Record slots in display order, highest accuracy first.")]
    [FormerlySerializedAs("rows")]
    [SerializeField] private RecordRow[] recordRows;

    public Color DifficultyColor(SongDifficulty difficulty) => difficulty switch
    {
        SongDifficulty.Beginner => beginner,
        SongDifficulty.Easy => easy,
        SongDifficulty.Hard => hard,
        SongDifficulty.Expert => expert,
        SongDifficulty.Master => master,
        _ => normal
    };

    /// <summary>Restores the empty selection prompt and clears visible records.</summary>
    public void ClearSelection()
    {
        artistText.text = arrangerText.text = genreText.text = difficultyText.text = bpmText.text = Empty;
        difficultyText.color = durationText.color;
        songTitleText.text = "Select a song";
        durationText.text = totalNotesText.text = Empty;
        ShowRecords(Array.Empty<SongRecordManager.Performance>());
    }

    /// <summary>Fills the song details and record rows.</summary>
    public void ShowSong(SongData song,
        IReadOnlyList<SongRecordManager.Performance> records)
    {
        static string Optional(string value) => string.IsNullOrWhiteSpace(value) ? Empty : value;
        artistText.text = Optional(song.Metadata.artist);
        arrangerText.text = Optional(song.Metadata.arranger);
        genreText.text = Optional(song.Metadata.genre);
        difficultyText.text = song.Difficulty.ToString();
        difficultyText.color = DifficultyColor(song.Difficulty);
        bpmText.text = song.Bpm > 0 ? song.Bpm.ToString("0.##", CultureInfo.InvariantCulture) : Empty;
        songTitleText.text = song.Title;
        int length = (int)Math.Round(song.Duration, MidpointRounding.AwayFromZero);
        durationText.text = $"{length / 60:00}:{length % 60:00}";
        totalNotesText.text = song.NoteCount.ToString("N0", CultureInfo.InvariantCulture);
        ShowRecords(records);
    }

    private void ShowRecords(IReadOnlyList<SongRecordManager.Performance> records)
    {
        for (int i = 0; i < recordRows.Length; i++)
        {
            recordRows[i].AccuracyText.text = i < records.Count
                ? records[i].accuracy.ToString("F2", CultureInfo.InvariantCulture) + "%" : Empty;
            recordRows[i].RankText.text = i < records.Count ? records[i].rank : Empty;
        }

        bestAccuracyText.text = recordRows[0].AccuracyText.text;
    }
}
