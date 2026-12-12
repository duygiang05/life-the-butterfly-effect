using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Life.Infrastructure.Json;
using UnityEngine;
using UnityEngine.Networking;

namespace Life.UnityClient.Core
{
    public sealed class AppReleaseInfo
    {
        public string TagName;
        public string VersionString;
        public string Title;
        public string ReleaseNotes;
        public string ReleasePageUrl;
        public string ApkDownloadUrl;
        public string ApkFileName;
        public long ApkSizeBytes;
        public string Sha256AssetUrl;
        public bool IsNewerThanCurrent;
    }

    public sealed class UpdateInstallOutcome
    {
        public bool StartedInstaller;
        public bool NeedsUnknownSourcesPermission;
        public string Message;
        public string LocalApkPath;
    }

    /// <summary>
    /// Optional, offline-safe In-App OTA Update Service backed by GitHub Releases.
    /// - Checks https://api.github.com/repos/duygiang05/life-the-butterfly-effect/releases/latest
    /// - Silently skips when offline (never blocks Solo Offline gameplay!)
    /// - Downloads the new APK with progress, verifies SHA-256 (when provided),
    ///   and triggers Android's native PackageInstaller directly without needing a USB cable.
    /// </summary>
    public sealed class AppUpdateService
    {
        public const string RepoOwner = "duygiang05";
        public const string RepoName = "life-the-butterfly-effect";
        public const string LatestReleaseApiUrl = "https://api.github.com/repos/" + RepoOwner + "/" + RepoName + "/releases/latest";
        public const string ReleasesPageUrl = "https://github.com/" + RepoOwner + "/" + RepoName + "/releases";

        public AppReleaseInfo AvailableUpdate { get; private set; }
        public bool HasCheckedOnce { get; private set; }
        public bool IsChecking { get; private set; }
        public bool IsDownloading { get; private set; }
        public string LastDownloadedApkPath { get; private set; }
        public string LastStatusMessage { get; private set; }

        public event Action<AppReleaseInfo> UpdateAvailable;
        public event Action<float, string> DownloadProgressChanged;

        public async Task<AppReleaseInfo> CheckForUpdatesAsync(bool manualTrigger, CancellationToken ct)
        {
            if (IsChecking) return AvailableUpdate;

            // Offline-first guard: never delay or alert when offline during automatic startup check
            if (UnityEngine.Application.internetReachability == NetworkReachability.NotReachable)
            {
                LastStatusMessage = "Không có kết nối mạng (chế độ Offline).";
                HasCheckedOnce = true;
                return null;
            }

            IsChecking = true;
            try
            {
                using (UnityWebRequest req = UnityWebRequest.Get(LatestReleaseApiUrl))
                {
                    req.timeout = 8;
                    req.SetRequestHeader("Accept", "application/vnd.github+json");
                    req.SetRequestHeader("User-Agent", "LIFE-ButterflyEffect-Android/" + UnityEngine.Application.version);

                    UnityWebRequestAsyncOperation op = req.SendWebRequest();
                    while (!op.isDone)
                    {
                        ct.ThrowIfCancellationRequested();
                        await Task.Yield();
                    }

                    HasCheckedOnce = true;
                    if (req.result != UnityWebRequest.Result.Success)
                    {
                        LastStatusMessage = manualTrigger
                            ? ("Chưa thể kiểm tra cập nhật (" + req.responseCode + ").")
                            : string.Empty;
                        return null;
                    }

                    AppReleaseInfo info = ParseGitHubReleaseJson(req.downloadHandler.text, UnityEngine.Application.version);
                    if (info == null)
                    {
                        LastStatusMessage = "Chưa có bản phát hành nào trên GitHub.";
                        return null;
                    }

                    if (info.IsNewerThanCurrent)
                    {
                        AvailableUpdate = info;
                        LastStatusMessage = "Có phiên bản mới " + info.VersionString + "!";
                        if (UpdateAvailable != null) UpdateAvailable.Invoke(info);
                        return info;
                    }

                    AvailableUpdate = null;
                    LastStatusMessage = "Bạn đang dùng phiên bản mới nhất (" + UnityEngine.Application.version + ").";
                    return null;
                }
            }
            catch (OperationCanceledException)
            {
                return null;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[LIFE.Updater] Update check skipped: " + ex.Message);
                LastStatusMessage = manualTrigger ? ("Lỗi kiểm tra cập nhật: " + ex.Message) : string.Empty;
                return null;
            }
            finally
            {
                IsChecking = false;
            }
        }

