using UnityEngine;
using Raatiya.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Raatiya.Player
{
    /// <summary>
    /// Handles both Mobile touch controls (joystick, right-side look pad, UI buttons)
    /// and Editor/PC keyboard + mouse controls for testing.
    /// Also enforces Landscape orientation and 60 FPS target for Android.
    /// </summary>
    public class MobileInput : MonoBehaviour
    {
        [Header("UI References (Auto-connected by Scene Builder)")]
        [SerializeField] private VirtualJoystick joystick;

        [Header("Look Sensitivity")]
        [SerializeField] private float touchLookSensitivity = 0.18f;
        [SerializeField] private float mouseLockSensitivity = 0.22f;

        private Vector2 _pendingLookDelta;
        private bool _jumpQueued;
        private bool _torchToggleQueued;
        private bool _ghantiTestQueued;
        private bool _respawnQueued;

        private bool _isRunToggled;
        private bool _isCrouchToggled;
        private bool _keyboardRunHeld;

        private bool _cursorLocked;

        /// <summary>Normalized movement vector (X = right/left, Y = forward/back).</summary>
        public Vector2 MoveInput { get; private set; }

        /// <summary>True when run toggle (mobile) or Shift (PC) is active.</summary>
        public bool IsRunning => _isRunToggled || _keyboardRunHeld;

        /// <summary>True when mobile Run toggle button is ON.</summary>
        public bool IsRunToggled => _isRunToggled;

        /// <summary>True when Crouch is active.</summary>
        public bool IsCrouching => _isCrouchToggled;

        private void Awake()
        {
            // Enforce Landscape orientation on Android/mobile devices
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Screen.orientation = ScreenOrientation.AutoRotation;

            // Target smooth 60 FPS on mid-range Android phones
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
        }

        private void Update()
        {
            Vector2 move = Vector2.zero;

            // 1. Mobile Virtual Joystick input
            if (joystick != null)
            {
                move += joystick.Direction;
            }

            // 2. Editor / PC testing input
            ReadKeyboardAndMouse(ref move);

            // Clamp combined magnitude so diagonal or dual inputs never exceed 1.0
            if (move.sqrMagnitude > 1f)
            {
                move.Normalize();
            }

            MoveInput = move;
        }

        private void ReadKeyboardAndMouse(ref Vector2 move)
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) move.y += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) move.y -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) move.x += 1f;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) move.x -= 1f;

                _keyboardRunHeld = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;

                if (keyboard.spaceKey.wasPressedThisFrame) _jumpQueued = true;
                if (keyboard.cKey.wasPressedThisFrame) ToggleCrouch();
                if (keyboard.fKey.wasPressedThisFrame) _torchToggleQueued = true;
                if (keyboard.gKey.wasPressedThisFrame) _ghantiTestQueued = true;
                if (keyboard.rKey.wasPressedThisFrame) _respawnQueued = true;

                // Press L in Editor/PC to lock/unlock cursor for FPS/TPS style mouse look
                if (keyboard.lKey.wasPressedThisFrame) ToggleCursorLock();
                if (keyboard.escapeKey.wasPressedThisFrame && _cursorLocked) SetCursorLock(false);
            }

            var mouse = Mouse.current;
            if (mouse != null && _cursorLocked)
            {
                _pendingLookDelta += mouse.delta.ReadValue() * mouseLockSensitivity;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            float h = 0f;
            float v = 0f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h += 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) h -= 1f;
            move.x += h;
            move.y += v;

            _keyboardRunHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

            if (Input.GetKeyDown(KeyCode.Space)) _jumpQueued = true;
            if (Input.GetKeyDown(KeyCode.C)) ToggleCrouch();
            if (Input.GetKeyDown(KeyCode.F)) _torchToggleQueued = true;
            if (Input.GetKeyDown(KeyCode.G)) _ghantiTestQueued = true;
            if (Input.GetKeyDown(KeyCode.R)) _respawnQueued = true;

            if (Input.GetKeyDown(KeyCode.L)) ToggleCursorLock();
            if (Input.GetKeyDown(KeyCode.Escape) && _cursorLocked) SetCursorLock(false);

            if (_cursorLocked)
            {
                float mx = Input.GetAxis("Mouse X") * 12f * mouseLockSensitivity;
                float my = Input.GetAxis("Mouse Y") * 12f * mouseLockSensitivity;
                _pendingLookDelta += new Vector2(mx, my);
            }
#endif
        }

        private void ToggleCursorLock()
        {
            SetCursorLock(!_cursorLocked);
        }

        private void SetCursorLock(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        /// <summary>Called by TouchLookPad when dragging on the right side of the screen.</summary>
        public void AddLookDelta(Vector2 screenPixelDelta)
        {
            _pendingLookDelta += screenPixelDelta * touchLookSensitivity;
        }

        /// <summary>Returns and clears accumulated look delta for this frame.</summary>
        public Vector2 ConsumeLookDelta()
        {
            Vector2 delta = _pendingLookDelta;
            _pendingLookDelta = Vector2.zero;
            return delta;
        }

        public bool ConsumeJump()
        {
            if (!_jumpQueued) return false;
            _jumpQueued = false;
            return true;
        }

        public bool ConsumeTorchToggle()
        {
            if (!_torchToggleQueued) return false;
            _torchToggleQueued = false;
            return true;
        }

        public bool ConsumeGhantiTest()
        {
            if (!_ghantiTestQueued) return false;
            _ghantiTestQueued = false;
            return true;
        }

        public bool ConsumeRespawn()
        {
            if (!_respawnQueued) return false;
            _respawnQueued = false;
            return true;
        }

        // --- UI Button Hooks ---

        public void OnJumpButtonPressed()
        {
            _jumpQueued = true;
        }

        public void OnRunButtonToggled()
        {
            _isRunToggled = !_isRunToggled;
            // Standing up automatically if player starts sprinting while crouched
            if (_isRunToggled && _isCrouchToggled)
            {
                _isCrouchToggled = false;
            }
        }

        public void OnCrouchButtonToggled()
        {
            ToggleCrouch();
        }

        public void OnTorchButtonPressed()
        {
            _torchToggleQueued = true;
        }

        public void ToggleCrouch()
        {
            _isCrouchToggled = !_isCrouchToggled;
            if (_isCrouchToggled)
            {
                _isRunToggled = false;
            }
        }

        public void SetJoystick(VirtualJoystick targetJoystick)
        {
            joystick = targetJoystick;
        }

        public void ResetStates()
        {
            _jumpQueued = false;
            _torchToggleQueued = false;
            _pendingLookDelta = Vector2.zero;
            _isRunToggled = false;
            _isCrouchToggled = false;
        }
    }
}
