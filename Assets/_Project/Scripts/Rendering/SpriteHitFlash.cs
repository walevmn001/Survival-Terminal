using SurvivalTerminal.Core;
using UnityEngine;

namespace SurvivalTerminal.Rendering
{
    /// <summary>
    /// Triggers a crisp HDR hit-flash on HD2D_LitSprite via MaterialPropertyBlock
    /// without instantiating unique materials or clearing SpriteRenderer texture properties.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteHitFlash : MonoBehaviour
    {
        [SerializeField] private Color defaultFlashColor = Color.white;
        [SerializeField, Min(0.02f)] private float defaultDuration = 0.14f;
        [SerializeField]
        private AnimationCurve fadeCurve = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.25f, 0.85f),
            new Keyframe(1f, 0f));

        private SpriteRenderer _spriteRenderer;
        private MaterialPropertyBlock _propertyBlock;
        private Color _activeColor = Color.white;
        private float _activeDuration = 0.14f;
        private float _elapsed = -1f;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _propertyBlock = new MaterialPropertyBlock();
            ApplyFlash(0f, defaultFlashColor);
        }

        private void Update()
        {
            if (_elapsed < 0f)
            {
                return;
            }

            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _activeDuration);
            float amount = fadeCurve != null ? fadeCurve.Evaluate(t) : (1f - t);
            ApplyFlash(amount, _activeColor);

            if (t >= 1f)
            {
                _elapsed = -1f;
                ApplyFlash(0f, _activeColor);
            }
        }

        public void TriggerFlash(float duration = -1f, Color? overrideColor = null)
        {
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }
            if (_propertyBlock == null)
            {
                _propertyBlock = new MaterialPropertyBlock();
            }

            _activeDuration = duration > 0f ? duration : Mathf.Max(0.02f, defaultDuration);
            _activeColor = overrideColor ?? defaultFlashColor;
            _elapsed = 0f;
            ApplyFlash(1f, _activeColor);
        }

        [ContextMenu("Test Hit Flash")]
        private void TestHitFlash()
        {
            TriggerFlash();
        }

        private void ApplyFlash(float amount, Color color)
        {
            if (_spriteRenderer == null)
            {
                return;
            }

            _spriteRenderer.GetPropertyBlock(_propertyBlock);
            _propertyBlock.SetFloat(GameConstants.FlashAmountId, amount);
            _propertyBlock.SetColor(GameConstants.FlashColorId, color);
            _spriteRenderer.SetPropertyBlock(_propertyBlock);
        }
    }
}
