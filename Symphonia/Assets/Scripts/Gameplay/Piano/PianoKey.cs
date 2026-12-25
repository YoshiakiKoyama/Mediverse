using UnityEngine;

namespace Just5Store.Modules.PianoGame
{
    /// <summary>Highlights one sprite while either manual input or autoplay holds it.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PianoKey : MonoBehaviour
    {
        [Header("Audio")]
        [SerializeField] private AudioClip pianoSound;

        public AudioClip Sample => pianoSound;
        internal Color PressedColor { private get; set; }

        private SpriteRenderer keySprite;
        private AudioSource audioSource;
        private Color idleColor;
        private bool manualHeld;
        private bool autoHeld;

        private void Awake()
        {
            keySprite = GetComponent<SpriteRenderer>();
            idleColor = keySprite.color;
            audioSource = GetComponentInParent<AudioSource>();
        }

        public void Press() => Press(true);

        public void Press(bool playSample)
        {
            if (manualHeld) return;

            manualHeld = true;
            keySprite.color = PressedColor;
            // Autoplay already scheduled the sample for an overlapping press.
            if (playSample && !autoHeld && audioSource && pianoSound)
            {
                audioSource.PlayOneShot(pianoSound, SettingsManager.PianoVolume);
            }
        }

        public void Release()
        {
            manualHeld = false;
            UpdateColor();
        }

        public void SetAutoHeld(bool held)
        {
            autoHeld = held;
            UpdateColor();
        }

        private void UpdateColor() => keySprite.color = manualHeld || autoHeld ? PressedColor : idleColor;

#if UNITY_EDITOR
        internal void AssignSample(AudioClip clip) => pianoSound = clip;
#endif
    }
}
