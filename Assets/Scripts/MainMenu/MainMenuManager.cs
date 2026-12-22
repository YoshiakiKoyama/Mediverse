using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

/// <summary>Handles the main menu fade and prevents repeated navigation requests.</summary>
public class MainMenuManager : MonoBehaviour
{
    [Header("Menu UI")]
    [FormerlySerializedAs("menu")]
    [SerializeField] private CanvasGroup menuCanvasGroup;

    [Header("Transition (seconds)")]
    [FormerlySerializedAs("fadeIn")]
    [SerializeField, Min(0)] private float fadeInSeconds = 0.22f;

    private bool isLoading;

    private IEnumerator Start()
    {
        var profileMenu = menuCanvasGroup.gameObject.AddComponent<ProfileMenuUI>();
        profileMenu.Initialize();
        for (float t = 0; t < fadeInSeconds; t += Time.unscaledDeltaTime)
        {
            menuCanvasGroup.alpha = Mathf.SmoothStep(0, 1, t / fadeInSeconds);
            yield return null;
        }

        menuCanvasGroup.alpha = 1;
    }

    public void PlayGame() => Open("SongSelectScene");

    public void OpenImport() => Open("ImportScene");

    public void OpenSettings() => Open("SettingsScene");

    public void ExitGame() => Application.Quit();

    private void Open(string scene)
    {
        if (isLoading)
        {
            return;
        }

        isLoading = true;
        SceneManager.LoadSceneAsync(scene);
    }
}