        public async Task<UpdateInstallOutcome> DownloadAndInstallUpdateAsync(AppReleaseInfo info, CancellationToken ct)
        {
            if (info == null)
            {
                return new UpdateInstallOutcome { StartedInstaller = false, Message = "Không có thông tin bản cập nhật." };
            }

            if (string.IsNullOrEmpty(info.ApkDownloadUrl))
            {
                string page = string.IsNullOrEmpty(info.ReleasePageUrl) ? ReleasesPageUrl : info.ReleasePageUrl;
                UnityEngine.Application.OpenURL(page);
                return new UpdateInstallOutcome { StartedInstaller = true, Message = "Đang mở trang tải bản cập nhật trên trình duyệt..." };
            }

            if (IsDownloading)
            {
                return new UpdateInstallOutcome { StartedInstaller = false, Message = "Đang tải bản cập nhật..." };
            }

            IsDownloading = true;
            try
            {
                string updateDir = Path.Combine(UnityEngine.Application.persistentDataPath, "life_updates");
                if (!Directory.Exists(updateDir)) Directory.CreateDirectory(updateDir);

                string safeVer = SanitizeFileName(info.VersionString);
                string apkPath = Path.Combine(updateDir, "LIFE-" + safeVer + ".apk");

                // Reuse already downloaded APK if size matches (e.g. user returns after granting Install permission)
                bool needDownload = true;
                if (File.Exists(apkPath))
                {
                    FileInfo fi = new FileInfo(apkPath);
                    if (fi.Length > 1024 * 1024 && (info.ApkSizeBytes <= 0 || fi.Length == info.ApkSizeBytes))
                    {
                        needDownload = false;
                    }
                }

                if (needDownload)
                {
                    NotifyProgress(0.02f, "Đang tải phiên bản " + info.VersionString + "...");
                    using (UnityWebRequest req = UnityWebRequest.Get(info.ApkDownloadUrl))
                    {
                        req.downloadHandler = new DownloadHandlerFile(apkPath) { removeFileOnAbort = true };
                        req.SetRequestHeader("User-Agent", "LIFE-ButterflyEffect-Android/" + UnityEngine.Application.version);
                        req.timeout = 300;

                        UnityWebRequestAsyncOperation op = req.SendWebRequest();
                        while (!op.isDone)
                        {
                            ct.ThrowIfCancellationRequested();
                            float pct = Mathf.Clamp01(req.downloadProgress);
                            long mbDone = (long)(req.downloadedBytes / (1024UL * 1024UL));
                            long mbTotal = info.ApkSizeBytes > 0 ? (info.ApkSizeBytes / (1024L * 1024L)) : 0L;
                            string sizeTxt = mbTotal > 0 ? (" (" + mbDone + "/" + mbTotal + " MB)") : (" (" + mbDone + " MB)");
                            NotifyProgress(pct, "Đang tải bản " + info.VersionString + ": " + Mathf.RoundToInt(pct * 100f) + "%" + sizeTxt);
                            await Task.Yield();
                        }

                        if (req.result != UnityWebRequest.Result.Success)
                        {
                            return new UpdateInstallOutcome
                            {
                                StartedInstaller = false,
                                Message = "Tải bản cập nhật thất bại (" + req.error + "). Bạn có thể thử lại hoặc mở trình duyệt."
                            };
                        }
                    }
                }

                // Verify SHA-256 checksum if a .sha256 file was published alongside the APK
                if (!string.IsNullOrEmpty(info.Sha256AssetUrl))
                {
                    NotifyProgress(0.96f, "Đang kiểm tra mã toàn vẹn SHA-256...");
                    string expectedHash = await DownloadTextBestEffortAsync(info.Sha256AssetUrl, ct);
                    if (!string.IsNullOrEmpty(expectedHash))
                    {
                        string expectedHex = ExtractFirstHex64(expectedHash);
                        if (!string.IsNullOrEmpty(expectedHex))
                        {
                            string actualHex = ComputeFileSha256(apkPath);
                            if (!string.Equals(expectedHex, actualHex, StringComparison.OrdinalIgnoreCase))
                            {
                                try { File.Delete(apkPath); } catch { }
                                return new UpdateInstallOutcome
                                {
                                    StartedInstaller = false,
                                    Message = "Tệp APK tải về không khớp mã SHA-256 (có thể lỗi mạng). Vui lòng bấm tải lại."
                                };
                            }
                        }
                    }
                }

                LastDownloadedApkPath = apkPath;
                NotifyProgress(1.0f, "Đã tải xong! Đang mở trình cài đặt Android...");
                return TriggerAndroidInstall(apkPath, info.ApkDownloadUrl);
            }
            catch (OperationCanceledException)
            {
                return new UpdateInstallOutcome { StartedInstaller = false, Message = "Đã hủy tải bản cập nhật." };
            }
            catch (Exception ex)
            {
                Debug.LogError("[LIFE.Updater] Download/install failed: " + ex);
                return new UpdateInstallOutcome { StartedInstaller = false, Message = "Lỗi cập nhật: " + ex.Message };
            }
            finally
            {
                IsDownloading = false;
            }
        }

