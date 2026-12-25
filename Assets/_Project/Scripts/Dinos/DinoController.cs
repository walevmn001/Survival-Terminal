using System;
using System.Collections.Generic;
using SurvivalTerminal.Combat;
using SurvivalTerminal.Core;
using SurvivalTerminal.Inventory;
using SurvivalTerminal.Player;
using SurvivalTerminal.Rendering;
using SurvivalTerminal.World;
using UnityEngine;
using UnityEngine.AI;

namespace SurvivalTerminal.Dinos
{
    public enum DinoAIState
    {
        WildWander = 0,
        WildFlee = 1,
        WildAggro = 2,
        UnconsciousTaming = 3,
        TamedFollow = 4,
        TamedStay = 5,
        TamedCombat = 6,
        Mounted = 7,
        Dead = 8
    }

    public enum DinoStance
    {
        Passive = 0,
        Neutral = 1,
        Aggressive = 2
    }

    /// <summary>
    /// Full 9-state Dino AI controller supporting NavMesh/steering movement, Knockout & Override
    /// taming, Armor Break debuff, Mounting & resource harvesting, and Saddle/ArcCoil augments.
    /// </summary>
    [DisallowMultipleComponent]
    public class DinoController : MonoBehaviour, IDamageable, ITorporable, IInteractable, IMountable
    {
        public static readonly List<DinoController> ActiveDinos = new List<DinoController>();

        [Header("Species & State")]
        [SerializeField] private DinoSpeciesSO species;
        [SerializeField] private string nickname;
        [SerializeField] private int level = 1;
        [SerializeField] private bool startsTamed;

