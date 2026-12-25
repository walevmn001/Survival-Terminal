using System;
using SurvivalTerminal.Core;
using SurvivalTerminal.Inventory;
using SurvivalTerminal.Player;
using UnityEngine;

namespace SurvivalTerminal.Building
{
    /// <summary>
    /// Controls Build Mode hologram preview, 2m x 2m snapping, 90-degree rotation,
    /// validity tinting (Cyan = OK, Red = blocked/missing mats), and placement/demolition.
    /// </summary>
    [DisallowMultipleComponent]
    public class BuildPreviewController : MonoBehaviour
    {
        [SerializeField] private GridManager gridManager;
        [SerializeField] private InventorySystem inventory;
        [SerializeField] private PlayerMovementController movement;
        [SerializeField, Min(1.5f)] private float previewForwardDistance = 2.8f;

        private bool _isBuildMode;
        private int _selectedIndex;
        private float _rotationY;
        private GameObject _previewGO;
        private Renderer _previewRenderer;
        private Material _previewMat;
        private Vector3Int _currentCell;
        private bool _canPlaceCurrent;

        public bool IsBuildMode => _isBuildMode;
        public int SelectedIndex => _selectedIndex;
        public BuildableSO SelectedBuildable
        {
            get
            {
                if (gridManager == null || gridManager.Catalog == null || gridManager.Catalog.Length == 0) return null;
                return gridManager.Catalog[Mathf.Clamp(_selectedIndex, 0, gridManager.Catalog.Length - 1)];
            }
        }
        public bool CanPlaceCurrent => _canPlaceCurrent;
        public string LastInvalidReason { get; private set; } = string.Empty;

        public event Action<bool> OnBuildModeChanged;
        public event Action<int> OnSelectedPieceChanged;
        public event Action<string> OnBuildFeedback;

        private void Awake()
        {
            if (gridManager == null)
            {
#if UNITY_6000_0_OR_NEWER
                gridManager = FindFirstObjectByType<GridManager>();
#else
                gridManager = FindObjectOfType<GridManager>();
#endif
            }
            if (inventory == null) inventory = GetComponent<InventorySystem>();
            if (movement == null) movement = GetComponent<PlayerMovementController>();
            CreatePreviewObject();
        }

        private void Update()
        {
#if !ENABLE_INPUT_SYSTEM
            if (Input.GetKeyDown(KeyCode.B))
            {
                ToggleBuildMode();
            }
            if (_isBuildMode)
            {
                if (Input.GetKeyDown(KeyCode.T)) Rotate90();
                if (Input.GetKeyDown(KeyCode.X)) DemolishAtPreview();
            }
#endif

            if (!_isBuildMode || _previewGO == null || gridManager == null)
            {
                return;
            }

            BuildableSO data = SelectedBuildable;
            if (data == null) return;

            Vector3 facing = movement != null ? movement.FacingDirection : Vector3.forward;
            facing.y = 0f;
            if (facing.sqrMagnitude < 0.001f) facing = Vector3.forward;
            facing.Normalize();

            Vector3 targetWorld = transform.position + facing * previewForwardDistance;
            targetWorld.y = 0f;
            _currentCell = gridManager.WorldToCell(targetWorld);
            GridSlotType slot = gridManager.ResolveSlotType(data, _rotationY);

            _previewGO.transform.position = gridManager.GetSlotWorldPosition(_currentCell, slot) + GetPreviewCenterOffset(data.PieceType);
            _previewGO.transform.rotation = Quaternion.Euler(0f, _rotationY, 0f);
            _previewGO.transform.localScale = GetPreviewScale(data.PieceType);

            _canPlaceCurrent = gridManager.CanPlace(data, _currentCell, _rotationY, inventory, out string reason);
            LastInvalidReason = reason;

            if (_previewRenderer != null)
            {
                Color c = _canPlaceCurrent
                    ? new Color(0.13f, 0.90f, 1.00f, 0.45f)
                    : new Color(1.00f, 0.22f, 0.38f, 0.50f);
                var block = new MaterialPropertyBlock();
                block.SetColor(GameConstants.BaseColorId, c);
                block.SetColor(GameConstants.ColorId, c);
                _previewRenderer.SetPropertyBlock(block);
            }
        }

