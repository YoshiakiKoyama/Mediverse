using Just5Store.Modules.PianoGame;
using UnityEngine;

/// <summary>Tests microphone volume by holding middle C above a threshold.</summary>
public class MicTest : MonoBehaviour
{
    private const int MiddleC = 60;

    [Header("References")]
    [SerializeField] private Piano piano;

    private AudioClip microphoneClip;
    private float[] samples = new float[128];
    private bool isMakingSound;

    private void Start()
    {
        microphoneClip = Microphone.Start(null, true, 1, 44100);
    }

    private void Update()
    {
        if (!Microphone.IsRecording(null))
        {
            return;
        }

        int position = Microphone.GetPosition(null);

        if (position < samples.Length)
        {
            return;
        }

        microphoneClip.GetData(samples, position - samples.Length);

        float volume = 0f;

        for (int i = 0; i < samples.Length; i++)
        {
            volume += Mathf.Abs(samples[i]);
        }

        volume /= samples.Length;

        bool shouldHold = volume > 0.01f;
        if (shouldHold == isMakingSound)
        {
            return;
        }

        if (shouldHold)
        {
            piano.Press(MiddleC);
        }
        else
        {
            piano.Release(MiddleC);
        }

        isMakingSound = shouldHold;
    }
}
