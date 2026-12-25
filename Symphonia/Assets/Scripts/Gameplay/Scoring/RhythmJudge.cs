using System;
using System.Collections.Generic;
using Just5Store.Modules.PianoGame;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>Matches player input to playable notes and calculates judgment statistics.</summary>
public class RhythmJudge : MonoBehaviour
{
    [Header("Song and player inputs")]
    [SerializeField] private MidiSongReader midiReader;
    [SerializeField] private SongClock songClock;
    [FormerlySerializedAs("PCInput")]
    [SerializeField] private PCKeyboardInput pcInput;
    [SerializeField] private MidiKeyboardInput midiInput;

    [Header("Timing windows (seconds)")]
    [Tooltip("Maximum timing error in seconds for Perfect. Keep this within the Great window.")]
    [SerializeField, Min(0)] private float perfectWindow = 0.05f;
    [Tooltip("Maximum timing error in seconds for Great. Keep this within the Good window.")]
    [SerializeField, Min(0)] private float greatWindow = 0.10f;
    [Tooltip("Maximum timing error in seconds for a hit. Later notes count as misses.")]
    [SerializeField, Min(0)] private float goodWindow = 0.15f;

    [Header("Judgment weights (%)")]
    [SerializeField, Range(0, 100)] private int perfectWeight = 100;
    [SerializeField, Range(0, 100)] private int greatWeight = 80;
    [SerializeField, Range(0, 100)] private int goodWeight = 50;
    [SerializeField, Range(0, 100)] private int missWeight = 0;

    [Header("Minimum accuracy (%)")]
    [SerializeField, Range(0, 100)] private int rankS = 95;
    [SerializeField, Range(0, 100)] private int rankA = 90;
    [SerializeField, Range(0, 100)] private int rankB = 80;
    [SerializeField, Range(0, 100)] private int rankC = 70;

    public int Perfect { get; private set; }
    public int Great { get; private set; }
    public int Good { get; private set; }
    public int Miss { get; private set; }
    public int CurrentCombo { get; private set; }
    public int MaxCombo { get; private set; }
    public int Total => playable?.Count ?? 0;

    /// <summary>Checks the pitches remaining after any keyboard range filtering.</summary>
    public bool IsC4Only
    {
        get
        {
            if (Total == 0)
            {
                return false;
            }

            for (int i = 0; i < Total; i++)
            {
                if (playable[i].noteNumber != 60)
                {
                    return false;
                }
            }

            return true;
        }
    }

    public int TotalJudged => Perfect + Great + Good + Miss;

    /// <summary>Excludes future notes from the live percentage. Results use the entire chart.</summary>
    public double LiveAccuracy => TotalJudged == 0 ? 0 : WeightedTotal / TotalJudged;
    public double Accuracy => Total == 0 ? 0 : WeightedTotal / Total;
    public int Score => (int)Math.Round(Accuracy * 10000, MidpointRounding.AwayFromZero);

    public string Rank
    {
        get
        {
            if (Accuracy >= rankS)
            {
                return "S";
            }

            if (Accuracy >= rankA)
            {
                return "A";
            }

            if (Accuracy >= rankB)
            {
                return "B";
            }

            if (Accuracy >= rankC)
            {
                return "C";
            }

            return "D";
        }
    }

    private IReadOnlyList<MidiSongReader.MidiNoteData> playable;
    private bool isWatching;
    private readonly HashSet<int> hits = new();
    private int firstPending;

    private double WeightedTotal =>
        Perfect * (isWatching ? 100d : perfectWeight) + Great * greatWeight +
        Good * goodWeight + Miss * missWeight;

    private void Start()
    {
        if (!midiReader || !songClock)
        {
            Debug.LogError("RhythmJudge needs a MIDI reader and clock.", this);
            enabled = false;
            return;
        }

        isWatching = SongSelection.IsWatching;

        // PC play scores only mapped keys. MIDI, microphone and Watch use the full chart.
        if (isWatching || (midiInput && midiInput.IsConnected))
        {
            playable = midiReader.Notes;
        }
        else
        {
            var keyboardNotes = new List<MidiSongReader.MidiNoteData>();

            if (pcInput && pcInput.isActiveAndEnabled)
            {
                foreach (var note in midiReader.Notes)
                {
                    if (pcInput.CanPlay(note.noteNumber))
                    {
                        keyboardNotes.Add(note);
                    }
                }
            }

            playable = keyboardNotes;
        }
    }

    private void Update()
    {
        if (songClock.IsPlaying)
        {
            Advance(songClock.SongTime);
        }
    }

    /// <summary>Matches a press to the nearest unjudged note of the same pitch within the timing window.</summary>
    public void JudgeNote(int midiNote)
    {
        if (isWatching || !isActiveAndEnabled || !songClock.IsPlaying)
        {
            return;
        }

        double now = songClock.SongTime;

        ExpireNotes(now);

        // Examine only the timing window. Multiple notes can share the same pitch.
        int closestIndex = -1;
        double bestDifference = double.PositiveInfinity;

        for (int i = firstPending; i < Total; i++)
        {
            var note = playable[i];

            if (note.startTime > now + goodWindow)
            {
                break;
            }

            if (note.noteNumber != midiNote || hits.Contains(i))
            {
                continue;
            }

            double difference = Math.Abs(now - note.startTime);

            if (difference >= bestDifference)
            {
                continue;
            }

            bestDifference = difference;
            closestIndex = i;
        }

        if (closestIndex < 0)
        {
            return;
        }

        hits.Add(closestIndex);

        if (bestDifference <= perfectWindow)
        {
            Perfect++;
        }
        else if (bestDifference <= greatWindow)
        {
            Great++;
        }
        else
        {
            Good++;
        }

        AddCombo();
    }

    /// <summary>Resolves remaining notes as misses in Play or perfect hits in Watch.</summary>
    public void Finish()
    {
        Advance(double.PositiveInfinity);
    }

    private void Advance(double now)
    {
        if (!isWatching)
        {
            ExpireNotes(now);
            return;
        }

        while (firstPending < Total &&
               playable[firstPending].startTime <= now)
        {
            firstPending++;
            Perfect++;
            AddCombo();
        }
    }

    private void AddCombo()
    {
        CurrentCombo++;
        MaxCombo = Math.Max(MaxCombo, CurrentCombo);
    }

    private void ExpireNotes(double now)
    {
        while (firstPending < Total &&
               now > playable[firstPending].startTime + goodWindow)
        {
            if (hits.Remove(firstPending++))
            {
                continue;
            }

            Miss++;
            CurrentCombo = 0;
        }
    }
}
