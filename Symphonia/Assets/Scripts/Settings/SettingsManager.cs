using System;
using System.Collections.Generic;
using System.Threading;
using RtMidi;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>Loads preferences, connects settings controls and tests the selected MIDI input.</summary>
public class SettingsManager : MonoBehaviour
{
    // Match the project's initial display settings even after Apply changes them.
    private const int DefaultLanguage = 0;
    private const int DefaultVolume = 100;
    private const float DefaultSpeed = 1f;
    private const int DefaultLabels = 0;
    private const int DefaultAccuracy = 1;
    private const int DefaultFrameRate = -1;
    private const int DefaultVSync = 1;
    private const int DefaultDisplay = 2; // Borderless

    private static readonly int[] frameRates = { 60, 120, 144, 240, -1 };
    private static readonly string[] pitchNames = { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };

    // The stored dropdown index depends on this order.
    private static readonly FullScreenMode[] displayModes =
    {
        FullScreenMode.ExclusiveFullScreen, FullScreenMode.Windowed, FullScreenMode.FullScreenWindow
    };

    [Header("Navigation")]
    [FormerlySerializedAs("tabs")]
    [SerializeField] private Button[] sectionButtons;
    [Tooltip("Sections in the same order as the navigation buttons.")]
    [FormerlySerializedAs("panels")]
    [SerializeField] private GameObject[] sectionPanels;
    [FormerlySerializedAs("scroll")]
    [SerializeField] private ScrollRect settingsScrollRect;
    [FormerlySerializedAs("apply")]
    [SerializeField] private Button applyButton;
    [FormerlySerializedAs("back")]
    [SerializeField] private Button backButton;
    [FormerlySerializedAs("status")]
    [SerializeField] private TMP_Text statusText;

    [Header("Reset confirmation")]
    [SerializeField] private Button resetButton;
    [SerializeField] private CanvasGroup settingsGroup;
    [SerializeField] private GameObject resetDialog;
    [SerializeField] private Button confirmResetButton;
    [SerializeField] private Button cancelResetButton;

    [Header("General")]
    [FormerlySerializedAs("language")]
    [SerializeField] private TMP_Dropdown languageDropdown;

    [Header("Graphics")]
    [FormerlySerializedAs("display")]
    [SerializeField] private TMP_Dropdown displayModeDropdown;
    [FormerlySerializedAs("frameRate")]
    [SerializeField] private TMP_Dropdown frameRateDropdown;
    [FormerlySerializedAs("vsync")]
    [SerializeField] private Toggle vSyncToggle;
    [FormerlySerializedAs("vsyncState")]
    [SerializeField] private TMP_Text vSyncStateText;

    [Header("Audio")]
    [FormerlySerializedAs("music")]
    [SerializeField] private Slider musicVolumeSlider;
    [FormerlySerializedAs("musicValue")]
    [SerializeField] private TMP_Text musicVolumeText;
    [FormerlySerializedAs("piano")]
    [SerializeField] private Slider pianoVolumeSlider;
    [FormerlySerializedAs("pianoValue")]
    [SerializeField] private TMP_Text pianoVolumeText;
    [FormerlySerializedAs("menuMusic")]
    [SerializeField] private Slider menuMusicVolumeSlider;
    [FormerlySerializedAs("menuValue")]
    [SerializeField] private TMP_Text menuMusicVolumeText;

    [Header("Gameplay")]
    [FormerlySerializedAs("speed")]
    [SerializeField] private Slider fallSpeedSlider;
    [FormerlySerializedAs("speedValue")]
    [SerializeField] private TMP_Text fallSpeedText;
    [FormerlySerializedAs("labels")]
    [SerializeField] private Toggle showLabelsToggle;
    [FormerlySerializedAs("labelState")]
    [SerializeField] private TMP_Text showLabelsStateText;
    [FormerlySerializedAs("liveAccuracy")]
    [SerializeField] private Toggle showLiveAccuracyToggle;
    [FormerlySerializedAs("accuracyState")]
    [SerializeField] private TMP_Text liveAccuracyStateText;

