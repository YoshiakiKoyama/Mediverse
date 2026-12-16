using UnityEngine;
using UnityEngine.SceneManagement;

public class SongEndManager : MonoBehaviour
{
    [SerializeField] private MidiSongReader midiReader;
    [SerializeField] private SongClock songClock;

    [Header("Settings")]
    [SerializeField] private float returnDelay = 2f;

    private bool songEnded = false;

    private void Update()
    {
        if (songEnded || midiReader == null || songClock == null)
            return;

        if (midiReader.Notes.Count == 0)
            return;

        // Find when the last MIDI note finishes.
        float lastNoteEndTime = 0f;

        foreach (var note in midiReader.Notes)
        {
            if (note.endTime > lastNoteEndTime)
                lastNoteEndTime = note.endTime;
        }

        // Return to song selection after the song finishes.
        if (songClock.SongTime >= lastNoteEndTime + returnDelay)
        {
            songEnded = true;
            SceneManager.LoadScene("SongSelectScene");
        }
    }
}