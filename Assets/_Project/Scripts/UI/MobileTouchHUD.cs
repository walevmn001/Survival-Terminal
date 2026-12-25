using System.Collections.Generic;
using SurvivalTerminal.Inventory;
using SurvivalTerminal.Player;
using SurvivalTerminal.Rendering;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SurvivalTerminal.UI
{
    /// <summary>
    /// Runtime-generated sci-fi mobile survival HUD for Unity WebGL & Android builds.
    /// Houses Vitals bars, Hotbar (slots 1-6), dynamic ACT button, Joystick, Toast feed,
    /// and the Inventory/Crafting modal without requiring prefab or font GUIDs.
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

        private class ToastEntry
        {
            public Text text;
            public float remaining;
        }

        [Header("Scene References (auto-resolved if empty)")]
        [SerializeField] private PlayerMovementController playerMovement;
        [SerializeField] private PlayerVitals playerVitals;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private InventorySystem inventory;
        [SerializeField] private CraftingSystem crafting;
        [SerializeField] private DayNightCycleController dayNight;
        [SerializeField] private HD2DCameraRig cameraRig;
        [SerializeField] private SpriteHitFlash[] flashTargets;

        private readonly float[] _timePresets = { 17.8f, 23.0f, 6.2f, 12.5f };
        private int _presetIndex;
        private bool _sprintActive;

        private RectTransform _safeAreaRoot;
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

        // Bottom-center hotbar & context prompt
        private RectTransform _promptPill;
        private Text _promptLabel;
        private readonly HotbarSlotView[] _hotbarViews = new HotbarSlotView[InventorySystem.HotbarSize];

        // Bottom-right action pad
        private Text _actBtnLabel;
        private Image _actBtnImage;
        private Text _runBtnLabel;
        private Image _runBtnImage;

        // Toast notifications & modal
        private RectTransform _toastContainer;
        private readonly List<ToastEntry> _toasts = new List<ToastEntry>();
        private InventoryCraftingPanelUI _modalUI;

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
            ShowToast("M1: Chặt cây / đập đá / hái dâu · Bấm BAG để chế đồ!");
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
            UpdateToasts();
        }

        private void ResolveReferences()
        {
#if UNITY_6000_0_OR_NEWER
            if (playerMovement == null) playerMovement = FindFirstObjectByType<PlayerMovementController>();
            if (playerVitals == null) playerVitals = FindFirstObjectByType<PlayerVitals>();
            if (playerInteractor == null) playerInteractor = FindFirstObjectByType<PlayerInteractor>();
            if (inventory == null) inventory = FindFirstObjectByType<InventorySystem>();
            if (crafting == null) crafting = FindFirstObjectByType<CraftingSystem>();
            if (dayNight == null) dayNight = FindFirstObjectByType<DayNightCycleController>();
            if (cameraRig == null) cameraRig = FindFirstObjectByType<HD2DCameraRig>();
            if (flashTargets == null || flashTargets.Length == 0)
            {
                flashTargets = FindObjectsByType<SpriteHitFlash>(FindObjectsSortMode.None);
            }
#else
            if (playerMovement == null) playerMovement = FindObjectOfType<PlayerMovementController>();
            if (playerVitals == null) playerVitals = FindObjectOfType<PlayerVitals>();
            if (playerInteractor == null) playerInteractor = FindObjectOfType<PlayerInteractor>();
            if (inventory == null) inventory = FindObjectOfType<InventorySystem>();
            if (crafting == null) crafting = FindObjectOfType<CraftingSystem>();
            if (dayNight == null) dayNight = FindObjectOfType<DayNightCycleController>();
            if (cameraRig == null) cameraRig = FindObjectOfType<HD2DCameraRig>();
            if (flashTargets == null || flashTargets.Length == 0)
            {
                flashTargets = FindObjectsOfType<SpriteHitFlash>();
            }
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
            if (playerVitals != null)
            {
                playerVitals.OnStatusAlert += ShowToast;
            }
            if (playerInteractor != null)
            {
                playerInteractor.OnOpenCraftingRequested += HandleOpenCraftingRequested;
                playerInteractor.OnToggleInventoryRequested += HandleToggleInventoryRequested;
                playerInteractor.OnFeedbackMessage += ShowToast;
            }
            if (_modalUI != null)
            {
                _modalUI.OnToast += ShowToast;
            }
        }

        private void UnsubscribeEvents()
        {
            if (inventory != null)
            {
                inventory.OnInventoryChanged -= RefreshHotbar;
                inventory.OnHotbarSelectionChanged -= HandleHotbarSelectionChanged;
                inventory.OnItemAdded -= HandleItemAdded;
            }
            if (playerVitals != null)
            {
                playerVitals.OnStatusAlert -= ShowToast;
            }
            if (playerInteractor != null)
            {
                playerInteractor.OnOpenCraftingRequested -= HandleOpenCraftingRequested;
                playerInteractor.OnToggleInventoryRequested -= HandleToggleInventoryRequested;
                playerInteractor.OnFeedbackMessage -= ShowToast;
            }
            if (_modalUI != null)
            {
                _modalUI.OnToast -= ShowToast;
            }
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

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();

            var safeGO = new GameObject("SafeAreaRoot", typeof(RectTransform));
            safeGO.transform.SetParent(canvasGO.transform, false);
            _safeAreaRoot = safeGO.GetComponent<RectTransform>();
            SurvivalUIPrimitives.Stretch(_safeAreaRoot);

            BuildVitalsPanel(_safeAreaRoot);
            BuildTopControls(_safeAreaRoot);
            BuildToastFeed(_safeAreaRoot);
            BuildJoystick(_safeAreaRoot);
            BuildHotbarAndPrompt(_safeAreaRoot);
            BuildActionPad(_safeAreaRoot);

            // Build modal last so it renders on top of controls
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
                new Vector2(18f, -14f), new Vector2(292f, 128f), SurvivalUIPrimitives.PanelBg);

            _phaseLabel = SurvivalUIPrimitives.CreateText(
                "Phase", panel, _font, "DAY 1 · 17:48 · Dusk", 12, FontStyle.Bold,
                SurvivalUIPrimitives.BorderCyan, TextAnchor.MiddleLeft);
            SurvivalUIPrimitives.SetRect(_phaseLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0.7f, 1f), new Vector2(12f, -24f), new Vector2(0f, -4f));

            _weightLabel = SurvivalUIPrimitives.CreateText(
                "Weight", panel, _font, "0/120kg", 11, FontStyle.Bold,
                SurvivalUIPrimitives.AccentYellow, TextAnchor.MiddleRight);
            SurvivalUIPrimitives.SetRect(_weightLabel.rectTransform, new Vector2(0.62f, 1f), new Vector2(1f, 1f), new Vector2(0f, -24f), new Vector2(-12f, -4f));

            _hpFill = CreateVitalBar(panel, "HP", -30f, SurvivalUIPrimitives.AccentGreen, out _hpValText, out _hpCapOverlay);
            _staminaFill = CreateVitalBar(panel, "STM", -49f, SurvivalUIPrimitives.BorderCyan, out _, out _);
            _hungerFill = CreateVitalBar(panel, "HGR", -68f, SurvivalUIPrimitives.AccentOrange, out _, out _);
            _hydrationFill = CreateVitalBar(panel, "HYD", -87f, new Color(0.24f, 0.72f, 1.00f, 0.95f), out _, out _);
            _radFill = CreateVitalBar(panel, "RAD", -106f, SurvivalUIPrimitives.AccentMagenta, out _radValText, out _);
        }

        private Image CreateVitalBar(
            RectTransform parent,
            string code,
            float topOffset,
            Color fillColor,
            out Text rightText,
            out Image capOverlay)
        {
            var lbl = SurvivalUIPrimitives.CreateText(
                $"Lbl_{code}", parent, _font, code, 10, FontStyle.Bold,
                SurvivalUIPrimitives.TextMuted, TextAnchor.MiddleLeft);
            SurvivalUIPrimitives.SetRect(lbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, topOffset - 14f), new Vector2(46f, topOffset));

            RectTransform track = SurvivalUIPrimitives.CreatePanel(
                $"Track_{code}", parent, _roundedSprite,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(16f, topOffset - 2f), new Vector2(-106f, 11f), new Color(0.08f, 0.12f, 0.18f, 0.95f));

            var fillGO = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGO.transform.SetParent(track, false);
            var fillImg = fillGO.GetComponent<Image>();
            fillImg.color = fillColor;
            fillImg.raycastTarget = false;
            var fillRect = fillImg.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(1f, 1f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            capOverlay = null;
            if (code == "HP")
            {
                var capGO = new GameObject("RadCap", typeof(RectTransform), typeof(Image));
                capGO.transform.SetParent(track, false);
                capOverlay = capGO.GetComponent<Image>();
                capOverlay.color = new Color(0.96f, 0.20f, 0.56f, 0.55f);
                capOverlay.raycastTarget = false;
                var capRect = capOverlay.rectTransform;
                capRect.anchorMin = new Vector2(1f, 0f);
                capRect.anchorMax = new Vector2(1f, 1f);
                capRect.offsetMin = Vector2.zero;
                capRect.offsetMax = Vector2.zero;
            }

            rightText = SurvivalUIPrimitives.CreateText(
                $"Val_{code}", parent, _font, string.Empty, 10, FontStyle.Bold,
                SurvivalUIPrimitives.TextLight, TextAnchor.MiddleRight);
            SurvivalUIPrimitives.SetRect(rightText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-46f, topOffset - 14f), new Vector2(-10f, topOffset));

            return fillImg;
        }

        private void BuildTopControls(RectTransform parent)
        {
            var rightBar = new GameObject("TopControls", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            rightBar.transform.SetParent(parent, false);
            var rightRect = rightBar.GetComponent<RectTransform>();
            rightRect.anchorMin = new Vector2(1f, 1f);
            rightRect.anchorMax = new Vector2(1f, 1f);
            rightRect.pivot = new Vector2(1f, 1f);
            rightRect.anchoredPosition = new Vector2(-18f, -14f);
            rightRect.sizeDelta = new Vector2(468f, 46f);

            var layout = rightBar.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            RectTransform fpsChip = SurvivalUIPrimitives.CreatePanel(
                "FPSChip", rightRect, _roundedSprite, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(78f, 42f), SurvivalUIPrimitives.PanelBg);
            _fpsLabel = SurvivalUIPrimitives.CreateText("FPS", fpsChip, _font, "-- FPS", 12, FontStyle.Bold, SurvivalUIPrimitives.TextMuted, TextAnchor.MiddleCenter);
            SurvivalUIPrimitives.Stretch(_fpsLabel.rectTransform);

            SurvivalUIPrimitives.CreateButton("TimeBtn", rightRect, _roundedSprite, true, _font, "TIME", 12, new Vector2(68f, 42f),
                SurvivalUIPrimitives.PanelBg, SurvivalUIPrimitives.TextLight, () =>
                {
                    if (dayNight == null) return;
                    _presetIndex = (_presetIndex + 1) % _timePresets.Length;
                    dayNight.SetTimeOfDay(_timePresets[_presetIndex]);
                }, out _, out _);

            SurvivalUIPrimitives.CreateButton("PauseBtn", rightRect, _roundedSprite, true, _font, "PAUSE", 12, new Vector2(72f, 42f),
                SurvivalUIPrimitives.PanelBg, SurvivalUIPrimitives.TextLight, () =>
                {
                    if (dayNight == null) return;
                    dayNight.TogglePause();
                    if (_pauseBtnLabel != null) _pauseBtnLabel.text = dayNight.IsPaused ? "PLAY" : "PAUSE";
                }, out _pauseBtnLabel, out _);

            SurvivalUIPrimitives.CreateButton("ZoomOutBtn", rightRect, _roundedSprite, true, _font, "-", 16, new Vector2(44f, 42f),
                SurvivalUIPrimitives.PanelBg, SurvivalUIPrimitives.TextLight, () =>
                {
                    if (cameraRig != null) cameraRig.AdjustZoom(0.12f);
                }, out _, out _);

            SurvivalUIPrimitives.CreateButton("ZoomInBtn", rightRect, _roundedSprite, true, _font, "+", 16, new Vector2(44f, 42f),
                SurvivalUIPrimitives.PanelBg, SurvivalUIPrimitives.TextLight, () =>
                {
                    if (cameraRig != null) cameraRig.AdjustZoom(-0.12f);
                }, out _, out _);

            SurvivalUIPrimitives.CreateButton("TopBagBtn", rightRect, _roundedSprite, true, _font, "BAG", 12, new Vector2(64f, 42f),
                SurvivalUIPrimitives.BorderCyan, SurvivalUIPrimitives.TextDark, ToggleModal, out _, out _);
        }

        private void BuildToastFeed(RectTransform parent)
        {
            var go = new GameObject("ToastFeed", typeof(RectTransform), typeof(VerticalLayoutGroup));
            go.transform.SetParent(parent, false);
            _toastContainer = go.GetComponent<RectTransform>();
            _toastContainer.anchorMin = new Vector2(0.5f, 1f);
            _toastContainer.anchorMax = new Vector2(0.5f, 1f);
            _toastContainer.pivot = new Vector2(0.5f, 1f);
            _toastContainer.anchoredPosition = new Vector2(0f, -68f);
            _toastContainer.sizeDelta = new Vector2(420f, 110f);

            var v = go.GetComponent<VerticalLayoutGroup>();
            v.spacing = 4f;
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
            bgRect.anchorMin = new Vector2(0f, 0f);
            bgRect.anchorMax = new Vector2(0f, 0f);
            bgRect.pivot = new Vector2(0f, 0f);
            bgRect.anchoredPosition = new Vector2(28f, 24f);
            bgRect.sizeDelta = new Vector2(172f, 172f);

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
            knobRect.sizeDelta = new Vector2(68f, 68f);

            var knobImg = knobGO.GetComponent<Image>();
            knobImg.sprite = _circleSprite;
            knobImg.color = new Color(0.13f, 0.90f, 1.00f, 0.80f);
            knobImg.raycastTarget = false;

            var joystick = bgGO.AddComponent<VirtualJoystickUI>();
            joystick.Configure(bgRect, knobRect, 62f);
            joystick.OnValueChanged += v =>
            {
                if (playerMovement != null) playerMovement.SetVirtualMoveInput(v);
            };
        }

        private void BuildHotbarAndPrompt(RectTransform parent)
        {
            var container = new GameObject("HotbarContainer", typeof(RectTransform));
            container.transform.SetParent(parent, false);
            var cRect = container.GetComponent<RectTransform>();
            cRect.anchorMin = new Vector2(0.5f, 0f);
            cRect.anchorMax = new Vector2(0.5f, 0f);
            cRect.pivot = new Vector2(0.5f, 0f);
            cRect.anchoredPosition = new Vector2(0f, 16f);
            cRect.sizeDelta = new Vector2(452f, 108f);

            // Tappable context prompt above hotbar
            _promptPill = SurvivalUIPrimitives.CreatePanel(
                "ContextPrompt", cRect, _roundedSprite,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, 0f), new Vector2(360f, 30f), new Color(0.04f, 0.09f, 0.14f, 0.90f));
            var promptBtn = _promptPill.gameObject.AddComponent<Button>();
            promptBtn.onClick.AddListener(() =>
            {
                if (playerInteractor != null) playerInteractor.TriggerPrimaryAction();
            });
            _promptLabel = SurvivalUIPrimitives.CreateText(
                "PromptText", _promptPill, _font, string.Empty, 12, FontStyle.Bold,
                SurvivalUIPrimitives.BorderCyan, TextAnchor.MiddleCenter);
            SurvivalUIPrimitives.Stretch(_promptLabel.rectTransform);
            _promptPill.gameObject.SetActive(false);

            // 6-slot hotbar strip
            var bar = SurvivalUIPrimitives.CreatePanel(
                "HotbarStrip", cRect, _roundedSprite,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                Vector2.zero, new Vector2(452f, 72f), SurvivalUIPrimitives.PanelBg);

            var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 6, 6);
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
                sRect.sizeDelta = new Vector2(67f, 60f);

                var border = slotGO.GetComponent<Image>();
                border.sprite = _roundedSprite;
                border.type = Image.Type.Sliced;
                border.color = SurvivalUIPrimitives.SlotBg;

                var btn = slotGO.GetComponent<Button>();
                btn.onClick.AddListener(() => OnHotbarSlotTapped(slotIdx));

                var iconGO = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGO.transform.SetParent(sRect, false);
                var iconImg = iconGO.GetComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                SurvivalUIPrimitives.SetRect(iconImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-21f, -18f), new Vector2(21f, 24f));

                var num = SurvivalUIPrimitives.CreateText("Num", sRect, _font, (i + 1).ToString(), 9, FontStyle.Bold, SurvivalUIPrimitives.TextMuted, TextAnchor.UpperLeft);
                SurvivalUIPrimitives.SetRect(num.rectTransform, Vector2.zero, Vector2.one, new Vector2(5f, 2f), new Vector2(-3f, -2f));

                var cnt = SurvivalUIPrimitives.CreateText("Count", sRect, _font, string.Empty, 11, FontStyle.Bold, SurvivalUIPrimitives.TextLight, TextAnchor.LowerRight);
                SurvivalUIPrimitives.SetRect(cnt.rectTransform, Vector2.zero, Vector2.one, new Vector2(3f, 2f), new Vector2(-5f, -3f));

                _hotbarViews[i] = new HotbarSlotView
                {
                    border = border,
                    icon = iconImg,
                    count = cnt
                };
            }
        }

        private void BuildActionPad(RectTransform parent)
        {
            var padGO = new GameObject("ActionPad", typeof(RectTransform));
            padGO.transform.SetParent(parent, false);
            var padRect = padGO.GetComponent<RectTransform>();
            padRect.anchorMin = new Vector2(1f, 0f);
            padRect.anchorMax = new Vector2(1f, 0f);
            padRect.pivot = new Vector2(1f, 0f);
            padRect.anchoredPosition = new Vector2(-24f, 22f);
            padRect.sizeDelta = new Vector2(280f, 210f);

            var actBtn = SurvivalUIPrimitives.CreateButton(
                "ActBtn", padRect, _circleSprite, false, _font, "ACT", 17,
                new Vector2(112f, 112f), SurvivalUIPrimitives.AccentOrange, SurvivalUIPrimitives.TextDark,
                () =>
                {
                    if (playerInteractor != null) playerInteractor.TriggerPrimaryAction();
                }, out _actBtnLabel, out _actBtnImage);
            AnchorBottomLeft(actBtn.GetComponent<RectTransform>(), new Vector2(162f, 4f));

            var dodgeBtn = SurvivalUIPrimitives.CreateButton(
                "DodgeBtn", padRect, _circleSprite, false, _font, "DODGE", 13,
                new Vector2(84f, 84f), SurvivalUIPrimitives.BorderCyan, SurvivalUIPrimitives.TextDark,
                () =>
                {
                    if (playerMovement != null) playerMovement.TriggerDodge();
                }, out _, out _);
            AnchorBottomLeft(dodgeBtn.GetComponent<RectTransform>(), new Vector2(68f, 12f));

            var runBtn = SurvivalUIPrimitives.CreateButton(
                "RunBtn", padRect, _circleSprite, false, _font, "RUN", 12,
                new Vector2(74f, 74f), SurvivalUIPrimitives.PanelBg, SurvivalUIPrimitives.TextLight,
                () =>
                {
                    _sprintActive = !_sprintActive;
                    if (playerMovement != null) playerMovement.SetVirtualSprint(_sprintActive);
                    if (_runBtnLabel != null) _runBtnLabel.text = _sprintActive ? "RUN\nON" : "RUN";
                    if (_runBtnImage != null) _runBtnImage.color = _sprintActive ? SurvivalUIPrimitives.AccentOrange : SurvivalUIPrimitives.PanelBg;
                }, out _runBtnLabel, out _runBtnImage);
            AnchorBottomLeft(runBtn.GetComponent<RectTransform>(), new Vector2(18f, 94f));

            var bagBtn = SurvivalUIPrimitives.CreateButton(
                "BagBtn", padRect, _circleSprite, false, _font, "BAG", 13,
                new Vector2(74f, 74f), new Color(0.14f, 0.24f, 0.36f, 0.92f), SurvivalUIPrimitives.BorderCyan,
                ToggleModal, out _, out _);
            AnchorBottomLeft(bagBtn.GetComponent<RectTransform>(), new Vector2(114f, 122f));
        }

        private void OnHotbarSlotTapped(int slotIndex)
        {
            if (inventory == null) return;

            bool alreadySelected = inventory.SelectedHotbarIndex == slotIndex;
            inventory.SelectHotbarSlot(slotIndex);

            if (alreadySelected && playerInteractor != null)
            {
                ItemDataSO item = inventory.GetSlot(slotIndex).item;
                if (item != null && (item.IsConsumable || item.IsPlaceableStation))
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

                if (view.icon != null)
                {
                    view.icon.enabled = hasItem && slot.item.Icon != null;
                    if (hasItem) view.icon.sprite = slot.item.Icon;
                }
                if (view.count != null)
                {
                    view.count.text = hasItem && slot.count > 1 ? slot.count.ToString() : string.Empty;
                }
                if (view.border != null)
                {
                    view.border.color = i == selected
                        ? new Color(0.13f, 0.68f, 0.84f, 0.94f)
                        : SurvivalUIPrimitives.SlotBg;
                }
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
                _radValText.color = playerVitals.IsInRadiationZone
                    ? SurvivalUIPrimitives.AccentMagenta
                    : SurvivalUIPrimitives.TextLight;
            }

            if (_weightLabel != null)
            {
                _weightLabel.text = $"{playerVitals.CurrentWeight:0}/{playerVitals.MaxCarryWeight:0}kg";
                _weightLabel.color = playerVitals.IsOverweight
                    ? SurvivalUIPrimitives.AccentRed
                    : SurvivalUIPrimitives.AccentYellow;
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
                if (show && _promptLabel != null)
                {
                    _promptLabel.text = prompt;
                }
            }

            if (_actBtnLabel != null)
            {
                _actBtnLabel.text = playerInteractor.PrimaryActionLabel;
            }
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

            var txt = SurvivalUIPrimitives.CreateText(
                "Toast", _toastContainer, _font, message, 13, FontStyle.Bold,
                SurvivalUIPrimitives.TextLight, TextAnchor.MiddleCenter);
            var le = txt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 22f;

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

        private void ToggleModal()
        {
            if (_modalUI != null) _modalUI.Toggle();
        }

        private void HandleOpenCraftingRequested(CraftingStationType station)
        {
            if (_modalUI != null) _modalUI.OpenToStation(station);
        }

        private void HandleToggleInventoryRequested()
        {
            ToggleModal();
        }

        private void HandleHotbarSelectionChanged(int index)
        {
            RefreshHotbar();
        }

        private void HandleItemAdded(ItemDataSO item, int qty)
        {
            if (item != null && qty > 0)
            {
                ShowToast($"+{qty}× {item.DisplayName}");
            }
        }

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
        }
    }
}
