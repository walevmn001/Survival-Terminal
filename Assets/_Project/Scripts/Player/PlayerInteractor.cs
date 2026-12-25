using System;
using SurvivalTerminal.Building;
using SurvivalTerminal.Core;
using SurvivalTerminal.Dinos;
using SurvivalTerminal.Inventory;
using SurvivalTerminal.Rendering;
using SurvivalTerminal.World;
using UnityEngine;

namespace SurvivalTerminal.Player
{
    /// <summary>
    /// Detects nearby pickups, unconscious dinos (for taming feed), building pieces
    /// (doors, storage, respawn pods), resource nodes, crafting stations, and radiation pockets.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private InventorySystem inventory;
        [SerializeField] private PlayerVitals vitals;
        [SerializeField] private PlayerMovementController movement;
        [SerializeField] private StationPlacer stationPlacer;
        [SerializeField] private DinoSquadManager squadManager;
        [SerializeField] private BuildPreviewController buildPreview;
        [SerializeField] private HD2DCameraRig cameraRig;
        [SerializeField] private SpriteHitFlash playerFlash;

        [Header("Detection")]
        [SerializeField, Min(1f)] private float interactRadius = 3.1f;
        [SerializeField, Min(0.1f)] private float harvestCooldown = 0.42f;

        private readonly Collider[] _overlapBuffer = new Collider[36];
        private float _harvestTimer;

        public ResourceNode NearestNode { get; private set; }
        public CraftingStation NearestStation { get; private set; }
        public WorldItemPickup NearestPickup { get; private set; }
        public DinoController NearestTamingDino { get; private set; }
        public BuildingPiece NearestBuilding { get; private set; }
        public CraftingStationType ActiveStationType { get; private set; } = CraftingStationType.Hand;
        public bool IsNearCampfire { get; private set; }
        public float ExternalRadiationRate { get; private set; }

        public bool HasContextTarget =>
            (buildPreview != null && buildPreview.IsBuildMode) ||
            NearestPickup != null ||
            NearestTamingDino != null ||
            NearestBuilding != null ||
            NearestNode != null ||
            NearestStation != null;

        public string PrimaryActionLabel
        {
            get
            {
                if (buildPreview != null && buildPreview.IsBuildMode) return "ĐẶT";
                if (NearestPickup != null) return "NHẶT";
                if (NearestTamingDino != null) return "TAME";
                if (NearestBuilding != null) return "DÙNG";
                if (NearestNode != null) return NearestNode.ActionVerb;
                if (NearestStation != null) return "CHẾ";

                ItemDataSO equipped = inventory != null ? inventory.EquippedItem : null;
                if (equipped != null && equipped.IsConsumable) return "DÙNG";
                if (equipped != null && equipped.IsPlaceableStation) return "ĐẶT";
                if (equipped != null && equipped.Category == ItemCategory.Augment) return "LẮP";
                return "ACT";
            }
        }

        public string ContextPromptText
        {
            get
            {
                if (buildPreview != null && buildPreview.IsBuildMode)
                {
                    if (buildPreview.SelectedBuildable == null) return string.Empty;
                    return buildPreview.CanPlaceCurrent
                        ? $"ĐẶT {buildPreview.SelectedBuildable.DisplayName}"
                        : buildPreview.LastInvalidReason;
                }
                if (NearestPickup != null) return NearestPickup.GetPromptText();
                if (NearestTamingDino != null) return NearestTamingDino.GetPromptText();
                if (NearestBuilding != null) return NearestBuilding.GetPromptText();
                if (NearestNode != null) return NearestNode.GetPromptText();
                if (NearestStation != null) return NearestStation.GetPromptText();

                ItemDataSO equipped = inventory != null ? inventory.EquippedItem : null;
                if (equipped != null && equipped.IsConsumable) return $"DÙNG {equipped.DisplayName}";
                if (equipped != null && equipped.IsPlaceableStation) return $"ĐẶT {equipped.DisplayName}";
                if (equipped != null && equipped.Category == ItemCategory.Augment) return $"LẮP {equipped.DisplayName}";
                return string.Empty;
            }
        }

        public event Action<CraftingStationType> OnOpenCraftingRequested;
        public event Action OnToggleInventoryRequested;
        public event Action<ItemDataSO> OnConsumableUsed;
        public event Action<Vector3> OnHarvestSwing;
        public event Action<string> OnFeedbackMessage;

