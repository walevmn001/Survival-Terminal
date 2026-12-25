using SurvivalTerminal.Inventory;
using UnityEngine;

namespace SurvivalTerminal.Building
{
    public enum BuildPieceType
    {
        Foundation = 0,
        Wall = 1,
        Doorway = 2,
        Roof = 3,
        Ramp = 4,
        StorageBox = 5,
        RespawnPod = 6
    }

    public enum GridSlotType
    {
        Foundation = 0,
        WallNorth = 1,
        WallEast = 2,
        WallSouth = 3,
        WallWest = 4,
        Roof = 5,
        Prop = 6
    }

    /// <summary>
    /// Data-driven definition for snap-to-grid Tier 1 Scrap Wood structures.
    /// </summary>
    [CreateAssetMenu(fileName = "Build_", menuName = "Survival Terminal/Buildable")]
    public class BuildableSO : ScriptableObject
    {
        [SerializeField] private string buildId;
        [SerializeField] private string displayName;
        [SerializeField] private string shortLabel;
        [SerializeField] private BuildPieceType pieceType;
        [SerializeField] private GridSlotType baseSlotType;
        [SerializeField, Min(1f)] private float maxHP = 200f;
        [SerializeField] private RecipeIngredient[] ingredients;
        [SerializeField] private Color accentColor = new Color(0.13f, 0.90f, 1.00f, 1f);
        [SerializeField, TextArea(1, 3)] private string description;

        public string BuildId => buildId;
        public string DisplayName => displayName;
        public string ShortLabel => string.IsNullOrEmpty(shortLabel) ? displayName : shortLabel;
        public BuildPieceType PieceType => pieceType;
        public GridSlotType BaseSlotType => baseSlotType;
        public float MaxHP => Mathf.Max(1f, maxHP);
        public RecipeIngredient[] Ingredients => ingredients;
        public Color AccentColor => accentColor;
        public string Description => description;

#if UNITY_EDITOR
        public void Initialize(
            string id,
            string label,
            string compactLabel,
            BuildPieceType type,
            GridSlotType slot,
            float hp,
            RecipeIngredient[] cost,
            Color color,
            string desc)
        {
            buildId = id;
            displayName = label;
            shortLabel = compactLabel;
            pieceType = type;
            baseSlotType = slot;
            maxHP = hp;
            ingredients = cost;
            accentColor = color;
            description = desc;
        }
#endif
    }
}
