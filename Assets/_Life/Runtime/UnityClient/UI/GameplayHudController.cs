using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using Life.Domain.Commands;
using Life.Domain.Economy;
using Life.Domain.Events;
using Life.Domain.Model;
using Life.Domain.World;
using Life.UnityClient.Core;
using Life.UnityClient.World;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Life.UnityClient.UI
{
    /// <summary>
    /// Upgraded M2 Cozy Gameplay HUD with rounded 9-slice cards, touch-scrollable modals,
    /// visual StatBars, Education & 8-Career panel, Fast-Forward (+1 Year), and Biography Summary.
    /// Reads exclusively from GameSnapshot and dispatches all actions through Bootstrapper/IGameGateway.
    /// </summary>
    public sealed class GameplayHudController : MonoBehaviour
    {
        private RectTransform _safeRoot;
        private TextMeshProUGUI _headerIdentityText;
        private TextMeshProUGUI _headerApText;
        private TextMeshProUGUI _headerCashText;
        private TextMeshProUGUI _toastText;
        private GameObject _toastBanner;
        private float _toastHideTime;

        private Button _interactButton;
        private TextMeshProUGUI _interactButtonLabel;
        private Button _advanceQuarterButton;
        private Button _fastForwardButton;
        private GameObject _busyOverlay;

        // Modals
        private GameObject _storyModal;
        private Image _storyBannerImage;
        private TextMeshProUGUI _storyTitle;
        private TextMeshProUGUI _storyBody;
        private TextMeshProUGUI _storyCausalText;
        private Button _storyWhyButton;
        private Transform _storyChoicesContainer;
        private GameObject _onboardingBanner;

        private GameObject _genericModal;
        private TextMeshProUGUI _genericTitle;
        private Transform _genericBodyContainer;

        private GameObject _errorModal;
        private TextMeshProUGUI _errorBody;

        private VirtualJoystick _joystick;
        private WorldMapController _worldMap;
        private GridMovementController _playerMove;
        private NpcWorldPresenter _npcPresenter;

        private MapPortal _nearestPortal;
        private NpcWorldActor _nearestNpc;
        private string _activePendingOccurrenceId;

        private void Start()
        {
            _worldMap = FindFirstObjectByType<WorldMapController>();
            _playerMove = FindFirstObjectByType<GridMovementController>();
            _npcPresenter = FindFirstObjectByType<NpcWorldPresenter>();

            BuildHud();

            if (_playerMove != null)
            {
                _playerMove.BindDependencies(_worldMap, _joystick);
            }

            if (Bootstrapper.Instance != null)
            {
                Bootstrapper.Instance.SnapshotChanged += OnSnapshotChanged;
                Bootstrapper.Instance.CommandBusyChanged += OnBusyChanged;
                Bootstrapper.Instance.ErrorOccurred += OnErrorOccurred;
                Bootstrapper.Instance.ToastMessage += OnToastMessage;
                if (Bootstrapper.Instance.Updater != null)
                {
                    Bootstrapper.Instance.Updater.UpdateAvailable += OnInGameUpdateAvailable;
                }

                if (Bootstrapper.Instance.CurrentSnapshot != null)
                {
                    OnSnapshotChanged(Bootstrapper.Instance.CurrentSnapshot);
                }
            }
        }

        private void OnDestroy()
        {
            if (Bootstrapper.Instance != null)
            {
                Bootstrapper.Instance.SnapshotChanged -= OnSnapshotChanged;
                Bootstrapper.Instance.CommandBusyChanged -= OnBusyChanged;
                Bootstrapper.Instance.ErrorOccurred -= OnErrorOccurred;
                Bootstrapper.Instance.ToastMessage -= OnToastMessage;
                if (Bootstrapper.Instance.Updater != null)
                {
                    Bootstrapper.Instance.Updater.UpdateAvailable -= OnInGameUpdateAvailable;
                }
            }
        }

        private void Update()
        {
            UpdateNearestInteractable();
            UpdateModalMovementLock();

            if (_toastBanner != null && _toastBanner.activeSelf && Time.unscaledTime >= _toastHideTime)
            {
                _toastBanner.SetActive(false);
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                HandleBackAction();
            }
        }

        private void HandleBackAction()
        {
            if (_errorModal != null && _errorModal.activeSelf)
            {
                _errorModal.SetActive(false);
                return;
            }
            if (_genericModal != null && _genericModal.activeSelf)
            {
                _genericModal.SetActive(false);
            }
        }

        private void UpdateModalMovementLock()
        {
            if (_playerMove == null) return;
            bool anyOpen = (_storyModal != null && _storyModal.activeSelf)
                        || (_genericModal != null && _genericModal.activeSelf)
                        || (_errorModal != null && _errorModal.activeSelf)
                        || (_busyOverlay != null && _busyOverlay.activeSelf);
            _playerMove.SetModalBlocked(anyOpen);
        }

        private void UpdateNearestInteractable()
        {
            if (_worldMap == null || _playerMove == null || _interactButton == null) return;
            GridCoord pPos = _playerMove.CurrentGrid;

            _nearestNpc = _npcPresenter != null ? _npcPresenter.FindNearestNpc(pPos, 2) : null;
            _nearestPortal = _worldMap.FindNearestPortal(pPos, 2);

            if (_nearestNpc != null)
            {
                _interactButton.interactable = true;
                _interactButtonLabel.text = "Gặp " + _nearestNpc.NpcName;
            }
            else if (_nearestPortal != null)
            {
                _interactButton.interactable = true;
                _interactButtonLabel.text = _nearestPortal.Label;
            }
            else
            {
                _interactButton.interactable = false;
                _interactButtonLabel.text = "Tương tác";
            }
        }

        private void OnSnapshotChanged(GameSnapshot snapshot)
        {
            if (snapshot == null || snapshot.State == null) return;
            GameState st = snapshot.State;
            PlayerState p = st.Player;

            if (_headerIdentityText != null)
            {
                string stage = AgeHelper.GetStageLabelVi(AgeHelper.GetStage(p.AgeQuarters));
                _headerIdentityText.text = p.Name + "  •  " + p.AgeYears + " tuổi (" + stage + ")  •  Q" + st.World.QuarterOfYear + "/" + st.World.CalendarYear;
            }
            if (_headerApText != null)
            {
                StringBuilder dots = new StringBuilder("AP ");
                for (int i = 0; i < p.ApMax; i++) dots.Append(i < p.ApCurrent ? "●" : "○");
                _headerApText.text = dots.ToString();
            }
            if (_headerCashText != null)
            {
                _headerCashText.text = p.CashVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫";
            }

            if (st.IsLifeCompleted)
            {
                ShowLifeSummaryModal(st);
                return;
            }

            EventOccurrence pending = st.GetPendingOccurrence();
            if (pending != null)
            {
                ShowStoryCardModal(st, pending);
            }
            else if (_storyModal != null)
            {
                _storyModal.SetActive(false);
                _activePendingOccurrenceId = null;
            }
        }

        private void OnBusyChanged(bool busy)
        {
            if (_busyOverlay != null) _busyOverlay.SetActive(busy);
            if (_advanceQuarterButton != null) _advanceQuarterButton.interactable = !busy;
            if (_fastForwardButton != null) _fastForwardButton.interactable = !busy;
        }

        private void OnErrorOccurred(string msg)
        {
            if (_errorModal != null && _errorBody != null)
            {
                _errorBody.text = msg;
                _errorModal.SetActive(true);
            }
        }

        private void OnToastMessage(string msg)
        {
            if (_toastBanner != null && _toastText != null)
            {
                _toastText.text = msg;
                _toastBanner.SetActive(true);
                _toastHideTime = Time.unscaledTime + 3.6f;
            }
        }

        private void OnInGameUpdateAvailable(AppReleaseInfo info)
        {
            if (info != null)
            {
                OnToastMessage("Đã có bản cập nhật mới v" + info.VersionString + "! Quay về Menu để cập nhật trực tiếp.");
            }
        }

        private async void OnInteractClicked()
        {
            if (_nearestNpc != null)
            {
                if (_nearestNpc.Animator != null && _playerMove != null)
                {
                    _nearestNpc.Animator.FaceTowards(_playerMove.transform.position);
                }
                OpenActivitiesForLocation(_nearestNpc.LocationId, "Gặp gỡ " + _nearestNpc.NpcName);
                return;
            }

            if (_nearestPortal != null)
            {
                if (_nearestPortal.LocationId == "home" && _worldMap.MapId != "home")
                {
                    if (Bootstrapper.Instance != null)
                    {
                        await Bootstrapper.Instance.SavePresentationAsync("home", "inside_door", 6, 2);
                        await Bootstrapper.Instance.Router.LoadSceneAsync(SceneIds.Home, "inside_door", CancellationToken.None);
                    }
                    return;
                }
                if (_nearestPortal.LocationId == "neighborhood" && _worldMap.MapId == "home")
                {
                    if (Bootstrapper.Instance != null)
                    {
                        await Bootstrapper.Instance.SavePresentationAsync("neighborhood", "home_door", 8, 20);
                        await Bootstrapper.Instance.Router.LoadSceneAsync(SceneIds.Neighborhood, "home_door", CancellationToken.None);
                    }
                    return;
                }

                OpenActivitiesForLocation(_nearestPortal.LocationId, _nearestPortal.Label);
            }
        }

        private async void OnAdvanceQuarterClicked()
        {
            if (Bootstrapper.Instance != null)
            {
                await Bootstrapper.Instance.AdvanceQuarterAsync();
            }
        }

        private async void OnFastForwardYearClicked()
        {
            if (Bootstrapper.Instance != null)
            {
                await Bootstrapper.Instance.FastForwardQuartersAsync(4);
            }
        }

        private void OpenActivitiesForLocation(string locationId, string headerTitle)
        {
            if (Bootstrapper.Instance == null || Bootstrapper.Instance.CurrentSnapshot == null) return;
            GameState st = Bootstrapper.Instance.CurrentSnapshot.State;
            GameCatalog catalog = Bootstrapper.Instance.Gateway.Catalog;

            ClearGenericModal(string.IsNullOrEmpty(headerTitle) ? "Hoạt động trong quý" : headerTitle);

            int shown = 0;
            for (int i = 0; i < catalog.Activities.Count; i++)
            {
                ActivityTemplate act = catalog.Activities[i];
                if (!string.IsNullOrEmpty(locationId) && !string.Equals(act.LocationId, locationId, StringComparison.Ordinal))
                {
                    continue;
                }

                shown++;
                bool ageOk = st.Player.AgeYears >= act.MinAge && st.Player.AgeYears <= act.MaxAge;
                bool apOk = st.Player.ApCurrent >= act.ApCost;
                bool cashOk = st.Player.CashVnd >= act.CashCostVnd;
                bool canDo = ageOk && apOk && cashOk;

                string reason = "";
                if (!ageOk) reason = " [Tuổi " + act.MinAge + "–" + act.MaxAge + "]";
                else if (!apOk) reason = " [Thiếu AP]";
                else if (!cashOk) reason = " [Thiếu tiền ảo]";

                string costStr = act.ApCost + " AP" + (act.CashCostVnd > 0 ? (" • " + act.CashCostVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫") : " • Miễn phí");
                string label = act.Label + "  (" + costStr + ")" + reason + "\n" + act.Description;

                string capturedActId = act.Id;
                Button b = UiTheme.CreateButton(
                    _genericBodyContainer,
                    "Act_" + act.Id,
                    label,
                    canDo ? UiTheme.PrimaryGreen : UiTheme.SoftBorder,
                    canDo ? Color.white : UiTheme.MutedText,
                    20f,
                    async delegate
                    {
                        _genericModal.SetActive(false);
                        await Bootstrapper.Instance.PerformActivityAsync(capturedActId);
                    });
                b.GetComponent<LayoutElement>().minHeight = 96f;
                b.GetComponent<LayoutElement>().preferredHeight = 102f;
                b.interactable = canDo;
            }

            if (shown == 0)
            {
                UiTheme.CreateText(_genericBodyContainer, "NoActs", "Hiện chưa có hoạt động riêng tại đây. Bạn có thể mở Bản đồ để chọn địa điểm khác.", 22f, UiTheme.MutedText, TextAlignmentOptions.Left);
            }

            _genericModal.SetActive(true);
        }

        private void OpenCareerEducationModal()
        {
            if (Bootstrapper.Instance == null || Bootstrapper.Instance.CurrentSnapshot == null) return;
            GameState st = Bootstrapper.Instance.CurrentSnapshot.State;
            PlayerState p = st.Player;

            ClearGenericModal("Giáo dục & Sự nghiệp");

            RectTransform summaryCard = UiTheme.CreatePanel(_genericBodyContainer, "EduCareerSummary", UiTheme.CardSoftBg, true);
            VerticalLayoutGroup svlg = summaryCard.gameObject.AddComponent<VerticalLayoutGroup>();
            svlg.padding = new RectOffset(20, 20, 14, 14);
            svlg.spacing = 6f;
            UiTheme.CreateText(summaryCard, "CurEdu", "Học vấn hiện tại: " + CareerEducationCatalog.GetEducationLabelVi(p.EducationStatus), 22f, UiTheme.InkText, TextAlignmentOptions.Left);
            UiTheme.CreateText(summaryCard, "CurJob", "Nghề nghiệp: " + CareerEducationCatalog.GetCareerLabelVi(p.CareerId, p.CareerLevel) + "  •  Thu nhập: " + p.QuarterIncomeVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫/quý", 22f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left);
            UiTheme.CreateText(summaryCard, "MarketSummary", "Chỉ số sinh hoạt: " + st.World.CostIndex + "  •  " + st.World.ActiveTrendSummary, 18f, UiTheme.MutedText, TextAlignmentOptions.Left);

            // Education paths section
            UiTheme.CreateText(_genericBodyContainer, "EduHeader", "Định hướng Học tập (1 AP):", 25f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left);
            for (int i = 0; i < CareerEducationCatalog.EducationPaths.Length; i++)
            {
                EducationPathDefinition edu = CareerEducationCatalog.EducationPaths[i];
                bool ageOk = p.AgeYears >= edu.MinAge;
                bool scholarship = p.GetStat(StatNames.Knowledge) >= edu.MinKnowledgeForScholarship && p.GetStat(StatNames.Persistence) >= 50;
                long fee = scholarship ? (edu.TuitionPerQuarterVnd / 4L) : edu.TuitionPerQuarterVnd;
                bool canEnroll = ageOk && p.ApCurrent >= 1 && p.CashVnd >= fee;

                string feeText = fee.ToString("N0", CultureInfo.InvariantCulture) + " ₫" + (scholarship ? " (Học bổng 75%!)" : "");
                string lockNote = !ageOk ? (" [Từ " + edu.MinAge + " tuổi]") : (p.CashVnd < fee ? " [Chưa đủ tiền ảo]" : (p.ApCurrent < 1 ? " [Hết AP]" : ""));
                string btnLabel = edu.DisplayName + " — " + feeText + lockNote + "\n" + edu.Description;

                string capEduId = edu.Id;
                Button b = UiTheme.CreateButton(_genericBodyContainer, "Edu_" + edu.Id, btnLabel,
                    canEnroll ? UiTheme.AccentBlue : UiTheme.SoftBorder,
                    canEnroll ? Color.white : UiTheme.MutedText, 19f,
                    async delegate
                    {
                        _genericModal.SetActive(false);
                        await Bootstrapper.Instance.ChooseEducationAsync(capEduId);
                    });
                b.GetComponent<LayoutElement>().minHeight = 94f;
                b.GetComponent<LayoutElement>().preferredHeight = 100f;
                b.interactable = canEnroll;
            }

            // 8 Career tracks section
            UiTheme.CreateText(_genericBodyContainer, "CareerHeader", "8 Nhóm Nghề Nghiệp — Ứng tuyển / Thăng tiến (1 AP):", 25f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left);
            for (int i = 0; i < CareerEducationCatalog.Careers.Length; i++)
            {
                CareerTrackDefinition tr = CareerEducationCatalog.Careers[i];
                bool ageOk = p.AgeYears >= tr.MinAge;
                bool canApply = ageOk && p.ApCurrent >= 1;
                int demand;
                if (!st.World.MarketDemand.TryGetValue(tr.MarketKey, out demand)) demand = 100;

                string actionWord = string.Equals(p.CareerId, tr.Id, StringComparison.Ordinal) ? "Xin thăng tiến" : "Ứng tuyển";
                string lockNote = !ageOk ? (" [Từ " + tr.MinAge + " tuổi]") : (p.ApCurrent < 1 ? " [Hết AP]" : "");
                string btnLabel = actionWord + ": " + tr.DisplayName + " (Nhu cầu TT: " + demand + " • Lương nền: " + tr.BaseQuarterSalaryVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫/Q)" + lockNote + "\n" + tr.Description;

                string capCareerId = tr.Id;
                Button b = UiTheme.CreateButton(_genericBodyContainer, "Job_" + tr.Id, btnLabel,
                    canApply ? UiTheme.PrimaryGreen : UiTheme.SoftBorder,
                    canApply ? Color.white : UiTheme.MutedText, 19f,
                    async delegate
                    {
                        _genericModal.SetActive(false);
                        await Bootstrapper.Instance.ApplyForJobAsync(capCareerId);
                    });
                b.GetComponent<LayoutElement>().minHeight = 96f;
                b.GetComponent<LayoutElement>().preferredHeight = 102f;
                b.interactable = canApply;
            }

            _genericModal.SetActive(true);
        }

        private void OpenJournalModal()
        {
            if (Bootstrapper.Instance == null || Bootstrapper.Instance.CurrentSnapshot == null) return;
            GameState st = Bootstrapper.Instance.CurrentSnapshot.State;
            ClearGenericModal("Nhật ký cuộc đời (" + st.Journal.Count + " ghi chép)");

            int start = Math.Max(0, st.Journal.Count - 30);
            for (int i = st.Journal.Count - 1; i >= start; i--)
            {
                JournalEntry j = st.Journal[i];
                bool isButterfly = j.CauseIds != null && j.CauseIds.Count > 0;
                RectTransform itemCard = UiTheme.CreatePanel(_genericBodyContainer, "J_" + j.EntryId,
                    isButterfly ? new Color(0.98f, 0.94f, 0.84f, 1f) : UiTheme.CardSoftBg, true);
                VerticalLayoutGroup vlg = itemCard.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.padding = new RectOffset(18, 18, 12, 12);
                vlg.spacing = 4f;

                string tag = isButterfly ? "  [Hiệu ứng cánh bướm]" : "";
                UiTheme.CreateText(itemCard, "Head", "[Tuổi " + j.AgeYears + " • Q" + j.Quarter + "]  " + j.Title + tag, 21f,
                    isButterfly ? UiTheme.PrimaryGreen : UiTheme.InkText, TextAlignmentOptions.Left);
                UiTheme.CreateText(itemCard, "Sum", j.Summary, 19f, UiTheme.MutedText, TextAlignmentOptions.Left);
                if (isButterfly)
                {
                    StringBuilder csb = new StringBuilder("  ↳ Khởi nguồn từ: ");
                    for (int ci = 0; ci < j.CauseIds.Count; ci++)
                    {
                        string pid = j.CauseIds[ci];
                        for (int oi = 0; oi < st.Occurrences.Count; oi++)
                        {
                            if (st.Occurrences[oi].OccurrenceId == pid)
                            {
                                if (ci > 0) csb.Append("; ");
                                csb.Append(st.Occurrences[oi].Title);
                                break;
                            }
                        }
                    }
                    UiTheme.CreateText(itemCard, "CauseLine", csb.ToString(), 17f, UiTheme.AccentBlue, TextAlignmentOptions.Left);
                }
            }
            _genericModal.SetActive(true);
        }

        private void OpenShopAndProjectsModal()
        {
            if (Bootstrapper.Instance == null || Bootstrapper.Instance.CurrentSnapshot == null) return;
            GameState st = Bootstrapper.Instance.CurrentSnapshot.State;
            PlayerState p = st.Player;
            ClearGenericModal("Cửa hàng & Dự án cá nhân");

            // Section 1: 6 Multi-Quarter Personal Projects
            UiTheme.CreateText(_genericBodyContainer, "ProjHdr", "Dự án cá nhân nhiều quý (M4/M5 — 1 AP mỗi bước):", 24f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left);
            for (int i = 0; i < ShopAndProjectsCatalog.Projects.Count; i++)
            {
                PersonalProjectDefinition def = ShopAndProjectsCatalog.Projects[i];
                ProjectProgress pr = p.FindProject(def.Id);
                string capProjId = def.Id;

                if (pr != null && pr.IsCompleted)
                {
                    UiTheme.CreateText(_genericBodyContainer, "PrjDone_" + def.Id,
                        "✓ [HOÀN THÀNH] " + def.Title + " (" + def.Category + ") — Đã nhận thưởng +" + def.RewardVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫",
                        20f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left);
                    continue;
                }

                if (pr != null)
                {
                    bool canWork = p.ApCurrent >= def.ApPerStep;
                    string label = "Tiếp tục: " + def.Title + " (Tiến độ " + pr.CurrentStep + "/" + pr.TotalSteps + " • 1 AP)" + (canWork ? "" : " [Hết AP]") + "\n" + def.Description;
                    Button b = UiTheme.CreateButton(_genericBodyContainer, "PrjWork_" + def.Id, label,
                        canWork ? UiTheme.SecondaryGold : UiTheme.SoftBorder,
                        canWork ? UiTheme.InkText : UiTheme.MutedText, 19f,
                        async delegate
                        {
                            _genericModal.SetActive(false);
                            await Bootstrapper.Instance.WorkOnProjectAsync(capProjId);
                        });
                    b.GetComponent<LayoutElement>().minHeight = 82f;
                    b.GetComponent<LayoutElement>().preferredHeight = 86f;
                    b.interactable = canWork;
                }
                else
                {
                    bool ageOk = p.AgeYears >= def.MinAge;
                    bool apOk = p.ApCurrent >= def.ApPerStep;
                    bool cashOk = p.CashVnd >= def.StartCostVnd;
                    bool canStart = ageOk && apOk && cashOk;
                    string lockTxt = !ageOk ? (" [Từ " + def.MinAge + " tuổi]") : (!cashOk ? " [Thiếu vốn]" : (!apOk ? " [Hết AP]" : ""));
                    string label = "Khởi động: " + def.Title + " (Vốn " + def.StartCostVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫ • Thưởng " + def.RewardVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫)" + lockTxt + "\n" + def.Description;
                    Button b = UiTheme.CreateButton(_genericBodyContainer, "PrjStart_" + def.Id, label,
                        canStart ? UiTheme.AccentBlue : UiTheme.SoftBorder,
                        canStart ? Color.white : UiTheme.MutedText, 19f,
                        async delegate
                        {
                            _genericModal.SetActive(false);
                            await Bootstrapper.Instance.StartProjectAsync(capProjId);
                        });
                    b.GetComponent<LayoutElement>().minHeight = 82f;
                    b.GetComponent<LayoutElement>().preferredHeight = 86f;
                    b.interactable = canStart;
                }
            }

            // Section 2: 12 Virtual Shop Items
            UiTheme.CreateText(_genericBodyContainer, "ShopHdr", "Cửa hàng Tiện ích (Tiền ảo — Cộng chỉ số & Tài sản):", 24f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left);
            for (int i = 0; i < ShopAndProjectsCatalog.ShopItems.Count; i++)
            {
                ShopItemDefinition item = ShopAndProjectsCatalog.ShopItems[i];
                bool owned = p.HasFlag("owned_" + item.Id);
                bool canBuy = !owned && p.CashVnd >= item.PriceVnd;
                string status = owned ? " [ĐÃ SỞ HỮU]" : (p.CashVnd < item.PriceVnd ? " [Chưa đủ tiền]" : "");
                string label = item.Name + " — " + item.PriceVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫" + status + "\n" + item.Description;
                string capItemId = item.Id;
                Button b = UiTheme.CreateButton(_genericBodyContainer, "Buy_" + item.Id, label,
                    owned ? UiTheme.CardSoftBg : (canBuy ? UiTheme.PrimaryGreen : UiTheme.SoftBorder),
                    owned ? UiTheme.PrimaryGreen : (canBuy ? Color.white : UiTheme.MutedText), 19f,
                    async delegate
                    {
                        _genericModal.SetActive(false);
                        await Bootstrapper.Instance.PurchaseItemAsync(capItemId);
                    });
                b.GetComponent<LayoutElement>().minHeight = 80f;
                b.GetComponent<LayoutElement>().preferredHeight = 84f;
                b.interactable = canBuy;
            }

            _genericModal.SetActive(true);
        }

        private void OpenAchievementsAndBranchModal()
        {
            if (Bootstrapper.Instance == null || Bootstrapper.Instance.CurrentSnapshot == null) return;
            GameState st = Bootstrapper.Instance.CurrentSnapshot.State;
            PlayerState p = st.Player;
            ClearGenericModal("Thành tựu (" + p.Achievements.Count + "/" + AchievementCatalog.All.Count + "), Nhánh thời gian & Sao lưu");

            // Alternate Timeline Branching & Save Backup Card
            RectTransform utilCard = UiTheme.CreatePanel(_genericBodyContainer, "TimelineUtil", UiTheme.CardSoftBg, true);
            VerticalLayoutGroup uvlg = utilCard.gameObject.AddComponent<VerticalLayoutGroup>();
            uvlg.padding = new RectOffset(20, 20, 14, 14);
            uvlg.spacing = 10f;

            UiTheme.CreateText(utilCard, "UtilHead", "Nhánh thời gian song song & Sao lưu an toàn (M5/M6)", 23f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left);
            UiTheme.CreateText(utilCard, "UtilDesc",
                "Bạn có thể nhân bản cuộc đời tại tuổi " + p.AgeYears + " sang một ô lưu mới để thử ngã rẽ khác mà KHÔNG làm mất bản gốc!",
                19f, UiTheme.MutedText, TextAlignmentOptions.Left);

            UiTheme.CreateButton(utilCard, "BtnCreateBranch", "Tạo nhánh thời gian mới từ thời điểm này (Tuổi " + p.AgeYears + " Q" + st.World.QuarterOfYear + ")", UiTheme.AccentBlue, Color.white, 21f, async delegate
            {
                _genericModal.SetActive(false);
                await Bootstrapper.Instance.CreateBranchAsync("Nhánh tuổi " + p.AgeYears);
            });

            UiTheme.CreateButton(utilCard, "BtnExportBackup", "Sao lưu Save hiện tại ra tệp Backup (SHA-256)", UiTheme.SecondaryGold, UiTheme.InkText, 21f, async delegate
            {
                _genericModal.SetActive(false);
                await Bootstrapper.Instance.ExportActiveSaveBackupAsync();
            });

            // Quick Personal Goal Picker
            UiTheme.CreateText(_genericBodyContainer, "GoalHdr", "Chọn mục tiêu cá nhân (hiện tại: " + p.CurrentGoal + "):", 23f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left);
            string[] presetGoals = new string[]
            {
                "Học tập xuất sắc và mở rộng tri thức",
                "Xây dựng sự nghiệp vững vàng và độc lập tài chính",
                "Hoàn thành các dự án sáng tạo cho cộng đồng",
                "Gắn kết tình bạn bền bỉ và chăm lo gia đình",
                "Sống khỏe mạnh, cân bằng và bình an mỗi ngày"
            };
            for (int g = 0; g < presetGoals.Length; g++)
            {
                string capGoal = presetGoals[g];
                Button gb = UiTheme.CreateButton(_genericBodyContainer, "GoalOpt_" + g, "Đặt mục tiêu: " + capGoal, UiTheme.CardSoftBg, UiTheme.InkText, 19f, async delegate
                {
                    _genericModal.SetActive(false);
                    await Bootstrapper.Instance.SetGoalAsync(capGoal);
                });
                gb.GetComponent<LayoutElement>().minHeight = 58f;
                gb.GetComponent<LayoutElement>().preferredHeight = 62f;
            }

            // 16 Achievements List
            UiTheme.CreateText(_genericBodyContainer, "AchHdr", "Danh sách 16 Thành tựu Cuộc đời:", 24f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left);
            for (int i = 0; i < AchievementCatalog.All.Count; i++)
            {
                AchievementDefinition a = AchievementCatalog.All[i];
                bool unlocked = p.Achievements.Contains(a.Id);
                RectTransform acard = UiTheme.CreatePanel(_genericBodyContainer, "Ach_" + a.Id,
                    unlocked ? new Color(0.92f, 0.97f, 0.93f, 1f) : UiTheme.CardSoftBg, true);
                VerticalLayoutGroup avlg = acard.gameObject.AddComponent<VerticalLayoutGroup>();
                avlg.padding = new RectOffset(16, 16, 10, 10);
                avlg.spacing = 4f;
                string mark = unlocked ? "★ [ĐÃ MỞ] " : "○ [Chưa mở] ";
                UiTheme.CreateText(acard, "Title", mark + a.Title + "  (" + a.Category + ")", 20f,
                    unlocked ? UiTheme.PrimaryGreen : UiTheme.MutedText, TextAlignmentOptions.Left);
                UiTheme.CreateText(acard, "Desc", a.Description, 18f, UiTheme.InkText, TextAlignmentOptions.Left);
            }

            _genericModal.SetActive(true);
        }

        private void OpenProfileModal()
        {
            if (Bootstrapper.Instance == null || Bootstrapper.Instance.CurrentSnapshot == null) return;
            GameState st = Bootstrapper.Instance.CurrentSnapshot.State;
            PlayerState p = st.Player;
            ClearGenericModal("Hồ sơ, Chỉ số & Sổ Tài chính — " + p.Name);

            RectTransform infoCard = UiTheme.CreatePanel(_genericBodyContainer, "InfoCard", UiTheme.CardSoftBg, true);
            VerticalLayoutGroup ivlg = infoCard.gameObject.AddComponent<VerticalLayoutGroup>();
            ivlg.padding = new RectOffset(18, 18, 12, 12);
            ivlg.spacing = 4f;
            UiTheme.CreateText(infoCard, "Meta",
                AgeHelper.GetStageLabelVi(AgeHelper.GetStage(p.AgeQuarters)) + " (" + p.AgeYears + " tuổi)  •  " +
                CareerEducationCatalog.GetEducationLabelVi(p.EducationStatus) + "  •  " +
                CareerEducationCatalog.GetCareerLabelVi(p.CareerId, p.CareerLevel),
                21f, UiTheme.InkText, TextAlignmentOptions.Left);
            UiTheme.CreateText(infoCard, "Goal", "Mục tiêu: " + p.CurrentGoal + "  |  Ký ức: " + st.Memories.Count + "  |  Chuỗi nhân quả: " + st.CausalEdges.Count,
                19f, UiTheme.MutedText, TextAlignmentOptions.Left);

            // Visual Stat Bars (no single human-value score per GDD 3.1!)
            UiTheme.CreateStatBar(_genericBodyContainer, "Sức khỏe", p.GetStat(StatNames.Health), UiTheme.PrimaryGreen);
            UiTheme.CreateStatBar(_genericBodyContainer, "Tinh thần", p.GetStat(StatNames.Mood), UiTheme.SecondaryGold);
            UiTheme.CreateStatBar(_genericBodyContainer, "Năng lượng", p.GetStat(StatNames.Energy), UiTheme.AccentBlue);
            UiTheme.CreateStatBar(_genericBodyContainer, "Học thuật", p.GetStat(StatNames.Knowledge), UiTheme.AccentBlue);
            UiTheme.CreateStatBar(_genericBodyContainer, "Kỹ năng nghề", p.GetStat(StatNames.CareerSkill), UiTheme.PrimaryGreen);
            UiTheme.CreateStatBar(_genericBodyContainer, "Sáng tạo", p.GetStat(StatNames.Creativity), UiTheme.SecondaryGold);
            UiTheme.CreateStatBar(_genericBodyContainer, "Giao tiếp", p.GetStat(StatNames.Social), UiTheme.AccentBlue);
            UiTheme.CreateStatBar(_genericBodyContainer, "Gắn kết cộng đồng", p.GetStat(StatNames.Belonging), UiTheme.PrimaryGreen);

            UiTheme.CreateText(_genericBodyContainer, "LedgerHeader",
                "Sổ Tài chính (Tiền mặt: " + p.CashVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫ • Tài sản ròng: " + p.NetWorthVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫):",
                22f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left);
            int lStart = Math.Max(0, st.MoneyLedger.Count - 8);
            for (int i = st.MoneyLedger.Count - 1; i >= lStart; i--)
            {
                MoneyLedgerEntry e = st.MoneyLedger[i];
                string sign = e.AmountVnd >= 0 ? "+" : "";
                Color col = e.AmountVnd >= 0 ? UiTheme.PrimaryGreen : UiTheme.ErrorRed;
                UiTheme.CreateText(_genericBodyContainer, "Led_" + e.EntryId,
                    "  " + sign + e.AmountVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫ — " + e.Reason + " (Còn: " + e.BalanceAfterVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫)",
                    19f, col, TextAlignmentOptions.Left);
            }

            _genericModal.SetActive(true);
        }

        private void OpenRelationshipsModal()
        {
            if (Bootstrapper.Instance == null || Bootstrapper.Instance.CurrentSnapshot == null) return;
            GameState st = Bootstrapper.Instance.CurrentSnapshot.State;
            ClearGenericModal("Quan hệ & NPC sống (" + st.Npcs.Count + " cư dân)");

            for (int i = 0; i < st.Npcs.Count; i++)
            {
                NpcState npc = st.Npcs[i];
                RelationshipEdge edge = st.FindRelationship(st.Player.Id, npc.Id);
                int closeness = edge != null ? edge.Closeness : 0;
                int trust = edge != null ? edge.Trust : 0;

                RectTransform card = UiTheme.CreatePanel(_genericBodyContainer, "NpcCard_" + npc.Id, UiTheme.CardSoftBg, true);
                VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.padding = new RectOffset(18, 18, 12, 12);
                vlg.spacing = 4f;

                UiTheme.CreateText(card, "Name", npc.Name + "  (" + npc.AgeYears + " tuổi • " + npc.Occupation + ")  •  Đang ở: " + npc.CurrentLocationId, 21f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left);
                UiTheme.CreateText(card, "Rel", "Thân thiết: " + closeness + "/100   |   Tin tưởng: " + trust + "/100   |   Mục tiêu: " + npc.CurrentGoal, 19f, UiTheme.InkText, TextAlignmentOptions.Left);
                UiTheme.CreateText(card, "Act", "Hoạt động quý gần nhất: " + npc.LastActionSummary, 18f, UiTheme.MutedText, TextAlignmentOptions.Left);
            }
            _genericModal.SetActive(true);
        }

        private void OpenMapMenuModal()
        {
            if (Bootstrapper.Instance == null || Bootstrapper.Instance.Gateway == null) return;
            GameCatalog catalog = Bootstrapper.Instance.Gateway.Catalog;
            ClearGenericModal("Bản đồ khu phố — Đi tới hoặc thực hiện hoạt động");

            for (int i = 0; i < catalog.Locations.Count; i++)
            {
                LocationBlueprint loc = catalog.Locations[i];
                string capLocId = loc.Id;
                string capName = loc.DisplayName;
                string capScene = loc.SceneId;
                int gx = loc.GridX;
                int gy = loc.GridY;

                Button b = UiTheme.CreateButton(_genericBodyContainer, "MapLoc_" + loc.Id,
                    loc.DisplayName + "\n" + loc.Description,
                    UiTheme.AccentBlue, Color.white, 20f,
                    async delegate
                    {
                        _genericModal.SetActive(false);
                        if (capLocId == "home" && _worldMap != null && _worldMap.MapId != "home")
                        {
                            await Bootstrapper.Instance.SavePresentationAsync("home", "inside_door", 6, 2);
                            await Bootstrapper.Instance.Router.LoadSceneAsync(SceneIds.Home, "inside_door", CancellationToken.None);
                        }
                        else if (capScene == "Neighborhood" && _worldMap != null && _worldMap.MapId == "home")
                        {
                            await Bootstrapper.Instance.SavePresentationAsync("neighborhood", "home_door", gx, gy);
                            await Bootstrapper.Instance.Router.LoadSceneAsync(SceneIds.Neighborhood, "home_door", CancellationToken.None);
                        }
                        else
                        {
                            if (_playerMove != null) _playerMove.NavigateTo(new GridCoord(gx, gy));
                            OpenActivitiesForLocation(capLocId, capName);
                        }
                    });
                b.GetComponent<LayoutElement>().minHeight = 82f;
                b.GetComponent<LayoutElement>().preferredHeight = 86f;
            }
            _genericModal.SetActive(true);
        }

        private void ShowStoryCardModal(GameState state, EventOccurrence occ)
        {
            if (_storyModal == null) return;
            if (_storyModal.activeSelf && _activePendingOccurrenceId == occ.OccurrenceId) return;

            _activePendingOccurrenceId = occ.OccurrenceId;
            _storyTitle.text = occ.Title;
            _storyBody.text = occ.DescriptionSnapshot;
            _storyCausalText.gameObject.SetActive(false);

            bool hasCauses = occ.CauseIds != null && occ.CauseIds.Count > 0;
            if (_storyBannerImage != null)
            {
                Sprite banner = UiTheme.ResolveStoryBanner(occ.Category, hasCauses);
                _storyBannerImage.sprite = banner;
                _storyBannerImage.gameObject.SetActive(banner != null);
            }
            _storyWhyButton.gameObject.SetActive(hasCauses);
            if (hasCauses)
            {
                StringBuilder causeSb = new StringBuilder("Nguồn gốc Hiệu ứng Cánh Bướm:\n");
                for (int i = 0; i < occ.CauseIds.Count; i++)
                {
                    string pid = occ.CauseIds[i];
                    for (int o = 0; o < state.Occurrences.Count; o++)
                    {
                        if (state.Occurrences[o].OccurrenceId == pid)
                        {
                            causeSb.Append("• ").Append(state.Occurrences[o].Title)
                                   .Append(" (Đã chọn: ").Append(state.Occurrences[o].ResolvedChoiceLabel).Append(")\n");
                            break;
                        }
                    }
                }
                _storyCausalText.text = causeSb.ToString().TrimEnd();
            }

            for (int c = _storyChoicesContainer.childCount - 1; c >= 0; c--)
            {
                Destroy(_storyChoicesContainer.GetChild(c).gameObject);
            }

            for (int i = 0; i < occ.ChoicesSnapshot.Count; i++)
            {
                EventChoiceSnapshot ch = occ.ChoicesSnapshot[i];
                string label = ch.IsAvailable ? ch.Label : (ch.Label + " (" + ch.DisabledReason + ")");
                string occId = occ.OccurrenceId;
                string choiceId = ch.Id;
                Button b = UiTheme.CreateButton(
                    _storyChoicesContainer,
                    "Choice_" + ch.Id,
                    label,
                    ch.IsAvailable ? UiTheme.PrimaryGreen : UiTheme.SoftBorder,
                    ch.IsAvailable ? Color.white : UiTheme.MutedText,
                    22f,
                    async delegate
                    {
                        await Bootstrapper.Instance.ResolveEventAsync(occId, choiceId);
                    });
                b.GetComponent<LayoutElement>().minHeight = 72f;
                b.GetComponent<LayoutElement>().preferredHeight = 76f;
                b.interactable = ch.IsAvailable;
            }

            _storyModal.SetActive(true);
        }

        private void ShowLifeSummaryModal(GameState st)
        {
            ClearGenericModal("Tổng kết Cuộc đời — " + st.Player.Name);
            string bio = LifeBiographyBuilder.BuildBiography(st);
            UiTheme.CreateText(_genericBodyContainer, "BioText", bio, 21f, UiTheme.InkText, TextAlignmentOptions.Left);
            UiTheme.CreateButton(_genericBodyContainer, "BtnBackToMenu", "Quay về Menu chính để bắt đầu cuộc đời mới", UiTheme.PrimaryGreen, Color.white, 24f, async delegate
            {
                await Bootstrapper.Instance.Router.LoadSceneAsync(SceneIds.MainMenu, null, CancellationToken.None);
            });
            _genericModal.SetActive(true);
        }

        private void ClearGenericModal(string title)
        {
            _genericTitle.text = title;
            for (int c = _genericBodyContainer.childCount - 1; c >= 0; c--)
            {
                Destroy(_genericBodyContainer.GetChild(c).gameObject);
            }
        }

        private void BuildHud()
        {
            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject cgo = new GameObject("GameplayHudCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = cgo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 10;
                CanvasScaler scaler = cgo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
            }

            GameObject safeGo = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaFitter));
            safeGo.transform.SetParent(canvas.transform, false);
            _safeRoot = safeGo.GetComponent<RectTransform>();
            UiTheme.StretchFull(_safeRoot);

            // Sleek Rounded Floating TopBar
            RectTransform topBar = UiTheme.CreatePanel(_safeRoot, "TopBar", new Color(1f, 0.99f, 0.97f, 0.96f), true);
            topBar.anchorMin = new Vector2(0.015f, 0.895f);
            topBar.anchorMax = new Vector2(0.985f, 0.985f);
            topBar.offsetMin = Vector2.zero;
            topBar.offsetMax = Vector2.zero;

            HorizontalLayoutGroup thlg = topBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            thlg.padding = new RectOffset(24, 20, 10, 10);
            thlg.spacing = 18f;
            thlg.childControlWidth = true;
            thlg.childControlHeight = true;

            _headerIdentityText = UiTheme.CreateText(topBar, "Identity", "Minh An • 6 tuổi • Q1/2030", 24f, UiTheme.InkText, TextAlignmentOptions.Left);
            _headerIdentityText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 2.2f;

            _headerApText = UiTheme.CreateText(topBar, "ApPips", "AP ●●●", 26f, UiTheme.PrimaryGreen, TextAlignmentOptions.Center);
            _headerApText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0.8f;

            _headerCashText = UiTheme.CreateText(topBar, "Cash", "300.000 ₫", 25f, UiTheme.SecondaryGold, TextAlignmentOptions.Right);
            _headerCashText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1.0f;

            Button achTopBtn = UiTheme.CreateButton(topBar, "BtnAchBranch", "Thành tựu", UiTheme.AccentBlue, Color.white, 20f, OpenAchievementsAndBranchModal);
            LayoutElement achLe = achTopBtn.GetComponent<LayoutElement>();
            achLe.minWidth = 148f;
            achLe.preferredWidth = 156f;

            Button menuBtn = UiTheme.CreateButton(topBar, "BtnMenu", "Menu", UiTheme.SoftBorder, UiTheme.InkText, 20f, async delegate
            {
                if (Bootstrapper.Instance != null)
                {
                    await Bootstrapper.Instance.Router.LoadSceneAsync(SceneIds.MainMenu, null, CancellationToken.None);
                }
            });
            LayoutElement menuLe = menuBtn.GetComponent<LayoutElement>();
            menuLe.minWidth = 112f;
            menuLe.preferredWidth = 120f;

            // Non-intrusive First-Time Onboarding Banner (GDD M6 — skippable & replayable in Settings)
            bool showGuide = Bootstrapper.Instance != null && Bootstrapper.Instance.Settings != null && !Bootstrapper.Instance.Settings.OnboardingDone;
            RectTransform guideRt = UiTheme.CreatePanel(_safeRoot, "OnboardingBanner", new Color(0.15f, 0.25f, 0.28f, 0.94f), true);
            guideRt.anchorMin = new Vector2(0.08f, 0.785f);
            guideRt.anchorMax = new Vector2(0.92f, 0.885f);
            guideRt.offsetMin = Vector2.zero;
            guideRt.offsetMax = Vector2.zero;
            HorizontalLayoutGroup ghlg = guideRt.gameObject.AddComponent<HorizontalLayoutGroup>();
            ghlg.padding = new RectOffset(22, 16, 10, 10);
            ghlg.spacing = 14f;
            ghlg.childControlWidth = true;
            ghlg.childControlHeight = true;
            TextMeshProUGUI guideTxt = UiTheme.CreateText(guideRt, "GuideTxt",
                "Chào mừng tới Phường Nắng Mới! Dùng cần gạt hoặc chạm nền đất để di chuyển, bấm 'Hoạt động' tiêu AP rồi bấm '+1 Quý' để khám phá Hiệu ứng Cánh Bướm.",
                19f, Color.white, TextAlignmentOptions.Left);
            guideTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Button guideOk = UiTheme.CreateButton(guideRt, "BtnGuideOk", "Đã hiểu", UiTheme.SecondaryGold, UiTheme.InkText, 20f, delegate
            {
                if (Bootstrapper.Instance != null && Bootstrapper.Instance.Settings != null)
                {
                    Bootstrapper.Instance.Settings.OnboardingDone = true;
                }
                if (_onboardingBanner != null) _onboardingBanner.SetActive(false);
            });
            LayoutElement gOkLe = guideOk.GetComponent<LayoutElement>();
            gOkLe.minWidth = 136f;
            gOkLe.preferredWidth = 142f;
            _onboardingBanner = guideRt.gameObject;
            _onboardingBanner.SetActive(showGuide);

            // Toast banner (positioned strictly below OnboardingBanner so they NEVER overlap!)
            RectTransform toastRt = UiTheme.CreatePanel(_safeRoot, "ToastBanner", UiTheme.PrimaryGreen, true);
            toastRt.anchorMin = new Vector2(0.18f, 0.700f);
            toastRt.anchorMax = new Vector2(0.82f, 0.775f);
            toastRt.offsetMin = Vector2.zero;
            toastRt.offsetMax = Vector2.zero;
            _toastText = UiTheme.CreateText(toastRt, "ToastText", "", 20f, Color.white, TextAlignmentOptions.Center);
            _toastText.enableAutoSizing = true;
            _toastText.fontSizeMin = 14f;
            _toastText.fontSizeMax = 21f;
            UiTheme.StretchFull(_toastText.rectTransform);
            _toastBanner = toastRt.gameObject;
            _toastBanner.SetActive(false);

            // Circular Styled Virtual Joystick (bottom-left)
            RectTransform joyBg = UiTheme.CreatePanel(_safeRoot, "VirtualJoystick", Color.white, false);
            Image jBaseImg = joyBg.GetComponent<Image>();
            Sprite jBaseSp = Resources.Load<Sprite>("UI/ui_joystick_base");
            if (jBaseSp != null) jBaseImg.sprite = jBaseSp;
            else jBaseImg.color = new Color(0.15f, 0.20f, 0.27f, 0.28f);

            joyBg.anchorMin = new Vector2(0.03f, 0.145f);
            joyBg.anchorMax = new Vector2(0.03f, 0.145f);
            joyBg.pivot = new Vector2(0f, 0f);
            joyBg.sizeDelta = new Vector2(190f, 190f);

            RectTransform joyHandle = UiTheme.CreatePanel(joyBg, "Handle", Color.white, false);
            Image jKnobImg = joyHandle.GetComponent<Image>();
            Sprite jKnobSp = Resources.Load<Sprite>("UI/ui_joystick_knob");
            if (jKnobSp != null) jKnobImg.sprite = jKnobSp;
            else jKnobImg.color = UiTheme.PrimaryGreen;

            joyHandle.anchorMin = new Vector2(0.5f, 0.5f);
            joyHandle.anchorMax = new Vector2(0.5f, 0.5f);
            joyHandle.sizeDelta = new Vector2(82f, 82f);
            _joystick = joyBg.gameObject.AddComponent<VirtualJoystick>();
            _joystick.Configure(joyBg, joyHandle, 58f);

            // Dynamic Interact button (bottom-right above bar)
            _interactButton = UiTheme.CreateButton(_safeRoot, "BtnInteract", "Tương tác", UiTheme.SecondaryGold, UiTheme.InkText, 24f, OnInteractClicked);
            RectTransform interRt = _interactButton.GetComponent<RectTransform>();
            interRt.anchorMin = new Vector2(0.76f, 0.155f);
            interRt.anchorMax = new Vector2(0.975f, 0.255f);
            interRt.offsetMin = Vector2.zero;
            interRt.offsetMax = Vector2.zero;
            _interactButtonLabel = _interactButton.GetComponentInChildren<TextMeshProUGUI>();
            _interactButton.interactable = false;

            // Sleek Rounded Floating Bottom Action Bar (M2 complete!)
            RectTransform bottomBar = UiTheme.CreatePanel(_safeRoot, "BottomBar", new Color(1f, 0.99f, 0.97f, 0.96f), true);
            bottomBar.anchorMin = new Vector2(0.015f, 0.015f);
            bottomBar.anchorMax = new Vector2(0.985f, 0.115f);
            bottomBar.offsetMin = Vector2.zero;
            bottomBar.offsetMax = Vector2.zero;

            HorizontalLayoutGroup bhlg = bottomBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            bhlg.padding = new RectOffset(14, 14, 10, 10);
            bhlg.spacing = 10f;
            bhlg.childControlWidth = true;
            bhlg.childControlHeight = true;

            UiTheme.CreateButton(bottomBar, "BtnJournal", "Nhật ký", UiTheme.CardSoftBg, UiTheme.InkText, 19f, OpenJournalModal);
            UiTheme.CreateButton(bottomBar, "BtnProfile", "Hồ sơ", UiTheme.CardSoftBg, UiTheme.InkText, 19f, OpenProfileModal);
            UiTheme.CreateButton(bottomBar, "BtnRelations", "Quan hệ", UiTheme.CardSoftBg, UiTheme.InkText, 19f, OpenRelationshipsModal);
            UiTheme.CreateButton(bottomBar, "BtnCareerEdu", "Học & Nghề", UiTheme.AccentBlue, Color.white, 19f, OpenCareerEducationModal);
            UiTheme.CreateButton(bottomBar, "BtnShopProj", "Cửa hàng", UiTheme.AccentBlue, Color.white, 19f, OpenShopAndProjectsModal);
            UiTheme.CreateButton(bottomBar, "BtnMap", "Bản đồ", UiTheme.CardSoftBg, UiTheme.InkText, 19f, OpenMapMenuModal);
            UiTheme.CreateButton(bottomBar, "BtnActivities", "Hoạt động", UiTheme.PrimaryGreen, Color.white, 19f, delegate
            {
                OpenActivitiesForLocation(null, "Tất cả hoạt động trong khu phố");
            });
            _advanceQuarterButton = UiTheme.CreateButton(bottomBar, "BtnAdvanceQuarter", "+1 Quý", UiTheme.SecondaryGold, UiTheme.InkText, 20f, OnAdvanceQuarterClicked);
            _fastForwardButton = UiTheme.CreateButton(bottomBar, "BtnFastForward", "+1 Năm", UiTheme.PrimaryGreen, Color.white, 19f, OnFastForwardYearClicked);

            BuildStoryModal();
            BuildGenericModal();
            BuildErrorModal();
            BuildBusyOverlay();
        }

        private void BuildStoryModal()
        {
            RectTransform overlay = UiTheme.CreatePanel(_safeRoot, "StoryCardModal", UiTheme.ModalBackdrop, false);
            UiTheme.StretchFull(overlay);
            _storyModal = overlay.gameObject;

            RectTransform card = UiTheme.CreatePanel(overlay, "StoryCard", UiTheme.PanelBg, true);
            card.anchorMin = new Vector2(0.14f, 0.10f);
            card.anchorMax = new Vector2(0.86f, 0.90f);
            card.offsetMin = Vector2.zero;
            card.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(32, 32, 22, 22);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            _storyTitle = UiTheme.CreateText(card, "Title", "", 30f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left);

            // Scrollable Story body + Banner + Causal Explanation + Choices so NO choice ever clips off-screen!
            Transform storyScrollBody = UiTheme.CreateScrollList(card, "StoryScroll", 12f);

            GameObject bannerGo = new GameObject("StoryBanner", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            bannerGo.transform.SetParent(storyScrollBody, false);
            _storyBannerImage = bannerGo.GetComponent<Image>();
            _storyBannerImage.preserveAspect = true;
            LayoutElement bLe = bannerGo.GetComponent<LayoutElement>();
            bLe.minHeight = 135f;
            bLe.preferredHeight = 148f;

            _storyBody = UiTheme.CreateText(storyScrollBody, "Body", "", 22f, UiTheme.InkText, TextAlignmentOptions.Left);

            _storyWhyButton = UiTheme.CreateButton(storyScrollBody, "BtnWhy", "Vì sao sự kiện này xuất hiện? (Butterfly Effect)", UiTheme.AccentBlue, Color.white, 20f, delegate
            {
                _storyCausalText.gameObject.SetActive(!_storyCausalText.gameObject.activeSelf);
            });
            _storyCausalText = UiTheme.CreateText(storyScrollBody, "CausalInfo", "", 19f, UiTheme.MutedText, TextAlignmentOptions.Left);
            _storyCausalText.gameObject.SetActive(false);

            GameObject choicesHolder = new GameObject("ChoicesHolder", typeof(RectTransform), typeof(VerticalLayoutGroup));
            choicesHolder.transform.SetParent(storyScrollBody, false);
            VerticalLayoutGroup cvlg = choicesHolder.GetComponent<VerticalLayoutGroup>();
            cvlg.spacing = 10f;
            cvlg.childControlWidth = true;
            cvlg.childControlHeight = true;
            cvlg.childForceExpandHeight = false;
            _storyChoicesContainer = choicesHolder.transform;
            _storyModal.SetActive(false);
        }

        private void BuildGenericModal()
        {
            RectTransform overlay = UiTheme.CreatePanel(_safeRoot, "GenericModal", UiTheme.ModalBackdrop, false);
            UiTheme.StretchFull(overlay);
            _genericModal = overlay.gameObject;

            RectTransform card = UiTheme.CreatePanel(overlay, "Card", UiTheme.PanelBg, true);
            card.anchorMin = new Vector2(0.10f, 0.08f);
            card.anchorMax = new Vector2(0.90f, 0.92f);
            card.offsetMin = Vector2.zero;
            card.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(32, 32, 24, 24);
            vlg.spacing = 14f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            _genericTitle = UiTheme.CreateText(card, "Title", "", 30f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left);
            _genericBodyContainer = UiTheme.CreateScrollList(card, "ModalScroll", 10f);

            UiTheme.CreateButton(card, "BtnClose", "Đóng", UiTheme.SoftBorder, UiTheme.InkText, 24f, delegate
            {
                _genericModal.SetActive(false);
            });

            _genericModal.SetActive(false);
        }

        private void BuildErrorModal()
        {
            RectTransform overlay = UiTheme.CreatePanel(_safeRoot, "ErrorDialog", UiTheme.ModalBackdrop, false);
            UiTheme.StretchFull(overlay);
            _errorModal = overlay.gameObject;

            RectTransform card = UiTheme.CreatePanel(overlay, "Card", UiTheme.PanelBg, true);
            card.anchorMin = new Vector2(0.26f, 0.30f);
            card.anchorMax = new Vector2(0.74f, 0.70f);
            card.offsetMin = Vector2.zero;
            card.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(28, 28, 24, 24);
            vlg.spacing = 16f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;

            UiTheme.CreateText(card, "Title", "Thông báo", 30f, UiTheme.ErrorRed, TextAlignmentOptions.Left);
            _errorBody = UiTheme.CreateText(card, "Body", "", 23f, UiTheme.InkText, TextAlignmentOptions.Left);
            UiTheme.CreateButton(card, "BtnOk", "Đã hiểu", UiTheme.PrimaryGreen, Color.white, 24f, delegate
            {
                _errorModal.SetActive(false);
            });
            _errorModal.SetActive(false);
        }

        private void BuildBusyOverlay()
        {
            RectTransform overlay = UiTheme.CreatePanel(_safeRoot, "BusyOverlay", new Color(0f, 0f, 0f, 0.35f), false);
            UiTheme.StretchFull(overlay);
            UiTheme.CreateText(overlay, "BusyLabel", "Đang lưu tiến trình...", 28f, Color.white, TextAlignmentOptions.Center);
            _busyOverlay = overlay.gameObject;
            _busyOverlay.SetActive(false);
        }
    }
}
