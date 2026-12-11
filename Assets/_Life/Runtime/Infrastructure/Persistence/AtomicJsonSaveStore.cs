using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Life.Application;
using Life.Domain.Commands;
using Life.Domain.Model;

namespace Life.Infrastructure.Persistence
{
    /// <summary>
    /// Atomic JSON file save store with temp-file flush, .bak known-good backup,
    /// SHA-256 checksum validation, optimistic revision check, and path-traversal protection.
    /// (Per ADR-002 / GDD Section 14.1, used until native SQLite is smoke-tested on Android IL2CPP ARM64.)
    /// </summary>
    public sealed class AtomicJsonSaveStore : ISaveStore
    {
        private readonly string _rootDir;

        public AtomicJsonSaveStore(string rootDir)
        {
            if (string.IsNullOrEmpty(rootDir)) throw new ArgumentNullException("rootDir");
            _rootDir = rootDir;
            if (!Directory.Exists(_rootDir))
            {
                Directory.CreateDirectory(_rootDir);
            }
        }

        public Task<List<SaveSlotSummary>> ListSlotsAsync(CancellationToken ct)
        {
            List<SaveSlotSummary> result = new List<SaveSlotSummary>();
            if (!Directory.Exists(_rootDir)) return Task.FromResult(result);

            string[] files = Directory.GetFiles(_rootDir, "*.life.json");
            Array.Sort(files, StringComparer.Ordinal);
            for (int i = 0; i < files.Length; i++)
            {
                string fileName = Path.GetFileName(files[i]);
                string saveId = fileName.Substring(0, fileName.Length - ".life.json".Length);
                try
                {
                    SaveEnvelope env = LoadInternal(saveId);
                    if (env != null && env.State != null)
                    {
                        result.Add(new SaveSlotSummary
                        {
                            SaveId = env.State.SaveId,
                            DisplayName = env.State.DisplayName,
                            PlayerName = env.State.Player.Name,
                            AgeYears = env.State.Player.AgeYears,
                            CalendarYear = env.State.World.CalendarYear,
                            QuarterOfYear = env.State.World.QuarterOfYear,
                            CashVnd = env.State.Player.CashVnd,
                            Revision = env.State.Revision,
                            UpdatedAtUtc = env.State.UpdatedAtUtc,
                            IsCorrupted = false
                        });
                    }
                }
                catch (Exception ex)
                {
                    result.Add(new SaveSlotSummary
                    {
                        SaveId = saveId,
                        DisplayName = saveId + " (Cần khôi phục)",
                        IsCorrupted = true,
                        ErrorMessage = ex.Message
                    });
                }
            }
            return Task.FromResult(result);
        }

        public Task<SaveEnvelope> LoadAsync(string saveId, CancellationToken ct)
        {
            SaveEnvelope env = LoadInternal(saveId);
            return Task.FromResult(env);
        }

        public Task CommitAsync(SaveEnvelope next, long expectedRevision, CancellationToken ct)
        {
            if (next == null || next.State == null || string.IsNullOrEmpty(next.State.SaveId))
            {
                throw new ArgumentException("SaveEnvelope and SaveId are required.");
            }

            string path = GetMainPath(next.State.SaveId);
            string bakPath = GetBackupPath(next.State.SaveId);
            string tmpPath = path + ".tmp";

            // Optimistic revision check against disk
            if (File.Exists(path))
            {
                if (expectedRevision > 0)
                {
                    SaveEnvelope existing = LoadInternal(next.State.SaveId);
                    if (existing != null && existing.State != null && existing.State.Revision != expectedRevision)
                    {
                        throw new InvalidOperationException("Optimistic concurrency failure on disk: expected revision " +
                            expectedRevision + " but found " + existing.State.Revision);
                    }
                }
            }

            string json = GameStateSerializer.SerializeEnvelope(next);
            byte[] bytes = Encoding.UTF8.GetBytes(json);

            // Write and flush temp file completely before replacing live file
            using (FileStream fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
            {
                fs.Write(bytes, 0, bytes.Length);
                fs.Flush(true);
            }

            if (File.Exists(path))
            {
                File.Copy(path, bakPath, true);
                File.Delete(path);
            }
            File.Move(tmpPath, path);

            return Task.FromResult(true);
        }

        public Task SavePresentationOnlyAsync(string saveId, PresentationState presentation, CancellationToken ct)
        {
            if (string.IsNullOrEmpty(saveId) || presentation == null) return Task.FromResult(true);
            string pPath = GetPresentationPath(saveId);
            string tmpPath = pPath + ".tmp";
            string json = GameStateSerializer.SerializePresentation(presentation);
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            using (FileStream fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                fs.Write(bytes, 0, bytes.Length);
                fs.Flush(true);
            }
            if (File.Exists(pPath)) File.Delete(pPath);
            File.Move(tmpPath, pPath);
            return Task.FromResult(true);
        }

        public Task<bool> DeleteSlotAsync(string saveId, CancellationToken ct)
        {
            bool deleted = false;
            string[] paths = new string[] { GetMainPath(saveId), GetBackupPath(saveId), GetPresentationPath(saveId) };
            for (int i = 0; i < paths.Length; i++)
            {
                if (File.Exists(paths[i]))
                {
                    File.Delete(paths[i]);
                    deleted = true;
                }
            }
            return Task.FromResult(deleted);
        }

        private SaveEnvelope LoadInternal(string saveId)
        {
            string mainPath = GetMainPath(saveId);
            string bakPath = GetBackupPath(saveId);

            SaveEnvelope env = null;
            Exception primaryError = null;

            if (File.Exists(mainPath))
            {
                try
                {
                    string json = File.ReadAllText(mainPath, Encoding.UTF8);
                    env = GameStateSerializer.DeserializeEnvelope(json);
                }
                catch (Exception ex)
                {
                    primaryError = ex;
                }
            }

            // Automatic known-good backup fallback if primary is corrupted
            if (env == null && File.Exists(bakPath))
            {
                string bakJson = File.ReadAllText(bakPath, Encoding.UTF8);
                env = GameStateSerializer.DeserializeEnvelope(bakJson);
            }
            else if (env == null && primaryError != null)
            {
                throw primaryError;
            }

            if (env != null && env.State != null)
            {
                string presPath = GetPresentationPath(saveId);
                if (File.Exists(presPath))
                {
                    try
                    {
                        string pJson = File.ReadAllText(presPath, Encoding.UTF8);
                        env.State.Presentation = GameStateSerializer.DeserializePresentation(pJson);
                    }
                    catch
                    {
                        // Recover gracefully to safe Home spawn without losing life progress (GDD 8.3)
                        env.State.Presentation = new PresentationState();
                    }
                }
            }

            return env;
        }

        private string SanitizeSaveId(string saveId)
        {
            if (string.IsNullOrEmpty(saveId)) throw new ArgumentException("saveId is empty.");
            for (int i = 0; i < saveId.Length; i++)
            {
                char c = saveId[i];
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') ||
                          (c >= '0' && c <= '9') || c == '-' || c == '_';
                if (!ok)
                {
                    throw new ArgumentException("Invalid characters in saveId (path traversal protection): " + saveId);
                }
            }
            return saveId;
        }

        private string GetMainPath(string saveId) { return Path.Combine(_rootDir, SanitizeSaveId(saveId) + ".life.json"); }
        private string GetBackupPath(string saveId) { return Path.Combine(_rootDir, SanitizeSaveId(saveId) + ".life.bak"); }
        private string GetPresentationPath(string saveId) { return Path.Combine(_rootDir, SanitizeSaveId(saveId) + ".presentation.json"); }
    }
}
