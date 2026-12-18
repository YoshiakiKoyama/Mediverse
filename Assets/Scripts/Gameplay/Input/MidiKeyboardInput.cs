using System;
using System.Collections.Generic;
using Just5Store.Modules.PianoGame;
using RtMidi;
using UnityEngine;

public class MidiKeyboardInput : MonoBehaviour
{
    [SerializeField] private Piano piano;
    [SerializeField] private RhythmJudge rhythmJudge;

    [SerializeField] private GameplayManager gameplay;

    private MidiIn device;
    private bool paused;
    private readonly HashSet<int> held = new();
    private readonly HashSet<int> releasedDuringPause = new();
    private readonly Queue<(int note, bool pressed)> events = new();
    public bool IsConnected => device != null;

    private void OnEnable()
    {
        if (SongSelection.IsWatching || !piano) return;

        try
        {
            device = MidiIn.Create();
            if (device.IsInvalid || !device.IsOk || device.PortCount == 0)
            {
                Disconnect();
                return;
            }

            device.MessageReceived = OnMessage;
            device.OpenPort(0);
            if (!device.IsOk) throw new InvalidOperationException(device.Error);
        }
        catch (Exception ex)
        {
            Disconnect();
            Debug.LogWarning("MIDI keyboard unavailable: " + ex.Message, this);
        }
    }

    // RtMidi callbacks can run off the Unity thread.
    private void OnMessage(double timestamp, ReadOnlySpan<byte> data)
    {
        if (data.Length < 3) return;
        int command = data[0] & 0xF0;
        if (command != 0x90 && command != 0x80) return;
        bool pressed = command == 0x90 && data[2] > 0;
        lock (events)
        {
            if (!paused) events.Enqueue((data[1], pressed));
            else if (!pressed) releasedDuringPause.Add(data[1]);
        }
    }

    // Keep the port open. Ignore paused attacks and reconcile releases on resume.
    public void SetPaused(bool value)
    {
        lock (events)
        {
            paused = value;
            if (value)
            {
                while (events.TryDequeue(out var input))
                    if (!input.pressed) releasedDuringPause.Add(input.note);
            }
            else
            {
                foreach (int note in releasedDuringPause) events.Enqueue((note, false));
                releasedDuringPause.Clear();
            }
        }
    }

    private void Update()
    {
        if (!gameplay.IsPlaying || gameplay.Mode == GameplayMode.Watch) return;

        while (true)
        {
            (int note, bool pressed) input;
            lock (events)
                if (!events.TryDequeue(out input)) return;

            if (!piano.HasMidiNote(input.note)) continue;
            if (input.pressed)
            {
                held.Add(input.note);
                piano.Press(input.note);
                rhythmJudge.JudgeNote(input.note);
            }
            else if (held.Remove(input.note)) piano.Release(input.note);
        }
    }

    private void OnDisable() => Disconnect();

    private void Disconnect()
    {
        device?.Dispose();
        device = null;
        lock (events)
        {
            events.Clear();
            releasedDuringPause.Clear();
        }
        held.Clear();
    }
}
