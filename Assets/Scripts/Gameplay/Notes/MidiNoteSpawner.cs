using System.Collections.Generic;
using Just5Store.Modules.PianoGame;
using UnityEngine;
using UnityEngine.Pool;

public class MidiNoteSpawner : MonoBehaviour
{
    [SerializeField] private Piano piano;
    [SerializeField] private GameObject notePrefab;
    [SerializeField] private MidiSongReader midiReader;
    [SerializeField] private SongClock songClock;
    [SerializeField, Min(0.01f)] private float fallSpeed = 3f;
    [SerializeField] private float hitLineY;

    private Camera view;
    private int next;
    private ObjectPool<FallingNote> pool;
    private readonly List<FallingNote> active = new();

    private void Start()
    {
        view = Camera.main;
        pool = new ObjectPool<FallingNote>(
            () => Instantiate(notePrefab, transform).AddComponent<FallingNote>(),
            note => note.gameObject.SetActive(true),
            note => note.gameObject.SetActive(false),
            note => Destroy(note.gameObject));
    }

    private void Update()
    {
        if (!songClock.IsPlaying) return;
        double now = songClock.SongTime;
        float top = view.transform.position.y + view.orthographicSize;
        double horizon = now + (top - hitLineY) / fallSpeed + 0.1;
        var notes = midiReader.Notes;
        while (next < notes.Count && notes[next].startTime <= horizon)
        {
            var data = notes[next++];
            if (data.endTime <= now) continue;
            var key = piano.GetKeyByMidi(data.noteNumber);
            if (!key) continue;
            var note = pool.Get();
            note.Initialize(data, key.transform, Piano.IsSharpByMidi(data.noteNumber));
            active.Add(note);
        }

        for (int i = active.Count - 1; i >= 0; i--)
        {
            if (active[i].Draw(now, fallSpeed, hitLineY)) continue;
            pool.Release(active[i]);
            active[i] = active[active.Count - 1];
            active.RemoveAt(active.Count - 1);
        }
    }
}