        [Header("Visual References")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private SpriteHitFlash hitFlash;
        [SerializeField] private Transform mountSeat;

        private NavMeshAgent _agent;
        private readonly Collider[] _scanBuffer = new Collider[16];

        private string _instanceId;
        private DinoAIState _state = DinoAIState.WildWander;
        private DinoStance _stance = DinoStance.Neutral;
        private bool _isTamed;
        private bool _hasSaddle;
        private bool _hasArcCoil;

        private float _hp;
        private float _maxHP;
        private float _torpor;
        private float _maxTorpor;
        private float _tamingProgress;
        private float _tamingEfficiency = 1f;
        private float _tamingFedTimer;
        private float _armorBreakTimer;
        private float _attackCooldown;
        private float _skillCooldown;
        private float _wanderTimer;
        private float _bounceTimer;
        private float _deadTimer;

        private Vector3 _homePos;
        private Vector3 _wanderTarget;
        private Transform _combatTarget;
        private Transform _ownerPlayer;
        private PlayerMovementController _riderMovement;
        private HD2DCameraRig _cameraRig;
        private Quaternion _baseVisualRot = Quaternion.identity;
        private Vector3 _baseVisualPos = Vector3.zero;

        public DinoSpeciesSO Species => species;
        public string InstanceId => _instanceId;
        public string DisplayName => !string.IsNullOrEmpty(nickname) ? nickname : (species != null ? species.DisplayName : "Dino");
        public int Level => level;
        public DinoAIState State => _state;
        public DinoStance Stance => _stance;
        public bool IsTamed => _isTamed;
        public bool HasSaddle => _hasSaddle;
        public bool HasArcCoil => _hasArcCoil;

        public float CurrentHP => _hp;
        public float MaxHP => _maxHP;
        public bool IsAlive => _state != DinoAIState.Dead && _hp > 0f;
        public float CurrentTorpor => _torpor;
        public float MaxTorpor => _maxTorpor;
        public bool IsUnconscious => _state == DinoAIState.UnconsciousTaming;
        public float TamingProgress => _tamingProgress;
        public float TamingEfficiency => _tamingEfficiency;
        public float SkillCooldownRemaining => _skillCooldown;
        public float SkillCooldownMax => species != null ? species.ChainSkillCooldown : 7f;
        public bool IsArmorBroken => _armorBreakTimer > 0f;

        public bool IsMounted => _state == DinoAIState.Mounted && _ownerPlayer != null;
        public Transform Rider => IsMounted ? _ownerPlayer : null;
        public Transform MountSeat => mountSeat != null ? mountSeat : transform;
        public Vector3 BarAnchorPos => transform.position + Vector3.up * (species != null ? species.SpriteScale * 1.95f : 2.3f);

        public event Action<DinoController> OnTamedCompleted;
        public event Action<string> OnDinoToast;

        private void Awake()
        {
            _instanceId = $"dino_{Guid.NewGuid():N}".Substring(0, 13);
            _agent = GetComponent<NavMeshAgent>();
            if (visualRoot == null) visualRoot = transform.Find("Visual");
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (hitFlash == null) hitFlash = GetComponentInChildren<SpriteHitFlash>();
            if (visualRoot != null)
            {
                _baseVisualRot = visualRoot.localRotation;
                _baseVisualPos = visualRoot.localPosition;
            }
            if (mountSeat == null)
            {
                var seat = new GameObject("MountSeat");
                seat.transform.SetParent(transform, false);
                seat.transform.localPosition = new Vector3(0f, 1.05f, 0f);
                mountSeat = seat.transform;
            }
            _homePos = transform.position;
        }

        private void Start()
        {
            if (_maxHP <= 0f)
            {
                InitializeStats(species, nickname, level, startsTamed);
            }
            CacheSceneRefs();
        }

        private void OnEnable()
        {
            if (!ActiveDinos.Contains(this)) ActiveDinos.Add(this);
        }

        private void OnDisable()
        {
            ActiveDinos.Remove(this);
        }

        public void InitializeStats(
            DinoSpeciesSO speciesData,
            string customName,
            int dinoLevel,
            bool tamed,
            string existingId = null,
            float overrideHp = -1f,
            bool saddle = false,
            bool arcCoil = false,
            DinoStance stance = DinoStance.Neutral)
        {
            species = speciesData;
            if (!string.IsNullOrEmpty(customName)) nickname = customName;
            if (!string.IsNullOrEmpty(existingId)) _instanceId = existingId;
            level = Mathf.Max(1, dinoLevel);
            _isTamed = tamed;
            _hasSaddle = saddle;
            _hasArcCoil = arcCoil;
            _stance = stance;

            float levelMult = 1f + (level - 1) * 0.12f;
            _maxHP = (species != null ? species.BaseMaxHP : 150f) * levelMult;
            _maxTorpor = (species != null ? species.BaseTorpor : 100f) * (1f + (level - 1) * 0.06f);
            _hp = overrideHp > 0f ? Mathf.Min(overrideHp, _maxHP) : _maxHP;
            _torpor = 0f;

            // Built-in "Player" tag lets PlayerCombatController & projectiles ignore tamed Dinos cleanly.
            gameObject.tag = _isTamed ? "Player" : "Untagged";
            _state = _isTamed ? DinoAIState.TamedFollow : DinoAIState.WildWander;

            if (spriteRenderer != null && species != null && species.Sprite != null)
            {
                spriteRenderer.sprite = species.Sprite;
            }
            if (visualRoot != null && species != null)
            {
                visualRoot.localScale = Vector3.one * species.SpriteScale;
            }

            if (_agent != null && species != null)
            {
                _agent.speed = species.MoveSpeed;
            }
        }

        private void CacheSceneRefs()
        {
            if (_ownerPlayer == null)
            {
                var p = FindFirstObjectByTypeCompat<PlayerMovementController>();
                if (p != null)
                {
                    _ownerPlayer = p.transform;
                    _riderMovement = p;
                }
            }
            if (_cameraRig == null)
            {
                _cameraRig = FindFirstObjectByTypeCompat<HD2DCameraRig>();
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_attackCooldown > 0f) _attackCooldown -= dt;
            if (_skillCooldown > 0f) _skillCooldown -= dt;
            if (_armorBreakTimer > 0f) _armorBreakTimer -= dt;

            if (_state == DinoAIState.Dead)
            {
                _deadTimer -= dt;
                if (visualRoot != null)
                {
                    visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, _baseVisualRot * Quaternion.Euler(0f, 0f, -85f), dt * 6f);
                }
                if (_deadTimer <= 0f) Destroy(gameObject);
                return;
            }

            switch (_state)
            {
                case DinoAIState.WildWander:
                    UpdateWildWander(dt);
                    break;
                case DinoAIState.WildFlee:
                    UpdateWildFlee(dt);
                    break;
                case DinoAIState.WildAggro:
                    UpdateWildAggro(dt);
                    break;
                case DinoAIState.UnconsciousTaming:
                    UpdateUnconsciousTaming(dt);
                    break;
                case DinoAIState.TamedFollow:
                    UpdateTamedFollow(dt);
                    break;
                case DinoAIState.TamedStay:
                    StopMoving();
                    ScanForTamedTarget();
                    break;
                case DinoAIState.TamedCombat:
                    UpdateTamedCombat(dt);
                    break;
                case DinoAIState.Mounted:
                    UpdateMounted(dt);
                    break;
            }

            UpdateVisualOrientation(dt);
        }

