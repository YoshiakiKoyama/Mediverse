using System;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>Displays the current menu track and forwards button clicks to the shared player.</summary>
public sealed class MenuMusicUI : MonoBehaviour
{
    [Header("Track information")]
    [FormerlySerializedAs("title")]
    [SerializeField] private TMP_Text songTitleText;
    [FormerlySerializedAs("elapsed")]
    [SerializeField] private TMP_Text elapsedText;
    [FormerlySerializedAs("duration")]
    [SerializeField] private TMP_Text durationText;
    [FormerlySerializedAs("pauseLabel")]
    [SerializeField] private TMP_Text pauseLabelText;
    [FormerlySerializedAs("progress")]
    [SerializeField] private Image progressImage;

    [Header("Playback controls")]
    [FormerlySerializedAs("previous")]
    [SerializeField] private Button previousButton;
    [FormerlySerializedAs("pause")]
    [SerializeField] private Button pauseButton;
    [FormerlySerializedAs("next")]
    [SerializeField] private Button nextButton;

    private SongData displayedSong;
    private int displayedSecond;
    private bool isPauseDisplayed;

    private void OnEnable() => Refresh(true);

    private void Update() => Refresh(false);

    /// <summary>Plays the most recent history entry without adding a new one.</summary>
    public void Previous() => MenuMusicManager.Instance.Previous();

    public void TogglePause() => MenuMusicManager.Instance.TogglePause();

    public void Next() => MenuMusicManager.Instance.PlayRandom();

    private void Refresh(bool force)
    {
        var music = MenuMusicManager.Instance;
        if (!music)
        {
            return;
        }

        var song = music.CurrentSong;
        if (force || displayedSong != song)
        {
            displayedSong = song;
            songTitleText.text = song?.Title ?? "No music";
            durationText.text = Format((int)Math.Ceiling(music.Duration));
            pauseButton.interactable = song != null;
            nextButton.interactable = SongLibrary.Songs.Count > 0;
        }

        previousButton.interactable = music.CanGoBack;
        if (force || isPauseDisplayed != music.IsPaused)
        {
            isPauseDisplayed = music.IsPaused;
            pauseLabelText.text = isPauseDisplayed ? ">" : "II";
        }

        double position = music.Elapsed;
        if (force || displayedSecond != (int)position)
        {
            displayedSecond = (int)position;
            elapsedText.text = Format(displayedSecond);
        }

        progressImage.fillAmount = music.Duration > 0 ? (float)(position / music.Duration) : 0;
    }

    private static string Format(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";
}
