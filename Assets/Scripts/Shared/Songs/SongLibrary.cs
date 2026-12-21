using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>Discovers one playable chart per song folder and shares it across scenes.</summary>
public static class SongLibrary
{
    private static Dictionary<string, SongData> byId = new();

    public static string RootPath => Path.Combine(Application.dataPath, "Songs");
    public static IReadOnlyList<SongData> Songs { get; private set; } = Array.Empty<SongData>();
    public static event Action Refreshed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        Refreshed = null;
        byId.Clear();
        Songs = Array.Empty<SongData>();
    }

    public static SongData Find(string id)
    {
        return id != null && byId.TryGetValue(id, out var song) ? song : null;
    }

    /// <summary>Rescans disk and publishes a complete, sorted snapshot to the menu and song list.</summary>
    public static void Refresh()
    {
        string[] folders;
        try
        {
            folders = Directory.Exists(RootPath) ? Directory.GetDirectories(RootPath) : Array.Empty<string>();
            Array.Sort(folders, StringComparer.Ordinal);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Cannot scan {RootPath}: {ex.Message}");
            return;
        }

        var next = new Dictionary<string, SongData>();
        foreach (string folder in folders)
        {
            try
            {
                LoadFolder(folder, next);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Skipping song folder {folder}: {ex.Message}");
            }
        }

        var sorted = new List<SongData>(next.Values);
        sorted.Sort((a, b) =>
        {
            int order = StringComparer.OrdinalIgnoreCase.Compare(a.Title, b.Title);
            return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
        });

        byId = next;
        Songs = sorted.AsReadOnly();
        Refreshed?.Invoke();
    }

    private static void LoadFolder(string folder, Dictionary<string, SongData> next)
    {
        var metadata = ReadMetadata(folder);
        var files = Directory.GetFiles(folder);
        Array.Sort(files, StringComparer.Ordinal);

        // Resolve names only against files inside this folder, never external paths.
        var midiFiles = Array.FindAll(files, IsMidi);
        string midi = Match(midiFiles, metadata.midiFile);
        if (midi == null)
        {
            if (midiFiles.Length != 1)
            {
                throw new InvalidDataException("Specify one playable MIDI file in info.json.");
            }

            midi = midiFiles[0];
        }

        byte[] bytes = File.ReadAllBytes(midi);
        if (bytes.Length == 0)
        {
            throw new InvalidDataException("Empty MIDI file.");
        }

        string id = SongData.CalculateId(bytes);
        if (next.ContainsKey(id))
        {
            Debug.LogWarning($"Skipping duplicate MIDI file: {midi}");
            return;
        }

        string background = Match(Array.FindAll(files, IsImage), metadata.backgroundFile);
        metadata.midiFile = Path.GetFileName(midi);
        metadata.backgroundFile = background == null ? "" : Path.GetFileName(background);
        metadata.title = string.IsNullOrWhiteSpace(metadata.title) ? Path.GetFileName(folder) : metadata.title.Trim();
        metadata.difficulty = metadata.Difficulty.ToString();

        var song = new SongData(id, metadata, midi, background, bytes, Find(id));
        next.Add(id, song);
    }

    private static SongMetadata ReadMetadata(string folder)
    {
        string path = Path.Combine(folder, "info.json");
        if (File.Exists(path))
        {
            try
            {
                var metadata = new SongMetadata();
                JsonUtility.FromJsonOverwrite(File.ReadAllText(path), metadata);
                return metadata;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Using defaults for {path}: {ex.Message}");
            }
        }

        return new SongMetadata();
    }

    private static string Match(string[] files, string name)
    {
        return Array.Find(files, path => string.Equals(Path.GetFileName(path), name, StringComparison.OrdinalIgnoreCase));
    }

    internal static bool IsMidi(string path)
    {
        return path.EndsWith(".mid", StringComparison.OrdinalIgnoreCase) ||
               path.EndsWith(".midi", StringComparison.OrdinalIgnoreCase);
    }

    internal static bool IsImage(string path)
    {
        string extension = Path.GetExtension(path).ToLowerInvariant();
        return extension == ".jpg" || extension == ".jpeg" || extension == ".png";
    }
}