    [Header("MIDI")]
    [FormerlySerializedAs("midiDevice")]
    [SerializeField] private TMP_Dropdown midiDeviceDropdown;
    [FormerlySerializedAs("refreshDevices")]
    [SerializeField] private Button refreshDevicesButton;
    [FormerlySerializedAs("midiStatus")]
    [SerializeField] private TMP_Text midiStatusText;
    [FormerlySerializedAs("midiTest")]
    [SerializeField] private TMP_Text midiTestText;

    public static float FallSpeed => Mathf.Clamp(PlayerPrefs.GetFloat("FallSpeed", DefaultSpeed), 0.5f, 3f);
    public static bool ShowAccuracy => PlayerPrefs.GetInt("ShowLiveAccuracy", DefaultAccuracy) != 0;
    public static float MenuMusicVolume => PlayerPrefs.GetInt("MenuMusicVolume", PlayerPrefs.GetInt("MusicVolume", DefaultVolume)) / 100f;
    public static float MusicVolume => PlayerPrefs.GetInt("MusicVolume", DefaultVolume) / 100f;
    public static float PianoVolume => PlayerPrefs.GetInt("PianoVolume", DefaultVolume) / 100f;
    public static bool ShowLabels => PlayerPrefs.GetInt("ShowLabels", DefaultLabels) == 1;

    private List<string> ports = new();
    [SerializeField] private TMP_Dropdown detectionMode;
    [SerializeField] private Slider sensitivity;
    [SerializeField] private TMP_Text sensitivityText;
    private readonly System.Text.StringBuilder chord = new();
    private readonly PianoMicrophone microphone = new();
    private bool pausedMenu;
    private bool canTestMic;
    private MidiIn midiInput;
    private int lastNote = -1;
    private string selectedPort;
    private string offlinePort;
    private bool useDefaultPort;

    private void Start()
    {
        for (int i = 0; i < sectionButtons.Length; i++)
        {
            int index = i;
            sectionButtons[i].onClick.AddListener(() => ScrollToSection(index));
        }

        midiTestText.raycastTarget = true;
        var test = midiTestText.gameObject.AddComponent<Button>();
        test.targetGraphic = midiTestText;
        test.onClick.AddListener(ToggleMicrophoneTest);
        detectionMode.ClearOptions();
        detectionMode.AddOptions(new List<string> { "Polyphonic", "Monophonic" });
        LoadPreferences();
        BindControls();
        Refresh();
        settingsScrollRect.onValueChanged.AddListener(_ => HighlightSection());
        HighlightSection();
    }

    private void Update()
    {
        if (microphone.Active)
        {
            microphone.Read();
            chord.Clear();
            for (int key = 21; key <= 108; key++)
            {
                if (!microphone.IsHeld(key)) continue;
                if (chord.Length > 0) chord.Append(" + ");
                chord.Append(pitchNames[key % 12]).Append(key / 12 - 1);
            }
            if (chord.Length == 0) chord.Append("Click to stop");
            else chord.Append("  ·  Stop");
            midiTestText.SetText(chord);
            return;
        }
        int note = Interlocked.Exchange(ref lastNote, -1);
        if (note >= 0) midiTestText.text = $"{pitchNames[note % 12]}{note / 12 - 1} ({note})";
    }

    private void OnDisable() => CloseInput();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RestoreDisplay()
    {
        QualitySettings.vSyncCount = PlayerPrefs.GetInt("VSync", DefaultVSync) > 0 ? 1 : 0;
        Application.targetFrameRate = PlayerPrefs.GetInt("FrameRate", DefaultFrameRate);
        if (!Application.isEditor && PlayerPrefs.HasKey("DisplayMode"))
        {
            Screen.fullScreenMode = displayModes[Mathf.Clamp(PlayerPrefs.GetInt("DisplayMode"), 0, 2)];
        }
    }

