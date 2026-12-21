using Just5Store.Modules.PianoGame;
using UnityEngine;

/// <summary>Estimates a MIDI pitch from microphone samples for experimental piano input.</summary>
public class MicToMidi : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Piano piano;

    private AudioClip microphoneClip;
    private float[] samples = new float[2048];
    private int currentMidi = -1;

    private void Start()
    {
        microphoneClip = Microphone.Start(null, true, 1, 44100);
    }

    private void Update()
    {
        int midi = DetectMidi();

        if (midi == currentMidi)
        {
            return;
        }

        if (currentMidi != -1)
        {
            piano.Release(currentMidi);
        }

        currentMidi = midi;

        if (currentMidi != -1)
        {
            Debug.Log("MIDI: " + currentMidi);
            piano.Press(currentMidi);
        }
    }

    private int DetectMidi()
    {
        if (!Microphone.IsRecording(null))
        {
            return -1;
        }

        int position = Microphone.GetPosition(null);

        if (position < samples.Length)
        {
            return -1;
        }

        microphoneClip.GetData(samples, position - samples.Length);

        float volume = 0f;

        for (int i = 0; i < samples.Length; i++)
        {
            volume += Mathf.Abs(samples[i]);
        }

        volume /= samples.Length;

        if (volume < 0.01f)
        {
            return -1;
        }

        // Find the sample offset at which the waveform most closely repeats.
        int bestOffset = 0;
        float bestCorrelation = 0f;

        for (int offset = 22; offset < 882; offset++)
        {
            float correlation = 0f;

            for (int i = 0; i < samples.Length - offset; i++)
            {
                correlation += samples[i] * samples[i + offset];
            }

            if (correlation > bestCorrelation)
            {
                bestCorrelation = correlation;
                bestOffset = offset;
            }
        }

        if (bestOffset == 0)
        {
            return -1;
        }

        float frequency = 44100f / bestOffset;

        // A4 is MIDI 69 at 440 Hz. Each doubling adds twelve semitones.
        int midi = Mathf.RoundToInt(
            69f + 12f * Mathf.Log(frequency / 440f, 2f)
        );

        Debug.Log("Hz: " + frequency + " | MIDI: " + midi);

        return midi;
    }
}
