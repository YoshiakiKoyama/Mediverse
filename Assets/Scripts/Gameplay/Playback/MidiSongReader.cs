using System;
using System.Collections.Generic;
using System.IO;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using UnityEngine;

public class MidiSongReader : MonoBehaviour
{
    [SerializeField] private TextAsset midiFile;

    public readonly struct MidiNoteData
    {
        public readonly int noteNumber, velocity;
        public readonly double startTime, endTime;
        public double duration => endTime - startTime;

        public MidiNoteData(int pitch, int volume, double start, double end)
        {
            noteNumber = pitch;
            velocity = volume;
            startTime = start;
            endTime = end;
        }
    }

    private static TextAsset cachedSong;
    private static (double duration, IReadOnlyList<MidiNoteData> notes) cached;

    public IReadOnlyList<MidiNoteData> Notes { get; private set; } = Array.Empty<MidiNoteData>();
    public TextAsset LoadedSong { get; private set; }
    public double SongDuration { get; private set; }

    private void Awake()
    {
        var song = SongSelection.SelectedSong ? SongSelection.SelectedSong : midiFile;
        LoadedSong = song;
        if (!song)
        {
            Debug.LogError("No MIDI song selected or assigned.");
            return;
        }

        (SongDuration, Notes) = ReadSong(song);
    }

    // Keep just the most recent chart so preview and gameplay can share it safely.
    public static (double duration, IReadOnlyList<MidiNoteData> notes) ReadSong(TextAsset song)
    {
        if (song && song == cachedSong) return cached;
        var notes = new List<MidiNoteData>();
        double duration = 0;
        try
        {
            using var stream = new MemoryStream(song.bytes, false);
            var midi = MidiFile.Read(stream);
            var tempo = midi.GetTempoMap();
            foreach (var note in midi.GetNotes())
            {
                int pitch = note.NoteNumber;
                if (pitch < 21 || pitch > 108 || note.Length <= 0) continue;
                double end = TimeConverter.ConvertTo<MetricTimeSpan>(note.Time + note.Length, tempo)
                    .TotalMicroseconds / 1_000_000d;
                duration = Math.Max(duration, end);

                double start = TimeConverter.ConvertTo<MetricTimeSpan>(note.Time, tempo)
                    .TotalMicroseconds / 1_000_000d;
                notes.Add(new MidiNoteData(pitch, note.Velocity, start, end));
            }
            notes.Sort((a, b) => a.startTime.CompareTo(b.startTime));
            if (notes.Count == 0) Debug.LogWarning($"No playable piano notes in {song.name}.");
        }
        catch (Exception ex)
        {
            notes.Clear();
            duration = 0;
            Debug.LogWarning($"Cannot read {song.name}: {ex.Message}");
        }

        cachedSong = song;
        cached = (duration, notes);
        return cached;
    }
}
