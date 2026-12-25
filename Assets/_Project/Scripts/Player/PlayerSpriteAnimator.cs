using SurvivalTerminal.Combat;
using SurvivalTerminal.Inventory;
using SurvivalTerminal.Rendering;
using UnityEngine;

namespace SurvivalTerminal.Player
{
    /// <summary>
    /// Full state-driven multi-frame sprite animator for the Survivor covering
    /// Idle, Move/Sprint, Attack/Harvest, Eat/Use, Dodge, Hurt, and Faint/Respawn,
    /// with crisp camera-relative horizontal facing flip and procedural fallback.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerSpriteAnimator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerMovementController movement;
        [SerializeField] private PlayerCombatController combat;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private PlayerVitals vitals;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;
        [SerializeField] private SpriteHitFlash hitFlash;

        [Header("Multi-Frame Clips")]
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] moveFrames;
        [SerializeField] private Sprite[] attackFrames;
        [SerializeField] private Sprite[] eatFrames;
        [SerializeField] private Sprite[] dodgeFrames;
        [SerializeField] private Sprite[] hurtFrames;
        [SerializeField] private Sprite[] faintFrames;

        [Header("Playback FPS")]
        [SerializeField] private float idleFps = 6f;
        [SerializeField] private float moveFps = 10f;
        [SerializeField] private float sprintFps = 13f;
        [SerializeField] private float attackFps = 12f;
        [SerializeField] private float eatFps = 7f;
        [SerializeField] private float dodgeFps = 12f;
        [SerializeField] private float hurtFps = 10f;
        [SerializeField] private float faintFps = 5f;

        [Header("Legacy Fallback Bounce")]
        [SerializeField] private float bounceFrequency = 13f;
        [SerializeField] private float bounceHeight = 0.09f;
        [SerializeField] private float sprintBounceHeight = 0.14f;
        [SerializeField] private Color dodgeTintColor = new Color(0.25f, 0.92f, 1.0f, 1f);

        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveYHash = Animator.StringToHash("MoveY");
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsDodgingHash = Animator.StringToHash("IsDodging");

        private readonly SpriteFrameAnimator _frameAnimator = new SpriteFrameAnimator();
        private Transform _visualTransform;
        private Vector3 _baseLocalPos;
        private Vector3 _baseLocalScale = Vector3.one;
        private Color _baseSpriteColor = Color.white;
        private float _bounceTimer;

        public bool HasFrameSet => idleFrames != null && idleFrames.Length > 0;

        private void Awake()
        {
            if (movement == null) movement = GetComponentInParent<PlayerMovementController>();
            if (combat == null) combat = GetComponentInParent<PlayerCombatController>();
            if (interactor == null) interactor = GetComponentInParent<PlayerInteractor>();
            if (vitals == null) vitals = GetComponentInParent<PlayerVitals>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (hitFlash == null && spriteRenderer != null) hitFlash = spriteRenderer.GetComponent<SpriteHitFlash>();

            if (spriteRenderer != null)
            {
                _visualTransform = spriteRenderer.transform;
                _baseLocalPos = _visualTransform.localPosition;
                _baseLocalScale = _visualTransform.localScale;
                _baseSpriteColor = spriteRenderer.color;
                _frameAnimator.SetTarget(spriteRenderer);
            }
        }

        private void OnEnable()
        {
            if (movement != null) movement.OnDodgeStarted += HandleDodgeStarted;
            if (combat != null) combat.OnAttackStarted += HandleAttackStarted;
            if (interactor != null)
            {
                interactor.OnConsumableUsed += HandleConsumableUsed;
                interactor.OnHarvestSwing += HandleHarvestSwing;
            }
            if (vitals != null)
            {
                vitals.OnDamaged += HandleDamaged;
                vitals.OnFainted += HandleFainted;
                vitals.OnPlayerRespawned += HandleRespawned;
            }
        }

        private void OnDisable()
        {
            if (movement != null) movement.OnDodgeStarted -= HandleDodgeStarted;
            if (combat != null) combat.OnAttackStarted -= HandleAttackStarted;
            if (interactor != null)
            {
                interactor.OnConsumableUsed -= HandleConsumableUsed;
                interactor.OnHarvestSwing -= HandleHarvestSwing;
            }
            if (vitals != null)
            {
                vitals.OnDamaged -= HandleDamaged;
                vitals.OnFainted -= HandleFainted;
                vitals.OnPlayerRespawned -= HandleRespawned;
            }
        }

        private void Update()
        {
            if (movement == null || spriteRenderer == null)
            {
                return;
            }

            // Flip horizontally based on screen-relative move input X (with deadzone).
            if (vitals == null || !vitals.IsFainted)
            {
                float facingX = movement.MoveInput.x;
                if (Mathf.Abs(facingX) > 0.05f && !_frameAnimator.IsPlayingAction)
                {
                    spriteRenderer.flipX = facingX < 0f;
                }
            }

            bool hasController = animator != null && animator.runtimeAnimatorController != null;
            if (hasController)
            {
                animator.SetFloat(MoveXHash, movement.MoveInput.x);
                animator.SetFloat(MoveYHash, movement.MoveInput.y);
                animator.SetFloat(SpeedHash, movement.NormalizedSpeed);
                animator.SetBool(IsDodgingHash, movement.IsDodging);
                return;
            }

            if (HasFrameSet)
            {
                UpdateFrameAnimation(Time.deltaTime);
            }
            else
            {
                UpdateProceduralMotion();
            }
        }

        private void UpdateFrameAnimation(float dt)
        {
            if (_visualTransform != null)
            {
                _visualTransform.localPosition = _baseLocalPos;
                _visualTransform.localScale = _baseLocalScale;
            }
            spriteRenderer.color = Color.Lerp(spriteRenderer.color, _baseSpriteColor, dt * 16f);

            if (vitals != null && vitals.IsFainted)
            {
                _frameAnimator.PlayAction(faintFrames, faintFps, 1.5f, "faint", priority: 10, holdLastFrame: true);
                _frameAnimator.Tick(dt);
                return;
            }

            if (movement.IsMoving && moveFrames != null && moveFrames.Length > 0)
            {
                _frameAnimator.PlayLoop(moveFrames, movement.IsSprinting ? sprintFps : moveFps, movement.IsSprinting ? "sprint" : "move");
            }
            else
            {
                _frameAnimator.PlayLoop(idleFrames, idleFps, "idle");
            }

            _frameAnimator.Tick(dt);
        }

        private void UpdateProceduralMotion()
        {
            if (_visualTransform == null)
            {
                return;
            }

            if (movement.IsDodging)
            {
                _visualTransform.localPosition = _baseLocalPos + Vector3.up * 0.12f;
                _visualTransform.localScale = new Vector3(
                    _baseLocalScale.x * 1.18f,
                    _baseLocalScale.y * 0.84f,
                    _baseLocalScale.z);
                spriteRenderer.color = Color.Lerp(_baseSpriteColor, dodgeTintColor, 0.45f);
                return;
            }

            spriteRenderer.color = Color.Lerp(spriteRenderer.color, _baseSpriteColor, Time.deltaTime * 14f);

            if (movement.IsMoving)
            {
                float freq = movement.IsSprinting ? bounceFrequency * 1.25f : bounceFrequency;
                float height = movement.IsSprinting ? sprintBounceHeight : bounceHeight;
                _bounceTimer += Time.deltaTime * freq;

                float absSin = Mathf.Abs(Mathf.Sin(_bounceTimer));
                _visualTransform.localPosition = _baseLocalPos + Vector3.up * (absSin * height);

                float stretch = Mathf.Sin(_bounceTimer) * 0.04f;
                _visualTransform.localScale = new Vector3(
                    _baseLocalScale.x * (1f - stretch),
                    _baseLocalScale.y * (1f + stretch),
                    _baseLocalScale.z);
            }
            else
            {
                _bounceTimer = 0f;
                _visualTransform.localPosition = Vector3.Lerp(_visualTransform.localPosition, _baseLocalPos, Time.deltaTime * 12f);
                _visualTransform.localScale = Vector3.Lerp(_visualTransform.localScale, _baseLocalScale, Time.deltaTime * 12f);
            }
        }

        private void FaceWorldDirection(Vector3 worldDir)
        {
            if (spriteRenderer == null || worldDir.sqrMagnitude < 0.001f) return;
            Camera cam = Camera.main;
            Vector3 right = cam != null ? cam.transform.right : Vector3.right;
            right.y = 0f;
            if (right.sqrMagnitude < 0.001f) right = Vector3.right;
            float dot = Vector3.Dot(worldDir.normalized, right.normalized);
            if (Mathf.Abs(dot) > 0.08f)
            {
                spriteRenderer.flipX = dot < 0f;
            }
        }

        private void HandleDodgeStarted()
        {
            if (hitFlash != null)
            {
                hitFlash.TriggerFlash(0.16f, dodgeTintColor);
            }
            if (dodgeFrames != null && dodgeFrames.Length > 0)
            {
                _frameAnimator.PlayAction(dodgeFrames, dodgeFps, 0.28f, "dodge", priority: 6);
            }
        }

        private void HandleAttackStarted(Vector3 attackDir, WeaponDataSO weapon)
        {
            FaceWorldDirection(attackDir);
            if (attackFrames != null && attackFrames.Length > 0)
            {
                _frameAnimator.PlayAction(attackFrames, attackFps, 0.36f, "attack", priority: 5);
            }
        }

        private void HandleHarvestSwing(Vector3 targetWorldPos)
        {
            FaceWorldDirection(targetWorldPos - transform.position);
            if (attackFrames != null && attackFrames.Length > 0)
            {
                _frameAnimator.PlayAction(attackFrames, attackFps, 0.34f, "harvest", priority: 5);
            }
        }

        private void HandleConsumableUsed(ItemDataSO item)
        {
            if (eatFrames != null && eatFrames.Length > 0)
            {
                _frameAnimator.PlayAction(eatFrames, eatFps, 0.90f, "eat", priority: 3);
            }
        }

        private void HandleDamaged(float amount)
        {
            if (vitals != null && vitals.IsFainted) return;
            if (hurtFrames != null && hurtFrames.Length > 0)
            {
                _frameAnimator.PlayAction(hurtFrames, hurtFps, 0.24f, "hurt", priority: 4);
            }
        }

        private void HandleFainted()
        {
            if (faintFrames != null && faintFrames.Length > 0)
            {
                _frameAnimator.PlayAction(faintFrames, faintFps, 1.5f, "faint", priority: 10, holdLastFrame: true);
            }
        }

        private void HandleRespawned()
        {
            _frameAnimator.ClearAction();
            if (idleFrames != null && idleFrames.Length > 0)
            {
                _frameAnimator.PlayLoop(idleFrames, idleFps, "idle");
            }
        }
    }
}
