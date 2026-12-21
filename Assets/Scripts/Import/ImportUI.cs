using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Displays the draft song and reads the form without writing to the library.</summary>
public sealed class ImportUI : MonoBehaviour
{
    [Header("Song details")]
    [SerializeField] private TMP_Text midiFileText;
    [SerializeField] private TMP_InputField titleInputField;
    [SerializeField] private TMP_InputField artistInputField;
    [SerializeField] private TMP_InputField arrangerInputField;
    [SerializeField] private TMP_Dropdown difficultyDropdown;
    [SerializeField] private TMP_InputField genreInputField;

    [Header("Background")]
    [SerializeField] private RawImage previewRawImage;
    [SerializeField] private AspectRatioFitter previewAspect;
    [SerializeField] private TMP_Text imagePlaceholderText;
    [SerializeField] private Button removeImageButton;

    [Header("Song information")]
    [SerializeField] private TMP_Text durationText;
    [SerializeField] private TMP_Text bpmText;
    [SerializeField] private TMP_Text noteCountText;

    [Header("Preview and feedback")]
    [SerializeField] private TMP_InputField previewTimeInputField;
    [SerializeField] private TMP_Text previewButtonText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Color errorColor = new Color32(255, 153, 153, 255);
    [SerializeField] private Color successColor = new Color32(101, 219, 237, 255);

    public string Title => titleInputField.text.Trim();

    private void Awake()
    {
        difficultyDropdown.ClearOptions();
        difficultyDropdown.AddOptions(new System.Collections.Generic.List<string>(Enum.GetNames(typeof(SongDifficulty))));
        ResetForm();
        ShowStatus("");
    }

    public void ResetForm()
    {
        midiFileText.text = "Select MIDI File";
        titleInputField.text = "";
        artistInputField.text = "";
        arrangerInputField.text = "";
        genreInputField.text = "";
        difficultyDropdown.value = (int)SongDifficulty.Normal;
        previewTimeInputField.text = "0";
        durationText.text = "00:00";
        bpmText.text = noteCountText.text = "---";
        SetImage(null);
        SetPreviewing(false);
    }

    public void ShowSong(SongData song)
    {
        midiFileText.text = System.IO.Path.GetFileName(song.MidiPath);
        titleInputField.text = song.Title;
        previewTimeInputField.text = "0";
        int seconds = (int)Math.Round(song.Duration, MidpointRounding.AwayFromZero);
        durationText.text = $"{seconds / 60:00}:{seconds % 60:00}";
        bpmText.text = song.Bpm.ToString("0.##", CultureInfo.InvariantCulture);
        noteCountText.text = song.NoteCount.ToString("N0", CultureInfo.InvariantCulture);
    }

    public void SetImage(Texture2D image)
    {
        previewRawImage.texture = image;
        previewRawImage.enabled = image;
        imagePlaceholderText.enabled = !image;
        removeImageButton.interactable = image;
        if (image)
        {
            previewAspect.aspectRatio = (float)image.width / image.height;
        }
    }

    public void SetPreviewing(bool playing) => previewButtonText.text = playing ? "Stop" : "Preview";

    public void ShowStatus(string message, bool isError = false)
    {
        statusText.color = isError ? errorColor : successColor;
        statusText.text = message;
    }

    public bool TryGetPreviewTime(out double seconds)
    {
        string text = previewTimeInputField.text.Trim().Replace(',', '.');
        return double.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out seconds);
    }

    public SongMetadata ReadMetadata(double previewTime, string imageFile)
    {
        return new SongMetadata
        {
            title = Title,
            artist = artistInputField.text.Trim(),
            arranger = arrangerInputField.text.Trim(),
            genre = genreInputField.text.Trim(),
            difficulty = ((SongDifficulty)difficultyDropdown.value).ToString(),
            previewTime = previewTime,
            backgroundFile = imageFile
        };
    }
}
