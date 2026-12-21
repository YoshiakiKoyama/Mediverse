using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>Streams local artwork independently of menu video and music playback.</summary>
public sealed class SongBackgroundUI : MonoBehaviour
{
    [Header("Background")]
    [SerializeField] private RawImage current;
    [SerializeField] private RawImage incoming;
    [SerializeField] private Image overlay;
    [SerializeField, Range(0, 1)] private float overlayOpacity = 0.6f;
    [SerializeField, Min(0)] private float fadeSeconds = 0.4f;

    private string requestedPath;
    private Coroutine transition;
    private Coroutine thumbnails;

    private void OnValidate()
    {
        if (overlay)
        {
            overlay.color = new Color(overlay.color.r, overlay.color.g, overlay.color.b, overlayOpacity);
        }
    }

    public void LoadThumbnails(IEnumerable<SongButtonUI> rows)
    {
        if (thumbnails != null)
        {
            StopCoroutine(thumbnails);
        }

        thumbnails = StartCoroutine(LoadRows(rows));
    }

    private IEnumerator LoadRows(IEnumerable<SongButtonUI> rows)
    {
        // Decode one source at a time. Rows keep only the scaled copy.
        foreach (var row in rows)
        {
            string path = row.Song.BackgroundPath;
            if (!File.Exists(path))
            {
                continue;
            }

            using var request = UnityWebRequestTexture.GetTexture(new Uri(path).AbsoluteUri, true);
            yield return request.SendWebRequest();
            if (request.result == UnityWebRequest.Result.Success)
            {
                var texture = DownloadHandlerTexture.GetContent(request);
                if (texture)
                {
                    row.SetThumbnail(texture);
                    Destroy(texture);
                }
            }
        }
    }

    public void Show(string path)
    {
        requestedPath = path;
        if (transition == null)
        {
            transition = StartCoroutine(Crossfade());
        }
    }

    private IEnumerator Crossfade()
    {
        // Coalesce rapid selections. Never install an obsolete download.
        yield return null;
        while (true)
        {
            string path = requestedPath;
            Texture2D texture = null;
            if (File.Exists(path))
            {
                using var request = UnityWebRequestTexture.GetTexture(new Uri(path).AbsoluteUri, true);
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                {
                    texture = DownloadHandlerTexture.GetContent(request);
                }

                if (requestedPath != path)
                {
                    Destroy(texture);
                    continue;
                }
            }

            // Each layer has a dark backing for transparent or missing images.
            incoming.texture = texture;
            incoming.enabled = texture;
            if (texture)
            {
                incoming.GetComponent<AspectRatioFitter>().aspectRatio = (float)texture.width / texture.height;
            }

            var layer = incoming.transform.parent.GetComponent<CanvasGroup>();
            layer.transform.SetSiblingIndex(1);
            layer.alpha = 0;
            while (layer.alpha < 1)
            {
                layer.alpha = fadeSeconds > 0 ? Mathf.Min(1, layer.alpha + Time.unscaledDeltaTime / fadeSeconds) : 1;
                yield return null;
            }

            Destroy(current.texture);
            current.texture = null;
            current.enabled = false;
            (current, incoming) = (incoming, current);
            if (requestedPath == path)
            {
                transition = null;
                yield break;
            }
        }
    }

    private void OnDestroy()
    {
        if (current) Destroy(current.texture);
        if (incoming) Destroy(incoming.texture);
    }
}
