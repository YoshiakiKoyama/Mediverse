using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>Shares a single silent video background between the main menu and settings.</summary>
public sealed class MenuBackground : MonoBehaviour
{
    private static MenuBackground instance;

    [Header("Video background")]
    [FormerlySerializedAs("player")]
    [SerializeField] private VideoPlayer videoPlayer;
    [FormerlySerializedAs("screen")]
    [SerializeField] private RawImage videoRawImage;

    private void Awake()
    {
        if (instance && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        var clip = videoPlayer.clip;
        videoRawImage.GetComponent<AspectRatioFitter>().aspectRatio = (float)clip.width / clip.height;
        // Leave the existing camera background visible until decoding starts.
        videoRawImage.enabled = false;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
        videoPlayer.sendFrameReadyEvents = true;
        videoPlayer.frameReady += ShowFirstFrame;
        videoPlayer.Play();
    }

    private void OnDisable()
    {
        if (instance != this)
        {
            return;
        }

        videoPlayer.frameReady -= ShowFirstFrame;
        videoPlayer.Stop();
        if (videoPlayer.targetTexture)
        {
            videoPlayer.targetTexture.Release();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        // Also works when domain reload is disabled in the Editor.
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "MainMenuScene" || scene.name == "SettingsScene")
        {
            if (!instance)
            {
                Instantiate(Resources.Load<MenuBackground>("MenuVideoBackground"));
            }
        }
        else if (instance)
        {
            instance.gameObject.SetActive(false);
            Destroy(instance.gameObject);
            instance = null;
        }
    }

    private void ShowFirstFrame(VideoPlayer source, long frame)
    {
        videoRawImage.enabled = true;
        source.sendFrameReadyEvents = false;
        source.frameReady -= ShowFirstFrame;
    }
}