    private void LoadPreferences(bool defaults = false)
    {
        int Read(string key, int fallback) => defaults ? fallback : PlayerPrefs.GetInt(key, fallback);
        languageDropdown.SetValueWithoutNotify(Read("Language", DefaultLanguage));
        displayModeDropdown.SetValueWithoutNotify(Read("DisplayMode", DefaultDisplay));
        showLabelsToggle.SetIsOnWithoutNotify(defaults ? DefaultLabels != 0 : ShowLabels);
        musicVolumeSlider.SetValueWithoutNotify(defaults ? DefaultVolume : MusicVolume * 100);
        pianoVolumeSlider.SetValueWithoutNotify(defaults ? DefaultVolume : PianoVolume * 100);
        menuMusicVolumeSlider.SetValueWithoutNotify(defaults ? DefaultVolume : MenuMusicVolume * 100);
        fallSpeedSlider.SetValueWithoutNotify(defaults ? DefaultSpeed : FallSpeed);
        showLiveAccuracyToggle.SetIsOnWithoutNotify(defaults ? DefaultAccuracy != 0 : ShowAccuracy);
        frameRateDropdown.SetValueWithoutNotify(Array.IndexOf(frameRates, Read("FrameRate", DefaultFrameRate)));
        vSyncToggle.SetIsOnWithoutNotify(Read("VSync", DefaultVSync) > 0);
        // No saved choice selects the first port. An empty string means No Device.
        detectionMode.SetValueWithoutNotify(Read(PianoMicrophone.ModeKey, 0));
        sensitivity.SetValueWithoutNotify(Read(PianoMicrophone.SensitivityKey, 50));
        sensitivityText.text = sensitivity.value + "%";
        useDefaultPort = defaults || !PlayerPrefs.HasKey("MidiPort");
        selectedPort = useDefaultPort ? null : PlayerPrefs.GetString("MidiPort");
        RefreshDevices();
    }

    private void ShowResetDialog(bool visible)
    {
        settingsGroup.interactable = !visible;
        resetDialog.SetActive(visible);
        (visible ? cancelResetButton : resetButton).Select();
    }

    private void BindControls()
    {
        resetButton.onClick.AddListener(() => ShowResetDialog(true));
        cancelResetButton.onClick.AddListener(() => ShowResetDialog(false));
        confirmResetButton.onClick.AddListener(() =>
        {
            ShowResetDialog(false);
            LoadPreferences(defaults: true);
            Refresh();
            statusText.text = "Press Apply";
        });
        detectionMode.onValueChanged.AddListener(mode => microphone.SetMode(mode == 0));
        sensitivity.onValueChanged.AddListener(value =>
        {
            sensitivityText.text = value + "%";
            microphone.SetSensitivity(value);
        });
        refreshDevicesButton.onClick.AddListener(RefreshDevices);
        midiDeviceDropdown.onValueChanged.AddListener(index =>
        {
            useDefaultPort = index == 0;
            selectedPort = index switch
            {
                0 => null,
                1 => PianoMicrophone.Preference,
                2 => "",
                _ => index - 3 < ports.Count ? ports[index - 3] : offlinePort
            };
            Connect();
            Refresh();
        });

        fallSpeedSlider.onValueChanged.AddListener(value =>
        {
            fallSpeedSlider.SetValueWithoutNotify(Mathf.Round(value * 100) / 100);
            Refresh();
        });
        menuMusicVolumeSlider.onValueChanged.AddListener(_ => Refresh());
        showLiveAccuracyToggle.onValueChanged.AddListener(_ => Refresh());
        frameRateDropdown.onValueChanged.AddListener(_ => Refresh());
        vSyncToggle.onValueChanged.AddListener(_ => Refresh());
        showLabelsToggle.onValueChanged.AddListener(_ => Refresh());
        musicVolumeSlider.onValueChanged.AddListener(_ => Refresh());
        pianoVolumeSlider.onValueChanged.AddListener(_ => Refresh());
        languageDropdown.onValueChanged.AddListener(_ => Refresh());
        displayModeDropdown.onValueChanged.AddListener(_ => Refresh());
        applyButton.onClick.AddListener(Apply);
        backButton.onClick.AddListener(() =>
        {
            backButton.interactable = false;
            SceneManager.LoadSceneAsync("MainMenuScene");
        });
    }

    private void ScrollToSection(int index)
    {
        float distance = settingsScrollRect.content.rect.height - settingsScrollRect.viewport.rect.height;
        if (distance <= 0)
        {
            return;
        }

        settingsScrollRect.StopMovement();
        float top = -((RectTransform)sectionPanels[index].transform).anchoredPosition.y;
        settingsScrollRect.verticalNormalizedPosition = 1f - Mathf.Clamp01(top / distance);
        HighlightSection();
    }

