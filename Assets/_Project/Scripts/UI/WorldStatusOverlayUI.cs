using System.Collections.Generic;
using SurvivalTerminal.Combat;
using SurvivalTerminal.Dinos;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalTerminal.UI
{
    /// <summary>
    /// Projects crisp screen-space HP, Torpor (purple), and Taming (green) bars above
    /// active Dinosaurs and Combat Dummies under CanvasScaler without world-space canvases.
    /// </summary>
    public class WorldStatusOverlayUI : MonoBehaviour
    {
        private class BarWidget
        {
            public GameObject go;
            public RectTransform rect;
            public Text label;
            public Image hpFill;
            public Image subFill;
        }

        private RectTransform _container;
        private Font _font;
        private Camera _cam;
        private readonly List<BarWidget> _widgets = new List<BarWidget>();

        public void Initialize(RectTransform container, Font font)
        {
            _container = container;
            _font = font;
            FloatingNumberPool.RegisterContainer(container, font);
        }

        private void LateUpdate()
        {
            if (_container == null) return;
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            int idx = 0;

            var dummies = CombatDummy.ActiveDummies;
            for (int i = 0; i < dummies.Count; i++)
            {
                CombatDummy dm = dummies[i];
                if (dm == null) continue;
                bool showSub = dm.CurrentTorpor > 0.5f || dm.IsUnconscious;
                string title = dm.IsUnconscious ? "DUMMY [KO]" : "DUMMY";
                UpdateBar(
                    idx++,
                    dm.BarAnchorPos,
                    title,
                    dm.CurrentHP / Mathf.Max(1f, dm.MaxHP),
                    showSub ? dm.CurrentTorpor / Mathf.Max(1f, dm.MaxTorpor) : 0f,
                    new Color(1.0f, 0.48f, 0.18f),
                    new Color(0.80f, 0.40f, 1.0f));
            }

            var dinos = DinoController.ActiveDinos;
            for (int i = 0; i < dinos.Count; i++)
            {
                DinoController d = dinos[i];
                if (d == null || !d.IsAlive) continue;

                float distSq = (_cam.transform.position - d.transform.position).sqrMagnitude;
                if (distSq > 26f * 26f) continue;

                Color hpColor = d.IsTamed
                    ? SurvivalUIPrimitives.AccentGreen
                    : SurvivalUIPrimitives.AccentRed;

                float subRatio = 0f;
                Color subColor = new Color(0.80f, 0.40f, 1.0f);
                string tag = d.IsTamed ? "★" : "WILD";
                if (d.IsUnconscious)
                {
                    subRatio = d.TamingProgress / 100f;
                    subColor = SurvivalUIPrimitives.BorderCyan;
                    tag = $"TAME {Mathf.RoundToInt(d.TamingProgress)}%";
                }
                else if (d.CurrentTorpor > 1f)
                {
                    subRatio = d.CurrentTorpor / Mathf.Max(1f, d.MaxTorpor);
                }

                UpdateBar(
                    idx++,
                    d.BarAnchorPos,
                    $"{d.DisplayName} Lv{d.Level} · {tag}",
                    d.CurrentHP / Mathf.Max(1f, d.MaxHP),
                    subRatio,
                    hpColor,
                    subColor);
            }

            for (int i = idx; i < _widgets.Count; i++)
            {
                if (_widgets[i].go.activeSelf) _widgets[i].go.SetActive(false);
            }
        }

        private void UpdateBar(int index, Vector3 worldPos, string title, float hpNorm, float subNorm, Color hpColor, Color subColor)
        {
            while (_widgets.Count <= index)
            {
                _widgets.Add(CreateWidget());
            }

            BarWidget w = _widgets[index];
            Vector3 screen = _cam.WorldToScreenPoint(worldPos);
            float vx = Screen.width > 0 ? screen.x / Screen.width : -1f;
            float vy = Screen.height > 0 ? screen.y / Screen.height : -1f;
            if (screen.z <= 0f || vx < 0.05f || vx > 0.95f || vy < 0.14f || vy > 0.86f)
            {
                w.go.SetActive(false);
                return;
            }

            w.go.SetActive(true);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_container, screen, null, out Vector2 localPos);
            w.rect.anchoredPosition = localPos;
            w.label.text = title;
            w.hpFill.color = hpColor;
            w.hpFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(hpNorm), 1f);
            w.subFill.color = subColor;
            w.subFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(subNorm), 1f);
        }

        private BarWidget CreateWidget()
        {
            var go = new GameObject("WorldBar", typeof(RectTransform));
            go.transform.SetParent(_container, false);
            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(118f, 30f);

            var lbl = SurvivalUIPrimitives.CreateText("Label", rect, _font, string.Empty, 9, FontStyle.Bold, SurvivalUIPrimitives.TextLight, TextAnchor.LowerCenter);
            SurvivalUIPrimitives.SetRect(lbl.rectTransform, new Vector2(0f, 0.55f), new Vector2(1f, 1.35f), Vector2.zero, Vector2.zero);

            var hpTrack = new GameObject("HPTrack", typeof(RectTransform), typeof(Image));
            hpTrack.transform.SetParent(rect, false);
            hpTrack.GetComponent<Image>().color = new Color(0.03f, 0.06f, 0.10f, 0.85f);
            hpTrack.GetComponent<Image>().raycastTarget = false;
            var hpTrackRect = hpTrack.GetComponent<RectTransform>();
            SurvivalUIPrimitives.SetRect(hpTrackRect, new Vector2(0f, 0.25f), new Vector2(1f, 0.52f), Vector2.zero, Vector2.zero);

            var hpFillGO = new GameObject("HPFill", typeof(RectTransform), typeof(Image));
            hpFillGO.transform.SetParent(hpTrackRect, false);
            var hpFill = hpFillGO.GetComponent<Image>();
            hpFill.raycastTarget = false;
            SurvivalUIPrimitives.Stretch(hpFill.rectTransform);

            var subTrack = new GameObject("SubTrack", typeof(RectTransform), typeof(Image));
            subTrack.transform.SetParent(rect, false);
            subTrack.GetComponent<Image>().color = new Color(0.03f, 0.06f, 0.10f, 0.72f);
            subTrack.GetComponent<Image>().raycastTarget = false;
            var subTrackRect = subTrack.GetComponent<RectTransform>();
            SurvivalUIPrimitives.SetRect(subTrackRect, new Vector2(0f, 0.04f), new Vector2(1f, 0.22f), Vector2.zero, Vector2.zero);

            var subFillGO = new GameObject("SubFill", typeof(RectTransform), typeof(Image));
            subFillGO.transform.SetParent(subTrackRect, false);
            var subFill = subFillGO.GetComponent<Image>();
            subFill.raycastTarget = false;
            SurvivalUIPrimitives.Stretch(subFill.rectTransform);

            return new BarWidget
            {
                go = go,
                rect = rect,
                label = lbl,
                hpFill = hpFill,
                subFill = subFill
            };
        }
    }
}
