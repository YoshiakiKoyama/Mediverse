using System;
using System.Collections.Generic;
using System.IO;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using UnityEngine;

/// <summary>Parses MIDI bytes and exposes the selected library chart to gameplay.</summary>
public class MidiSongReader : MonoBehaviour
{
    /// <summary>Describes a single MIDI note in seconds relative to the start of the song.</summary>
    public readonly struct MidiNoteData
    {
        public readonly int noteNumber;
        public readonly int velocity;
        public readonly double startTime;
        public readonly double endTime;
        public double Duration => endTime - startTime;

        public MidiNoteData(int pitch, int volume, double start, double end)
        {
            noteNumber = pitch;
            velocity = volume;
            startTime = start;
            endTime = end;
        }
    }

    public IReadOnlyList<MidiNoteData> Notes { get; private set; } = Array.Empty<MidiNoteData>();
    public SongData LoadedSong { get; private set; }
    public double SongDuration { get; private set; }

    private void Awake()
    {
        LoadedSong = SongSelection.SelectedSong;
        // The menu music bootstrap populates the library before any scene opens.
        if (LoadedSong == null && SongLibrary.Songs.Count > 0)
        {
            LoadedSong = SongLibrary.Songs[0];
        }

        if (LoadedSong == null)
        {
            return;
        }

        Notes = LoadedSong.Notes;
        if (Notes.Count == 0)
        {
            LoadedSong = null;
            return;
        }
        SongDuration = LoadedSong.Duration;
    }

    /// <summary>Uses the opening BPM for display and the complete tempo map for timing.</summary>
    internal static (double duration, double bpm, IReadOnlyList<MidiNoteData> notes) ReadSong(byte[] bytes)
    {
        var notes = new List<MidiNoteData>();
        double duration = 0;
        using var stream = new MemoryStream(bytes, false);
        var midi = MidiFile.Read(stream);
        // Use the tempo map for both endpoints because a note can span a tempo change.
        var tempo = midi.GetTempoMap();
        foreach (var note in midi.GetNotes())
        {
            int pitch = note.NoteNumber;
            if (pitch < 21 || pitch > 108 || note.Length <= 0)
            {
                continue;
            }

            double end = TimeConverter.ConvertTo<MetricTimeSpan>(note.Time + note.Length, tempo)
                .TotalMicroseconds / 1_000_000d;
            duration = Math.Max(duration, end);

            double start = TimeConverter.ConvertTo<MetricTimeSpan>(note.Time, tempo)
                .TotalMicroseconds / 1_000_000d;
            notes.Add(new MidiNoteData(pitch, note.Velocity, start, end));
        }

        if (notes.Count == 0)
        {
            throw new InvalidDataException("No playable piano notes.");
        }

        notes.Sort((a, b) => a.startTime.CompareTo(b.startTime));
        double bpm = tempo.GetTempoAtTime((MidiTimeSpan)0).BeatsPerMinute;
        return (duration, bpm, notes.AsReadOnly());
    }
}
