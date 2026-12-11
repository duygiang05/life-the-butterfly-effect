using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Life.UnityClient.UI
{
    /// <summary>
    /// Warm Cozy Isometric palette & uGUI/TMP factory helpers matching GDD Section 10.1.
    /// </summary>
    public static class UiTheme
    {
        public static readonly Color CreamBg = Hex("#F7F2E8");
        public static readonly Color PanelBg = Hex("#FFFDF8");
        public static readonly Color InkText = Hex("#253344");
        public static readonly Color MutedText = Hex("#5B6B7C");
        public static readonly Color PrimaryGreen = Hex("#4D756D");
        public static readonly Color SecondaryGold = Hex("#D4A75D");
        public static readonly Color AccentBlue = Hex("#507FA7");
        public static readonly Color ErrorRed = Hex("#A64C43");
        public static readonly Color SoftBorder = Hex("#CDC7BB");
        public static readonly Color ModalBackdrop = new Color(0.10f, 0.14f, 0.18f, 0.62f);

        public static Color Hex(string hex)
        {
            Color c;
            return ColorUtility.TryParseHtmlString(hex, out c) ? c : Color.white;
        }

        private static TMP_FontAsset _cachedFont;

        public static TMP_FontAsset ResolveFont()
        {
            if (_cachedFont == null)
            {
                _cachedFont = Resources.Load<TMP_FontAsset>("Fonts/LifeVietnameseFont");
            }
            return _cachedFont != null ? _cachedFont : TMP_Settings.defaultFontAsset;
        }

        public static RectTransform CreatePanel(Transform parent, string name, Color bgColor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = bgColor;
            return go.GetComponent<RectTransform>();
        }

        public static TextMeshProUGUI CreateText(Transform parent, string name, string text, float fontSize, Color color, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset font = ResolveFont();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        public static Button CreateButton(Transform parent, string name, string label, Color bgColor, Color textColor, float fontSize, UnityAction onClick)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = bgColor;
            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            ColorBlock colors = btn.colors;
            colors.normalColor = bgColor;
            colors.highlightedColor = Color.Lerp(bgColor, Color.white, 0.12f);
            colors.pressedColor = Color.Lerp(bgColor, Color.black, 0.15f);
            colors.disabledColor = new Color(0.75f, 0.74f, 0.71f, 0.85f);
            btn.colors = colors;

            if (onClick != null) btn.onClick.AddListener(onClick);

            TextMeshProUGUI tmp = CreateText(go.transform, "Label", label, fontSize, textColor, TextAlignmentOptions.Center);
            RectTransform tr = tmp.rectTransform;
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(12f, 6f);
            tr.offsetMax = new Vector2(-12f, -6f);

            LayoutElement le = go.AddComponent<LayoutElement>();
            le.minHeight = 62f; // Ensures >= 48dp touch target on Android landscape
            le.preferredHeight = 68f;
            return btn;
        }

        public static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
