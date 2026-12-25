using System;
using SurvivalTerminal.Rendering;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SurvivalTerminal.Player
{
    /// <summary>
    /// Camera-relative 8-directional movement controller with sprint and i-frame dodge roll.
    /// Supports both the New Input System and legacy Input Manager without requiring an .inputactions asset.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovementController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 5.5f;
        [SerializeField] private float sprintSpeed = 8.2f;
        [SerializeField] private float gravity = -20f;
        [SerializeField] private Camera movementCamera;

        [Header("Dodge Roll")]
        [SerializeField] private float dodgeSpeed = 13.5f;
        [SerializeField] private float dodgeDuration = 0.22f;
        [SerializeField] private float dodgeCooldown = 0.65f;

        [Header("M0 Testing")]
        [SerializeField] private SpriteHitFlash hitFlash;

        [Header("Survival Vitals (Optional)")]
        [SerializeField] private PlayerVitals vitals;

        private CharacterController _controller;
        private Vector2 _moveInput;
        private Vector3 _facingDirection = Vector3.right;
        private Vector3 _dodgeDirection = Vector3.right;
        private float _verticalVelocity;
        private float _dodgeTimer;
        private float _dodgeCooldownTimer;
        private bool _isDodging;
        private bool _isSprinting;
        private bool _movementLocked;
        private Vector2 _virtualMoveInput;
        private bool _virtualSprint;
        private bool _queuedDodge;
        private bool _queuedFlash;

#if ENABLE_INPUT_SYSTEM
        private InputAction _moveAction;
        private InputAction _sprintAction;
        private InputAction _dodgeAction;
        private InputAction _debugFlashAction;
#endif

        public Vector2 MoveInput => _moveInput;
        public Vector3 FacingDirection => _facingDirection;
        public bool IsMoving => _moveInput.sqrMagnitude > 0.01f;
        public bool IsSprinting => _isSprinting;
        public bool IsDodging => _isDodging;
        public bool IsInvulnerable => _isDodging;
        public bool IsMovementLocked => _movementLocked;
        public float NormalizedSpeed { get; private set; }

        public event Action OnDodgeStarted;
        public event Action OnDodgeEnded;

        public void SetMovementLocked(bool locked)
        {
            _movementLocked = locked;
            if (_controller != null)
            {
                _controller.enabled = !locked;
            }
            if (locked)
            {
                _isDodging = false;
                _verticalVelocity = 0f;
            }
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (hitFlash == null)
            {
                hitFlash = GetComponentInChildren<SpriteHitFlash>();
            }
            if (vitals == null)
            {
                vitals = GetComponent<PlayerVitals>();
            }

#if ENABLE_INPUT_SYSTEM
            SetupInputActions();
#endif
        }

        private void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            _moveAction?.Enable();
            _sprintAction?.Enable();
            _dodgeAction?.Enable();
            _debugFlashAction?.Enable();
#endif
        }

        private void OnDisable()
        {
#if ENABLE_INPUT_SYSTEM
            _moveAction?.Disable();
            _sprintAction?.Disable();
            _dodgeAction?.Disable();
            _debugFlashAction?.Disable();
#endif
        }

        private void OnDestroy()
        {
#if ENABLE_INPUT_SYSTEM
            _moveAction?.Dispose();
            _sprintAction?.Dispose();
            _dodgeAction?.Dispose();
            _debugFlashAction?.Dispose();
#endif
        }

        private void Update()
        {
            ReadInput(out _moveInput, out bool sprintHeld, out bool dodgePressed, out bool flashPressed);

            if (flashPressed && hitFlash != null)
            {
                hitFlash.TriggerFlash();
            }

            if (_movementLocked)
            {
                _isSprinting = sprintHeld && _moveInput.sqrMagnitude > 0.01f;
                NormalizedSpeed = _moveInput.magnitude;
                return;
            }

            if (_dodgeCooldownTimer > 0f)
            {
                _dodgeCooldownTimer -= Time.deltaTime;
            }

            Vector3 worldMoveDir = ComputeCameraRelativeDirection(_moveInput);
            if (worldMoveDir.sqrMagnitude > 0.001f && !_isDodging)
            {
                _facingDirection = worldMoveDir;
            }

            if (dodgePressed && !_isDodging && _dodgeCooldownTimer <= 0f)
            {
                bool canDodge = vitals == null || vitals.TryConsumeStamina(vitals.DodgeStaminaCost);
                if (canDodge)
                {
                    StartDodge(worldMoveDir.sqrMagnitude > 0.001f ? worldMoveDir : _facingDirection);
                }
            }

            Vector3 horizontalVelocity;
            if (_isDodging)
            {
                _dodgeTimer -= Time.deltaTime;
                horizontalVelocity = _dodgeDirection * dodgeSpeed;
                _isSprinting = false;
                NormalizedSpeed = 1f;

                if (_dodgeTimer <= 0f)
                {
                    _isDodging = false;
                    OnDodgeEnded?.Invoke();
                }
            }
            else
            {
                bool wantsSprint = sprintHeld && worldMoveDir.sqrMagnitude > 0.001f;
                if (wantsSprint && vitals != null)
                {
                    wantsSprint = vitals.DrainSprintStamina(Time.deltaTime);
                }
                _isSprinting = wantsSprint;
                float weightMult = vitals != null ? vitals.MoveSpeedMultiplier : 1f;
                float targetSpeed = (_isSprinting ? sprintSpeed : walkSpeed) * weightMult;
                horizontalVelocity = worldMoveDir * targetSpeed;
                NormalizedSpeed = worldMoveDir.magnitude * (_isSprinting ? 1f : 0.65f);
            }

            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }
            else
            {
                _verticalVelocity += gravity * Time.deltaTime;
            }

            Vector3 velocity = horizontalVelocity + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);
        }

        public void TeleportTo(Vector3 worldPosition)
        {
            if (_controller != null)
            {
                _controller.enabled = false;
                transform.position = worldPosition;
                _controller.enabled = true;
            }
            else
            {
                transform.position = worldPosition;
            }
            _verticalVelocity = 0f;
            _isDodging = false;
        }

        private void StartDodge(Vector3 direction)
        {
            _isDodging = true;
            _dodgeDirection = direction.normalized;
            _facingDirection = _dodgeDirection;
            _dodgeTimer = dodgeDuration;
            _dodgeCooldownTimer = dodgeCooldown;
            OnDodgeStarted?.Invoke();
        }

        private Vector3 ComputeCameraRelativeDirection(Vector2 input)
        {
            if (input.sqrMagnitude < 0.0001f)
            {
                return Vector3.zero;
            }

            Camera cam = movementCamera != null ? movementCamera : Camera.main;
            Vector3 forward = Vector3.forward;
            Vector3 right = Vector3.right;

            if (cam != null)
            {
                forward = cam.transform.forward;
                forward.y = 0f;
                forward.Normalize();

                right = cam.transform.right;
                right.y = 0f;
                right.Normalize();
            }

            Vector3 dir = forward * input.y + right * input.x;
            if (dir.sqrMagnitude > 1f)
            {
                dir.Normalize();
            }
            return dir;
        }

        public void SetVirtualMoveInput(Vector2 move)
        {
            _virtualMoveInput = move.sqrMagnitude > 1f ? move.normalized : move;
        }

        public void SetVirtualSprint(bool sprinting)
        {
            _virtualSprint = sprinting;
        }

        public void TriggerDodge()
        {
            _queuedDodge = true;
        }

        public void TriggerDebugHitFlash()
        {
            _queuedFlash = true;
        }

        private void ReadInput(out Vector2 move, out bool sprintHeld, out bool dodgePressed, out bool flashPressed)
        {
#if ENABLE_INPUT_SYSTEM
            move = _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
            sprintHeld = _sprintAction != null && _sprintAction.IsPressed();
            dodgePressed = _dodgeAction != null && _dodgeAction.WasPressedThisFrame();
            flashPressed = _debugFlashAction != null && _debugFlashAction.WasPressedThisFrame();
#else
            float x = Input.GetAxisRaw("Horizontal");
            float y = Input.GetAxisRaw("Vertical");
            move = new Vector2(x, y);
            sprintHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            dodgePressed = Input.GetKeyDown(KeyCode.Space);
            flashPressed = Input.GetKeyDown(KeyCode.H);
#endif
            if (_virtualMoveInput.sqrMagnitude > 0.0001f)
            {
                move += _virtualMoveInput;
            }
            if (move.sqrMagnitude > 1f)
            {
                move.Normalize();
            }

            sprintHeld |= _virtualSprint;
            if (_queuedDodge)
            {
                dodgePressed = true;
                _queuedDodge = false;
            }
            if (_queuedFlash)
            {
                flashPressed = true;
                _queuedFlash = false;
            }
        }

#if ENABLE_INPUT_SYSTEM
        private void SetupInputActions()
        {
            _moveAction = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");

            _sprintAction = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            _dodgeAction = new InputAction("Dodge", InputActionType.Button, "<Keyboard>/space");
            _debugFlashAction = new InputAction("DebugFlash", InputActionType.Button, "<Keyboard>/h");
        }
#endif
    }
}
