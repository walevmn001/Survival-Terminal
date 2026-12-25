using SurvivalTerminal.Core;
using SurvivalTerminal.Inventory;
using SurvivalTerminal.Rendering;
using UnityEngine;

namespace SurvivalTerminal.World
{
    /// <summary>
    /// World loot drop with parabolic bounce arc, gentle bobbing, and auto-magnet pickup.
    /// Uses a trigger collider so drops never physically block the player's CharacterController.
    /// </summary>
    [DisallowMultipleComponent]
    public class WorldItemPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private ItemDataSO item;
        [SerializeField, Min(1)] private int quantity = 1;
        [SerializeField] private float magnetRadius = 2.3f;
        [SerializeField] private float magnetSpeed = 7.5f;
        [SerializeField] private float pickupDistance = 0.72f;
        [SerializeField] private float autoPickupDelay = 0.45f;

        private Vector3 _launchVelocity;
        private float _age;
        private float _bounceElapsed;
        private bool _isSettled;
        private float _baseY = 0.18f;
        private Transform _visualTransform;
        private Transform _cachedPlayer;
        private InventorySystem _cachedInventory;

        public ItemDataSO Item => item;
        public int Quantity => quantity;

        public static WorldItemPickup Spawn(
            ItemDataSO itemData,
            int count,
            Vector3 position,
            Vector3 launchVelocity,
            Material spriteMat)
        {
            if (itemData == null || count <= 0)
            {
                return null;
            }

            var go = new GameObject($"Pickup_{itemData.Id}");
            go.transform.position = position;
            var pickup = go.AddComponent<WorldItemPickup>();
            pickup.Initialize(itemData, count, spriteMat, launchVelocity);
            return pickup;
        }

        public void Initialize(ItemDataSO itemData, int count, Material spriteMat, Vector3 launchVelocity)
        {
            item = itemData;
            quantity = Mathf.Max(1, count);
            _launchVelocity = launchVelocity;
            _age = 0f;
            _bounceElapsed = 0f;
            _isSettled = launchVelocity.sqrMagnitude < 0.001f;
            _baseY = Mathf.Max(0.16f, transform.position.y);

            var col = GetComponent<SphereCollider>();
            if (col == null)
            {
                col = gameObject.AddComponent<SphereCollider>();
            }
            col.isTrigger = true;
            col.radius = 0.65f;
            col.center = new Vector3(0f, 0.35f, 0f);

            Transform existing = transform.Find("Visual");
            if (existing != null)
            {
                Destroy(existing.gameObject);
            }

            var visual = new GameObject("Visual");
            visual.transform.SetParent(transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            visual.transform.localScale = new Vector3(0.82f, 0.82f, 1f);
            _visualTransform = visual.transform;

            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = itemData != null ? itemData.Icon : null;
            if (spriteMat != null)
            {
                sr.sharedMaterial = spriteMat;
            }

            visual.AddComponent<HD2DBillboard>();
            visual.AddComponent<HD2DSpriteShadowSetup>();
        }

        private void Awake()
        {
            if (_visualTransform == null)
            {
                _visualTransform = transform.Find("Visual");
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;

            if (!_isSettled)
            {
                _bounceElapsed += dt;
                Vector3 pos = transform.position + _launchVelocity * dt;
                _launchVelocity.y -= 16f * dt;
                if (pos.y <= 0.16f)
                {
                    pos.y = 0.16f;
                    _baseY = 0.16f;
                    _isSettled = true;
                }
                else if (_bounceElapsed >= 0.4f)
                {
                    _baseY = Mathf.Max(0.16f, pos.y);
                    _isSettled = true;
                }
                transform.position = pos;
            }
            else if (_visualTransform != null)
            {
                float bob = Mathf.Sin(_age * 3.8f) * 0.08f;
                _visualTransform.localPosition = new Vector3(0f, 0.25f + bob, 0f);
            }

            if (_age < autoPickupDelay || item == null || quantity <= 0)
            {
                return;
            }

            EnsurePlayerCached();
            if (_cachedPlayer == null || _cachedInventory == null)
            {
                return;
            }

            Vector3 toPlayer = (_cachedPlayer.position + Vector3.up * 0.3f) - transform.position;
            float distSq = toPlayer.sqrMagnitude;
            if (distSq <= pickupDistance * pickupDistance)
            {
                TryCollect(_cachedInventory);
            }
            else if (distSq <= magnetRadius * magnetRadius && _cachedInventory.CanAddItem(item, 1))
            {
                transform.position += toPlayer.normalized * (magnetSpeed * dt);
            }
        }

        public string GetPromptText()
        {
            return item != null ? $"NHẶT {quantity}× {item.DisplayName}" : "NHẶT";
        }

        public bool CanInteract(GameObject interactor)
        {
            return item != null && quantity > 0 && interactor != null && interactor.GetComponent<InventorySystem>() != null;
        }

        public void Interact(GameObject interactor)
        {
            if (interactor == null) return;
            var inv = interactor.GetComponent<InventorySystem>();
            if (inv != null)
            {
                TryCollect(inv);
            }
        }

        private void TryCollect(InventorySystem inventory)
        {
            if (item == null || quantity <= 0)
            {
                Destroy(gameObject);
                return;
            }

            int leftover = inventory.AddItem(item, quantity);
            if (leftover <= 0)
            {
                quantity = 0;
                Destroy(gameObject);
            }
            else
            {
                quantity = leftover;
            }
        }

        private void EnsurePlayerCached()
        {
            if (_cachedInventory != null && _cachedPlayer != null)
            {
                return;
            }

#if UNITY_6000_0_OR_NEWER
            _cachedInventory = FindFirstObjectByType<InventorySystem>();
#else
            _cachedInventory = FindObjectOfType<InventorySystem>();
#endif
            if (_cachedInventory != null)
            {
                _cachedPlayer = _cachedInventory.transform;
            }
        }
    }
}
