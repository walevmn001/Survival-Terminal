using System;
using System.Collections.Generic;
using UnityEngine;

namespace SurvivalTerminal.Inventory
{
    /// <summary>
    /// Validates station proximity, ingredient counts, and bag space before atomically crafting recipes.
    /// </summary>
    [DisallowMultipleComponent]
    public class CraftingSystem : MonoBehaviour
    {
        [SerializeField] private InventorySystem inventory;
        [SerializeField] private List<RecipeSO> recipes = new List<RecipeSO>();

        public event Action<RecipeSO> OnItemCrafted;

        public IReadOnlyList<RecipeSO> Recipes => recipes;

        private void Awake()
        {
            if (inventory == null)
            {
                inventory = GetComponent<InventorySystem>();
            }
        }

        public bool CanCraft(RecipeSO recipe, CraftingStationType activeStation, out string reason)
        {
            reason = string.Empty;
            if (inventory == null)
            {
                reason = "Không tìm thấy túi đồ";
                return false;
            }
            if (recipe == null || recipe.ResultItem == null)
            {
                reason = "Công thức không hợp lệ";
                return false;
            }
            if (recipe.StationType != CraftingStationType.Hand && recipe.StationType != activeStation)
            {
                reason = $"Cần đứng gần {GetStationDisplayName(recipe.StationType)}";
                return false;
            }

            RecipeIngredient[] ingredients = recipe.Ingredients;
            if (ingredients != null)
            {
                for (int i = 0; i < ingredients.Length; i++)
                {
                    RecipeIngredient ing = ingredients[i];
                    if (ing.item == null || ing.amount <= 0) continue;
                    int have = inventory.GetItemCount(ing.item);
                    if (have < ing.amount)
                    {
                        reason = $"Thiếu {ing.item.DisplayName} ({have}/{ing.amount})";
                        return false;
                    }
                }
            }

            if (!CanFitOutputAfterConsuming(recipe))
            {
                reason = "Túi đồ đã đầy";
                return false;
            }

            return true;
        }

        public bool TryCraft(RecipeSO recipe, CraftingStationType activeStation, out string reason)
        {
            if (!CanCraft(recipe, activeStation, out reason))
            {
                return false;
            }

            var consumed = new List<RecipeIngredient>();
            RecipeIngredient[] ingredients = recipe.Ingredients;
            if (ingredients != null)
            {
                for (int i = 0; i < ingredients.Length; i++)
                {
                    RecipeIngredient ing = ingredients[i];
                    if (ing.item == null || ing.amount <= 0) continue;
                    if (!inventory.RemoveItem(ing.item, ing.amount))
                    {
                        Refund(consumed);
                        reason = $"Thiếu {ing.item.DisplayName}";
                        return false;
                    }
                    consumed.Add(ing);
                }
            }

            int leftover = inventory.AddItem(recipe.ResultItem, recipe.ResultCount);
            if (leftover > 0)
            {
                // Safety refund so items can never be lost if capacity changed mid-frame.
                if (leftover < recipe.ResultCount)
                {
                    inventory.RemoveItem(recipe.ResultItem, recipe.ResultCount - leftover);
                }
                Refund(consumed);
                reason = "Túi đồ đã đầy";
                return false;
            }

            reason = $"Đã chế {recipe.ResultCount}× {recipe.ResultItem.DisplayName}";
            OnItemCrafted?.Invoke(recipe);
            return true;
        }

        private bool CanFitOutputAfterConsuming(RecipeSO recipe)
        {
            if (inventory.CanAddItem(recipe.ResultItem, recipe.ResultCount))
            {
                return true;
            }

            // Simulate freeing stack slots if ingredients completely empty at least one slot.
            int simulatedEmptySlots = 0;
            int totalSlots = inventory.SlotCount;
            var remainingToConsume = new Dictionary<ItemDataSO, int>();

            if (recipe.Ingredients != null)
            {
                for (int i = 0; i < recipe.Ingredients.Length; i++)
                {
                    var ing = recipe.Ingredients[i];
                    if (ing.item == null || ing.amount <= 0) continue;
                    if (remainingToConsume.ContainsKey(ing.item))
                        remainingToConsume[ing.item] += ing.amount;
                    else
                        remainingToConsume[ing.item] = ing.amount;
                }
            }

            int roomForResult = 0;
            int maxStack = recipe.ResultItem.MaxStack;
            for (int i = totalSlots - 1; i >= 0; i--)
            {
                InventorySlot slot = inventory.GetSlot(i);
                if (slot.IsEmpty)
                {
                    simulatedEmptySlots++;
                    continue;
                }

                int remainingCount = slot.count;
                if (remainingToConsume.TryGetValue(slot.item, out int need) && need > 0)
                {
                    int take = Mathf.Min(need, remainingCount);
                    remainingCount -= take;
                    remainingToConsume[slot.item] = need - take;
                }

                if (remainingCount <= 0)
                {
                    simulatedEmptySlots++;
                }
                else if (slot.item == recipe.ResultItem && remainingCount < maxStack)
                {
                    roomForResult += (maxStack - remainingCount);
                }
            }

            roomForResult += simulatedEmptySlots * maxStack;
            return roomForResult >= recipe.ResultCount;
        }

        private void Refund(List<RecipeIngredient> consumed)
        {
            for (int i = 0; i < consumed.Count; i++)
            {
                inventory.AddItem(consumed[i].item, consumed[i].amount);
            }
        }

        public static string GetStationDisplayName(CraftingStationType station)
        {
            switch (station)
            {
                case CraftingStationType.Campfire: return "Lửa Trại";
                case CraftingStationType.Workbench: return "Bàn Chế Tạo";
                case CraftingStationType.BioChemLab: return "Phòng Bio-Chem";
                case CraftingStationType.AugmentForge: return "Lò Augment";
                case CraftingStationType.TerminalFab: return "Terminal Fab";
                default: return "Chế Tay";
            }
        }
    }
}
