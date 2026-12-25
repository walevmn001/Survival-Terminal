using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;

namespace SurvivalTerminal.Combat
{
    /// <summary>
    /// Object-pooled floating damage, torpor, crit, and status popups projected onto the HUD canvas.
    /// </summary>
    [DisallowMultipleComponent]
    public class FloatingNumberPool : MonoBehaviour
    {
        private class FloatingLabel
        {
            public GameObject go;
            public RectTransform rect;
            public Text text;
            public Vector3 worldOrigin;
            public float elapsed;
            public float duration;
            public float driftX;
            public Color baseColor;
        }

        private static FloatingNumberPool _instance;

        private RectTransform _container;
        private Font _font;
        private Camera _cam;
        private ObjectPool<FloatingLabel> _pool;
        private readonly List<FloatingLabel> _active = new List<FloatingLabel>();

        public static void RegisterContainer(RectTransform container, Font font)
        {
            if (container == null) return;

            if (_instance == null)
            {
                var go = new GameObject("FloatingNumberPool");
                _instance = go.AddComponent<FloatingNumberPool>();
            }

            _instance._container = container;
            _instance._font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _instance.EnsurePool();
        }

        public static void Spawn(Vector3 worldPos, string content, Color color, bool emphasize = false)
        {
            if (_instance == null || _instance._container == null || string.IsNullOrEmpty(content))
            {
                return;
            }
            _instance.SpawnInternal(worldPos, content, color, emphasize);
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void EnsurePool()
        {
            if (_pool != null) return;
            _pool = new ObjectPool<FloatingLabel>(
                CreateLabel,
                lbl => lbl.go.SetActive(true),
                lbl => lbl.go.SetActive(false),
                lbl => { if (lbl.go != null) Destroy(lbl.go); },
                collectionCheck: false,
                defaultCapacity: 16,
                maxSize: 64);
        }

        private FloatingLabel CreateLabel()
        {
            var go = new GameObject("DmgNum", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(_container, false);
            var text = go.GetComponent<Text>();
            text.font = _font;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.02f, 0.04f, 0.08f, 0.92f);
            outline.effectDistance = new Vector2(1.4f, -1.4f);

            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(160f, 36f);

            return new FloatingLabel
            {
                go = go,
                rect = rect,
                text = text
            };
        }

        private void SpawnInternal(Vector3 worldPos, string content, Color color, bool emphasize)
        {
            EnsurePool();
            FloatingLabel lbl = _pool.Get();
            lbl.worldOrigin = worldPos + Vector3.up * 0.45f;
            lbl.elapsed = 0f;
            lbl.duration = emphasize ? 0.95f : 0.78f;
            lbl.driftX = Random.Range(-0.55f, 0.55f);
            lbl.baseColor = color;
            lbl.text.text = content;
            lbl.text.color = color;
            lbl.text.fontSize = emphasize ? 24 : 18;
            lbl.rect.localScale = emphasize ? Vector3.one * 1.25f : Vector3.one;

            PositionLabel(lbl, 0f);
            _active.Add(lbl);
        }

        private void Update()
        {
            if (_container == null || _active.Count == 0) return;

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                FloatingLabel lbl = _active[i];
                lbl.elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(lbl.elapsed / lbl.duration);

                if (t >= 1f)
                {
                    _active.RemoveAt(i);
                    _pool.Release(lbl);
                    continue;
                }

                PositionLabel(lbl, t);

                Color c = lbl.baseColor;
                c.a = t < 0.55f ? 1f : Mathf.Clamp01(1f - (t - 0.55f) / 0.45f);
                lbl.text.color = c;

                if (t < 0.16f)
                {
                    float pop = Mathf.Lerp(1.35f, 1.0f, t / 0.16f);
                    lbl.rect.localScale = Vector3.one * pop;
                }
            }
        }

        private void PositionLabel(FloatingLabel lbl, float t)
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null || _container == null) return;

            Vector3 wp = lbl.worldOrigin + new Vector3(lbl.driftX * t, 1.55f * (1f - (1f - t) * (1f - t)), 0f);
            Vector3 screen = _cam.WorldToScreenPoint(wp);
            if (screen.z <= 0f)
            {
                lbl.go.SetActive(false);
                return;
            }
            lbl.go.SetActive(true);

            RectTransformUtility.ScreenPointToLocalPointInRectangle(_container, screen, null, out Vector2 localPos);
            lbl.rect.anchoredPosition = localPos;
        }
    }
}