        public UpdateInstallOutcome TriggerAndroidInstall(string apkPath, string fallbackUrl)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (AndroidJavaClass installer = new AndroidJavaClass("com.lifestudio.updater.LifeApkInstaller"))
                {
                    string status = installer.CallStatic<string>("installApk", activity, apkPath);
                    if (string.Equals(status, "OK", StringComparison.Ordinal))
                    {
                        return new UpdateInstallOutcome
                        {
                            StartedInstaller = true,
                            LocalApkPath = apkPath,
                            Message = "Đã mở hộp thoại cập nhật Android! Hãy chọn 'Cập nhật' để hoàn tất (bản lưu của bạn vẫn được giữ nguyên)."
                        };
                    }
                    if (string.Equals(status, "PERMISSION_REQUIRED", StringComparison.Ordinal))
                    {
                        return new UpdateInstallOutcome
                        {
                            StartedInstaller = false,
                            NeedsUnknownSourcesPermission = true,
                            LocalApkPath = apkPath,
                            Message = "Vui lòng bật 'Cho phép từ nguồn này' trong phần Cài đặt vừa mở, sau đó quay lại game bấm 'Cập nhật ngay' (không cần tải lại file)."
                        };
                    }
                    Debug.LogWarning("[LIFE.Updater] Native installer returned: " + status);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[LIFE.Updater] Native installer bridge failed, falling back to browser: " + ex.Message);
            }
#endif
            if (!string.IsNullOrEmpty(fallbackUrl))
            {
                UnityEngine.Application.OpenURL(fallbackUrl);
            }
            return new UpdateInstallOutcome
            {
                StartedInstaller = true,
                LocalApkPath = apkPath,
                Message = "Đang mở liên kết tải APK trên trình duyệt..."
            };
        }

