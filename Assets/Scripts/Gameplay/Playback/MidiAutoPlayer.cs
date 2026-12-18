using System;
using System.Collections.Generic;
using Just5Store.Modules.PianoGame;
using UnityEngine;
using Note = MidiSongReader.MidiNoteData;

public class MidiAutoPlayer : MonoBehaviour
{
    [SerializeField] private Piano piano;
    [SerializeField] private MidiSongReader midiReader;
    [SerializeField] private SongClock songClock;
    [SerializeField] private bool autoplay = true;

    private MidiAudioPlayer player;
    private readonly List<Note> held = new();
    private readonly int[] counts = new int[128];
    private int nextVisual;
    private bool playing;

    private void Start()
    {
        if (!piano || !midiReader || !songClock)
        {
            Debug.LogError("Missing autoplay references.", this);
            enabled = false;
            return;
        }

        player = new MidiAudioPlayer(gameObject, pitch => piano.GetKeyByMidi(pitch)?.Sample);
        player.Prepare(midiReader.Notes);
    }

    private void Update()
    {
        if (!songClock.IsPlaying) return;
        if (!autoplay && !SongSelection.IsWatching)
        {
            if (playing) StopPlayback();
            return;
        }

        playing = true;
        player.Tick(songClock.StartDspTime);
        UpdateKeys(songClock.SongTime);
    }

    private void UpdateKeys(double now)
    {
        for (int i = held.Count - 1; i >= 0; i--)
        {
            var note = held[i];
            if (note.endTime > now) continue;
            if (--counts[note.noteNumber] == 0) piano.GetKeyByMidi(note.noteNumber)?.SetAutoHeld(false);
            held.RemoveAt(i);
        }

        var notes = midiReader.Notes;
        while (nextVisual < notes.Count && notes[nextVisual].startTime <= now)
        {
            var note = notes[nextVisual++];
            if (note.endTime <= now) continue;
            if (counts[note.noteNumber]++ == 0)
                piano.GetKeyByMidi(note.noteNumber)?.SetAutoHeld(true);
            held.Add(note);
        }
    }

    private void OnDisable() => StopPlayback();

    public void StopPlayback()
    {
        player?.Stop();
        if (piano)
            foreach (var note in held) piano.GetKeyByMidi(note.noteNumber)?.SetAutoHeld(false);
        held.Clear();
        Array.Clear(counts, 0, counts.Length);
        nextVisual = 0;
        playing = false;
    }
}
