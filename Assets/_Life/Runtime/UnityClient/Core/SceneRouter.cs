using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Life.UnityClient.Core
{
    public static class SceneIds
    {
        public const string Bootstrap = "Bootstrap";
        public const string MainMenu = "MainMenu";
        public const string CharacterCreator = "CharacterCreator";

        // 3 Connected Outdoor City Districts
        public const string Neighborhood = "Neighborhood";
        public const string Campus = "Campus";
        public const string Downtown = "Downtown";

        // 5 Enterable 2.5D Building Interiors
        public const string Home = "Home";
        public const string SchoolInterior = "SchoolInterior";
        public const string LibraryInterior = "LibraryInterior";
        public const string ShopInterior = "ShopInterior";
        public const string WorkplaceInterior = "WorkplaceInterior";

        public static readonly string[] AllScenes = new string[]
        {
            Bootstrap, MainMenu, CharacterCreator,
            Neighborhood, Campus, Downtown,
            Home, SchoolInterior, LibraryInterior, ShopInterior, WorkplaceInterior
        };

        public static string MapIdToSceneId(string mapId)
        {
            if (string.IsNullOrEmpty(mapId)) return Neighborhood;
            switch (mapId)
            {
                case "campus": return Campus;
                case "downtown": return Downtown;
                case "home": return Home;
                case "school_interior": return SchoolInterior;
                case "library_interior": return LibraryInterior;
                case "shop_interior": return ShopInterior;
                case "workplace_interior": return WorkplaceInterior;
                default: return Neighborhood;
            }
        }

        public static string GetMapDisplayNameVi(string mapId)
        {
            switch (mapId)
            {
                case "neighborhood": return "Khu Dân Cư Nắng Mới";
                case "campus": return "Khu Học Xá & Tri Thức";
                case "downtown": return "Trung Tâm Thương Mại";
                case "home": return "Trong Nhà của bạn";
                case "school_interior": return "Lớp học — Trường Khu phố";
                case "library_interior": return "Phòng đọc — Thư viện";
                case "shop_interior": return "Trong Cửa hàng Tiện lợi";
                case "workplace_interior": return "Văn phòng — Trung tâm Việc làm";
                default: return "Thành phố Nắng Mới";
            }
        }
    }

    /// <summary>
    /// Validated async scene router with smooth fade transition and spawn point handoff (GDD Section 11).
    /// </summary>
    public sealed class SceneRouter : MonoBehaviour
    {
        private static readonly HashSet<string> ValidScenes = new HashSet<string>(SceneIds.AllScenes, StringComparer.Ordinal);
        public bool IsTransitioning { get; private set; }
        public string ActiveSceneId { get { return SceneManager.GetActiveScene().name; } }

        public event Action<bool> TransitionStateChanged;

        private Image _fadeOverlay;

        private void EnsureFadeOverlay()
        {
            if (_fadeOverlay != null) return;
            GameObject cgo = new GameObject("SceneFadeCanvas", typeof(Canvas), typeof(CanvasScaler));
            cgo.transform.SetParent(transform, false);
            Canvas c = cgo.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 9999;

            GameObject imgGo = new GameObject("FadeOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imgGo.transform.SetParent(cgo.transform, false);
            RectTransform rt = imgGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            _fadeOverlay = imgGo.GetComponent<Image>();
            _fadeOverlay.color = new Color(0.10f, 0.14f, 0.18f, 0f);
            _fadeOverlay.raycastTarget = false;
        }

        public async Task LoadSceneAsync(string sceneId, string targetSpawnId, CancellationToken ct)
        {
            if (string.IsNullOrEmpty(sceneId) || !ValidScenes.Contains(sceneId))
            {
                throw new ArgumentException("Unregistered scene ID: " + sceneId);
            }
            if (IsTransitioning) return;

            IsTransitioning = true;
            if (TransitionStateChanged != null) TransitionStateChanged.Invoke(true);
            try
            {
                bool reduced = Bootstrapper.Instance != null && Bootstrapper.Instance.Settings != null && Bootstrapper.Instance.Settings.ReducedMotion;
                if (!reduced)
                {
                    EnsureFadeOverlay();
                    await FadeAsync(0f, 1f, 0.14f, ct);
                }

                if (Bootstrapper.Instance != null)
                {
                    Bootstrapper.Instance.PendingSpawnId = targetSpawnId;
                }

                AsyncOperation op = SceneManager.LoadSceneAsync(sceneId, LoadSceneMode.Single);
                if (op == null)
                {
                    throw new InvalidOperationException("Scene not present in Build Settings: " + sceneId);
                }

                while (!op.isDone)
                {
                    ct.ThrowIfCancellationRequested();
                    await Task.Yield();
                }

                if (!reduced && _fadeOverlay != null)
                {
                    await FadeAsync(1f, 0f, 0.16f, ct);
                }
            }
            finally
            {
                if (_fadeOverlay != null)
                {
                    Color c = _fadeOverlay.color;
                    c.a = 0f;
                    _fadeOverlay.color = c;
                    _fadeOverlay.gameObject.SetActive(false);
                }
                IsTransitioning = false;
                if (TransitionStateChanged != null) TransitionStateChanged.Invoke(false);
            }
        }

        private async Task FadeAsync(float fromAlpha, float toAlpha, float duration, CancellationToken ct)
        {
            if (_fadeOverlay == null) return;
            _fadeOverlay.gameObject.SetActive(true);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                ct.ThrowIfCancellationRequested();
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                Color c = _fadeOverlay.color;
                c.a = Mathf.Lerp(fromAlpha, toAlpha, t);
                _fadeOverlay.color = c;
                await Task.Yield();
            }
            Color finalCol = _fadeOverlay.color;
            finalCol.a = toAlpha;
            _fadeOverlay.color = finalCol;
        }
    }
}