        private void UpdateWildWander(float dt)
        {
            if (_torpor > 0f) _torpor = Mathf.Max(0f, _torpor - 2.2f * dt);

            _wanderTimer -= dt;
            if (_wanderTimer <= 0f || (transform.position - _wanderTarget).sqrMagnitude < 1.2f)
            {
                _wanderTimer = UnityEngine.Random.Range(3f, 6.5f);
                Vector2 rnd = UnityEngine.Random.insideUnitCircle * 6.5f;
                _wanderTarget = _homePos + new Vector3(rnd.x, 0f, rnd.y);
            }

            float spd = species != null ? species.MoveSpeed * 0.55f : 2.5f;
            MoveToward(_wanderTarget, spd, dt);

            // Aggressive wild dinos spot player within 7.5m
            if (species != null && species.Temperament == DinoTemperament.Aggressive && _ownerPlayer != null)
            {
                float dSq = (_ownerPlayer.position - transform.position).sqrMagnitude;
                if (dSq <= 7.5f * 7.5f)
                {
                    _combatTarget = _ownerPlayer;
                    _state = DinoAIState.WildAggro;
                }
            }
        }

        private void UpdateWildFlee(float dt)
        {
            if (_ownerPlayer == null) { _state = DinoAIState.WildWander; return; }
            Vector3 away = transform.position - _ownerPlayer.position;
            away.y = 0f;
            if (away.sqrMagnitude > 14f * 14f)
            {
                _state = DinoAIState.WildWander;
                return;
            }
            MoveToward(transform.position + away.normalized * 6f, (species != null ? species.SprintSpeed : 6f), dt);
        }

        private void UpdateWildAggro(float dt)
        {
            if (_combatTarget == null)
            {
                _combatTarget = _ownerPlayer;
            }
            if (_combatTarget == null || (_combatTarget.position - transform.position).sqrMagnitude > 16f * 16f)
            {
                _combatTarget = null;
                _state = DinoAIState.WildWander;
                return;
            }

            Vector3 delta = _combatTarget.position - transform.position;
            delta.y = 0f;
            if (delta.sqrMagnitude > 2.1f * 2.1f)
            {
                MoveToward(_combatTarget.position, species != null ? species.MoveSpeed * 1.15f : 4.8f, dt);
            }
            else if (_attackCooldown <= 0f)
            {
                _attackCooldown = 1.45f;
                var dmg = _combatTarget.GetComponentInParent<IDamageable>();
                if (dmg != null && dmg.IsAlive)
                {
                    float amount = species != null ? species.BaseDamage * 0.7f : 10f;
                    dmg.TakeDamage(new DamageInfo(amount, DamageType.Physical, gameObject, _combatTarget.position));
                    FloatingNumberPool.Spawn(_combatTarget.position + Vector3.up, $"-{Mathf.RoundToInt(amount)}", new Color(1f, 0.35f, 0.45f));
                }
            }
        }

        private void UpdateUnconsciousTaming(float dt)
        {
            StopMoving();
            if (_tamingFedTimer > 0f)
            {
                _tamingFedTimer -= dt;
                float duration = species != null ? species.TamingDurationBase : 16f;
                _tamingProgress = Mathf.Min(100f, _tamingProgress + (100f / duration) * dt);
                if (_tamingProgress >= 100f)
                {
                    CompleteTaming();
                    return;
                }
            }

            // Torpor drains slowly while unconscious
            _torpor = Mathf.Max(0f, _torpor - 1.8f * dt);
            if (_torpor <= 0f)
            {
                _state = DinoAIState.WildWander;
                _tamingProgress = Mathf.Max(0f, _tamingProgress - 25f);
                FloatingNumberPool.Spawn(BarAnchorPos, "TỈNH!", new Color(1f, 0.65f, 0.2f), emphasize: true);
            }
        }

