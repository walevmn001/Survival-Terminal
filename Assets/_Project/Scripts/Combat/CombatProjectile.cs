using System;
using SurvivalTerminal.Core;
using UnityEngine;
using UnityEngine.Pool;

namespace SurvivalTerminal.Combat
{
    /// <summary>
    /// Object-pooled glowing projectile bolt supporting HP, Torpor, and EMP damage delivery.
    /// </summary>
    public class CombatProjectile : MonoBehaviour
    {
        private static ObjectPool<CombatProjectile> _pool;
        private static readonly Collider[] HitBuffer = new Collider[12];
        private static Material _sharedBoltMat;

        private Vector3 _direction;
        private float _speed;
        private float _damage;
        private float _torporDamage;
        private float _empAmount;
        private float _lifetime;
        private float _elapsed;
        private GameObject _owner;
        private Color _color;
        private Renderer _renderer;
        private Action<Transform, float> _onHitCallback;
        private bool _released;

        public static void Spawn(
            Vector3 startPos,
            Vector3 direction,
            float speed,
            float damage,
            float torporDamage,
            float empAmount,
            Color color,
            GameObject owner,
            float lifetime = 1.6f,
            Action<Transform, float> onHit = null)
        {
            if (_pool == null)
            {
                _pool = new ObjectPool<CombatProjectile>(
                    CreateInstance,
                    p => { p._released = false; p.gameObject.SetActive(true); },
                    p => p.gameObject.SetActive(false),
                    p => { if (p != null) Destroy(p.gameObject); },
                    collectionCheck: false,
                    defaultCapacity: 12,
                    maxSize: 40);
            }

            CombatProjectile bolt = _pool.Get();
            bolt.transform.position = startPos;
            bolt._direction = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.forward;
            bolt.transform.rotation = Quaternion.LookRotation(bolt._direction);
            bolt._speed = Mathf.Max(2f, speed);
            bolt._damage = damage;
            bolt._torporDamage = torporDamage;
            bolt._empAmount = empAmount;
            bolt._color = color;
            bolt._owner = owner;
            bolt._lifetime = Mathf.Max(0.2f, lifetime);
            bolt._elapsed = 0f;
            bolt._onHitCallback = onHit;

            if (bolt._renderer != null)
            {
                var block = new MaterialPropertyBlock();
                block.SetColor(GameConstants.BaseColorId, color);
                block.SetColor(GameConstants.ColorId, color);
                bolt._renderer.SetPropertyBlock(block);
            }
        }

        private static CombatProjectile CreateInstance()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "CombatProjectile";
            Destroy(go.GetComponent<Collider>());
            go.transform.localScale = new Vector3(0.16f, 0.16f, 0.72f);

            var rend = go.GetComponent<Renderer>();
            if (_sharedBoltMat == null)
            {
                Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
                _sharedBoltMat = new Material(unlit != null ? unlit : Shader.Find("Sprites/Default"));
                _sharedBoltMat.SetColor("_BaseColor", Color.white);
            }
            rend.sharedMaterial = _sharedBoltMat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var proj = go.AddComponent<CombatProjectile>();
            proj._renderer = rend;
            return proj;
        }

        private void Update()
        {
            if (_released) return;

            float dt = Time.deltaTime;
            _elapsed += dt;
            if (_elapsed >= _lifetime)
            {
                ReleaseToPool();
                return;
            }

            transform.position += _direction * (_speed * dt);

            int count = Physics.OverlapSphereNonAlloc(transform.position, 0.55f, HitBuffer);
            for (int i = 0; i < count; i++)
            {
                Collider col = HitBuffer[i];
                if (col == null) continue;
                if (_owner != null && col.transform.root == _owner.transform.root) continue;
                if (col.transform.root.CompareTag("Player")) continue;

                var dmgTarget = col.GetComponentInParent<IDamageable>();
                var torpTarget = col.GetComponentInParent<ITorporable>();
                if (dmgTarget == null && torpTarget == null) continue;

                Vector3 hitPoint = transform.position;
                if (dmgTarget != null && dmgTarget.IsAlive)
                {
                    var info = new DamageInfo(
                        _damage,
                        _empAmount > 0f ? DamageType.EMP : DamageType.Energy,
                        _owner,
                        hitPoint,
                        _torporDamage,
                        _empAmount,
                        _direction,
                        3.5f);
                    dmgTarget.TakeDamage(info);

                    if (_damage > 0.5f)
                    {
                        FloatingNumberPool.Spawn(hitPoint, $"-{Mathf.RoundToInt(_damage)}", Color.white);
                    }
                }

                if (torpTarget != null && !torpTarget.IsUnconscious && _torporDamage > 0.1f)
                {
                    torpTarget.ApplyTorpor(_torporDamage);
                    FloatingNumberPool.Spawn(
                        hitPoint + Vector3.right * 0.25f,
                        $"+{Mathf.RoundToInt(_torporDamage)} TRP",
                        new Color(0.80f, 0.42f, 1.00f),
                        emphasize: true);
                }

                _onHitCallback?.Invoke(col.transform, _damage);
                ReleaseToPool();
                return;
            }
        }

        private void ReleaseToPool()
        {
            if (_released) return;
            _released = true;
            _pool?.Release(this);
        }
    }
}
