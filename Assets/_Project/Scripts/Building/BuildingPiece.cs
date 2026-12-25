using System;
using System.Collections.Generic;
using SurvivalTerminal.Core;
using SurvivalTerminal.Inventory;
using SurvivalTerminal.Player;
using UnityEngine;

namespace SurvivalTerminal.Building
{
    [Serializable]
    public struct StoredItemRecord
    {
        public string itemId;
        public int count;

        public StoredItemRecord(string itemId, int count)
        {
            this.itemId = itemId;
            this.count = count;
        }
    }

    /// <summary>
    /// Placed building structure supporting Doorway open/close, Respawn Pod binding,
    /// and Storage Box quick-stash/retrieve of heavy resources.
    /// </summary>
    [DisallowMultipleComponent]
    public class BuildingPiece : MonoBehaviour, IDamageable, IInteractable
    {
        public BuildableSO Buildable { get; private set; }
        public Vector3Int CellCoord { get; private set; }
        public GridSlotType SlotType { get; private set; }
        public float RotationY { get; private set; }
        public float CurrentHP { get; private set; }
        public float MaxHP => Buildable != null ? Buildable.MaxHP : 200f;
        public bool IsAlive => CurrentHP > 0f;

        private bool _isDoorOpen;
        private Transform _doorLeaf;
        private Collider _doorCollider;
        private Quaternion _doorClosedRot = Quaternion.identity;
        private readonly List<StoredItemRecord> _storedItems = new List<StoredItemRecord>();
        private static readonly string[] StashableIds = { "wood", "stone", "scrap" };

        public List<StoredItemRecord> StoredItems => _storedItems;
        public event Action<string> OnStructureToast;

        public void Initialize(
            BuildableSO data,
            Vector3Int coord,
            GridSlotType slot,
            float rotY,
            float hp,
            Transform doorLeaf = null,
            Collider doorCollider = null)
        {
            Buildable = data;
            CellCoord = coord;
            SlotType = slot;
            RotationY = rotY;
            CurrentHP = hp > 0f ? hp : MaxHP;
            _doorLeaf = doorLeaf;
            _doorCollider = doorCollider;
            if (_doorLeaf != null) _doorClosedRot = _doorLeaf.localRotation;
        }

        public void RestoreStoredItems(List<StoredItemRecord> items)
        {
            _storedItems.Clear();
            if (items != null) _storedItems.AddRange(items);
        }

        private void Update()
        {
            if (_doorLeaf != null)
            {
                Quaternion target = _isDoorOpen ? _doorClosedRot * Quaternion.Euler(0f, 92f, 0f) : _doorClosedRot;
                _doorLeaf.localRotation = Quaternion.Slerp(_doorLeaf.localRotation, target, Time.deltaTime * 10f);
            }
        }

        public void TakeDamage(DamageInfo info)
        {
            if (!IsAlive) return;
            CurrentHP = Mathf.Max(0f, CurrentHP - info.amount);
        }

        public string GetPromptText()
        {
            if (Buildable == null) return string.Empty;
            switch (Buildable.PieceType)
            {
                case BuildPieceType.Doorway: return _isDoorOpen ? "ĐÓNG CỬA" : "MỞ CỬA";
                case BuildPieceType.RespawnPod: return "ĐẶT HỒI SINH";
                case BuildPieceType.StorageBox:
                    int total = 0;
                    for (int i = 0; i < _storedItems.Count; i++) total += _storedItems[i].count;
                    return total > 0 ? $"RƯƠNG ({total} đồ)" : "CẤT GỖ/ĐÁ/SCRAP";
                default: return string.Empty;
            }
        }

        public bool CanInteract(GameObject interactor)
        {
            if (Buildable == null) return false;
            return Buildable.PieceType == BuildPieceType.Doorway ||
                   Buildable.PieceType == BuildPieceType.RespawnPod ||
                   Buildable.PieceType == BuildPieceType.StorageBox;
        }

