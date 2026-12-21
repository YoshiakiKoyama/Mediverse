using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Displays a single chart and owns only its small thumbnail.</summary>
public sealed class SongButtonUI : MonoBehaviour
{
    [Header("Song row")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text artistText;
    [SerializeField] private TMP_Text difficultyText;
    [SerializeField] private Button watchButton;
    [SerializeField] private Outline highlight;
    [SerializeField] private RawImage thumbnail;

    public SongData Song { get; private set; }
    public Button WatchButton => watchButton;
    public IReadOnlyList<SongRecordManager.Performance> Records { get; private set; }
    public double BestAccuracy => Records.Count == 0 ? -1 : Records[0].accuracy;

    public void Bind(SongData song, Color color)
    {
        Song = song;
        Records = SongRecordManager.Load(song);
        titleText.text = song.Title;
        artistText.text = string.IsNullOrWhiteSpace(song.Metadata.artist) ? "\u2014" : song.Metadata.artist;
        difficultyText.text = song.Difficulty.ToString().ToUpperInvariant();
        difficultyText.color = color;
        SetSelected(false);
    }

    public void SetSelected(bool selected) => highlight.enabled = selected;

    public void SetThumbnail(Texture source)
    {
        var size = thumbnail.rectTransform.rect.size;
        var small = new RenderTexture(Mathf.CeilToInt(size.x), Mathf.CeilToInt(size.y), 0);
        // Center-crop to the Inspector frame without stretching the artwork.
        float ratio = size.x * source.height / (size.y * source.width);
        Vector2 scale = new(Mathf.Min(1, ratio), Mathf.Min(1, 1 / ratio));
        var previous = RenderTexture.active;
        Graphics.Blit(source, small, scale, (Vector2.one - scale) / 2);
        RenderTexture.active = previous;
        thumbnail.texture = small;
        thumbnail.enabled = true;
    }

    private void OnDestroy()
    {
        if (thumbnail && thumbnail.texture is RenderTexture texture)
        {
            Destroy(texture);
        }
    }
}
