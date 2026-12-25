using System;
using System.Collections;
using System.Collections.Generic;
using SurvivalTerminal.Core;
using SurvivalTerminal.Inventory;
using Unity.AI.Navigation;
using UnityEngine;

namespace SurvivalTerminal.Building
{
    public readonly struct GridSlotKey : IEquatable<GridSlotKey>
    {
        public readonly Vector3Int coord;
        public readonly GridSlotType slot;

        public GridSlotKey(Vector3Int coord, GridSlotType slot)
        {
            this.coord = coord;
            this.slot = slot;
        }

        public bool Equals(GridSlotKey other) => coord == other.coord && slot == other.slot;
        public override bool Equals(object obj) => obj is GridSlotKey other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(coord, (int)slot);
    }

    /// <summary>
    /// Snap-to-grid 2m x 2m building registry managing piece placement, composite 3D geometry,
    /// ingredient consumption, demolition refunds, save/restore, and deferred NavMesh updates.
    /// </summary>
    [DisallowMultipleComponent]
    public class GridManager : MonoBehaviour
    {
        [Header("Catalog & Materials")]
        [SerializeField] private BuildableSO[] catalog;
        [SerializeField] private Material scrapWoodMaterial;
        [SerializeField] private Material cyanAccentMaterial;
        [SerializeField] private NavMeshSurface navMeshSurface;

        private readonly Dictionary<GridSlotKey, BuildingPiece> _pieces = new Dictionary<GridSlotKey, BuildingPiece>();
        private Transform _structuresRoot;
        private bool _navRebuildPending;

        public BuildableSO[] Catalog => catalog;
        public int PieceCount => _pieces.Count;
        public event Action<string> OnBuildToast;

        private void Awake()
        {
            var rootGO = GameObject.Find("PlacedStructures");
            if (rootGO == null) rootGO = new GameObject("PlacedStructures");
            _structuresRoot = rootGO.transform;

            if (navMeshSurface == null)
            {
#if UNITY_6000_0_OR_NEWER
                navMeshSurface = FindFirstObjectByType<NavMeshSurface>();
#else
                navMeshSurface = FindObjectOfType<NavMeshSurface>();
#endif
            }
        }

        public BuildableSO FindById(string buildId)
        {
            if (catalog == null) return null;
            for (int i = 0; i < catalog.Length; i++)
            {
                if (catalog[i] != null && catalog[i].BuildId == buildId) return catalog[i];
            }
            return null;
        }

        public Vector3Int WorldToCell(Vector3 worldPos)
        {
            float cs = GameConstants.GridCellSize;
            float hs = GameConstants.GridHeightStep;
            return new Vector3Int(
                Mathf.RoundToInt(worldPos.x / cs),
                Mathf.Max(0, Mathf.FloorToInt((worldPos.y + 0.1f) / hs)),
                Mathf.RoundToInt(worldPos.z / cs));
        }

        public GridSlotType ResolveSlotType(BuildableSO data, float rotationY)
        {
            if (data == null) return GridSlotType.Foundation;
            if (data.PieceType == BuildPieceType.Wall || data.PieceType == BuildPieceType.Doorway)
            {
                int dir = Mathf.RoundToInt(Mathf.Repeat(rotationY, 360f) / 90f) % 4;
                switch (dir)
                {
                    case 0: return GridSlotType.WallNorth;
                    case 1: return GridSlotType.WallEast;
                    case 2: return GridSlotType.WallSouth;
                    default: return GridSlotType.WallWest;
                }
            }
            return data.BaseSlotType;
        }

        public Vector3 GetSlotWorldPosition(Vector3Int cell, GridSlotType slot)
        {
            float cs = GameConstants.GridCellSize;
            float hs = GameConstants.GridHeightStep;
            float half = cs * 0.5f;
            Vector3 center = new Vector3(cell.x * cs, cell.y * hs, cell.z * cs);

            switch (slot)
            {
                case GridSlotType.WallNorth: return center + new Vector3(0f, 0f, half);
                case GridSlotType.WallEast: return center + new Vector3(half, 0f, 0f);
                case GridSlotType.WallSouth: return center + new Vector3(0f, 0f, -half);
                case GridSlotType.WallWest: return center + new Vector3(-half, 0f, 0f);
                case GridSlotType.Roof: return center + new Vector3(0f, hs, 0f);
                default: return center;
            }
        }