        private void UpdateTamedFollow(float dt)
        {
            if (_ownerPlayer == null) CacheSceneRefs();
            ScanForTamedTarget();
            if (_state == DinoAIState.TamedCombat) return;

            if (_ownerPlayer == null) return;
            Vector3 offsetPos = _ownerPlayer.position - _ownerPlayer.right * 1.8f - _ownerPlayer.forward * 1.2f;
            float distSq = (offsetPos - transform.position).sqrMagnitude;
            if (distSq > 16f * 16f)
            {
                TeleportTo(offsetPos);
            }
            else if (distSq > 2.6f * 2.6f)
            {
                float spd = (species != null ? species.MoveSpeed : 5f) * (distSq > 7f * 7f ? 1.45f : 1.05f);
                MoveToward(offsetPos, spd, dt);
            }
            else
            {
                StopMoving();
            }
        }

        private void UpdateTamedCombat(float dt)
        {
            if (_stance == DinoStance.Passive)
            {
                _combatTarget = null;
                _state = DinoAIState.TamedFollow;
                return;
            }

            if (_combatTarget == null)
            {
                _state = DinoAIState.TamedFollow;
                return;
            }

            var dmg = _combatTarget.GetComponentInParent<IDamageable>();
            if (dmg == null || !dmg.IsAlive || (_combatTarget.position - transform.position).sqrMagnitude > 18f * 18f)
            {
                _combatTarget = null;
                _state = DinoAIState.TamedFollow;
                return;
            }

            Vector3 delta = _combatTarget.position - transform.position;
            delta.y = 0f;
            if (delta.sqrMagnitude > 2.3f * 2.3f)
            {
                MoveToward(_combatTarget.position, species != null ? species.SprintSpeed : 7f, dt);
            }
            else if (_attackCooldown <= 0f)
            {
                _attackCooldown = 1.15f;
                float rawDmg = GetScaledDamage();
                dmg.TakeDamage(new DamageInfo(rawDmg, DamageType.Physical, gameObject, _combatTarget.position));
                FloatingNumberPool.Spawn(_combatTarget.position + Vector3.up, $"-{Mathf.RoundToInt(rawDmg)}", new Color(0.24f, 0.94f, 1.0f));
                if (hitFlash != null) hitFlash.TriggerFlash(0.08f, Color.white);
            }
        }

        private void UpdateMounted(float dt)
        {
            if (_riderMovement == null || _ownerPlayer == null)
            {
                Dismount();
                return;
            }

            Vector2 input = _riderMovement.MoveInput;
            if (input.sqrMagnitude > 0.01f)
            {
                Camera cam = Camera.main;
                Vector3 fwd = cam != null ? Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized : Vector3.forward;
                Vector3 right = cam != null ? Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized : Vector3.right;
                Vector3 moveDir = (fwd * input.y + right * input.x).normalized;
                float speedMult = _hasSaddle ? 1.18f : 1.0f;
                float spd = (_riderMovement.IsSprinting ? (species != null ? species.SprintSpeed : 7.5f) : (species != null ? species.MoveSpeed : 5f)) * speedMult;
                MoveToward(transform.position + moveDir * 2f, spd, dt);

                if (spriteRenderer != null && Mathf.Abs(input.x) > 0.05f)
                {
                    spriteRenderer.flipX = input.x < 0f;
                }
            }
            else
            {
                StopMoving();
            }

            _ownerPlayer.position = MountSeat.position;
        }

        private void ScanForTamedTarget()
        {
            if (_stance == DinoStance.Passive) return;
            float scanRange = _stance == DinoStance.Aggressive ? 10.5f : 0f;
            if (scanRange <= 0f) return;

            int count = Physics.OverlapSphereNonAlloc(transform.position, scanRange, _scanBuffer);
            for (int i = 0; i < count; i++)
            {
                Collider col = _scanBuffer[i];
                if (col == null || col.transform.root.CompareTag("Player")) continue;
                var other = col.GetComponentInParent<DinoController>();
                if (other != null && !other.IsTamed && !other.IsUnconscious && other.IsAlive)
                {
                    _combatTarget = other.transform;
                    _state = DinoAIState.TamedCombat;
                    return;
                }
            }
        }