        public void Interact(GameObject interactor)
        {
            if (Buildable == null || interactor == null) return;

            switch (Buildable.PieceType)
            {
                case BuildPieceType.Doorway:
                    _isDoorOpen = !_isDoorOpen;
                    if (_doorCollider != null) _doorCollider.enabled = !_isDoorOpen;
                    OnStructureToast?.Invoke(_isDoorOpen ? "Đã mở cửa căn cứ" : "Đã đóng cửa căn cứ");
                    break;

                case BuildPieceType.RespawnPod:
                    var vitals = interactor.GetComponent<PlayerVitals>();
                    if (vitals != null)
                    {
                        vitals.SetRespawnPosition(transform.position + Vector3.back * 1.4f + Vector3.up * 0.1f);
                        vitals.RestoreState(
                            Mathf.Min(vitals.EffectiveMaxHP, vitals.CurrentHP + 30f),
                            vitals.MaxStamina, vitals.Hunger, vitals.Hydration, Mathf.Max(0f, vitals.Radiation - 15f));
                        OnStructureToast?.Invoke("Đã đặt Respawn Pod & hồi 30 HP!");
                    }
                    break;

                case BuildPieceType.StorageBox:
                    HandleStorageInteract(interactor.GetComponent<InventorySystem>());
                    break;
            }
        }

        private void HandleStorageInteract(InventorySystem inv)
        {
            if (inv == null) return;

            // If player carries stashable resources, deposit up to 1 stack-batch; otherwise retrieve all stored.
            int deposited = 0;
            for (int s = inv.SlotCount - 1; s >= 0; s--)
            {
                InventorySlot slot = inv.GetSlot(s);
                if (slot.IsEmpty) continue;
                bool isStashable = false;
                for (int k = 0; k < StashableIds.Length; k++)
                {
                    if (slot.item.Id == StashableIds[k]) { isStashable = true; break; }
                }
                if (!isStashable) continue;

                int take = slot.count;
                if (inv.RemoveFromSlot(s, take))
                {
                    AddStoredItem(slot.item.Id, take);
                    deposited += take;
                }
            }

            if (deposited > 0)
            {
                OnStructureToast?.Invoke($"Đã cất {deposited} Gỗ/Đá/Scrap vào rương!");
                return;
            }

            if (_storedItems.Count == 0)
            {
                OnStructureToast?.Invoke("Rương trống (cất tự động Gỗ/Đá/Scrap)");
                return;
            }

            int retrieved = 0;
            for (int i = _storedItems.Count - 1; i >= 0; i--)
            {
                StoredItemRecord rec = _storedItems[i];
                ItemDataSO itemAsset = FindItemById(inv, rec.itemId);
                if (itemAsset == null) continue;
                int leftover = inv.AddItem(itemAsset, rec.count);
                int moved = rec.count - leftover;
                retrieved += moved;
                if (leftover <= 0) _storedItems.RemoveAt(i);
                else _storedItems[i] = new StoredItemRecord(rec.itemId, leftover);
            }
            OnStructureToast?.Invoke(retrieved > 0 ? $"Đã lấy {retrieved} vật phẩm từ rương!" : "Túi đồ đầy!");
        }

        private void AddStoredItem(string id, int amount)
        {
            for (int i = 0; i < _storedItems.Count; i++)
            {
                if (_storedItems[i].itemId == id)
                {
                    _storedItems[i] = new StoredItemRecord(id, _storedItems[i].count + amount);
                    return;
                }
            }
            _storedItems.Add(new StoredItemRecord(id, amount));
        }

        private static ItemDataSO FindItemById(InventorySystem inv, string id)
        {
            // Look up via CraftingSystem recipes first, then loaded Resources/assets in memory.
            var allItems = Resources.FindObjectsOfTypeAll<ItemDataSO>();
            for (int i = 0; i < allItems.Length; i++)
            {
                if (allItems[i] != null && allItems[i].Id == id) return allItems[i];
            }
            return null;
        }
    }
}
