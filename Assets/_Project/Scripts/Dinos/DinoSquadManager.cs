using System;
using System.Collections.Generic;
using SurvivalTerminal.Inventory;
using SurvivalTerminal.Rendering;
using UnityEngine;
using UnityEngine.AI;

namespace SurvivalTerminal.Dinos
{
    /// <summary>
    /// Tracks all tamed dinosaurs, the 2-slot Active Squad (Q/E Chain Skills), whistle commands,
    /// mount/dismount (R), saddle/augment equipping, and spawning from saved JSON records.
    /// </summary>
    [DisallowMultipleComponent]
    public class DinoSquadManager : MonoBehaviour
    {
        [Header("Species Catalog & Assets")]
        [SerializeField] private DinoSpeciesSO[] speciesCatalog;
        [SerializeField] private Material hd2dSpriteMaterial;

        private readonly List<DinoController> _allTamed = new List<DinoController>();
        private readonly DinoController[] _activeSquad = new DinoController[2];
        private DinoStance _globalStance = DinoStance.Neutral;
        private DinoController _mountedDino;

        public IReadOnlyList<DinoController> AllTamedDinos => _allTamed;
        public DinoStance GlobalStance => _globalStance;
        public DinoController MountedDino => _mountedDino != null && _mountedDino.IsMounted ? _mountedDino : null;
        public bool IsPlayerMounted => MountedDino != null;

        public event Action OnSquadChanged;
        public event Action<string> OnSquadToast;

        private void Start()
        {
            // Discover pre-placed starter tamed dinos & listen to wild dino taming events.
            var dinos = DinoController.ActiveDinos;
            for (int i = 0; i < dinos.Count; i++)
            {
                DinoController d = dinos[i];
                if (d == null) continue;
                HookDino(d);
                if (d.IsTamed) RegisterTamedDino(d, silent: true);
            }
            OnSquadChanged?.Invoke();
        }

        private void Update()
        {
#if !ENABLE_INPUT_SYSTEM
            if (Input.GetKeyDown(KeyCode.R))
            {
                ToggleMountNearest();
            }
#endif
        }

        public DinoController GetSquadMember(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _activeSquad.Length) return null;
            DinoController d = _activeSquad[slotIndex];
            if (d == null || !d.IsAlive) return null;
            return d;
        }

        public DinoSpeciesSO FindSpeciesById(string id)
        {
            if (speciesCatalog == null) return null;
            for (int i = 0; i < speciesCatalog.Length; i++)
            {
                if (speciesCatalog[i] != null && speciesCatalog[i].SpeciesId == id) return speciesCatalog[i];
            }
            return null;
        }

        public void HookDino(DinoController dino)
        {
            if (dino == null) return;
            dino.OnTamedCompleted -= HandleDinoTamed;
            dino.OnTamedCompleted += HandleDinoTamed;
            dino.OnDinoToast -= ForwardToast;
            dino.OnDinoToast += ForwardToast;
        }

        private void HandleDinoTamed(DinoController dino)
        {
            RegisterTamedDino(dino, silent: false);
        }

        private void ForwardToast(string msg)
        {
            OnSquadToast?.Invoke(msg);
        }

        public void RegisterTamedDino(DinoController dino, bool silent = false)
        {
            if (dino == null || !dino.IsTamed) return;
            HookDino(dino);
            if (!_allTamed.Contains(dino))
            {
                _allTamed.Add(dino);
            }

            // Fill empty Active Squad slot automatically
            bool inSquad = _activeSquad[0] == dino || _activeSquad[1] == dino;
            if (!inSquad)
            {
                for (int i = 0; i < _activeSquad.Length; i++)
                {
                    if (_activeSquad[i] == null || !_activeSquad[i].IsAlive)
                    {
                        _activeSquad[i] = dino;
                        break;
                    }
                }
            }

            if (!silent)
            {
                OnSquadToast?.Invoke($"{dino.DisplayName} đã gia nhập đội hình!");
            }
            OnSquadChanged?.Invoke();
        }

        public void CommandFollowAll()
        {
            CleanupDead();
            for (int i = 0; i < _allTamed.Count; i++) _allTamed[i].CommandFollow();
            OnSquadToast?.Invoke("Lệnh đội hình: FOLLOW ME");
        }

        public void CommandStayAll()
        {
            CleanupDead();
            for (int i = 0; i < _allTamed.Count; i++) _allTamed[i].CommandStay();
            OnSquadToast?.Invoke("Lệnh đội hình: STAY");
        }

        public void CommandAttackNearest()
        {
            CleanupDead();
            DinoController target = FindNearestWildDino(transform.position, 20f);
            if (target == null)
            {
                OnSquadToast?.Invoke("Không thấy thú hoang gần đây!");
                return;
            }
            for (int i = 0; i < _allTamed.Count; i++) _allTamed[i].CommandAttack(target.transform);
            OnSquadToast?.Invoke($"Tấn công {target.DisplayName}!");
        }