        public static AppReleaseInfo ParseGitHubReleaseJson(string json, string currentVersion)
        {
            Dictionary<string, object> root = SimpleJson.AsDict(SimpleJson.Parse(json));
            if (root == null) return null;

            string tag = SimpleJson.GetString(root, "tag_name", string.Empty);
            if (string.IsNullOrEmpty(tag)) return null;

            string cleanVer = ExtractNumericVersion(tag);
            AppReleaseInfo info = new AppReleaseInfo
            {
                TagName = tag,
                VersionString = cleanVer,
                Title = SimpleJson.GetString(root, "name", "Phiên bản " + tag),
                ReleaseNotes = SimpleJson.GetString(root, "body", "Cập nhật cải tiến đồ họa, trải nghiệm và sửa lỗi."),
                ReleasePageUrl = SimpleJson.GetString(root, "html_url", ReleasesPageUrl),
                IsNewerThanCurrent = CompareSemVer(cleanVer, ExtractNumericVersion(currentVersion)) > 0
            };

            object assetsObj;
            if (root.TryGetValue("assets", out assetsObj))
            {
                List<object> assets = SimpleJson.AsList(assetsObj);
                if (assets != null)
                {
                    for (int i = 0; i < assets.Count; i++)
                    {
                        Dictionary<string, object> a = SimpleJson.AsDict(assets[i]);
                        if (a == null) continue;
                        string name = SimpleJson.GetString(a, "name", string.Empty);
                        string dlUrl = SimpleJson.GetString(a, "browser_download_url", string.Empty);
                        long size = SimpleJson.GetLong(a, "size", 0L);

                        if (name.EndsWith(".apk", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(info.ApkDownloadUrl))
                        {
                            info.ApkDownloadUrl = dlUrl;
                            info.ApkFileName = name;
                            info.ApkSizeBytes = size;
                        }
                        else if (name.EndsWith(".apk.sha256", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(info.Sha256AssetUrl))
                        {
                            info.Sha256AssetUrl = dlUrl;
                        }
                    }
                }
            }

            return info;
        }

        public static string ExtractNumericVersion(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "0.0.0";
            string s = raw.Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase)) s = s.Substring(1);
            int dash = s.IndexOf('-');
            if (dash > 0) s = s.Substring(0, dash);
            return s;
        }

        public static int CompareSemVer(string a, string b)
        {
            int[] pa = ParseVersionParts(a);
            int[] pb = ParseVersionParts(b);
            for (int i = 0; i < 3; i++)
            {
                if (pa[i] != pb[i]) return pa[i].CompareTo(pb[i]);
            }
            return 0;
        }

        private static int[] ParseVersionParts(string v)
        {
            int[] parts = new int[3];
            if (string.IsNullOrEmpty(v)) return parts;
            string[] split = v.Split('.');
            for (int i = 0; i < 3 && i < split.Length; i++)
            {
                int val;
                if (int.TryParse(split[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out val))
                {
                    parts[i] = val;
                }
            }
            return parts;
        }

        private async Task<string> DownloadTextBestEffortAsync(string url, CancellationToken ct)
        {
            try
            {
                using (UnityWebRequest req = UnityWebRequest.Get(url))
                {
                    req.timeout = 10;
                    UnityWebRequestAsyncOperation op = req.SendWebRequest();
                    while (!op.isDone)
                    {
                        ct.ThrowIfCancellationRequested();
                        await Task.Yield();
                    }
                    return req.result == UnityWebRequest.Result.Success ? req.downloadHandler.text : null;
                }
            }
            catch
            {
                return null;
            }
        }

        private static string ExtractFirstHex64(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string trimmed = text.Trim();
            string[] tokens = trimmed.Split(new char[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < tokens.Length; i++)
            {
                if (tokens[i].Length == 64) return tokens[i];
            }
            return null;
        }

        private static string ComputeFileSha256(string filePath)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream fs = File.OpenRead(filePath))
            {
                byte[] hash = sha.ComputeHash(fs);
                StringBuilder sb = new StringBuilder(64);
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
                return sb.ToString();
            }
        }

        private static string SanitizeFileName(string s)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if ((c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '.' || c == '-' || c == '_')
                {
                    sb.Append(c);
                }
            }
            return sb.Length > 0 ? sb.ToString() : "latest";
        }

        private void NotifyProgress(float progress, string status)
        {
            if (DownloadProgressChanged != null) DownloadProgressChanged.Invoke(progress, status);
        }
    }
}
