using System;
using System.Collections.Generic;
using SurvivalTerminal.Combat;
using SurvivalTerminal.Core;
using SurvivalTerminal.Player;
using SurvivalTerminal.World;
using UnityEngine;

namespace SurvivalTerminal.Dinos
{
    /// <summary>
    /// Ash-of-Light-inspired Dino Chain Skill coordinator charging the Chain Gauge on combat hits
    /// and firing boosted Chain Dash, Bastion Ram, or Quake Slam combos (Q/E or SquadHUD tap).
    /// </summary>
    [DisallowMultipleComponent]
    public class ChainSkillManager : MonoBehaviour
    {
        private class FxPulse
        {
            public GameObject go;
            public float elapsed;
            public float duration;
            public Vector3 targetScale;
        }

        [SerializeField] private DinoSquadManager squadManager;
        [SerializeField] private PlayerCombatController playerCombat;
        [SerializeField] private HD2DCameraRig cameraRig;

        private float _chainGauge;
        private float _comboWindowTimer;
        private readonly Collider[] _hitBuffer = new Collider[24];
        private readonly List<FxPulse> _fxList = new List<FxPulse>();
        private static Material _sharedFxMat;

        public float ChainGauge => _chainGauge;
        public float ChainGaugeNormalized => Mathf.Clamp01(_chainGauge / 100f);
        public bool IsChainWindowActive => _comboWindowTimer > 0f && _chainGauge >= 50f;
        public event Action<string> OnChainToast;

        private void Awake()
        {
            if (squadManager == null) squadManager = GetComponent<DinoSquadManager>();
            if (playerCombat == null) playerCombat = GetComponent<PlayerCombatController>();
            if (cameraRig == null)
            {
#if UNITY_6000_0_OR_NEWER
                cameraRig = FindFirstObjectByType<HD2DCameraRig>();
#else
                cameraRig = FindObjectOfType<HD2DCameraRig>();
#endif
            }
        }

        private void OnEnable()
        {
            if (playerCombat != null)
            {
                playerCombat.OnCombatHitDealt += HandlePlayerHit;
            }
        }

        private void OnDisable()
        {
            if (playerCombat != null)
            {
                playerCombat.OnCombatHitDealt -= HandlePlayerHit;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_comboWindowTimer > 0f) _comboWindowTimer -= dt;
            UpdateFx(dt);

#if !ENABLE_INPUT_SYSTEM
            if (Input.GetKeyDown(KeyCode.Q)) TriggerSquadSkill(0);
            if (Input.GetKeyDown(KeyCode.E) && squadManager != null && squadManager.GetSquadMember(1) != null)
            {
                // Allow Q for slot 0 cleanly; E also triggers slot 1 if available (or harvests via Interactor).
            }
#endif
        }

        private void HandlePlayerHit(Transform target, float dmg)
        {
            _chainGauge = Mathf.Min(100f, _chainGauge + 14f);
            _comboWindowTimer = 2.6f;
        }

