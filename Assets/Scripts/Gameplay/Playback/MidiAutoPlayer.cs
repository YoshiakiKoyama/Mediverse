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

    private const double LookAhead = 0.15;
    private const double ReleaseSeconds = 0.08;
    private readonly List<Note> held = new();
    private readonly int[] counts = new int[128];
    private int nextAudio, nextVisual;
    private bool playing;

    private sealed class Voice
    {
        public AudioSource source;
        public double release, end;
        public float gain;
    }

    private readonly List<Voice> voices = new();

    private void Start()
    {
        if (!piano || !midiReader || !songClock)
        {
            Debug.LogError("Missing autoplay references.", this);
            enabled = false;
            return;
        }

        // Warm up only the samples used by this song during the countdown.
        var loaded = new HashSet<int>();
        foreach (var note in midiReader.Notes)
            if (loaded.Add(note.noteNumber))
                piano.GetKeyByMidi(note.noteNumber)?.Sample?.LoadAudioData();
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
        double dsp = AudioSettings.dspTime;
        double now = dsp - songClock.StartDspTime;
        foreach (var voice in voices)
        {
            if (voice.end == 0 || dsp < voice.release) continue;
            if (dsp >= voice.end)
            {
                voice.source.Stop();
                voice.end = 0;
            }
            else voice.source.volume = voice.gain * (float)((voice.end - dsp) / ReleaseSeconds);
        }

        var notes = midiReader.Notes;
        while (nextAudio < notes.Count && notes[nextAudio].startTime <= now + LookAhead)
        {
            var note = notes[nextAudio++];
            if (note.endTime <= now) continue;
            var clip = piano.GetKeyByMidi(note.noteNumber)?.Sample;
            if (clip) Schedule(note, clip, dsp);
        }

        UpdateKeys(songClock.SongTime);
    }

    private void Schedule(Note note, AudioClip clip, double dsp)
    {
        Voice voice = null;
        foreach (var candidate in voices)
            if (candidate.end <= dsp) { voice = candidate; break; }

        if (voice == null)
        {
            voice = new Voice { source = gameObject.AddComponent<AudioSource>() };
            voice.source.playOnAwake = false;
            voice.source.spatialBlend = 0;
            voices.Add(voice);
        }

        double start = Math.Max(dsp, songClock.StartDspTime + note.startTime);
        voice.release = songClock.StartDspTime + note.endTime;
        voice.end = Math.Min(start + clip.length, voice.release + ReleaseSeconds);
        voice.gain = SettingsManager.MusicVolume * Mathf.Sqrt(note.velocity / 127f);
        voice.source.clip = clip;
        voice.source.volume = voice.gain;
        voice.source.PlayScheduled(start);
        voice.source.SetScheduledEndTime(voice.end);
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
        foreach (var voice in voices)
        {
            if (voice.source) voice.source.Stop();
            voice.end = 0;
        }
        if (piano)
            foreach (var note in held) piano.GetKeyByMidi(note.noteNumber)?.SetAutoHeld(false);
        held.Clear();
        Array.Clear(counts, 0, counts.Length);
        nextAudio = nextVisual = 0;
        playing = false;
    }
}
