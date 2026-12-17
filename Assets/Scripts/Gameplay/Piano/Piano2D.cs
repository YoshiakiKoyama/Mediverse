using UnityEngine;

namespace Just5Store.Modules.PianoGame
{
    public sealed class Piano2D : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer hitLine;
        [SerializeField] private AudioClip[] samples;
        [SerializeField] private Color pressedColor = new Color(0.2f, 0.85f, 1f);

        private const float Width = 52f;

        private void Start()
        {
            if (!SettingsManager.ShowLabels) return;
            string[] names = { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };
            var piano = GetComponent<Piano>();
            for (int midi = piano.StartMidiNote; midi <= piano.EndMidiNote; midi++)
            {
                var key = piano.GetKeyByMidi(midi);
                bool sharp = Piano.IsSharpByMidi(midi);
                var label = new GameObject("Label " + midi).AddComponent<TMPro.TextMeshPro>();
                label.transform.SetParent(transform, false);
                label.transform.position = key.transform.position + Vector3.down * (key.transform.lossyScale.y / 2 - 0.42f);
                label.rectTransform.sizeDelta = Vector2.one;
                label.alignment = TMPro.TextAlignmentOptions.Center;
                label.fontSize = sharp ? 3 : 4;
                label.color = sharp ? Color.white : Color.black;
                label.sortingOrder = 4;
                label.text = names[midi % 12];
            }
        }

        public Color PressedColor => pressedColor;

#if UNITY_EDITOR
        [ContextMenu("Generate Keys")]
        private void GenerateKeys()
        {
            if (Application.isPlaying || GetComponentInChildren<PianoKey>(true) != null)
                return;

            var piano = GetComponent<Piano>();
            UnityEditor.Undo.RecordObject(piano, "Generate Keys");
            int white = 0;
            for (int i = 0; i < 88; i++)
            {
                int midi = 21 + i;
                bool sharp = Piano.IsSharpByMidi(midi);
                float x = white - Width / 2 + (sharp ? 0 : 0.5f);
                float height = sharp ? 3.1f : 5f;
                if (!sharp) white++;

                var key = new GameObject($"Key {midi}");
                key.transform.SetParent(transform, false);
                key.transform.localPosition = new Vector3(x, -height / 2, 0);
                key.transform.localScale = new Vector3(sharp ? 0.61f : 0.96f, height, 1);
                var sprite = key.AddComponent<SpriteRenderer>();
                sprite.sprite = hitLine.sprite;
                sprite.sharedMaterial = hitLine.sharedMaterial;
                sprite.sortingOrder = sharp ? 2 : 1;
                sprite.color = sharp ? new Color32(23, 29, 43, 255) : new Color32(244, 247, 252, 255);
                key.AddComponent<PianoKey>().SetupSprite(samples[i], pressedColor);
                UnityEditor.Undo.RegisterCreatedObjectUndo(key, "Generate Keys");
            }
            piano.CollectPianoKeys();
        }
#endif
    }
}