        public bool CanPlace(BuildableSO data, Vector3Int cell, float rotY, InventorySystem inv, out string reason)
        {
            reason = string.Empty;
            if (data == null) { reason = "Cấu kiện lỗi"; return false; }

            GridSlotType slot = ResolveSlotType(data, rotY);
            var key = new GridSlotKey(cell, slot);
            if (_pieces.ContainsKey(key))
            {
                reason = "Ô lưới đã có cấu kiện";
                return false;
            }

            if (inv != null && data.Ingredients != null)
            {
                for (int i = 0; i < data.Ingredients.Length; i++)
                {
                    var ing = data.Ingredients[i];
                    if (ing.item == null || ing.amount <= 0) continue;
                    int have = inv.GetItemCount(ing.item);
                    if (have < ing.amount)
                    {
                        reason = $"Thiếu {ing.item.ShortCode} ({have}/{ing.amount})";
                        return false;
                    }
                }
            }
            return true;
        }

        public bool TryPlacePiece(BuildableSO data, Vector3Int cell, float rotY, InventorySystem inv, out string reason)
        {
            if (!CanPlace(data, cell, rotY, inv, out reason)) return false;

            if (inv != null && data.Ingredients != null)
            {
                for (int i = 0; i < data.Ingredients.Length; i++)
                {
                    var ing = data.Ingredients[i];
                    if (ing.item == null || ing.amount <= 0) continue;
                    if (!inv.RemoveItem(ing.item, ing.amount))
                    {
                        reason = $"Thiếu {ing.item.DisplayName}";
                        return false;
                    }
                }
            }

            GridSlotType slot = ResolveSlotType(data, rotY);
            SpawnPieceInternal(data, cell, slot, rotY, data.MaxHP, null);
            ScheduleNavRebuild();
            reason = $"Đã xây {data.DisplayName}!";
            OnBuildToast?.Invoke(reason);
            return true;
        }

        public BuildingPiece PlacePieceFromSave(
            string buildId,
            Vector3Int cell,
            GridSlotType slot,
            float rotY,
            float hp,
            List<StoredItemRecord> storedItems)
        {
            BuildableSO data = FindById(buildId);
            if (data == null) return null;
            var key = new GridSlotKey(cell, slot);
            if (_pieces.ContainsKey(key)) return _pieces[key];
            return SpawnPieceInternal(data, cell, slot, rotY, hp, storedItems);
        }

        public bool TryRemoveNearest(Vector3 worldPos, float maxDistance, InventorySystem refundTo, out string reason)
        {
            reason = "Không có cấu kiện để phá";
            BuildingPiece closest = null;
            GridSlotKey closestKey = default;
            float bestDistSq = maxDistance * maxDistance;

            foreach (var kv in _pieces)
            {
                if (kv.Value == null) continue;
                float dSq = (kv.Value.transform.position - worldPos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    closest = kv.Value;
                    closestKey = kv.Key;
                }
            }

            if (closest == null) return false;

            string label = closest.Buildable != null ? closest.Buildable.DisplayName : "cấu kiện";
            if (refundTo != null && closest.Buildable != null && closest.Buildable.Ingredients != null)
            {
                for (int i = 0; i < closest.Buildable.Ingredients.Length; i++)
                {
                    var ing = closest.Buildable.Ingredients[i];
                    if (ing.item == null || ing.amount <= 0) continue;
                    int refund = Mathf.Max(1, ing.amount / 2);
                    refundTo.AddItem(ing.item, refund);
                }
            }

            _pieces.Remove(closestKey);
            Destroy(closest.gameObject);
            ScheduleNavRebuild();
            reason = $"Đã phá {label} (hoàn 50% nguyên liệu)";
            OnBuildToast?.Invoke(reason);
            return true;
        }

        public void ClearAllPieces()
        {
            foreach (var kv in _pieces)
            {
                if (kv.Value != null) Destroy(kv.Value.gameObject);
            }
            _pieces.Clear();
        }

        public List<BuildingPiece> ExportAllPieces()
        {
            var list = new List<BuildingPiece>(_pieces.Count);
            foreach (var kv in _pieces)
            {
                if (kv.Value != null) list.Add(kv.Value);
            }
            return list;
        }

        private BuildingPiece SpawnPieceInternal(
            BuildableSO data,
            Vector3Int cell,
            GridSlotType slot,
            float rotY,
            float hp,
            List<StoredItemRecord> storedItems)
        {
            if (_structuresRoot == null)
            {
                var rootGO = new GameObject("PlacedStructures");
                _structuresRoot = rootGO.transform;
            }

            var go = new GameObject($"Struct_{data.BuildId}_{cell.x}_{cell.y}_{cell.z}_{slot}");
            go.transform.SetParent(_structuresRoot);
            go.transform.position = GetSlotWorldPosition(cell, slot);
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Transform doorLeaf = null;
            Collider doorCol = null;
            BuildVisualGeometry(go.transform, data.PieceType, ref doorLeaf, ref doorCol);

            var piece = go.AddComponent<BuildingPiece>();
            piece.Initialize(data, cell, slot, rotY, hp, doorLeaf, doorCol);
            piece.RestoreStoredItems(storedItems);
            piece.OnStructureToast += msg => OnBuildToast?.Invoke(msg);

            _pieces[new GridSlotKey(cell, slot)] = piece;
            return piece;
        }