        public void ToggleBuildMode()
        {
            SetBuildMode(!_isBuildMode);
        }

        public void SetBuildMode(bool active)
        {
            _isBuildMode = active;
            if (_previewGO != null) _previewGO.SetActive(active);
            OnBuildModeChanged?.Invoke(active);
            if (active && SelectedBuildable != null)
            {
                OnBuildFeedback?.Invoke($"Chế độ xây: {SelectedBuildable.DisplayName} (Bấm ĐẶT / XOAY)");
            }
        }

        public void SelectPiece(int index)
        {
            if (gridManager == null || gridManager.Catalog == null || gridManager.Catalog.Length == 0) return;
            _selectedIndex = Mathf.Clamp(index, 0, gridManager.Catalog.Length - 1);
            OnSelectedPieceChanged?.Invoke(_selectedIndex);
        }

        public void Rotate90()
        {
            _rotationY = Mathf.Repeat(_rotationY + 90f, 360f);
        }

        public bool ConfirmPlace()
        {
            if (!_isBuildMode || gridManager == null) return false;
            BuildableSO data = SelectedBuildable;
            bool ok = gridManager.TryPlacePiece(data, _currentCell, _rotationY, inventory, out string reason);
            if (!string.IsNullOrEmpty(reason)) OnBuildFeedback?.Invoke(reason);
            return ok;
        }

        public bool DemolishAtPreview()
        {
            if (gridManager == null) return false;
            Vector3 probe = _previewGO != null ? _previewGO.transform.position : transform.position;
            bool ok = gridManager.TryRemoveNearest(probe, 3.2f, inventory, out string reason);
            if (!string.IsNullOrEmpty(reason)) OnBuildFeedback?.Invoke(reason);
            return ok;
        }

        private void CreatePreviewObject()
        {
            _previewGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _previewGO.name = "BuildPreviewHologram";
            Destroy(_previewGO.GetComponent<Collider>());
            _previewRenderer = _previewGO.GetComponent<Renderer>();
            _previewRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            _previewMat = new Material(unlit != null ? unlit : Shader.Find("Sprites/Default"));
            _previewMat.SetColor("_BaseColor", new Color(0.13f, 0.90f, 1.00f, 0.45f));
            _previewMat.SetFloat("_Surface", 1f);
            _previewMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _previewMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _previewMat.SetInt("_ZWrite", 0);
            _previewMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            _previewRenderer.sharedMaterial = _previewMat;
            _previewGO.SetActive(false);
        }

        private static Vector3 GetPreviewScale(BuildPieceType type)
        {
            float cs = GameConstants.GridCellSize;
            float hs = GameConstants.GridHeightStep;
            switch (type)
            {
                case BuildPieceType.Foundation: return new Vector3(cs, 0.28f, cs);
                case BuildPieceType.Wall:
                case BuildPieceType.Doorway: return new Vector3(cs, hs, 0.24f);
                case BuildPieceType.Roof: return new Vector3(cs, 0.16f, cs);
                case BuildPieceType.Ramp: return new Vector3(cs, 1.2f, cs);
                case BuildPieceType.StorageBox: return new Vector3(1.25f, 0.85f, 0.92f);
                case BuildPieceType.RespawnPod: return new Vector3(1.4f, 1.6f, 1.4f);
                default: return Vector3.one;
            }
        }

        private static Vector3 GetPreviewCenterOffset(BuildPieceType type)
        {
            float hs = GameConstants.GridHeightStep;
            switch (type)
            {
                case BuildPieceType.Foundation: return new Vector3(0f, 0.14f, 0f);
                case BuildPieceType.Wall:
                case BuildPieceType.Doorway: return new Vector3(0f, hs * 0.5f, 0f);
                case BuildPieceType.Roof: return new Vector3(0f, 0.08f, 0f);
                case BuildPieceType.Ramp: return new Vector3(0f, 0.6f, 0f);
                case BuildPieceType.StorageBox: return new Vector3(0f, 0.45f, 0f);
                case BuildPieceType.RespawnPod: return new Vector3(0f, 0.8f, 0f);
                default: return Vector3.zero;
            }
        }
    }
}