        public void PerformMountAttack()
        {
            if (!IsMounted || _attackCooldown > 0f) return;
            _attackCooldown = 0.65f;

            Vector3 hitCenter = transform.position + transform.forward * 1.4f + Vector3.up * 0.7f;
            int count = Physics.OverlapSphereNonAlloc(hitCenter, 3.6f, _scanBuffer);
            bool harvestedAny = false;
            var hitSet = new HashSet<Transform>();

            for (int i = 0; i < count; i++)
            {
                Collider col = _scanBuffer[i];
                if (col == null || col.transform.root == transform.root) continue;
                if (!hitSet.Add(col.transform.root)) continue;

                var node = col.GetComponentInParent<ResourceNode>();
                if (node != null && !node.IsDepleted)
                {
                    float mult = (species != null && node.NodeKind == species.PreferredHarvestKind) ? species.HarvestMultiplier : 1.4f;
                    node.Harvest(ToolType.DinoHarvest, mult);
                    harvestedAny = true;
                    continue;
                }

                if (col.transform.root.CompareTag("Player")) continue;
                var dmg = col.GetComponentInParent<IDamageable>();
                if (dmg != null && dmg.IsAlive)
                {
                    float amount = GetScaledDamage() * 1.25f;
                    dmg.TakeDamage(new DamageInfo(amount, DamageType.Physical, gameObject, col.transform.position));
                    FloatingNumberPool.Spawn(col.transform.position + Vector3.up, $"-{Mathf.RoundToInt(amount)}", new Color(1.0f, 0.85f, 0.25f), emphasize: true);
                }
            }

            if (hitFlash != null) hitFlash.TriggerFlash(0.10f, species != null ? species.AccentColor : Color.cyan);
            if (_cameraRig != null) _cameraRig.Shake(harvestedAny ? 0.16f : 0.12f, 0.12f);
        }

        public void TakeDamage(DamageInfo info)
        {
            if (!IsAlive) return;

            float defenseMult = 1f;
            if (_hasSaddle) defenseMult *= 0.75f;
            if (_armorBreakTimer > 0f) defenseMult *= 1.30f;

            float finalDmg = info.amount * defenseMult;
            _hp = Mathf.Max(0f, _hp - finalDmg);

            if (hitFlash != null) hitFlash.TriggerFlash(0.14f, Color.white);

            if (_state == DinoAIState.UnconsciousTaming && !_isTamed)
            {
                _tamingEfficiency = Mathf.Max(0.45f, _tamingEfficiency - 0.08f);
            }
            else if (!_isTamed && info.source != null)
            {
                if (species != null && species.Temperament == DinoTemperament.Passive)
                    _state = DinoAIState.WildFlee;
                else
                {
                    _combatTarget = info.source.transform;
                    _state = DinoAIState.WildAggro;
                }
            }

            if (_hp <= 0f)
            {
                if (IsMounted) Dismount();
                _state = DinoAIState.Dead;
                _deadTimer = 2.5f;
                StopMoving();
                var col = GetComponent<Collider>();
                if (col != null) col.enabled = false;
                FloatingNumberPool.Spawn(BarAnchorPos, "BỊ HẠ!", new Color(1f, 0.25f, 0.35f), emphasize: true);
            }
        }

        public void ApplyTorpor(float amount)
        {
            if (_isTamed || !IsAlive || _state == DinoAIState.UnconsciousTaming || amount <= 0f) return;

            _torpor = Mathf.Min(_maxTorpor, _torpor + amount);
            if (_torpor >= _maxTorpor)
            {
                _state = DinoAIState.UnconsciousTaming;
                _tamingProgress = 0f;
                _tamingFedTimer = 0f;
                StopMoving();
                FloatingNumberPool.Spawn(BarAnchorPos, "GỤC! CHO ĂN", new Color(0.86f, 0.44f, 1.0f), emphasize: true);
                OnDinoToast?.Invoke($"{DisplayName} đã bất tỉnh! Lại gần bấm ACT để cho ăn/Override!");
            }
        }

        public void ApplyArmorBreak(float duration)
        {
            _armorBreakTimer = Mathf.Max(_armorBreakTimer, duration);
            FloatingNumberPool.Spawn(BarAnchorPos, "ARMOR BREAK", new Color(1f, 0.62f, 0.16f), emphasize: true);
        }

