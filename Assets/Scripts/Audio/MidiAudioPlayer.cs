using System;
using System.Collections.Generic;
using UnityEngine;
using Note = MidiSongReader.MidiNoteData;

// Only the caller owns the timeline. Gameplay supplies SongClock's DSP origin.
public sealed class MidiAudioPlayer
{
    private readonly double lookAhead;
    public const double ReleaseSeconds = 0.08;

    private sealed class Voice
    {
        public AudioSource source;
        public double release, end;
        public float gain;
    }

    private readonly GameObject owner;
    private readonly Func<int, AudioClip> sample;
    private readonly List<Voice> voices = new();
    private readonly bool[] warmed = new bool[128];
    private IReadOnlyList<Note> notes;
    private int next;

    public MidiAudioPlayer(GameObject owner, Func<int, AudioClip> sample, double lookAhead = 0.15)
    {
        this.owner = owner;
        this.sample = sample;
        this.lookAhead = lookAhead;
    }

    public void Prepare(IReadOnlyList<Note> song)
    {
        notes = song;
        foreach (var note in song)
        {
            int pitch = note.noteNumber;
            if (warmed[pitch]) continue;
            var clip = sample(pitch);
            if (clip) warmed[pitch] = clip.LoadAudioData();
        }
    }

    public void Tick(double origin, bool resuming = false)
    {
        double dsp = AudioSettings.dspTime;
        double now = dsp - origin;
        float volume = SettingsManager.MusicVolume;
        foreach (var voice in voices)
        {
            if (voice.end == 0) continue;
            if (dsp >= voice.end)
            {
                voice.source.Stop();
                voice.end = 0;
                continue;
            }

            float fade = dsp < voice.release ? 1f : (float)((voice.end - dsp) / ReleaseSeconds);
            float gain = voice.gain * volume * fade;
            if (voice.source.volume != gain) voice.source.volume = gain;
        }

        while (next < notes.Count && notes[next].startTime <= now + lookAhead)
        {
            var note = notes[next++];
            if (note.endTime <= now) continue;
            var clip = sample(note.noteNumber);
            if (!clip) continue;

            // Rebuild sustained notes at their sample offsets after a menu pause.
            double offset = resuming ? Math.Max(0, now - note.startTime) : 0;
            if (offset >= clip.length) continue;
            var voice = GetVoice();
            double start = Math.Max(dsp, origin + note.startTime);
            voice.release = origin + note.endTime;
            voice.end = Math.Min(start + clip.length - offset, voice.release + ReleaseSeconds);
            voice.gain = Mathf.Sqrt(note.velocity / 127f);
            voice.source.clip = clip;
            if (offset > 0) voice.source.timeSamples = (int)(offset * clip.frequency);
            voice.source.volume = voice.gain * volume;
            voice.source.PlayScheduled(start);
            voice.source.SetScheduledEndTime(voice.end);
        }
    }

    private Voice GetVoice()
    {
        foreach (var voice in voices)
            if (voice.end == 0) return voice;

        var added = new Voice { source = owner.AddComponent<AudioSource>() };
        added.source.playOnAwake = false;
        added.source.spatialBlend = 0;
        voices.Add(added);
        return added;
    }

    public void Stop()
    {
        foreach (var voice in voices)
        {
            if (!voice.source) continue;
            voice.source.Stop();
            voice.source.clip = null;
            voice.end = 0;
        }
        next = 0;
    }
}
