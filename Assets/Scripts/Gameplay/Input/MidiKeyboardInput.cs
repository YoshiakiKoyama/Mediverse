using UnityEngine;
using UnityEngine.InputSystem;
using Just5Store.Modules.PianoGame;
using Minis;
using System.Collections.Generic;

public class MidiKeyboardInput : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Piano piano;
    [SerializeField] private RhythmJudge rhythmJudge;

    private List<MidiDevice> devices = new List<MidiDevice>();

    private void OnEnable()
    {
        if (SongSelection.IsWatching) return;

        // Listen for connected MIDI devices
        InputSystem.onDeviceChange += OnDeviceChange;

        ConnectDevices();
    }

    private void OnDisable()
    {
        InputSystem.onDeviceChange -= OnDeviceChange;

        DisconnectDevices();
    }

    private void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        if (!(device is MidiDevice))
            return;

        DisconnectDevices();
        ConnectDevices();
    }

    private void ConnectDevices()
    {
        foreach (var device in InputSystem.devices)
        {
            if (!(device is MidiDevice midiDevice))
                continue;

            midiDevice.onWillNoteOn += OnNoteOn;
            midiDevice.onWillNoteOff += OnNoteOff;

            devices.Add(midiDevice);

            Debug.Log("MIDI connected: " + midiDevice.description.product);
        }
    }

    private void DisconnectDevices()
    {
        foreach (var device in devices)
        {
            device.onWillNoteOn -= OnNoteOn;
            device.onWillNoteOff -= OnNoteOff;
        }

        devices.Clear();
    }

    private void OnNoteOn(MidiNoteControl note, float velocity)
    {
        int midiNumber = note.noteNumber;

        if (rhythmJudge) rhythmJudge.JudgeNote(midiNumber);

        if (piano != null)
            piano.Press(midiNumber);
    }

    private void OnNoteOff(MidiNoteControl note)
    {
        int midiNumber = note.noteNumber;

        Debug.Log("MIDI Note OFF: " + midiNumber);

        if (piano != null)
            piano.Release(midiNumber);
    }
}