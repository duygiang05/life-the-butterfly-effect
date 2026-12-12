using System;
using System.Threading;
using Life.Domain.Commands;
using Life.UnityClient.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Life.UnityClient.UI
{
    /// <summary>
    /// Character Creator scene controller (GDD Section 2.3 & 9).
    /// Allows choosing fictional name, background, seed, and layered avatar appearance without
    /// scoring appearance or writing junk saves on Back.
    /// </summary>
    public sealed class CharacterCreatorController : MonoBehaviour
    {
        private TMP_InputField _nameInput;
        private TMP_InputField _seedInput;
        private TextMeshProUGUI _backgroundText;
        private TextMeshProUGUI _avatarPreviewText;
        private TextMeshProUGUI _errorText;
        private Image _avatarSwatch;
        private Button _confirmButton;

        private int _backgroundIndex;
        private int _baseIndex;
        private int _hairIndex;
        private int _outfitIndex;

        private static readonly string[] BackgroundIds = new string[] { "neighborhood_balanced", "rural_cozy" };
        private static readonly string[] BackgroundLabels = new string[]
        {
            "Phường Nắng Mới (Đô thị ấm cúng • 300.000 ₫)",
            "Thị trấn Đồng Xanh (Nông thôn yên bình • 200.000 ₫)"
        };
        private static readonly Color[] OutfitColors = new Color[]
        {
            UiTheme.PrimaryGreen, UiTheme.AccentBlue, UiTheme.SecondaryGold
        };

        private void Start()
        {
            BuildUi();
            RefreshPreview();
        }

        private void BuildUi()
        {
            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject cgo = new GameObject("CreatorCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = cgo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                CanvasScaler scaler = cgo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
            }

            RectTransform bg = UiTheme.CreatePanel(canvas.transform, "Backdrop", UiTheme.CreamBg, false);
            UiTheme.StretchFull(bg);

            GameObject safeGo = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaFitter));
            safeGo.transform.SetParent(bg, false);
            RectTransform root = safeGo.GetComponent<RectTransform>();
            UiTheme.StretchFull(root);

            RectTransform card = UiTheme.CreatePanel(root, "CreatorCard", UiTheme.PanelBg);
            card.anchorMin = new Vector2(0.08f, 0.06f);
            card.anchorMax = new Vector2(0.92f, 0.94f);
            card.offsetMin = Vector2.zero;
            card.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(36, 36, 26, 26);
            vlg.spacing = 14f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            UiTheme.CreateText(card, "Header", "Tạo nhân vật mới (Bắt đầu ở tuổi 6 • 3 AP / quý)", 34f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left);

            Transform form = UiTheme.CreateScrollList(card, "CreatorScroll", 14f);

            // Name input
            UiTheme.CreateText(form, "NameLabel", "Tên nhân vật hư cấu:", 23f, UiTheme.InkText, TextAlignmentOptions.Left);
            _nameInput = CreateInputField(form, "NameInput", "Minh An");

            // Seed input
            UiTheme.CreateText(form, "SeedLabel", "Seed thế giới (tùy chọn — để trống để tự sinh):", 23f, UiTheme.InkText, TextAlignmentOptions.Left);
            _seedInput = CreateInputField(form, "SeedInput", "");

            // Background selector
            _backgroundText = UiTheme.CreateText(form, "BgLabel", "", 23f, UiTheme.InkText, TextAlignmentOptions.Left);
            UiTheme.CreateButton(form, "BtnCycleBg", "Đổi bối cảnh xuất phát", UiTheme.AccentBlue, Color.white, 23f, delegate
            {
                _backgroundIndex = (_backgroundIndex + 1) % BackgroundIds.Length;
                RefreshPreview();
            });

            // Avatar customization row
            RectTransform avatarRow = UiTheme.CreatePanel(form, "AvatarRow", UiTheme.CreamBg);
            HorizontalLayoutGroup ahlg = avatarRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            ahlg.padding = new RectOffset(16, 16, 12, 12);
            ahlg.spacing = 18f;
            ahlg.childControlWidth = true;
            ahlg.childControlHeight = true;
            LayoutElement ale = avatarRow.gameObject.AddComponent<LayoutElement>();
            ale.minHeight = 96f;

            RectTransform swatchRt = UiTheme.CreatePanel(avatarRow, "AvatarSwatch", OutfitColors[0]);
            _avatarSwatch = swatchRt.GetComponent<Image>();
            LayoutElement swLe = swatchRt.gameObject.AddComponent<LayoutElement>();
            swLe.minWidth = 80f;
            swLe.preferredWidth = 80f;
            swLe.minHeight = 80f;

            _avatarPreviewText = UiTheme.CreateText(avatarRow, "AvatarPreview", "", 21f, UiTheme.InkText, TextAlignmentOptions.Left);
            UiTheme.CreateButton(avatarRow, "BtnCycleAvatar", "Đổi trang phục / kiểu tóc", UiTheme.SecondaryGold, UiTheme.InkText, 21f, delegate
            {
                _outfitIndex = (_outfitIndex + 1) % OutfitColors.Length;
                _hairIndex = (_hairIndex + 1) % 6;
                _baseIndex = (_baseIndex + 1) % 3;
                RefreshPreview();
            });

            _errorText = UiTheme.CreateText(card, "ErrorText", "", 21f, UiTheme.ErrorRed, TextAlignmentOptions.Left);

            // Pinned Footer buttons (never clip off-screen!)
            RectTransform footer = UiTheme.CreatePanel(card, "Footer", Color.clear, false);
            HorizontalLayoutGroup fhlg = footer.gameObject.AddComponent<HorizontalLayoutGroup>();
            fhlg.spacing = 24f;
            fhlg.childControlWidth = true;
            fhlg.childControlHeight = true;

            UiTheme.CreateButton(footer, "BtnBack", "Quay lại Menu", UiTheme.SoftBorder, UiTheme.InkText, 25f, OnBackClicked);
            _confirmButton = UiTheme.CreateButton(footer, "BtnConfirm", "Bắt đầu cuộc đời", UiTheme.PrimaryGreen, Color.white, 26f, OnConfirmClicked);
        }

        private void RefreshPreview()
        {
            _backgroundText.text = "Bối cảnh: " + BackgroundLabels[_backgroundIndex];
            _avatarSwatch.color = OutfitColors[_outfitIndex % OutfitColors.Length];
            _avatarPreviewText.text = "Avatar: Mẫu #" + (_baseIndex + 1) + " • Tóc #" + (_hairIndex + 1) + " • Trang phục #" + (_outfitIndex + 1) + "\n(Không chấm điểm ngoại hình — chỉ mang tính thể hiện cá nhân)";
        }

        private async void OnBackClicked()
        {
            // Back never writes a junk save (GDD Section 9)
            if (Bootstrapper.Instance != null && Bootstrapper.Instance.Router != null)
            {
                await Bootstrapper.Instance.Router.LoadSceneAsync(SceneIds.MainMenu, null, CancellationToken.None);
            }
        }

        private async void OnConfirmClicked()
        {
            if (Bootstrapper.Instance == null || !Bootstrapper.Instance.IsInitialized)
            {
                _errorText.text = "Hệ thống chưa khởi tạo. Hãy bắt đầu từ scene Bootstrap.";
                return;
            }

            _confirmButton.interactable = false;
            _errorText.text = "Đang khởi tạo cuộc đời mới...";

            string playerName = string.IsNullOrWhiteSpace(_nameInput.text) ? "Minh An" : _nameInput.text.Trim();
            string saveId = "life_" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            CommandResult res = await Bootstrapper.Instance.CreateLifeAndStartAsync(
                saveId,
                playerName,
                "bạn",
                BackgroundIds[_backgroundIndex],
                _seedInput.text != null ? _seedInput.text.Trim() : string.Empty,
                _baseIndex,
                _hairIndex,
                _outfitIndex);

            if (!res.Success)
            {
                _errorText.text = res.Error != null ? res.Error.Message : "Không thể tạo cuộc đời mới.";
                _confirmButton.interactable = true;
            }
        }

        private static TMP_InputField CreateInputField(Transform parent, string name, string defaultValue)
        {
            RectTransform bg = UiTheme.CreatePanel(parent, name, UiTheme.CreamBg);
            LayoutElement le = bg.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 64f;
            le.preferredHeight = 68f;

            GameObject textArea = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
            textArea.transform.SetParent(bg, false);
            RectTransform taRt = textArea.GetComponent<RectTransform>();
            taRt.anchorMin = Vector2.zero;
            taRt.anchorMax = Vector2.one;
            taRt.offsetMin = new Vector2(16f, 8f);
            taRt.offsetMax = new Vector2(-16f, -8f);

            TextMeshProUGUI textComp = UiTheme.CreateText(textArea.transform, "Text", defaultValue, 26f, UiTheme.InkText, TextAlignmentOptions.Left);
            UiTheme.StretchFull(textComp.rectTransform);

            TextMeshProUGUI placeholder = UiTheme.CreateText(textArea.transform, "Placeholder", "Nhập tại đây...", 24f, UiTheme.MutedText, TextAlignmentOptions.Left);
            UiTheme.StretchFull(placeholder.rectTransform);

            TMP_InputField input = bg.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = taRt;
            input.textComponent = textComp;
            input.placeholder = placeholder;
            input.text = defaultValue;
            return input;
        }
    }
}
