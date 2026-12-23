using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Runner.Game
{
    /// <summary>
    /// The game's single control. Touch and mouse arrive from the HUD, keyboard and gamepad from the Input System.
    /// A press is kept until the next physics step, so a tap shorter than one step is never lost.
    /// </summary>
    public sealed class JumpInput : MonoBehaviour
    {
        private InputAction jump;
        private InputAction back;
        private bool pressed;

        public event Action ConfirmPressed;
        public event Action BackPressed;

        public bool Held { get; private set; }

        private void Awake()
        {
            jump = new InputAction("Jump", InputActionType.Button);
            jump.AddBinding("<Keyboard>/space");
            jump.AddBinding("<Keyboard>/upArrow");
            jump.AddBinding("<Gamepad>/buttonSouth");
            jump.started += _ => { ConfirmPressed?.Invoke(); Press(); };
            jump.canceled += _ => Release();

            // Android reports its Back gesture as Escape.
            back = new InputAction("Back", InputActionType.Button, "<Keyboard>/escape");
            back.performed += _ => BackPressed?.Invoke();
        }

        private void OnEnable()
        {
            jump.Enable();
            back.Enable();
        }

        private void OnDisable()
        {
            jump.Disable();
            back.Disable();
        }

        private void OnDestroy()
        {
            jump.Dispose();
            back.Dispose();
        }

        public void Press()
        {
            pressed = true;
            Held = true;
        }

        public void Release() => Held = false;

        public void Clear()
        {
            pressed = false;
            Held = false;
        }

        public bool ConsumePress()
        {
            bool value = pressed;
            pressed = false;
            return value;
        }
    }
}
