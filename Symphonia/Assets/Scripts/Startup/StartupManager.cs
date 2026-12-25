using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

/// <summary>Fades the logo while the main menu loads and remembers early skip requests.</summary>
public class StartupManager : MonoBehaviour
{
    [Header("Intro UI")]
    [FormerlySerializedAs("logo")]
    [SerializeField] private CanvasGroup logoCanvasGroup;

    [Header("Timing (seconds)")]
    [FormerlySerializedAs("fadeIn")]
    [SerializeField, Min(0)] private float fadeInSeconds = 0.48f;
    [Tooltip("Time to show the logo at full opacity while the menu loads.")]
    [FormerlySerializedAs("hold")]
    [SerializeField, Min(0)] private float holdSeconds = 0.65f;
    [FormerlySerializedAs("fadeOut")]
    [SerializeField, Min(0)] private float fadeOutSeconds = 0.32f;

    private bool shouldSkip;
    private IDisposable skipListener;

    private void OnEnable()
    {
        skipListener = InputSystem.onAnyButtonPress.Call(control =>
        {
            if (control.device is Keyboard || control.device is Mouse)
            {
                shouldSkip = true;
            }
        });
    }

    private IEnumerator Start()
    {
        logoCanvasGroup.alpha = 0;
        var menu = SceneManager.LoadSceneAsync("MainMenuScene");
        menu.allowSceneActivation = false;

        // A scene held for activation reports 0.9 when ready.
        float elapsed = 0;
        while (menu.progress < 0.9f || (!shouldSkip && elapsed < fadeInSeconds + holdSeconds))
        {
            elapsed += Time.unscaledDeltaTime;
            logoCanvasGroup.alpha = fadeInSeconds > 0 ? Mathf.SmoothStep(0, 1, elapsed / fadeInSeconds) : 1;
            yield return null;
        }

        // Wait for pointer clicks to finish before fading away behind an open panel.
        var header = FindAnyObjectByType<MenuHeader>();
        yield return null;
        while (header && header.HasPopup) yield return null;

        float startAlpha = logoCanvasGroup.alpha;
        float duration = shouldSkip ? Mathf.Min(fadeOutSeconds, 0.1f) : fadeOutSeconds;
        for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
        {
            logoCanvasGroup.alpha = Mathf.SmoothStep(startAlpha, 0, t / duration);
            yield return null;
        }

        logoCanvasGroup.alpha = 0;
        // A dropdown can also open during the short fade.
        while (header && header.HasPopup) yield return null;
        menu.allowSceneActivation = true;
    }

    private void OnDisable() => skipListener?.Dispose();
}
