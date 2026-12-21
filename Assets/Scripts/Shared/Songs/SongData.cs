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
    public IReadOnlyList<Note> Notes { get; }
    public int NoteCount => Notes.Count;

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
            Notes = cached.Notes;
        }
        else
        {
            (Duration, Bpm, Notes) = MidiSongReader.ReadSong(bytes);
        }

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
