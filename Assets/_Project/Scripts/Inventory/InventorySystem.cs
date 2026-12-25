using System;
using System.Collections.Generic;
using SurvivalTerminal.Core;
using UnityEngine;

namespace SurvivalTerminal.Inventory
{
    [Serializable]
    public struct InventorySlot
    {
        public ItemDataSO item;
        public int count;

        public bool IsEmpty => item == null || count <= 0;
    }

    [Serializable]
    public struct StartingItemEntry
    {
        public ItemDataSO item;
        [Min(1)] public int amount;
    }

    /// <summary>
    /// Atomic, dupe-safe 20-slot inventory where slots 0..5 double as the player's Hotbar.
    /// </summary>
    [DisallowMultipleComponent]
    public class InventorySystem : MonoBehaviour
    {
        public const int TotalSlots = 20;
        public const int HotbarSize = 6;

        [Header("Starter Loadout")]
        [SerializeField] private List<StartingItemEntry> startingItems = new List<StartingItemEntry>();

        [Header("Runtime Slots")]
        [SerializeField] private InventorySlot[] slots = new InventorySlot[TotalSlots];
        [SerializeField, Range(0, HotbarSize - 1)] private int selectedHotbarIndex;

        private bool _grantedStarterItems;

        public event Action OnInventoryChanged;
        public event Action<int> OnHotbarSelectionChanged;
        public event Action<ItemDataSO, int> OnItemAdded;
        public event Action<ItemDataSO, int> OnItemRemoved;

        public int SlotCount => slots != null ? slots.Length : 0;
        public int SelectedHotbarIndex => selectedHotbarIndex;

        public InventorySlot SelectedSlot => GetSlot(selectedHotbarIndex);
        public ItemDataSO EquippedItem => SelectedSlot.IsEmpty ? null : SelectedSlot.item;

        public ToolType ActiveToolType
        {
            get
            {
                ItemDataSO equipped = EquippedItem;
                if (equipped == null) return ToolType.Hand;
                if (equipped.Category == ItemCategory.Tool || equipped.Category == ItemCategory.Weapon)
                {
                    return equipped.ToolType;
                }
                return ToolType.Hand;
            }
        }

        public float ActiveHarvestPower
        {
            get
            {
                ItemDataSO equipped = EquippedItem;
                if (equipped == null) return 1f;
                if (equipped.Category == ItemCategory.Tool || equipped.Category == ItemCategory.Weapon)
                {
                    return Mathf.Max(1f, equipped.HarvestPower);
                }
                return 1f;
            }
        }

        public float TotalWeight
        {
            get
            {
                float sum = 0f;
                EnsureSlotsArray();
                for (int i = 0; i < slots.Length; i++)
                {
                    if (!slots[i].IsEmpty)
                    {
                        sum += slots[i].item.Weight * slots[i].count;
                    }
                }
                return sum;
            }
        }

        private void Awake()
        {
            EnsureSlotsArray();
            selectedHotbarIndex = Mathf.Clamp(selectedHotbarIndex, 0, HotbarSize - 1);
        }

        private void Start()
        {
            if (!_grantedStarterItems && IsCompletelyEmpty() && startingItems != null && startingItems.Count > 0)
            {
                _grantedStarterItems = true;
                for (int i = 0; i < startingItems.Count; i++)
                {
                    StartingItemEntry entry = startingItems[i];
                    if (entry.item != null && entry.amount > 0)
                    {
                        AddItem(entry.item, entry.amount);
                    }
                }
            }
            else
            {
                _grantedStarterItems = true;
            }

            OnInventoryChanged?.Invoke();
            OnHotbarSelectionChanged?.Invoke(selectedHotbarIndex);
        }

        public InventorySlot GetSlot(int index)
        {
            EnsureSlotsArray();
            if (index < 0 || index >= slots.Length)
            {
                return default;
            }
            return slots[index];
        }

