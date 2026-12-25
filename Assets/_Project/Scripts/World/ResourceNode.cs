using SurvivalTerminal.Core;
using SurvivalTerminal.Inventory;
using SurvivalTerminal.Rendering;
using UnityEngine;

namespace SurvivalTerminal.World
{
    public enum ResourceNodeKind
    {
        Timber = 0,
        Stone = 1,
        Scrap = 2,
        BerryBush = 3,
        SupplyPod = 4
    }

    /// <summary>
    /// Harvestable HD-2D world resource node (trees, boulders, scrap piles, berry bushes, supply pods).
    /// Supports tool bonuses, hit-flash, damped wobble feedback, world loot drops, and timed respawning.
    /// </summary>
    [DisallowMultipleComponent]
    public class ResourceNode : MonoBehaviour, IHarvestable, IInteractable
    {
        [Header("Identity")]
        [SerializeField] private string displayName = "Tài nguyên";
        [SerializeField] private ResourceNodeKind nodeKind = ResourceNodeKind.Timber;

        [Header("Yield")]
        [SerializeField] private ItemDataSO primaryItem;
        [SerializeField, Min(1)] private int primaryYieldPerHit = 2;
        [SerializeField] private ItemDataSO bonusItem;
        [SerializeField, Min(0)] private int bonusYieldPerHit = 1;
        [SerializeField] private ToolType preferredTool = ToolType.Hand;

        [Header("Durability & Respawn")]
        [SerializeField, Min(1f)] private float maxHealth = 3f;
        [SerializeField, Min(1f)] private float respawnSeconds = 35f;

        [Header("Visuals")]
        [SerializeField] private Material pickupSpriteMaterial;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private SpriteHitFlash hitFlash;

        private float _currentHealth;
        private float _respawnTimer;
        private bool _isDepleted;
        private float _wobbleTimer;
        private float _wobbleAmplitude;
        private Vector3 _baseVisualScale = Vector3.one;
        private Quaternion _baseVisualRot = Quaternion.identity;
        private Collider _collider;

        public string DisplayName => displayName;
        public ResourceNodeKind NodeKind => nodeKind;
        public bool IsDepleted => _isDepleted;
        public float HealthRatio => maxHealth > 0f ? Mathf.Clamp01(_currentHealth / maxHealth) : 0f;

        public string ActionVerb
        {
            get
            {
                switch (nodeKind)
                {
                    case ResourceNodeKind.Timber: return "CHẶT";
                    case ResourceNodeKind.Stone:
                    case ResourceNodeKind.Scrap: return "ĐẬP";
                    case ResourceNodeKind.BerryBush: return "HÁI";
                    case ResourceNodeKind.SupplyPod: return "MỞ";
                    default: return "THU";
                }
            }
        }

        private void Awake()
        {
            _currentHealth = Mathf.Max(1f, maxHealth);
            _collider = GetComponent<Collider>();

            if (visualRoot == null)
            {
                visualRoot = transform.Find("Visual");
            }
            if (visualRoot != null)
            {
                _baseVisualScale = visualRoot.localScale;
                _baseVisualRot = visualRoot.localRotation;
            }
            if (hitFlash == null)
            {
                hitFlash = GetComponentInChildren<SpriteHitFlash>();
            }
        }

        private void Update()
        {
            if (_isDepleted)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                {
                    RespawnNode();
                }
                return;
            }

            if (visualRoot == null)
            {
                return;
            }