        public void ConsumeSkillCooldown(float customCooldown = -1f)
        {
            _skillCooldown = customCooldown > 0f ? customCooldown : SkillCooldownMax;
        }

        public float GetScaledDamage()
        {
            float baseDmg = species != null ? species.BaseDamage : 18f;
            float lvMult = 1f + (level - 1) * 0.10f;
            return baseDmg * lvMult;
        }

        public void CommandFollow() { if (_isTamed && !IsMounted) { _combatTarget = null; _state = DinoAIState.TamedFollow; } }
        public void CommandStay() { if (_isTamed && !IsMounted) { _combatTarget = null; _state = DinoAIState.TamedStay; } }
        public void CommandAttack(Transform target)
        {
            if (_isTamed && !IsMounted && target != null)
            {
                _combatTarget = target;
                _state = DinoAIState.TamedCombat;
            }
        }
        public void SetStance(DinoStance newStance) { _stance = newStance; }
        public bool EquipSaddle() { if (_hasSaddle) return false; _hasSaddle = true; return true; }
        public bool EquipArcCoil() { if (_hasArcCoil) return false; _hasArcCoil = true; return true; }

        public string GetPromptText()
        {
            if (_state == DinoAIState.UnconsciousTaming)
            {
                return $"THUẦN HÓA {DisplayName} ({Mathf.RoundToInt(_tamingProgress)}%)";
            }
            return string.Empty;
        }

        public bool CanInteract(GameObject interactor)
        {
            return _state == DinoAIState.UnconsciousTaming && interactor != null;
        }

        public void Interact(GameObject interactor)
        {
            if (_state != DinoAIState.UnconsciousTaming || interactor == null) return;
            var inv = interactor.GetComponent<InventorySystem>();
            if (inv == null) return;

            // Priority 1: Override Cell (massive instant progress & preserves efficiency)
            ItemDataSO overrideCell = FindItemInInventory(inv, "override_cell");
            if (overrideCell != null && inv.RemoveItem(overrideCell, 1))
            {
                _tamingProgress = Mathf.Min(100f, _tamingProgress + 48f);
                _torpor = Mathf.Min(_maxTorpor, _torpor + 35f);
                _tamingFedTimer = Mathf.Max(_tamingFedTimer, 8f);
                FloatingNumberPool.Spawn(BarAnchorPos, "+48% TAME", new Color(0.24f, 0.94f, 1.0f), emphasize: true);
                if (_tamingProgress >= 100f) CompleteTaming();
                return;
            }

            // Priority 2: Favorite Food (or any food in bag)
            ItemDataSO fav = species != null ? species.FavoriteFood : null;
            if (fav != null && inv.RemoveItem(fav, 1))
            {
                _tamingProgress = Mathf.Min(100f, _tamingProgress + 28f);
                _torpor = Mathf.Min(_maxTorpor, _torpor + 28f);
                _tamingFedTimer = Mathf.Max(_tamingFedTimer, 10f);
                FloatingNumberPool.Spawn(BarAnchorPos, "+28% TAME", new Color(0.24f, 0.94f, 0.62f), emphasize: true);
                if (_tamingProgress >= 100f) CompleteTaming();
                return;
            }

            // Priority 3: Free emergency pulse feed hint
            _tamingFedTimer = Mathf.Max(_tamingFedTimer, 6f);
            _tamingProgress = Mathf.Min(100f, _tamingProgress + 12f);
            _torpor = Mathf.Min(_maxTorpor, _torpor + 12f);
            OnDinoToast?.Invoke($"Cần {(fav != null ? fav.DisplayName : "thức ăn")} hoặc Override Cell để thuần hóa nhanh!");
            if (_tamingProgress >= 100f) CompleteTaming();
        }

        public bool CanMount(GameObject rider)
        {
            return _isTamed && IsAlive && species != null && species.IsMountable && !IsMounted;
        }

