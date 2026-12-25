using Just5Store.Modules.PianoGame;
using UnityEngine;

/// <summary>Positions one pooled note sprite using its MIDI start and end times.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public sealed class FallingNote : MonoBehaviour
{
    private double startTime;
    private double endTime;
    private float width;

    public void Initialize(MidiSongReader.MidiNoteData note, Transform key, bool isSharp)
    {
        startTime = note.startTime;
        endTime = note.endTime;
        width = key.lossyScale.x;
        transform.position = new Vector3(key.position.x, 0, 0);
        var sprite = GetComponent<SpriteRenderer>();
        sprite.color = isSharp ? Piano2D.SharpColor : new Color32(65, 203, 245, 255);
        sprite.sortingOrder = isSharp ? -1 : -2;
    }

    /// <summary>Updates the visible part of the note and returns false when it can be recycled.</summary>
    public bool Draw(double now, float speed, float hitLine)
    {
        if (now >= endTime)
        {
            return false;
        }
        // Clamp the leading edge at the hit line so held notes shrink from the top.
        float bottom = Mathf.Max(0, (float)(startTime - now)) * speed;
        float height = (float)(endTime - now) * speed - bottom;
        transform.localScale = new Vector3(width, height, 1);
        transform.position = new Vector3(transform.position.x, hitLine + bottom + height / 2, 0);
        return true;
    }
}
