using System;
using System.Collections.Generic;
using SurvivalTerminal.Core;
using SurvivalTerminal.Inventory;
using SurvivalTerminal.Player;
using SurvivalTerminal.Rendering;
using UnityEngine;

namespace SurvivalTerminal.Combat
{
    /// <summary>
    /// Handles real-time action combat with 3-hit Cyber-Spear combos, sweeping Plasma Scythe AoE,
    /// Tranq Crossbow projectiles, mobile smart auto-aim, slash VFX, hit-stop, and camera shake.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerCombatController : MonoBehaviour
    {
        private class SlashVisual
        {
            public GameObject go;
            public float elapsed;
            public float duration;
            public Vector3 baseScale;
        }

        [Header("References")]
        [SerializeField] private InventorySystem inventory;
        [SerializeField] private PlayerVitals vitals;
        [SerializeField] private PlayerMovementController movement;
        [SerializeField] private HD2DCameraRig cameraRig;
        [SerializeField] private SpriteHitFlash playerFlash;

        [Header("Weapons")]
        [SerializeField] private WeaponDataSO[] weapons;
        [SerializeField, Min(4f)] private float autoAimRadius = 11f;

        private readonly Collider[] _hitBuffer = new Collider[24];
        private readonly List<SlashVisual> _slashes = new List<SlashVisual>();
        private static Material _sharedSlashMat;

        private float _cooldownTimer;
        private float _comboResetTimer;
        private int _comboStep;
        private WeaponDataSO _activeWeapon;

        public WeaponDataSO ActiveWeapon => ResolveActiveWeapon();
        public float CooldownNormalized =>
            _activeWeapon != null && _activeWeapon.AttackCooldown > 0f
                ? Mathf.Clamp01(_cooldownTimer / _activeWeapon.AttackCooldown)
                : 0f;

        public event Action<Vector3, WeaponDataSO> OnAttackStarted;
        public event Action<Transform, float> OnCombatHitDealt;
        public event Action<string> OnCombatMessage;

        private void Awake()
        {
            if (inventory == null) inventory = GetComponent<InventorySystem>();
            if (vitals == null) vitals = GetComponent<PlayerVitals>();
            if (movement == null) movement = GetComponent<PlayerMovementController>();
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
            float dt = Time.deltaTime;
            if (_cooldownTimer > 0f) _cooldownTimer -= dt;
            if (_comboResetTimer > 0f)
            {
                _comboResetTimer -= dt;
                if (_comboResetTimer <= 0f) _comboStep = 0;
            }

            UpdateSlashVisuals(dt);

#if !ENABLE_INPUT_SYSTEM
            if (Input.GetKeyDown(KeyCode.J))
            {
                TriggerAttack();
            }
#endif
        }

        public void TriggerAttack()
        {
            if (vitals != null && vitals.IsFainted) return;
            if (_cooldownTimer > 0f) return;

            WeaponDataSO weapon = ResolveActiveWeapon();
            if (weapon == null) return;
            _activeWeapon = weapon;

            if (vitals != null && weapon.StaminaCost > 0f && !vitals.TryConsumeStamina(weapon.StaminaCost))
            {
                OnCombatMessage?.Invoke("Hết thể lực!");
                return;
            }

            _cooldownTimer = weapon.AttackCooldown;
            Vector3 attackDir = ComputeSmartAimDirection();
            OnAttackStarted?.Invoke(attackDir, weapon);

            if (weapon.Kind == WeaponKind.TranqCrossbow)
            {
                FireTranqBolt(weapon, attackDir);
            }
            else
            {
                PerformMeleeSlash(weapon, attackDir);
            }
        }

        public WeaponDataSO ResolveActiveWeapon()
        {
            if (weapons == null || weapons.Length == 0) return null;

            ItemDataSO equipped = inventory != null ? inventory.EquippedItem : null;
            if (equipped != null)
            {
                for (int i = 0; i < weapons.Length; i++)
                {
                    if (weapons[i] != null && weapons[i].LinkedItemId == equipped.Id)
                    {
                        return weapons[i];
                    }
                }
            }

            // Fallback to first owned weapon in inventory so mobile combat always works seamlessly.
            if (inventory != null)
            {
                for (int i = 0; i < weapons.Length; i++)
                {
                    WeaponDataSO w = weapons[i];
                    if (w == null) continue;
                    for (int s = 0; s < inventory.SlotCount; s++)
                    {
                        InventorySlot slot = inventory.GetSlot(s);
                        if (!slot.IsEmpty && slot.item.Id == w.LinkedItemId)
                        {
                            return w;
                        }
                    }
                }
            }

            return weapons[0];
        }

        private Vector3 ComputeSmartAimDirection()
        {
            Vector3 bestDir = movement != null ? movement.FacingDirection : Vector3.forward;
            bestDir.y = 0f;
            if (bestDir.sqrMagnitude < 0.001f) bestDir = Vector3.forward;
            bestDir.Normalize();

            float bestDistSq = autoAimRadius * autoAimRadius;
            int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * 0.6f, autoAimRadius, _hitBuffer);
            for (int i = 0; i < count; i++)
            {
                Collider col = _hitBuffer[i];
                if (col == null) continue;
                if (col.transform.root == transform.root) continue;
                if (col.transform.root.CompareTag("Player")) continue;

                var dmg = col.GetComponentInParent<IDamageable>();
                if (dmg == null || !dmg.IsAlive) continue;

                Vector3 delta = col.transform.position - transform.position;
                delta.y = 0f;
                float dSq = delta.sqrMagnitude;
                if (dSq > 0.01f && dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestDir = delta.normalized;
                }
            }
            return bestDir;
        }

