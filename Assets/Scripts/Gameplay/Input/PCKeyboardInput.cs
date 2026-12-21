using UnityEngine;
using UnityEngine.InputSystem;

namespace Just5Store.Modules.PianoGame
{
    /// <summary>Maps physical keyboard keys to MIDI notes and forwards live presses to the judge.</summary>
    public class PCKeyboardInput : MonoBehaviour
    {
        private static readonly Key[] pianoKeys =
                {
            // Bottom row
            Key.Z, Key.X, Key.C, Key.V, Key.B,
            Key.N, Key.M, Key.Comma, Key.Period, Key.Slash,

            // Middle row
            Key.A, Key.S, Key.D, Key.F, Key.G,
            Key.H, Key.J, Key.K, Key.L,
            Key.Semicolon, Key.Quote,

            // Upper row
            Key.Q, Key.W, Key.E, Key.R, Key.T,
            Key.Y, Key.U, Key.I, Key.O, Key.P,
            Key.LeftBracket, Key.RightBracket, Key.Backslash,

            // Number row
            Key.Backquote,
            Key.Digit1, Key.Digit2, Key.Digit3,
            Key.Digit4, Key.Digit5, Key.Digit6,
            Key.Digit7, Key.Digit8, Key.Digit9,
            Key.Digit0, Key.Minus, Key.Equals,

            // Function keys
            Key.F1, Key.F2, Key.F3, Key.F4,
            Key.F5, Key.F6, Key.F7, Key.F8,
            Key.F9, Key.F10, Key.F11, Key.F12,

            // Numpad
            Key.Numpad0, Key.Numpad1, Key.Numpad2,
            Key.Numpad3, Key.Numpad4, Key.Numpad5,
            Key.Numpad6, Key.Numpad7, Key.Numpad8,
            Key.Numpad9
        };

        [Header("Piano")]
        [SerializeField] private Piano piano;

        [Header("Rhythm Game")]
        [SerializeField] private GameplayManager gameplay;
        [SerializeField] private RhythmJudge rhythmJudge;

        [Header("Keyboard Settings")]
        [Tooltip("MIDI pitch assigned to the first PC key in the mapping.")]
        [SerializeField, Range(0, 127)] private int startingNote = 50;

        private readonly bool[] held = new bool[pianoKeys.Length];

        private void Update()
        {
            if (!gameplay.IsPlaying || gameplay.Mode == GameplayMode.Watch)
            {
                return;
            }

            var keyboard = Keyboard.current;
            for (int i = 0; i < pianoKeys.Length; i++)
            {
                int note = startingNote + i;
                if (!piano.HasMidiNote(note))
                {
                    continue;
                }

                var key = keyboard?[pianoKeys[i]];
                if (key != null && key.wasPressedThisFrame)
                {
                    held[i] = true;
                    piano.Press(note);
                    rhythmJudge.JudgeNote(note);
                }

                // A release edge can occur while the pause menu is open.
                if (held[i] && (key == null || !key.isPressed))
                {
                    held[i] = false;
                    piano.Release(note);
                }
            }
        }

        /// <summary>Checks whether the configured PC keyboard mapping covers a pitch.</summary>
        public bool CanPlay(int note) => note >= startingNote && note < startingNote + pianoKeys.Length;
    }
}
