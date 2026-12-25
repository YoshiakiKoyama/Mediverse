using System;

/// <summary>Estimates up to four simultaneous piano pitches from a mono audio window.</summary>
public sealed class PolyphonicPitchDetector
{
    public const int Window = 3072;
    private const int Size = 8192;
    private readonly float[] real = new float[Size], imag = new float[Size];
    private readonly float[] cos = new float[Size / 2], sin = new float[Size / 2];
    private readonly float[] window = new float[Window], peaks = new float[109];
    private readonly float[] spectrum = new float[Size / 2];
    private readonly int[] reversed = new int[Size];

    public PolyphonicPitchDetector()
    {
        for (int i = 0; i < Window; i++)
            window[i] = (float)(0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (Window - 1)));
        for (int i = 0; i < Size / 2; i++)
        {
            cos[i] = (float)Math.Cos(2 * Math.PI * i / Size);
            sin[i] = (float)-Math.Sin(2 * Math.PI * i / Size);
        }
        for (int i = 1; i < Size; i++)
            reversed[i] = (reversed[i >> 1] >> 1) | ((i & 1) * (Size / 2));
    }

    // Reuse all FFT storage. Input is downsampled to half the capture rate.
    private void Transform(float[] samples)
    {
        Array.Clear(real, 0, Size);
        Array.Clear(imag, 0, Size);
        for (int i = 0; i < Window; i++) real[reversed[i]] = samples[i] * window[i];
        for (int half = 1; half < Size; half *= 2)
        {
            int step = Size / (2 * half);
            for (int start = 0; start < Size; start += 2 * half)
            {
                for (int j = 0; j < half; j++)
                {
                    int a = start + j, b = a + half, k = j * step;
                    float x = real[b] * cos[k] - imag[b] * sin[k];
                    float y = real[b] * sin[k] + imag[b] * cos[k];
                    real[b] = real[a] - x;
                    imag[b] = imag[a] - y;
                    real[a] += x;
                    imag[a] += y;
                }
            }
        }
        for (int i = 0; i < spectrum.Length; i++)
            spectrum[i] = (float)Math.Sqrt(real[i] * real[i] + imag[i] * imag[i]) * (4f / Window);
    }

    public void Detect(float[] samples, float rate, float threshold, bool[] notes)
    {
        Array.Clear(notes, 0, notes.Length);
        Array.Clear(peaks, 0, peaks.Length);
        Transform(samples);
        float strongest = 0;
        for (int i = 2; i < spectrum.Length - 1 && i * rate / Size < 4400; i++)
        {
            float l = spectrum[i - 1], p = spectrum[i], r = spectrum[i + 1];
            if (p < threshold || p <= l || p < r) continue;
            float bin = i + 0.5f * (l - r) / (l - 2 * p + r);
            double pitch = 69 + 12 * Math.Log(bin * rate / (Size * 440), 2);
            int key = (int)Math.Round(pitch);
            if (key < 21 || key > 108 || Math.Abs(pitch - key) > 0.46) continue;
            peaks[key] = Math.Max(peaks[key], p);
            strongest = Math.Max(strongest, p);
        }

        // Suppress quieter overtones of lower keys, retaining strong octave notes.
        float floor = Math.Max(threshold, strongest * 0.12f);
        for (int key = 21; key <= 108; key++)
        {
            if (peaks[key] < floor) continue;
            for (int h = 2; h <= 8; h++)
            {
                int higher = key + (int)Math.Round(12 * Math.Log(h, 2));
                if (higher > 108) break;
                if (peaks[higher] < peaks[key] * (h == 2 ? 0.75f : 0.55f))
                    peaks[higher] = 0;
            }
        }
        for (int voice = 0; voice < 4; voice++)
        {
            int best = 0;
            for (int key = 21; key <= 108; key++)
                if (peaks[key] > peaks[best]) best = key;
            if (peaks[best] < floor) break;
            notes[best] = true;
            peaks[best] = 0;
        }
    }
}
