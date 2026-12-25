using System;
using System.Collections.Generic;
using System.Linq;
using RtMidi;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static ProfileMenuUI;

/// <summary>Scene-local controls for the persistent menu player and saved preferences.</summary>
public sealed class MenuHeader : MonoBehaviour
{
    internal static ApiClient Client = ApiClient.Development;
    private const int PageSize = 8;
    private RectTransform canvas, bar, content, popup;
    private TMP_Text inputName, track, percent;
    private Button previous, pause, next;
    private HeaderIcon playIcon, speaker;
    private Slider volume;
    private Image progress;
    private ImportManager importer;
    private SettingsManager settings;
    private Vector2 size;
    private SongData displayed;
    private int shownVolume = -1;
    private static int Volume => Mathf.Clamp(PlayerPrefs.GetInt("MasterVolume", 100), 0, 100);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Client = ApiClient.Development;
        AudioListener.volume = Volume / 100f;
    }

    internal bool HasPopup => popup;

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "GameplayScene") return;
        var root = scene.GetRootGameObjects().FirstOrDefault(o => o.GetComponent<Canvas>());
        if (root && !root.GetComponent<MenuHeader>()) root.AddComponent<MenuHeader>();
    }

    private void Start()
    {
        canvas = (RectTransform)transform;
        importer = FindAnyObjectByType<ImportManager>();
        settings = FindAnyObjectByType<SettingsManager>();
        content = canvas.Find("Song library") as RectTransform
            ?? canvas.Find("Import Form") as RectTransform ?? canvas.Find("Settings") as RectTransform;
        bar = Box(canvas, "Menu header", 0, 0, 1920, 64);
        Paint(bar, new Color32(12, 21, 34, 248));
        Paint(Box(bar, "Rule", 0, 63, 0, 1), Slate).rectTransform.anchorMax = Vector2.one;
        IconButton("Quick settings", 12, HeaderIcon.Shape.Gear, ShowQuickSettings);
        inputName = Selector("Input", 70, 238, ShowInputs);
        Selector("Sound", 316, 164, () => Choices("Sound", 316, 222,
            new List<string> { "Piano" }, 0, _ => { })).text = "Piano";

        var center = Box(bar, "Music player", 0, 0, 560, 64);
        center.anchorMin = center.anchorMax = center.pivot = new Vector2(.5f, 1);
        previous = IconButton("Previous", 0, HeaderIcon.Shape.Previous, () => Transport(m => m.Previous()), center);
        pause = IconButton("Play or pause", 54, HeaderIcon.Shape.Pause, () => Transport(m => m.TogglePause()), center);
        playIcon = pause.GetComponentInChildren<HeaderIcon>();
        next = IconButton("Next", 108, HeaderIcon.Shape.Next, () => Transport(m => m.PlayRandom()), center);
        track = Selector("Select MIDI music", 168, 392, ShowSongs, center);
        track.text = "Select music";
        progress = Paint(Box(center, "Progress", 180, 54, 0, 2), Accent);
        progress.raycastTarget = false;

        var audio = Box(bar, "Master volume", -250, 0, 240, 64);
        audio.anchorMin = audio.anchorMax = audio.pivot = Vector2.one;
        Paint(audio, Color.clear);
        audio.gameObject.AddComponent<VolumeWheel>().change = step => SetVolume(Volume + step);
        speaker = IconButton("Mute or unmute", 0, HeaderIcon.Shape.Sound, () =>
            SetVolume(Volume == 0 ? PlayerPrefs.GetInt("AudibleVolume", 80) : 0), audio)
            .GetComponentInChildren<HeaderIcon>();
        volume = LevelSlider(audio, "Volume slider", 56, 10, 118, Volume, SetVolume);
        percent = Text(audio, "", 180, 0, 60, 64, 18, Muted, true);
        // Startup preloads the main menu, which selects the account server in Awake.
        if (gameObject.scene.name == "StartupScene")
            Text(bar, "Guest", 0, 8, 218, 48, 21, Muted, true)
                .rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Right, 16, 218);
        else
            gameObject.AddComponent<ProfileMenuUI>().Initialize(new AuthApi(Client), new UserApi(Client), bar);
        Layout();
    }

    // Keep existing fixed-size menu panels below the header at narrow aspect ratios.
    private void Layout()
    {
        size = canvas.rect.size;
        float scale = Mathf.Min(1, size.x / 1580f);
        if (scale <= 0) return;
        bar.localScale = Vector3.one * scale;
        bar.sizeDelta = new Vector2(size.x / scale, 64);
        if (!content) return;
        float top = 64 * scale;
        content.anchoredPosition = new Vector2(0, -top / 2);
        content.localScale = Vector3.one * Mathf.Clamp01(Mathf.Min(
            (size.x - 40) / content.rect.width, (size.y - top - 24) / content.rect.height));
    }

    private void Update()
    {
        if (canvas.rect.size != size) { ClosePopup(); Layout(); }
        if (popup && Keyboard.current?.escapeKey.wasPressedThisFrame == true) ClosePopup();
        string port = PlayerPrefs.GetString("MidiPort", "Auto MIDI");
        inputName.text = port == PianoMicrophone.Preference ? "Microphone" :
            port == "" ? "PC keyboard" : port;
        var music = MenuMusicManager.Instance;
        if (!music) return;
        if (displayed != music.CurrentSong)
        {
            displayed = music.CurrentSong;
            track.text = displayed?.Title ?? "Select music";
        }
        previous.interactable = music.CanGoBack;
        pause.interactable = displayed != null;
        next.interactable = SongLibrary.Songs.Count > 0;
        playIcon.Set(music.IsPaused ? HeaderIcon.Shape.Play : HeaderIcon.Shape.Pause);
        progress.rectTransform.sizeDelta = new Vector2(music.Duration > 0
            ? 364 * (float)(music.Elapsed / music.Duration) : 0, 2);
        if (shownVolume == Volume) return;
        shownVolume = Volume;
        volume.SetValueWithoutNotify(shownVolume);
        percent.text = shownVolume + "%";
        speaker.Set(shownVolume == 0 ? HeaderIcon.Shape.Muted : HeaderIcon.Shape.Sound);
    }

    private static void SetVolume(int value)
    {
        value = Mathf.Clamp(value, 0, 100);
        if (value > 0) PlayerPrefs.SetInt("AudibleVolume", value);
        else if (Volume > 0) PlayerPrefs.SetInt("AudibleVolume", Volume);
        PlayerPrefs.SetInt("MasterVolume", value);
        AudioListener.volume = value / 100f;
    }

    private void OnDestroy() => PlayerPrefs.Save();

    private void Transport(Action<MenuMusicManager> action)
    {
        if (importer && importer.IsPreviewing) importer.StopForHeader();
        action(MenuMusicManager.Instance);
    }

    private Button IconButton(string label, int x, HeaderIcon.Shape shape, Action click, Transform parent = null)
    {
        var button = ActionButton(parent ? parent : bar, "", x, 8, 48, 48, click);
        button.name = label;
        button.targetGraphic.color = Surface;
        var icon = Box(button.transform, "Icon", 10, 10, 28, 28).gameObject.AddComponent<HeaderIcon>();
        icon.raycastTarget = false;
        icon.Set(shape);
        return button;
    }

    private TMP_Text Selector(string label, int x, int width, Action open, Transform parent = null)
    {
        var button = ActionButton(parent ? parent : bar, "", x, 8, width, 48, open);
        button.name = label;
        button.targetGraphic.color = Surface;
        var arrow = Box(button.transform, "Expand", width - 30, 15, 18, 18).gameObject.AddComponent<HeaderIcon>();
        arrow.Set(HeaderIcon.Shape.Down);
        arrow.raycastTarget = false;
        return Text(button.transform, "", 14, 0, width - 50, 48, 20, Color.white);
    }

    private static Slider LevelSlider(RectTransform parent, string name, int x, int y,
        int width, int initial, Action<int> changed)
    {
        var rail = Box(parent, name, x, y, width, 44);
        Paint(rail, Color.clear);
        Paint(Box(rail, "Track", 0, 20, width, 4), Slate);
        var slider = rail.gameObject.AddComponent<Slider>();
        slider.maxValue = 100;
        slider.wholeNumbers = true;
        slider.fillRect = Box(Box(rail, "Fill area", 0, 20, width, 4), "Level", 0, 0, 0, 0);
        Paint(slider.fillRect, Accent);
        slider.handleRect = Box(Box(rail, "Handle area", 0, 13, width, 18), "Thumb", 0, 0, 10, 0);
        slider.handleRect.pivot = Vector2.one * .5f;
        slider.targetGraphic = Paint(slider.handleRect, Color.white);
        slider.SetValueWithoutNotify(initial);
        slider.onValueChanged.AddListener(v => changed((int)v));
        return slider;
    }

    private void ShowQuickSettings()
    {
        BeginPopup();
        var panel = Box(popup, "Quick settings panel", 12, 66, 430, 350);
        Paint(panel, Ink);
        // Consume clicks in the margins instead of dismissing the panel.
        panel.gameObject.AddComponent<EventTrigger>();
        Text(panel, "Quick settings", 20, 10, 300, 40, 23, Accent).fontStyle = FontStyles.Bold;
        ActionButton(panel, "Done", 322, 10, 92, 40, ClosePopup);
        Level("Menu music", "MenuMusicVolume", 62, SettingsManager.MenuMusicVolume);
        Level("Piano", "PianoVolume", 114, SettingsManager.PianoVolume);
        Level("Gameplay music", "MusicVolume", 166, SettingsManager.MusicVolume);
        Paint(Box(panel, "Divider", 20, 218, 390, 1), Slate);
        Switch("Show key labels", "ShowLabels", 232, SettingsManager.ShowLabels);
        Switch("Live accuracy", "ShowLiveAccuracy", 286, SettingsManager.ShowAccuracy);

        void Set(string key, int value)
        {
            // Pin the old fallback before changing gameplay volume on a fresh install.
            if (key == "MusicVolume" && !PlayerPrefs.HasKey("MenuMusicVolume"))
                PlayerPrefs.SetInt("MenuMusicVolume", Mathf.RoundToInt(SettingsManager.MenuMusicVolume * 100));
            PlayerPrefs.SetInt(key, value);
            if (settings) settings.ReflectQuickSetting(key, value);
        }

        void Level(string label, string key, int y, float current)
        {
            int initial = Mathf.RoundToInt(current * 100);
            Text(panel, label, 20, y, 170, 44, 19, Color.white);
            var value = Text(panel, initial + "%", 352, y, 66, 44, 18, Muted, true);
            LevelSlider(panel, key, 196, y, 146, initial, v =>
            {
                value.text = v + "%";
                Set(key, v);
            });
        }

        void Switch(string label, string key, int y, bool enabled)
        {
            Text(panel, label, 20, y, 272, 44, 19, Color.white);
            var button = ActionButton(panel, "", 310, y, 100, 44, () => { });
            button.name = key;
            var state = Text(button.transform, "", 0, 0, 100, 44, 19, Ink, true);
            void Draw()
            {
                state.text = enabled ? "On" : "Off";
                state.color = enabled ? Ink : Color.white;
                button.targetGraphic.color = enabled ? Accent : Slate;
            }
            Draw();
            button.onClick.AddListener(() =>
            {
                enabled = !enabled;
                Set(key, enabled ? 1 : 0);
                Draw();
            });
        }
    }

    private void ShowSongs()
    {
        var songs = SongLibrary.Songs.ToList();
        int active = songs.IndexOf(MenuMusicManager.Instance.CurrentSong);
        Choices("MIDI music", bar.rect.width / 2 - 112, 392, songs.Select(s => s.Title).ToList(),
            active, i => Transport(m => m.PlayTrack(songs[i])), Math.Max(0, active / PageSize));
    }

    private void ShowInputs()
    {
        var ports = new List<string> { null, "", PianoMicrophone.Preference };
        try
        {
            using var probe = MidiIn.Create();
            if (!probe.IsInvalid && probe.IsOk) ports.AddRange(MidiKeyboardInput.PortNames(probe));
        }
        catch (Exception ex) { Debug.LogWarning("MIDI scan failed: " + ex.Message); }
        var labels = new List<string> { "Auto (MIDI first)", "PC keyboard", "Piano microphone" };
        labels.AddRange(ports.Skip(3));
        labels.Add("Refresh devices");
        var current = PlayerPrefs.HasKey("MidiPort") ? PlayerPrefs.GetString("MidiPort") : null;
        Choices("Input", 70, 360, labels, ports.IndexOf(current), i =>
        {
            if (i == ports.Count) { ShowInputs(); return; }
            if (i == 0) PlayerPrefs.DeleteKey("MidiPort");
            else PlayerPrefs.SetString("MidiPort", ports[i]);
            PlayerPrefs.Save();
            if (settings) settings.HeaderInputChanged();
        });
    }

    // Only instantiate the visible page, even with thousands of imported songs.
    private void Choices(string title, float x, int width, List<string> options, int active,
        Action<int> select, int page = 0)
    {
        BeginPopup();
        int first = page * PageSize;
        int count = Math.Min(PageSize, options.Count - first);
        bool paging = options.Count > PageSize;
        var list = Box(popup, title, x, 66, width, 50 + count * 48 + (paging ? 54 : 0));
        Paint(list, Ink);
        Text(list, count == 0 ? "No songs available" : title, 16, 0, width - 32, 42, 18, Muted);
        for (int row = 0; row < count; row++)
        {
            int index = first + row;
            var button = ActionButton(list, "", 8, 42 + row * 48, width - 16, 44,
                () => { ClosePopup(); select(index); }, index == active);
            Text(button.transform, options[index], 12, 0, width - 40, 44, 19,
                index == active ? Ink : Color.white);
        }
        if (!paging) return;
        int y = 46 + count * 48;
        void Go(int offset) => Choices(title, x, width, options, active, select, page + offset);
        ActionButton(list, "<", 8, y, 70, 44, () => Go(-1)).interactable = page > 0;
        Text(list, $"{page + 1} / {(options.Count + PageSize - 1) / PageSize}", 80, y,
            width - 160, 44, 18, Muted, true);
        ActionButton(list, ">", width - 78, y, 70, 44, () => Go(1)).interactable = first + count < options.Count;
    }

    private void BeginPopup()
    {
        ClosePopup();
        popup = Box(bar, "Dismiss", 0, 0, bar.rect.width, canvas.rect.height / bar.localScale.x);
        var blocker = popup.gameObject.AddComponent<Button>();
        blocker.targetGraphic = Paint(popup, Color.clear);
        blocker.onClick.AddListener(ClosePopup);
    }

    private void ClosePopup()
    {
        if (!popup) return;
        PlayerPrefs.Save();
        popup.gameObject.SetActive(false);
        Destroy(popup.gameObject);
        popup = null;
    }
}

internal sealed class VolumeWheel : MonoBehaviour, IScrollHandler
{
    internal Action<int> change;
    public void OnScroll(PointerEventData e) => change(Math.Sign(e.scrollDelta.y) * 5);
}
