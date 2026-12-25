using SurvivalTerminal.Core;
using UnityEngine;

namespace SurvivalTerminal.Inventory
{
    public enum ItemCategory
    {
        Resource = 0,
        Food = 1,
        Consumable = 2,
        Tool = 3,
        Weapon = 4,
        Station = 5,
        Artifact = 6,
        Augment = 7
    }

    public enum CraftingStationType
    {
        Hand = 0,
        Campfire = 1,
        Workbench = 2,
        BioChemLab = 3,
        AugmentForge = 4,
        TerminalFab = 5
    }

    /// <summary>
    /// Data-driven definition for every harvestable resource, food, consumable, tool, weapon, or station kit.
    /// </summary>
    [CreateAssetMenu(fileName = "Item_", menuName = "Survival Terminal/Item Data")]
    public class ItemDataSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private string shortCode;
        [SerializeField, TextArea(2, 4)] private string description;
        [SerializeField] private Sprite icon;
        [SerializeField] private Color accentColor = new Color(0.13f, 0.90f, 1.00f, 1f);
        [SerializeField] private ItemCategory category = ItemCategory.Resource;

        [Header("Inventory")]
        [SerializeField, Min(1)] private int maxStack = 50;
        [SerializeField, Min(0f)] private float weight = 0.5f;

        [Header("Consumable Effects")]
        [SerializeField] private float hpRestore;
        [SerializeField] private float staminaRestore;
        [SerializeField] private float hungerRestore;
        [SerializeField] private float hydrationRestore;
        [SerializeField] private float radReduction;

        [Header("Tool / Weapon")]
        [SerializeField] private ToolType toolType = ToolType.Hand;
        [SerializeField, Min(0f)] private float harvestPower = 1f;
        [SerializeField, Min(0f)] private float weaponDamage;

        [Header("Placeable Station")]
        [SerializeField] private CraftingStationType stationToPlace = CraftingStationType.Hand;

        public string Id => id;
        public string DisplayName => displayName;
        public string ShortCode => shortCode;
        public string Description => description;
        public Sprite Icon => icon;
        public Color AccentColor => accentColor;
        public ItemCategory Category => category;
        public int MaxStack => Mathf.Max(1, maxStack);
        public float Weight => Mathf.Max(0f, weight);

        public float HpRestore => hpRestore;
        public float StaminaRestore => staminaRestore;
        public float HungerRestore => hungerRestore;
        public float HydrationRestore => hydrationRestore;
        public float RadReduction => radReduction;

        public ToolType ToolType => toolType;
        public float HarvestPower => harvestPower;
        public float WeaponDamage => weaponDamage;
        public CraftingStationType StationToPlace => stationToPlace;

        public bool IsConsumable =>
            category == ItemCategory.Food ||
            category == ItemCategory.Consumable ||
            !Mathf.Approximately(hpRestore, 0f) ||
            !Mathf.Approximately(staminaRestore, 0f) ||
            !Mathf.Approximately(hungerRestore, 0f) ||
            !Mathf.Approximately(hydrationRestore, 0f) ||
            !Mathf.Approximately(radReduction, 0f);

        public bool IsPlaceableStation =>
            category == ItemCategory.Station && stationToPlace != CraftingStationType.Hand;

#if UNITY_EDITOR
        public void Initialize(
            string itemId,
            string itemDisplayName,
            string itemShortCode,
            string itemDescription,
            Sprite itemIcon,
            Color itemAccentColor,
            ItemCategory itemCategory,
            int itemMaxStack,
            float itemWeight,
            float itemHpRestore = 0f,
            float itemStaminaRestore = 0f,
            float itemHungerRestore = 0f,
            float itemHydrationRestore = 0f,
            float itemRadReduction = 0f,
            ToolType itemToolType = ToolType.Hand,
            float itemHarvestPower = 1f,
            float itemWeaponDamage = 0f,
            CraftingStationType itemStationToPlace = CraftingStationType.Hand)
        {
            id = itemId;
            displayName = itemDisplayName;
            shortCode = itemShortCode;
            description = itemDescription;
            icon = itemIcon;
            accentColor = itemAccentColor;
            category = itemCategory;
            maxStack = Mathf.Max(1, itemMaxStack);
            weight = Mathf.Max(0f, itemWeight);
            hpRestore = itemHpRestore;
            staminaRestore = itemStaminaRestore;
            hungerRestore = itemHungerRestore;
            hydrationRestore = itemHydrationRestore;
            radReduction = itemRadReduction;
            toolType = itemToolType;
            harvestPower = itemHarvestPower;
            weaponDamage = itemWeaponDamage;
            stationToPlace = itemStationToPlace;
        }
#endif
    }
}