        private void Awake()
        {
            if (inventory == null) inventory = GetComponent<InventorySystem>();
            if (vitals == null) vitals = GetComponent<PlayerVitals>();
            if (movement == null) movement = GetComponent<PlayerMovementController>();
            if (stationPlacer == null) stationPlacer = GetComponent<StationPlacer>();
            if (squadManager == null) squadManager = GetComponent<DinoSquadManager>();
            if (buildPreview == null) buildPreview = GetComponent<BuildPreviewController>();
            if (playerFlash == null) playerFlash = GetComponentInChildren<SpriteHitFlash>();
            if (cameraRig == null)
            {
#if UNITY_6000_0_OR_NEWER
                cameraRig = FindFirstObjectByType<HD2DCameraRig>();
#else
                cameraRig = FindObjectOfType<HD2DCameraRig>();
#endif
            }
        }

        private void Update()
        {
            if (_harvestTimer > 0f) _harvestTimer -= Time.deltaTime;

            ScanNearbyInteractables();
            HandleKeyboardShortcuts();
        }

        private void ScanNearbyInteractables()
        {
            Vector3 center = transform.position + Vector3.up * 0.6f;
            int count = Physics.OverlapSphereNonAlloc(center, interactRadius, _overlapBuffer);

            float bestNodeDistSq = float.MaxValue;
            float bestPickupDistSq = float.MaxValue;
            float bestTameDistSq = float.MaxValue;
            float bestBuildDistSq = float.MaxValue;
            ResourceNode bestNode = null;
            WorldItemPickup bestPickup = null;
            DinoController bestTame = null;
            BuildingPiece bestBuild = null;

            for (int i = 0; i < count; i++)
            {
                Collider col = _overlapBuffer[i];
                if (col == null || col.transform.root == transform.root) continue;

                float distSq = (col.transform.position - transform.position).sqrMagnitude;

                var pickup = col.GetComponent<WorldItemPickup>();
                if (pickup != null && pickup.CanInteract(gameObject) && distSq < bestPickupDistSq)
                {
                    bestPickupDistSq = distSq;
                    bestPickup = pickup;
                    continue;
                }

                var dino = col.GetComponentInParent<DinoController>();
                if (dino != null && dino.CanInteract(gameObject) && distSq < bestTameDistSq)
                {
                    bestTameDistSq = distSq;
                    bestTame = dino;
                    continue;
                }

                var bp = col.GetComponentInParent<BuildingPiece>();
                if (bp != null && bp.CanInteract(gameObject) && distSq < bestBuildDistSq)
                {
                    bestBuildDistSq = distSq;
                    bestBuild = bp;
                    continue;
                }

                var node = col.GetComponentInParent<ResourceNode>();
                if (node != null && node.CanInteract(gameObject) && distSq < bestNodeDistSq)
                {
                    bestNodeDistSq = distSq;
                    bestNode = node;
                }
            }

            NearestPickup = bestPickup;
            NearestTamingDino = bestTame;
            NearestBuilding = bestBuild;
            NearestNode = bestNode;

            float bestStationDistSq = float.MaxValue;
            CraftingStation bestStation = null;
            bool nearCampfire = false;
            float totalRadRelief = 0f;

            var stations = CraftingStation.ActiveStations;
            for (int i = 0; i < stations.Count; i++)
            {
                CraftingStation st = stations[i];
                if (st == null) continue;
                Vector3 delta = st.transform.position - transform.position;
                delta.y = 0f;
                float dSq = delta.sqrMagnitude;
                float rSq = st.InteractRadius * st.InteractRadius;
                if (dSq <= rSq)
                {
                    if (st.StationType == CraftingStationType.Campfire) nearCampfire = true;
                    totalRadRelief = Mathf.Max(totalRadRelief, st.RadReliefPerSecond);
                    if (dSq < bestStationDistSq)
                    {
                        bestStationDistSq = dSq;
                        bestStation = st;
                    }
                }
            }

            NearestStation = bestStation;
            ActiveStationType = bestStation != null ? bestStation.StationType : CraftingStationType.Hand;
            IsNearCampfire = nearCampfire;

            float radRate = 0f;
            var zones = RadiationZone.ActiveZones;
            for (int i = 0; i < zones.Count; i++)
            {
                RadiationZone zone = zones[i];
                if (zone != null && zone.ContainsPoint(transform.position))
                {
                    radRate = Mathf.Max(radRate, zone.RadiationPerSecond);
                }
            }
            ExternalRadiationRate = radRate;

            if (vitals != null)
            {
                vitals.SetEnvironmentalState(ExternalRadiationRate, totalRadRelief);
            }
        }

