using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SurvivalTerminal.UI
{
    /// <summary>
    /// Shared sci-fi palette, procedural sprite generators, and uGUI factory helpers
    /// keeping all runtime UI prefab-free and safe for headless CI builds.
    /// </summary>
    public static class SurvivalUIPrimitives
    {
        public static readonly Color PanelBg = new Color(0.05f, 0.09f, 0.14f, 0.84f);
        public static readonly Color PanelDark = new Color(0.03f, 0.06f, 0.10f, 0.94f);
        public static readonly Color SlotBg = new Color(0.08f, 0.13f, 0.20f, 0.88f);
        public static readonly Color BorderCyan = new Color(0.13f, 0.90f, 1.00f, 0.94f);
        public static readonly Color AccentOrange = new Color(1.00f, 0.48f, 0.18f, 0.94f);
        public static readonly Color AccentGreen = new Color(0.24f, 0.94f, 0.62f, 0.94f);
        public static readonly Color AccentYellow = new Color(1.00f, 0.82f, 0.28f, 0.94f);
        public static readonly Color AccentRed = new Color(1.00f, 0.24f, 0.40f, 0.96f);
        public static readonly Color AccentMagenta = new Color(0.96f, 0.20f, 0.56f, 0.96f);
        public static readonly Color TextLight = new Color(0.91f, 0.96f, 0.99f, 1f);
        public static readonly Color TextMuted = new Color(0.62f, 0.73f, 0.84f, 1f);
        public static readonly Color TextDark = new Color(0.03f, 0.08f, 0.12f, 1f);

        public static Font LoadBuiltinFont()
        {
            Font font = Resources.Load<Font>("Fonts/SurvivalUI_Font");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            return font;
        }

        public static Sprite CreateCircleSprite(int size)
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

        public static Sprite CreateRoundedSprite(int size, int radius)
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
            var border = new Vector4(radius, radius, radius, radius);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        public static RectTransform CreatePanel(
            string name,
            RectTransform parent,
            Sprite roundedSprite,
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
            img.sprite = roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            return rect;
        }

        public static Button CreateButton(
            string name,
            RectTransform parent,
            Sprite sprite,
            bool sliced,
            Font font,
            string label,
            int fontSize,
            Vector2 size,
            Color bgColor,
            Color textColor,
            UnityAction onClick,
            out Text outLabel,
            out Image outImage)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = size;

            outImage = go.GetComponent<Image>();
            outImage.sprite = sprite;
            outImage.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            outImage.color = bgColor;

            var btn = go.GetComponent<Button>();
            btn.onClick.AddListener(onClick);

            outLabel = CreateText("Label", rect, font, label, fontSize, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
            Stretch(outLabel.rectTransform);
            return btn;
        }

        public static Text CreateText(
            string name,
            RectTransform parent,
            Font font,
            string content,
            int fontSize,
            FontStyle style,
            Color color,
            TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = align;
            text.raycastTarget = false;
            return text;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public static void SetRect(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }
}
