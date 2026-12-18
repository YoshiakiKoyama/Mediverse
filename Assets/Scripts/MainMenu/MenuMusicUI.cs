using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class MenuMusicUI : MonoBehaviour
{
    [SerializeField] private TMP_Text title, elapsed, duration, pauseLabel;
    [SerializeField] private Image progress;
    [SerializeField] private Button previous, pause, next;

    private TextAsset displayedSong;
    private int displayedSecond;
    private bool displayedPause;

    // Buttons are wired once in MainMenuScene.
    public void Previous() => MenuMusicManager.Instance.Previous();
    public void TogglePause() => MenuMusicManager.Instance.TogglePause();
    public void Next() => MenuMusicManager.Instance.PlayRandom();

    private void OnEnable() => Refresh(true);
    private void Update() => Refresh(false);

    private void Refresh(bool force)
    {
        var music = MenuMusicManager.Instance;
        if (!music) return;

        var song = music.CurrentSong;
        if (force || displayedSong != song)
        {
            displayedSong = song;
            title.text = song ? SongSelection.Title(song) : "No music";
            duration.text = Format((int)Math.Ceiling(music.Duration));
            pause.interactable = song;
            next.interactable = music.Songs.Count > 0;
        }

        previous.interactable = music.CanGoBack;
        if (force || displayedPause != music.IsPaused)
        {
            displayedPause = music.IsPaused;
            pauseLabel.text = displayedPause ? ">" : "II";
        }

        double position = music.Elapsed;
        if (force || displayedSecond != (int)position)
        {
            displayedSecond = (int)position;
            elapsed.text = Format(displayedSecond);
        }
        progress.fillAmount = music.Duration > 0 ? (float)(position / music.Duration) : 0;
    }

    private static string Format(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";
}
