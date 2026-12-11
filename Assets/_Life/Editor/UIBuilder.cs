using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Life.Editor
{
    /// <summary>
    /// Creates reusable UI foundation prefabs (EventSystem with InputSystemUIInputModule) (GDD Section 9 & 16.2).
    /// </summary>
    public static class UIBuilder
    {
        public const string EventSystemPrefabPath = ProjectSetup.PrefabsDir + "/LifeEventSystem.prefab";

        [MenuItem("LIFE/5. Build UI Prefabs")]
        public static void Run()
        {
            ProjectSetup.EnsureFolder(ProjectSetup.PrefabsDir);

            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            PrefabUtility.SaveAsPrefabAsset(es, EventSystemPrefabPath);
            Object.DestroyImmediate(es);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LIFE.Editor] UIBuilder.Run PASSED.");
        }
    }
}
