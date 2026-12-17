using System.Globalization;
using TMPro;
using UnityEngine;

public class ResultsUI : MonoBehaviour
{
    [Header("Summary")]
    [SerializeField] private TMP_Text modeText, songTitle, score, rank, accuracy, maxCombo;
    [Header("Judgments")]
    [SerializeField] private TMP_Text perfect, great, good, miss;

    public bool IsConfigured => modeText && songTitle && score && rank && accuracy && maxCombo &&
        perfect && great && good && miss;

    public void Show(string title, string mode, RhythmJudge stats)
    {
        modeText.text = mode;
        songTitle.text = title;
        score.text = stats.Score.ToString("N0", CultureInfo.InvariantCulture);
        rank.text = stats.Rank;
        accuracy.text = stats.Accuracy.ToString("F2", CultureInfo.InvariantCulture) + "%";
        maxCombo.text = stats.MaxCombo.ToString();
        perfect.text = stats.Perfect.ToString();
        great.text = stats.Great.ToString();
        good.text = stats.Good.ToString();
        miss.text = stats.Miss.ToString();
        gameObject.SetActive(true);
    }
}
