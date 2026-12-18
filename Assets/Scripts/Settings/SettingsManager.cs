using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SettingsManager : MonoBehaviour
{
    [Header("Navigation")]
    public Button[] tabs;
    public GameObject[] panels;
    public ScrollRect scroll;
    public Button apply, back;
    public TMP_Text status;

    [Header("Preferences")]
    public TMP_Dropdown language, display;
    public Toggle labels;
    public TMP_Text labelState;
    public Slider music, piano;
    public TMP_Text musicValue, pianoValue;

    public static float MusicVolume => PlayerPrefs.GetInt("MusicVolume", 100) / 100f;
    public static float PianoVolume => PlayerPrefs.GetInt("PianoVolume", 100) / 100f;
    public static bool ShowLabels => PlayerPrefs.GetInt("ShowLabels", 0) == 1;

    private static readonly FullScreenMode[] modes = {
        FullScreenMode.ExclusiveFullScreen, FullScreenMode.Windowed, FullScreenMode.FullScreenWindow
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RestoreDisplay()
    {
        if (!Application.isEditor && PlayerPrefs.HasKey("DisplayMode"))
            Screen.fullScreenMode = modes[Mathf.Clamp(PlayerPrefs.GetInt("DisplayMode"), 0, 2)];
    }

    private void Start()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            tabs[i].onClick.AddListener(() => ScrollToSection(index));
        }

        language.value = PlayerPrefs.GetInt("Language", 0);
        display.value = PlayerPrefs.GetInt("DisplayMode", Screen.fullScreenMode == FullScreenMode.Windowed ? 1 : 2);
        labels.isOn = ShowLabels;
        music.value = MusicVolume * 100;
        piano.value = PianoVolume * 100;

        labels.onValueChanged.AddListener(_ => Refresh());
        music.onValueChanged.AddListener(_ => Refresh());
        piano.onValueChanged.AddListener(_ => Refresh());
        language.onValueChanged.AddListener(_ => Refresh());
        display.onValueChanged.AddListener(_ => Refresh());
        apply.onClick.AddListener(Apply);
        back.onClick.AddListener(() =>
        {
            back.interactable = false;
            SceneManager.LoadSceneAsync("MainMenuScene");
        });
        Refresh();
        scroll.onValueChanged.AddListener(_ => HighlightSection());
        HighlightSection();
    }

    private void ScrollToSection(int index)
    {
        float distance = scroll.content.rect.height - scroll.viewport.rect.height;
        if (distance <= 0) return;

        scroll.StopMovement();
        float top = -((RectTransform)panels[index].transform).anchoredPosition.y;
        scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(top / distance);
        HighlightSection();
    }

    private void HighlightSection()
    {
        int selected = 0;
        float offset = scroll.content.anchoredPosition.y;
        for (int i = 1; i < panels.Length; i++)
        {
            float top = -((RectTransform)panels[i].transform).anchoredPosition.y;
            if (top <= offset + 15f) selected = i;
        }
        if (scroll.verticalNormalizedPosition <= 0.001f) selected = panels.Length - 1;

        for (int i = 0; i < tabs.Length; i++)
            tabs[i].image.color = i == selected ? new Color32(43, 67, 88, 255) : Color.clear;
    }

    private void Refresh()
    {
        musicValue.text = music.value + "%";
        pianoValue.text = piano.value + "%";
        labelState.text = labels.isOn ? "On" : "Off";
        status.text = "";
    }

    private void Apply()
    {
        PlayerPrefs.SetInt("Language", language.value);
        PlayerPrefs.SetInt("ShowLabels", labels.isOn ? 1 : 0);
        PlayerPrefs.SetInt("MusicVolume", (int)music.value);
        PlayerPrefs.SetInt("PianoVolume", (int)piano.value);
        PlayerPrefs.SetInt("DisplayMode", display.value);
        PlayerPrefs.Save();
        RestoreDisplay();
        status.text = "Saved";
    }
}
