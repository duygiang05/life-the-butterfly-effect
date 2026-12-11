using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using Life.Domain.Commands;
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
    /// Full M1 gameplay HUD for Neighborhood and Home scenes (GDD Section 9).
    /// Reads exclusively from GameSnapshot and dispatches all player actions via Bootstrapper/IGameGateway.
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
        private GameObject _busyOverlay;

        // Modals
        private GameObject _storyModal;
        private TextMeshProUGUI _storyTitle;
        private TextMeshProUGUI _storyBody;
        private TextMeshProUGUI _storyCausalText;
        private Button _storyWhyButton;
        private Transform _storyChoicesContainer;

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
                return;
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
                _headerIdentityText.text = p.Name + " • " + p.AgeYears + " tuổi • Q" + st.World.QuarterOfYear + "/" + st.World.CalendarYear;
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
                _toastHideTime = Time.unscaledTime + 3.5f;
            }
        }

        private async void OnInteractClicked()
        {
            if (_nearestNpc != null)
            {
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
            if (Bootstrapper.Instance == null) return;
            await Bootstrapper.Instance.AdvanceQuarterAsync();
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
                if (!ageOk) reason = " [Tuổi " + act.MinAge + "-" + act.MaxAge + "]";
                else if (!apOk) reason = " [Thiếu AP]";
                else if (!cashOk) reason = " [Thiếu tiền ảo]";

                string costStr = act.ApCost + " AP" + (act.CashCostVnd > 0 ? (" • " + act.CashCostVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫") : " • Miễn phí");
                string label = act.Label + " (" + costStr + ")" + reason;

                string capturedActId = act.Id;
                Button b = UiTheme.CreateButton(
                    _genericBodyContainer,
                    "Act_" + act.Id,
                    label,
                    canDo ? UiTheme.PrimaryGreen : UiTheme.SoftBorder,
                    canDo ? Color.white : UiTheme.MutedText,
                    22f,
                    async delegate
                    {
                        _genericModal.SetActive(false);
                        await Bootstrapper.Instance.PerformActivityAsync(capturedActId);
                    });
                b.interactable = canDo;
            }

            if (shown == 0)
            {
                UiTheme.CreateText(_genericBodyContainer, "NoActs", "Hiện chưa có hoạt động riêng tại đây. Bạn có thể mở Bản đồ để chọn địa điểm khác.", 22f, UiTheme.MutedText, TextAlignmentOptions.Left);
            }

            _genericModal.SetActive(true);
        }

        private void OpenJournalModal()
        {
            if (Bootstrapper.Instance == null || Bootstrapper.Instance.CurrentSnapshot == null) return;
            GameState st = Bootstrapper.Instance.CurrentSnapshot.State;
            ClearGenericModal("Nhật ký cuộc đời (" + st.Journal.Count + " mục)");

            int start = Math.Max(0, st.Journal.Count - 12);
            for (int i = st.Journal.Count - 1; i >= start; i--)
            {
                JournalEntry j = st.Journal[i];
                string causalTag = (j.CauseIds != null && j.CauseIds.Count > 0) ? " [Hiệu ứng cánh bướm]" : "";
                string line = "• [Tuổi " + j.AgeYears + " • Q" + j.Quarter + "] " + j.Title + causalTag + "\n  " + j.Summary;
                UiTheme.CreateText(_genericBodyContainer, "J_" + j.EntryId, line, 20f, UiTheme.InkText, TextAlignmentOptions.Left);
            }
            _genericModal.SetActive(true);
        }

        private void OpenProfileModal()
        {
            if (Bootstrapper.Instance == null || Bootstrapper.Instance.CurrentSnapshot == null) return;
            GameState st = Bootstrapper.Instance.CurrentSnapshot.State;
            PlayerState p = st.Player;
            ClearGenericModal("Hồ sơ & Tài chính — " + p.Name);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Giai đoạn: " + AgeHelper.GetStageLabelVi(AgeHelper.GetStage(p.AgeQuarters)) + " (" + p.AgeYears + " tuổi)");
            sb.AppendLine("Mục tiêu hiện tại: " + p.CurrentGoal);
            sb.AppendLine("Sức khỏe: " + p.GetStat(StatNames.Health) + "  |  Tinh thần: " + p.GetStat(StatNames.Mood) + "  |  Năng lượng: " + p.GetStat(StatNames.Energy));
            sb.AppendLine("Học thuật: " + p.GetStat(StatNames.Knowledge) + "  |  Kỹ năng nghề: " + p.GetStat(StatNames.CareerSkill) + "  |  Sáng tạo: " + p.GetStat(StatNames.Creativity));
            sb.AppendLine("Giao tiếp: " + p.GetStat(StatNames.Social) + "  |  Danh tiếng: " + p.GetStat(StatNames.Reputation) + "  |  Gắn kết: " + p.GetStat(StatNames.Belonging));
            sb.AppendLine("Tiền mặt ảo: " + p.CashVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫  |  Ký ức: " + st.Memories.Count + "  |  Hiệu ứng đang chờ: " + CountPendingEffects(st));
            UiTheme.CreateText(_genericBodyContainer, "StatsBlock", sb.ToString(), 22f, UiTheme.InkText, TextAlignmentOptions.Left);

            // Last 4 money ledger entries
            UiTheme.CreateText(_genericBodyContainer, "LedgerHeader", "Sổ thu chi gần đây (Ledger):", 24f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left);
            int lStart = Math.Max(0, st.MoneyLedger.Count - 4);
            for (int i = st.MoneyLedger.Count - 1; i >= lStart; i--)
            {
                MoneyLedgerEntry e = st.MoneyLedger[i];
                string sign = e.AmountVnd >= 0 ? "+" : "";
                UiTheme.CreateText(_genericBodyContainer, "Led_" + e.EntryId,
                    "  " + sign + e.AmountVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫ — " + e.Reason + " (Còn: " + e.BalanceAfterVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫)",
                    19f, UiTheme.MutedText, TextAlignmentOptions.Left);
            }

            _genericModal.SetActive(true);
        }

        private void OpenRelationshipsModal()
        {
            if (Bootstrapper.Instance == null || Bootstrapper.Instance.CurrentSnapshot == null) return;
            GameState st = Bootstrapper.Instance.CurrentSnapshot.State;
            ClearGenericModal("Quan hệ & NPC sống (" + st.Npcs.Count + " người)");

            for (int i = 0; i < st.Npcs.Count; i++)
            {
                NpcState npc = st.Npcs[i];
                RelationshipEdge edge = st.FindRelationship(st.Player.Id, npc.Id);
                int closeness = edge != null ? edge.Closeness : 0;
                int trust = edge != null ? edge.Trust : 0;
                string txt = npc.Name + " (" + npc.AgeYears + " tuổi • " + npc.Occupation + ")\n" +
                             "  Thân thiết: " + closeness + "/100  |  Tin tưởng: " + trust + "/100  |  Đang ở: " + npc.CurrentLocationId + "\n" +
                             "  Gần đây: " + npc.LastActionSummary;
                UiTheme.CreateText(_genericBodyContainer, "Npc_" + npc.Id, txt, 21f, UiTheme.InkText, TextAlignmentOptions.Left);
            }
            _genericModal.SetActive(true);
        }

        private void OpenMapMenuModal()
        {
            if (Bootstrapper.Instance == null || Bootstrapper.Instance.Gateway == null) return;
            GameCatalog catalog = Bootstrapper.Instance.Gateway.Catalog;
            ClearGenericModal("Bản đồ khu phố — Đi tới hoặc chọn hoạt động");

            for (int i = 0; i < catalog.Locations.Count; i++)
            {
                LocationBlueprint loc = catalog.Locations[i];
                string capLocId = loc.Id;
                string capName = loc.DisplayName;
                string capScene = loc.SceneId;
                int gx = loc.GridX;
                int gy = loc.GridY;

                UiTheme.CreateButton(_genericBodyContainer, "MapLoc_" + loc.Id,
                    loc.DisplayName + " — " + loc.Description,
                    UiTheme.AccentBlue, Color.white, 21f,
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
            _storyWhyButton.gameObject.SetActive(hasCauses);
            if (hasCauses)
            {
                StringBuilder causeSb = new StringBuilder("Nguồn gốc hiệu ứng cánh bướm:\n");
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
                    24f,
                    async delegate
                    {
                        await Bootstrapper.Instance.ResolveEventAsync(occId, choiceId);
                    });
                b.interactable = ch.IsAvailable;
            }

            _storyModal.SetActive(true);
        }

        private void ShowLifeSummaryModal(GameState st)
        {
            ClearGenericModal("Tiểu sử & Tổng kết cuộc đời — " + st.Player.Name);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(st.Player.Name + " đã đi trọn hành trình tại " + st.World.RegionName + " đến tuổi " + st.Player.AgeYears + ".");
            sb.AppendLine("• Tổng sự kiện đã trải qua: " + st.Occurrences.Count);
            sb.AppendLine("• Ký ức lưu giữ: " + st.Memories.Count + "  |  Liên kết nhân quả: " + st.CausalEdges.Count);
            sb.AppendLine("• Tài sản ảo cuối đời: " + st.Player.NetWorthVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫");
            sb.AppendLine("• Thành tựu: " + (st.Player.Achievements.Count > 0 ? string.Join(", ", st.Player.Achievements.ToArray()) : "Sống trọn vẹn từng quý"));
            UiTheme.CreateText(_genericBodyContainer, "SummaryText", sb.ToString(), 24f, UiTheme.InkText, TextAlignmentOptions.Left);

            UiTheme.CreateButton(_genericBodyContainer, "BtnBackToMenu", "Quay về Menu chính", UiTheme.PrimaryGreen, Color.white, 26f, async delegate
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

        private static int CountPendingEffects(GameState st)
        {
            int n = 0;
            for (int i = 0; i < st.ScheduledEffects.Count; i++)
            {
                if (st.ScheduledEffects[i].Status == "pending") n++;
            }
            return n;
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

            // Top bar
            RectTransform topBar = UiTheme.CreatePanel(_safeRoot, "TopBar", new Color(0.97f, 0.95f, 0.91f, 0.94f));
            topBar.anchorMin = new Vector2(0.01f, 0.90f);
            topBar.anchorMax = new Vector2(0.99f, 0.99f);
            topBar.offsetMin = Vector2.zero;
            topBar.offsetMax = Vector2.zero;

            HorizontalLayoutGroup thlg = topBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            thlg.padding = new RectOffset(20, 20, 10, 10);
            thlg.spacing = 24f;
            thlg.childControlWidth = true;
            thlg.childControlHeight = true;

            _headerIdentityText = UiTheme.CreateText(topBar, "Identity", "Minh An • 6 tuổi • Q1/2030", 26f, UiTheme.InkText, TextAlignmentOptions.Left);
            _headerApText = UiTheme.CreateText(topBar, "ApPips", "AP ●●●", 28f, UiTheme.PrimaryGreen, TextAlignmentOptions.Center);
            _headerCashText = UiTheme.CreateText(topBar, "Cash", "300.000 ₫", 26f, UiTheme.SecondaryGold, TextAlignmentOptions.Right);

            Button menuBtn = UiTheme.CreateButton(topBar, "BtnMenu", "Menu", UiTheme.SoftBorder, UiTheme.InkText, 22f, async delegate
            {
                if (Bootstrapper.Instance != null)
                {
                    await Bootstrapper.Instance.Router.LoadSceneAsync(SceneIds.MainMenu, null, CancellationToken.None);
                }
            });
            menuBtn.GetComponent<LayoutElement>().preferredWidth = 140f;

            // Toast banner
            RectTransform toastRt = UiTheme.CreatePanel(_safeRoot, "ToastBanner", UiTheme.PrimaryGreen);
            toastRt.anchorMin = new Vector2(0.22f, 0.81f);
            toastRt.anchorMax = new Vector2(0.78f, 0.88f);
            toastRt.offsetMin = Vector2.zero;
            toastRt.offsetMax = Vector2.zero;
            _toastText = UiTheme.CreateText(toastRt, "ToastText", "", 22f, Color.white, TextAlignmentOptions.Center);
            UiTheme.StretchFull(_toastText.rectTransform);
            _toastBanner = toastRt.gameObject;
            _toastBanner.SetActive(false);

            // Virtual Joystick (bottom-left above bottom bar)
            RectTransform joyBg = UiTheme.CreatePanel(_safeRoot, "VirtualJoystick", new Color(0.15f, 0.20f, 0.27f, 0.28f));
            joyBg.anchorMin = new Vector2(0.03f, 0.14f);
            joyBg.anchorMax = new Vector2(0.03f, 0.14f);
            joyBg.pivot = new Vector2(0f, 0f);
            joyBg.sizeDelta = new Vector2(180f, 180f);
            RectTransform joyHandle = UiTheme.CreatePanel(joyBg, "Handle", new Color(0.30f, 0.46f, 0.43f, 0.85f));
            joyHandle.anchorMin = new Vector2(0.5f, 0.5f);
            joyHandle.anchorMax = new Vector2(0.5f, 0.5f);
            joyHandle.sizeDelta = new Vector2(72f, 72f);
            _joystick = joyBg.gameObject.AddComponent<VirtualJoystick>();
            _joystick.Configure(joyBg, joyHandle, 56f);

            // Interact button (bottom-right above bottom bar)
            _interactButton = UiTheme.CreateButton(_safeRoot, "BtnInteract", "Tương tác", UiTheme.SecondaryGold, UiTheme.InkText, 26f, OnInteractClicked);
            RectTransform interRt = _interactButton.GetComponent<RectTransform>();
            interRt.anchorMin = new Vector2(0.78f, 0.15f);
            interRt.anchorMax = new Vector2(0.97f, 0.25f);
            interRt.offsetMin = Vector2.zero;
            interRt.offsetMax = Vector2.zero;
            _interactButtonLabel = _interactButton.GetComponentInChildren<TextMeshProUGUI>();
            _interactButton.interactable = false;

            // Bottom action bar
            RectTransform bottomBar = UiTheme.CreatePanel(_safeRoot, "BottomBar", new Color(0.97f, 0.95f, 0.91f, 0.94f));
            bottomBar.anchorMin = new Vector2(0.01f, 0.01f);
            bottomBar.anchorMax = new Vector2(0.99f, 0.11f);
            bottomBar.offsetMin = Vector2.zero;
            bottomBar.offsetMax = Vector2.zero;

            HorizontalLayoutGroup bhlg = bottomBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            bhlg.padding = new RectOffset(14, 14, 10, 10);
            bhlg.spacing = 12f;
            bhlg.childControlWidth = true;
            bhlg.childControlHeight = true;

            UiTheme.CreateButton(bottomBar, "BtnJournal", "Nhật ký", UiTheme.SoftBorder, UiTheme.InkText, 24f, OpenJournalModal);
            UiTheme.CreateButton(bottomBar, "BtnProfile", "Hồ sơ", UiTheme.SoftBorder, UiTheme.InkText, 24f, OpenProfileModal);
            UiTheme.CreateButton(bottomBar, "BtnRelations", "Quan hệ", UiTheme.SoftBorder, UiTheme.InkText, 24f, OpenRelationshipsModal);
            UiTheme.CreateButton(bottomBar, "BtnMap", "Bản đồ", UiTheme.AccentBlue, Color.white, 24f, OpenMapMenuModal);
            UiTheme.CreateButton(bottomBar, "BtnActivities", "Hoạt động", UiTheme.PrimaryGreen, Color.white, 24f, delegate
            {
                OpenActivitiesForLocation(null, "Tất cả hoạt động trong khu phố");
            });
            _advanceQuarterButton = UiTheme.CreateButton(bottomBar, "BtnAdvanceQuarter", "Tiến quý (+1Q)", UiTheme.SecondaryGold, UiTheme.InkText, 26f, OnAdvanceQuarterClicked);

            BuildStoryModal();
            BuildGenericModal();
            BuildErrorModal();
            BuildBusyOverlay();
        }

        private void BuildStoryModal()
        {
            RectTransform overlay = UiTheme.CreatePanel(_safeRoot, "StoryCardModal", UiTheme.ModalBackdrop);
            UiTheme.StretchFull(overlay);
            _storyModal = overlay.gameObject;

            RectTransform card = UiTheme.CreatePanel(overlay, "StoryCard", UiTheme.PanelBg);
            card.anchorMin = new Vector2(0.16f, 0.12f);
            card.anchorMax = new Vector2(0.84f, 0.88f);
            card.offsetMin = Vector2.zero;
            card.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(36, 36, 30, 30);
            vlg.spacing = 16f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            _storyTitle = UiTheme.CreateText(card, "Title", "", 34f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left);
            _storyBody = UiTheme.CreateText(card, "Body", "", 25f, UiTheme.InkText, TextAlignmentOptions.Left);

            _storyWhyButton = UiTheme.CreateButton(card, "BtnWhy", "Vì sao sự kiện này xuất hiện?", UiTheme.AccentBlue, Color.white, 20f, delegate
            {
                _storyCausalText.gameObject.SetActive(!_storyCausalText.gameObject.activeSelf);
            });
            _storyCausalText = UiTheme.CreateText(card, "CausalInfo", "", 20f, UiTheme.MutedText, TextAlignmentOptions.Left);
            _storyCausalText.gameObject.SetActive(false);

            GameObject choicesGo = new GameObject("Choices", typeof(RectTransform));
            choicesGo.transform.SetParent(card, false);
            VerticalLayoutGroup cvlg = choicesGo.AddComponent<VerticalLayoutGroup>();
            cvlg.spacing = 12f;
            cvlg.childControlWidth = true;
            cvlg.childControlHeight = true;
            cvlg.childForceExpandHeight = false;
            _storyChoicesContainer = choicesGo.transform;

            _storyModal.SetActive(false);
        }

        private void BuildGenericModal()
        {
            RectTransform overlay = UiTheme.CreatePanel(_safeRoot, "GenericModal", UiTheme.ModalBackdrop);
            UiTheme.StretchFull(overlay);
            _genericModal = overlay.gameObject;

            RectTransform card = UiTheme.CreatePanel(overlay, "Card", UiTheme.PanelBg);
            card.anchorMin = new Vector2(0.14f, 0.10f);
            card.anchorMax = new Vector2(0.86f, 0.90f);
            card.offsetMin = Vector2.zero;
            card.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(32, 32, 26, 26);
            vlg.spacing = 14f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            _genericTitle = UiTheme.CreateText(card, "Title", "", 32f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left);

            GameObject bodyGo = new GameObject("Body", typeof(RectTransform));
            bodyGo.transform.SetParent(card, false);
            VerticalLayoutGroup bvlg = bodyGo.AddComponent<VerticalLayoutGroup>();
            bvlg.spacing = 10f;
            bvlg.childControlWidth = true;
            bvlg.childControlHeight = true;
            bvlg.childForceExpandHeight = false;
            LayoutElement ble = bodyGo.AddComponent<LayoutElement>();
            ble.flexibleHeight = 1f;
            _genericBodyContainer = bodyGo.transform;

            UiTheme.CreateButton(card, "BtnClose", "Đóng", UiTheme.SoftBorder, UiTheme.InkText, 24f, delegate
            {
                _genericModal.SetActive(false);
            });

            _genericModal.SetActive(false);
        }

        private void BuildErrorModal()
        {
            RectTransform overlay = UiTheme.CreatePanel(_safeRoot, "ErrorDialog", UiTheme.ModalBackdrop);
            UiTheme.StretchFull(overlay);
            _errorModal = overlay.gameObject;

            RectTransform card = UiTheme.CreatePanel(overlay, "Card", UiTheme.PanelBg);
            card.anchorMin = new Vector2(0.28f, 0.32f);
            card.anchorMax = new Vector2(0.72f, 0.68f);
            card.offsetMin = Vector2.zero;
            card.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(28, 28, 24, 24);
            vlg.spacing = 16f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;

            UiTheme.CreateText(card, "Title", "Thông báo", 30f, UiTheme.ErrorRed, TextAlignmentOptions.Left);
            _errorBody = UiTheme.CreateText(card, "Body", "", 24f, UiTheme.InkText, TextAlignmentOptions.Left);
            UiTheme.CreateButton(card, "BtnOk", "Đã hiểu", UiTheme.PrimaryGreen, Color.white, 24f, delegate
            {
                _errorModal.SetActive(false);
            });
            _errorModal.SetActive(false);
        }

        private void BuildBusyOverlay()
        {
            RectTransform overlay = UiTheme.CreatePanel(_safeRoot, "BusyOverlay", new Color(0f, 0f, 0f, 0.35f));
            UiTheme.StretchFull(overlay);
            UiTheme.CreateText(overlay, "BusyLabel", "Đang lưu tiến trình...", 30f, Color.white, TextAlignmentOptions.Center);
            _busyOverlay = overlay.gameObject;
            _busyOverlay.SetActive(false);
        }
    }
}
