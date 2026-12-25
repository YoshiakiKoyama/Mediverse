using UnityEngine;

/// <summary>Keeps animation and judgment synchronized with the audio clock.</summary>
[DefaultExecutionOrder(-100)]
public class SongClock : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameplayManager gameplay;

    [Header("Timing (seconds)")]
    [Tooltip("Seconds before the first beat. The song clock starts at a negative time during this countdown.")]
    [SerializeField, Min(0)] private float startDelay = 3f;

    public bool IsPlaying => gameplay.IsPlaying;
    public double StartDspTime { get; private set; }
    public double SongTime { get; private set; }

    private void Start()
    {
        StartDspTime = AudioSettings.dspTime + startDelay;
        SongTime = -startDelay;
    }

    private void Update()
    {
        if (!IsPlaying)
        {
            return;
        }

        // Sample once per frame, before notes, judgment and keyboard input.
        double target = AudioSettings.dspTime - StartDspTime;
        // Smooth audio buffer steps while following the DSP timeline after stalls.
        double predicted = SongTime + Time.unscaledDeltaTime;
        double error = target - predicted;
        SongTime = System.Math.Abs(error) > 0.05 ? target :
            System.Math.Max(SongTime, predicted + error * 0.1);
    }
}
