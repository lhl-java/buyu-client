using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BuyuClient.Platform
{
    /// <summary>
    /// Unified 5-platform input facade supporting both the modern Unity Input System
    /// (ENABLE_INPUT_SYSTEM) and the legacy InputManager backend seamlessly so gameplay
    /// code stays completely decoupled from raw Input.* calls.
    /// </summary>
    public static class BuyuInputAdapter
    {
        public static bool TryGetPrimaryPointer(out Vector2 screenPos, out bool fireHeld, out bool overUi, out bool hasTouch)
        {
#if ENABLE_INPUT_SYSTEM
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed)
            {
                screenPos = touch.primaryTouch.position.ReadValue();
                fireHeld = true;
                hasTouch = true;
                overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.primaryTouch.touchId.ReadValue());
                return true;
            }
            hasTouch = false;
            var mouse = Mouse.current;
            if (mouse != null)
            {
                screenPos = mouse.position.ReadValue();
                fireHeld = mouse.leftButton.isPressed;
                overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                return true;
            }
            screenPos = Vector2.zero;
            fireHeld = false;
            overUi = false;
            return false;
#else
            if (Input.touchCount > 0)
            {
                Touch t = Input.GetTouch(0);
                screenPos = t.position;
                fireHeld = t.phase == TouchPhase.Began || t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary;
                overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(t.fingerId);
                hasTouch = true;
                return true;
            }
            hasTouch = false;
            screenPos = Input.mousePosition;
            fireHeld = Input.GetMouseButton(0);
            overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            return true;
#endif
        }

        public static Vector2 GetMoveAxes()
        {
#if ENABLE_INPUT_SYSTEM
            Vector2 move = Vector2.zero;
            if (Gamepad.current != null)
                move += Gamepad.current.leftStick.ReadValue();
            if (Keyboard.current != null)
            {
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) move.x -= 1f;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) move.x += 1f;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) move.y -= 1f;
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) move.y += 1f;
            }
            return Vector2.ClampMagnitude(move, 1f);
#else
            return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
        }

        public static bool IsFireHeld()
        {
#if ENABLE_INPUT_SYSTEM
            bool kb = Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
            bool gp = Gamepad.current != null && (Gamepad.current.buttonSouth.isPressed || Gamepad.current.rightTrigger.ReadValue() > 0.35f);
            return kb || gp;
#else
            return Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.JoystickButton0);
#endif
        }

        public static bool WasSuperSwordPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.JoystickButton1);
#endif
        }

        public static bool WasSuperLaserPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.leftTrigger.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.E);
#endif
        }

        public static bool WasFreezePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return (Keyboard.current != null && Keyboard.current.digit1Key.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.JoystickButton2);
#endif
        }

        public static bool WasThunderPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return (Keyboard.current != null && Keyboard.current.digit2Key.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.JoystickButton3);
#endif
        }

        public static bool WasGuardPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.digit5Key.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Alpha5);
#endif
        }

        public static bool WasBetDownPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return (Keyboard.current != null && Keyboard.current.leftBracketKey.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.leftShoulder.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.LeftBracket) || Input.GetKeyDown(KeyCode.JoystickButton4);
#endif
        }

        public static bool WasBetUpPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return (Keyboard.current != null && Keyboard.current.rightBracketKey.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.rightShoulder.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.RightBracket) || Input.GetKeyDown(KeyCode.JoystickButton5);
#endif
        }

        public static bool WasCycleCannonPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.C);
#endif
        }
    }
}
