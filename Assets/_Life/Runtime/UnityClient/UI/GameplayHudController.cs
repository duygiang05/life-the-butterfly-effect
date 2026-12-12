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
    /// Modern Cozy v1.1.0 Gameplay HUD:
    /// - Bold high-contrast SemiBold Vietnamese typography with drop-shadow UI depth
    /// - Live Guided Next-Step Flow Banner (location badge + actionable objective + pulsing +1 Quý when AP=0)
    /// - Illustrated Visual City Map modal (3 Outdoor Districts + 5 Enterable 2.5D Building Interiors)
    /// - Clean 7-button bottom bar + tabbed modals + scrollable illustrated Story Cards.
    /// Reads exclusively from GameSnapshot and dispatches all actions through Bootstrapper/IGameGateway.
    /// </summary>
    public sealed class GameplayHudController : MonoBehaviour
    {
        private RectTransform _safeRoot;
        private TextMeshProUGUI _headerIdentityText;
        private TextMeshProUGUI _headerApText;
        private TextMeshProUGUI _headerCashText;
        private TextMeshProUGUI _flowLocationText;
        private TextMeshProUGUI _flowGuideText;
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

        private GameObject _genericModal;
        private TextMeshProUGUI _genericTitle;
        private Transform _genericBodyContainer;

        private GameObject _cityMapModal;
        private Transform _cityMapPinsRoot;
        private TextMeshProUGUI _cityMapSubtitle;

        private GameObject _errorModal;
        private TextMeshProUGUI _errorBody;

        private VirtualJoystick _joystick;
        private WorldMapController _worldMap;
        private GridMovementController _playerMove;
        private NpcWorldPresenter _npcPresenter;

        private MapPortal _nearestPortal;
        private NpcWorldActor _nearestNpc;
        private string _activePendingOccurrenceId;
        private bool _shouldPulseAdvance;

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

            // Gentle golden pulse on +1 Quý when AP == 0 so player always sees the natural next step!
            if (_advanceQuarterButton != null)
            {
                bool reduced = Bootstrapper.Instance != null && Bootstrapper.Instance.Settings != null && Bootstrapper.Instance.Settings.ReducedMotion;
                if (_shouldPulseAdvance && !reduced)
                {
                    float s = 1f + Mathf.Sin(Time.unscaledTime * 4.5f) * 0.045f;
                    _advanceQuarterButton.transform.localScale = new Vector3(s, s, 1f);
                }
                else
                {
                    _advanceQuarterButton.transform.localScale = Vector3.one;
                }
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                HandleBackAction();
            }
        }

        private void HandleBackAction()
        {
            if (_errorModal != null && _errorModal.activeSelf) { _errorModal.SetActive(false); return; }
            if (_cityMapModal != null && _cityMapModal.activeSelf) { _cityMapModal.SetActive(false); return; }
            if (_genericModal != null && _genericModal.activeSelf) { _genericModal.SetActive(false); }
        }

        private void UpdateModalMovementLock()
        {
            if (_playerMove == null) return;
            bool anyOpen = (_storyModal != null && _storyModal.activeSelf)
                        || (_genericModal != null && _genericModal.activeSelf)
                        || (_cityMapModal != null && _cityMapModal.activeSelf)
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

            if (_nearestPortal != null && _nearestPortal.IsSceneTransition)
            {
                _interactButton.interactable = true;
                _interactButtonLabel.text = _nearestPortal.Label;
            }
            else if (_nearestNpc != null)
            {
                _interactButton.interactable = true;
                _interactButtonLabel.text = "Trò chuyện: " + _nearestNpc.NpcName;
            }
            else if (_nearestPortal != null)
            {
                _interactButton.interactable = true;
                _interactButtonLabel.text = _nearestPortal.Label;
            }
            else
            {
                _interactButton.interactable = false;
                _interactButtonLabel.text = "Lại gần cửa / NPC";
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
                _headerIdentityText.text = p.Name + " • " + p.AgeYears + " tuổi (" + stage + ") • Q" + st.World.QuarterOfYear + "/" + st.World.CalendarYear;
            }
            if (_headerApText != null)
            {
                StringBuilder dots = new StringBuilder("AP ");
                for (int i = 0; i < p.ApMax; i++) dots.Append(i < p.ApCurrent ? "●" : "○");
                _headerApText.text = dots.ToString();
                _headerApText.color = p.ApCurrent > 0 ? UiTheme.PrimaryGreen : UiTheme.ErrorRed;
            }
            if (_headerCashText != null)
            {
                _headerCashText.text = p.CashVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫";
            }

            _shouldPulseAdvance = !st.IsLifeCompleted && st.GetPendingOccurrence() == null && p.ApCurrent <= 0;
            UpdateGuidedFlowBanner(st);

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

        private void UpdateGuidedFlowBanner(GameState st)
        {
            if (_flowLocationText == null || _flowGuideText == null) return;
            string mapId = _worldMap != null ? _worldMap.MapId : "neighborhood";
            _flowLocationText.text = SceneIds.GetMapDisplayNameVi(mapId);

            PlayerState p = st.Player;
            if (st.GetPendingOccurrence() != null)
            {
                _flowGuideText.text = "★ Có sự kiện cuộc đời đang chờ bạn lựa chọn!";
            }
            else if (p.ApCurrent <= 0)
            {
                _flowGuideText.text = "✓ Đã dùng hết AP quý này → Bấm [+1 Quý] ở góc dưới phải để sang quý mới & mở sự kiện!";
            }
            else if (mapId == "home")
            {
                _flowGuideText.text = "→ Còn " + p.ApCurrent + " AP: Đi tới bàn học để tự học, hoặc ra cửa [Ra Khu Dân Cư] khám phá thành phố!";
            }
            else if (p.AgeYears < 18)
            {
                _flowGuideText.text = "→ Còn " + p.ApCurrent + " AP: Mở [Bản đồ TP] qua Khu Học Xá (Trường & Thư viện) hoặc bấm [Hoạt động] để học & kết bạn!";
            }
            else if (string.Equals(p.CareerId, "none", StringComparison.Ordinal))
            {
                _flowGuideText.text = "→ Đã đủ " + p.AgeYears + " tuổi! Mở [Hồ sơ & Nghề] hoặc tới Trung Tâm Thương Mại để chọn học vấn & xin việc!";
            }
            else
            {
                _flowGuideText.text = "→ Mục tiêu: " + p.CurrentGoal + " (Còn " + p.ApCurrent + " AP — có thể làm dự án hoặc mua sắm!)";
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
            // 1. Prioritize entering a building / exiting room / crossing to another district
            if (_nearestPortal != null && _nearestPortal.IsSceneTransition)
            {
                await TravelToSceneAsync(_nearestPortal.TargetSceneId, _nearestPortal.LocationId, _nearestPortal.TargetSpawnId);
                return;
            }

            // 2. Talk to nearby NPC
            if (_nearestNpc != null)
            {
                if (_nearestNpc.Animator != null && _playerMove != null)
                {
                    _nearestNpc.Animator.FaceTowards(_playerMove.transform.position);
                }
                OpenActivitiesForLocation(_nearestNpc.LocationId, "Gặp gỡ " + _nearestNpc.NpcName);
                return;
            }

            // 3. Interact with room station / outdoor landmark
            if (_nearestPortal != null)
            {
                if (_nearestPortal.LocationId == "shop")
                {
                    OpenShopAndProjectsModal();
                    return;
                }
                if (_nearestPortal.LocationId == "workplace")
                {
                    OpenProfileAndCareerModal(1);
                    return;
                }
                OpenActivitiesForLocation(_nearestPortal.LocationId, _nearestPortal.Label);
            }
        }

        private async System.Threading.Tasks.Task TravelToSceneAsync(string targetSceneId, string targetMapId, string targetSpawnId)
        {
            if (Bootstrapper.Instance == null || Bootstrapper.Instance.Router == null) return;
            IsometricGridMap targetMap = IsometricGridMap.CreateById(targetMapId);
            GridCoord sp;
            if (!targetMap.Spawns.TryGetValue(targetSpawnId, out sp)) sp = new GridCoord(targetMap.Width / 2, targetMap.Height / 2);
            await Bootstrapper.Instance.SavePresentationAsync(targetMapId, targetSpawnId, sp.X, sp.Y);
            await Bootstrapper.Instance.Router.LoadSceneAsync(targetSceneId, targetSpawnId, CancellationToken.None);
        }

        private async void OnAdvanceQuarterClicked()
        {
            if (Bootstrapper.Instance != null) await Bootstrapper.Instance.AdvanceQuarterAsync();
        }

        private async void OnFastForwardYearClicked()
        {
            if (Bootstrapper.Instance != null) await Bootstrapper.Instance.FastForwardQuartersAsync(4);
        }

        // =====================================================================
        // VISUAL ILLUSTRATED CITY MAP MODAL (3 Districts + 5 Enterable Buildings!)
        // =====================================================================
        private void OpenCityMapModal()
        {
            if (_cityMapModal == null || _cityMapPinsRoot == null) return;
            string currentMap = _worldMap != null ? _worldMap.MapId : "neighborhood";
            if (_cityMapSubtitle != null)
            {
                _cityMapSubtitle.text = "Đang ở: " + SceneIds.GetMapDisplayNameVi(currentMap) + "  •  Chạm bất kỳ khu vực hoặc tòa nhà nào để di chuyển ngay!";
            }

            for (int c = _cityMapPinsRoot.childCount - 1; c >= 0; c--)
            {
                Destroy(_cityMapPinsRoot.GetChild(c).gameObject);
            }

            // 3 Outdoor City Districts + 5 Enterable Building Interiors placed directly on the illustrated map!
            AddCityMapPin("Khu Dân Cư\n(Ngoài trời)", "neighborhood", SceneIds.Neighborhood, "square_center",
                new Vector2(0.06f, 0.50f), new Vector2(0.24f, 0.67f), currentMap == "neighborhood", UiTheme.PrimaryGreen);
            AddCityMapPin("Nhà của bạn\n(Vào nhà)", "home", SceneIds.Home, "inside_door",
                new Vector2(0.06f, 0.71f), new Vector2(0.24f, 0.87f), currentMap == "home", UiTheme.SecondaryGold);
            AddCityMapPin("Công viên Xanh\n(Hồ & Nhà chòi)", "neighborhood", SceneIds.Neighborhood, "park_entry",
                new Vector2(0.26f, 0.64f), new Vector2(0.43f, 0.81f), false, UiTheme.PrimaryGreen);

            AddCityMapPin("Khu Học Xá\n(Ngoài trời)", "campus", SceneIds.Campus, "campus_center",
                new Vector2(0.56f, 0.48f), new Vector2(0.74f, 0.64f), currentMap == "campus", UiTheme.PrimaryGreen);
            AddCityMapPin("Trường học\n(Vào lớp học)", "school_interior", SceneIds.SchoolInterior, "inside_door",
                new Vector2(0.56f, 0.69f), new Vector2(0.74f, 0.86f), currentMap == "school_interior", UiTheme.AccentBlue);
            AddCityMapPin("Thư viện\n(Vào phòng đọc)", "library_interior", SceneIds.LibraryInterior, "inside_door",
                new Vector2(0.77f, 0.69f), new Vector2(0.95f, 0.86f), currentMap == "library_interior", UiTheme.AccentBlue);

            AddCityMapPin("Trung Tâm TM\n(Quảng trường)", "downtown", SceneIds.Downtown, "downtown_center",
                new Vector2(0.41f, 0.11f), new Vector2(0.59f, 0.28f), currentMap == "downtown", UiTheme.PrimaryGreen);
            AddCityMapPin("Cửa hàng\n(Vào mua sắm)", "shop_interior", SceneIds.ShopInterior, "inside_door",
                new Vector2(0.24f, 0.17f), new Vector2(0.40f, 0.34f), currentMap == "shop_interior", UiTheme.SecondaryGold);
            AddCityMapPin("TT Việc làm\n(Vào văn phòng)", "workplace_interior", SceneIds.WorkplaceInterior, "inside_door",
                new Vector2(0.60f, 0.17f), new Vector2(0.77f, 0.34f), currentMap == "workplace_interior", UiTheme.AccentBlue);

            _cityMapModal.SetActive(true);
        }

        private void AddCityMapPin(string label, string mapId, string sceneId, string spawnId, Vector2 aMin, Vector2 aMax, bool isHere, Color baseCol)
        {
            string fullLabel = isHere ? ("★ ĐANG Ở ĐÂY\n" + label) : label;
            Color bg = isHere ? UiTheme.ErrorRed : baseCol;
            Color txtCol = (bg == UiTheme.SecondaryGold) ? UiTheme.InkText : Color.white;

            Button b = UiTheme.CreateButton(_cityMapPinsRoot, "Pin_" + mapId + "_" + spawnId, fullLabel, bg, txtCol, 19f, async delegate
            {
                _cityMapModal.SetActive(false);
                if (_worldMap != null && _worldMap.MapId == mapId)
                {
                    GridCoord sp;
                    if (_worldMap.LogicalMap.Spawns.TryGetValue(spawnId, out sp) && _playerMove != null)
                    {
                        _playerMove.NavigateTo(sp);
                    }
                }
                else
                {
                    await TravelToSceneAsync(sceneId, mapId, spawnId);
                }
            });

            RectTransform rt = b.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        // =====================================================================
        // CONTEXT-AWARE ACTIVITIES MODAL (with AP=0 helper & smart links!)
        // =====================================================================
        private void OpenActivitiesForLocation(string locationId, string headerTitle)
        {
            if (Bootstrapper.Instance == null || Bootstrapper.Instance.CurrentSnapshot == null) return;
            GameState st = Bootstrapper.Instance.CurrentSnapshot.State;
            GameCatalog catalog = Bootstrapper.Instance.Gateway.Catalog;

            ClearGenericModal(string.IsNullOrEmpty(headerTitle) ? "Hoạt động trong quý" : headerTitle);

            // Smart Guided AP=0 Banner so player NEVER gets stuck staring at greyed-out buttons!
            if (st.Player.ApCurrent <= 0)
            {
                RectTransform warnCard = UiTheme.CreatePanel(_genericBodyContainer, "ZeroApHint", new Color(0.99f, 0.94f, 0.82f, 1f), true);
                VerticalLayoutGroup wvlg = warnCard.gameObject.AddComponent<VerticalLayoutGroup>();
                wvlg.padding = new RectOffset(20, 20, 14, 14);
                wvlg.spacing = 10f;
                UiTheme.CreateText(warnCard, "WarnTxt",
                    "Bạn đã dùng hết 3/3 AP trong quý này! Hãy bấm nút bên dưới để sang Quý mới (hồi đủ 3 AP và mở sự kiện mới), hoặc ghé Cửa hàng (mua sắm không tốn AP).",
                    21f, UiTheme.InkText, TextAlignmentOptions.Left, true);
                UiTheme.CreateButton(warnCard, "BtnQuickAdv", "Sang Quý tiếp theo (+1 Quý ngay!)", UiTheme.SecondaryGold, UiTheme.InkText, 22f, async delegate
                {
                    _genericModal.SetActive(false);
                    await Bootstrapper.Instance.AdvanceQuarterAsync();
                });
            }

            // Contextual shortcuts inside specialized buildings
            if (locationId == "shop")
            {
                UiTheme.CreateButton(_genericBodyContainer, "ShortcutShop", "Mở Quầy Cửa hàng 12 vật phẩm (Không tốn AP!)", UiTheme.PrimaryGreen, Color.white, 22f, delegate
                {
                    OpenShopAndProjectsModal();
                });
            }
            else if (locationId == "school" || locationId == "workplace")
            {
                UiTheme.CreateButton(_genericBodyContainer, "ShortcutCareer", "Mở bảng Giáo dục & 8 Nhóm Nghề nghiệp", UiTheme.AccentBlue, Color.white, 22f, delegate
                {
                    OpenProfileAndCareerModal(1);
                });
            }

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
                if (!ageOk) reason = " [Yêu cầu " + act.MinAge + "–" + act.MaxAge + " tuổi]";
                else if (!apOk) reason = " [Hết AP — bấm +1 Quý]";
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
                    21f,
                    async delegate
                    {
                        _genericModal.SetActive(false);
                        await Bootstrapper.Instance.PerformActivityAsync(capturedActId);
                    });
                b.GetComponent<LayoutElement>().minHeight = 96f;
                b.GetComponent<LayoutElement>().preferredHeight = 104f;
                b.interactable = canDo;
            }

            if (shown == 0)
            {
                UiTheme.CreateButton(_genericBodyContainer, "ShowAllActs", "Xem toàn bộ 14 hoạt động trên khắp thành phố", UiTheme.PrimaryGreen, Color.white, 22f, delegate
                {
                    OpenActivitiesForLocation(null, "Tất cả hoạt động trong thành phố");
                });
            }

            _genericModal.SetActive(true);
        }

        // =====================================================================
        // TABBED PROFILE + EDUCATION/CAREER + ACHIEVEMENTS/BRANCH MODAL
        // =====================================================================
        private void OpenProfileAndCareerModal(int tabIndex)
        {
            if (Bootstrapper.Instance == null || Bootstrapper.Instance.CurrentSnapshot == null) return;
            GameState st = Bootstrapper.Instance.CurrentSnapshot.State;
            PlayerState p = st.Player;

            string title = tabIndex == 0 ? ("Hồ sơ & Tài chính — " + p.Name)
                         : (tabIndex == 1 ? "Giáo dục & 8 Nhóm Nghề nghiệp" : ("Thành tựu (" + p.Achievements.Count + "/" + AchievementCatalog.All.Count + ") & Nhánh thời gian"));
            ClearGenericModal(title);

            // Clean 3-tab switcher row
            RectTransform tabRow = UiTheme.CreatePanel(_genericBodyContainer, "TabRow", Color.clear, false);
            HorizontalLayoutGroup thlg = tabRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            thlg.spacing = 10f;
            thlg.childControlWidth = true;
            thlg.childControlHeight = true;
            UiTheme.CreateButton(tabRow, "Tab0", "Chỉ số & Tài chính", tabIndex == 0 ? UiTheme.PrimaryGreen : UiTheme.CardSoftBg, tabIndex == 0 ? Color.white : UiTheme.InkText, 21f, delegate { OpenProfileAndCareerModal(0); });
            UiTheme.CreateButton(tabRow, "Tab1", "Học & 8 Nghề", tabIndex == 1 ? UiTheme.PrimaryGreen : UiTheme.CardSoftBg, tabIndex == 1 ? Color.white : UiTheme.InkText, 21f, delegate { OpenProfileAndCareerModal(1); });
            UiTheme.CreateButton(tabRow, "Tab2", "Thành tựu & Nhánh", tabIndex == 2 ? UiTheme.PrimaryGreen : UiTheme.CardSoftBg, tabIndex == 2 ? Color.white : UiTheme.InkText, 21f, delegate { OpenProfileAndCareerModal(2); });

            if (tabIndex == 0) PopulateProfileTab(st);
            else if (tabIndex == 1) PopulateCareerEducationTab(st);
            else PopulateAchievementsBranchTab(st);

            _genericModal.SetActive(true);
        }

        private void PopulateProfileTab(GameState st)
        {
            PlayerState p = st.Player;
            RectTransform infoCard = UiTheme.CreatePanel(_genericBodyContainer, "InfoCard", UiTheme.CardSoftBg, true);
            VerticalLayoutGroup ivlg = infoCard.gameObject.AddComponent<VerticalLayoutGroup>();
            ivlg.padding = new RectOffset(20, 20, 14, 14);
            ivlg.spacing = 6f;
            UiTheme.CreateText(infoCard, "Meta",
                AgeHelper.GetStageLabelVi(AgeHelper.GetStage(p.AgeQuarters)) + " (" + p.AgeYears + " tuổi) • " +
                CareerEducationCatalog.GetEducationLabelVi(p.EducationStatus) + " • " +
                CareerEducationCatalog.GetCareerLabelVi(p.CareerId, p.CareerLevel),
                22f, UiTheme.InkText, TextAlignmentOptions.Left, true);
            UiTheme.CreateText(infoCard, "Goal", "Mục tiêu: " + p.CurrentGoal + "  |  Ký ức: " + st.Memories.Count + "  |  Chuỗi Cánh Bướm: " + st.CausalEdges.Count,
                20f, UiTheme.MutedText, TextAlignmentOptions.Left);

            UiTheme.CreateStatBar(_genericBodyContainer, "Sức khỏe", p.GetStat(StatNames.Health), UiTheme.PrimaryGreen);
            UiTheme.CreateStatBar(_genericBodyContainer, "Tinh thần", p.GetStat(StatNames.Mood), UiTheme.SecondaryGold);
            UiTheme.CreateStatBar(_genericBodyContainer, "Năng lượng", p.GetStat(StatNames.Energy), UiTheme.AccentBlue);
            UiTheme.CreateStatBar(_genericBodyContainer, "Học thuật", p.GetStat(StatNames.Knowledge), UiTheme.AccentBlue);
            UiTheme.CreateStatBar(_genericBodyContainer, "Kỹ năng nghề", p.GetStat(StatNames.CareerSkill), UiTheme.PrimaryGreen);
            UiTheme.CreateStatBar(_genericBodyContainer, "Sáng tạo", p.GetStat(StatNames.Creativity), UiTheme.SecondaryGold);
            UiTheme.CreateStatBar(_genericBodyContainer, "Giao tiếp", p.GetStat(StatNames.Social), UiTheme.AccentBlue);
            UiTheme.CreateStatBar(_genericBodyContainer, "Gắn kết cộng đồng", p.GetStat(StatNames.Belonging), UiTheme.PrimaryGreen);

            UiTheme.CreateText(_genericBodyContainer, "LedgerHeader",
                "Sổ Tài chính — Tiền mặt: " + p.CashVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫  •  Tài sản ròng: " + p.NetWorthVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫",
                23f, UiTheme.GoldTextDark, TextAlignmentOptions.Left, true);
            int lStart = Math.Max(0, st.MoneyLedger.Count - 8);
            for (int i = st.MoneyLedger.Count - 1; i >= lStart; i--)
            {
                MoneyLedgerEntry e = st.MoneyLedger[i];
                string sign = e.AmountVnd >= 0 ? "+" : "";
                Color col = e.AmountVnd >= 0 ? UiTheme.PrimaryGreen : UiTheme.ErrorRed;
                UiTheme.CreateText(_genericBodyContainer, "Led_" + e.EntryId,
                    "  " + sign + e.AmountVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫ — " + e.Reason + " (Còn: " + e.BalanceAfterVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫)",
                    20f, col, TextAlignmentOptions.Left);
            }
        }

        private void PopulateCareerEducationTab(GameState st)
        {
            PlayerState p = st.Player;
            RectTransform summaryCard = UiTheme.CreatePanel(_genericBodyContainer, "EduCareerSummary", UiTheme.CardSoftBg, true);
            VerticalLayoutGroup svlg = summaryCard.gameObject.AddComponent<VerticalLayoutGroup>();
            svlg.padding = new RectOffset(20, 20, 14, 14);
            svlg.spacing = 6f;
            UiTheme.CreateText(summaryCard, "CurEdu", "Học vấn: " + CareerEducationCatalog.GetEducationLabelVi(p.EducationStatus), 23f, UiTheme.InkText, TextAlignmentOptions.Left, true);
            UiTheme.CreateText(summaryCard, "CurJob", "Nghề nghiệp: " + CareerEducationCatalog.GetCareerLabelVi(p.CareerId, p.CareerLevel) + "  •  Thu nhập: " + p.QuarterIncomeVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫/quý", 22f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left, true);
            UiTheme.CreateText(summaryCard, "MarketSummary", "Chỉ số sinh hoạt: " + st.World.CostIndex + "  •  " + st.World.ActiveTrendSummary, 19f, UiTheme.MutedText, TextAlignmentOptions.Left);

            UiTheme.CreateText(_genericBodyContainer, "EduHeader", "Định hướng Học tập (1 AP):", 25f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left, true);
            for (int i = 0; i < CareerEducationCatalog.EducationPaths.Length; i++)
            {
                EducationPathDefinition edu = CareerEducationCatalog.EducationPaths[i];
                bool ageOk = p.AgeYears >= edu.MinAge;
                bool scholarship = p.GetStat(StatNames.Knowledge) >= edu.MinKnowledgeForScholarship && p.GetStat(StatNames.Persistence) >= 50;
                long fee = scholarship ? (edu.TuitionPerQuarterVnd / 4L) : edu.TuitionPerQuarterVnd;
                bool canEnroll = ageOk && p.ApCurrent >= 1 && p.CashVnd >= fee;

                string feeText = fee.ToString("N0", CultureInfo.InvariantCulture) + " ₫" + (scholarship ? " (Học bổng 75%!)" : "");
                string lockNote = !ageOk ? (" [Từ " + edu.MinAge + " tuổi]") : (p.CashVnd < fee ? " [Thiếu tiền ảo]" : (p.ApCurrent < 1 ? " [Hết AP]" : ""));
                string btnLabel = edu.DisplayName + " — " + feeText + lockNote + "\n" + edu.Description;

                string capEduId = edu.Id;
                Button b = UiTheme.CreateButton(_genericBodyContainer, "Edu_" + edu.Id, btnLabel,
                    canEnroll ? UiTheme.AccentBlue : UiTheme.SoftBorder,
                    canEnroll ? Color.white : UiTheme.MutedText, 20f,
                    async delegate
                    {
                        _genericModal.SetActive(false);
                        await Bootstrapper.Instance.ChooseEducationAsync(capEduId);
                    });
                b.GetComponent<LayoutElement>().minHeight = 94f;
                b.GetComponent<LayoutElement>().preferredHeight = 100f;
                b.interactable = canEnroll;
            }

            UiTheme.CreateText(_genericBodyContainer, "CareerHeader", "8 Nhóm Nghề Nghiệp — Ứng tuyển / Thăng tiến (1 AP):", 25f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left, true);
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
                    canApply ? Color.white : UiTheme.MutedText, 20f,
                    async delegate
                    {
                        _genericModal.SetActive(false);
                        await Bootstrapper.Instance.ApplyForJobAsync(capCareerId);
                    });
                b.GetComponent<LayoutElement>().minHeight = 96f;
                b.GetComponent<LayoutElement>().preferredHeight = 104f;
                b.interactable = canApply;
            }
        }

        private void PopulateAchievementsBranchTab(GameState st)
        {
            PlayerState p = st.Player;
            RectTransform utilCard = UiTheme.CreatePanel(_genericBodyContainer, "TimelineUtil", UiTheme.CardSoftBg, true);
            VerticalLayoutGroup uvlg = utilCard.gameObject.AddComponent<VerticalLayoutGroup>();
            uvlg.padding = new RectOffset(20, 20, 14, 14);
            uvlg.spacing = 10f;

            UiTheme.CreateText(utilCard, "UtilHead", "Nhánh thời gian song song & Sao lưu an toàn", 23f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left, true);
            UiTheme.CreateText(utilCard, "UtilDesc",
                "Nhân bản cuộc đời ở tuổi " + p.AgeYears + " sang ô lưu mới để thử ngã rẽ khác mà KHÔNG mất bản gốc!",
                20f, UiTheme.MutedText, TextAlignmentOptions.Left);

            UiTheme.CreateButton(utilCard, "BtnCreateBranch", "Tạo nhánh thời gian mới (Tuổi " + p.AgeYears + " Q" + st.World.QuarterOfYear + ")", UiTheme.AccentBlue, Color.white, 21f, async delegate
            {
                _genericModal.SetActive(false);
                await Bootstrapper.Instance.CreateBranchAsync("Nhánh tuổi " + p.AgeYears);
            });

            UiTheme.CreateButton(utilCard, "BtnExportBackup", "Sao lưu Save hiện tại ra tệp Backup (SHA-256)", UiTheme.SecondaryGold, UiTheme.InkText, 21f, async delegate
            {
                _genericModal.SetActive(false);
                await Bootstrapper.Instance.ExportActiveSaveBackupAsync();
            });

            UiTheme.CreateText(_genericBodyContainer, "GoalHdr", "Chọn mục tiêu cá nhân:", 23f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left, true);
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
                Button gb = UiTheme.CreateButton(_genericBodyContainer, "GoalOpt_" + g, "Đặt mục tiêu: " + capGoal, UiTheme.CardSoftBg, UiTheme.InkText, 20f, async delegate
                {
                    _genericModal.SetActive(false);
                    await Bootstrapper.Instance.SetGoalAsync(capGoal);
                });
                gb.GetComponent<LayoutElement>().minHeight = 62f;
                gb.GetComponent<LayoutElement>().preferredHeight = 66f;
            }

            UiTheme.CreateText(_genericBodyContainer, "AchHdr", "Danh sách 16 Thành tựu Cuộc đời:", 24f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left, true);
            for (int i = 0; i < AchievementCatalog.All.Count; i++)
            {
                AchievementDefinition a = AchievementCatalog.All[i];
                bool unlocked = p.Achievements.Contains(a.Id);
                RectTransform acard = UiTheme.CreatePanel(_genericBodyContainer, "Ach_" + a.Id,
                    unlocked ? new Color(0.90f, 0.96f, 0.92f, 1f) : UiTheme.CardSoftBg, true);
                VerticalLayoutGroup avlg = acard.gameObject.AddComponent<VerticalLayoutGroup>();
                avlg.padding = new RectOffset(18, 18, 12, 12);
                avlg.spacing = 4f;
                string mark = unlocked ? "★ [ĐÃ MỞ] " : "○ [Chưa mở] ";
                UiTheme.CreateText(acard, "Title", mark + a.Title + " (" + a.Category + ")", 21f,
                    unlocked ? UiTheme.PrimaryGreen : UiTheme.MutedText, TextAlignmentOptions.Left, true);
                UiTheme.CreateText(acard, "Desc", a.Description, 19f, UiTheme.InkText, TextAlignmentOptions.Left);
            }
        }

        // =====================================================================
        // TABBED JOURNAL + 12 LIVING NPCS MODAL
        // =====================================================================
        private void OpenJournalAndRelationsModal(int tabIndex)
        {
            if (Bootstrapper.Instance == null || Bootstrapper.Instance.CurrentSnapshot == null) return;
            GameState st = Bootstrapper.Instance.CurrentSnapshot.State;
            ClearGenericModal(tabIndex == 0 ? ("Nhật ký cuộc đời (" + st.Journal.Count + " ghi chép)") : ("Quan hệ & NPC sống (" + st.Npcs.Count + " cư dân)"));

            RectTransform tabRow = UiTheme.CreatePanel(_genericBodyContainer, "JTabRow", Color.clear, false);
            HorizontalLayoutGroup thlg = tabRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            thlg.spacing = 12f;
            thlg.childControlWidth = true;
            thlg.childControlHeight = true;
            UiTheme.CreateButton(tabRow, "JTab0", "Nhật ký Cánh Bướm", tabIndex == 0 ? UiTheme.PrimaryGreen : UiTheme.CardSoftBg, tabIndex == 0 ? Color.white : UiTheme.InkText, 21f, delegate { OpenJournalAndRelationsModal(0); });
            UiTheme.CreateButton(tabRow, "JTab1", "12 Cư dân & Quan hệ", tabIndex == 1 ? UiTheme.PrimaryGreen : UiTheme.CardSoftBg, tabIndex == 1 ? Color.white : UiTheme.InkText, 21f, delegate { OpenJournalAndRelationsModal(1); });

            if (tabIndex == 0)
            {
                int start = Math.Max(0, st.Journal.Count - 30);
                for (int i = st.Journal.Count - 1; i >= start; i--)
                {
                    JournalEntry j = st.Journal[i];
                    bool isButterfly = j.CauseIds != null && j.CauseIds.Count > 0;
                    RectTransform itemCard = UiTheme.CreatePanel(_genericBodyContainer, "J_" + j.EntryId,
                        isButterfly ? new Color(0.98f, 0.94f, 0.84f, 1f) : UiTheme.CardSoftBg, true);
                    VerticalLayoutGroup vlg = itemCard.gameObject.AddComponent<VerticalLayoutGroup>();
                    vlg.padding = new RectOffset(20, 20, 14, 14);
                    vlg.spacing = 5f;

                    string tag = isButterfly ? "  [Hiệu ứng Cánh Bướm]" : "";
                    UiTheme.CreateText(itemCard, "Head", "[Tuổi " + j.AgeYears + " • Q" + j.Quarter + "]  " + j.Title + tag, 22f,
                        isButterfly ? UiTheme.PrimaryGreen : UiTheme.InkText, TextAlignmentOptions.Left, true);
                    UiTheme.CreateText(itemCard, "Sum", j.Summary, 20f, UiTheme.MutedText, TextAlignmentOptions.Left);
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
                        UiTheme.CreateText(itemCard, "CauseLine", csb.ToString(), 18f, UiTheme.AccentBlue, TextAlignmentOptions.Left, true);
                    }
                }
            }
            else
            {
                for (int i = 0; i < st.Npcs.Count; i++)
                {
                    NpcState npc = st.Npcs[i];
                    RelationshipEdge edge = st.FindRelationship(st.Player.Id, npc.Id);
                    int closeness = edge != null ? edge.Closeness : 0;
                    int trust = edge != null ? edge.Trust : 0;

                    RectTransform card = UiTheme.CreatePanel(_genericBodyContainer, "NpcCard_" + npc.Id, UiTheme.CardSoftBg, true);
                    VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
                    vlg.padding = new RectOffset(20, 20, 14, 14);
                    vlg.spacing = 5f;

                    UiTheme.CreateText(card, "Name", npc.Name + " (" + npc.AgeYears + " tuổi • " + npc.Occupation + ")  •  Đang ở: " + npc.CurrentLocationId, 22f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left, true);
                    UiTheme.CreateText(card, "Rel", "Thân thiết: " + closeness + "/100   |   Tin tưởng: " + trust + "/100   |   Mục tiêu: " + npc.CurrentGoal, 20f, UiTheme.InkText, TextAlignmentOptions.Left);
                    UiTheme.CreateText(card, "Act", "Hoạt động quý gần nhất: " + npc.LastActionSummary, 19f, UiTheme.MutedText, TextAlignmentOptions.Left);
                }
            }

            _genericModal.SetActive(true);
        }

        // =====================================================================
        // SHOP (12 ITEMS) & PERSONAL PROJECTS (6) MODAL
        // =====================================================================
        private void OpenShopAndProjectsModal()
        {
            if (Bootstrapper.Instance == null || Bootstrapper.Instance.CurrentSnapshot == null) return;
            GameState st = Bootstrapper.Instance.CurrentSnapshot.State;
            PlayerState p = st.Player;
            ClearGenericModal("Cửa hàng Tiện ích (0 AP) & Dự án cá nhân");

            UiTheme.CreateText(_genericBodyContainer, "ShopHdr", "Cửa hàng 12 Vật phẩm (Tiền mặt: " + p.CashVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫ • Không tốn AP):", 24f, UiTheme.GoldTextDark, TextAlignmentOptions.Left, true);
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
                    owned ? UiTheme.PrimaryGreen : (canBuy ? Color.white : UiTheme.MutedText), 20f,
                    async delegate
                    {
                        _genericModal.SetActive(false);
                        await Bootstrapper.Instance.PurchaseItemAsync(capItemId);
                    });
                b.GetComponent<LayoutElement>().minHeight = 94f;
                b.GetComponent<LayoutElement>().preferredHeight = 100f;
                b.interactable = canBuy;
            }

            UiTheme.CreateText(_genericBodyContainer, "ProjHdr", "6 Dự án cá nhân nhiều quý (1 AP mỗi bước):", 24f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left, true);
            for (int i = 0; i < ShopAndProjectsCatalog.Projects.Count; i++)
            {
                PersonalProjectDefinition def = ShopAndProjectsCatalog.Projects[i];
                ProjectProgress pr = p.FindProject(def.Id);
                string capProjId = def.Id;

                if (pr != null && pr.IsCompleted)
                {
                    UiTheme.CreateText(_genericBodyContainer, "PrjDone_" + def.Id,
                        "✓ [HOÀN THÀNH] " + def.Title + " — Đã nhận thưởng +" + def.RewardVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫",
                        21f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left, true);
                    continue;
                }

                if (pr != null)
                {
                    bool canWork = p.ApCurrent >= def.ApPerStep;
                    string label = "Tiếp tục: " + def.Title + " (Bước " + pr.CurrentStep + "/" + pr.TotalSteps + " • 1 AP)" + (canWork ? "" : " [Hết AP]") + "\n" + def.Description;
                    Button b = UiTheme.CreateButton(_genericBodyContainer, "PrjWork_" + def.Id, label,
                        canWork ? UiTheme.SecondaryGold : UiTheme.SoftBorder,
                        canWork ? UiTheme.InkText : UiTheme.MutedText, 20f,
                        async delegate
                        {
                            _genericModal.SetActive(false);
                            await Bootstrapper.Instance.WorkOnProjectAsync(capProjId);
                        });
                    b.GetComponent<LayoutElement>().minHeight = 96f;
                    b.GetComponent<LayoutElement>().preferredHeight = 102f;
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
                        canStart ? Color.white : UiTheme.MutedText, 20f,
                        async delegate
                        {
                            _genericModal.SetActive(false);
                            await Bootstrapper.Instance.StartProjectAsync(capProjId);
                        });
                    b.GetComponent<LayoutElement>().minHeight = 96f;
                    b.GetComponent<LayoutElement>().preferredHeight = 102f;
                    b.interactable = canStart;
                }
            }

            _genericModal.SetActive(true);
        }

        // =====================================================================
        // ILLUSTRATED STORY CARD MODAL
        // =====================================================================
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
                b.GetComponent<LayoutElement>().minHeight = 76f;
                b.GetComponent<LayoutElement>().preferredHeight = 82f;
                b.interactable = ch.IsAvailable;
            }

            _storyModal.SetActive(true);
        }

        private void ShowLifeSummaryModal(GameState st)
        {
            ClearGenericModal("Tổng kết Cuộc đời — " + st.Player.Name);
            string bio = LifeBiographyBuilder.BuildBiography(st);
            UiTheme.CreateText(_genericBodyContainer, "BioText", bio, 22f, UiTheme.InkText, TextAlignmentOptions.Left);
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

        // =====================================================================
        // HUD CONSTRUCTION
        // =====================================================================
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

            // 1. Sleek Top Status Bar (Bold, High Contrast!)
            RectTransform topBar = UiTheme.CreatePanel(_safeRoot, "TopBar", new Color(1f, 0.99f, 0.96f, 0.97f), true);
            topBar.anchorMin = new Vector2(0.015f, 0.900f);
            topBar.anchorMax = new Vector2(0.985f, 0.988f);
            topBar.offsetMin = Vector2.zero;
            topBar.offsetMax = Vector2.zero;

            HorizontalLayoutGroup thlg = topBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            thlg.padding = new RectOffset(24, 18, 8, 8);
            thlg.spacing = 16f;
            thlg.childControlWidth = true;
            thlg.childControlHeight = true;

            _headerIdentityText = UiTheme.CreateText(topBar, "Identity", "Minh An • 6 tuổi • Q1/2030", 25f, UiTheme.InkText, TextAlignmentOptions.Left, true);
            _headerIdentityText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 2.3f;

            _headerApText = UiTheme.CreateText(topBar, "ApPips", "AP ●●●", 27f, UiTheme.PrimaryGreen, TextAlignmentOptions.Center, true);
            _headerApText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0.8f;

            _headerCashText = UiTheme.CreateText(topBar, "Cash", "300,000 ₫", 26f, UiTheme.GoldTextDark, TextAlignmentOptions.Right, true);
            _headerCashText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1.0f;

            Button menuBtn = UiTheme.CreateButton(topBar, "BtnMenu", "Menu", UiTheme.SoftBorder, UiTheme.InkText, 22f, async delegate
            {
                if (Bootstrapper.Instance != null)
                {
                    await Bootstrapper.Instance.Router.LoadSceneAsync(SceneIds.MainMenu, null, CancellationToken.None);
                }
            });
            LayoutElement menuLe = menuBtn.GetComponent<LayoutElement>();
            menuLe.minWidth = 122f;
            menuLe.preferredWidth = 128f;

            // 2. Live Guided Next-Step Flow Banner (Always shows exact location + clear next action!)
            RectTransform flowRt = UiTheme.CreatePanel(_safeRoot, "GuidedFlowBanner", UiTheme.DarkBanner, true);
            flowRt.anchorMin = new Vector2(0.015f, 0.822f);
            flowRt.anchorMax = new Vector2(0.985f, 0.890f);
            flowRt.offsetMin = Vector2.zero;
            flowRt.offsetMax = Vector2.zero;

            HorizontalLayoutGroup fhlg = flowRt.gameObject.AddComponent<HorizontalLayoutGroup>();
            fhlg.padding = new RectOffset(22, 22, 6, 6);
            fhlg.spacing = 18f;
            fhlg.childControlWidth = true;
            fhlg.childControlHeight = true;

            _flowLocationText = UiTheme.CreateText(flowRt, "FlowLoc", "Khu Dân Cư Nắng Mới", 21f, UiTheme.SecondaryGold, TextAlignmentOptions.Left, true);
            LayoutElement flLe = _flowLocationText.gameObject.AddComponent<LayoutElement>();
            flLe.minWidth = 310f;
            flLe.preferredWidth = 340f;

            _flowGuideText = UiTheme.CreateText(flowRt, "FlowGuide", "→ Dùng cần gạt di chuyển tự do 360° hoặc mở [Bản đồ TP] khám phá thành phố!", 20f, Color.white, TextAlignmentOptions.Left, false);
            _flowGuideText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // 3. Toast banner (strictly below GuidedFlowBanner — ZERO overlap!)
            RectTransform toastRt = UiTheme.CreatePanel(_safeRoot, "ToastBanner", UiTheme.PrimaryGreen, true);
            toastRt.anchorMin = new Vector2(0.18f, 0.735f);
            toastRt.anchorMax = new Vector2(0.82f, 0.808f);
            toastRt.offsetMin = Vector2.zero;
            toastRt.offsetMax = Vector2.zero;
            _toastText = UiTheme.CreateText(toastRt, "ToastText", "", 22f, Color.white, TextAlignmentOptions.Center, true);
            UiTheme.StretchFull(_toastText.rectTransform);
            _toastBanner = toastRt.gameObject;
            _toastBanner.SetActive(false);

            // 4. Circular Virtual Joystick (360° smooth analog control, bottom-left)
            RectTransform joyBg = UiTheme.CreatePanel(_safeRoot, "VirtualJoystick", Color.white, false);
            Image jBaseImg = joyBg.GetComponent<Image>();
            Sprite jBaseSp = Resources.Load<Sprite>("UI/ui_joystick_base");
            if (jBaseSp != null) jBaseImg.sprite = jBaseSp;
            else jBaseImg.color = new Color(0.15f, 0.20f, 0.27f, 0.28f);

            joyBg.anchorMin = new Vector2(0.03f, 0.145f);
            joyBg.anchorMax = new Vector2(0.03f, 0.145f);
            joyBg.pivot = new Vector2(0f, 0f);
            joyBg.sizeDelta = new Vector2(196f, 196f);

            RectTransform joyHandle = UiTheme.CreatePanel(joyBg, "Handle", Color.white, false);
            Image jKnobImg = joyHandle.GetComponent<Image>();
            Sprite jKnobSp = Resources.Load<Sprite>("UI/ui_joystick_knob");
            if (jKnobSp != null) jKnobImg.sprite = jKnobSp;
            else jKnobImg.color = UiTheme.PrimaryGreen;

            joyHandle.anchorMin = new Vector2(0.5f, 0.5f);
            joyHandle.anchorMax = new Vector2(0.5f, 0.5f);
            joyHandle.sizeDelta = new Vector2(84f, 84f);
            _joystick = joyBg.gameObject.AddComponent<VirtualJoystick>();
            _joystick.Configure(joyBg, joyHandle, 60f);

            // 5. Prominent Contextual Interact / Enter Building Button (bottom-right)
            _interactButton = UiTheme.CreateButton(_safeRoot, "BtnInteract", "Lại gần cửa / NPC", UiTheme.SecondaryGold, UiTheme.InkText, 24f, OnInteractClicked);
            RectTransform interRt = _interactButton.GetComponent<RectTransform>();
            interRt.anchorMin = new Vector2(0.73f, 0.148f);
            interRt.anchorMax = new Vector2(0.98f, 0.250f);
            interRt.offsetMin = Vector2.zero;
            interRt.offsetMax = Vector2.zero;
            _interactButtonLabel = _interactButton.GetComponentInChildren<TextMeshProUGUI>();
            _interactButton.interactable = false;

            // 6. Clean Spacious 7-Button Bottom Action Bar (Bold, zero crowding!)
            RectTransform bottomBar = UiTheme.CreatePanel(_safeRoot, "BottomBar", new Color(1f, 0.99f, 0.96f, 0.97f), true);
            bottomBar.anchorMin = new Vector2(0.015f, 0.015f);
            bottomBar.anchorMax = new Vector2(0.985f, 0.118f);
            bottomBar.offsetMin = Vector2.zero;
            bottomBar.offsetMax = Vector2.zero;

            HorizontalLayoutGroup bhlg = bottomBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            bhlg.padding = new RectOffset(14, 14, 9, 9);
            bhlg.spacing = 12f;
            bhlg.childControlWidth = true;
            bhlg.childControlHeight = true;

            UiTheme.CreateButton(bottomBar, "BtnCityMap", "Bản đồ TP", UiTheme.AccentBlue, Color.white, 23f, OpenCityMapModal);
            UiTheme.CreateButton(bottomBar, "BtnActivities", "Hoạt động", UiTheme.PrimaryGreen, Color.white, 23f, delegate
            {
                string loc = _worldMap != null && _worldMap.LogicalMap != null && _worldMap.LogicalMap.IsIndoor
                    ? _worldMap.LogicalMap.InteriorTheme
                    : null;
                OpenActivitiesForLocation(loc, loc != null ? SceneIds.GetMapDisplayNameVi(_worldMap.MapId) : "Hoạt động trên khắp thành phố");
            });
            UiTheme.CreateButton(bottomBar, "BtnProfileCareer", "Hồ sơ & Nghề", UiTheme.CardSoftBg, UiTheme.InkText, 23f, delegate { OpenProfileAndCareerModal(0); });
            UiTheme.CreateButton(bottomBar, "BtnShop", "Cửa hàng", UiTheme.CardSoftBg, UiTheme.InkText, 23f, OpenShopAndProjectsModal);
            UiTheme.CreateButton(bottomBar, "BtnJournalRel", "Nhật ký & NPC", UiTheme.CardSoftBg, UiTheme.InkText, 23f, delegate { OpenJournalAndRelationsModal(0); });
            _advanceQuarterButton = UiTheme.CreateButton(bottomBar, "BtnAdvanceQuarter", "+1 Quý", UiTheme.SecondaryGold, UiTheme.InkText, 24f, OnAdvanceQuarterClicked);
            _fastForwardButton = UiTheme.CreateButton(bottomBar, "BtnFastForward", "+1 Năm", UiTheme.PrimaryGreen, Color.white, 23f, OnFastForwardYearClicked);

            BuildStoryModal();
            BuildCityMapModal();
            BuildGenericModal();
            BuildErrorModal();
            BuildBusyOverlay();
        }

        private void BuildCityMapModal()
        {
            RectTransform overlay = UiTheme.CreatePanel(_safeRoot, "CityMapModal", UiTheme.ModalBackdrop, false);
            UiTheme.StretchFull(overlay);
            _cityMapModal = overlay.gameObject;

            RectTransform card = UiTheme.CreatePanel(overlay, "CityMapCard", UiTheme.PanelBg, true);
            card.anchorMin = new Vector2(0.06f, 0.06f);
            card.anchorMax = new Vector2(0.94f, 0.94f);
            card.offsetMin = Vector2.zero;
            card.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(28, 28, 20, 20);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            UiTheme.CreateText(card, "Title", "Bản đồ Thành phố Nắng Mới (3 Khu vực • 5 Tòa nhà có thể bước vào)", 30f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left, true);
            _cityMapSubtitle = UiTheme.CreateText(card, "Sub", "", 20f, UiTheme.MutedText, TextAlignmentOptions.Left);

            // Illustrated Bird's-Eye Map Frame with clickable district & interior pins
            GameObject mapFrame = new GameObject("MapImageFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            mapFrame.transform.SetParent(card, false);
            Image mapImg = mapFrame.GetComponent<Image>();
            Sprite mapSp = Resources.Load<Sprite>("UI/city_map_bg");
            if (mapSp != null) mapImg.sprite = mapSp;
            else mapImg.color = new Color(0.76f, 0.85f, 0.72f, 1f);
            LayoutElement mapLe = mapFrame.GetComponent<LayoutElement>();
            mapLe.flexibleHeight = 1f;
            mapLe.minHeight = 360f;
            _cityMapPinsRoot = mapFrame.transform;

            UiTheme.CreateButton(card, "BtnCloseCityMap", "Đóng Bản đồ", UiTheme.SoftBorder, UiTheme.InkText, 24f, delegate
            {
                _cityMapModal.SetActive(false);
            });

            _cityMapModal.SetActive(false);
        }

        private void BuildStoryModal()
        {
            RectTransform overlay = UiTheme.CreatePanel(_safeRoot, "StoryCardModal", UiTheme.ModalBackdrop, false);
            UiTheme.StretchFull(overlay);
            _storyModal = overlay.gameObject;

            RectTransform card = UiTheme.CreatePanel(overlay, "StoryCard", UiTheme.PanelBg, true);
            card.anchorMin = new Vector2(0.11f, 0.06f);
            card.anchorMax = new Vector2(0.89f, 0.94f);
            card.offsetMin = Vector2.zero;
            card.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(32, 32, 22, 22);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            _storyTitle = UiTheme.CreateText(card, "Title", "", 32f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left, true);

            Transform storyScroll = UiTheme.CreateScrollList(card, "StoryFullScroll", 12f);

            GameObject bannerGo = new GameObject("StoryBanner", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            bannerGo.transform.SetParent(storyScroll, false);
            _storyBannerImage = bannerGo.GetComponent<Image>();
            _storyBannerImage.preserveAspect = true;
            LayoutElement bLe = bannerGo.GetComponent<LayoutElement>();
            bLe.minHeight = 135f;
            bLe.preferredHeight = 150f;

            _storyBody = UiTheme.CreateText(storyScroll, "Body", "", 23f, UiTheme.InkText, TextAlignmentOptions.Left);

            _storyWhyButton = UiTheme.CreateButton(storyScroll, "BtnWhy", "Vì sao sự kiện này xuất hiện? (Hiệu ứng Cánh Bướm)", UiTheme.AccentBlue, Color.white, 20f, delegate
            {
                _storyCausalText.gameObject.SetActive(!_storyCausalText.gameObject.activeSelf);
            });
            _storyCausalText = UiTheme.CreateText(storyScroll, "CausalInfo", "", 20f, UiTheme.MutedText, TextAlignmentOptions.Left);
            _storyCausalText.gameObject.SetActive(false);

            GameObject choicesWrap = new GameObject("ChoicesWrap", typeof(RectTransform), typeof(VerticalLayoutGroup));
            choicesWrap.transform.SetParent(storyScroll, false);
            VerticalLayoutGroup cwVlg = choicesWrap.GetComponent<VerticalLayoutGroup>();
            cwVlg.spacing = 12f;
            cwVlg.childControlWidth = true;
            cwVlg.childControlHeight = true;
            cwVlg.childForceExpandHeight = false;
            _storyChoicesContainer = choicesWrap.transform;

            _storyModal.SetActive(false);
        }

        private void BuildGenericModal()
        {
            RectTransform overlay = UiTheme.CreatePanel(_safeRoot, "GenericModal", UiTheme.ModalBackdrop, false);
            UiTheme.StretchFull(overlay);
            _genericModal = overlay.gameObject;

            RectTransform card = UiTheme.CreatePanel(overlay, "Card", UiTheme.PanelBg, true);
            card.anchorMin = new Vector2(0.08f, 0.06f);
            card.anchorMax = new Vector2(0.92f, 0.94f);
            card.offsetMin = Vector2.zero;
            card.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(28, 28, 22, 22);
            vlg.spacing = 12f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            _genericTitle = UiTheme.CreateText(card, "Title", "", 31f, UiTheme.PrimaryGreen, TextAlignmentOptions.Left, true);
            _genericBodyContainer = UiTheme.CreateScrollList(card, "BodyScroll", 12f);

            UiTheme.CreateButton(card, "BtnClose", "Đóng", UiTheme.SoftBorder, UiTheme.InkText, 24f, delegate
            {
                _genericModal.SetActive(false);
            });

            _genericModal.SetActive(false);
        }

        private void BuildErrorModal()
        {
            RectTransform overlay = UiTheme.CreatePanel(_safeRoot, "ErrorModal", UiTheme.ModalBackdrop, false);
            UiTheme.StretchFull(overlay);
            _errorModal = overlay.gameObject;

            RectTransform card = UiTheme.CreatePanel(overlay, "ErrorCard", UiTheme.PanelBg, true);
            card.anchorMin = new Vector2(0.24f, 0.30f);
            card.anchorMax = new Vector2(0.76f, 0.70f);
            card.offsetMin = Vector2.zero;
            card.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(32, 32, 24, 24);
            vlg.spacing = 18f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;

            UiTheme.CreateText(card, "ErrTitle", "Thông báo", 30f, UiTheme.ErrorRed, TextAlignmentOptions.Left, true);
            _errorBody = UiTheme.CreateText(card, "ErrBody", "", 23f, UiTheme.InkText, TextAlignmentOptions.Left);
            UiTheme.CreateButton(card, "BtnErrOk", "Đã hiểu", UiTheme.PrimaryGreen, Color.white, 24f, delegate
            {
                _errorModal.SetActive(false);
            });

            _errorModal.SetActive(false);
        }

        private void BuildBusyOverlay()
        {
            RectTransform overlay = UiTheme.CreatePanel(_safeRoot, "BusyOverlay", new Color(0.08f, 0.12f, 0.16f, 0.42f), false);
            UiTheme.StretchFull(overlay);
            UiTheme.CreateText(overlay, "BusyTxt", "Đang lưu tiến trình...", 30f, Color.white, TextAlignmentOptions.Center, true);
            _busyOverlay = overlay.gameObject;
            _busyOverlay.SetActive(false);
        }
    }
}
