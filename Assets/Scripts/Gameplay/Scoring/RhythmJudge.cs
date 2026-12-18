using System;
using System.Collections.Generic;
using UnityEngine;
using Just5Store.Modules.PianoGame;

public class RhythmJudge : MonoBehaviour
{
    [Header("Song and player inputs")]
    [SerializeField] private MidiSongReader midiReader;
    [SerializeField] private SongClock songClock;
    [SerializeField] private PCKeyboardInput PCInput;
    [SerializeField] private MidiKeyboardInput midiInput;

    [Header("Timing windows (seconds)")]
    [SerializeField, Min(0)] private float perfectWindow = 0.05f;
    [SerializeField, Min(0)] private float greatWindow = 0.10f;
    [SerializeField, Min(0)] private float goodWindow = 0.15f;

    [Header("Judgment weights (%)")]
    [SerializeField, Range(0,100)] private int perfectWeight = 100;
    [SerializeField, Range(0,100)] private int greatWeight = 80;
    [SerializeField, Range(0,100)] private int goodWeight = 50;
    [SerializeField, Range(0,100)] private int missWeight = 0;

    [Header("Minimum accuracy (%)")]
    [SerializeField, Range(0,100)] private int rankS = 95;
    [SerializeField, Range(0,100)] private int rankA = 90;
    [SerializeField, Range(0,100)] private int rankB = 80;
    [SerializeField, Range(0,100)] private int rankC = 70;

    public int Perfect { get; private set; }
    public int Great { get; private set; }
    public int Good { get; private set; }
    public int Miss { get; private set; }

    public int CurrentCombo { get; private set; }

    public int MaxCombo { get; private set; }

    public int Total => playable?.Count ?? 0;

    // Check the actual scored pitches, including any keyboard range filtering.
    public bool IsC4Only
    {
        get
        {
            if (Total == 0) return false;
            for (int i = 0; i < Total; i++)
                if (playable[i].noteNumber != 60) return false;
            return true;
        }
    }

    public int TotalJudged => Perfect + Great + Good + Miss;

    private double WeightedTotal =>
        Perfect * (watching ? 100d : perfectWeight) + Great * greatWeight +
        Good * goodWeight + Miss * missWeight;

    public double LiveAccuracy => TotalJudged == 0 ? 0 : WeightedTotal / TotalJudged;
    public double Accuracy => Total == 0 ? 0 : WeightedTotal / Total;

    public int Score => (int)Math.Round(
        Accuracy * 10000,
        MidpointRounding.AwayFromZero
    );

    public string Rank => Accuracy >= rankS ? "S" : Accuracy >= rankA ? "A" :
        Accuracy >= rankB ? "B" : Accuracy >= rankC ? "C" : "D";

    private IReadOnlyList<MidiSongReader.MidiNoteData> playable;
    private bool watching;
    private readonly HashSet<int> hits = new();
    private int firstPending;

    private void Start()
    {
        if (!midiReader || !songClock)
        {
            Debug.LogError("RhythmJudge needs a MIDI reader and clock.", this);
            enabled = false;
            return;
        }

        watching = SongSelection.IsWatching;

        if (watching || (midiInput && midiInput.IsConnected))
        {
            playable = midiReader.Notes;
        }
        else
        {
            var keyboardNotes = new List<MidiSongReader.MidiNoteData>();

            if (PCInput && PCInput.isActiveAndEnabled)
                foreach (var note in midiReader.Notes)
                    if (PCInput.CanPlay(note.noteNumber))
                        keyboardNotes.Add(note);

            playable = keyboardNotes;
        }
    }

    private void Update()
    {
        if (songClock.IsPlaying)
            Advance(songClock.SongTime);
    }

    private void Advance(double now)
    {
        if (!watching)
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

    public void JudgeNote(int midiNote)
    {
        if (watching || !isActiveAndEnabled || !songClock.IsPlaying)
            return;

        double now = songClock.SongTime;

        ExpireNotes(now);

        int closest = -1;
        double best = double.PositiveInfinity;

        for (int i = firstPending; i < Total; i++)
        {
            var note = playable[i];

            if (note.startTime > now + goodWindow)
                break;

            if (note.noteNumber != midiNote || hits.Contains(i))
                continue;

            double difference = Math.Abs(now - note.startTime);

            if (difference >= best)
                continue;

            best = difference;
            closest = i;
        }

        if (closest < 0)
            return;

        hits.Add(closest);

        if (best <= perfectWindow)
            Perfect++;
        else if (best <= greatWindow)
            Great++;
        else
            Good++;

        AddCombo();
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
                continue;

            Miss++;
            CurrentCombo = 0;
        }
    }

    public void Finish()
    {
        Advance(double.PositiveInfinity);
    }
}
