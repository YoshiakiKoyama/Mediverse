using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;

public class MidiSongReader : MonoBehaviour
{
    [Header("MIDI File")]
    [SerializeField] private TextAsset midiFile;

    [Header("Debug")]
    [SerializeField] private bool printNotes = true;

    // Stores all notes from the MIDI song.
    public List<MidiNoteData> Notes { get; private set; }
        = new List<MidiNoteData>();

    [Serializable]
    public class MidiNoteData
    {
        public int noteNumber;
        public float startTime;
        public float duration;
        public float endTime;
        public int velocity;
    }

    private void Awake()
    {
        LoadMidi();
    }

    public void LoadMidi()
    {
        Notes.Clear();

        MidiFile midi;

        try
        {
            // Load the song selected in SongSelectionScene.
            if (!string.IsNullOrEmpty(SongSelection.SelectedMidiPath))
            {
                string path = SongSelection.SelectedMidiPath;

                if (!File.Exists(path))
                {
                    Debug.LogError("Selected MIDI file not found: " + path);
                    return;
                }

                midi = MidiFile.Read(path);

                Debug.Log("Loading selected song: " + path);
            }
            else
            {
                // Use Inspector MIDI file when testing GameplayScene directly.
                if (midiFile == null)
                {
                    Debug.LogError("Please select a song or assign a MIDI file!");
                    return;
                }

                using (MemoryStream stream = new MemoryStream(midiFile.bytes))
                {
                    midi = MidiFile.Read(stream);
                }

                Debug.Log("Loading Inspector MIDI file: " + midiFile.name);
            }

            // Get tempo information.
            TempoMap tempoMap = midi.GetTempoMap();

            // Read all notes.
            foreach (var note in midi.GetNotes())
            {
                // Convert MIDI ticks into seconds.
                MetricTimeSpan start =
                    TimeConverter.ConvertTo<MetricTimeSpan>(
                        note.Time,
                        tempoMap
                    );

                // Convert note duration into seconds.
                MetricTimeSpan length =
                    LengthConverter.ConvertTo<MetricTimeSpan>(
                        note.Length,
                        note.Time,
                        tempoMap
                    );

                float startSeconds =
                    (float)start.TotalMicroseconds / 1000000f;

                float durationSeconds =
                    (float)length.TotalMicroseconds / 1000000f;

                // Create note data.
                MidiNoteData data = new MidiNoteData
                {
                    noteNumber = (int)note.NoteNumber,
                    startTime = startSeconds,
                    duration = durationSeconds,
                    endTime = startSeconds + durationSeconds,
                    velocity = (int)note.Velocity
                };

                Notes.Add(data);
            }

            // Sort notes by start time.
            Notes.Sort((a, b) =>
                a.startTime.CompareTo(b.startTime));

            Debug.Log("MIDI loaded! Total notes: " + Notes.Count);

            if (printNotes)
            {
                foreach (MidiNoteData note in Notes)
                {
                    Debug.Log(
                        $"Note: {note.noteNumber} | " +
                        $"Start: {note.startTime:F2}s | " +
                        $"Duration: {note.duration:F2}s | " +
                        $"End: {note.endTime:F2}s | " +
                        $"Velocity: {note.velocity}"
                    );
                }
            }
        }
        catch (Exception ex)
        {
            Notes.Clear();
            Debug.LogError("Failed to load MIDI: " + ex.Message);
        }
    }
}