using UnityEngine;

namespace SurvivalTerminal.Core
{
    /// <summary>
    /// Shared project-wide rendering, grid, and shader property constants.
    /// </summary>
    public static class GameConstants
    {
        public const float PixelsPerUnit = 64f;
        public const float GridCellSize = 2f;
        public const float GridHeightStep = 2.5f;

        // Cached shader property IDs for HD2D_LitSprite and URP Lit materials.
        public static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        public static readonly int NormalMapId = Shader.PropertyToID("_NormalMap");
        public static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");
        public static readonly int ColorId = Shader.PropertyToID("_Color");
        public static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        public static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        public static readonly int EmissionIntensityId = Shader.PropertyToID("_EmissionIntensity");
        public static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        public static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        public static readonly int AlphaCutoffId = Shader.PropertyToID("_AlphaCutoff");
    }
}
