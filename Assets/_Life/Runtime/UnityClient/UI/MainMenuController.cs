using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using Life.Domain.Commands;
using Life.UnityClient.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Life.UnityClient.UI
{
    /// <summary>
    /// Main Menu controller backed by real save slot data from IGameGateway (GDD Section 8.1 / 9).
    /// Supports Continue, New Life, Save Slots inspection (with corrupt-save feedback), Settings, and Credits.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        private RectTransform _root;
        private Button _continueButton;
        private TextMeshProUGUI _continueSubtext;
        private TextMeshProUGUI _statusText;
        private RectTransform _slotsModal;
        private Transform _slotsListContainer;
        private RectTransform _settingsModal;
        private RectTransform _creditsModal;
        private RectTransform _updateModal;
        private TextMeshProUGUI _updateHeaderText;
        private TextMeshProUGUI _updateBodyText;
        private TextMeshProUGUI _updateProgressText;
        private RectTransform _updateProgressFill;
        private Button _updateInstallBtn;
        private AppReleaseInfo _pendingUpdate;

        private string _latestValidSaveId;

        private async void Start()
        {
            BuildUi();
            await RefreshSlotsAsync();
            BindUpdater();
        }

        private void OnDestroy()
        {
            if (Bootstrapper.Instance != null && Bootstrapper.Instance.Updater != null)
            {
                Bootstrapper.Instance.Updater.UpdateAvailable -= OnUpdateAvailable;
                Bootstrapper.Instance.Updater.DownloadProgressChanged -= OnUpdateProgressChanged;
            }
        }

        private void BindUpdater()
        {
            if (Bootstrapper.Instance == null || Bootstrapper.Instance.Updater == null) return;
            AppUpdateService updater = Bootstrapper.Instance.Updater;
            updater.UpdateAvailable += OnUpdateAvailable;
            updater.DownloadProgressChanged += OnUpdateProgressChanged;
            if (updater.AvailableUpdate != null)
            {
                OnUpdateAvailable(updater.AvailableUpdate);
            }
        }

        private void OnUpdateAvailable(AppReleaseInfo info)
        {
            if (info == null || _updateModal == null) return;
            _pendingUpdate = info;
            if (_updateHeaderText != null)
            {
                _updateHeaderText.text = "Phiên bản mới " + info.VersionString + " đã sẵn sàng! (Hiện tại: " + UnityEngine.Application.version + ")";
            }
            if (_updateBodyText != null)
            {
                string sizeStr = info.ApkSizeBytes > 0 ? ("\nDung lượng gói cài đặt: " + (info.ApkSizeBytes / (1024f * 1024f)).ToString("F1", CultureInfo.InvariantCulture) + " MB") : "";
                _updateBodyText.text = (string.IsNullOrEmpty(info.ReleaseNotes) ? "Cập nhật cải tiến đồ họa, trải nghiệm và sửa lỗi." : info.ReleaseNotes) +
                    sizeStr + "\n\nLưu ý: Cập nhật trực tiếp trong ứng dụng, KHÔNG cần cắm cáp USB và giữ nguyên toàn bộ bản lưu hiện tại của bạn.";
            }
            if (_updateProgressText != null) _updateProgressText.text = "Bấm 'Cập nhật ngay' để tải và cài đặt tự động.";
            if (_updateProgressFill != null) _updateProgressFill.anchorMax = new Vector2(0f, 1f);
            if (_updateInstallBtn != null) _updateInstallBtn.interactable = true;
            _updateModal.gameObject.SetActive(true);
        }

        private void OnUpdateProgressChanged(float pct, string msg)
        {
            if (_updateProgressText != null) _updateProgressText.text = msg;
            if (_updateProgressFill != null) _updateProgressFill.anchorMax = new Vector2(Mathf.Clamp01(pct), 1f);
        }

        private void BuildUi()
        {
            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject cgo = new GameObject("MainMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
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
            _root = safeGo.GetComponent<RectTransform>();
            UiTheme.StretchFull(_root);

            // Title block (left)
            RectTransform titleCard = UiTheme.CreatePanel(_root, "TitleCard", UiTheme.PanelBg);
            titleCard.anchorMin = new Vector2(0.05f, 0.10f);
            titleCard.anchorMax = new Vector2(0.52f, 0.90f);
            titleCard.offsetMin = Vector2.zero;
            titleCard.offsetMax = Vector2.zero;

            VerticalLayoutGroup titleVlg = titleCard.gameObject.AddComponent<VerticalLayoutGroup>();
            titleVlg.padding = new RectOffset(40, 40, 48, 40);
            titleVlg.spacing = 18f;
            titleVlg.childControlWidth = true;
            titleVlg.childControlHeight = true;
            titleVlg.childForceExpandHeight = false;

            UiTheme.CreateText(titleCard, "GameTitle", "LIFE", 98f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left, true);
            UiTheme.CreateText(titleCard, "Subtitle", "THE BUTTERFLY EFFECT", 34f, UiTheme.GoldTextDark, TextAlignmentOptions.Left, true);
            UiTheme.CreateText(titleCard, "Tagline",
                "Mô phỏng một đời người trong thành phố 2.5D Isometric ấm áp.\nDi chuyển tự do 360°, khám phá 3 khu phố & 5 tòa nhà nội thất, trải nghiệm Hiệu ứng Cánh Bướm.",
                25f, UiTheme.InkText, TextAlignmentOptions.Left);
            _statusText = UiTheme.CreateText(titleCard, "StatusText", "Chế độ Solo Offline • Phiên bản " + UnityEngine.Application.version + " (3 khu phố • 5 nội thất • 255 sự kiện)", 21f, UiTheme.MutedText, TextAlignmentOptions.Left, true);

            // Action menu (right)
            RectTransform menuCard = UiTheme.CreatePanel(_root, "MenuCard", UiTheme.PanelBg);
            menuCard.anchorMin = new Vector2(0.56f, 0.10f);
            menuCard.anchorMax = new Vector2(0.95f, 0.90f);
            menuCard.offsetMin = Vector2.zero;
            menuCard.offsetMax = Vector2.zero;

            VerticalLayoutGroup menuVlg = menuCard.gameObject.AddComponent<VerticalLayoutGroup>();
            menuVlg.padding = new RectOffset(36, 36, 36, 36);
            menuVlg.spacing = 18f;
            menuVlg.childControlWidth = true;
            menuVlg.childControlHeight = true;
            menuVlg.childForceExpandHeight = false;

            _continueButton = UiTheme.CreateButton(menuCard, "BtnContinue", "Tiếp tục cuộc đời", UiTheme.PrimaryGreen, Color.white, 30f, OnContinueClicked);
            _continueSubtext = UiTheme.CreateText(menuCard, "ContinueInfo", "Đang kiểm tra dữ liệu lưu...", 20f, UiTheme.MutedText, TextAlignmentOptions.Center);
            UiTheme.CreateButton(menuCard, "BtnNewLife", "Bắt đầu cuộc đời mới", UiTheme.SecondaryGold, UiTheme.InkText, 30f, OnNewLifeClicked);
            UiTheme.CreateButton(menuCard, "BtnSlots", "Danh sách bản lưu", UiTheme.AccentBlue, Color.white, 28f, OnOpenSlotsClicked);
            UiTheme.CreateButton(menuCard, "BtnSettings", "Cài đặt", UiTheme.SoftBorder, UiTheme.InkText, 26f, OnOpenSettingsClicked);
            UiTheme.CreateButton(menuCard, "BtnCredits", "Giới thiệu & Giấy phép", UiTheme.SoftBorder, UiTheme.InkText, 26f, OnOpenCreditsClicked);

            BuildSlotsModal();
            BuildSettingsModal();
            BuildCreditsModal();
            BuildUpdateModal();
        }

        private async System.Threading.Tasks.Task RefreshSlotsAsync()
        {
            if (Bootstrapper.Instance == null || !Bootstrapper.Instance.IsInitialized)
            {
                _continueButton.interactable = false;
                _continueSubtext.text = "Chưa có dữ liệu lưu (chạy từ scene Bootstrap).";
                return;
            }

            List<SaveSlotSummary> slots = await Bootstrapper.Instance.ListSavesAsync();
            _latestValidSaveId = null;
            SaveSlotSummary latest = null;

            for (int i = 0; i < slots.Count; i++)
            {
                SaveSlotSummary s = slots[i];
                if (!s.IsCorrupted)
                {
                    if (latest == null || string.CompareOrdinal(s.UpdatedAtUtc, latest.UpdatedAtUtc) > 0)
                    {
                        latest = s;
                    }
                }
            }

            if (latest != null)
            {
                _latestValidSaveId = latest.SaveId;
                _continueButton.interactable = true;
                _continueSubtext.text = latest.PlayerName + " • " + latest.AgeYears + " tuổi • Q" + latest.QuarterOfYear + "/" + latest.CalendarYear + " • " + latest.CashVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫";
            }
            else
            {
                _continueButton.interactable = false;
                _continueSubtext.text = "Chưa có cuộc đời nào được lưu. Hãy chọn Bắt đầu cuộc đời mới!";
            }

            // Populate Slots list UI
            if (_slotsListContainer != null)
            {
                for (int c = _slotsListContainer.childCount - 1; c >= 0; c--)
                {
                    Destroy(_slotsListContainer.GetChild(c).gameObject);
                }

                if (slots.Count == 0)
                {
                    UiTheme.CreateText(_slotsListContainer, "EmptySlots", "Chưa có bản lưu nào.", 24f, UiTheme.MutedText, TextAlignmentOptions.Center);
                }
                else
                {
                    for (int i = 0; i < slots.Count; i++)
                    {
                        SaveSlotSummary s = slots[i];
                        string label = s.IsCorrupted
                            ? ("[LỖI] " + s.SaveId + " — " + s.ErrorMessage)
                            : ((string.IsNullOrEmpty(s.DisplayName) ? s.PlayerName : s.DisplayName) + " • " + s.AgeYears + " tuổi • Q" + s.QuarterOfYear + "/" + s.CalendarYear);
                        Color bg = s.IsCorrupted ? UiTheme.ErrorRed : UiTheme.PrimaryGreen;
                        string capturedId = s.SaveId;
                        Button b = UiTheme.CreateButton(_slotsListContainer, "Slot_" + s.SaveId, label, bg, Color.white, 22f, delegate
                        {
                            OnLoadSpecificSlot(capturedId);
                        });
                        b.interactable = !s.IsCorrupted;
                    }
                }

                // Import latest backup into a brand-new slot (never overwrites existing saves!)
                UiTheme.CreateButton(_slotsListContainer, "BtnImportBackup", "Khôi phục từ tệp sao lưu mới nhất (tạo ô lưu mới)", UiTheme.SecondaryGold, UiTheme.InkText, 21f, async delegate
                {
                    if (Bootstrapper.Instance == null) return;
                    SaveSlotSummary imported = await Bootstrapper.Instance.ImportLatestBackupAsync();
                    if (imported != null)
                    {
                        await RefreshSlotsAsync();
                    }
                });
            }
        }

        private async void OnContinueClicked()
        {
            if (!string.IsNullOrEmpty(_latestValidSaveId) && Bootstrapper.Instance != null)
            {
                await Bootstrapper.Instance.LoadSaveAndEnterWorldAsync(_latestValidSaveId);
            }
        }

        private async void OnLoadSpecificSlot(string saveId)
        {
            if (Bootstrapper.Instance != null)
            {
                await Bootstrapper.Instance.LoadSaveAndEnterWorldAsync(saveId);
            }
        }

        private async void OnNewLifeClicked()
        {
            if (Bootstrapper.Instance != null && Bootstrapper.Instance.Router != null)
            {
                await Bootstrapper.Instance.Router.LoadSceneAsync(SceneIds.CharacterCreator, null, CancellationToken.None);
            }
        }

        private async void OnOpenSlotsClicked()
        {
            await RefreshSlotsAsync();
            _slotsModal.gameObject.SetActive(true);
        }

        private void OnOpenSettingsClicked() { _settingsModal.gameObject.SetActive(true); }
        private void OnOpenCreditsClicked() { _creditsModal.gameObject.SetActive(true); }

        private void BuildSlotsModal()
        {
            _slotsModal = CreateModalShell("SlotsModal", "Danh sách bản lưu (Solo Offline)", out Transform body);
            _slotsListContainer = body;
            _slotsModal.gameObject.SetActive(false);
        }

        private void BuildSettingsModal()
        {
            _settingsModal = CreateModalShell("SettingsModal", "Cài đặt", out Transform body);
            var settings = Bootstrapper.Instance != null ? Bootstrapper.Instance.Settings : new SettingsService();

            TextMeshProUGUI tapLabel = UiTheme.CreateText(body, "TapLabel", "Chạm để di chuyển (Tap-to-move): " + (settings.TapToMoveEnabled ? "BẬT" : "TẮT"), 24f, UiTheme.InkText, TextAlignmentOptions.Left);
            UiTheme.CreateButton(body, "ToggleTap", "Đổi chế độ Tap-to-move", UiTheme.AccentBlue, Color.white, 24f, delegate
            {
                settings.TapToMoveEnabled = !settings.TapToMoveEnabled;
                tapLabel.text = "Chạm để di chuyển (Tap-to-move): " + (settings.TapToMoveEnabled ? "BẬT" : "TẮT");
            });

            TextMeshProUGUI motionLabel = UiTheme.CreateText(body, "MotionLabel", "Giảm chuyển động (Reduced Motion): " + (settings.ReducedMotion ? "BẬT" : "TẮT"), 24f, UiTheme.InkText, TextAlignmentOptions.Left);
            UiTheme.CreateButton(body, "ToggleMotion", "Đổi chế độ Giảm chuyển động", UiTheme.AccentBlue, Color.white, 24f, delegate
            {
                settings.ReducedMotion = !settings.ReducedMotion;
                motionLabel.text = "Giảm chuyển động (Reduced Motion): " + (settings.ReducedMotion ? "BẬT" : "TẮT");
            });

            TextMeshProUGUI musicLabel = UiTheme.CreateText(body, "MusicLabel", "Nhạc nền thư giãn: " + (settings.MusicVolume > 0.01f ? "BẬT" : "TẮT"), 24f, UiTheme.InkText, TextAlignmentOptions.Left);
            UiTheme.CreateButton(body, "ToggleMusic", "Bật / Tắt nhạc nền", UiTheme.PrimaryGreen, Color.white, 24f, delegate
            {
                settings.MusicVolume = settings.MusicVolume > 0.01f ? 0f : 0.40f;
                if (Bootstrapper.Instance != null && Bootstrapper.Instance.Audio != null)
                {
                    Bootstrapper.Instance.Audio.ApplySettings(settings);
                }
                musicLabel.text = "Nhạc nền thư giãn: " + (settings.MusicVolume > 0.01f ? "BẬT" : "TẮT");
            });

            TextMeshProUGUI sfxLabel = UiTheme.CreateText(body, "SfxLabel", "Âm thanh hiệu ứng: " + (settings.SfxVolume > 0.01f ? "BẬT" : "TẮT"), 24f, UiTheme.InkText, TextAlignmentOptions.Left);
            UiTheme.CreateButton(body, "ToggleSfx", "Bật / Tắt âm thanh hiệu ứng", UiTheme.SecondaryGold, UiTheme.InkText, 24f, delegate
            {
                settings.SfxVolume = settings.SfxVolume > 0.01f ? 0f : 0.75f;
                if (Bootstrapper.Instance != null && Bootstrapper.Instance.Audio != null)
                {
                    Bootstrapper.Instance.Audio.ApplySettings(settings);
                }
                sfxLabel.text = "Âm thanh hiệu ứng: " + (settings.SfxVolume > 0.01f ? "BẬT" : "TẮT");
            });

            TextMeshProUGUI textLabel = UiTheme.CreateText(body, "LargeTextLabel", "Chữ lớn dễ đọc (Large Text): " + (settings.LargeText ? "BẬT" : "TẮT"), 24f, UiTheme.InkText, TextAlignmentOptions.Left);
            UiTheme.CreateButton(body, "ToggleLargeText", "Đổi chế độ Chữ lớn", UiTheme.AccentBlue, Color.white, 24f, delegate
            {
                settings.LargeText = !settings.LargeText;
                textLabel.text = "Chữ lớn dễ đọc (Large Text): " + (settings.LargeText ? "BẬT" : "TẮT");
            });

            UiTheme.CreateButton(body, "ReplayGuide", "Xem lại hướng dẫn người chơi mới", UiTheme.SoftBorder, UiTheme.InkText, 22f, delegate
            {
                settings.OnboardingDone = false;
                _settingsModal.gameObject.SetActive(false);
            });

            TextMeshProUGUI updateCheckStatus = UiTheme.CreateText(body, "UpdateStatus", "Phiên bản hiện tại: v" + UnityEngine.Application.version + " (Tự động kiểm tra cập nhật khi có mạng)", 20f, UiTheme.MutedText, TextAlignmentOptions.Left);
            UiTheme.CreateButton(body, "BtnCheckUpdate", "Kiểm tra bản cập nhật mới ngay", UiTheme.PrimaryGreen, Color.white, 22f, async delegate
            {
                if (Bootstrapper.Instance == null || Bootstrapper.Instance.Updater == null) return;
                updateCheckStatus.text = "Đang kiểm tra bản mới trên GitHub Releases...";
                AppReleaseInfo found = await Bootstrapper.Instance.Updater.CheckForUpdatesAsync(true, CancellationToken.None);
                updateCheckStatus.text = Bootstrapper.Instance.Updater.LastStatusMessage;
                if (found != null)
                {
                    _settingsModal.gameObject.SetActive(false);
                }
            });

            _settingsModal.gameObject.SetActive(false);
        }

        private void BuildCreditsModal()
        {
            _creditsModal = CreateModalShell("CreditsModal", "Giới thiệu & Quyền riêng tư", out Transform body);
            UiTheme.CreateText(body, "CreditsBody",
                "LIFE — The Butterfly Effect (Unity 6 LTS • Offline 1.0 v1.0.0)\n\n" +
                "• 255 sự kiện tiếng Việt có chiều sâu nhân-quả (Butterfly Effect), 12 NPC sống, 14 hoạt động, 12 vật phẩm cửa hàng, 6 dự án cá nhân và 16 thành tựu.\n" +
                "• Hoàn toàn Offline-first: không thu thập dữ liệu cá nhân, không yêu cầu mạng hay đăng nhập.\n" +
                "• Bối cảnh Phường Nắng Mới hư cấu, tiền tệ hoàn toàn là tiền ảo (VND ảo trong game).\n" +
                "• Hỗ trợ Tạo nhánh thời gian song song & Sao lưu / Khôi phục tệp save an toàn (SHA-256).\n" +
                "• Font tiếng Việt: Inter (SIL OFL 1.1). Nghệ thuật HD 128-PPU nguyên bản (xem Assets/_Life/Art/asset-manifest.json).",
                22f, UiTheme.InkText, TextAlignmentOptions.Left);
            _creditsModal.gameObject.SetActive(false);
        }

        private void BuildUpdateModal()
        {
            _updateModal = CreateModalShell("UpdateModal", "Có bản cập nhật mới!", out Transform body);
            _updateHeaderText = UiTheme.CreateText(body, "UpdHead", "", 26f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left);
            _updateBodyText = UiTheme.CreateText(body, "UpdBody", "", 21f, UiTheme.InkText, TextAlignmentOptions.Left);

            // Visual download progress bar
            RectTransform track = UiTheme.CreatePanel(body, "UpdProgressTrack", new Color(0.84f, 0.82f, 0.77f, 1f), true);
            LayoutElement trLe = track.gameObject.AddComponent<LayoutElement>();
            trLe.minHeight = 28f;
            trLe.preferredHeight = 28f;

            _updateProgressFill = UiTheme.CreatePanel(track, "UpdProgressFill", UiTheme.PrimaryGreen, true);
            _updateProgressFill.anchorMin = Vector2.zero;
            _updateProgressFill.anchorMax = new Vector2(0f, 1f);
            _updateProgressFill.offsetMin = Vector2.zero;
            _updateProgressFill.offsetMax = Vector2.zero;

            _updateProgressText = UiTheme.CreateText(body, "UpdProgressTxt", "", 20f, UiTheme.MutedText, TextAlignmentOptions.Left);

            _updateInstallBtn = UiTheme.CreateButton(body, "BtnUpdateNow", "Cập nhật ngay (Tải & Cài trực tiếp)", UiTheme.PrimaryGreen, Color.white, 24f, async delegate
            {
                if (Bootstrapper.Instance == null || Bootstrapper.Instance.Updater == null || _pendingUpdate == null) return;
                _updateInstallBtn.interactable = false;
                UpdateInstallOutcome outcome = await Bootstrapper.Instance.Updater.DownloadAndInstallUpdateAsync(_pendingUpdate, CancellationToken.None);
                if (_updateProgressText != null) _updateProgressText.text = outcome.Message;
                _updateInstallBtn.interactable = true;
            });

            UiTheme.CreateButton(body, "BtnUpdateBrowser", "Mở trang tải trên trình duyệt (dự phòng)", UiTheme.AccentBlue, Color.white, 20f, delegate
            {
                string url = (_pendingUpdate != null && !string.IsNullOrEmpty(_pendingUpdate.ApkDownloadUrl))
                    ? _pendingUpdate.ApkDownloadUrl
                    : AppUpdateService.ReleasesPageUrl;
                UnityEngine.Application.OpenURL(url);
            });

            _updateModal.gameObject.SetActive(false);
        }

        private RectTransform CreateModalShell(string name, string title, out Transform bodyContainer)
        {
            RectTransform overlay = UiTheme.CreatePanel(_root, name, UiTheme.ModalBackdrop, false);
            UiTheme.StretchFull(overlay);

            RectTransform card = UiTheme.CreatePanel(overlay, "Card", UiTheme.PanelBg, true);
            card.anchorMin = new Vector2(0.16f, 0.12f);
            card.anchorMax = new Vector2(0.84f, 0.88f);
            card.offsetMin = Vector2.zero;
            card.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(32, 32, 26, 26);
            vlg.spacing = 14f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            UiTheme.CreateText(card, "Title", title, 32f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left);
            bodyContainer = UiTheme.CreateScrollList(card, "BodyScroll", 12f);

            UiTheme.CreateButton(card, "BtnClose", "Đóng", UiTheme.SoftBorder, UiTheme.InkText, 24f, delegate
            {
                overlay.gameObject.SetActive(false);
            });

            return overlay;
        }
    }
}