        public int GetItemCount(ItemDataSO item)
        {
            if (item == null) return 0;
            EnsureSlotsArray();
            int total = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsEmpty && slots[i].item == item)
                {
                    total += slots[i].count;
                }
            }
            return total;
        }

        public bool HasItem(ItemDataSO item, int amount)
        {
            if (amount <= 0) return true;
            if (item == null) return false;
            return GetItemCount(item) >= amount;
        }

        public bool CanAddItem(ItemDataSO item, int amount)
        {
            if (item == null || amount <= 0) return false;
            EnsureSlotsArray();
            int remaining = amount;
            int maxStack = item.MaxStack;

            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsEmpty && slots[i].item == item && slots[i].count < maxStack)
                {
                    remaining -= (maxStack - slots[i].count);
                    if (remaining <= 0) return true;
                }
            }

            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].IsEmpty)
                {
                    remaining -= maxStack;
                    if (remaining <= 0) return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Adds up to <paramref name="amount"/> items (filling existing stacks first, then empty slots).
        /// Returns the leftover count that did not fit.
        /// </summary>
        public int AddItem(ItemDataSO item, int amount)
        {
            if (item == null || amount <= 0) return Mathf.Max(0, amount);
            EnsureSlotsArray();

            int remaining = amount;
            int maxStack = item.MaxStack;

            // Pass 1: stack onto matching partial slots
            for (int i = 0; i < slots.Length && remaining > 0; i++)
            {
                if (!slots[i].IsEmpty && slots[i].item == item && slots[i].count < maxStack)
                {
                    int add = Mathf.Min(remaining, maxStack - slots[i].count);
                    slots[i].count += add;
                    remaining -= add;
                }
            }

            // Pass 2: occupy empty slots
            for (int i = 0; i < slots.Length && remaining > 0; i++)
            {
                if (slots[i].IsEmpty)
                {
                    int add = Mathf.Min(remaining, maxStack);
                    slots[i].item = item;
                    slots[i].count = add;
                    remaining -= add;
                }
            }

            int added = amount - remaining;
            if (added > 0)
            {
                OnItemAdded?.Invoke(item, added);
                OnInventoryChanged?.Invoke();
            }

            return remaining;
        }

        /// <summary>
        /// Atomically removes <paramref name="amount"/> items across slots only if the full count exists.
        /// </summary>
        public bool RemoveItem(ItemDataSO item, int amount)
        {
            if (amount <= 0) return true;
            if (item == null || !HasItem(item, amount)) return false;

            EnsureSlotsArray();
            int remaining = amount;

            // Remove from back to front so hotbar stacks stay intact longer
            for (int i = slots.Length - 1; i >= 0 && remaining > 0; i--)
            {
                if (!slots[i].IsEmpty && slots[i].item == item)
                {
                    int take = Mathf.Min(remaining, slots[i].count);
                    slots[i].count -= take;
                    remaining -= take;
                    if (slots[i].count <= 0)
                    {
                        slots[i] = default;
                    }
                }
            }

            OnItemRemoved?.Invoke(item, amount);
            OnInventoryChanged?.Invoke();
            return true;
        }

        public bool RemoveFromSlot(int slotIndex, int amount)
        {
            EnsureSlotsArray();
            if (slotIndex < 0 || slotIndex >= slots.Length || amount <= 0) return false;
            if (slots[slotIndex].IsEmpty || slots[slotIndex].count < amount) return false;

            ItemDataSO removedItem = slots[slotIndex].item;
            slots[slotIndex].count -= amount;
            if (slots[slotIndex].count <= 0)
            {
                slots[slotIndex] = default;
            }

            OnItemRemoved?.Invoke(removedItem, amount);
            OnInventoryChanged?.Invoke();
            return true;
        }

        public void ClearSlot(int slotIndex)
        {
            EnsureSlotsArray();
            if (slotIndex < 0 || slotIndex >= slots.Length || slots[slotIndex].IsEmpty) return;

            ItemDataSO removedItem = slots[slotIndex].item;
            int removedCount = slots[slotIndex].count;
            slots[slotIndex] = default;

            OnItemRemoved?.Invoke(removedItem, removedCount);
            OnInventoryChanged?.Invoke();
        }

        /// <summary>
        /// Safely merges matching stackable items up to MaxStack, or swaps two slots without item loss/duplication.
        /// </summary>
        public bool SwapOrMergeSlots(int fromIndex, int toIndex)
        {
            EnsureSlotsArray();
            if (fromIndex < 0 || fromIndex >= slots.Length ||
                toIndex < 0 || toIndex >= slots.Length ||
                fromIndex == toIndex)
            {
                return false;
            }

            InventorySlot from = slots[fromIndex];
            InventorySlot to = slots[toIndex];

            if (from.IsEmpty && to.IsEmpty)
            {
                return false;
            }

            if (!from.IsEmpty && !to.IsEmpty && from.item == to.item && to.count < to.item.MaxStack)
            {
                int transferable = Mathf.Min(from.count, to.item.MaxStack - to.count);
                to.count += transferable;
                from.count -= transferable;
                slots[toIndex] = to;
                slots[fromIndex] = from.count > 0 ? from : default;
            }
            else
            {
                slots[fromIndex] = to;
                slots[toIndex] = from;
            }

            OnInventoryChanged?.Invoke();
            if (fromIndex < HotbarSize || toIndex < HotbarSize)
            {
                OnHotbarSelectionChanged?.Invoke(selectedHotbarIndex);
            }
            return true;
        }

        public void SelectHotbarSlot(int index)
        {
            int clamped = Mathf.Clamp(index, 0, HotbarSize - 1);
            if (clamped == selectedHotbarIndex)
            {
                return;
            }

            selectedHotbarIndex = clamped;
            OnHotbarSelectionChanged?.Invoke(selectedHotbarIndex);
        }

        private bool IsCompletelyEmpty()
        {
            EnsureSlotsArray();
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsEmpty) return false;
            }
            return true;
        }

        private void EnsureSlotsArray()
        {
            if (slots == null || slots.Length != TotalSlots)
            {
                var resized = new InventorySlot[TotalSlots];
                if (slots != null)
                {
                    int copyLen = Mathf.Min(slots.Length, TotalSlots);
                    Array.Copy(slots, resized, copyLen);
                }
                slots = resized;
            }
        }
    }
}
