using System;
using SurvivalTerminal.Core;
using SurvivalTerminal.Inventory;
using SurvivalTerminal.Rendering;
using UnityEngine;

namespace SurvivalTerminal.Player
{
    /// <summary>
    /// Tracks core M1 survival vitals: HP (with radiation max-HP cap), Stamina, Hunger,
    /// Hydration, Radiation, and Inventory Weight encumbrance.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerVitals : MonoBehaviour, IDamageable
    {
        [Header("References")]
        [SerializeField] private InventorySystem inventory;
        [SerializeField] private PlayerMovementController movement;
        [SerializeField] private SpriteHitFlash hitFlash;

        [Header("Caps")]
        [SerializeField, Min(1f)] private float maxHP = 100f;
        [SerializeField, Min(1f)] private float maxStamina = 100f;
        [SerializeField, Min(1f)] private float maxHunger = 100f;
        [SerializeField, Min(1f)] private float maxHydration = 100f;
        [SerializeField, Min(1f)] private float maxRadiation = 100f;
        [SerializeField, Min(1f)] private float maxCarryWeight = 120f;

        [Header("Drain / Regen Rates (per second)")]
        [SerializeField] private float hungerDrainRate = 0.32f;
        [SerializeField] private float hydrationDrainRate = 0.40f;
        [SerializeField] private float staminaRegenRate = 22f;
        [SerializeField] private float sprintStaminaDrain = 14f;
        [SerializeField] private float dodgeStaminaCost = 18f;
        [SerializeField] private float harvestStaminaCost = 8f;
        [SerializeField] private float starvationDamageRate = 2.5f;
        [SerializeField] private float dehydrationDamageRate = 3.0f;
        [SerializeField] private float wellFedHealRate = 1.5f;
        [SerializeField] private float naturalRadDecayRate = 0.8f;

        [Header("Respawn")]
        [SerializeField] private Vector3 respawnPosition = new Vector3(0f, 0f, -2.5f);

        private float _hp;
        private float _stamina;
        private float _hunger;
        private float _hydration;
        private float _radiation;
        private float _weight;
        private float _externalRadiationRate;
        private float _radReliefRate;
        private float _alertCooldown;
        private float _staminaRegenDelay;
        private bool _isFainted;
        private float _faintTimer;

        public float CurrentHP => _hp;
        public float MaxHP => maxHP;
        public float EffectiveMaxHP
        {
            get
            {
                float radOver = Mathf.Clamp01((_radiation - 50f) / 50f);
                return maxHP * (1f - 0.40f * radOver);
            }
        }
        public bool IsAlive => _hp > 0f && !_isFainted;
        public bool IsFainted => _isFainted;
        public float Stamina => _stamina;
        public float MaxStamina => maxStamina;
        public float Hunger => _hunger;
        public float MaxHunger => maxHunger;
        public float Hydration => _hydration;
        public float MaxHydration => maxHydration;
        public float Radiation => _radiation;
        public float MaxRadiation => maxRadiation;
        public float CurrentWeight => _weight;
        public float MaxCarryWeight => maxCarryWeight;
        public float WeightRatio => maxCarryWeight > 0f ? _weight / maxCarryWeight : 0f;
        public bool IsOverweight => WeightRatio >= 1f;
        public float DodgeStaminaCost => dodgeStaminaCost;
        public float HarvestStaminaCost => harvestStaminaCost;
        public bool IsInRadiationZone => _externalRadiationRate > 0.01f;

        public float MoveSpeedMultiplier
        {
            get
            {
                float ratio = WeightRatio;
                if (ratio >= 1.0f) return 0.35f;
                if (ratio > 0.85f) return 0.68f;
                return 1.0f;
            }
        }

        public event Action<string> OnStatusAlert;
        public event Action<float> OnDamaged;
        public event Action OnFainted;
        public event Action OnPlayerRespawned;

        private void Awake()
        {
            if (inventory == null) inventory = GetComponent<InventorySystem>();
            if (movement == null) movement = GetComponent<PlayerMovementController>();
            if (hitFlash == null) hitFlash = GetComponentInChildren<SpriteHitFlash>();

            _hp = maxHP;
            _stamina = maxStamina;
            _hunger = maxHunger;
            _hydration = maxHydration;
            _radiation = 0f;
            respawnPosition = transform.position;
        }

        private void OnEnable()
        {
            if (inventory != null)
            {
                inventory.OnInventoryChanged += SyncWeightFromInventory;
            }
            SyncWeightFromInventory();
        }

        private void OnDisable()
        {
            if (inventory != null)
            {
                inventory.OnInventoryChanged -= SyncWeightFromInventory;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_alertCooldown > 0f) _alertCooldown -= dt;
            if (_staminaRegenDelay > 0f) _staminaRegenDelay -= dt;

            if (_isFainted)
            {
                _faintTimer -= dt;
                if (_faintTimer <= 0f)
                {
                    _isFainted = false;
                    if (movement != null) movement.SetMovementLocked(false);
                    RespawnPlayer();
                }
                return;
            }

            // Hunger & Hydration decay
            _hunger = Mathf.Max(0f, _hunger - hungerDrainRate * dt);
            _hydration = Mathf.Max(0f, _hydration - hydrationDrainRate * dt);

            // Radiation buildup & relief
            if (_externalRadiationRate > 0.01f)
            {
                float netRad = _externalRadiationRate - _radReliefRate;
                _radiation = Mathf.Clamp(_radiation + netRad * dt, 0f, maxRadiation);
                if (netRad > 0f)
                {
                    RaiseAlert("Cảnh báo: Đang nhiễm bức xạ!");
                }
            }
            else
            {
                float decay = naturalRadDecayRate + _radReliefRate;
                _radiation = Mathf.Max(0f, _radiation - decay * dt);
            }

            // Clamp HP to effective radiation-capped max HP
            float effMax = EffectiveMaxHP;
            if (_hp > effMax)
            {
                _hp = effMax;
            }

            // Starvation / dehydration damage
            bool takingVitalDamage = false;
            if (_hunger <= 0.01f)
            {
                _hp -= starvationDamageRate * dt;
                takingVitalDamage = true;
                RaiseAlert("Đói kiệt sức! Hãy ăn thực phẩm");
            }
            if (_hydration <= 0.01f)
            {
                _hp -= dehydrationDamageRate * dt;
                takingVitalDamage = true;
                RaiseAlert("Mất nước nghiêm trọng! Hãy uống nước");
            }

            if (!takingVitalDamage && _hunger > 60f && _hydration > 60f && _radiation < 40f && _hp < effMax)
            {
                _hp = Mathf.Min(effMax, _hp + wellFedHealRate * dt);
            }

            // Stamina regen (halved if severely dehydrated)
            bool isSprinting = movement != null && movement.IsSprinting;
            if (!isSprinting && _staminaRegenDelay <= 0f && _stamina < maxStamina)
            {
                float regen = staminaRegenRate * (_hydration < 20f ? 0.5f : 1f);
                _stamina = Mathf.Min(maxStamina, _stamina + regen * dt);
            }

            if (_hp <= 0f)
            {
                TriggerFaint();
            }
        }

        public void SetEnvironmentalState(float radiationPerSecond, float radReliefPerSecond)
        {
            _externalRadiationRate = Mathf.Max(0f, radiationPerSecond);
            _radReliefRate = Mathf.Max(0f, radReliefPerSecond);
        }

        public bool TryConsumeStamina(float amount)
        {
            if (amount <= 0f) return true;
            if (IsOverweight || _stamina < amount)
            {
                return false;
            }

            _stamina = Mathf.Max(0f, _stamina - amount);
            _staminaRegenDelay = 0.45f;
            return true;
        }

        public bool DrainSprintStamina(float deltaTime)
        {
            if (IsOverweight) return false;
            float drain = sprintStaminaDrain * deltaTime;
            if (_stamina <= 0.5f) return false;

            _stamina = Mathf.Max(0f, _stamina - drain);
            _staminaRegenDelay = 0.35f;
            return _stamina > 0.1f;
        }

        public bool ApplyConsumable(ItemDataSO item)
        {
            if (item == null || !item.IsConsumable)
            {
                return false;
            }

            if (!Mathf.Approximately(item.HpRestore, 0f))
            {
                _hp = Mathf.Clamp(_hp + item.HpRestore, 1f, EffectiveMaxHP);
            }
            if (!Mathf.Approximately(item.StaminaRestore, 0f))
            {
                _stamina = Mathf.Clamp(_stamina + item.StaminaRestore, 0f, maxStamina);
            }
            if (!Mathf.Approximately(item.HungerRestore, 0f))
            {
                _hunger = Mathf.Clamp(_hunger + item.HungerRestore, 0f, maxHunger);
            }
            if (!Mathf.Approximately(item.HydrationRestore, 0f))
            {
                _hydration = Mathf.Clamp(_hydration + item.HydrationRestore, 0f, maxHydration);
            }
            if (!Mathf.Approximately(item.RadReduction, 0f))
            {
                // Positive RadReduction removes radiation; negative adds radiation (e.g., raw meat).
                _radiation = Mathf.Clamp(_radiation - item.RadReduction, 0f, maxRadiation);
            }

            if (hitFlash != null)
            {
                Color tint = item.HpRestore < 0f
                    ? new Color(1.0f, 0.25f, 0.42f, 1f)
                    : new Color(0.32f, 1.0f, 0.68f, 1f);
                hitFlash.TriggerFlash(0.14f, tint);
            }

            return true;
        }

        public void TakeDamage(DamageInfo info)
        {
            if (!IsAlive || (movement != null && movement.IsInvulnerable))
            {
                return;
            }

            if (info.damageType == DamageType.Radiation)
            {
                _radiation = Mathf.Clamp(_radiation + info.amount, 0f, maxRadiation);
            }
            else
            {
                _hp = Mathf.Max(0f, _hp - info.amount);
            }

            if (info.amount > 0f)
            {
                OnDamaged?.Invoke(info.amount);
            }

            if (hitFlash != null)
            {
                hitFlash.TriggerFlash(0.16f, new Color(1.0f, 0.24f, 0.36f, 1f));
            }

            if (_hp <= 0f)
            {
                TriggerFaint();
            }
        }

        private void TriggerFaint()
        {
            if (_isFainted) return;
            _isFainted = true;
            _faintTimer = 1.15f;
            if (movement != null) movement.SetMovementLocked(true);
            SurvivalTerminal.Combat.FloatingNumberPool.Spawn(transform.position + Vector3.up * 2.1f, "GỤC NGÃ!", new Color(1f, 0.32f, 0.42f), emphasize: true);
            OnFainted?.Invoke();
            RaiseAlert("Bạn đã gục ngã! Đang hồi sinh...", force: true);
        }

        public void SetRespawnPosition(Vector3 worldPos)
        {
            respawnPosition = worldPos;
            RaiseAlert("Đã lưu điểm hồi sinh tại Respawn Pod!", force: true);
        }

        public void RestoreState(float hp, float stamina, float hunger, float hydration, float radiation)
        {
            _radiation = Mathf.Clamp(radiation, 0f, maxRadiation);
            _hp = Mathf.Clamp(hp, 1f, EffectiveMaxHP);
            _stamina = Mathf.Clamp(stamina, 0f, maxStamina);
            _hunger = Mathf.Clamp(hunger, 0f, maxHunger);
            _hydration = Mathf.Clamp(hydration, 0f, maxHydration);
            SyncWeightFromInventory();
        }

        private void RespawnPlayer()
        {
            _hp = maxHP * 0.75f;
            _stamina = maxStamina * 0.75f;
            _hunger = maxHunger * 0.75f;
            _hydration = maxHydration * 0.75f;
            _radiation = 0f;

            if (movement != null)
            {
                movement.TeleportTo(respawnPosition);
            }
            else
            {
                transform.position = respawnPosition;
            }

            OnPlayerRespawned?.Invoke();
            RaiseAlert("Đã hồi sinh tại Trại Khởi Đầu!", force: true);
        }

        private void SyncWeightFromInventory()
        {
            _weight = inventory != null ? inventory.TotalWeight : 0f;
        }

        private void RaiseAlert(string message, bool force = false)
        {
            if (!force && _alertCooldown > 0f)
            {
                return;
            }
            _alertCooldown = 4.0f;
            OnStatusAlert?.Invoke(message);
        }
    }
}