    private void HighlightSection()
    {
        int selected = 0;
        float offset = settingsScrollRect.content.anchoredPosition.y;
        for (int i = 1; i < sectionPanels.Length; i++)
        {
            float top = -((RectTransform)sectionPanels[i].transform).anchoredPosition.y;
            if (top <= offset + 15f)
            {
                selected = i;
            }
        }

        if (settingsScrollRect.verticalNormalizedPosition <= 0.001f)
        {
            selected = sectionPanels.Length - 1;
        }

        for (int i = 0; i < sectionButtons.Length; i++)
        {
            sectionButtons[i].image.color = i == selected ? new Color32(43, 67, 88, 255) : Color.clear;
        }
    }

    private void Refresh()
    {
        menuMusicVolumeText.text = menuMusicVolumeSlider.value + "%";
        fallSpeedText.text = fallSpeedSlider.value.ToString("0.00") + "\u00D7";
        liveAccuracyStateText.text = showLiveAccuracyToggle.isOn ? "On" : "Off";
        vSyncStateText.text = vSyncToggle.isOn ? "On" : "Off";
        // Desktop VSync takes precedence over the software frame cap.
        frameRateDropdown.interactable = !vSyncToggle.isOn;
        musicVolumeText.text = musicVolumeSlider.value + "%";
        pianoVolumeText.text = pianoVolumeSlider.value + "%";
        showLabelsStateText.text = showLabelsToggle.isOn ? "On" : "Off";
        statusText.text = "";
    }

    private void Apply()
    {
        PlayerPrefs.SetInt("Language", languageDropdown.value);
        PlayerPrefs.SetInt("ShowLabels", showLabelsToggle.isOn ? 1 : 0);
        PlayerPrefs.SetInt("MusicVolume", (int)musicVolumeSlider.value);
        PlayerPrefs.SetInt("PianoVolume", (int)pianoVolumeSlider.value);
        PlayerPrefs.SetInt("DisplayMode", displayModeDropdown.value);
        PlayerPrefs.SetInt("MenuMusicVolume", (int)menuMusicVolumeSlider.value);
        PlayerPrefs.SetFloat("FallSpeed", fallSpeedSlider.value);
        PlayerPrefs.SetInt("ShowLiveAccuracy", showLiveAccuracyToggle.isOn ? 1 : 0);
        PlayerPrefs.SetInt("VSync", vSyncToggle.isOn ? 1 : 0);
        PlayerPrefs.SetInt("FrameRate", frameRates[frameRateDropdown.value]);
        if (useDefaultPort)
        {
            PlayerPrefs.DeleteKey("MidiPort");
        }
        else if (selectedPort != null)
        {
            PlayerPrefs.SetString("MidiPort", selectedPort);
        }

        PlayerPrefs.SetInt(PianoMicrophone.ModeKey, detectionMode.value);
        PlayerPrefs.SetInt(PianoMicrophone.SensitivityKey, (int)sensitivity.value);
        PlayerPrefs.Save();
        RestoreDisplay();
        statusText.text = "Saved";
    }

    // Update only the edited field so other unapplied Options changes survive.
    internal void ReflectQuickSetting(string key, int value)
    {
        switch (key)
        {
            case "MenuMusicVolume": menuMusicVolumeSlider.SetValueWithoutNotify(value); break;
            case "MusicVolume": musicVolumeSlider.SetValueWithoutNotify(value); break;
            case "PianoVolume": pianoVolumeSlider.SetValueWithoutNotify(value); break;
            case "ShowLabels": showLabelsToggle.SetIsOnWithoutNotify(value != 0); break;
            case "ShowLiveAccuracy": showLiveAccuracyToggle.SetIsOnWithoutNotify(value != 0); break;
        }
        Refresh();
    }

    internal void HeaderInputChanged()
    {
        useDefaultPort = !PlayerPrefs.HasKey("MidiPort");
        selectedPort = useDefaultPort ? null : PlayerPrefs.GetString("MidiPort");
        RefreshDevices();
        Refresh();
    }

