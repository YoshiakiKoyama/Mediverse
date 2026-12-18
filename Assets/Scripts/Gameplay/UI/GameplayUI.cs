using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class GameplayUI : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject gameplayPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject resultsPanel;

    [Header("Gameplay header")]
    [SerializeField] private TMP_Text gameplayTitle;
    [SerializeField] private TMP_Text gameplayMode;
    [SerializeField] private TMP_Text liveAccuracyText;

    [Header("Results summary")]
    [SerializeField] private TMP_Text songTitle, modeText, score, rank, accuracy, maxCombo;

    [Header("Judgments")]
    [SerializeField] private TMP_Text perfect, great, good, miss;

    public void Initialize(string title, GameplayMode mode)
    {
        SetLiveAccuracy(0);
        gameplayTitle.text = songTitle.text = title;
        gameplayMode.text = modeText.text = mode == GameplayMode.Watch ? "WATCH MODE" : "PLAY MODE";
    }

    public void SetLiveAccuracy(double value)
    {
        // Compare the displayed digits before allocating a new string or rebuilding TMP.
        Span<char> buffer = stackalloc char[8];
        if (!value.TryFormat(buffer, out int length, "F2", CultureInfo.InvariantCulture)) return;
        buffer[length++] = '%';
        var formatted = buffer.Slice(0, length);
        if (!formatted.SequenceEqual(liveAccuracyText.text.AsSpan()))
            liveAccuracyText.text = formatted.ToString();
    }

    public void ShowGameplay() => ShowOnly(gameplayPanel);
    public void ShowPause() => ShowOnly(pausePanel);

    public void ShowResults(RhythmJudge stats)
    {
        score.text = stats.Score.ToString("N0", CultureInfo.InvariantCulture);
        rank.text = stats.Rank;
        accuracy.text = stats.Accuracy.ToString("F2", CultureInfo.InvariantCulture) + "%";
        maxCombo.text = stats.MaxCombo.ToString();
        perfect.text = stats.Perfect.ToString();
        great.text = stats.Great.ToString();
        good.text = stats.Good.ToString();
        miss.text = stats.Miss.ToString();
        ShowOnly(resultsPanel);
    }

    private void ShowOnly(GameObject panel)
    {
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        gameplayPanel.SetActive(panel == gameplayPanel);
        pausePanel.SetActive(panel == pausePanel);
        resultsPanel.SetActive(panel == resultsPanel);
    }
}
