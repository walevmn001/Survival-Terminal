using System.Collections.Generic;
using SurvivalTerminal.Core;
using SurvivalTerminal.Rendering;
using UnityEngine;

namespace SurvivalTerminal.Combat
{
    /// <summary>
    /// Training target with separate HP and Torpor bars; collapses for 6s when knocked out
    /// and auto-resets so combat & tranq testing can run indefinitely.
    /// </summary>
    [DisallowMultipleComponent]
    public class CombatDummy : MonoBehaviour, IDamageable, ITorporable
    {
        public static readonly List<CombatDummy> ActiveDummies = new List<CombatDummy>();

        [SerializeField] private float maxHP = 180f;
        [SerializeField] private float maxTorpor = 100f;
        [SerializeField] private float koDuration = 6f;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private SpriteHitFlash hitFlash;

        private float _hp;
        private float _torpor;
        private bool _unconscious;
        private float _koTimer;
        private float _wobbleTimer;
        private Quaternion _baseRot = Quaternion.identity;

        public float CurrentHP => _hp;
        public float MaxHP => maxHP;
        public bool IsAlive => true; // Training dummy always resets cleanly.
        public float CurrentTorpor => _torpor;
        public float MaxTorpor => maxTorpor;
        public bool IsUnconscious => _unconscious;
        public Vector3 BarAnchorPos => transform.position + Vector3.up * 2.25f;

        private void Awake()
        {
            _hp = maxHP;
            _torpor = 0f;
            if (visualRoot == null) visualRoot = transform.Find("Visual");
            if (visualRoot != null) _baseRot = visualRoot.localRotation;
            if (hitFlash == null) hitFlash = GetComponentInChildren<SpriteHitFlash>();
        }

        private void OnEnable()
        {
            if (!ActiveDummies.Contains(this)) ActiveDummies.Add(this);
        }

        private void OnDisable()
        {
            ActiveDummies.Remove(this);
        }

        private void Update()
        {
            if (_unconscious)
            {
                _koTimer -= Time.deltaTime;
                if (visualRoot != null)
                {
                    Quaternion koRot = _baseRot * Quaternion.Euler(0f, 0f, -72f);
                    visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, koRot, Time.deltaTime * 8f);
                }
                if (_koTimer <= 0f)
                {
                    _unconscious = false;
                    _hp = maxHP;
                    _torpor = 0f;
                    FloatingNumberPool.Spawn(BarAnchorPos, "RESET", new Color(0.24f, 0.94f, 1.0f));
                }
                return;
            }

            if (_torpor > 0f)
            {
                _torpor = Mathf.Max(0f, _torpor - 4.5f * Time.deltaTime);
            }

            if (visualRoot != null)
            {
                if (_wobbleTimer > 0f)
                {
                    _wobbleTimer -= Time.deltaTime;
                    float sway = Mathf.Sin(_wobbleTimer * 52f) * 14f * Mathf.Clamp01(_wobbleTimer / 0.22f);
                    visualRoot.localRotation = _baseRot * Quaternion.Euler(0f, 0f, sway);
                }
                else
                {
                    visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, _baseRot, Time.deltaTime * 10f);
                }
            }
        }

        public void TakeDamage(DamageInfo info)
        {
            _hp = Mathf.Max(1f, _hp - info.amount);
            if (_hp <= 1.01f && !_unconscious)
            {
                _hp = maxHP;
                FloatingNumberPool.Spawn(BarAnchorPos, "RESET", new Color(0.24f, 0.94f, 1.0f));
            }

            if (hitFlash != null)
            {
                hitFlash.TriggerFlash(0.14f, Color.white);
            }
            _wobbleTimer = 0.22f;
        }

        public void ApplyTorpor(float amount)
        {
            if (_unconscious || amount <= 0f) return;

            _torpor = Mathf.Min(maxTorpor, _torpor + amount);
            if (_torpor >= maxTorpor)
            {
                _unconscious = true;
                _koTimer = koDuration;
                FloatingNumberPool.Spawn(BarAnchorPos, "KO!", new Color(0.86f, 0.44f, 1.0f), emphasize: true);
            }
        }
    }
}
