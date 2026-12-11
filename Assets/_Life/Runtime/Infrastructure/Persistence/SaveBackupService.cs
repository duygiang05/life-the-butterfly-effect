using System;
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
    /// Offline Save Export / Import backup utility with SHA-256 verification, schema migration check,
    /// size cap, and safe import into a new save slot (never overwrites existing saves by default — GDD M6).
    /// </summary>
    public static class SaveBackupService
    {
        public const int MaxBackupBytes = 5 * 1024 * 1024; // 5 MB safety limit

        public static async Task<string> ExportSaveAsync(ISaveStore saveStore, string saveId, string exportDir, CancellationToken ct)
        {
            if (saveStore == null) throw new ArgumentNullException("saveStore");
            if (string.IsNullOrEmpty(saveId)) throw new ArgumentException("saveId is required.");
            if (string.IsNullOrEmpty(exportDir)) throw new ArgumentException("exportDir is required.");

            SaveEnvelope env = await saveStore.LoadAsync(saveId, ct);
            if (env == null || env.State == null)
            {
                throw new InvalidOperationException("Không tìm thấy save để sao lưu: " + saveId);
            }

            if (!Directory.Exists(exportDir))
            {
                Directory.CreateDirectory(exportDir);
            }

            string stamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            string safeId = Sanitize(saveId);
            string filePath = Path.Combine(exportDir, safeId + "_backup_" + stamp + ".lifebackup.json");
            string json = GameStateSerializer.SerializeEnvelope(env);
            File.WriteAllText(filePath, json, Encoding.UTF8);
            return filePath;
        }

        public static async Task<SaveSlotSummary> ImportBackupAsNewSlotAsync(
            ISaveStore saveStore,
            string backupFilePath,
            string newSaveId,
            CancellationToken ct)
        {
            if (saveStore == null) throw new ArgumentNullException("saveStore");
            if (string.IsNullOrEmpty(backupFilePath) || !File.Exists(backupFilePath))
            {
                throw new FileNotFoundException("Không tìm thấy tệp sao lưu.", backupFilePath);
            }

            FileInfo info = new FileInfo(backupFilePath);
            if (info.Length <= 0 || info.Length > MaxBackupBytes)
            {
                throw new InvalidOperationException("Kích thước tệp sao lưu không hợp lệ.");
            }

            string json = File.ReadAllText(backupFilePath, Encoding.UTF8);
            SaveEnvelope env = GameStateSerializer.DeserializeEnvelope(json); // verifies SHA-256 + migrates schema
            if (env == null || env.State == null || env.State.Player == null)
            {
                throw new FormatException("Nội dung tệp sao lưu không hợp lệ.");
            }

            if (env.State.SchemaVersion > GameState.CurrentSchemaVersion)
            {
                throw new InvalidOperationException("Tệp sao lưu thuộc phiên bản mới hơn ứng dụng hiện tại.");
            }

            string targetId = string.IsNullOrEmpty(newSaveId)
                ? ("import-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss"))
                : Sanitize(newSaveId);

            SaveEnvelope imported = env.Clone();
            imported.State.ParentSaveId = imported.State.SaveId;
            imported.State.SaveId = targetId;
            imported.State.DisplayName = imported.State.Player.Name + " (Khôi phục)";
            imported.State.SchemaVersion = GameState.CurrentSchemaVersion;
            imported.State.UpdatedAtUtc = DateTime.UtcNow.ToString("o");

            await saveStore.CommitAsync(imported, 0L, ct);

            return new SaveSlotSummary
            {
                SaveId = imported.State.SaveId,
                DisplayName = imported.State.DisplayName,
                PlayerName = imported.State.Player.Name,
                AgeYears = imported.State.Player.AgeYears,
                CalendarYear = imported.State.World.CalendarYear,
                QuarterOfYear = imported.State.World.QuarterOfYear,
                CashVnd = imported.State.Player.CashVnd,
                Revision = imported.State.Revision,
                UpdatedAtUtc = imported.State.UpdatedAtUtc,
                IsCorrupted = false
            };
        }

        private static string Sanitize(string s)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_')
                {
                    sb.Append(c);
                }
            }
            return sb.Length > 0 ? sb.ToString() : "save";
        }
    }
}
