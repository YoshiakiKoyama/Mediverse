using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using Note = MidiSongReader.MidiNoteData;

/// <summary>One validated library entry. Artwork stays on disk until a future view needs it.</summary>
public sealed class SongData
{
    public string Id { get; }
    public SongMetadata Metadata { get; }
    public string Title => Metadata.title;
    public SongDifficulty Difficulty => Metadata.Difficulty;
    public string MidiPath { get; }
    public string FolderPath => Path.GetDirectoryName(MidiPath);
    public string BackgroundPath { get; }
    public double Duration { get; }
    public double Bpm { get; }
    private IReadOnlyList<Note> notes;
    internal bool NotesUnavailable => notes != null && notes.Count == 0;
    public int NoteCount { get; }
    public IReadOnlyList<Note> Notes => notes ??= LoadNotes();

    private IReadOnlyList<Note> LoadNotes()
    {
        try
        {
            var bytes = File.ReadAllBytes(MidiPath);
            if (CalculateId(bytes) != Id)
                throw new InvalidDataException("Chart changed. Refresh the library.");
            return MidiSongReader.ReadSong(bytes).notes;
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogWarning($"Cannot play {MidiPath}: {ex.Message}");
            return Array.Empty<Note>();
        }
    }

    internal SongData(SongIndex.Entry entry, SongMetadata metadata, string midiPath,
        string backgroundPath, SongData cached)
    {
        Id = entry.id;
        Metadata = metadata;
        MidiPath = midiPath;
        BackgroundPath = backgroundPath;
        Duration = entry.duration;
        Bpm = entry.bpm;
        NoteCount = entry.count;
        notes = cached?.notes;
        ValidatePreview(metadata);
    }

    internal SongData(string id, SongMetadata metadata, string midiPath, string backgroundPath,
        byte[] bytes, SongData cached)
    {
        Id = id;
        Metadata = metadata;
        MidiPath = midiPath;
        BackgroundPath = backgroundPath;

        // The hash identifies identical charts even after a rename or metadata edit.
        if (cached != null)
        {
            Duration = cached.Duration;
            Bpm = cached.Bpm;
            notes = cached.notes;
            NoteCount = cached.NoteCount;
        }
        else
        {
            (Duration, Bpm, notes) = MidiSongReader.ReadSong(bytes);
            NoteCount = notes.Count;
        }

        ValidatePreview(metadata);
    }

    private void ValidatePreview(SongMetadata metadata)
    {
        if (!(metadata.previewTime >= 0 && metadata.previewTime < Duration))
        {
            metadata.previewTime = 0;
        }
    }

    internal static string CalculateId(byte[] bytes)
    {
        // Keep the existing uppercase SHA-256 record filenames.
        using var hash = SHA256.Create();
        return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-", "");
    }
}
