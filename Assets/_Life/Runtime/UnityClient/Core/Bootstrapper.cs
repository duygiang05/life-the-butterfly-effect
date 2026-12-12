using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Life.Application;
using Life.Domain.Commands;
using Life.Domain.Events;
using Life.Domain.Model;
using Life.Domain.Simulation;
using Life.Infrastructure.Catalog;
using Life.Infrastructure.Persistence;
using UnityEngine;
using UnityEngine.Networking;

namespace Life.UnityClient.Core
{
    /// <summary>
    /// Single composition root for the Unity client (GDD Section 11).
    /// Owns IGameGateway, SceneRouter, SettingsService, and AudioService.
    /// UI and Views never mutate GameState or storage directly.
    /// </summary>
    public sealed class Bootstrapper : MonoBehaviour
    {
        public static Bootstrapper Instance { get; private set; }

        public IGameGateway Gateway { get; private set; }
        public ISaveStore SaveStore { get; private set; }
        public SceneRouter Router { get; private set; }
        public SettingsService Settings { get; private set; }
        public AudioService Audio { get; private set; }
        public AppUpdateService Updater { get; private set; }

        public GameSnapshot CurrentSnapshot { get; private set; }
        public bool IsInitialized { get; private set; }
        public bool IsCommandBusy { get; private set; }
        public string LastInitError { get; private set; }
        public string PendingSpawnId { get; set; }

        public event Action<GameSnapshot> SnapshotChanged;
        public event Action<bool> CommandBusyChanged;
        public event Action<string> ErrorOccurred;
        public event Action<string> ToastMessage;

        private CancellationTokenSource _lifetimeCts;

        private async void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            _lifetimeCts = new CancellationTokenSource();
            Settings = new SettingsService();
            Updater = new AppUpdateService();
            Router = gameObject.GetComponent<SceneRouter>() ?? gameObject.AddComponent<SceneRouter>();
            Audio = gameObject.GetComponent<AudioService>() ?? gameObject.AddComponent<AudioService>();
            Audio.ApplySettings(Settings);

