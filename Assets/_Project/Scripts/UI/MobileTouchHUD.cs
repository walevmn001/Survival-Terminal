using System.Collections.Generic;
using SurvivalTerminal.Building;
using SurvivalTerminal.Combat;
using SurvivalTerminal.Dinos;
using SurvivalTerminal.Inventory;
using SurvivalTerminal.Player;
using SurvivalTerminal.Rendering;
using SurvivalTerminal.Save;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SurvivalTerminal.UI
{
    /// <summary>
    /// Complete runtime-generated sci-fi mobile HUD covering Milestones M0–M3:
    /// Vitals, Hotbar (1-6), Build Mode strip, Chain Gauge, SquadHUD (Q/E + Whistle/Mount),
    /// dual ATK + ACT pad, Toast feed, WorldStatusOverlayUI, and Inventory/Crafting modal.
    /// </summary>
    [DisallowMultipleComponent]
    public class MobileTouchHUD : MonoBehaviour
    {
        private class HotbarSlotView
        {
            public Image border;
            public Image icon;
            public Text count;
        }

        private class SquadCardView
        {
            public GameObject go;
            public Image bg;
            public Image hpFill;
            public Text nameText;
            public Text skillText;
        }

        private class ToastEntry
        {
            public Text text;
            public float remaining;
        }

        [Header("Scene References (auto-resolved if empty)")]
        [SerializeField] private PlayerMovementController playerMovement;
        [SerializeField] private PlayerVitals playerVitals;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private PlayerCombatController playerCombat;
        [SerializeField] private InventorySystem inventory;
        [SerializeField] private CraftingSystem crafting;
        [SerializeField] private GridManager gridManager;
        [SerializeField] private BuildPreviewController buildPreview;
        [SerializeField] private DinoSquadManager squadManager;
        [SerializeField] private ChainSkillManager chainManager;
        [SerializeField] private SaveManager saveManager;
        [SerializeField] private DayNightCycleController dayNight;
        [SerializeField] private HD2DCameraRig cameraRig;
        [SerializeField] private SpriteHitFlash[] flashTargets;

        private readonly float[] _timePresets = { 17.8f, 23.0f, 6.2f, 12.5f };
        private int _presetIndex;
        private bool _sprintActive;

        private CanvasScaler _canvasScaler;
        private RectTransform _safeAreaRoot;
        private RectTransform _topControlsRect;
        private RectTransform _squadRect;
        private RectTransform _hotbarContainerRect;
        private RectTransform _buildStripRect;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;
        private Font _font;
        private Sprite _circleSprite;
        private Sprite _roundedSprite;

        // Top-left vitals widgets
        private Text _phaseLabel;
        private Text _weightLabel;
        private Image _hpFill;
        private Image _hpCapOverlay;
        private Image _staminaFill;
        private Image _hungerFill;
        private Image _hydrationFill;
        private Image _radFill;
        private Text _hpValText;
        private Text _radValText;

        // Top-right controls
        private Text _fpsLabel;
        private Text _pauseBtnLabel;
        private Image _buildTopBtnImg;

        // Right-side SquadHUD
        private readonly SquadCardView[] _squadCards = new SquadCardView[2];
        private Text _stanceBtnLabel;
        private Text _mountBtnLabel;

        // Bottom-center Hotbar, Chain Gauge, Context Prompt & Build Strip
        private GameObject _hotbarContainerObj;
        private GameObject _buildStripObj;
        private RectTransform _promptPill;
        private Text _promptLabel;
        private Image _chainFill;
        private Text _chainLabel;
        private readonly HotbarSlotView[] _hotbarViews = new HotbarSlotView[InventorySystem.HotbarSize];
        private readonly List<Image> _buildPieceBtnImages = new List<Image>();

        // Bottom-right action pad
        private Text _atkBtnLabel;
        private Text _actBtnLabel;
        private Image _actBtnImage;
        private Text _runBtnLabel;
        private Image _runBtnImage;

        // Toast notifications, world overlay & modal
        private RectTransform _toastContainer;
        private readonly List<ToastEntry> _toasts = new List<ToastEntry>();
        private InventoryCraftingPanelUI _modalUI;
        private WorldStatusOverlayUI _worldOverlay;

        private float _fpsTimer;
        private int _fpsFrames;

        private void Awake()
        {
            ResolveReferences();
            EnsureEventSystem();
            _font = SurvivalUIPrimitives.LoadBuiltinFont();
            _circleSprite = SurvivalUIPrimitives.CreateCircleSprite(64);
            _roundedSprite = SurvivalUIPrimitives.CreateRoundedSprite(32, 8);
            BuildHUD();
            ApplySafeArea();
        }

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void Start()
        {
            RefreshHotbar();
            RefreshSquadHUD();
            ShowToast("M1–M3 Ready: ATK đánh/gây mê · BUILD xây nhà · R/MNT cưỡi thú · Q/Thẻ thú Chain!");
        }

        private void Update()
        {
            if (Screen.safeArea != _lastSafeArea ||
                Screen.width != _lastScreenSize.x ||
                Screen.height != _lastScreenSize.y)
            {
                ApplySafeArea();
            }

            UpdateFpsAndClock();
            UpdateVitalsBars();
            UpdateContextPrompt();
            UpdateChainGauge();
            UpdateSquadHUDLive();
            UpdateToasts();
        }

        private void ResolveReferences()
        {
#if UNITY_6000_0_OR_NEWER
            if (playerMovement == null) playerMovement = FindFirstObjectByType<PlayerMovementController>();
            if (playerVitals == null) playerVitals = FindFirstObjectByType<PlayerVitals>();
            if (playerInteractor == null) playerInteractor = FindFirstObjectByType<PlayerInteractor>();
            if (playerCombat == null) playerCombat = FindFirstObjectByType<PlayerCombatController>();
            if (inventory == null) inventory = FindFirstObjectByType<InventorySystem>();
            if (crafting == null) crafting = FindFirstObjectByType<CraftingSystem>();
            if (gridManager == null) gridManager = FindFirstObjectByType<GridManager>();
            if (buildPreview == null) buildPreview = FindFirstObjectByType<BuildPreviewController>();
            if (squadManager == null) squadManager = FindFirstObjectByType<DinoSquadManager>();
            if (chainManager == null) chainManager = FindFirstObjectByType<ChainSkillManager>();
            if (saveManager == null) saveManager = FindFirstObjectByType<SaveManager>();
            if (dayNight == null) dayNight = FindFirstObjectByType<DayNightCycleController>();
            if (cameraRig == null) cameraRig = FindFirstObjectByType<HD2DCameraRig>();
            if (flashTargets == null || flashTargets.Length == 0)
                flashTargets = FindObjectsByType<SpriteHitFlash>(FindObjectsSortMode.None);
#else
            if (playerMovement == null) playerMovement = FindObjectOfType<PlayerMovementController>();
            if (playerVitals == null) playerVitals = FindObjectOfType<PlayerVitals>();
            if (playerInteractor == null) playerInteractor = FindObjectOfType<PlayerInteractor>();
            if (playerCombat == null) playerCombat = FindObjectOfType<PlayerCombatController>();
            if (inventory == null) inventory = FindObjectOfType<InventorySystem>();
            if (crafting == null) crafting = FindObjectOfType<CraftingSystem>();
            if (gridManager == null) gridManager = FindObjectOfType<GridManager>();
            if (buildPreview == null) buildPreview = FindObjectOfType<BuildPreviewController>();
            if (squadManager == null) squadManager = FindObjectOfType<DinoSquadManager>();
            if (chainManager == null) chainManager = FindObjectOfType<ChainSkillManager>();
            if (saveManager == null) saveManager = FindObjectOfType<SaveManager>();
            if (dayNight == null) dayNight = FindObjectOfType<DayNightCycleController>();
            if (cameraRig == null) cameraRig = FindObjectOfType<HD2DCameraRig>();
            if (flashTargets == null || flashTargets.Length == 0)
                flashTargets = FindObjectsOfType<SpriteHitFlash>();
#endif
        }

        private void SubscribeEvents()
        {
            if (inventory != null)
            {
                inventory.OnInventoryChanged += RefreshHotbar;
                inventory.OnHotbarSelectionChanged += HandleHotbarSelectionChanged;
                inventory.OnItemAdded += HandleItemAdded;
            }
            if (playerVitals != null) playerVitals.OnStatusAlert += ShowToast;
            if (playerInteractor != null)
            {
                playerInteractor.OnOpenCraftingRequested += HandleOpenCraftingRequested;
                playerInteractor.OnToggleInventoryRequested += ToggleModal;
                playerInteractor.OnFeedbackMessage += ShowToast;
            }
            if (playerCombat != null) playerCombat.OnCombatMessage += ShowToast;
            if (gridManager != null) gridManager.OnBuildToast += ShowToast;
            if (buildPreview != null)
            {
                buildPreview.OnBuildModeChanged += HandleBuildModeChanged;
                buildPreview.OnSelectedPieceChanged += HandleBuildPieceSelected;
                buildPreview.OnBuildFeedback += ShowToast;
            }
            if (squadManager != null)
            {
                squadManager.OnSquadChanged += RefreshSquadHUD;
                squadManager.OnSquadToast += ShowToast;
            }
            if (chainManager != null) chainManager.OnChainToast += ShowToast;
            if (saveManager != null) saveManager.OnSaveToast += ShowToast;
            if (_modalUI != null) _modalUI.OnToast += ShowToast;
        }

        private void UnsubscribeEvents()
        {
            if (inventory != null)
            {
                inventory.OnInventoryChanged -= RefreshHotbar;
                inventory.OnHotbarSelectionChanged -= HandleHotbarSelectionChanged;
                inventory.OnItemAdded -= HandleItemAdded;
            }
            if (playerVitals != null) playerVitals.OnStatusAlert -= ShowToast;
            if (playerInteractor != null)
            {
                playerInteractor.OnOpenCraftingRequested -= HandleOpenCraftingRequested;
                playerInteractor.OnToggleInventoryRequested -= ToggleModal;
                playerInteractor.OnFeedbackMessage -= ShowToast;
            }
            if (playerCombat != null) playerCombat.OnCombatMessage -= ShowToast;
            if (gridManager != null) gridManager.OnBuildToast -= ShowToast;
            if (buildPreview != null)
            {
                buildPreview.OnBuildModeChanged -= HandleBuildModeChanged;
                buildPreview.OnSelectedPieceChanged -= HandleBuildPieceSelected;
                buildPreview.OnBuildFeedback -= ShowToast;
            }
            if (squadManager != null)
            {
                squadManager.OnSquadChanged -= RefreshSquadHUD;
                squadManager.OnSquadToast -= ShowToast;
            }
            if (chainManager != null) chainManager.OnChainToast -= ShowToast;
            if (saveManager != null) saveManager.OnSaveToast -= ShowToast;
            if (_modalUI != null) _modalUI.OnToast -= ShowToast;
        }

        private static void EnsureEventSystem()
        {
#if UNITY_6000_0_OR_NEWER
            EventSystem existing = FindFirstObjectByType<EventSystem>();
#else
            EventSystem existing = FindObjectOfType<EventSystem>();
#endif
            if (existing != null) return;
            var esGO = new GameObject("EventSystem");
            esGO.AddComponent<EventSystem>();
            esGO.AddComponent<StandaloneInputModule>();
        }

        private void BuildHUD()
        {
            var canvasGO = new GameObject("MobileTouchHUD_Canvas");
            canvasGO.transform.SetParent(transform, false);

            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            _canvasScaler = canvasGO.AddComponent<CanvasScaler>();
            _canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _canvasScaler.referenceResolution = new Vector2(1280f, 720f);
            _canvasScaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();

            // World-space projected overlay layer (behind HUD buttons, hosts damage numbers & HP/Torpor bars)
            var worldLayerGO = new GameObject("WorldStatusLayer", typeof(RectTransform));
            worldLayerGO.transform.SetParent(canvasGO.transform, false);
            var worldLayerRect = worldLayerGO.GetComponent<RectTransform>();
            SurvivalUIPrimitives.Stretch(worldLayerRect);
            _worldOverlay = worldLayerGO.AddComponent<WorldStatusOverlayUI>();
            _worldOverlay.Initialize(worldLayerRect, _font);

            var safeGO = new GameObject("SafeAreaRoot", typeof(RectTransform));
            safeGO.transform.SetParent(canvasGO.transform, false);
            _safeAreaRoot = safeGO.GetComponent<RectTransform>();
            SurvivalUIPrimitives.Stretch(_safeAreaRoot);

            BuildVitalsPanel(_safeAreaRoot);
            BuildTopControls(_safeAreaRoot);
            BuildSquadPanel(_safeAreaRoot);
            BuildToastFeed(_safeAreaRoot);
            BuildJoystick(_safeAreaRoot);
            BuildHotbarAndChainGauge(_safeAreaRoot);
            BuildBuildStrip(_safeAreaRoot);
            BuildActionPad(_safeAreaRoot);

            var modalGO = new GameObject("InventoryCraftingPanel");
            modalGO.transform.SetParent(transform, false);
            _modalUI = modalGO.AddComponent<InventoryCraftingPanelUI>();
            _modalUI.Initialize(_safeAreaRoot, _font, _roundedSprite, inventory, crafting, playerInteractor, playerVitals);
        }

        private void BuildVitalsPanel(RectTransform parent)
        {
            RectTransform panel = SurvivalUIPrimitives.CreatePanel(
                "VitalsPanel", parent, _roundedSprite,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -12f), new Vector2(286f, 126f), SurvivalUIPrimitives.PanelBg);

            _phaseLabel = SurvivalUIPrimitives.CreateText(
                "Phase", panel, _font, "DAY 1 · 17:48 · Dusk", 11, FontStyle.Bold,
                SurvivalUIPrimitives.BorderCyan, TextAnchor.MiddleLeft);
            SurvivalUIPrimitives.SetRect(_phaseLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0.7f, 1f), new Vector2(12f, -23f), new Vector2(0f, -4f));

            _weightLabel = SurvivalUIPrimitives.CreateText(
                "Weight", panel, _font, "0/120kg", 10, FontStyle.Bold,
                SurvivalUIPrimitives.AccentYellow, TextAnchor.MiddleRight);
            SurvivalUIPrimitives.SetRect(_weightLabel.rectTransform, new Vector2(0.62f, 1f), new Vector2(1f, 1f), new Vector2(0f, -23f), new Vector2(-10f, -4f));

            _hpFill = CreateVitalBar(panel, "HP", -29f, SurvivalUIPrimitives.AccentGreen, out _hpValText, out _hpCapOverlay);
            _staminaFill = CreateVitalBar(panel, "STM", -48f, SurvivalUIPrimitives.BorderCyan, out _, out _);
            _hungerFill = CreateVitalBar(panel, "HGR", -67f, SurvivalUIPrimitives.AccentOrange, out _, out _);
            _hydrationFill = CreateVitalBar(panel, "HYD", -86f, new Color(0.24f, 0.72f, 1.00f, 0.95f), out _, out _);
            _radFill = CreateVitalBar(panel, "RAD", -105f, SurvivalUIPrimitives.AccentMagenta, out _radValText, out _);
        }

        private Image CreateVitalBar(RectTransform parent, string code, float topOffset, Color fillColor, out Text rightText, out Image capOverlay)
        {
            var lbl = SurvivalUIPrimitives.CreateText($"Lbl_{code}", parent, _font, code, 10, FontStyle.Bold, SurvivalUIPrimitives.TextMuted, TextAnchor.MiddleLeft);
            SurvivalUIPrimitives.SetRect(lbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, topOffset - 13f), new Vector2(44f, topOffset));

            RectTransform track = SurvivalUIPrimitives.CreatePanel(
                $"Track_{code}", parent, _roundedSprite,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(14f, topOffset - 2f), new Vector2(-102f, 10f), new Color(0.08f, 0.12f, 0.18f, 0.95f));

            var fillGO = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGO.transform.SetParent(track, false);
            var fillImg = fillGO.GetComponent<Image>();
            fillImg.color = fillColor;
            fillImg.raycastTarget = false;
            SurvivalUIPrimitives.Stretch(fillImg.rectTransform);

            capOverlay = null;
            if (code == "HP")
            {
                var capGO = new GameObject("RadCap", typeof(RectTransform), typeof(Image));
                capGO.transform.SetParent(track, false);
                capOverlay = capGO.GetComponent<Image>();
                capOverlay.color = new Color(0.96f, 0.20f, 0.56f, 0.55f);
                capOverlay.raycastTarget = false;
                capOverlay.rectTransform.anchorMin = new Vector2(1f, 0f);
                capOverlay.rectTransform.anchorMax = new Vector2(1f, 1f);
                capOverlay.rectTransform.offsetMin = Vector2.zero;
                capOverlay.rectTransform.offsetMax = Vector2.zero;
            }

            rightText = SurvivalUIPrimitives.CreateText($"Val_{code}", parent, _font, string.Empty, 10, FontStyle.Bold, SurvivalUIPrimitives.TextLight, TextAnchor.MiddleRight);
            SurvivalUIPrimitives.SetRect(rightText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-44f, topOffset - 13f), new Vector2(-10f, topOffset));
            return fillImg;
        }

        private void BuildTopControls(RectTransform parent)
        {
            var rightBar = new GameObject("TopControls", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            rightBar.transform.SetParent(parent, false);
            var rightRect = rightBar.GetComponent<RectTransform>();
            _topControlsRect = rightRect;
            rightRect.anchorMin = new Vector2(1f, 1f);
            rightRect.anchorMax = new Vector2(1f, 1f);
            rightRect.pivot = new Vector2(1f, 1f);
            rightRect.anchoredPosition = new Vector2(-16f, -12f);
            rightRect.sizeDelta = new Vector2(560f, 44f);

            var layout = rightBar.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 5f;
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            RectTransform fpsChip = SurvivalUIPrimitives.CreatePanel("FPSChip", rightRect, _roundedSprite, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(70f, 40f), SurvivalUIPrimitives.PanelBg);
            _fpsLabel = SurvivalUIPrimitives.CreateText("FPS", fpsChip, _font, "-- FPS", 11, FontStyle.Bold, SurvivalUIPrimitives.TextMuted, TextAnchor.MiddleCenter);
            SurvivalUIPrimitives.Stretch(_fpsLabel.rectTransform);

            SurvivalUIPrimitives.CreateButton("TimeBtn", rightRect, _roundedSprite, true, _font, "TIME", 11, new Vector2(56f, 40f),
                SurvivalUIPrimitives.PanelBg, SurvivalUIPrimitives.TextLight, () =>
                {
                    if (dayNight == null) return;
                    _presetIndex = (_presetIndex + 1) % _timePresets.Length;
                    dayNight.SetTimeOfDay(_timePresets[_presetIndex]);
                }, out _, out _);

            SurvivalUIPrimitives.CreateButton("PauseBtn", rightRect, _roundedSprite, true, _font, "PAUSE", 11, new Vector2(62f, 40f),
                SurvivalUIPrimitives.PanelBg, SurvivalUIPrimitives.TextLight, () =>
                {
                    if (dayNight == null) return;
                    dayNight.TogglePause();
                    if (_pauseBtnLabel != null) _pauseBtnLabel.text = dayNight.IsPaused ? "PLAY" : "PAUSE";
                }, out _pauseBtnLabel, out _);

            SurvivalUIPrimitives.CreateButton("ZoomOutBtn", rightRect, _roundedSprite, true, _font, "-", 16, new Vector2(38f, 40f),
                SurvivalUIPrimitives.PanelBg, SurvivalUIPrimitives.TextLight, () =>
                {
                    if (cameraRig != null) cameraRig.AdjustZoom(0.12f);
                }, out _, out _);

            SurvivalUIPrimitives.CreateButton("ZoomInBtn", rightRect, _roundedSprite, true, _font, "+", 16, new Vector2(38f, 40f),
                SurvivalUIPrimitives.PanelBg, SurvivalUIPrimitives.TextLight, () =>
                {
                    if (cameraRig != null) cameraRig.AdjustZoom(-0.12f);
                }, out _, out _);

            SurvivalUIPrimitives.CreateButton("SaveBtn", rightRect, _roundedSprite, true, _font, "SAVE", 11, new Vector2(58f, 40f),
                new Color(0.12f, 0.42f, 0.34f, 0.92f), SurvivalUIPrimitives.AccentGreen, () =>
                {
                    if (saveManager != null) saveManager.SaveGame();
                }, out _, out _);

            SurvivalUIPrimitives.CreateButton("BuildTopBtn", rightRect, _roundedSprite, true, _font, "BUILD", 11, new Vector2(64f, 40f),
                SurvivalUIPrimitives.SlotBg, SurvivalUIPrimitives.AccentOrange, () =>
                {
                    if (buildPreview != null) buildPreview.ToggleBuildMode();
                }, out _, out _buildTopBtnImg);

            SurvivalUIPrimitives.CreateButton("TopBagBtn", rightRect, _roundedSprite, true, _font, "BAG", 11, new Vector2(58f, 40f),
                SurvivalUIPrimitives.BorderCyan, SurvivalUIPrimitives.TextDark, ToggleModal, out _, out _);
        }

        private void BuildSquadPanel(RectTransform parent)
        {
            var box = new GameObject("SquadHUD", typeof(RectTransform), typeof(VerticalLayoutGroup));
            box.transform.SetParent(parent, false);
            var boxRect = box.GetComponent<RectTransform>();
            _squadRect = boxRect;
            boxRect.anchorMin = new Vector2(1f, 1f);
            boxRect.anchorMax = new Vector2(1f, 1f);
            boxRect.pivot = new Vector2(1f, 1f);
            boxRect.anchoredPosition = new Vector2(-16f, -64f);
            boxRect.sizeDelta = new Vector2(218f, 152f);

            var v = box.GetComponent<VerticalLayoutGroup>();
            v.spacing = 5f;
            v.childControlWidth = true;
            v.childControlHeight = false;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;

            for (int i = 0; i < 2; i++)
            {
                int slotIdx = i;
                var cardGO = new GameObject($"SquadCard_{i}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                cardGO.transform.SetParent(boxRect, false);
                cardGO.GetComponent<LayoutElement>().preferredHeight = 48f;
                var bg = cardGO.GetComponent<Image>();
                bg.sprite = _roundedSprite;
                bg.type = Image.Type.Sliced;
                bg.color = SurvivalUIPrimitives.PanelBg;

                cardGO.GetComponent<Button>().onClick.AddListener(() =>
                {
                    if (chainManager != null) chainManager.TriggerSquadSkill(slotIdx);
                });

                var nameTxt = SurvivalUIPrimitives.CreateText("Name", cardGO.GetComponent<RectTransform>(), _font, $"[{(i == 0 ? "Q" : "E")}] TRỐNG", 11, FontStyle.Bold, SurvivalUIPrimitives.BorderCyan, TextAnchor.UpperLeft);
                SurvivalUIPrimitives.SetRect(nameTxt.rectTransform, new Vector2(0f, 0.45f), new Vector2(1f, 1f), new Vector2(9f, 0f), new Vector2(-8f, -4f));

                var skillTxt = SurvivalUIPrimitives.CreateText("Skill", cardGO.GetComponent<RectTransform>(), _font, "Thuần hóa thêm thú", 9, FontStyle.Bold, SurvivalUIPrimitives.TextMuted, TextAnchor.LowerLeft);
                SurvivalUIPrimitives.SetRect(skillTxt.rectTransform, new Vector2(0f, 0.16f), new Vector2(1f, 0.56f), new Vector2(9f, 2f), new Vector2(-8f, 0f));

                var hpTrack = new GameObject("HP", typeof(RectTransform), typeof(Image));
                hpTrack.transform.SetParent(cardGO.transform, false);
                hpTrack.GetComponent<Image>().color = new Color(0.08f, 0.12f, 0.18f, 0.9f);
                hpTrack.GetComponent<Image>().raycastTarget = false;
                SurvivalUIPrimitives.SetRect(hpTrack.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(8f, 4f), new Vector2(-8f, 9f));

                var hpFillGO = new GameObject("Fill", typeof(RectTransform), typeof(Image));
                hpFillGO.transform.SetParent(hpTrack.transform, false);
                var hpFill = hpFillGO.GetComponent<Image>();
                hpFill.color = SurvivalUIPrimitives.AccentGreen;
                hpFill.raycastTarget = false;
                SurvivalUIPrimitives.Stretch(hpFill.rectTransform);

                _squadCards[i] = new SquadCardView { go = cardGO, bg = bg, hpFill = hpFill, nameText = nameTxt, skillText = skillTxt };
            }

            // Compact Whistle & Mount row
            var cmdRow = new GameObject("WhistleRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            cmdRow.transform.SetParent(boxRect, false);
            cmdRow.GetComponent<LayoutElement>().preferredHeight = 32f;
            var h = cmdRow.GetComponent<HorizontalLayoutGroup>();
            h.spacing = 4f;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;

            var cmdRect = cmdRow.GetComponent<RectTransform>();
            SurvivalUIPrimitives.CreateButton("FlwBtn", cmdRect, _roundedSprite, true, _font, "FLW", 10, Vector2.zero, SurvivalUIPrimitives.SlotBg, SurvivalUIPrimitives.TextLight, () => { if (squadManager != null) squadManager.CommandFollowAll(); }, out _, out _);
            SurvivalUIPrimitives.CreateButton("StyBtn", cmdRect, _roundedSprite, true, _font, "STY", 10, Vector2.zero, SurvivalUIPrimitives.SlotBg, SurvivalUIPrimitives.TextLight, () => { if (squadManager != null) squadManager.CommandStayAll(); }, out _, out _);
            SurvivalUIPrimitives.CreateButton("AtkCmdBtn", cmdRect, _roundedSprite, true, _font, "ATK", 10, Vector2.zero, new Color(0.45f, 0.16f, 0.22f, 0.92f), SurvivalUIPrimitives.TextLight, () => { if (squadManager != null) squadManager.CommandAttackNearest(); }, out _, out _);
            SurvivalUIPrimitives.CreateButton("StnBtn", cmdRect, _roundedSprite, true, _font, "NEU", 10, Vector2.zero, SurvivalUIPrimitives.SlotBg, SurvivalUIPrimitives.AccentYellow, () => { if (squadManager != null) { squadManager.CycleStance(); RefreshSquadHUD(); } }, out _stanceBtnLabel, out _);
            SurvivalUIPrimitives.CreateButton("MntBtn", cmdRect, _roundedSprite, true, _font, "MNT", 10, Vector2.zero, new Color(0.12f, 0.44f, 0.56f, 0.94f), SurvivalUIPrimitives.BorderCyan, () => { if (squadManager != null) squadManager.ToggleMountNearest(); }, out _mountBtnLabel, out _);
        }

        private void BuildToastFeed(RectTransform parent)
        {
            var go = new GameObject("ToastFeed", typeof(RectTransform), typeof(VerticalLayoutGroup));
            go.transform.SetParent(parent, false);
            _toastContainer = go.GetComponent<RectTransform>();
            _toastContainer.anchorMin = new Vector2(0.5f, 1f);
            _toastContainer.anchorMax = new Vector2(0.5f, 1f);
            _toastContainer.pivot = new Vector2(0.5f, 1f);
            _toastContainer.anchoredPosition = new Vector2(0f, -62f);
            _toastContainer.sizeDelta = new Vector2(440f, 108f);

            var v = go.GetComponent<VerticalLayoutGroup>();
            v.spacing = 3f;
            v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = true;
            v.childControlHeight = false;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
        }

        private void BuildJoystick(RectTransform parent)
        {
            var bgGO = new GameObject("VirtualJoystick", typeof(RectTransform), typeof(Image));
            bgGO.transform.SetParent(parent, false);
            var bgRect = bgGO.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.zero;
            bgRect.pivot = Vector2.zero;
            bgRect.anchoredPosition = new Vector2(24f, 22f);
            bgRect.sizeDelta = new Vector2(166f, 166f);

            var bgImg = bgGO.GetComponent<Image>();
            bgImg.sprite = _circleSprite;
            bgImg.color = new Color(0.08f, 0.14f, 0.22f, 0.52f);

            var knobGO = new GameObject("Knob", typeof(RectTransform), typeof(Image));
            knobGO.transform.SetParent(bgRect, false);
            var knobRect = knobGO.GetComponent<RectTransform>();
            knobRect.anchorMin = new Vector2(0.5f, 0.5f);
            knobRect.anchorMax = new Vector2(0.5f, 0.5f);
            knobRect.pivot = new Vector2(0.5f, 0.5f);
            knobRect.anchoredPosition = Vector2.zero;
            knobRect.sizeDelta = new Vector2(64f, 64f);

            var knobImg = knobGO.GetComponent<Image>();
            knobImg.sprite = _circleSprite;
            knobImg.color = new Color(0.13f, 0.90f, 1.00f, 0.80f);
            knobImg.raycastTarget = false;

            var joystick = bgGO.AddComponent<VirtualJoystickUI>();
            joystick.Configure(bgRect, knobRect, 60f);
            joystick.OnValueChanged += v =>
            {
                if (playerMovement != null) playerMovement.SetVirtualMoveInput(v);
            };
        }

        private void BuildHotbarAndChainGauge(RectTransform parent)
        {
            var container = new GameObject("HotbarContainer", typeof(RectTransform));
            container.transform.SetParent(parent, false);
            _hotbarContainerObj = container;
            var cRect = container.GetComponent<RectTransform>();
            _hotbarContainerRect = cRect;
            cRect.anchorMin = new Vector2(0.5f, 0f);
            cRect.anchorMax = new Vector2(0.5f, 0f);
            cRect.pivot = new Vector2(0.5f, 0f);
            cRect.anchoredPosition = new Vector2(-10f, 14f);
            cRect.sizeDelta = new Vector2(444f, 126f);

            // Context prompt pill
            _promptPill = SurvivalUIPrimitives.CreatePanel("ContextPrompt", cRect, _roundedSprite,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(360f, 28f), new Color(0.04f, 0.09f, 0.14f, 0.92f));
            _promptPill.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                if (playerInteractor != null) playerInteractor.TriggerPrimaryAction();
            });
            _promptLabel = SurvivalUIPrimitives.CreateText("PromptText", _promptPill, _font, string.Empty, 11, FontStyle.Bold, SurvivalUIPrimitives.BorderCyan, TextAnchor.MiddleCenter);
            SurvivalUIPrimitives.Stretch(_promptLabel.rectTransform);
            _promptPill.gameObject.SetActive(false);

            // Glowing Chain Gauge bar
            RectTransform chainTrack = SurvivalUIPrimitives.CreatePanel("ChainGauge", cRect, _roundedSprite,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 76f), new Vector2(320f, 14f), new Color(0.06f, 0.10f, 0.16f, 0.92f));
            var chainFillGO = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            chainFillGO.transform.SetParent(chainTrack, false);
            _chainFill = chainFillGO.GetComponent<Image>();
            _chainFill.color = SurvivalUIPrimitives.BorderCyan;
            _chainFill.raycastTarget = false;
            SurvivalUIPrimitives.Stretch(_chainFill.rectTransform);
            _chainFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            _chainLabel = SurvivalUIPrimitives.CreateText("ChainLbl", chainTrack, _font, "CHAIN 0%", 9, FontStyle.Bold, SurvivalUIPrimitives.TextLight, TextAnchor.MiddleCenter);
            SurvivalUIPrimitives.Stretch(_chainLabel.rectTransform);

            // 6-slot hotbar strip
            var bar = SurvivalUIPrimitives.CreatePanel("HotbarStrip", cRect, _roundedSprite,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                Vector2.zero, new Vector2(444f, 70f), SurvivalUIPrimitives.PanelBg);

            var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(7, 7, 5, 5);
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            for (int i = 0; i < InventorySystem.HotbarSize; i++)
            {
                int slotIdx = i;
                var slotGO = new GameObject($"Hotbar_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
                slotGO.transform.SetParent(bar, false);
                var sRect = slotGO.GetComponent<RectTransform>();
                sRect.sizeDelta = new Vector2(66f, 58f);
                var border = slotGO.GetComponent<Image>();
                border.sprite = _roundedSprite;
                border.type = Image.Type.Sliced;
                border.color = SurvivalUIPrimitives.SlotBg;
                slotGO.GetComponent<Button>().onClick.AddListener(() => OnHotbarSlotTapped(slotIdx));

                var iconGO = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGO.transform.SetParent(sRect, false);
                var iconImg = iconGO.GetComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                SurvivalUIPrimitives.SetRect(iconImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-20f, -17f), new Vector2(20f, 23f));

                var num = SurvivalUIPrimitives.CreateText("Num", sRect, _font, (i + 1).ToString(), 9, FontStyle.Bold, SurvivalUIPrimitives.TextMuted, TextAnchor.UpperLeft);
                SurvivalUIPrimitives.SetRect(num.rectTransform, Vector2.zero, Vector2.one, new Vector2(5f, 2f), new Vector2(-3f, -2f));
                var cnt = SurvivalUIPrimitives.CreateText("Count", sRect, _font, string.Empty, 11, FontStyle.Bold, SurvivalUIPrimitives.TextLight, TextAnchor.LowerRight);
                SurvivalUIPrimitives.SetRect(cnt.rectTransform, Vector2.zero, Vector2.one, new Vector2(3f, 2f), new Vector2(-5f, -3f));

                _hotbarViews[i] = new HotbarSlotView { border = border, icon = iconImg, count = cnt };
            }
        }

        private void BuildBuildStrip(RectTransform parent)
        {
            var strip = SurvivalUIPrimitives.CreatePanel("BuildModeStrip", parent, _roundedSprite,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-10f, 14f), new Vector2(610f, 74f), SurvivalUIPrimitives.PanelDark);
            _buildStripRect = strip;
            _buildStripObj = strip.gameObject;

            var layout = strip.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.spacing = 5f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            _buildPieceBtnImages.Clear();
            if (gridManager != null && gridManager.Catalog != null)
            {
                for (int i = 0; i < gridManager.Catalog.Length; i++)
                {
                    int idx = i;
                    BuildableSO b = gridManager.Catalog[i];
                    if (b == null) continue;
                    SurvivalUIPrimitives.CreateButton($"Bld_{b.BuildId}", strip, _roundedSprite, true, _font, b.ShortLabel, 10, new Vector2(58f, 56f),
                        i == 0 ? SurvivalUIPrimitives.BorderCyan : SurvivalUIPrimitives.SlotBg,
                        SurvivalUIPrimitives.TextLight, () => { if (buildPreview != null) buildPreview.SelectPiece(idx); }, out _, out Image btnImg);
                    _buildPieceBtnImages.Add(btnImg);
                }
            }

            SurvivalUIPrimitives.CreateButton("RotBtn", strip, _roundedSprite, true, _font, "XOAY", 10, new Vector2(52f, 56f),
                SurvivalUIPrimitives.AccentOrange, SurvivalUIPrimitives.TextDark, () => { if (buildPreview != null) buildPreview.Rotate90(); }, out _, out _);
            SurvivalUIPrimitives.CreateButton("DelBtn", strip, _roundedSprite, true, _font, "PHÁ", 10, new Vector2(46f, 56f),
                SurvivalUIPrimitives.AccentRed, SurvivalUIPrimitives.TextLight, () => { if (buildPreview != null) buildPreview.DemolishAtPreview(); }, out _, out _);
            SurvivalUIPrimitives.CreateButton("ExitBldBtn", strip, _roundedSprite, true, _font, "XONG", 10, new Vector2(50f, 56f),
                SurvivalUIPrimitives.SlotBg, SurvivalUIPrimitives.BorderCyan, () => { if (buildPreview != null) buildPreview.SetBuildMode(false); }, out _, out _);

            _buildStripObj.SetActive(false);
        }

        private void BuildActionPad(RectTransform parent)
        {
            var padGO = new GameObject("ActionPad", typeof(RectTransform));
            padGO.transform.SetParent(parent, false);
            var padRect = padGO.GetComponent<RectTransform>();
            padRect.anchorMin = new Vector2(1f, 0f);
            padRect.anchorMax = new Vector2(1f, 0f);
            padRect.pivot = new Vector2(1f, 0f);
            padRect.anchoredPosition = new Vector2(-20f, 18f);
            padRect.sizeDelta = new Vector2(290f, 210f);

            // Primary Combat / Mount Attack button
            var atkBtn = SurvivalUIPrimitives.CreateButton("AtkBtn", padRect, _circleSprite, false, _font, "ATK", 17,
                new Vector2(106f, 106f), SurvivalUIPrimitives.AccentRed, SurvivalUIPrimitives.TextLight,
                OnAtkButtonClicked, out _atkBtnLabel, out _);
            AnchorBottomLeft(atkBtn.GetComponent<RectTransform>(), new Vector2(178f, 4f));

            // Context Interact / Harvest / Tame / Place Build button
            var actBtn = SurvivalUIPrimitives.CreateButton("ActBtn", padRect, _circleSprite, false, _font, "ACT", 14,
                new Vector2(88f, 88f), SurvivalUIPrimitives.AccentOrange, SurvivalUIPrimitives.TextDark,
                () => { if (playerInteractor != null) playerInteractor.TriggerPrimaryAction(); }, out _actBtnLabel, out _actBtnImage);
            AnchorBottomLeft(actBtn.GetComponent<RectTransform>(), new Vector2(180f, 118f));

            // Dodge roll
            var dodgeBtn = SurvivalUIPrimitives.CreateButton("DodgeBtn", padRect, _circleSprite, false, _font, "DODGE", 12,
                new Vector2(82f, 82f), SurvivalUIPrimitives.BorderCyan, SurvivalUIPrimitives.TextDark,
                () => { if (playerMovement != null) playerMovement.TriggerDodge(); }, out _, out _);
            AnchorBottomLeft(dodgeBtn.GetComponent<RectTransform>(), new Vector2(82f, 10f));

            // Run toggle
            var runBtn = SurvivalUIPrimitives.CreateButton("RunBtn", padRect, _circleSprite, false, _font, "RUN", 11,
                new Vector2(68f, 68f), SurvivalUIPrimitives.PanelBg, SurvivalUIPrimitives.TextLight,
                () =>
                {
                    _sprintActive = !_sprintActive;
                    if (playerMovement != null) playerMovement.SetVirtualSprint(_sprintActive);
                    if (_runBtnLabel != null) _runBtnLabel.text = _sprintActive ? "RUN\nON" : "RUN";
                    if (_runBtnImage != null) _runBtnImage.color = _sprintActive ? SurvivalUIPrimitives.AccentOrange : SurvivalUIPrimitives.PanelBg;
                }, out _runBtnLabel, out _runBtnImage);
            AnchorBottomLeft(runBtn.GetComponent<RectTransform>(), new Vector2(8f, 18f));
        }

        private void OnAtkButtonClicked()
        {
            if (squadManager != null && squadManager.IsPlayerMounted)
            {
                squadManager.MountedDino.PerformMountAttack();
                return;
            }
            if (playerCombat != null)
            {
                playerCombat.TriggerAttack();
            }
        }

        private void OnHotbarSlotTapped(int slotIndex)
        {
            if (inventory == null) return;
            bool alreadySelected = inventory.SelectedHotbarIndex == slotIndex;
            inventory.SelectHotbarSlot(slotIndex);

            if (alreadySelected && playerInteractor != null)
            {
                ItemDataSO item = inventory.GetSlot(slotIndex).item;
                if (item != null && (item.IsConsumable || item.IsPlaceableStation || item.Category == ItemCategory.Augment))
                {
                    playerInteractor.TryUseSlot(slotIndex);
                }
            }
            RefreshHotbar();
        }

        private void RefreshHotbar()
        {
            if (inventory == null) return;
            int selected = inventory.SelectedHotbarIndex;
            for (int i = 0; i < _hotbarViews.Length; i++)
            {
                HotbarSlotView view = _hotbarViews[i];
                if (view == null) continue;
                InventorySlot slot = inventory.GetSlot(i);
                bool hasItem = !slot.IsEmpty;
                view.icon.enabled = hasItem && slot.item.Icon != null;
                if (hasItem) view.icon.sprite = slot.item.Icon;
                view.count.text = hasItem && slot.count > 1 ? slot.count.ToString() : string.Empty;
                view.border.color = i == selected ? new Color(0.13f, 0.68f, 0.84f, 0.94f) : SurvivalUIPrimitives.SlotBg;
            }
        }

        private void RefreshSquadHUD()
        {
            if (_stanceBtnLabel != null && squadManager != null)
            {
                string st = squadManager.GlobalStance.ToString();
                _stanceBtnLabel.text = st.Substring(0, Mathf.Min(3, st.Length)).ToUpperInvariant();
            }
            if (_mountBtnLabel != null && squadManager != null)
            {
                _mountBtnLabel.text = squadManager.IsPlayerMounted ? "EXIT" : "MNT";
            }
            if (_atkBtnLabel != null && squadManager != null)
            {
                _atkBtnLabel.text = squadManager.IsPlayerMounted ? "RAM" : "ATK";
            }
            UpdateSquadHUDLive();
        }

        private void UpdateSquadHUDLive()
        {
            if (squadManager == null) return;
            for (int i = 0; i < 2; i++)
            {
                SquadCardView cv = _squadCards[i];
                if (cv == null) continue;
                DinoController d = squadManager.GetSquadMember(i);
                if (d == null)
                {
                    cv.nameText.text = $"[{(i == 0 ? "Q" : "E")}] TRỐNG";
                    cv.skillText.text = "Thuần hóa thêm thú";
                    cv.hpFill.rectTransform.anchorMax = new Vector2(0f, 1f);
                    cv.bg.color = SurvivalUIPrimitives.PanelBg;
                    continue;
                }

                cv.nameText.text = $"[{(i == 0 ? "Q" : "E")}] {d.DisplayName} Lv{d.Level}";
                string skill = d.Species != null ? d.Species.ChainSkillName : "Skill";
                if (d.SkillCooldownRemaining > 0.05f)
                    cv.skillText.text = $"{skill} ({d.SkillCooldownRemaining:0.0}s)";
                else if (chainManager != null && chainManager.IsChainWindowActive)
                    cv.skillText.text = $"⚡ CHAIN READY: {skill}!";
                else
                    cv.skillText.text = $"READY: {skill}";

                cv.hpFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(d.CurrentHP / Mathf.Max(1f, d.MaxHP)), 1f);
                cv.bg.color = (chainManager != null && chainManager.IsChainWindowActive && d.SkillCooldownRemaining <= 0.05f)
                    ? new Color(0.10f, 0.36f, 0.48f, 0.94f)
                    : SurvivalUIPrimitives.PanelBg;
            }
        }

        private void UpdateChainGauge()
        {
            if (chainManager == null || _chainFill == null) return;
            float norm = chainManager.ChainGaugeNormalized;
            _chainFill.rectTransform.anchorMax = new Vector2(norm, 1f);
            bool boosted = chainManager.IsChainWindowActive;
            _chainFill.color = boosted ? SurvivalUIPrimitives.AccentOrange : SurvivalUIPrimitives.BorderCyan;
            if (_chainLabel != null)
            {
                _chainLabel.text = boosted
                    ? $"⚡ CHAIN BOOST +45%! ({Mathf.RoundToInt(chainManager.ChainGauge)}%)"
                    : $"CHAIN GAUGE {Mathf.RoundToInt(chainManager.ChainGauge)}%";
            }
        }

        private void HandleBuildModeChanged(bool active)
        {
            if (_hotbarContainerObj != null) _hotbarContainerObj.SetActive(!active);
            if (_buildStripObj != null) _buildStripObj.SetActive(active);
            if (_buildTopBtnImg != null)
            {
                _buildTopBtnImg.color = active ? SurvivalUIPrimitives.AccentOrange : SurvivalUIPrimitives.SlotBg;
            }
        }

        private void HandleBuildPieceSelected(int selectedIdx)
        {
            for (int i = 0; i < _buildPieceBtnImages.Count; i++)
            {
                _buildPieceBtnImages[i].color = i == selectedIdx ? SurvivalUIPrimitives.BorderCyan : SurvivalUIPrimitives.SlotBg;
            }
        }

        private void UpdateFpsAndClock()
        {
            _fpsFrames++;
            _fpsTimer += Time.unscaledDeltaTime;
            if (_fpsTimer >= 0.4f)
            {
                int fps = Mathf.RoundToInt(_fpsFrames / _fpsTimer);
                if (_fpsLabel != null) _fpsLabel.text = $"{fps} FPS";
                _fpsFrames = 0;
                _fpsTimer = 0f;
            }

            if (_phaseLabel != null && dayNight != null)
            {
                int hour = Mathf.FloorToInt(dayNight.TimeOfDay);
                int minute = Mathf.FloorToInt((dayNight.TimeOfDay - hour) * 60f);
                _phaseLabel.text = $"DAY {dayNight.DayCount} · {hour:00}:{minute:00} · {dayNight.CurrentPhase}";
            }
        }

        private void UpdateVitalsBars()
        {
            if (playerVitals == null) return;
            float hpNorm = Mathf.Clamp01(playerVitals.CurrentHP / playerVitals.MaxHP);
            float effMaxNorm = Mathf.Clamp01(playerVitals.EffectiveMaxHP / playerVitals.MaxHP);
            SetBarFill(_hpFill, hpNorm);
            if (_hpCapOverlay != null)
            {
                _hpCapOverlay.rectTransform.anchorMin = new Vector2(effMaxNorm, 0f);
                _hpCapOverlay.rectTransform.anchorMax = new Vector2(1f, 1f);
            }
            if (_hpValText != null) _hpValText.text = $"{Mathf.CeilToInt(playerVitals.CurrentHP)}";

            SetBarFill(_staminaFill, playerVitals.Stamina / playerVitals.MaxStamina);
            SetBarFill(_hungerFill, playerVitals.Hunger / playerVitals.MaxHunger);
            SetBarFill(_hydrationFill, playerVitals.Hydration / playerVitals.MaxHydration);
            SetBarFill(_radFill, playerVitals.Radiation / playerVitals.MaxRadiation);

            if (_radValText != null)
            {
                _radValText.text = $"{Mathf.RoundToInt(playerVitals.Radiation)}%";
                _radValText.color = playerVitals.IsInRadiationZone ? SurvivalUIPrimitives.AccentMagenta : SurvivalUIPrimitives.TextLight;
            }
            if (_weightLabel != null)
            {
                _weightLabel.text = $"{playerVitals.CurrentWeight:0}/{playerVitals.MaxCarryWeight:0}kg";
                _weightLabel.color = playerVitals.IsOverweight ? SurvivalUIPrimitives.AccentRed : SurvivalUIPrimitives.AccentYellow;
            }
        }

        private void UpdateContextPrompt()
        {
            if (playerInteractor == null) return;
            string prompt = playerInteractor.ContextPromptText;
            if (_promptPill != null)
            {
                bool show = !string.IsNullOrEmpty(prompt) && (_modalUI == null || !_modalUI.IsOpen);
                _promptPill.gameObject.SetActive(show);
                if (show && _promptLabel != null) _promptLabel.text = prompt;
            }
            if (_actBtnLabel != null) _actBtnLabel.text = playerInteractor.PrimaryActionLabel;
            if (_actBtnImage != null)
            {
                _actBtnImage.color = playerInteractor.HasContextTarget
                    ? SurvivalUIPrimitives.AccentOrange
                    : new Color(0.22f, 0.34f, 0.44f, 0.85f);
            }
        }

        private void ShowToast(string message)
        {
            if (string.IsNullOrEmpty(message) || _toastContainer == null) return;
            if (_toasts.Count >= 4)
            {
                ToastEntry oldest = _toasts[0];
                _toasts.RemoveAt(0);
                if (oldest.text != null) Destroy(oldest.text.gameObject);
            }
            var txt = SurvivalUIPrimitives.CreateText("Toast", _toastContainer, _font, message, 12, FontStyle.Bold, SurvivalUIPrimitives.TextLight, TextAnchor.MiddleCenter);
            txt.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;
            _toasts.Add(new ToastEntry { text = txt, remaining = 2.8f });
        }

        private void UpdateToasts()
        {
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                ToastEntry entry = _toasts[i];
                entry.remaining -= Time.unscaledDeltaTime;
                if (entry.remaining <= 0f)
                {
                    if (entry.text != null) Destroy(entry.text.gameObject);
                    _toasts.RemoveAt(i);
                }
                else if (entry.text != null && entry.remaining < 0.7f)
                {
                    Color c = entry.text.color;
                    c.a = Mathf.Clamp01(entry.remaining / 0.7f);
                    entry.text.color = c;
                }
            }
        }

        private void ToggleModal() { if (_modalUI != null) _modalUI.Toggle(); }
        private void HandleOpenCraftingRequested(CraftingStationType station) { if (_modalUI != null) _modalUI.OpenToStation(station); }
        private void HandleHotbarSelectionChanged(int index) { RefreshHotbar(); }
        private void HandleItemAdded(ItemDataSO item, int qty) { if (item != null && qty > 0) ShowToast($"+{qty}× {item.DisplayName}"); }

        private static void SetBarFill(Image fill, float normalized)
        {
            if (fill == null) return;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(normalized), 1f);
        }

        private static void AnchorBottomLeft(RectTransform rect, Vector2 pos)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = pos;
        }

        private void ApplySafeArea()
        {
            if (_safeAreaRoot == null || Screen.width <= 0 || Screen.height <= 0) return;
            Rect safe = Screen.safeArea;
            _lastSafeArea = safe;
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            _safeAreaRoot.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            _safeAreaRoot.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            _safeAreaRoot.offsetMin = Vector2.zero;
            _safeAreaRoot.offsetMax = Vector2.zero;

            bool isPortrait = Screen.height > Screen.width;
            if (_canvasScaler != null)
            {
                _canvasScaler.referenceResolution = isPortrait ? new Vector2(960f, 1600f) : new Vector2(1280f, 720f);
                _canvasScaler.matchWidthOrHeight = isPortrait ? 0f : 0.5f;
            }
            if (_topControlsRect != null)
            {
                _topControlsRect.localScale = isPortrait ? new Vector3(0.88f, 0.88f, 1f) : Vector3.one;
            }
            if (_squadRect != null)
            {
                _squadRect.anchoredPosition = isPortrait ? new Vector2(-14f, -66f) : new Vector2(-16f, -64f);
            }
            if (_hotbarContainerRect != null)
            {
                _hotbarContainerRect.anchoredPosition = isPortrait ? new Vector2(0f, 232f) : new Vector2(-10f, 14f);
            }
            if (_buildStripRect != null)
            {
                _buildStripRect.anchoredPosition = isPortrait ? new Vector2(0f, 232f) : new Vector2(-10f, 14f);
                _buildStripRect.localScale = isPortrait ? new Vector3(0.92f, 0.92f, 1f) : Vector3.one;
            }
        }
    }
}
