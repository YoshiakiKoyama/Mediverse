using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SongSelectUI : MonoBehaviour
{
    [Serializable]
    private struct RecordRow
    {
        public TMP_Text accuracy;
        public TMP_Text rank;
    }

    [Header("Song information")]
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text duration;
    [SerializeField] private TMP_Text totalNotes;
    [SerializeField] private TMP_Text bestAccuracy;

    [Header("Personal records")]
    [SerializeField] private RecordRow[] rows;
    private Outline selectedOutline;
    private const string Empty = "\u2014";

    public void ClearSelection()
    {
        Highlight(null);
        title.text = "Select a song";
        duration.text = totalNotes.text = Empty;
        ShowRecords(Array.Empty<SongRecordManager.Performance>());
    }

    public void ShowSong(Button button, TextAsset song, double seconds, int noteCount,
        IReadOnlyList<SongRecordManager.Performance> records)
    {
        Highlight(button.GetComponent<Outline>());
        title.text = SongSelection.Title(song);
        int length = (int)Math.Round(seconds, MidpointRounding.AwayFromZero);
        duration.text = noteCount > 0 ? $"{length / 60:00}:{length % 60:00}" : Empty;
        totalNotes.text = noteCount.ToString("N0", CultureInfo.InvariantCulture);
        ShowRecords(records);
    }

    private void Highlight(Outline outline)
    {
        if (selectedOutline) selectedOutline.enabled = false;
        selectedOutline = outline;
        if (selectedOutline) selectedOutline.enabled = true;
    }

    private void ShowRecords(IReadOnlyList<SongRecordManager.Performance> records)
    {
        for (int i = 0; i < rows.Length; i++)
        {
            rows[i].accuracy.text = i < records.Count
                ? records[i].accuracy.ToString("F2", CultureInfo.InvariantCulture) + "%" : Empty;
            rows[i].rank.text = i < records.Count ? records[i].rank : Empty;
        }
        bestAccuracy.text = rows[0].accuracy.text;
    }
}
