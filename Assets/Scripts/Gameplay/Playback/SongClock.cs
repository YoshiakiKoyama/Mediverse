using UnityEngine;

// Start after the scene has prepared its notes and samples. Sample once per frame.
[DefaultExecutionOrder(-100)]
public class SongClock : MonoBehaviour
{
    [SerializeField, Min(0)] private float startDelay = 3f;
    public double StartDspTime { get; private set; }
    public double SongTime { get; private set; }

    private void Start()
    {
        StartDspTime = AudioSettings.dspTime + startDelay;
        SongTime = -startDelay;
    }

    private void Update()
    {
        double target = AudioSettings.dspTime - StartDspTime;
        // Smooth audio buffer steps while following the DSP timeline after stalls.
        double predicted = SongTime + Time.unscaledDeltaTime;
        double error = target - predicted;
        SongTime = System.Math.Abs(error) > 0.05 ? target :
            System.Math.Max(SongTime, predicted + error * 0.1);
    }
}
