using UnityEngine;

namespace Just5Store.Modules.PianoGame
{
    public class PianoKey : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private Transform visualRoot;

        [Header("Materials")]
        [SerializeField] private Material idleMaterial;
        [SerializeField] private Material pressedMaterial;

        [Header("Animation")]
        [SerializeField] private float pressDepth = 0.005f;

        [Header("Audio")]
        [SerializeField] private AudioClip pianoSound;

        private AudioSource audioSource;
        private Color idleColor;
        public Color PressedColor { get; set; }

        public void SetupSprite(AudioClip clip, Color color)
        {
            pianoSound = clip;
            PressedColor = color;
            pressDepth = 0;
        }

        private Vector3 _defaultLocalPosition;
        private bool _pressed;
        private bool autoHeld;
        private bool manualHeld;
        private bool _initialized;

        private void Awake()
        {
            Initialize();
        }

        public void Setup(Transform root, Material idle, Material pressed)
        {
            if (visualRoot == null)
                visualRoot = root;

            if (targetRenderer == null)
                targetRenderer = GetComponent<Renderer>();

            idleMaterial = idle;
            pressedMaterial = pressed;

#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        public void Initialize()
        {
            if (_initialized)
                return;

            if (visualRoot == null)
                visualRoot = transform;

            if (targetRenderer == null)
                targetRenderer = GetComponent<Renderer>();

            // Find the shared AudioSource on the parent Piano
            audioSource = GetComponentInParent<AudioSource>();

            _defaultLocalPosition = visualRoot.localPosition;
            if (targetRenderer is SpriteRenderer sprite)
                idleColor = sprite.color;

            ApplyIdleState();

            _initialized = true;
        }

        public AudioClip Sample => pianoSound;

        // Releasing a manual key must not cut off a sustained autoplay highlight.
        public void SetAutoHeld(bool held)
        {
            autoHeld = held;
            if (held) Press(false);
            else if (!manualHeld) Release();
        }

        public void Press(bool playSound = true)
        {
            Initialize();

            if (playSound) manualHeld = true;
            if (_pressed)
                return;

            _pressed = true;

            visualRoot.localPosition =
                _defaultLocalPosition + Vector3.down * pressDepth;

            if (targetRenderer is SpriteRenderer sprite)
                sprite.color = PressedColor;
            else if (pressedMaterial != null && targetRenderer != null)
                targetRenderer.material = pressedMaterial;

            // Play the assigned piano sound
            if (playSound && audioSource != null && pianoSound != null)
                audioSource.PlayOneShot(pianoSound, SettingsManager.PianoVolume);
        }

        public void Release()
        {
            Initialize();

            manualHeld = false;
            if (autoHeld || !_pressed)
                return;

            _pressed = false;

            visualRoot.localPosition = _defaultLocalPosition;

            ApplyIdleState();
        }

        public void SetIdleMaterial(Material material)
        {
            idleMaterial = material;

            if (!_pressed)
                ApplyIdleState();
        }

        public void SetPressedMaterial(Material material)
        {
            pressedMaterial = material;
        }

        private void ApplyIdleState()
        {
            if (targetRenderer is SpriteRenderer sprite)
                sprite.color = idleColor;
            else if (idleMaterial != null && targetRenderer != null)
                targetRenderer.material = idleMaterial;
        }
    }
}
