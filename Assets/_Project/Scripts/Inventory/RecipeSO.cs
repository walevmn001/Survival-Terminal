using System;
using UnityEngine;

namespace SurvivalTerminal.Inventory
{
    [Serializable]
    public struct RecipeIngredient
    {
        public ItemDataSO item;
        [Min(1)] public int amount;

        public RecipeIngredient(ItemDataSO item, int amount)
        {
            this.item = item;
            this.amount = Mathf.Max(1, amount);
        }
    }

    /// <summary>
    /// Data-driven crafting recipe linking input ingredients and required station to an output item stack.
    /// </summary>
    [CreateAssetMenu(fileName = "Recipe_", menuName = "Survival Terminal/Recipe")]
    public class RecipeSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string recipeId;
        [SerializeField] private string displayName;

        [Header("Output")]
        [SerializeField] private ItemDataSO resultItem;
        [SerializeField, Min(1)] private int resultCount = 1;

        [Header("Requirements")]
        [SerializeField] private RecipeIngredient[] ingredients;
        [SerializeField] private CraftingStationType stationType = CraftingStationType.Hand;
        [SerializeField, Min(0f)] private float craftTime;
        [SerializeField, Min(1)] private int unlockTier = 1;

        public string RecipeId => recipeId;
        public string DisplayName => string.IsNullOrEmpty(displayName) && resultItem != null ? resultItem.DisplayName : displayName;
        public ItemDataSO ResultItem => resultItem;
        public int ResultCount => Mathf.Max(1, resultCount);
        public RecipeIngredient[] Ingredients => ingredients;
        public CraftingStationType StationType => stationType;
        public float CraftTime => Mathf.Max(0f, craftTime);
        public int UnlockTier => Mathf.Max(1, unlockTier);

#if UNITY_EDITOR
        public void Initialize(
            string id,
            string label,
            ItemDataSO outputItem,
            int outputCount,
            RecipeIngredient[] recipeIngredients,
            CraftingStationType requiredStation,
            float duration = 0f,
            int tier = 1)
        {
            recipeId = id;
            displayName = label;
            resultItem = outputItem;
            resultCount = Mathf.Max(1, outputCount);
            ingredients = recipeIngredients ?? Array.Empty<RecipeIngredient>();
            stationType = requiredStation;
            craftTime = Mathf.Max(0f, duration);
            unlockTier = Mathf.Max(1, tier);
        }
#endif
    }
}
