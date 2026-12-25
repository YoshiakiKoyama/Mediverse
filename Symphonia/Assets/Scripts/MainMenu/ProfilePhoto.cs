using System;
using System.IO;
using UnityEngine;

internal static class ProfilePhoto
{
    // Keep a square thumbnail so the profile does not depend on the source file.
    internal static byte[] ReadThumbnail(string path)
    {
        if (!SongLibrary.IsImage(path) || new FileInfo(path).Length > 8 * 1024 * 1024)
            throw new InvalidDataException("Unsupported profile image.");
        var source = new Texture2D(2, 2);
        var output = new Texture2D(256, 256, TextureFormat.RGBA32, false);
        var target = RenderTexture.GetTemporary(256, 256);
        var previous = RenderTexture.active;
        try
        {
            if (!source.LoadImage(File.ReadAllBytes(path), true))
                throw new InvalidDataException("Invalid image.");
            float side = Mathf.Min(source.width, source.height);
            Vector2 scale = new(side / source.width, side / source.height);
            Graphics.Blit(source, target, scale, (Vector2.one - scale) / 2);
            RenderTexture.active = target;
            output.ReadPixels(new Rect(0, 0, 256, 256), 0, 0);
            return output.EncodeToPNG();
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.Destroy(source);
            UnityEngine.Object.Destroy(output);
        }
    }
}
