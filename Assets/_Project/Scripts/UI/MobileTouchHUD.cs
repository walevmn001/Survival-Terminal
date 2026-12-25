using SurvivalTerminal.Player;
using SurvivalTerminal.Rendering;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SurvivalTerminal.UI
{
    /// <summary>
    /// Runtime-generated sci-fi mobile touch HUD for Unity WebGL & Android builds.
    /// Requires no prefab/font GUIDs so CI builds stay completely self-contained.
    /// </summary>
    [DisallowMultipleComponent]
    public class MobileTouchHUD : MonoBehaviour
    {
        [Header("Scene References (auto-resolved if empty)")]
        [SerializeField] private PlayerMovementController playerMovement;
        [SerializeField] private DayNightCycleController dayNight;
        [SerializeField] private HD2DCameraRig cameraRig;
        [SerializeField] private SpriteHitFlash[] flashTargets;

        private readonly float[] _timePresets = { 17.8f, 23.0f, 6.2f, 12.5f };
        private int _presetIndex;
        private bool _sprintActive;

        private RectTransform _safeAreaRoot;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;

        private Text _phaseLabel;
        private Text _fpsLabel;
        private Text _pauseBtnLabel;
        private Text _runBtnLabel;
        private Image _runBtnImage;
        private Font _font;
        private Sprite _circleSprite;
        private Sprite _roundedSprite;

        private float _fpsTimer;
        private int _fpsFrames;

        private static readonly Color PanelBg = new Color(0.06f, 0.10f, 0.16f, 0.78f);
        private static readonly Color BorderCyan = new Color(0.13f, 0.90f, 1.00f, 0.92f);
        private static readonly Color AccentOrange = new Color(1.00f, 0.48f, 0.18f, 0.92f);
        private static readonly Color TextLight = new Color(0.91f, 0.96f, 0.99f, 1f);
        private static readonly Color TextMuted = new Color(0.62f, 0.73f, 0.84f, 1f);

        private void Awake()
        {
            ResolveReferences();
            EnsureEventSystem();
            _font = LoadBuiltinFont();
            _circleSprite = CreateCircleSprite(64);
            _roundedSprite = CreateRoundedSprite(32, 8);
            BuildHUD();
            ApplySafeArea();
        }

        private void Update()
        {
            if (Screen.safeArea != _lastSafeArea ||
                Screen.width != _lastScreenSize.x ||
                Screen.height != _lastScreenSize.y)
            {
                ApplySafeArea();
            }

            _fpsFrames++;
            _fpsTimer += Time.unscaledDeltaTime;
            if (_fpsTimer >= 0.4f)
            {
                int fps = Mathf.RoundToInt(_fpsFrames / _fpsTimer);
                if (_fpsLabel != null)
                {
                    _fpsLabel.text = $"{fps} FPS";
                }
                _fpsFrames = 0;
                _fpsTimer = 0f;
            }

            if (_phaseLabel != null && dayNight != null)
            {
                int hour = Mathf.FloorToInt(dayNight.TimeOfDay);
                int minute = Mathf.FloorToInt((dayNight.TimeOfDay - hour) * 60f);
                _phaseLabel.text = $"{hour:00}:{minute:00} · {dayNight.CurrentPhase}";
            }
        }

        private void ResolveReferences()
        {
#if UNITY_6000_0_OR_NEWER
            if (playerMovement == null) playerMovement = FindFirstObjectByType<PlayerMovementController>();
            if (dayNight == null) dayNight = FindFirstObjectByType<DayNightCycleController>();
            if (cameraRig == null) cameraRig = FindFirstObjectByType<HD2DCameraRig>();
            if (flashTargets == null || flashTargets.Length == 0)
            {
                flashTargets = FindObjectsByType<SpriteHitFlash>(FindObjectsSortMode.None);
            }
#else
            if (playerMovement == null) playerMovement = FindObjectOfType<PlayerMovementController>();
            if (dayNight == null) dayNight = FindObjectOfType<DayNightCycleController>();
            if (cameraRig == null) cameraRig = FindObjectOfType<HD2DCameraRig>();
            if (flashTargets == null || flashTargets.Length == 0)
            {
                flashTargets = FindObjectsOfType<SpriteHitFlash>();
            }
#endif
        }

        private static void EnsureEventSystem()
        {
#if UNITY_6000_0_OR_NEWER
            EventSystem existing = FindFirstObjectByType<EventSystem>();
#else
            EventSystem existing = FindObjectOfType<EventSystem>();
#endif
            if (existing != null)
            {
                return;
            }

            var esGO = new GameObject("EventSystem");
            esGO.AddComponent<EventSystem>();
            esGO.AddComponent<StandaloneInputModule>();
        }

        private static Font LoadBuiltinFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            return font;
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
            _safeAreaRoot.anchorMin = Vector2.zero;
            _safeAreaRoot.anchorMax = Vector2.one;
            _safeAreaRoot.offsetMin = Vector2.zero;
            _safeAreaRoot.offsetMax = Vector2.zero;

            BuildTopBar(_safeAreaRoot);
            BuildJoystick(_safeAreaRoot);
            BuildActionPad(_safeAreaRoot);
        }

        private void BuildTopBar(RectTransform parent)
        {
            // Left title + time badge
            RectTransform leftPill = CreatePanel("StatusBadge", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -18f), new Vector2(310f, 54f), PanelBg);
            var title = CreateText("Title", leftPill, "SURVIVAL TERMINAL", 15, FontStyle.Bold, BorderCyan, TextAnchor.UpperLeft);
            SetRect(title.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(16f, 22f), new Vector2(-12f, -6f));
            _phaseLabel = CreateText("Phase", leftPill, "17:48 · Dusk", 14, FontStyle.Normal, TextMuted, TextAnchor.LowerLeft);
            SetRect(_phaseLabel.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(16f, 6f), new Vector2(-12f, -24f));

            // Right utility controls
            var rightBar = new GameObject("TopControls", typeof(RectTransform));
            rightBar.transform.SetParent(parent, false);
            var rightRect = rightBar.GetComponent<RectTransform>();
            rightRect.anchorMin = new Vector2(1f, 1f);
            rightRect.anchorMax = new Vector2(1f, 1f);
            rightRect.pivot = new Vector2(1f, 1f);
            rightRect.anchoredPosition = new Vector2(-20f, -18f);
            rightRect.sizeDelta = new Vector2(450f, 54f);

            var layout = rightBar.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            RectTransform fpsChip = CreatePanel("FPSChip", rightRect, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(88f, 48f), PanelBg);
            _fpsLabel = CreateText("FPS", fpsChip, "-- FPS", 14, FontStyle.Bold, TextMuted, TextAnchor.MiddleCenter);
            Stretch(_fpsLabel.rectTransform);

            CreateBarButton("TimeBtn", rightRect, "TIME", new Vector2(80f, 48f), PanelBg, () =>
            {
                if (dayNight == null) return;
                _presetIndex = (_presetIndex + 1) % _timePresets.Length;
                dayNight.SetTimeOfDay(_timePresets[_presetIndex]);
            }, out _);

            CreateBarButton("PauseBtn", rightRect, "PAUSE", new Vector2(86f, 48f), PanelBg, () =>
            {
                if (dayNight == null) return;
                dayNight.TogglePause();
                if (_pauseBtnLabel != null)
                {
                    _pauseBtnLabel.text = dayNight.IsPaused ? "PLAY" : "PAUSE";
                }
            }, out _pauseBtnLabel);

            CreateBarButton("ZoomOutBtn", rightRect, "-", new Vector2(52f, 48f), PanelBg, () =>
            {
                if (cameraRig != null) cameraRig.AdjustZoom(0.12f);
            }, out _);

            CreateBarButton("ZoomInBtn", rightRect, "+", new Vector2(52f, 48f), PanelBg, () =>
            {
                if (cameraRig != null) cameraRig.AdjustZoom(-0.12f);
            }, out _);
        }

        private void BuildJoystick(RectTransform parent)
        {
            var bgGO = new GameObject("VirtualJoystick", typeof(RectTransform), typeof(Image));
            bgGO.transform.SetParent(parent, false);
            var bgRect = bgGO.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0f, 0f);
            bgRect.anchorMax = new Vector2(0f, 0f);
            bgRect.pivot = new Vector2(0f, 0f);
            bgRect.anchoredPosition = new Vector2(36f, 36f);
            bgRect.sizeDelta = new Vector2(180f, 180f);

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
            knobRect.sizeDelta = new Vector2(72f, 72f);

            var knobImg = knobGO.GetComponent<Image>();
            knobImg.sprite = _circleSprite;
            knobImg.color = new Color(0.13f, 0.90f, 1.00f, 0.78f);
            knobImg.raycastTarget = false;

            var joystick = bgGO.AddComponent<VirtualJoystickUI>();
            joystick.Configure(bgRect, knobRect, 66f);
            joystick.OnValueChanged += v =>
            {
                if (playerMovement != null)
                {
                    playerMovement.SetVirtualMoveInput(v);
                }
            };
        }

        private void BuildActionPad(RectTransform parent)
        {
            var padGO = new GameObject("ActionPad", typeof(RectTransform));
            padGO.transform.SetParent(parent, false);
            var padRect = padGO.GetComponent<RectTransform>();
            padRect.anchorMin = new Vector2(1f, 0f);
            padRect.anchorMax = new Vector2(1f, 0f);
            padRect.pivot = new Vector2(1f, 0f);
            padRect.anchoredPosition = new Vector2(-34f, 34f);
            padRect.sizeDelta = new Vector2(260f, 200f);

            CreateRoundButton("DodgeBtn", padRect, "DODGE", new Vector2(146f, 0f), new Vector2(108f, 108f), BorderCyan, new Color(0.03f, 0.10f, 0.15f, 1f), () =>
            {
                if (playerMovement != null) playerMovement.TriggerDodge();
            }, out _, out _);

            CreateRoundButton("RunBtn", padRect, "RUN", new Vector2(10f, 20f), new Vector2(92f, 92f), PanelBg, TextLight, () =>
            {
                _sprintActive = !_sprintActive;
                if (playerMovement != null) playerMovement.SetVirtualSprint(_sprintActive);
                if (_runBtnLabel != null) _runBtnLabel.text = _sprintActive ? "RUN\nON" : "RUN";
                if (_runBtnImage != null) _runBtnImage.color = _sprintActive ? AccentOrange : PanelBg;
            }, out _runBtnLabel, out _runBtnImage);

            CreateRoundButton("FlashBtn", padRect, "FLASH", new Vector2(78f, 108f), new Vector2(84f, 84f), AccentOrange, new Color(0.14f, 0.05f, 0.02f, 1f), () =>
            {
                if (playerMovement != null)
                {
                    playerMovement.TriggerDebugHitFlash();
                }
                if (flashTargets != null)
                {
                    foreach (var target in flashTargets)
                    {
                        if (target != null) target.TriggerFlash();
                    }
                }
            }, out _, out _);
        }

        private RectTransform CreatePanel(
            string name,
            RectTransform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 size,
            Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            var img = go.GetComponent<Image>();
            img.sprite = _roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            return rect;
        }

        private void CreateBarButton(
            string name,
            RectTransform parent,
            string label,
            Vector2 size,
            Color bgColor,
            UnityEngine.Events.UnityAction onClick,
            out Text outLabel)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = size;

            var img = go.GetComponent<Image>();
            img.sprite = _roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            var btn = go.GetComponent<Button>();
            btn.onClick.AddListener(onClick);

            outLabel = CreateText("Label", rect, label, 15, FontStyle.Bold, TextLight, TextAnchor.MiddleCenter);
            Stretch(outLabel.rectTransform);
        }

        private void CreateRoundButton(
            string name,
            RectTransform parent,
            string label,
            Vector2 posFromBottomLeft,
            Vector2 size,
            Color bgColor,
            Color textColor,
            UnityEngine.Events.UnityAction onClick,
            out Text outLabel,
            out Image outImage)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = posFromBottomLeft;
            rect.sizeDelta = size;

            outImage = go.GetComponent<Image>();
            outImage.sprite = _circleSprite;
            outImage.color = bgColor;

            var btn = go.GetComponent<Button>();
            btn.onClick.AddListener(onClick);

            outLabel = CreateText("Label", rect, label, 16, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
            Stretch(outLabel.rectTransform);
        }

        private Text CreateText(string name, RectTransform parent, string content, int fontSize, FontStyle style, Color color, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = _font;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = align;
            text.raycastTarget = false;
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetRect(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        private void ApplySafeArea()
        {
            if (_safeAreaRoot == null || Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }

            Rect safe = Screen.safeArea;
            _lastSafeArea = safe;
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            Vector2 anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            Vector2 anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            _safeAreaRoot.anchorMin = anchorMin;
            _safeAreaRoot.anchorMax = anchorMax;
            _safeAreaRoot.offsetMin = Vector2.zero;
            _safeAreaRoot.offsetMax = Vector2.zero;
        }

        private static Sprite CreateCircleSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    float alpha = Mathf.Clamp01(r - dist + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateRoundedSprite(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = size * 0.5f;
            float inner = half - radius;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - half) - inner);
                    float dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - half) - inner);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            Vector4 border = new Vector4(radius, radius, radius, radius);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }
    }
}
