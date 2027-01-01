using UnityEngine;

namespace Raatiya.Player
{
    /// <summary>
    /// PUBG/BGMI-style third-person character movement controller.
    /// Supports walk, run, crouch (with smooth height adjustment), jump, gravity,
    /// and smooth rotation relative to the camera yaw.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MobileInput mobileInput;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Transform visualsRoot;

        [Header("Movement Speeds (m/s)")]
        [SerializeField] private float walkSpeed = 4.2f;
        [SerializeField] private float runSpeed = 7.4f;
        [SerializeField] private float crouchSpeed = 2.4f;
        [SerializeField] private float rotationSpeed = 12f;

        [Header("Jump & Gravity")]
        [SerializeField] private float jumpHeight = 1.35f;
        [SerializeField] private float gravity = -22f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float groundedStickForce = -2f;

        [Header("Crouch Dimensions")]
        [SerializeField] private float standingHeight = 1.8f;
        [SerializeField] private float crouchingHeight = 1.15f;
        [SerializeField] private float crouchTransitionSpeed = 10f;

        private CharacterController _controller;
        private PlayerHealth _health;
        private Vector3 _horizontalVelocity;
        private float _verticalVelocity;
        private float _coyoteTimer;
        private float _currentHeight;
        private Vector3 _initialVisualScale = Vector3.one;

        public bool IsMoving => _horizontalVelocity.sqrMagnitude > 0.08f;
        public bool IsGrounded => _controller != null && _controller.isGrounded;
        public bool IsRunning => mobileInput != null && mobileInput.IsRunning && IsMoving && !IsCrouching;
        public bool IsCrouching => mobileInput != null && mobileInput.IsCrouching;

        /// <summary>World-space position used as the camera shoulder anchor.</summary>
        public float CurrentEyeHeight => _currentHeight * 0.86f;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _health = GetComponent<PlayerHealth>();
            _currentHeight = standingHeight;

            if (mobileInput == null)
            {
                mobileInput = GetComponent<MobileInput>();
            }

            if (visualsRoot != null)
            {
                _initialVisualScale = visualsRoot.localScale;
            }
        }

        private void Start()
        {
            if (cameraTransform == null && UnityEngine.Camera.main != null)
            {
                cameraTransform = UnityEngine.Camera.main.transform;
            }
        }

        private void Update()
        {
            if (_health != null && _health.IsDead)
            {
                return;
            }

            UpdateCrouchHeight();
            HandleMovement();
            HandleJumpAndGravity();
        }

        private void UpdateCrouchHeight()
        {
            float targetHeight = IsCrouching ? crouchingHeight : standingHeight;
            _currentHeight = Mathf.Lerp(_currentHeight, targetHeight, Time.deltaTime * crouchTransitionSpeed);

            _controller.height = _currentHeight;
            _controller.center = new Vector3(0f, _currentHeight * 0.5f, 0f);

            // Smoothly squash character visual height while keeping feet planted at y = 0
            if (visualsRoot != null)
            {
                float ratio = _currentHeight / standingHeight;
                visualsRoot.localScale = new Vector3(
                    _initialVisualScale.x,
                    _initialVisualScale.y * ratio,
                    _initialVisualScale.z
                );
            }
        }

        private void HandleMovement()
        {
            Vector2 input = mobileInput != null ? mobileInput.MoveInput : Vector2.zero;

            // Camera-relative horizontal forward/right vectors
            Vector3 camForward = Vector3.forward;
            Vector3 camRight = Vector3.right;
            if (cameraTransform != null)
            {
                camForward = cameraTransform.forward;
                camForward.y = 0f;
                if (camForward.sqrMagnitude > 0.0001f) camForward.Normalize();

                camRight = cameraTransform.right;
                camRight.y = 0f;
                if (camRight.sqrMagnitude > 0.0001f) camRight.Normalize();
            }

            Vector3 desiredDir = camForward * input.y + camRight * input.x;
            if (desiredDir.sqrMagnitude > 1f) desiredDir.Normalize();

            float targetSpeed = walkSpeed;
            if (IsCrouching)
            {
                targetSpeed = crouchSpeed;
            }
            else if (mobileInput != null && mobileInput.IsRunning)
            {
                targetSpeed = runSpeed;
            }

            Vector3 targetVelocity = desiredDir * targetSpeed;
            float accel = desiredDir.sqrMagnitude > 0.01f ? 14f : 12f;
            _horizontalVelocity = Vector3.Lerp(_horizontalVelocity, targetVelocity, Time.deltaTime * accel);

            // Smoothly rotate character toward movement direction
            if (desiredDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(desiredDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * rotationSpeed);
            }
        }

        private void HandleJumpAndGravity()
        {
            if (_controller.isGrounded)
            {
                _coyoteTimer = coyoteTime;
                if (_verticalVelocity < 0f)
                {
                    _verticalVelocity = groundedStickForce;
                }
            }
            else
            {
                _coyoteTimer -= Time.deltaTime;
            }

            bool jumpPressed = mobileInput != null && mobileInput.ConsumeJump();
            if (jumpPressed && _coyoteTimer > 0f)
            {
                // Stand up when jumping out of crouch
                if (IsCrouching && mobileInput != null)
                {
                    mobileInput.ToggleCrouch();
                }

                _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                _coyoteTimer = 0f;
            }

            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 motion = _horizontalVelocity;
            motion.y = _verticalVelocity;
            _controller.Move(motion * Time.deltaTime);
        }

        /// <summary>Teleports player safely to spawn point without CharacterController fight.</summary>
        public void TeleportTo(Vector3 position, Quaternion rotation)
        {
            if (_controller == null) _controller = GetComponent<CharacterController>();
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _horizontalVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            _controller.enabled = true;
        }

        public void ConfigureReferences(MobileInput inputRef, Transform camRef, Transform visualRef)
        {
            mobileInput = inputRef;
            cameraTransform = camRef;
            visualsRoot = visualRef;
            if (visualsRoot != null)
            {
                _initialVisualScale = visualsRoot.localScale;
            }
        }
    }
}