        public void TriggerPrimaryAction()
        {
            if (buildPreview != null && buildPreview.IsBuildMode)
            {
                buildPreview.ConfirmPlace();
                return;
            }

            if (NearestPickup != null)
            {
                NearestPickup.Interact(gameObject);
                return;
            }

            if (NearestTamingDino != null)
            {
                OnHarvestSwing?.Invoke(NearestTamingDino.transform.position);
                NearestTamingDino.Interact(gameObject);
                return;
            }

            if (NearestBuilding != null)
            {
                NearestBuilding.Interact(gameObject);
                return;
            }

            if (NearestNode != null)
            {
                if (_harvestTimer > 0f) return;

                if (vitals != null && !vitals.TryConsumeStamina(vitals.HarvestStaminaCost))
                {
                    OnFeedbackMessage?.Invoke("Hết thể lực! Nghỉ một chút");
                    return;
                }

                _harvestTimer = harvestCooldown;
                OnHarvestSwing?.Invoke(NearestNode.transform.position);
                ToolType tool = inventory != null ? inventory.ActiveToolType : ToolType.Hand;
                float power = inventory != null ? inventory.ActiveHarvestPower : 1f;
                HarvestResult result = NearestNode.Harvest(tool, power);

                if (playerFlash != null)
                {
                    playerFlash.TriggerFlash(0.08f, new Color(0.95f, 0.98f, 1.0f, 1f));
                }
                if (cameraRig != null)
                {
                    cameraRig.Shake(0.11f, 0.12f);
                }
                if (result.isDepleted)
                {
                    OnFeedbackMessage?.Invoke($"Đã khai thác hết {NearestNode.DisplayName}");
                }
                return;
            }

            if (NearestStation != null)
            {
                OnOpenCraftingRequested?.Invoke(NearestStation.StationType);
                return;
            }

            if (inventory != null)
            {
                TryUseSlot(inventory.SelectedHotbarIndex);
            }
        }

        public bool TryUseSlot(int slotIndex)
        {
            if (inventory == null) return false;
            InventorySlot slot = inventory.GetSlot(slotIndex);
            if (slot.IsEmpty) return false;

            ItemDataSO item = slot.item;
            if (item.IsConsumable && vitals != null)
            {
                if (vitals.ApplyConsumable(item))
                {
                    inventory.RemoveFromSlot(slotIndex, 1);
                    OnConsumableUsed?.Invoke(item);
                    OnFeedbackMessage?.Invoke($"Đã dùng {item.DisplayName}");
                    return true;
                }
            }

            if (item.IsPlaceableStation && stationPlacer != null)
            {
                Vector3 facing = movement != null ? movement.FacingDirection : Vector3.forward;
                if (stationPlacer.TryPlaceStation(item.StationToPlace, transform.position, facing, out string feedback))
                {
                    inventory.RemoveFromSlot(slotIndex, 1);
                    OnFeedbackMessage?.Invoke(feedback);
                    return true;
                }
                OnFeedbackMessage?.Invoke(feedback);
                return false;
            }

            if (item.Category == ItemCategory.Augment && squadManager != null)
            {
                if (squadManager.EquipAugmentOrSaddle(item, out string msg))
                {
                    inventory.RemoveFromSlot(slotIndex, 1);
                    OnFeedbackMessage?.Invoke(msg);
                    return true;
                }
                OnFeedbackMessage?.Invoke(msg);
                return false;
            }

            return false;
        }

        public bool DropSlotItem(int slotIndex, int amount = 1)
        {
            if (inventory == null) return false;
            InventorySlot slot = inventory.GetSlot(slotIndex);
            if (slot.IsEmpty) return false;

            int dropQty = Mathf.Clamp(amount, 1, slot.count);
            ItemDataSO item = slot.item;
            if (!inventory.RemoveFromSlot(slotIndex, dropQty)) return false;

            Vector3 facing = movement != null ? movement.FacingDirection : Vector3.forward;
            Vector3 dropPos = transform.position + facing.normalized * 1.1f + Vector3.up * 0.6f;
            WorldItemPickup.Spawn(item, dropQty, dropPos, facing.normalized * 1.8f + Vector3.up * 3.0f, null);
            OnFeedbackMessage?.Invoke($"Đã vứt {dropQty}× {item.DisplayName}");
            return true;
        }

        private void HandleKeyboardShortcuts()
        {
#if !ENABLE_INPUT_SYSTEM
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F)) TriggerPrimaryAction();
            if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.I) || Input.GetKeyDown(KeyCode.C)) OnToggleInventoryRequested?.Invoke();
            if (Input.GetKeyDown(KeyCode.U) && inventory != null) TryUseSlot(inventory.SelectedHotbarIndex);

            if (inventory != null)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) inventory.SelectHotbarSlot(0);
                else if (Input.GetKeyDown(KeyCode.Alpha2)) inventory.SelectHotbarSlot(1);
                else if (Input.GetKeyDown(KeyCode.Alpha3)) inventory.SelectHotbarSlot(2);
                else if (Input.GetKeyDown(KeyCode.Alpha4)) inventory.SelectHotbarSlot(3);
                else if (Input.GetKeyDown(KeyCode.Alpha5)) inventory.SelectHotbarSlot(4);
                else if (Input.GetKeyDown(KeyCode.Alpha6)) inventory.SelectHotbarSlot(5);
            }
#endif
        }
    }
}
