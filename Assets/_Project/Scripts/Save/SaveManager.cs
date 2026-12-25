using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using SurvivalTerminal.Building;
using SurvivalTerminal.Dinos;
using SurvivalTerminal.Inventory;
using SurvivalTerminal.Player;
using SurvivalTerminal.Rendering;
using UnityEngine;

namespace SurvivalTerminal.Save
{
    /// <summary>
    /// JSON Save/Load manager persisting player position, vitals, inventory, placed structures,
    /// and tamed dinosaurs via PlayerPrefs on WebGL or Application.persistentDataPath elsewhere.
    /// </summary>
    [DisallowMultipleComponent]
    public class SaveManager : MonoBehaviour
    {
        private const string WebPrefsKey = "SurvivalTerminal_Save_v1";

        [SerializeField] private PlayerMovementController playerMovement;
        [SerializeField] private PlayerVitals playerVitals;
        [SerializeField] private InventorySystem inventory;
        [SerializeField] private GridManager gridManager;
        [SerializeField] private DinoSquadManager squadManager;
        [SerializeField] private DayNightCycleController dayNight;
        [SerializeField] private bool autoLoadOnStart = true;

        public event Action<string> OnSaveToast;

        private string SaveFilePath => Path.Combine(Application.persistentDataPath, "saves", "slot_0.json");

        private void Awake()
        {
#if UNITY_6000_0_OR_NEWER
            if (playerMovement == null) playerMovement = FindFirstObjectByType<PlayerMovementController>();
            if (playerVitals == null) playerVitals = FindFirstObjectByType<PlayerVitals>();
            if (inventory == null) inventory = FindFirstObjectByType<InventorySystem>();
            if (gridManager == null) gridManager = FindFirstObjectByType<GridManager>();
            if (squadManager == null) squadManager = FindFirstObjectByType<DinoSquadManager>();
            if (dayNight == null) dayNight = FindFirstObjectByType<DayNightCycleController>();
#else
            if (playerMovement == null) playerMovement = FindObjectOfType<PlayerMovementController>();
            if (playerVitals == null) playerVitals = FindObjectOfType<PlayerVitals>();
            if (inventory == null) inventory = FindObjectOfType<InventorySystem>();
            if (gridManager == null) gridManager = FindObjectOfType<GridManager>();
            if (squadManager == null) squadManager = FindObjectOfType<DinoSquadManager>();
            if (dayNight == null) dayNight = FindObjectOfType<DayNightCycleController>();
#endif
        }

        private void Start()
        {
            if (autoLoadOnStart && HasSave())
            {
                Invoke(nameof(LoadGame), 0.15f);
            }
        }

        public bool HasSave()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return PlayerPrefs.HasKey(WebPrefsKey);
#else
            return File.Exists(SaveFilePath);
#endif
        }

        public void SaveGame()
        {
            var data = new GameSaveData
            {
                saveVersion = 1,
                timestamp = DateTime.UtcNow.ToString("o")
            };

            if (dayNight != null) data.world.timeOfDay = dayNight.TimeOfDay;

            if (playerMovement != null)
            {
                Vector3 p = playerMovement.transform.position;
                data.player.position = new[] { p.x, p.y, p.z };
            }
            if (playerVitals != null)
            {
                data.player.hp = playerVitals.CurrentHP;
                data.player.stamina = playerVitals.Stamina;
                data.player.hunger = playerVitals.Hunger;
                data.player.hydration = playerVitals.Hydration;
                data.player.radiation = playerVitals.Radiation;
            }
            if (inventory != null)
            {
                data.player.selectedHotbarIndex = inventory.SelectedHotbarIndex;
                for (int i = 0; i < inventory.SlotCount; i++)
                {
                    InventorySlot slot = inventory.GetSlot(i);
                    if (!slot.IsEmpty)
                    {
                        data.player.inventory.Add(new SavedSlotEntry
                        {
                            slotIndex = i,
                            itemId = slot.item.Id,
                            count = slot.count
                        });
                    }
                }
            }

            if (gridManager != null)
            {
                List<BuildingPiece> pieces = gridManager.ExportAllPieces();
                for (int i = 0; i < pieces.Count; i++)
                {
                    BuildingPiece bp = pieces[i];
                    if (bp == null || bp.Buildable == null) continue;
                    data.structures.Add(new SavedStructureData
                    {
                        buildId = bp.Buildable.BuildId,
                        coord = new[] { bp.CellCoord.x, bp.CellCoord.y, bp.CellCoord.z },
                        slotType = (int)bp.SlotType,
                        rotationY = bp.RotationY,
                        hp = bp.CurrentHP,
                        storageItems = new List<StoredItemRecord>(bp.StoredItems)
                    });
                }
            }

            if (squadManager != null)
            {
                var tamed = squadManager.AllTamedDinos;
                for (int i = 0; i < tamed.Count; i++)
                {
                    DinoController d = tamed[i];
                    if (d == null || !d.IsAlive || d.Species == null) continue;
                    Vector3 dp = d.transform.position;
                    data.tamedDinos.Add(new SavedDinoData
                    {
                        speciesId = d.Species.SpeciesId,
                        nickname = d.DisplayName,
                        level = d.Level,
                        position = new[] { dp.x, dp.y, dp.z },
                        hp = d.CurrentHP,
                        stance = (int)d.Stance,
                        hasSaddle = d.HasSaddle,
                        hasArcCoil = d.HasArcCoil,
                        squadSlot = squadManager.GetSquadSlotOf(d)
                    });
                }
            }

            string json = JsonConvert.SerializeObject(data, Formatting.None);
            try
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                PlayerPrefs.SetString(WebPrefsKey, json);
                PlayerPrefs.Save();
#else
                string dir = Path.GetDirectoryName(SaveFilePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(SaveFilePath, json);
#endif
                OnSaveToast?.Invoke($"Đã lưu! ({data.structures.Count} công trình · {data.tamedDinos.Count} thú)");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Save failed: {ex.Message}");
                OnSaveToast?.Invoke("Lưu game thất bại!");
            }
        }