        private void BuildVisualGeometry(Transform parent, BuildPieceType type, ref Transform doorLeaf, ref Collider doorCol)
        {
            float cs = GameConstants.GridCellSize;
            float hs = GameConstants.GridHeightStep;

            switch (type)
            {
                case BuildPieceType.Foundation:
                    CreateBox("Slab", parent, new Vector3(0f, 0.14f, 0f), new Vector3(cs, 0.28f, cs), Vector3.zero, scrapWoodMaterial, true);
                    break;

                case BuildPieceType.Wall:
                    CreateBox("WallPanel", parent, new Vector3(0f, hs * 0.5f, 0f), new Vector3(cs, hs, 0.22f), Vector3.zero, scrapWoodMaterial, true);
                    break;

                case BuildPieceType.Doorway:
                    CreateBox("PostL", parent, new Vector3(-0.72f, hs * 0.5f, 0f), new Vector3(0.56f, hs, 0.24f), Vector3.zero, scrapWoodMaterial, true);
                    CreateBox("PostR", parent, new Vector3(0.72f, hs * 0.5f, 0f), new Vector3(0.56f, hs, 0.24f), Vector3.zero, scrapWoodMaterial, true);
                    CreateBox("Lintel", parent, new Vector3(0f, hs - 0.30f, 0f), new Vector3(cs, 0.60f, 0.24f), Vector3.zero, scrapWoodMaterial, true);

                    var pivot = new GameObject("DoorPivot");
                    pivot.transform.SetParent(parent, false);
                    pivot.transform.localPosition = new Vector3(-0.44f, 0f, 0f);
                    var leaf = CreateBox("DoorLeaf", pivot.transform, new Vector3(0.44f, 0.95f, 0f), new Vector3(0.86f, 1.88f, 0.12f), Vector3.zero, cyanAccentMaterial != null ? cyanAccentMaterial : scrapWoodMaterial, true);
                    doorLeaf = pivot.transform;
                    doorCol = leaf.GetComponent<Collider>();
                    break;

                case BuildPieceType.Roof:
                    CreateBox("RoofSlab", parent, new Vector3(0f, 0.08f, 0f), new Vector3(cs + 0.08f, 0.16f, cs + 0.08f), Vector3.zero, scrapWoodMaterial, true);
                    break;

                case BuildPieceType.Ramp:
                    CreateBox("RampSlope", parent, new Vector3(0f, hs * 0.42f, 0f), new Vector3(cs, 0.22f, cs * 1.48f), new Vector3(-38f, 0f, 0f), scrapWoodMaterial, true);
                    break;

                case BuildPieceType.StorageBox:
                    CreateBox("CrateBody", parent, new Vector3(0f, 0.48f, 0f), new Vector3(1.25f, 0.85f, 0.92f), Vector3.zero, scrapWoodMaterial, true);
                    CreateBox("CrateLED", parent, new Vector3(0f, 0.68f, -0.47f), new Vector3(0.55f, 0.12f, 0.06f), Vector3.zero, cyanAccentMaterial, false);
                    break;

                case BuildPieceType.RespawnPod:
                    CreateBox("PodBase", parent, new Vector3(0f, 0.28f, 0f), new Vector3(1.4f, 0.56f, 1.4f), Vector3.zero, scrapWoodMaterial, true);
                    CreateBox("PodCore", parent, new Vector3(0f, 1.05f, 0f), new Vector3(0.68f, 1.15f, 0.68f), Vector3.zero, cyanAccentMaterial, true);
                    var lightGO = new GameObject("PodLight");
                    lightGO.transform.SetParent(parent, false);
                    lightGO.transform.localPosition = new Vector3(0f, 1.5f, 0f);
                    var pl = lightGO.AddComponent<Light>();
                    pl.type = LightType.Point;
                    pl.color = new Color(0.14f, 0.92f, 1.00f);
                    pl.range = 6.5f;
                    pl.intensity = 3.5f;
                    pl.shadows = LightShadows.None;
                    break;
            }
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Vector3 euler, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            if (!keepCollider) Destroy(go.GetComponent<Collider>());
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private void ScheduleNavRebuild()
        {
            if (navMeshSurface == null || _navRebuildPending) return;
            _navRebuildPending = true;
            StartCoroutine(RebuildNavNextFrame());
        }

        private IEnumerator RebuildNavNextFrame()
        {
            yield return null;
            _navRebuildPending = false;
            if (navMeshSurface != null)
            {
                navMeshSurface.BuildNavMesh();
            }
        }
    }
}
