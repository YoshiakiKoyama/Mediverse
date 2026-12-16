
using System;
using System.Collections.Concurrent;
using UnityEngine;
using Just5Store.Modules.PianoGame;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Multimedia;

public class MidiKeyboardInput2 : MonoBehaviour
{
    [SerializeField] private Piano piano;

    private InputDevice midiDevice;

    // Store MIDI events until Unity's main thread processes them.
    private readonly ConcurrentQueue<(int note, bool pressed)> events = new();

    private void OnEnable()
    {
        try
        {
            if (InputDevice.GetDevicesCount() == 0)
            {
                Debug.LogWarning("No MIDI keyboard found!");
                return;
            }

            // Use the first available MIDI input device.
            midiDevice = InputDevice.GetByIndex(0);

            midiDevice.EventReceived += OnMidiEvent;
            midiDevice.StartEventsListening();

            Debug.Log("MIDI connected: " + midiDevice.Name);
        }
        catch (Exception ex)
        {
            Debug.LogError("MIDI connection failed: " + ex.Message);
            Disconnect();
        }
    }

    private void OnMidiEvent(object sender, MidiEventReceivedEventArgs e)
    {
        if (e.Event is NoteOnEvent noteOn)
        {
            int note = (int)noteOn.NoteNumber;
            bool pressed = (int)noteOn.Velocity > 0;

            events.Enqueue((note, pressed));
        }
        else if (e.Event is NoteOffEvent noteOff)
        {
            events.Enqueue(((int)noteOff.NoteNumber, false));
        }
    }

    private void Update()
    {
        while (events.TryDequeue(out var midiEvent))
        {
            if (piano == null)
                continue;

            if (midiEvent.pressed)
                piano.Press(midiEvent.note);
            else
                piano.Release(midiEvent.note);
        }
    }

    private void OnDisable()
    {
        Disconnect();

        while (events.TryDequeue(out _)) { }
    }

    private void Disconnect()
    {
        if (midiDevice == null)
            return;

        midiDevice.EventReceived -= OnMidiEvent;
        midiDevice.Dispose();
        midiDevice = null;
    }
}