        public bool TriggerSquadSkill(int slotIndex)
        {
            if (squadManager == null) return false;
            DinoController dino = squadManager.GetSquadMember(slotIndex);
            if (dino == null || dino.Species == null)
            {
                OnChainToast?.Invoke($"Ô đội hình {slotIndex + 1} đang trống!");
                return false;
            }
            if (dino.SkillCooldownRemaining > 0.05f)
            {
                OnChainToast?.Invoke($"{dino.DisplayName} đang hồi chiêu ({dino.SkillCooldownRemaining:0.0}s)");
                return false;
            }

            bool isBoostedChain = IsChainWindowActive;
            float dmgMult = isBoostedChain ? 1.45f : 1.0f;
            if (dino.HasArcCoil) dmgMult *= 1.45f;
            if (isBoostedChain) _chainGauge = Mathf.Max(0f, _chainGauge - 50f);

            float baseDmg = dino.Species.ChainSkillDamage * dmgMult;
            dino.ConsumeSkillCooldown();
            dino.TriggerAttackAnimation(0.50f);

            switch (dino.Species.ChainSkillKind)
            {
                case DinoChainSkillKind.ChainDash:
                    ExecuteChainDash(dino, baseDmg, isBoostedChain);
                    break;
                case DinoChainSkillKind.BastionRam:
                    ExecuteBastionRam(dino, baseDmg, isBoostedChain);
                    break;
                case DinoChainSkillKind.QuakeSlam:
                    ExecuteQuakeSlam(dino, baseDmg, isBoostedChain);
                    break;
            }

            string prefix = isBoostedChain ? "CHAIN SKILL! " : string.Empty;
            OnChainToast?.Invoke($"{prefix}{dino.DisplayName}: {dino.Species.ChainSkillName}!");
            HitStopController.Trigger(isBoostedChain ? 0.065f : 0.04f);
            if (cameraRig != null) cameraRig.Shake(isBoostedChain ? 0.28f : 0.18f, 0.20f);
            return true;
        }

        private void ExecuteChainDash(DinoController dino, float damage, bool boosted)
        {
            int count = Physics.OverlapSphereNonAlloc(dino.transform.position, 10f, _hitBuffer);
            var hitRoots = new HashSet<Transform>();
            int struck = 0;

            for (int i = 0; i < count && struck < 4; i++)
            {
                Collider col = _hitBuffer[i];
                if (col == null || col.transform.root.CompareTag("Player")) continue;
                if (!hitRoots.Add(col.transform.root)) continue;

                var dmg = col.GetComponentInParent<IDamageable>();
                if (dmg == null || !dmg.IsAlive) continue;

                Vector3 targetPos = col.transform.position;
                SpawnBeamFx(dino.transform.position + Vector3.up, targetPos + Vector3.up, new Color(0.18f, 0.94f, 1.0f));
                dino.TeleportTo(targetPos - Vector3.forward * 1.1f);
                dmg.TakeDamage(new DamageInfo(damage, DamageType.EMP, dino.gameObject, targetPos, 15f, 30f));
                FloatingNumberPool.Spawn(targetPos + Vector3.up * 1.3f, $"{(boosted ? "⚡" : "")}-{Mathf.RoundToInt(damage)}", new Color(0.20f, 0.95f, 1.0f), emphasize: true);
                struck++;
            }

            if (struck == 0)
            {
                Vector3 dashPos = dino.transform.position + transform.forward * 4.2f;
                SpawnBeamFx(dino.transform.position + Vector3.up, dashPos + Vector3.up, new Color(0.18f, 0.94f, 1.0f));
                dino.TeleportTo(dashPos);
            }
        }

        private void ExecuteBastionRam(DinoController dino, float damage, bool boosted)
        {
            Vector3 ramPos = dino.transform.position + transform.forward * 2.2f;
            SpawnRingFx(ramPos, new Vector3(5.2f, 0.12f, 5.2f), new Color(0.24f, 0.90f, 1.0f));

            int count = Physics.OverlapSphereNonAlloc(ramPos, 4.6f, _hitBuffer);
            var hitRoots = new HashSet<Transform>();
            for (int i = 0; i < count; i++)
            {
                Collider col = _hitBuffer[i];
                if (col == null || col.transform.root.CompareTag("Player")) continue;
                if (!hitRoots.Add(col.transform.root)) continue;

                var dmg = col.GetComponentInParent<IDamageable>();
                if (dmg != null && dmg.IsAlive)
                {
                    dmg.TakeDamage(new DamageInfo(damage, DamageType.Physical, dino.gameObject, col.transform.position));
                    FloatingNumberPool.Spawn(col.transform.position + Vector3.up * 1.2f, $"-{Mathf.RoundToInt(damage)}", new Color(1.0f, 0.78f, 0.22f), emphasize: true);
                }

                var otherDino = col.GetComponentInParent<DinoController>();
                if (otherDino != null && !otherDino.IsTamed) otherDino.ApplyArmorBreak(6f);
            }
        }

