using UnityEngine;

namespace Just5Store.Modules.PianoGame
{
    /// <summary>Maps MIDI pitches to the keyboard's ordered sprite keys.</summary>
    public sealed class Piano : MonoBehaviour
    {
        [Header("Keyboard")]
        [SerializeField] private PianoKey[] pianoKeys;

        public const int StartMidiNote = 21;
        public const int EndMidiNote = 108;

        public bool HasMidiNote(int midiNote) =>
            midiNote >= StartMidiNote && midiNote <= EndMidiNote &&
            pianoKeys != null && midiNote - StartMidiNote < pianoKeys.Length;

        public PianoKey GetKeyByMidi(int midiNote) =>
            HasMidiNote(midiNote) ? pianoKeys[midiNote - StartMidiNote] : null;

        public void Press(int midiNote) => GetKeyByMidi(midiNote)?.Press();

        public void Release(int midiNote) => GetKeyByMidi(midiNote)?.Release();

        internal static bool IsSharpByMidi(int midiNote) => midiNote % 12 is 1 or 3 or 6 or 8 or 10;

#if UNITY_EDITOR
        /// <summary>Rebuilds the serialized mapping after editing the keyboard layout.</summary>
        [ContextMenu("Collect Piano Keys")]
        internal void CollectPianoKeys()
        {
            var keys = GetComponentsInChildren<PianoKey>(true);
            if (keys.Length != EndMidiNote - StartMidiNote + 1)
            {
                Debug.LogWarning("Expected 88 keys. Existing mapping kept.", this);
                return;
            }

            UnityEditor.Undo.RecordObject(this, "Collect Piano Keys");
            System.Array.Sort(keys, (a, b) => a.transform.localPosition.x.CompareTo(b.transform.localPosition.x));
            pianoKeys = keys;
        }
#endif
    }
}
