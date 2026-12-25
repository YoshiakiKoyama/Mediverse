using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>Discovers one playable chart per song folder and shares it across scenes.</summary>
public static class SongLibrary
{
    private static Dictionary<string, SongData> byId = new();

    private static SongIndex index;
    private static long importedStamp;
    private static long ImportStamp => Directory.Exists(ImportedRoot) ? Directory.GetLastWriteTimeUtc(ImportedRoot).Ticks : 0;
    public static string ImportedRoot => Path.Combine(Application.persistentDataPath, "Songs");
    public static IReadOnlyList<SongData> Songs { get; private set; } = Array.Empty<SongData>();
    public static event Action Refreshed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        Refreshed = null;
        byId.Clear();
        index = null;
        importedStamp = 0;
        Songs = Array.Empty<SongData>();
    }

    public static SongData Find(string id)
    {
        return id != null && byId.TryGetValue(id, out var song) ? song : null;
    }

    /// <summary>Rescans disk and publishes a complete, sorted snapshot to the menu and song list.</summary>
    public static void Refresh()
    {
        index ??= new SongIndex(Path.Combine(Application.persistentDataPath, "Cache", "SongLibrary.json"));
        importedStamp = ImportStamp;
        ScanLibrary(Path.Combine(Application.streamingAssetsPath, "Songs"), ImportedRoot);
    }

    private static void ScanLibrary(string bundled, string imported)
    {
        var next = new Dictionary<string, SongData>();
        var folders = new HashSet<string>();
        Scan(bundled, next, folders);
        Scan(imported, next, folders);
        index.Prune(folders);
        index.Save();
        Publish(next);
    }

    // Reconcile external additions or removals only when the directory changed.
    internal static void CheckExternalChanges()
    {
        if (index == null || ImportStamp != importedStamp) Refresh();
    }

    internal static void RegisterImport(string destination, SongData draft, SongMetadata metadata)
    {
        string folder = Path.GetFullPath(destination);
        var midi = new FileInfo(Path.Combine(folder, metadata.midiFile));
        var info = new FileInfo(Path.Combine(folder, "info.json"));
        string art = string.IsNullOrEmpty(metadata.backgroundFile) ? null :
            Path.Combine(folder, metadata.backgroundFile);
        if (!midi.Exists || !info.Exists || (art != null && !File.Exists(art)))
            throw new IOException("The imported song is incomplete.");

        // ImportManager wrote the exact bytes already parsed for this draft.
        var song = new SongData(draft.Id, metadata, midi.FullName, art, null, draft);
        var next = new Dictionary<string, SongData>(byId);
        next.Add(song.Id, song);
        index.Store(song, midi, info);
        importedStamp = ImportStamp;
        index.Save();
        Publish(next);
    }

    private static void Publish(Dictionary<string, SongData> next)
    {
        var sorted = new List<SongData>(next.Values);
        sorted.Sort((a, b) =>
        {
            int order = StringComparer.OrdinalIgnoreCase.Compare(a.Title, b.Title);
            return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
        });

        byId = next;
        Songs = sorted.AsReadOnly();
        // A failed UI listener must not roll back a committed import.
        var listeners = Refreshed;
        if (listeners == null) return;
        foreach (Action listener in listeners.GetInvocationList())
        {
            try { listener(); }
            catch (Exception ex) { Debug.LogException(ex); }
        }
    }

    private static void Scan(string root, Dictionary<string, SongData> next, HashSet<string> seen)
    {
        string[] folders;
        try
        {
            folders = Directory.Exists(root) ? Directory.GetDirectories(root) : Array.Empty<string>();
            Array.Sort(folders, StringComparer.Ordinal);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Cannot scan {root}: {ex.Message}");
            return;
        }

        foreach (string folder in folders)
        {
            try
            {
                var full = Path.GetFullPath(folder);
                LoadFolder(full, next);
                seen.Add(full);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Skipping song folder {folder}: {ex.Message}");
            }
        }
    }

    private static void LoadFolder(string folder, Dictionary<string, SongData> next)
    {
        var entry = index.Find(folder);
        var info = new FileInfo(Path.Combine(folder, "info.json"));
        bool sameInfo = entry != null && entry.MatchesInfo(info);
        var metadata = sameInfo ? entry.metadata : ReadMetadata(folder);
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

        var file = new FileInfo(midi);
        bool sameMidi = entry != null && entry.MatchesMidi(file);
        // Revalidate the original preview time when the chart duration changes.
        if (sameInfo && !sameMidi) metadata = ReadMetadata(folder);
        byte[] bytes = sameMidi ? null : File.ReadAllBytes(midi);
        string id = sameMidi ? entry.id : SongData.CalculateId(bytes);
        string background = Match(Array.FindAll(files, IsImage), metadata.backgroundFile);
        if (!sameInfo || !sameMidi)
        {
            metadata.midiFile = file.Name;
            metadata.title = string.IsNullOrWhiteSpace(metadata.title) ? Path.GetFileName(folder) : metadata.title.Trim();
            metadata.difficulty = metadata.Difficulty.ToString();
        }

        var cached = Find(id);
        if (cached?.NotesUnavailable == true) cached = null;
        var song = sameMidi
            ? new SongData(entry, metadata, midi, background, cached)
            : new SongData(id, metadata, midi, background, bytes, cached);
        if (!sameInfo || !sameMidi) index.Store(song, file, info);
        if (!next.TryAdd(id, song))
            Debug.LogWarning($"Skipping duplicate MIDI file: {midi}");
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
