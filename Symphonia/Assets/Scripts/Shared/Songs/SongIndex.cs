using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// The index is disposable. Only names matched against an actual folder are used for I/O.
internal sealed class SongIndex
{
    [Serializable]
    internal sealed class Entry
    {
        public string folder, id, midiName;
        public long midiLength, midiTime, infoLength, infoTime;
        public SongMetadata metadata;
        public double duration, bpm;
        public int count;

        public bool MatchesMidi(FileInfo file) => midiName == file.Name &&
            midiLength == file.Length && midiTime == file.LastWriteTimeUtc.Ticks;

        public bool MatchesInfo(FileInfo file) => infoLength == (file.Exists ? file.Length : -1)
            && infoTime == (file.Exists ? file.LastWriteTimeUtc.Ticks : 0);

        public bool Valid => !string.IsNullOrEmpty(folder) && metadata != null &&
            id?.Length == 64 && Array.TrueForAll(id.ToCharArray(), Uri.IsHexDigit) &&
            midiLength > 0 && count > 0 && duration > 0 && bpm > 0 &&
            !double.IsInfinity(duration) && !double.IsInfinity(bpm);
    }

    [Serializable]
    private sealed class Snapshot
    {
        public int version;
        public List<Entry> entries;
    }

    private const int Version = 1;
    private readonly string path;
    private readonly Dictionary<string, Entry> entries = new();
    private bool dirty;

    public SongIndex(string path)
    {
        this.path = path;
        if (!File.Exists(path)) return;
        try
        {
            var snapshot = JsonUtility.FromJson<Snapshot>(File.ReadAllText(path));
            if (snapshot?.version != Version || snapshot.entries == null) return;
            foreach (var entry in snapshot.entries)
                if (entry != null && entry.Valid) entries[entry.folder] = entry;
        }
        catch (Exception ex)
        {
            Debug.LogWarning("Rebuilding song index: " + ex.Message);
            dirty = true;
        }
    }

    public Entry Find(string folder) => entries.TryGetValue(folder, out var entry) ? entry : null;

    public void Store(SongData song, FileInfo midi, FileInfo info)
    {
        entries[song.FolderPath] = new Entry
        {
            folder = song.FolderPath, id = song.Id, metadata = song.Metadata,
            midiName = midi.Name, midiLength = midi.Length, midiTime = midi.LastWriteTimeUtc.Ticks,
            infoLength = info.Exists ? info.Length : -1,
            infoTime = info.Exists ? info.LastWriteTimeUtc.Ticks : 0,
            duration = song.Duration, bpm = song.Bpm, count = song.NoteCount
        };
        dirty = true;
    }

    public void Prune(HashSet<string> folders)
    {
        if (folders.Count == entries.Count && folders.IsSupersetOf(entries.Keys)) return;
        foreach (string folder in new List<string>(entries.Keys))
            if (!folders.Contains(folder)) dirty |= entries.Remove(folder);
    }

    public void Save()
    {
        if (!dirty) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var data = new Snapshot { version = Version, entries = new List<Entry>(entries.Values) };
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(data));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
            dirty = false;
        }
        catch (Exception ex)
        {
            Debug.LogWarning("Could not save song index: " + ex.Message);
        }
    }
}
