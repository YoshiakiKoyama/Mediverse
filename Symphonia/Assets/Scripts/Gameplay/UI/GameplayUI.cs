using System;
using System.Collections;
using System.Globalization;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>Displays gameplay, pause and results panels without calculating scores.</summary>
public sealed class GameplayUI : MonoBehaviour
{
    [Header("Background Settings")]
    [SerializeField, Range(0f, 1f)] private float backgroundDim = 0.85f;
    [SerializeField] private RawImage backgroundImage;
    [SerializeField] private Image backgroundOverlay;

    [Header("Panels")]
    [SerializeField] private GameObject gameplayPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject resultsPanel;

    [Header("Gameplay header")]
    [FormerlySerializedAs("gameplayTitle")]
    [SerializeField] private TMP_Text gameplayTitleText;
    [FormerlySerializedAs("gameplayMode")]
    [SerializeField] private TMP_Text gameplayModeText;
    [SerializeField] private TMP_Text liveAccuracyText;

    [Header("Results summary")]
    [FormerlySerializedAs("songTitle")]
    [SerializeField] private TMP_Text resultsTitleText;
    [FormerlySerializedAs("modeText")]
    [SerializeField] private TMP_Text resultsModeText;
    [FormerlySerializedAs("score")]
    [SerializeField] private TMP_Text scoreText;
    [FormerlySerializedAs("rank")]
    [SerializeField] private TMP_Text rankText;
    [FormerlySerializedAs("accuracy")]
    [SerializeField] private TMP_Text accuracyText;
    [FormerlySerializedAs("maxCombo")]
    [SerializeField] private TMP_Text maxComboText;

    [Header("Judgments")]
    [FormerlySerializedAs("perfect")]
    [SerializeField] private TMP_Text perfectText;
    [FormerlySerializedAs("great")]
    [SerializeField] private TMP_Text greatText;
    [FormerlySerializedAs("good")]
    [SerializeField] private TMP_Text goodText;
    [FormerlySerializedAs("miss")]
    [SerializeField] private TMP_Text missText;

    private UnityWebRequest backgroundRequest;
    private Texture2D backgroundTexture;

    public void Initialize(SongData song, GameplayMode mode)
    {
        ApplyDim();
        if (File.Exists(song.BackgroundPath))
        {
            StartCoroutine(LoadBackground(song.BackgroundPath));
        }

        liveAccuracyText.gameObject.SetActive(SettingsManager.ShowAccuracy);
        SetLiveAccuracy(0);
        gameplayTitleText.text = resultsTitleText.text = song.Title;
        gameplayModeText.text = resultsModeText.text = mode == GameplayMode.Watch ? "WATCH MODE" : "PLAY MODE";
    }

    private void OnValidate() => ApplyDim();

    private void ApplyDim()
    {
        if (backgroundOverlay)
        {
            backgroundOverlay.color = new Color(0, 0, 0, backgroundDim);
        }
    }

    // Decode once off the gameplay clock. The camera stays black until artwork is ready.
    private IEnumerator LoadBackground(string path)
    {
        backgroundRequest = UnityWebRequestTexture.GetTexture(new Uri(path).AbsoluteUri, true);
        yield return backgroundRequest.SendWebRequest();
        if (backgroundRequest.result == UnityWebRequest.Result.Success)
        {
            backgroundTexture = DownloadHandlerTexture.GetContent(backgroundRequest);
        }

        backgroundRequest.Dispose();
        backgroundRequest = null;
        if (!backgroundTexture)
        {
            yield break;
        }

        backgroundImage.GetComponent<AspectRatioFitter>().aspectRatio =
            (float)backgroundTexture.width / backgroundTexture.height;
        backgroundImage.texture = backgroundTexture;
        backgroundImage.enabled = true;
    }

    private void OnDestroy()
    {
        backgroundRequest?.Dispose();
        if (backgroundTexture) Destroy(backgroundTexture);
    }

    /// <summary>Updates the percentage only when the displayed digits change.</summary>
    public void SetLiveAccuracy(double value)
    {
        if (!liveAccuracyText.gameObject.activeSelf)
        {
            return;
        }
        // Compare the displayed digits before allocating a new string or rebuilding TMP.
        Span<char> buffer = stackalloc char[8];
        if (!value.TryFormat(buffer, out int length, "F2", CultureInfo.InvariantCulture))
        {
            return;
        }
        buffer[length++] = '%';
        var formatted = buffer.Slice(0, length);
        if (!formatted.SequenceEqual(liveAccuracyText.text.AsSpan()))
        {
            liveAccuracyText.text = formatted.ToString();
        }
    }

    public void ShowGameplay() => ShowOnly(gameplayPanel);

    public void ShowPause() => ShowOnly(pausePanel);

    /// <summary>Displays the final statistics supplied by the judge.</summary>
    public void ShowResults(RhythmJudge stats)
    {
        scoreText.text = stats.Score.ToString("N0", CultureInfo.InvariantCulture);
        rankText.text = stats.Rank;
        accuracyText.text = stats.Accuracy.ToString("F2", CultureInfo.InvariantCulture) + "%";
        maxComboText.text = stats.MaxCombo.ToString();
        perfectText.text = stats.Perfect.ToString();
        greatText.text = stats.Great.ToString();
        goodText.text = stats.Good.ToString();
        missText.text = stats.Miss.ToString();
        ShowOnly(resultsPanel);
    }

    private void ShowOnly(GameObject panel)
    {
        if (EventSystem.current)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        gameplayPanel.SetActive(panel == gameplayPanel);
        pausePanel.SetActive(panel == pausePanel);
        resultsPanel.SetActive(panel == resultsPanel);
    }
}
