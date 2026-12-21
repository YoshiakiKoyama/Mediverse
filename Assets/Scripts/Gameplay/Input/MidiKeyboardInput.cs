using System;
using System.Collections.Generic;
using Just5Store.Modules.PianoGame;
using RtMidi;
using UnityEngine;

/// <summary>Queues MIDI input for main-thread playback and judgment.</summary>
public class MidiKeyboardInput : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Piano piano;
    [SerializeField] private RhythmJudge rhythmJudge;
    [SerializeField] private GameplayManager gameplay;

    public bool IsConnected => device != null;

    private MidiIn device;
    private bool isPaused;
    private readonly HashSet<int> held = new();
    private readonly HashSet<int> releasedDuringPause = new();
    private readonly Queue<(int note, bool pressed)> inputEvents = new();

    private void OnEnable()
    {
        if (SongSelection.IsWatching || !piano)
        {
            return;
        }

        try
        {
            device = MidiIn.Create();
            if (device.IsInvalid || !device.IsOk || device.PortCount == 0)
            {
                Disconnect();
                return;
            }

            int port = 0;
            if (PlayerPrefs.HasKey("MidiPort"))
            {
                string selected = PlayerPrefs.GetString("MidiPort");
                port = PortNames(device).IndexOf(selected);
                if (port < 0)
                {
                    Disconnect();
                    return;
                }
            }

            device.MessageReceived = OnMessage;
            device.OpenPort(port);
            if (!device.IsOk)
            {
                throw new InvalidOperationException(device.Error);
            }
        }
        catch (Exception ex)
        {
            Disconnect();
            Debug.LogWarning("MIDI keyboard unavailable: " + ex.Message, this);
        }
    }

    private void Update()
    {
        if (!gameplay.IsPlaying || gameplay.Mode == GameplayMode.Watch)
        {
            return;
        }

        while (true)
        {
            (int note, bool pressed) input;
            lock (inputEvents)
            {
                if (!inputEvents.TryDequeue(out input))
                {
                    return;
                }
            }

            if (!piano.HasMidiNote(input.note))
            {
                continue;
            }

            if (input.pressed)
            {
                held.Add(input.note);
                piano.Press(input.note);
                rhythmJudge.JudgeNote(input.note);
            }
            else if (held.Remove(input.note))
            {
                piano.Release(input.note);
            }
        }
    }

    private void OnDisable() => Disconnect();

    /// <summary>Returns device names in port order and distinguishes duplicate names.</summary>
    public static List<string> PortNames(MidiIn input)
    {
        int count = input.PortCount;
        var names = new List<string>(count);
        for (int i = 0; i < count; i++)
        {
            string name = input.GetPortName(i);
            string unique = name;
            for (int n = 2; names.Contains(unique); n++)
            {
                unique = $"{name} ({n})";
            }

            names.Add(unique);
        }

        return names;
    }

    /// <summary>Buffers key releases during pause so keys do not remain held after resuming.</summary>
    public void SetPaused(bool value)
    {
        lock (inputEvents)
        {
            isPaused = value;
            if (value)
            {
                while (inputEvents.TryDequeue(out var input))
                {
                    if (!input.pressed)
                    {
                        releasedDuringPause.Add(input.note);
                    }
                }
            }
            else
            {
                foreach (int note in releasedDuringPause)
                {
                    inputEvents.Enqueue((note, false));
                }

                releasedDuringPause.Clear();
            }
        }
    }

    // RtMidi callbacks can run off the Unity thread.
    private void OnMessage(double timestamp, ReadOnlySpan<byte> data)
    {
        if (data.Length < 3)
        {
            return;
        }

        int command = data[0] & 0xF0;
        if (command != 0x90 && command != 0x80)
        {
            return;
        }

        bool pressed = command == 0x90 && data[2] > 0;
        lock (inputEvents)
        {
            if (!isPaused)
            {
                inputEvents.Enqueue((data[1], pressed));
            }
            else if (!pressed)
            {
                releasedDuringPause.Add(data[1]);
            }
        }
    }

    private void Disconnect()
    {
        device?.Dispose();
        device = null;
        lock (inputEvents)
        {
            inputEvents.Clear();
            releasedDuringPause.Clear();
        }

        held.Clear();
    }
}
