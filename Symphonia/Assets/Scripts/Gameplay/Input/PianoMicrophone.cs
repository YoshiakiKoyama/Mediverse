using System;
using UnityEngine;

// Adapted from the archived AudioToMidi experiment. Only the latest pitch is retained.
public sealed class PianoMicrophone
{
    public const string Preference = ":microphone:";
    private AudioClip clip;
    private const string Device = null; // Unity uses the system default microphone.
    private float[] samples;
    public const string ModeKey = "MicMonophonic";
    public const string SensitivityKey = "MicSensitivity";
    private readonly PolyphonicPitchDetector detector = new();
    private readonly bool[] detected = new bool[109], previous = new bool[109], stable = new bool[109];
    private float[] mono;
    private bool polyphonic;
    private float threshold;
    private int lastPosition;
    public bool IsHeld(int key) => stable[key];

    public void SetSensitivity(float percent)
    {
        threshold = 0.01f * Mathf.Pow(10, (50 - Mathf.Clamp(percent, 0, 100)) / 50);
    }
    private bool warmedUp;
    public bool Active => clip != null;

    public void SetMode(bool chords)
    {
        if (mono != null && polyphonic == chords) return;
        polyphonic = chords;
        mono = new float[chords ? PolyphonicPitchDetector.Window : 1344];
        if (clip) samples = new float[mono.Length * 2 * clip.channels];
        ClearNotes();
    }

    public bool Start() => Start(PlayerPrefs.GetInt(ModeKey, 0) == 0, PlayerPrefs.GetInt(SensitivityKey, 50));

    public bool Start(bool chords, float sensitivity)
    {
        Stop();
        SetMode(chords);
        SetSensitivity(sensitivity);
        try
        {
            if (Microphone.devices.Length == 0) return false;
            clip = Microphone.Start(Device, true, 1, 44100);
            if (!clip) return false;
            samples = new float[mono.Length * 2 * clip.channels];
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning("Microphone unavailable: " + ex.Message);
            Stop();
            return false;
        }
    }

    public void Stop()
    {
        if (clip)
        {
            Microphone.End(Device);
            UnityEngine.Object.Destroy(clip);
        }
        clip = null;
        warmedUp = false;
        lastPosition = 0;
        ClearNotes();
    }

    private void ClearNotes()
    {
        Array.Clear(previous, 0, previous.Length);
        Array.Clear(stable, 0, stable.Length);
    }

    public void Read()
    {
        if (!clip || !Microphone.IsRecording(Device)) { ClearNotes(); return; }
        int position = Microphone.GetPosition(Device);
        int frames = mono.Length * 2;
        int advanced = (position - lastPosition + clip.samples) % clip.samples;
        if (advanced < 440 || (!warmedUp && position < frames)) return;
        warmedUp = true;
        lastPosition = position;
        // GetData wraps around the looping buffer, including at the one-second boundary.
        if (!clip.GetData(samples, (position - frames + clip.samples) % clip.samples)) { ClearNotes(); return; }
        int stride = 2 * clip.channels;
        for (int i = 0; i < mono.Length; i++)
        {
            float sum = 0;
            for (int j = 0; j < stride; j++) sum += samples[i * stride + j];
            mono[i] = sum / stride;
        }
        if (polyphonic)
            detector.Detect(mono, clip.frequency / 2f, threshold, detected);
        else
        {
            Array.Clear(detected, 0, detected.Length);
            int note = Detect(mono, clip.frequency / 2f, threshold);
            if (note >= 0) detected[note] = true;
        }

        // Debounce each key separately so held chord tones are not judged twice.
        for (int key = 21; key <= 108; key++)
        {
            if (detected[key] == previous[key]) stable[key] = detected[key];
            previous[key] = detected[key];
        }
    }

    // YIN normalized difference. Compare the newest samples first to minimize onset delay.
    public static int Detect(float[] input, float rate, float threshold = 0.01f)
    {
        const int window = 448;
        int end = input.Length - 1;
        float energy = 0;
        for (int i = 0; i < window; i++) energy += input[end-i] * input[end-i];
        if (energy < window * threshold * threshold) return -1;

        float total = 0, left = 1, middle = 1;
        int limit = Math.Min(input.Length - window, (int)(rate / 26f));
        for (int lag = 1; lag <= limit; lag++)
        {
            float difference = 0;
            for (int i = end; i > end - window; i--)
            {
                float delta = input[i] - input[i-lag];
                difference += delta * delta;
            }
            total += difference;
            float right = total > 0 ? difference * lag / total : 1;
            if (lag >= 4 && middle < 0.16f && middle < left && middle <= right)
            {
                float period = lag - 1 + 0.5f * (left - right) / (left - 2 * middle + right);
                int note = Mathf.RoundToInt(69 + 12 * Mathf.Log(rate / (period * 440), 2));
                return note >= 21 && note <= 108 ? note : -1;
            }
            left = middle;
            middle = right;
        }
        return -1;
    }
}
