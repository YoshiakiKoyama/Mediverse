using System.Collections.Generic;
using Just5Store.Modules.PianoGame;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>Spawns and recycles visible falling notes relative to the keyboard.</summary>
public class MidiNoteSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Piano piano;
    [SerializeField] private GameObject notePrefab;
    [SerializeField] private MidiSongReader midiReader;
    [SerializeField] private SongClock songClock;

    [Header("Note layout")]
    [Tooltip("World units per second at 1x speed. The user setting scales visuals only.")]
    [SerializeField, Min(0.01f)] private float fallSpeed = 3f;
    [Tooltip("World Y coordinate where a falling note reaches the keyboard.")]
    [SerializeField] private float hitLineY;

    private Camera gameplayCamera;
    private int nextNoteIndex;
    private ObjectPool<FallingNote> notePool;
    private readonly List<FallingNote> activeNotes = new();

    private void Start()
    {
        gameplayCamera = Camera.main;
        fallSpeed *= SettingsManager.FallSpeed;
        notePool = new ObjectPool<FallingNote>(
            () => Instantiate(notePrefab, transform).AddComponent<FallingNote>(),
            note => note.gameObject.SetActive(true),
            note => note.gameObject.SetActive(false),
            note => Destroy(note.gameObject));
    }

    private void Update()
    {
        if (!songClock.IsPlaying)
        {
            return;
        }

        double now = songClock.SongTime;
        float top = gameplayCamera.transform.position.y + gameplayCamera.orthographicSize;
        // Spawn just before a note crosses the top of the camera, even at slow speeds.
        double horizon = now + (top - hitLineY) / fallSpeed + 0.1;
        var notes = midiReader.Notes;
        while (nextNoteIndex < notes.Count && notes[nextNoteIndex].startTime <= horizon)
        {
            var data = notes[nextNoteIndex++];
            if (data.endTime <= now)
            {
                continue;
            }

            var key = piano.GetKeyByMidi(data.noteNumber);
            if (!key)
            {
                continue;
            }

            var note = notePool.Get();
            note.Initialize(data, key.transform, Piano.IsSharpByMidi(data.noteNumber));
            activeNotes.Add(note);
        }

        for (int i = activeNotes.Count - 1; i >= 0; i--)
        {
            if (activeNotes[i].Draw(now, fallSpeed, hitLineY))
            {
                continue;
            }

            notePool.Release(activeNotes[i]);
            activeNotes[i] = activeNotes[activeNotes.Count - 1];
            activeNotes.RemoveAt(activeNotes.Count - 1);
        }
    }
}
