using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Life.UnityClient.Core
{
    public static class SceneIds
    {
        public const string Bootstrap = "Bootstrap";
        public const string MainMenu = "MainMenu";
        public const string CharacterCreator = "CharacterCreator";
        public const string Neighborhood = "Neighborhood";
        public const string Home = "Home";

        public static readonly string[] AllM1 = new string[]
        {
            Bootstrap, MainMenu, CharacterCreator, Neighborhood, Home
        };
    }

    /// <summary>
    /// Validated async scene router with cancellation safety and spawn point handoff (GDD Section 11).
    /// </summary>
    public sealed class SceneRouter : MonoBehaviour
    {
        private static readonly HashSet<string> ValidScenes = new HashSet<string>(SceneIds.AllM1, StringComparer.Ordinal);
        public bool IsTransitioning { get; private set; }
        public string ActiveSceneId { get { return SceneManager.GetActiveScene().name; } }

        public event Action<bool> TransitionStateChanged;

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
            }
            finally
            {
                IsTransitioning = false;
                if (TransitionStateChanged != null) TransitionStateChanged.Invoke(false);
            }
        }
    }
}
