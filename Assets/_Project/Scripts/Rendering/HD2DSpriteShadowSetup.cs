using UnityEngine;
using UnityEngine.Rendering;

namespace SurvivalTerminal.Rendering
{
    /// <summary>
    /// Automatically enables Cast Shadows and Receive Shadows on SpriteRenderer,
    /// since Unity hides these properties in the default Inspector.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public class HD2DSpriteShadowSetup : MonoBehaviour
    {
        [SerializeField] private ShadowCastingMode shadowCastingMode = ShadowCastingMode.TwoSided;
        [SerializeField] private bool receiveShadows = true;

        private SpriteRenderer _spriteRenderer;

        private void Awake()
        {
            Apply();
        }

        private void OnEnable()
        {
            Apply();
        }

        private void OnValidate()
        {
            Apply();
        }

        public void Apply()
        {
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (_spriteRenderer == null)
            {
                return;
            }

            _spriteRenderer.shadowCastingMode = shadowCastingMode;
            _spriteRenderer.receiveShadows = receiveShadows;
        }
    }
}
