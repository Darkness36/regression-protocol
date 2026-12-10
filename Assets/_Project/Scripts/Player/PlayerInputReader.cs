using UnityEngine;
using UnityEngine.InputSystem;
using RegressionProtocol.DebugTools;

namespace RegressionProtocol.Player
{
    /// <summary>
    /// Reads keyboard, mouse and gamepad directly each frame and exposes simple values.
    /// All gameplay reads input from here, so rebinding later only touches this file.
    ///
    /// Keyboard / Mouse                     Gamepad
    /// WASD          move                   Left stick
    /// Mouse         look                   Right stick
    /// Left click    light attack           X / Square
    /// Right click   heavy (hold to charge) Y / Triangle
    /// Space         dodge                  A / Cross
    /// Q (hold)      block, tap to parry    LB / L1
    /// Left Shift    sprint                 Left stick press
    /// Middle / Tab  lock on                Right stick press
    /// Scroll        switch target          D-pad left/right
    /// 1 / 2 / 3     skills                 RB / RT / LT
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private float mouseSensitivity = 0.12f;
        [SerializeField] private float stickSensitivity = 180f;
        [SerializeField] private bool invertY;

        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public bool LightPressed { get; private set; }
        public bool HeavyPressed { get; private set; }
        public bool HeavyHeld { get; private set; }
        public bool DodgePressed { get; private set; }
        public bool BlockHeld { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool LockPressed { get; private set; }
        public int SwitchTarget { get; private set; }

        private readonly bool[] skillPressed = new bool[3];

        public bool SkillPressed(int slot)
        {
            return slot >= 0 && slot < skillPressed.Length && skillPressed[slot];
        }

        private void Update()
        {
            Clear();

            if (DebugConsole.Instance != null && DebugConsole.Instance.IsOpen) return;

            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            var dt = Time.unscaledDeltaTime;

            var move = Vector2.zero;
            var look = Vector2.zero;

            if (kb != null)
            {
                if (kb.wKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed) move.x -= 1f;

                DodgePressed |= kb.spaceKey.wasPressedThisFrame;
                BlockHeld |= kb.qKey.isPressed;
                SprintHeld |= kb.leftShiftKey.isPressed;
                LockPressed |= kb.tabKey.wasPressedThisFrame;
                skillPressed[0] |= kb.digit1Key.wasPressedThisFrame;
                skillPressed[1] |= kb.digit2Key.wasPressedThisFrame;
                skillPressed[2] |= kb.digit3Key.wasPressedThisFrame;
            }

            if (mouse != null)
            {
                look += mouse.delta.ReadValue() * mouseSensitivity;
                LightPressed |= mouse.leftButton.wasPressedThisFrame;
                HeavyPressed |= mouse.rightButton.wasPressedThisFrame;
                HeavyHeld |= mouse.rightButton.isPressed;
                LockPressed |= mouse.middleButton.wasPressedThisFrame;

                var scroll = mouse.scroll.ReadValue().y;
                if (scroll > 0.1f) SwitchTarget = 1;
                else if (scroll < -0.1f) SwitchTarget = -1;
            }

            if (pad != null)
            {
                move += pad.leftStick.ReadValue();
                look += pad.rightStick.ReadValue() * stickSensitivity * dt;
                LightPressed |= pad.buttonWest.wasPressedThisFrame;
                HeavyPressed |= pad.buttonNorth.wasPressedThisFrame;
                HeavyHeld |= pad.buttonNorth.isPressed;
                DodgePressed |= pad.buttonSouth.wasPressedThisFrame;
                BlockHeld |= pad.leftShoulder.isPressed;
                SprintHeld |= pad.leftStickButton.isPressed;
                LockPressed |= pad.rightStickButton.wasPressedThisFrame;
                skillPressed[0] |= pad.rightShoulder.wasPressedThisFrame;
                skillPressed[1] |= pad.rightTrigger.wasPressedThisFrame;
                skillPressed[2] |= pad.leftTrigger.wasPressedThisFrame;

                if (pad.dpad.right.wasPressedThisFrame) SwitchTarget = 1;
                else if (pad.dpad.left.wasPressedThisFrame) SwitchTarget = -1;
            }

            if (invertY) look.y = -look.y;

            Move = Vector2.ClampMagnitude(move, 1f);
            Look = look;
        }

        private void Clear()
        {
            Move = Vector2.zero;
            Look = Vector2.zero;
            LightPressed = false;
            HeavyPressed = false;
            HeavyHeld = false;
            DodgePressed = false;
            BlockHeld = false;
            SprintHeld = false;
            LockPressed = false;
            SwitchTarget = 0;
            for (var i = 0; i < skillPressed.Length; i++) skillPressed[i] = false;
        }
    }
}