            if (_wobbleTimer > 0f)
            {
                _wobbleTimer -= Time.deltaTime;
                float t = Mathf.Clamp01(_wobbleTimer / 0.24f);
                float angle = Mathf.Sin(_wobbleTimer * 48f) * _wobbleAmplitude * t;
                float squash = 1f - 0.10f * t;
                visualRoot.localScale = new Vector3(
                    _baseVisualScale.x * (1f + 0.08f * t),
                    _baseVisualScale.y * squash,
                    _baseVisualScale.z);
                visualRoot.localRotation = _baseVisualRot * Quaternion.Euler(0f, 0f, angle);
            }
            else
            {
                visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, _baseVisualScale, Time.deltaTime * 10f);
                visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, _baseVisualRot, Time.deltaTime * 12f);
            }
        }

        public HarvestResult Harvest(ToolType tool, float power)
        {
            if (_isDepleted || primaryItem == null)
            {
                return new HarvestResult(string.Empty, 0, true);
            }

            float toolMultiplier = 1.0f;
            if (preferredTool != ToolType.Hand && tool == preferredTool)
            {
                toolMultiplier = 1.8f;
            }
            else if (tool != ToolType.Hand)
            {
                toolMultiplier = 1.25f;
            }

            float damage = Mathf.Max(1f, power);
            _currentHealth -= damage;

            int primaryQty = Mathf.Max(1, Mathf.RoundToInt(primaryYieldPerHit * toolMultiplier));
            SpawnLoot(primaryItem, primaryQty, 0f);

            if (bonusItem != null && bonusYieldPerHit > 0)
            {
                int bonusQty = Mathf.Max(1, Mathf.RoundToInt(bonusYieldPerHit * (tool == preferredTool ? 1.5f : 1f)));
                SpawnLoot(bonusItem, bonusQty, 1.8f);
            }

            if (hitFlash != null)
            {
                Color flashColor = tool == preferredTool && preferredTool != ToolType.Hand
                    ? new Color(1.0f, 0.92f, 0.55f, 1f)
                    : Color.white;
                hitFlash.TriggerFlash(0.14f, flashColor);
            }

            _wobbleTimer = 0.24f;
            _wobbleAmplitude = 10f;

            bool depleted = _currentHealth <= 0.01f;
            if (depleted)
            {
                DepleteNode();
            }

            return new HarvestResult(primaryItem.Id, primaryQty, depleted);
        }

        public string GetPromptText()
        {
            if (_isDepleted) return string.Empty;
            string toolHint = preferredTool != ToolType.Hand ? $" · {GetToolLabel(preferredTool)} x1.8" : string.Empty;
            return $"{ActionVerb} {displayName}{toolHint}";
        }

        public bool CanInteract(GameObject interactor)
        {
            return !_isDepleted;
        }

        public void Interact(GameObject interactor)
        {
            if (interactor == null || _isDepleted) return;
            var inv = interactor.GetComponent<InventorySystem>();
            ToolType tool = inv != null ? inv.ActiveToolType : ToolType.Hand;
            float power = inv != null ? inv.ActiveHarvestPower : 1f;
            Harvest(tool, power);
        }

        private void SpawnLoot(ItemDataSO itemData, int qty, float angleOffset)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f) + angleOffset;
            Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 spawnPos = transform.position + radial * 0.45f + Vector3.up * 0.55f;
            Vector3 launchVel = radial * Random.Range(2.0f, 3.2f) + Vector3.up * Random.Range(4.2f, 5.4f);
            WorldItemPickup.Spawn(itemData, qty, spawnPos, launchVel, pickupSpriteMaterial);
        }

        private void DepleteNode()
        {
            _isDepleted = true;
            _respawnTimer = Mathf.Max(1f, respawnSeconds);
            if (_collider != null) _collider.enabled = false;
            if (visualRoot != null) visualRoot.gameObject.SetActive(false);
        }

        private void RespawnNode()
        {
            _isDepleted = false;
            _currentHealth = Mathf.Max(1f, maxHealth);
            if (_collider != null) _collider.enabled = true;
            if (visualRoot != null)
            {
                visualRoot.gameObject.SetActive(true);
                visualRoot.localScale = _baseVisualScale * 0.25f;
                visualRoot.localRotation = _baseVisualRot;
            }
        }

        private static string GetToolLabel(ToolType tool)
        {
            switch (tool)
            {
                case ToolType.Hatchet: return "Rìu";
                case ToolType.Pickaxe: return "Cuốc";
                default: return "Tay";
            }
        }
    }
}