        private void ExecuteQuakeSlam(DinoController dino, float damage, bool boosted)
        {
            Vector3 origin = dino.transform.position;
            SpawnRingFx(origin, new Vector3(11f, 0.14f, 11f), new Color(1.0f, 0.48f, 0.16f));

            int count = Physics.OverlapSphereNonAlloc(origin, 5.8f, _hitBuffer);
            var hitRoots = new HashSet<Transform>();
            for (int i = 0; i < count; i++)
            {
                Collider col = _hitBuffer[i];
                if (col == null) continue;
                if (!hitRoots.Add(col.transform.root)) continue;

                var node = col.GetComponentInParent<ResourceNode>();
                if (node != null && !node.IsDepleted && (node.NodeKind == ResourceNodeKind.Stone || node.NodeKind == ResourceNodeKind.Scrap))
                {
                    node.Harvest(ToolType.DinoHarvest, 3.2f);
                    continue;
                }

                if (col.transform.root.CompareTag("Player")) continue;
                var dmg = col.GetComponentInParent<IDamageable>();
                if (dmg != null && dmg.IsAlive)
                {
                    dmg.TakeDamage(new DamageInfo(damage, DamageType.Thermal, dino.gameObject, col.transform.position));
                    FloatingNumberPool.Spawn(col.transform.position + Vector3.up * 1.2f, $"-{Mathf.RoundToInt(damage)}", new Color(1.0f, 0.52f, 0.18f), emphasize: true);
                }
            }
        }

        private void SpawnBeamFx(Vector3 from, Vector3 to, Color color)
        {
            EnsureFxMat();
            Vector3 delta = to - from;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "ChainBeamFx";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = (from + to) * 0.5f;
            go.transform.rotation = Quaternion.LookRotation(delta.sqrMagnitude > 0.01f ? delta.normalized : Vector3.forward);
            var scale = new Vector3(0.22f, 0.22f, Mathf.Max(0.5f, delta.magnitude));
            go.transform.localScale = scale;
            ApplyFxColor(go.GetComponent<Renderer>(), color);
            _fxList.Add(new FxPulse { go = go, elapsed = 0f, duration = 0.28f, targetScale = new Vector3(0.02f, 0.02f, scale.z) });
        }

        private void SpawnRingFx(Vector3 pos, Vector3 maxScale, Color color)
        {
            EnsureFxMat();
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "ChainRingFx";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = new Vector3(pos.x, 0.12f, pos.z);
            go.transform.localScale = new Vector3(0.8f, 0.12f, 0.8f);
            ApplyFxColor(go.GetComponent<Renderer>(), color);
            _fxList.Add(new FxPulse { go = go, elapsed = 0f, duration = 0.34f, targetScale = maxScale });
        }

        private void UpdateFx(float dt)
        {
            for (int i = _fxList.Count - 1; i >= 0; i--)
            {
                FxPulse fx = _fxList[i];
                fx.elapsed += dt;
                float t = Mathf.Clamp01(fx.elapsed / fx.duration);
                if (t >= 1f)
                {
                    if (fx.go != null) Destroy(fx.go);
                    _fxList.RemoveAt(i);
                    continue;
                }
                fx.go.transform.localScale = Vector3.Lerp(fx.go.transform.localScale, fx.targetScale, dt * 14f);
            }
        }

        private static void EnsureFxMat()
        {
            if (_sharedFxMat != null) return;
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            _sharedFxMat = new Material(unlit != null ? unlit : Shader.Find("Sprites/Default"));
            _sharedFxMat.SetColor("_BaseColor", Color.white);
        }

        private static void ApplyFxColor(Renderer r, Color c)
        {
            r.sharedMaterial = _sharedFxMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor(GameConstants.BaseColorId, c);
            block.SetColor(GameConstants.ColorId, c);
            r.SetPropertyBlock(block);
        }
    }
}
