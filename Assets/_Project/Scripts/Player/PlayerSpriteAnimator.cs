using SurvivalTerminal.Rendering;
using UnityEngine;

namespace SurvivalTerminal.Player
{
    /// <summary>
    /// Handles sprite facing flip, optional Animator parameter sync, and procedural pixel-friendly
    /// walk bounce / dodge squash-and-stretch when no AnimatorController is assigned yet.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerSpriteAnimator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerMovementController movement;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;
        [SerializeField] private SpriteHitFlash hitFlash;

        [Header("Procedural Bounce (No Animator)")]
        [SerializeField] private float bounceFrequency = 13f;
        [SerializeField] private float bounceHeight = 0.09f;
        [SerializeField] private float sprintBounceHeight = 0.14f;
        [SerializeField] private Color dodgeTintColor = new Color(0.25f, 0.92f, 1.0f, 1f);

        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveYHash = Animator.StringToHash("MoveY");
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsDodgingHash = Animator.StringToHash("IsDodging");

        private Transform _visualTransform;
        private Vector3 _baseLocalPos;
        private Vector3 _baseLocalScale = Vector3.one;
        private Color _baseSpriteColor = Color.white;
        private float _bounceTimer;

        private void Awake()
        {
            if (movement == null) movement = GetComponentInParent<PlayerMovementController>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (hitFlash == null && spriteRenderer != null) hitFlash = spriteRenderer.GetComponent<SpriteHitFlash>();

            if (spriteRenderer != null)
            {
                _visualTransform = spriteRenderer.transform;
                _baseLocalPos = _visualTransform.localPosition;
                _baseLocalScale = _visualTransform.localScale;
                _baseSpriteColor = spriteRenderer.color;
            }
        }

        private void OnEnable()
        {
            if (movement != null)
            {
                movement.OnDodgeStarted += HandleDodgeStarted;
            }
        }

        private void OnDisable()
        {
            if (movement != null)
            {
                movement.OnDodgeStarted -= HandleDodgeStarted;
            }
        }

        private void Update()
        {
            if (movement == null || spriteRenderer == null)
            {
                return;
            }

            // Flip horizontally based on screen-relative move input X (with deadzone).
            float facingX = movement.MoveInput.x;
            if (Mathf.Abs(facingX) > 0.05f)
            {
                spriteRenderer.flipX = facingX < 0f;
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

            UpdateProceduralMotion();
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

        private void HandleDodgeStarted()
        {
            if (hitFlash != null)
            {
                hitFlash.TriggerFlash(0.16f, dodgeTintColor);
            }
        }
    }
}
