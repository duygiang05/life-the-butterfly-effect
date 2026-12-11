using System;
using System.Collections.Generic;
using Life.Domain.World;
using Life.UnityClient.Core;
using Life.UnityClient.UI;
using Life.UnityClient.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Life.Editor
{
    /// <summary>
    /// Deterministically generates all 5 M1 scenes (Bootstrap, MainMenu, CharacterCreator, Neighborhood, Home)
    /// and registers them in EditorBuildSettings (GDD Section 8.1 & 16.2).
    /// </summary>
    public static class SceneGenerator
    {
        [MenuItem("LIFE/6. Generate All M1 Scenes")]
        public static void Run()
        {
            ProjectSetup.EnsureFolder(ProjectSetup.ScenesDir);

            List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>();

            buildScenes.Add(new EditorBuildSettingsScene(GenerateBootstrapScene(), true));
            buildScenes.Add(new EditorBuildSettingsScene(GenerateMainMenuScene(), true));
            buildScenes.Add(new EditorBuildSettingsScene(GenerateCharacterCreatorScene(), true));
            buildScenes.Add(new EditorBuildSettingsScene(GenerateWorldScene("Neighborhood", "neighborhood"), true));
            buildScenes.Add(new EditorBuildSettingsScene(GenerateWorldScene("Home", "home"), true));

            EditorBuildSettings.scenes = buildScenes.ToArray();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LIFE.Editor] SceneGenerator.Run PASSED (5 M1 scenes generated & added to BuildSettings).");
        }

        private static string GenerateBootstrapScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateOrthoCamera(new Color(0.969f, 0.949f, 0.910f, 1f), 5f, false);

            GameObject boot = new GameObject("Bootstrapper");
            boot.AddComponent<Bootstrapper>();

            string path = ProjectSetup.ScenesDir + "/Bootstrap.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static string GenerateMainMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateOrthoCamera(new Color(0.969f, 0.949f, 0.910f, 1f), 5f, false);
            InstantiatePrefabRequired(UIBuilder.EventSystemPrefabPath);

            GameObject ctrl = new GameObject("MainMenuController");
            ctrl.AddComponent<MainMenuController>();

            string path = ProjectSetup.ScenesDir + "/MainMenu.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static string GenerateCharacterCreatorScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateOrthoCamera(new Color(0.969f, 0.949f, 0.910f, 1f), 5f, false);
            InstantiatePrefabRequired(UIBuilder.EventSystemPrefabPath);

            GameObject ctrl = new GameObject("CharacterCreatorController");
            ctrl.AddComponent<CharacterCreatorController>();

            string path = ProjectSetup.ScenesDir + "/CharacterCreator.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static string GenerateWorldScene(string sceneName, string mapId)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Color skyBg = mapId == "home"
                ? new Color(0.24f, 0.21f, 0.19f, 1f)
                : new Color(0.84f, 0.91f, 0.86f, 1f);
            GameObject camGo = CreateOrthoCamera(skyBg, 4.8f, true);
            InstantiatePrefabRequired(UIBuilder.EventSystemPrefabPath);

            // WorldMapController
            GameObject mapCtrlGo = new GameObject("WorldMap");
            WorldMapController mapCtrl = mapCtrlGo.AddComponent<WorldMapController>();
            SerializedObject mapSo = new SerializedObject(mapCtrl);
            mapSo.FindProperty("_mapId").stringValue = mapId;
            mapSo.ApplyModifiedPropertiesWithoutUndo();

            // Isometric 2:1 Grid + Tilemap
            GameObject gridGo = new GameObject("IsometricGrid");
            Grid grid = gridGo.AddComponent<Grid>();
            grid.cellLayout = GridLayout.CellLayout.Isometric;
            grid.cellSize = new Vector3(1.0f, 0.5f, 1.0f);

            GameObject groundGo = new GameObject("GroundTilemap");
            groundGo.transform.SetParent(gridGo.transform, false);
            Tilemap groundMap = groundGo.AddComponent<Tilemap>();
            TilemapRenderer groundRenderer = groundGo.AddComponent<TilemapRenderer>();
            groundRenderer.sortOrder = TilemapRenderer.SortOrder.TopRight;
            groundRenderer.sortingOrder = -1000;

            IsometricGridMap logical = mapId == "home"
                ? IsometricGridMap.CreateHomeInterior()
                : IsometricGridMap.CreatePilotNeighborhood();

            Dictionary<TileKind, Tile> tiles = LoadAllTiles();
            GameObject propsParent = new GameObject("WorldProps");
            GameObject treePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabGenerator.TreePrefabPath);

            for (int y = 0; y < logical.Height; y++)
            {
                for (int x = 0; x < logical.Width; x++)
                {
                    TileKind k = logical.GetTile(x, y);
                    Tile t;
                    if (tiles.TryGetValue(k, out t) && t != null)
                    {
                        groundMap.SetTile(new Vector3Int(x, y, 0), t);
                    }
                    if (k == TileKind.TreeObstacle && treePrefab != null && (x > 0 && y > 0 && x < logical.Width - 1 && y < logical.Height - 1))
                    {
                        GameObject tree = (GameObject)PrefabUtility.InstantiatePrefab(treePrefab);
                        tree.transform.SetParent(propsParent.transform, false);
                        Vector3 wp = IsometricCoordinateHelper.GridToWorld(x, y);
                        tree.transform.position = wp;
                        SortingGroup sg = tree.GetComponent<SortingGroup>();
                        if (sg != null) sg.sortingOrder = IsometricCoordinateHelper.ComputeSortingOrder(wp, 450);
                    }
                }
            }

            // Place cozy isometric buildings in Neighborhood
            if (mapId == "neighborhood")
            {
                PlaceBuildingVisual(propsParent.transform, "HomeBuilding", "Assets/_Life/Art/Prototype/Buildings/bldg_home.png", new GridCoord(7, 24));
                PlaceBuildingVisual(propsParent.transform, "SchoolBuilding", "Assets/_Life/Art/Prototype/Buildings/bldg_school.png", new GridCoord(34, 24));
                PlaceBuildingVisual(propsParent.transform, "LibraryBuilding", "Assets/_Life/Art/Prototype/Buildings/bldg_library.png", new GridCoord(26, 34));
                PlaceBuildingVisual(propsParent.transform, "ParkGazebo", "Assets/_Life/Art/Prototype/Buildings/bldg_park_gazebo.png", new GridCoord(15, 35));
                PlaceBuildingVisual(propsParent.transform, "ShopBuilding", "Assets/_Life/Art/Prototype/Buildings/bldg_shop.png", new GridCoord(13, 5));
                PlaceBuildingVisual(propsParent.transform, "WorkplaceBuilding", "Assets/_Life/Art/Prototype/Buildings/bldg_workplace.png", new GridCoord(26, 5));
            }

            // Place interaction markers at every portal
            GameObject markerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabGenerator.MarkerPrefabPath);
            if (markerPrefab != null)
            {
                for (int i = 0; i < logical.Portals.Count; i++)
                {
                    MapPortal p = logical.Portals[i];
                    GameObject mk = (GameObject)PrefabUtility.InstantiatePrefab(markerPrefab);
                    mk.name = "Marker_" + p.LocationId;
                    mk.transform.SetParent(propsParent.transform, false);
                    Vector3 wp = IsometricCoordinateHelper.GridToWorld(p.Position);
                    mk.transform.position = wp;
                    SortingGroup sg = mk.GetComponent<SortingGroup>();
                    if (sg != null) sg.sortingOrder = IsometricCoordinateHelper.ComputeSortingOrder(wp, 520);
                }
            }

            // Spawn Player prefab
            GameObject player = InstantiatePrefabRequired(PrefabGenerator.PlayerPrefabPath);
            GridCoord spawnPos = mapId == "home" ? logical.Spawns["inside_door"] : logical.Spawns["home_door"];
            player.transform.position = IsometricCoordinateHelper.GridToWorld(spawnPos);
            IsometricCameraController camCtrl = camGo.GetComponent<IsometricCameraController>();
            if (camCtrl != null)
            {
                SerializedObject camSo = new SerializedObject(camCtrl);
                camSo.FindProperty("_target").objectReferenceValue = player.transform;
                camSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // Spawn NpcWorldPresenter wired with NpcBase prefab
            GameObject npcRoot = new GameObject("NpcWorldPresenter");
            NpcWorldPresenter npcPres = npcRoot.AddComponent<NpcWorldPresenter>();
            SerializedObject npcSo = new SerializedObject(npcPres);
            npcSo.FindProperty("_worldMap").objectReferenceValue = mapCtrl;
            npcSo.FindProperty("_npcPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabGenerator.NpcPrefabPath);
            npcSo.ApplyModifiedPropertiesWithoutUndo();

            // Gameplay HUD Controller
            GameObject hudGo = new GameObject("GameplayHudController");
            hudGo.AddComponent<GameplayHudController>();

            string path = ProjectSetup.ScenesDir + "/" + sceneName + ".unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static GameObject CreateOrthoCamera(Color bgColor, float orthoSize, bool addFollowController)
        {
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = orthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bgColor;
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();
            if (addFollowController)
            {
                camGo.AddComponent<IsometricCameraController>();
            }
            return camGo;
        }

        private static GameObject InstantiatePrefabRequired(string prefabPath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                throw new InvalidOperationException("Required prefab not found at " + prefabPath + ". Run PrefabGenerator & UIBuilder first.");
            }
            return (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        }

        private static void PlaceBuildingVisual(Transform parent, string name, string spritePath, GridCoord center)
        {
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sp == null) return;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Vector3 wp = IsometricCoordinateHelper.GridToWorld(center);
            go.transform.position = wp;
            SortingGroup sg = go.AddComponent<SortingGroup>();
            sg.sortingOrder = IsometricCoordinateHelper.ComputeSortingOrder(wp, 480);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
        }

        private static Dictionary<TileKind, Tile> LoadAllTiles()
        {
            Dictionary<TileKind, Tile> dict = new Dictionary<TileKind, Tile>();
            foreach (TileKind k in Enum.GetValues(typeof(TileKind)))
            {
                Tile t = AssetDatabase.LoadAssetAtPath<Tile>(MapGenerator.GetTileAssetPath(k));
                if (t != null) dict[k] = t;
            }
            return dict;
        }
    }
}
