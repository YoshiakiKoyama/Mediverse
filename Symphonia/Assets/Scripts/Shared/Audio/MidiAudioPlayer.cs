using System;
using System.Collections.Generic;
using Note = MidiSongReader.MidiNoteData;
using UnityEngine;

/// <summary>Schedules piano samples on reusable audio sources using a caller-supplied DSP timeline.</summary>
public sealed class MidiAudioPlayer
{
    /// <summary>Tracks the scheduled release and end of a single piano sample.</summary>
    private sealed class Voice
    {
        public AudioSource source;
        public double release;
        public double end;
        public float gain;
    }

    public const double ReleaseSeconds = 0.08;

    private readonly double lookAhead;
    private readonly GameObject owner;
    private readonly Func<int, AudioClip> sample;
    private readonly List<Voice> voices = new();
    private readonly bool[] loadedSamples = new bool[128];
    private IReadOnlyList<Note> notes;
    private int nextNoteIndex;

    public MidiAudioPlayer(GameObject owner, Func<int, AudioClip> sample, double lookAhead = 0.15)
    {
        this.owner = owner;
        this.sample = sample;
        this.lookAhead = lookAhead;
    }

    /// <summary>Loads each required piano sample once before scheduling notes.</summary>
    public void Prepare(IReadOnlyList<Note> song)
    {
        notes = song;
        foreach (var note in song)
        {
            int pitch = note.noteNumber;
            if (loadedSamples[pitch])
            {
                continue;
            }

            var clip = sample(pitch);
            if (clip)
            {
                loadedSamples[pitch] = clip.LoadAudioData();
            }
        }
    }

    /// <summary>Schedules upcoming notes and fades released voices relative to the supplied DSP origin.</summary>
    public void Tick(double origin, float volume, bool resuming = false)
    {
        double dspTime = AudioSettings.dspTime;
        double now = dspTime - origin;
        foreach (var voice in voices)
        {
            if (voice.end == 0)
            {
                continue;
            }

            if (dspTime >= voice.end)
            {
                voice.source.Stop();
                voice.end = 0;
                continue;
            }

            float fade = dspTime < voice.release ? 1f : (float)((voice.end - dspTime) / ReleaseSeconds);
            float gain = voice.gain * volume * fade;
            if (voice.source.volume != gain)
            {
                voice.source.volume = gain;
            }
        }

        while (nextNoteIndex < notes.Count && notes[nextNoteIndex].startTime <= now + lookAhead)
        {
            var note = notes[nextNoteIndex++];
            if (note.endTime <= now)
            {
                continue;
            }

            var clip = sample(note.noteNumber);
            if (!clip)
            {
                continue;
            }

            // Rebuild sustained notes at their sample offsets after a menu pause.
            double offset = resuming ? Math.Max(0, now - note.startTime) : 0;
            if (offset >= clip.length)
            {
                continue;
            }
            // Schedule against absolute DSP time so frame rate does not shift note onsets.
            var voice = GetVoice();
            double start = Math.Max(dspTime, origin + note.startTime);
            voice.release = origin + note.endTime;
            voice.end = Math.Min(start + clip.length - offset, voice.release + ReleaseSeconds);
            voice.gain = Mathf.Sqrt(note.velocity / 127f);
            voice.source.clip = clip;
            if (offset > 0)
            {
                voice.source.timeSamples = (int)(offset * clip.frequency);
            }

            voice.source.volume = voice.gain * volume;
            voice.source.PlayScheduled(start);
            voice.source.SetScheduledEndTime(voice.end);
        }
    }

    /// <summary>Cancels queued and sounding notes while retaining the source pool for reuse.</summary>
    public void Stop()
    {
        foreach (var voice in voices)
        {
            if (!voice.source)
            {
                continue;
            }

            voice.source.Stop();
            voice.source.clip = null;
            voice.end = 0;
        }

        nextNoteIndex = 0;
    }

    private Voice GetVoice()
    {
        foreach (var voice in voices)
        {
            if (voice.end == 0)
            {
                return voice;
            }
        }

        var added = new Voice { source = owner.AddComponent<AudioSource>() };
        added.source.playOnAwake = false;
        added.source.spatialBlend = 0;
        voices.Add(added);
        return added;
    }
}