    private void RefreshDevices()
    {
        CloseInput();
        ports.Clear();

        try
        {
            using var probe = MidiIn.Create();
            if (probe.IsInvalid || !probe.IsOk)
            {
                throw new InvalidOperationException();
            }

            ports = MidiKeyboardInput.PortNames(probe);
        }
        catch (Exception ex)
        {

            Debug.LogWarning("MIDI scan failed: " + ex.Message);
        }

        var options = new List<string> { "Auto (MIDI first)", "Piano microphone", "PC keyboard only" };
        options.AddRange(ports);
        int index = useDefaultPort ? 0 : selectedPort == PianoMicrophone.Preference ? 1 :
            string.IsNullOrEmpty(selectedPort) ? 2 : ports.IndexOf(selectedPort) + 3;
        if (index == 2 && !string.IsNullOrEmpty(selectedPort))
        {
            offlinePort = selectedPort;
            index = options.Count;
            options.Add(selectedPort + " (offline)");
        }

        midiDeviceDropdown.ClearOptions();
        midiDeviceDropdown.AddOptions(options);
        midiDeviceDropdown.SetValueWithoutNotify(index);
        Connect();
    }

    private void OfferMicrophone()
    {
        canTestMic = Microphone.devices.Length > 0;
        midiStatusText.text = canTestMic ? "Microphone" : "No microphone";
        midiTestText.text = canTestMic ? "Click to test mic" : "Check device";
    }

    private void ToggleMicrophoneTest()
    {
        if (!canTestMic) return;
        if (microphone.Active)
        {
            CloseInput();
            OfferMicrophone();
            return;
        }
        if (!microphone.Start(detectionMode.value == 0, sensitivity.value))
        {
            midiStatusText.text = "Mic unavailable";
            return;
        }
        var music = MenuMusicManager.Instance;
        pausedMenu = music && music.CurrentSong != null && !music.IsPaused;
        if (pausedMenu) music.TogglePause();
        midiStatusText.text = "Listening";
        midiTestText.text = "Click to stop";
    }

    private void Connect()
    {
        CloseInput();
        midiTestText.text = "Waiting for input";
        midiStatusText.text = "Disconnected";
        if (selectedPort == PianoMicrophone.Preference || (useDefaultPort && ports.Count == 0))
        {
            OfferMicrophone();
            return;
        }
        if (!useDefaultPort && string.IsNullOrEmpty(selectedPort))
        {
            midiStatusText.text = "PC keyboard";
            midiTestText.text = "External input off";
            return;
        }
        int port = useDefaultPort ? 0 : ports.IndexOf(selectedPort);
        if (port < 0) return;
        try
        {
            midiInput = MidiIn.Create();
            if (midiInput.IsInvalid || !midiInput.IsOk ||
                MidiKeyboardInput.PortNames(midiInput).IndexOf(ports[port]) != port)
            {
                throw new InvalidOperationException("Refresh the device list.");
            }

            midiInput.MessageReceived = ReceiveNote;
            midiInput.OpenPort(port);
            if (!midiInput.IsOk)
            {
                throw new InvalidOperationException(midiInput.Error);
            }

            midiStatusText.text = "MIDI connected";
        }
        catch (Exception ex)
        {
            CloseInput();
            if (useDefaultPort) OfferMicrophone();
            else midiStatusText.text = "Connection failed";
            Debug.LogWarning("MIDI test unavailable: " + ex.Message);
        }
    }

    // RtMidi can invoke this off the main thread.
    private void ReceiveNote(double time, ReadOnlySpan<byte> data)
    {
        if (data.Length >= 3 && (data[0] & 0xF0) == 0x90 && data[2] > 0)
        {
            Interlocked.Exchange(ref lastNote, data[1]);
        }
    }

    private void CloseInput()
    {
        microphone.Stop();
        canTestMic = false;
        var music = MenuMusicManager.Instance;
        if (pausedMenu && music && music.IsPaused) music.TogglePause();
        pausedMenu = false;
        midiInput?.Dispose();
        midiInput = null;
        Interlocked.Exchange(ref lastNote, -1);
    }
}