            await InitializeServicesAsync(_lifetimeCts.Token);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                if (_lifetimeCts != null)
                {
                    _lifetimeCts.Cancel();
                    _lifetimeCts.Dispose();
                }
                Instance = null;
            }
        }

        private async void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && IsInitialized && Gateway != null && CurrentSnapshot != null && CurrentSnapshot.State != null)
            {
                try
                {
                    await Gateway.SavePresentationAsync(CurrentSnapshot.State.Presentation, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[LIFE] Best-effort presentation save on pause failed: " + ex.Message);
                }
            }
        }

        public async Task InitializeServicesAsync(CancellationToken ct)
        {
            if (IsInitialized) return;

            try
            {
                GameCatalog catalog = await LoadCatalogCrossPlatformAsync(ct);
                string saveRoot = Path.Combine(UnityEngine.Application.persistentDataPath, "life_saves");
                ISaveStore saveStore = new AtomicJsonSaveStore(saveRoot);
                SaveStore = saveStore;
                ILifeSimulation sim = new LifeSimulationEngine();
                Gateway = new LocalGameGateway(sim, saveStore, catalog);
                IsInitialized = true;
                LastInitError = null;
                Debug.Log("[LIFE] Bootstrapper initialized. Catalog=" + catalog.CatalogVersion + " SaveRoot=" + saveRoot);

                // Non-blocking background GitHub Release OTA update check (strictly optional, offline-safe)
                if (Updater != null)
                {
                    _ = Updater.CheckForUpdatesAsync(false, _lifetimeCts.Token);
                }

                if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == SceneIds.Bootstrap)
                {
                    await Router.LoadSceneAsync(SceneIds.MainMenu, null, ct);
                }
            }
            catch (Exception ex)
            {
                LastInitError = ex.Message;
                Debug.LogError("[LIFE] Bootstrapper initialization failed: " + ex);
                RaiseError("Không thể khởi tạo dữ liệu game: " + ex.Message);
            }
        }

        /// <summary>
        /// Allows PlayMode tests to inject a custom isolated gateway and save directory.
        /// </summary>
        public void InjectTestGateway(IGameGateway testGateway)
        {
            Gateway = testGateway;
            IsInitialized = testGateway != null;
        }

        private async Task<GameCatalog> LoadCatalogCrossPlatformAsync(CancellationToken ct)
        {
            string baseDir = Path.Combine(UnityEngine.Application.streamingAssetsPath, "LifeCatalog");
            string manifest = await ReadStreamingTextAsync(Path.Combine(baseDir, "catalog-manifest.json"), ct);
            string locations = await ReadStreamingTextAsync(Path.Combine(baseDir, "locations.json"), ct);
            string npcs = await ReadStreamingTextAsync(Path.Combine(baseDir, "npcs.json"), ct);
            string activities = await ReadStreamingTextAsync(Path.Combine(baseDir, "activities.json"), ct);
            string eventsJson = await ReadStreamingTextAsync(Path.Combine(baseDir, "events.json"), ct);
            return FileCatalogRepository.ParseFromJsonStrings(manifest, locations, npcs, activities, eventsJson);
        }

        private static async Task<string> ReadStreamingTextAsync(string path, CancellationToken ct)
        {
            // Android StreamingAssets are packaged inside APK jar and must be loaded via UnityWebRequest (GDD Section 11)
            if (path.Contains("://") || path.Contains(":///"))
            {
                using (UnityWebRequest req = UnityWebRequest.Get(path))
                {
                    UnityWebRequestAsyncOperation op = req.SendWebRequest();
                    while (!op.isDone)
                    {
                        ct.ThrowIfCancellationRequested();
                        await Task.Yield();
                    }
                    if (req.result != UnityWebRequest.Result.Success)
                    {
                        throw new IOException("Failed to read StreamingAsset " + path + ": " + req.error);
                    }
                    return req.downloadHandler.text;
                }
            }

            return File.ReadAllText(path);
        }

        public async Task<List<SaveSlotSummary>> ListSavesAsync()
        {
            if (!IsInitialized || Gateway == null) return new List<SaveSlotSummary>();
            return await Gateway.ListSavesAsync(_lifetimeCts.Token);
        }

        public async Task<bool> LoadSaveAndEnterWorldAsync(string saveId)
        {
            if (!IsInitialized || Gateway == null || IsCommandBusy) return false;
            SetBusy(true);
            try
            {
                GameSnapshot snap = await Gateway.LoadSaveAsync(saveId, _lifetimeCts.Token);
                if (snap == null || snap.State == null)
                {
                    RaiseError("Không tìm thấy hoặc không thể đọc bản lưu '" + saveId + "'.");
                    return false;
                }
                PublishSnapshot(snap);
                string targetScene = string.Equals(snap.State.Presentation.LocationId, "home", StringComparison.Ordinal)
                    ? SceneIds.Home
                    : SceneIds.Neighborhood;
                await Router.LoadSceneAsync(targetScene, snap.State.Presentation.SpawnId, _lifetimeCts.Token);
                return true;
            }
            catch (Exception ex)
            {
                RaiseError("Lỗi tải bản lưu: " + ex.Message);
                return false;
            }
            finally
            {
                SetBusy(false);
            }
        }

        public async Task<CommandResult> CreateLifeAndStartAsync(
            string saveId,
            string playerName,
            string pronoun,
            string background,
            string seedText,
            int baseIndex,
            int hairIndex,
            int outfitIndex)
        {
            GameCommand cmd = new GameCommand
            {
                CommandId = "create-" + Guid.NewGuid().ToString("N"),
                SaveId = saveId,
                ExpectedRevision = 0,
                Type = CommandTypes.CreateLife,
                Payload = new Dictionary<string, string>
                {
                    { "playerName", playerName },
                    { "pronoun", pronoun },
                    { "background", background },
                    { "seed", seedText ?? string.Empty },
                    { "baseIndex", baseIndex.ToString() },
                    { "hairIndex", hairIndex.ToString() },
                    { "outfitIndex", outfitIndex.ToString() }
                }
            };

            CommandResult res = await DispatchCommandAsync(cmd);
            if (res.Success)
            {
                await Router.LoadSceneAsync(SceneIds.Neighborhood, "home_door", _lifetimeCts.Token);
            }
            return res;
        }

        public Task<CommandResult> PerformActivityAsync(string activityId)
        {
            if (CurrentSnapshot == null || CurrentSnapshot.State == null)
            {
                return Task.FromResult(CommandResult.Fail(string.Empty, ErrorCodes.NotFound, "Chưa tải cuộc đời.", false, 0));
            }
            GameCommand cmd = new GameCommand
            {
                CommandId = "act-" + Guid.NewGuid().ToString("N"),
                SaveId = CurrentSnapshot.State.SaveId,
                ExpectedRevision = CurrentSnapshot.State.Revision,
                Type = CommandTypes.PerformActivity,
                Payload = new Dictionary<string, string> { { "activityId", activityId } }
            };
            return DispatchCommandAsync(cmd);
        }

        public Task<CommandResult> AdvanceQuarterAsync()
        {
            if (CurrentSnapshot == null || CurrentSnapshot.State == null)
            {
                return Task.FromResult(CommandResult.Fail(string.Empty, ErrorCodes.NotFound, "Chưa tải cuộc đời.", false, 0));
            }
            GameCommand cmd = new GameCommand
            {
                CommandId = "adv-" + Guid.NewGuid().ToString("N"),
                SaveId = CurrentSnapshot.State.SaveId,
                ExpectedRevision = CurrentSnapshot.State.Revision,
                Type = CommandTypes.AdvanceQuarter
            };
            return DispatchCommandAsync(cmd);
        }

        public Task<CommandResult> ResolveEventAsync(string occurrenceId, string choiceId)
        {
            if (CurrentSnapshot == null || CurrentSnapshot.State == null)
            {
                return Task.FromResult(CommandResult.Fail(string.Empty, ErrorCodes.NotFound, "Chưa tải cuộc đời.", false, 0));
            }
            GameCommand cmd = new GameCommand
            {
                CommandId = "evt-" + Guid.NewGuid().ToString("N"),
                SaveId = CurrentSnapshot.State.SaveId,
                ExpectedRevision = CurrentSnapshot.State.Revision,
                Type = CommandTypes.ResolveEvent,
                Payload = new Dictionary<string, string>
                {
                    { "occurrenceId", occurrenceId },
                    { "choiceId", choiceId }
                }
            };
            return DispatchCommandAsync(cmd);
        }

        public Task<CommandResult> SetGoalAsync(string goalText)
        {
            if (CurrentSnapshot == null || CurrentSnapshot.State == null)
            {
                return Task.FromResult(CommandResult.Fail(string.Empty, ErrorCodes.NotFound, "Chưa tải cuộc đời.", false, 0));
            }
            GameCommand cmd = new GameCommand
            {
                CommandId = "goal-" + Guid.NewGuid().ToString("N"),
                SaveId = CurrentSnapshot.State.SaveId,
                ExpectedRevision = CurrentSnapshot.State.Revision,
                Type = CommandTypes.SetGoal,
                Payload = new Dictionary<string, string> { { "goal", goalText } }
            };
            return DispatchCommandAsync(cmd);
        }

        public Task<CommandResult> ChooseEducationAsync(string educationId)
        {
            if (CurrentSnapshot == null || CurrentSnapshot.State == null)
            {
                return Task.FromResult(CommandResult.Fail(string.Empty, ErrorCodes.NotFound, "Chưa tải cuộc đời.", false, 0));
            }
            GameCommand cmd = new GameCommand
            {
                CommandId = "edu-" + Guid.NewGuid().ToString("N"),
                SaveId = CurrentSnapshot.State.SaveId,
                ExpectedRevision = CurrentSnapshot.State.Revision,
                Type = CommandTypes.ChooseEducation,
                Payload = new Dictionary<string, string> { { "educationId", educationId } }
            };
            return DispatchCommandAsync(cmd);
        }

        public Task<CommandResult> ApplyForJobAsync(string careerId)
        {
            if (CurrentSnapshot == null || CurrentSnapshot.State == null)
            {
                return Task.FromResult(CommandResult.Fail(string.Empty, ErrorCodes.NotFound, "Chưa tải cuộc đời.", false, 0));
            }
            GameCommand cmd = new GameCommand
            {
                CommandId = "job-" + Guid.NewGuid().ToString("N"),
                SaveId = CurrentSnapshot.State.SaveId,
                ExpectedRevision = CurrentSnapshot.State.Revision,
                Type = CommandTypes.ApplyForJob,
                Payload = new Dictionary<string, string> { { "careerId", careerId } }
            };
            return DispatchCommandAsync(cmd);
        }

        public Task<CommandResult> PurchaseItemAsync(string itemId)
        {
            if (CurrentSnapshot == null || CurrentSnapshot.State == null)
            {
                return Task.FromResult(CommandResult.Fail(string.Empty, ErrorCodes.NotFound, "Chưa tải cuộc đời.", false, 0));
            }
            GameCommand cmd = new GameCommand
            {
                CommandId = "buy-" + Guid.NewGuid().ToString("N"),
                SaveId = CurrentSnapshot.State.SaveId,
                ExpectedRevision = CurrentSnapshot.State.Revision,
                Type = CommandTypes.PurchaseItem,
                Payload = new Dictionary<string, string> { { "itemId", itemId } }
            };
            return DispatchCommandAsync(cmd);
        }

        public Task<CommandResult> StartProjectAsync(string projectId)
        {
            if (CurrentSnapshot == null || CurrentSnapshot.State == null)
            {
                return Task.FromResult(CommandResult.Fail(string.Empty, ErrorCodes.NotFound, "Chưa tải cuộc đời.", false, 0));
            }
            GameCommand cmd = new GameCommand
            {
                CommandId = "prjs-" + Guid.NewGuid().ToString("N"),
                SaveId = CurrentSnapshot.State.SaveId,
                ExpectedRevision = CurrentSnapshot.State.Revision,
                Type = CommandTypes.StartProject,
                Payload = new Dictionary<string, string> { { "projectId", projectId } }
            };
            return DispatchCommandAsync(cmd);
        }

        public Task<CommandResult> WorkOnProjectAsync(string projectId)
        {
            if (CurrentSnapshot == null || CurrentSnapshot.State == null)
            {
                return Task.FromResult(CommandResult.Fail(string.Empty, ErrorCodes.NotFound, "Chưa tải cuộc đời.", false, 0));
            }
            GameCommand cmd = new GameCommand
            {
                CommandId = "prjw-" + Guid.NewGuid().ToString("N"),
                SaveId = CurrentSnapshot.State.SaveId,
                ExpectedRevision = CurrentSnapshot.State.Revision,
                Type = CommandTypes.WorkOnProject,
                Payload = new Dictionary<string, string> { { "projectId", projectId } }
            };
            return DispatchCommandAsync(cmd);
        }

        public async Task<CommandResult> CreateBranchAsync(string branchLabel)
        {
            if (CurrentSnapshot == null || CurrentSnapshot.State == null)
            {
                return CommandResult.Fail(string.Empty, ErrorCodes.NotFound, "Chưa tải cuộc đời.", false, 0);
            }
            string branchId = CurrentSnapshot.State.SaveId + "-b" + DateTime.UtcNow.ToString("HHmmss");
            GameCommand cmd = new GameCommand
            {
                CommandId = "br-" + Guid.NewGuid().ToString("N"),
                SaveId = CurrentSnapshot.State.SaveId,
                ExpectedRevision = CurrentSnapshot.State.Revision,
                Type = CommandTypes.CreateBranch,
                Payload = new Dictionary<string, string>
                {
                    { "branchSaveId", branchId },
                    { "branchLabel", branchLabel ?? string.Empty }
                }
            };
            CommandResult res = await DispatchCommandAsync(cmd);
            if (res.Success && Audio != null) Audio.PlayMilestoneFanfare();
            return res;
        }

        public async Task<string> ExportActiveSaveBackupAsync()
        {
            if (SaveStore == null || CurrentSnapshot == null || CurrentSnapshot.State == null) return null;
            string backupDir = Path.Combine(UnityEngine.Application.persistentDataPath, "life_backups");
            string filePath = await SaveBackupService.ExportSaveAsync(SaveStore, CurrentSnapshot.State.SaveId, backupDir, _lifetimeCts.Token);
            if (ToastMessage != null) ToastMessage.Invoke("Đã sao lưu thành công: " + Path.GetFileName(filePath));
            return filePath;
        }

        public async Task<SaveSlotSummary> ImportLatestBackupAsync()
        {
            if (SaveStore == null) return null;
            string backupDir = Path.Combine(UnityEngine.Application.persistentDataPath, "life_backups");
            if (!Directory.Exists(backupDir)) return null;
            string[] files = Directory.GetFiles(backupDir, "*.lifebackup.json");
            if (files == null || files.Length == 0) return null;
            Array.Sort(files, StringComparer.Ordinal);
            string latest = files[files.Length - 1];
            return await SaveBackupService.ImportBackupAsNewSlotAsync(SaveStore, latest, null, _lifetimeCts.Token);
        }

        /// <summary>
        /// Advances up to maxQuarters (max 4 = 1 year) using the normal AdvanceQuarter command,
        /// stopping immediately if a pending event choice, life summary, or error occurs (GDD Section 2.1 & 15).
        /// </summary>
        public async Task<int> FastForwardQuartersAsync(int maxQuarters)
        {
            int count = Mathf.Clamp(maxQuarters, 1, 4);
            int advanced = 0;
            for (int i = 0; i < count; i++)
            {
                if (CurrentSnapshot == null || CurrentSnapshot.State == null) break;
                if (CurrentSnapshot.State.IsLifeCompleted) break;
                if (CurrentSnapshot.State.GetPendingOccurrence() != null) break;

                CommandResult res = await AdvanceQuarterAsync();
                if (!res.Success) break;
                advanced++;

                if (CurrentSnapshot.State.IsLifeCompleted || CurrentSnapshot.State.GetPendingOccurrence() != null)
                {
                    break;
                }
            }
            return advanced;
        }

        public async Task SavePresentationAsync(string locationId, string spawnId, int gridX, int gridY)
        {
            if (!IsInitialized || Gateway == null || CurrentSnapshot == null || CurrentSnapshot.State == null) return;
            PresentationState pres = new PresentationState
            {
                LocationId = locationId,
                SpawnId = spawnId,
                GridX = gridX,
                GridY = gridY,
                Version = 1
            };
            CurrentSnapshot.State.Presentation = pres;
            await Gateway.SavePresentationAsync(pres, _lifetimeCts.Token);
        }

        public async Task<CommandResult> DispatchCommandAsync(GameCommand cmd)
        {
            if (!IsInitialized || Gateway == null)
            {
                return CommandResult.Fail(cmd.CommandId, ErrorCodes.NotFound, "Hệ thống chưa sẵn sàng.", false, 0);
            }
            if (IsCommandBusy)
            {
                return CommandResult.Fail(cmd.CommandId, ErrorCodes.InvalidCommand, "Đang xử lý thao tác trước đó.", true, CurrentSnapshot != null ? CurrentSnapshot.State.Revision : 0);
            }

            SetBusy(true);
            try
            {
                CommandResult res = await Gateway.ExecuteAsync(cmd, _lifetimeCts.Token);
                if (res.Success && res.Snapshot != null)
                {
                    PublishSnapshot(res.Snapshot);
                    if (Audio != null) Audio.PlayClickChime();
                    if (res.EffectSummaries != null && res.EffectSummaries.Count > 0 && ToastMessage != null)
                    {
                        ToastMessage.Invoke(string.Join(" • ", res.EffectSummaries.ToArray()));
                    }
                }
                else if (res.Error != null)
                {
                    // Refresh authoritative snapshot after error (GDD Section 9)
                    GameSnapshot fresh = await Gateway.GetSnapshotAsync(_lifetimeCts.Token);
                    if (fresh != null) PublishSnapshot(fresh);
                    RaiseError(res.Error.Message);
                }
                return res;
            }
            catch (Exception ex)
            {
                RaiseError("Lỗi thực thi lệnh: " + ex.Message);
                return CommandResult.Fail(cmd.CommandId, ErrorCodes.InvariantViolation, ex.Message, false, 0);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void PublishSnapshot(GameSnapshot snap)
        {
            CurrentSnapshot = snap;
            if (SnapshotChanged != null) SnapshotChanged.Invoke(snap);
        }

        private void SetBusy(bool busy)
        {
            IsCommandBusy = busy;
            if (CommandBusyChanged != null) CommandBusyChanged.Invoke(busy);
        }

        private void RaiseError(string message)
        {
            if (ErrorOccurred != null) ErrorOccurred.Invoke(message);
        }
    }
}