        public void CycleStance()
        {
            _globalStance = (DinoStance)(((int)_globalStance + 1) % 3);
            CleanupDead();
            for (int i = 0; i < _allTamed.Count; i++) _allTamed[i].SetStance(_globalStance);
            OnSquadToast?.Invoke($"Thái độ thú: {_globalStance}");
        }

        public void ToggleMountNearest()
        {
            if (IsPlayerMounted)
            {
                _mountedDino.Dismount();
                _mountedDino = null;
                OnSquadChanged?.Invoke();
                return;
            }

            CleanupDead();
            DinoController best = null;
            float bestDistSq = 6.5f * 6.5f;
            for (int i = 0; i < _allTamed.Count; i++)
            {
                DinoController d = _allTamed[i];
                if (d == null || !d.CanMount(gameObject)) continue;
                float dSq = (d.transform.position - transform.position).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = d;
                }
            }

            if (best == null)
            {
                OnSquadToast?.Invoke("Lại gần thú đã thuần hóa để cưỡi!");
                return;
            }

            _mountedDino = best;
            best.Mount(transform);
            OnSquadChanged?.Invoke();
        }

        public bool EquipAugmentOrSaddle(ItemDataSO item, out string message)
        {
            message = "Không có thú đồng hành nào!";
            if (item == null) return false;
            CleanupDead();
            if (_allTamed.Count == 0) return false;

            DinoController target = MountedDino != null ? MountedDino : GetSquadMember(0);
            if (target == null) target = _allTamed[0];

            if (item.Id == "dino_saddle")
            {
                if (target.EquipSaddle())
                {
                    message = $"Đã lắp Yên Bọc Thép cho {target.DisplayName} (+25% giáp, +18% tốc độ)!";
                    return true;
                }
                message = $"{target.DisplayName} đã có Yên rồi!";
                return false;
            }

            if (item.Id == "augment_coil")
            {
                if (target.EquipArcCoil())
                {
                    message = $"Đã lắp Arc Coil cho {target.DisplayName} (+45% sát thương Chain Skill)!";
                    return true;
                }
                message = $"{target.DisplayName} đã có Arc Coil rồi!";
                return false;
            }

            message = "Vật phẩm không phải phụ kiện thú";
            return false;
        }

        public DinoController SpawnSavedTamedDino(
            string speciesId,
            string nickname,
            int level,
            Vector3 position,
            float hp,
            DinoStance stance,
            bool hasSaddle,
            bool hasArcCoil,
            int squadSlot)
        {
            DinoSpeciesSO spec = FindSpeciesById(speciesId);
            if (spec == null) return null;

            var go = new GameObject($"Tamed_{spec.SpeciesId}_{nickname}");
            go.transform.position = position;

            var col = go.AddComponent<CapsuleCollider>();
            col.radius = 0.72f;
            col.height = 1.6f;
            col.center = new Vector3(0f, 0.8f, 0f);

            var agent = go.AddComponent<NavMeshAgent>();
            agent.speed = spec.MoveSpeed;
            agent.angularSpeed = 240f;
            agent.radius = 0.55f;
            agent.stoppingDistance = 1.6f;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = Vector3.one * spec.SpriteScale;
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = spec.Sprite;
            if (hd2dSpriteMaterial != null) sr.sharedMaterial = hd2dSpriteMaterial;
            visual.AddComponent<HD2DBillboard>();
            visual.AddComponent<HD2DSpriteShadowSetup>();
            visual.AddComponent<SpriteHitFlash>();

            var dino = go.AddComponent<DinoController>();
            dino.InitializeStats(spec, nickname, level, true, null, hp, hasSaddle, hasArcCoil, stance);
            RegisterTamedDino(dino, silent: true);

            if (squadSlot >= 0 && squadSlot < _activeSquad.Length)
            {
                _activeSquad[squadSlot] = dino;
            }
            return dino;
        }

        public void ClearAllTamedDinos()
        {
            if (IsPlayerMounted) ToggleMountNearest();
            for (int i = _allTamed.Count - 1; i >= 0; i--)
            {
                if (_allTamed[i] != null) Destroy(_allTamed[i].gameObject);
            }
            _allTamed.Clear();
            _activeSquad[0] = null;
            _activeSquad[1] = null;
            OnSquadChanged?.Invoke();
        }

        public int GetSquadSlotOf(DinoController dino)
        {
            if (_activeSquad[0] == dino) return 0;
            if (_activeSquad[1] == dino) return 1;
            return -1;
        }

        private void CleanupDead()
        {
            for (int i = _allTamed.Count - 1; i >= 0; i--)
            {
                if (_allTamed[i] == null || !_allTamed[i].IsAlive) _allTamed.RemoveAt(i);
            }
        }

        private static DinoController FindNearestWildDino(Vector3 origin, float maxDist)
        {
            DinoController best = null;
            float bestDistSq = maxDist * maxDist;
            var list = DinoController.ActiveDinos;
            for (int i = 0; i < list.Count; i++)
            {
                DinoController d = list[i];
                if (d == null || d.IsTamed || !d.IsAlive) continue;
                float dSq = (d.transform.position - origin).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = d;
                }
            }
            return best;
        }
    }
}