        public void Mount(Transform rider)
        {
            if (!_isTamed || !IsAlive || rider == null) return;
            CacheSceneRefs();
            _ownerPlayer = rider;
            _riderMovement = rider.GetComponent<PlayerMovementController>();
            if (_riderMovement != null) _riderMovement.SetMovementLocked(true);

            _state = DinoAIState.Mounted;
            rider.position = MountSeat.position;
            if (_cameraRig != null)
            {
                _cameraRig.Target = transform;
                _cameraRig.AdjustZoom(0.18f);
            }
            OnDinoToast?.Invoke($"Đang cưỡi {DisplayName}! Bấm ATK để farm/tấn công");
        }

        public void Dismount()
        {
            if (!IsMounted) return;
            Vector3 exitPos = transform.position + transform.right * 1.6f;
            exitPos.y = 0f;

            if (_ownerPlayer != null)
            {
                if (_riderMovement != null)
                {
                    _riderMovement.SetMovementLocked(false);
                    _riderMovement.TeleportTo(exitPos);
                }
                else
                {
                    _ownerPlayer.position = exitPos;
                }
            }
            if (_cameraRig != null && _ownerPlayer != null)
            {
                _cameraRig.Target = _ownerPlayer;
                _cameraRig.AdjustZoom(-0.18f);
            }
            _state = DinoAIState.TamedFollow;
        }

        private void CompleteTaming()
        {
            _isTamed = true;
            gameObject.tag = "Player";
            int bonusLevels = Mathf.Max(1, Mathf.RoundToInt(4f * _tamingEfficiency));
            level += bonusLevels;
            _maxHP *= 1f + bonusLevels * 0.08f;
            _hp = _maxHP;
            _torpor = 0f;
            _state = DinoAIState.TamedFollow;

            FloatingNumberPool.Spawn(BarAnchorPos, "TAMED!", new Color(0.24f, 1.0f, 0.62f), emphasize: true);
            OnDinoToast?.Invoke($"Đã thuần hóa {DisplayName} (Lv {level})!");
            OnTamedCompleted?.Invoke(this);
        }

        private void MoveToward(Vector3 destination, float speed, float dt)
        {
            destination.y = 0f;
            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = false;
                _agent.speed = speed;
                _agent.SetDestination(destination);
                _bounceTimer += dt * (speed * 1.8f);
                return;
            }

            Vector3 delta = destination - transform.position;
            delta.y = 0f;
            if (delta.sqrMagnitude > 0.04f)
            {
                Vector3 dir = delta.normalized;
                transform.position += dir * (speed * dt);
                if (spriteRenderer != null && Mathf.Abs(dir.x) > 0.05f)
                {
                    spriteRenderer.flipX = dir.x < 0f;
                }
                _bounceTimer += dt * (speed * 1.8f);
            }
        }

        public void TeleportTo(Vector3 pos)
        {
            pos.y = 0f;
            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                _agent.Warp(pos);
            }
            else
            {
                transform.position = pos;
            }
        }

        private void StopMoving()
        {
            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = true;
            }
        }

        private void UpdateVisualOrientation(float dt)
        {
            if (visualRoot == null) return;

            if (_state == DinoAIState.UnconsciousTaming)
            {
                visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, _baseVisualRot * Quaternion.Euler(0f, 0f, -72f), dt * 6f);
                return;
            }

            visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, _baseVisualRot, dt * 8f);
            float hop = Mathf.Abs(Mathf.Sin(_bounceTimer)) * 0.08f;
            if (_agent != null && _agent.isOnNavMesh && _agent.velocity.sqrMagnitude < 0.05f) hop = 0f;
            visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, _baseVisualPos + Vector3.up * hop, dt * 12f);

            if (spriteRenderer != null && _agent != null && _agent.isOnNavMesh && Mathf.Abs(_agent.velocity.x) > 0.2f)
            {
                spriteRenderer.flipX = _agent.velocity.x < 0f;
            }
        }

        private static ItemDataSO FindItemInInventory(InventorySystem inv, string id)
        {
            for (int i = 0; i < inv.SlotCount; i++)
            {
                InventorySlot slot = inv.GetSlot(i);
                if (!slot.IsEmpty && slot.item.Id == id) return slot.item;
            }
            return null;
        }

        private static T FindFirstObjectByTypeCompat<T>() where T : UnityEngine.Object
        {
#if UNITY_6000_0_OR_NEWER
            return FindFirstObjectByType<T>();
#else
            return FindObjectOfType<T>();
#endif
        }
    }
}
