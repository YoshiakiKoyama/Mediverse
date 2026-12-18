using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{
    private bool loading;

    public void PlayGame() => Open("SongSelectScene");
    public void OpenSettings() => Open("SettingsScene");

    private void Open(string scene)
    {
        if (loading) return;
        loading = true;
        SceneManager.LoadSceneAsync(scene);
    }

    public void ExitGame() => Application.Quit();
}