        private void FireTranqBolt(WeaponDataSO weapon, Vector3 aimDir)
        {
            float torporMult = 0.65f;
            if (weapon.AmmoItem != null && inventory != null && inventory.RemoveItem(weapon.AmmoItem, 1))
            {
                torporMult = 1.5f;
            }
            else if (weapon.AmmoItem != null)
            {
                OnCombatMessage?.Invoke("Hết phi tiêu mê — bắn xung yếu");
            }

            Vector3 spawnPos = transform.position + Vector3.up * 0.95f + aimDir * 0.65f;
            CombatProjectile.Spawn(
                spawnPos,
                aimDir,
                weapon.ProjectileSpeed,
                weapon.Damage,
                weapon.TorporDamage * torporMult,
                weapon.EmpFactor,
                weapon.AccentColor,
                gameObject,
                1.6f,
                (target, dmg) => OnCombatHitDealt?.Invoke(target, dmg));

            if (cameraRig != null) cameraRig.Shake(0.08f, 0.09f);
        }

        private void PerformMeleeSlash(WeaponDataSO weapon, Vector3 aimDir)
        {
            float[] combos = weapon.ComboMultipliers;
            float comboMult = combos[_comboStep % combos.Length];
            bool isCritFinisher = (_comboStep % combos.Length) == combos.Length - 1 && combos.Length > 1;
            _comboStep = (_comboStep + 1) % combos.Length;
            _comboResetTimer = 1.15f;

            SpawnSlashVisual(transform.position + Vector3.up * 0.75f + aimDir * (weapon.Range * 0.48f), aimDir, weapon);

            int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * 0.6f, weapon.Range, _hitBuffer);
            float minCos = Mathf.Cos(weapon.ArcDegrees * 0.5f * Mathf.Deg2Rad);
            bool hitAny = false;
            var hitRoots = new HashSet<Transform>();

            for (int i = 0; i < count; i++)
            {
                Collider col = _hitBuffer[i];
                if (col == null) continue;
                Transform root = col.transform.root;
                if (root == transform.root || root.CompareTag("Player")) continue;
                if (!hitRoots.Add(root)) continue;

                var dmgTarget = col.GetComponentInParent<IDamageable>();
                if (dmgTarget == null || !dmgTarget.IsAlive) continue;

                Vector3 toTarget = col.transform.position - transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 0.01f && weapon.ArcDegrees < 350f)
                {
                    if (Vector3.Dot(aimDir, toTarget.normalized) < minCos)
                    {
                        continue;
                    }
                }

                float finalDmg = weapon.Damage * comboMult;
                Vector3 hitPoint = col.transform.position + Vector3.up * 0.9f;
                var info = new DamageInfo(
                    finalDmg,
                    weapon.Kind == WeaponKind.PlasmaScythe ? DamageType.Thermal : DamageType.Energy,
                    gameObject,
                    hitPoint,
                    weapon.TorporDamage,
                    weapon.EmpFactor,
                    toTarget.sqrMagnitude > 0.01f ? toTarget.normalized : aimDir,
                    isCritFinisher ? 6.5f : 3.5f);

                dmgTarget.TakeDamage(info);
                hitAny = true;

                Color numColor = isCritFinisher ? new Color(1.0f, 0.86f, 0.24f) : Color.white;
                FloatingNumberPool.Spawn(hitPoint, $"-{Mathf.RoundToInt(finalDmg)}", numColor, isCritFinisher);
                OnCombatHitDealt?.Invoke(col.transform, finalDmg);
            }

            if (hitAny)
            {
                HitStopController.Trigger(isCritFinisher ? weapon.HitStopSeconds * 1.25f : weapon.HitStopSeconds);
                if (cameraRig != null) cameraRig.Shake(isCritFinisher ? 0.22f : 0.13f, isCritFinisher ? 0.16f : 0.11f);
                if (playerFlash != null) playerFlash.TriggerFlash(0.08f, weapon.AccentColor);
            }
        }

        private void SpawnSlashVisual(Vector3 pos, Vector3 dir, WeaponDataSO weapon)
        {
            if (_sharedSlashMat == null)
            {
                Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
                _sharedSlashMat = new Material(unlit != null ? unlit : Shader.Find("Sprites/Default"));
                _sharedSlashMat.SetColor("_BaseColor", Color.white);
            }

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "SlashArc";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(dir);

            Vector3 scale = weapon.Kind == WeaponKind.PlasmaScythe
                ? new Vector3(weapon.Range * 1.35f, 0.14f, 0.95f)
                : new Vector3(0.45f, 0.16f, weapon.Range * 0.92f);
            go.transform.localScale = scale;

            var rend = go.GetComponent<Renderer>();
            rend.sharedMaterial = _sharedSlashMat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor(GameConstants.BaseColorId, weapon.AccentColor);
            block.SetColor(GameConstants.ColorId, weapon.AccentColor);
            rend.SetPropertyBlock(block);

            _slashes.Add(new SlashVisual
            {
                go = go,
                elapsed = 0f,
                duration = 0.15f,
                baseScale = scale
            });
        }

        private void UpdateSlashVisuals(float dt)
        {
            for (int i = _slashes.Count - 1; i >= 0; i--)
            {
                SlashVisual s = _slashes[i];
                s.elapsed += dt;
                float t = Mathf.Clamp01(s.elapsed / s.duration);
                if (t >= 1f)
                {
                    if (s.go != null) Destroy(s.go);
                    _slashes.RemoveAt(i);
                    continue;
                }
                s.go.transform.localScale = Vector3.Lerp(s.baseScale, new Vector3(s.baseScale.x * 1.15f, 0.02f, s.baseScale.z * 0.35f), t);
            }
        }
    }
}
