using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class FallingNote : MonoBehaviour
{
    private double start, end;
    private float width;

    public void Initialize(MidiSongReader.MidiNoteData note, Transform key, bool sharp)
    {
        start = note.startTime;
        end = note.endTime;
        width = key.lossyScale.x;
        transform.position = new Vector3(key.position.x, 0, 0);
        var sprite = GetComponent<SpriteRenderer>();
        sprite.color = sharp ? new Color32(151, 123, 255, 255) : new Color32(65, 203, 245, 255);
        sprite.sortingOrder = sharp ? -1 : -2;
    }

    public bool Draw(double now, float speed, float hitLine)
    {
        if (now >= end) return false;
        float bottom = Mathf.Max(0, (float)(start - now)) * speed;
        float height = (float)(end - now) * speed - bottom;
        transform.localScale = new Vector3(width, height, 1);
        transform.position = new Vector3(transform.position.x, hitLine + bottom + height / 2, 0);
        return true;
    }
}
