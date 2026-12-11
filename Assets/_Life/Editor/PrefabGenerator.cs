using Life.UnityClient.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Life.Editor
{
    /// <summary>
    /// Idempotently creates Player, NPC, Tree, and InteractMarker prefabs under Assets/_Life/Generated/Prefabs (GDD Section 16.2).
    /// </summary>
    public static class PrefabGenerator
    {
        public const string PlayerPrefabPath = ProjectSetup.PrefabsDir + "/Player.prefab";
        public const string NpcPrefabPath = ProjectSetup.PrefabsDir + "/NpcBase.prefab";
        public const string TreePrefabPath = ProjectSetup.PrefabsDir + "/TreeProp.prefab";
        public const string MarkerPrefabPath = ProjectSetup.PrefabsDir + "/InteractMarker.prefab";

        [MenuItem("LIFE/4. Generate Prefabs")]
        public static void Run()
        {
            ProjectSetup.EnsureFolder(ProjectSetup.PrefabsDir);

            CreatePlayerPrefab();
            CreateNpcPrefab();
            CreateStaticSpritePrefab(TreePrefabPath, "TreeProp", "Assets/_Life/Art/Prototype/Props/prop_tree.png", new Vector3(0f, 0.05f, 0f));
            CreateStaticSpritePrefab(MarkerPrefabPath, "InteractMarker", "Assets/_Life/Art/Prototype/UI/icon_interact_marker.png", new Vector3(0f, 0.3f, 0f));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LIFE.Editor] PrefabGenerator.Run PASSED.");
        }

        private static void CreatePlayerPrefab()
        {
            GameObject root = new GameObject("Player");
            root.AddComponent<SortingGroup>();
            root.AddComponent<GridMovementController>();

            GameObject spriteGo = new GameObject("Visual");
            spriteGo.transform.SetParent(root.transform, false);
            spriteGo.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            SpriteRenderer sr = spriteGo.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Life/Art/Prototype/Characters/char_player.png");
            sr.sortingOrder = 0;

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            Object.DestroyImmediate(root);
        }

        private static void CreateNpcPrefab()
        {
            GameObject root = new GameObject("NpcBase");
            root.AddComponent<SortingGroup>();
            root.AddComponent<NpcWorldActor>();

            GameObject spriteGo = new GameObject("Visual");
            spriteGo.transform.SetParent(root.transform, false);
            spriteGo.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            SpriteRenderer sr = spriteGo.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Life/Art/Prototype/Characters/char_npc_nam.png");

            PrefabUtility.SaveAsPrefabAsset(root, NpcPrefabPath);
            Object.DestroyImmediate(root);
        }

        private static void CreateStaticSpritePrefab(string prefabPath, string name, string spritePath, Vector3 localOffset)
        {
            GameObject root = new GameObject(name);
            root.AddComponent<SortingGroup>();
            GameObject spriteGo = new GameObject("Visual");
            spriteGo.transform.SetParent(root.transform, false);
            spriteGo.transform.localPosition = localOffset;
            SpriteRenderer sr = spriteGo.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
        }
    }
}
