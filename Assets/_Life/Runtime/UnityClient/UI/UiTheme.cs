using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Life.UnityClient.UI
{
    /// <summary>
    /// Modern Cozy Isometric uGUI/TMP theme with 9-slice rounded cards, pill buttons,
    /// touch-friendly ScrollRects, and visual StatBars (GDD Section 9 & 10.1).
    /// </summary>
    public static class UiTheme
    {
        public static readonly Color CreamBg = Hex("#F7F2E8");
        public static readonly Color PanelBg = Hex("#FFFDF8");
        public static readonly Color CardSoftBg = Hex("#F3ECE0");
        public static readonly Color InkText = Hex("#253344");
        public static readonly Color MutedText = Hex("#5B6B7C");
        public static readonly Color PrimaryGreen = Hex("#4D756D");
        public static readonly Color SecondaryGold = Hex("#D4A75D");
        public static readonly Color AccentBlue = Hex("#507FA7");
        public static readonly Color ErrorRed = Hex("#A64C43");
        public static readonly Color SoftBorder = Hex("#CDC7BB");
        public static readonly Color ModalBackdrop = new Color(0.09f, 0.13f, 0.17f, 0.64f);

        private static TMP_FontAsset _cachedFont;
        private static Sprite _cardSprite;
        private static Sprite _buttonSprite;

        public static Color Hex(string hex)
        {
            Color c;
            return ColorUtility.TryParseHtmlString(hex, out c) ? c : Color.white;
        }

        public static TMP_FontAsset ResolveFont()
        {
            if (_cachedFont == null)
            {
                _cachedFont = Resources.Load<TMP_FontAsset>("Fonts/LifeVietnameseFont");
            }
            return _cachedFont != null ? _cachedFont : TMP_Settings.defaultFontAsset;
        }

        public static Sprite ResolveCardSprite()
        {
            if (_cardSprite == null) _cardSprite = Resources.Load<Sprite>("UI/ui_card_9slice");
            return _cardSprite;
        }

        public static Sprite ResolveButtonSprite()
        {
            if (_buttonSprite == null) _buttonSprite = Resources.Load<Sprite>("UI/ui_button_9slice");
            return _buttonSprite;
        }

        public static Sprite ResolveStoryBanner(string category, bool isButterfly)
        {
            if (isButterfly)
            {
                Sprite bf = Resources.Load<Sprite>("Stories/story_butterfly");
                if (bf != null) return bf;
            }
            string key = "story_community";
            if (!string.IsNullOrEmpty(category))
            {
                switch (category.ToLowerInvariant())
                {
                    case "education":
                    case "childhood": key = "story_education"; break;
                    case "career":
                    case "project": key = "story_career"; break;
                    case "relationship": key = "story_relationship"; break;
                    case "family": key = "story_family"; break;
                    case "finance": key = "story_finance"; break;
                    case "hobby": key = "story_hobby"; break;
                    case "opportunity": key = "story_butterfly"; break;
                    default: key = "story_community"; break;
                }
            }
            return Resources.Load<Sprite>("Stories/" + key);
        }

        private static float ApplyTextScale(float baseSize)
        {
            bool large = Life.UnityClient.Core.Bootstrapper.Instance != null &&
                         Life.UnityClient.Core.Bootstrapper.Instance.Settings != null &&
                         Life.UnityClient.Core.Bootstrapper.Instance.Settings.LargeText;
            return large ? baseSize * 1.16f : baseSize;
        }

        public static RectTransform CreatePanel(Transform parent, string name, Color bgColor, bool rounded = true)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = bgColor;
            if (rounded && bgColor.a > 0.01f)
            {
                Sprite sp = ResolveCardSprite();
                if (sp != null)
                {
                    img.sprite = sp;
                    img.type = Image.Type.Sliced;
                }
            }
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
            tmp.fontSize = ApplyTextScale(fontSize);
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
            Sprite btnSp = ResolveButtonSprite();
            if (btnSp != null)
            {
                img.sprite = btnSp;
                img.type = Image.Type.Sliced;
            }

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            colors.disabledColor = new Color(0.78f, 0.78f, 0.78f, 0.65f);
            btn.colors = colors;

            if (onClick != null) btn.onClick.AddListener(onClick);

            TextMeshProUGUI tmp = CreateText(go.transform, "Label", label, fontSize, textColor, TextAlignmentOptions.Center);
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 13f;
            tmp.fontSizeMax = ApplyTextScale(fontSize);
            RectTransform tr = tmp.rectTransform;
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(10f, 5f);
            tr.offsetMax = new Vector2(-10f, -5f);

            LayoutElement le = go.AddComponent<LayoutElement>();
            le.minHeight = 60f;
            le.preferredHeight = 66f;
            return btn;
        }

        /// <summary>
        /// Creates a touch-scrollable vertical list container so long modals never clip on Android screens.
        /// </summary>
        public static Transform CreateScrollList(Transform parent, string name, float spacing = 12f)
        {
            GameObject scrollGo = new GameObject(name, typeof(RectTransform), typeof(ScrollRect), typeof(Image));
            scrollGo.transform.SetParent(parent, false);
            scrollGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            LayoutElement sle = scrollGo.AddComponent<LayoutElement>();
            sle.flexibleHeight = 1f;
            sle.minHeight = 200f;

            GameObject viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
            viewportGo.transform.SetParent(scrollGo.transform, false);
            viewportGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            RectTransform vpRt = viewportGo.GetComponent<RectTransform>();
            StretchFull(vpRt);

            GameObject contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(viewportGo.transform, false);
            RectTransform ctRt = contentGo.GetComponent<RectTransform>();
            ctRt.anchorMin = new Vector2(0f, 1f);
            ctRt.anchorMax = new Vector2(1f, 1f);
            ctRt.pivot = new Vector2(0.5f, 1f);
            ctRt.offsetMin = Vector2.zero;
            ctRt.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(4, 8, 4, 12);
            vlg.spacing = spacing;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect sr = scrollGo.GetComponent<ScrollRect>();
            sr.viewport = vpRt;
            sr.content = ctRt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 32f;

            return contentGo.transform;
        }

        public static void CreateStatBar(Transform parent, string label, int value, Color fillColor)
        {
            RectTransform row = CreatePanel(parent, "Stat_" + label, CardSoftBg, true);
            LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 52f;
            le.preferredHeight = 54f;

            HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(16, 16, 8, 8);
            hlg.spacing = 14f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            TextMeshProUGUI lbl = CreateText(row, "Name", label, 21f, InkText, TextAlignmentOptions.Left);
            LayoutElement lblLe = lbl.gameObject.AddComponent<LayoutElement>();
            lblLe.minWidth = 220f;
            lblLe.preferredWidth = 240f;

            RectTransform track = CreatePanel(row, "Track", new Color(0.84f, 0.82f, 0.77f, 1f), true);
            LayoutElement trLe = track.gameObject.AddComponent<LayoutElement>();
            trLe.flexibleWidth = 1f;
            trLe.minHeight = 24f;

            RectTransform fill = CreatePanel(track, "Fill", fillColor, true);
            float pct = Mathf.Clamp01(value / 100f);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(pct, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;

            TextMeshProUGUI valTxt = CreateText(row, "Val", value + "/100", 21f, InkText, TextAlignmentOptions.Right);
            LayoutElement valLe = valTxt.gameObject.AddComponent<LayoutElement>();
            valLe.minWidth = 90f;
            valLe.preferredWidth = 96f;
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
