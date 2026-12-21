using System;
using System.Collections.Generic;
using Just5Store.Modules.PianoGame;
using Note = MidiSongReader.MidiNoteData;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>Schedules song audio and updates key highlights against the same song clock.</summary>
public class MidiAutoPlayer : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Piano piano;
    [SerializeField] private MidiSongReader midiReader;
    [SerializeField] private SongClock songClock;

    [Header("Playback")]
    [Tooltip("Play the song automatically in Play Mode. Watch Mode always plays the song.")]
    [FormerlySerializedAs("autoplay")]
    [SerializeField] private bool shouldAutoplay = true;

    private MidiAudioPlayer player;
    private readonly List<Note> held = new();
    // Multiple overlapping notes can hold the same key.
    private readonly int[] heldCounts = new int[128];
    private int nextVisualIndex;
    private bool isPlaying;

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
        if (!songClock.IsPlaying)
        {
            return;
        }

        if (!shouldAutoplay && !SongSelection.IsWatching)
        {
            if (isPlaying)
            {
                StopPlayback();
            }
            return;
        }

        isPlaying = true;
        player.Tick(songClock.StartDspTime, SettingsManager.MusicVolume);
        UpdateKeys(songClock.SongTime);
    }

    private void OnDisable() => StopPlayback();

    /// <summary>Cancels scheduled audio and releases autoplay highlights.</summary>
    public void StopPlayback()
    {
        player?.Stop();
        if (piano)
        {
            foreach (var note in held)
            {
                piano.GetKeyByMidi(note.noteNumber)?.SetAutoHeld(false);
            }
        }

        held.Clear();
        Array.Clear(heldCounts, 0, heldCounts.Length);
        nextVisualIndex = 0;
        isPlaying = false;
    }

    private void UpdateKeys(double now)
    {
        for (int i = held.Count - 1; i >= 0; i--)
        {
            var note = held[i];
            if (note.endTime > now)
            {
                continue;
            }

            if (--heldCounts[note.noteNumber] == 0)
            {
                piano.GetKeyByMidi(note.noteNumber)?.SetAutoHeld(false);
            }

            held.RemoveAt(i);
        }

        var notes = midiReader.Notes;
        while (nextVisualIndex < notes.Count && notes[nextVisualIndex].startTime <= now)
        {
            var note = notes[nextVisualIndex++];
            if (note.endTime <= now)
            {
                continue;
            }

            if (heldCounts[note.noteNumber]++ == 0)
            {
                piano.GetKeyByMidi(note.noteNumber)?.SetAutoHeld(true);
            }

            held.Add(note);
        }
    }
}