        public void LoadGame()
        {
            string json = null;
            try
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                if (!PlayerPrefs.HasKey(WebPrefsKey)) return;
                json = PlayerPrefs.GetString(WebPrefsKey);
#else
                if (!File.Exists(SaveFilePath)) return;
                json = File.ReadAllText(SaveFilePath);
#endif
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Read failed: {ex.Message}");
                return;
            }

            if (string.IsNullOrEmpty(json)) return;

            GameSaveData data;
            try
            {
                data = JsonConvert.DeserializeObject<GameSaveData>(json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Deserialize failed: {ex.Message}");
                return;
            }
            if (data == null) return;

            if (dayNight != null && data.world != null)
            {
                dayNight.SetTimeOfDay(data.world.timeOfDay);
            }

            if (playerMovement != null && data.player != null && data.player.position != null && data.player.position.Length >= 3)
            {
                if (squadManager != null && squadManager.IsPlayerMounted) squadManager.ToggleMountNearest();
                playerMovement.TeleportTo(new Vector3(data.player.position[0], data.player.position[1], data.player.position[2]));
            }

            if (inventory != null && data.player != null && data.player.inventory != null && data.player.inventory.Count > 0)
            {
                var itemLookup = new Dictionary<string, ItemDataSO>();
                ItemDataSO[] allItems = Resources.FindObjectsOfTypeAll<ItemDataSO>();
                for (int i = 0; i < allItems.Length; i++)
                {
                    if (allItems[i] != null && !string.IsNullOrEmpty(allItems[i].Id))
                        itemLookup[allItems[i].Id] = allItems[i];
                }

                for (int i = 0; i < inventory.SlotCount; i++) inventory.ClearSlot(i);
                for (int i = 0; i < data.player.inventory.Count; i++)
                {
                    SavedSlotEntry entry = data.player.inventory[i];
                    if (itemLookup.TryGetValue(entry.itemId, out ItemDataSO item))
                    {
                        inventory.AddItem(item, entry.count);
                    }
                }
                inventory.SelectHotbarSlot(data.player.selectedHotbarIndex);
            }

            if (playerVitals != null && data.player != null)
            {
                playerVitals.RestoreState(
                    data.player.hp, data.player.stamina, data.player.hunger, data.player.hydration, data.player.radiation);
            }

            if (gridManager != null && data.structures != null)
            {
                gridManager.ClearAllPieces();
                for (int i = 0; i < data.structures.Count; i++)
                {
                    SavedStructureData s = data.structures[i];
                    if (s == null || s.coord == null || s.coord.Length < 3) continue;
                    gridManager.PlacePieceFromSave(
                        s.buildId,
                        new Vector3Int(s.coord[0], s.coord[1], s.coord[2]),
                        (GridSlotType)s.slotType,
                        s.rotationY,
                        s.hp,
                        s.storageItems);
                }
            }

            if (squadManager != null && data.tamedDinos != null && data.tamedDinos.Count > 0)
            {
                squadManager.ClearAllTamedDinos();
                for (int i = 0; i < data.tamedDinos.Count; i++)
                {
                    SavedDinoData d = data.tamedDinos[i];
                    if (d == null || d.position == null || d.position.Length < 3) continue;
                    squadManager.SpawnSavedTamedDino(
                        d.speciesId, d.nickname, d.level,
                        new Vector3(d.position[0], d.position[1], d.position[2]),
                        d.hp, (DinoStance)d.stance, d.hasSaddle, d.hasArcCoil, d.squadSlot);
                }
            }

            OnSaveToast?.Invoke($"Đã tải save ({data.structures.Count} công trình · {data.tamedDinos.Count} thú)");
        }

        public void ClearSave()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            PlayerPrefs.DeleteKey(WebPrefsKey);
            PlayerPrefs.Save();
#else
            if (File.Exists(SaveFilePath)) File.Delete(SaveFilePath);
#endif
            OnSaveToast?.Invoke("Đã xóa bản lưu!");
        }
    }
}
