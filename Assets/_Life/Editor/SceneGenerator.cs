using System;
using System.Collections.Generic;
using Life.Domain.World;
using Life.UnityClient.Core;
using Life.UnityClient.UI;
using Life.UnityClient.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Life.Editor
{
    /// <summary>
    /// Deterministically generates all 5 scenes (Bootstrap, MainMenu, CharacterCreator, Neighborhood, Home)
    /// with aligned isometric footprints, cozy props, floating Vietnamese place signs, home furniture,
    /// and tailored per-scene camera bounds (GDD Section 8.1 & 16.2).
    /// </summary>
    public static class SceneGenerator
    {
        [MenuItem("LIFE/6. Generate All Scenes")]
        public static void Run()
        {
            ProjectSetup.EnsureFolder(ProjectSetup.ScenesDir);

            List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(GenerateBootstrapScene(), true),
                new EditorBuildSettingsScene(GenerateMainMenuScene(), true),
                new EditorBuildSettingsScene(GenerateCharacterCreatorScene(), true),
                new EditorBuildSettingsScene(GenerateWorldScene("Neighborhood", "neighborhood"), true),
                new EditorBuildSettingsScene(GenerateWorldScene("Home", "home"), true)
            };

            EditorBuildSettings.scenes = buildScenes.ToArray();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LIFE.Editor] SceneGenerator.Run PASSED (5 polished scenes generated & registered).");
        }

        private static string GenerateBootstrapScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateOrthoCamera(new Color(0.969f, 0.949f, 0.910f, 1f), 5f, false, Vector2.zero, Vector2.zero);

            GameObject boot = new GameObject("Bootstrapper");
            boot.AddComponent<Bootstrapper>();

            string path = ProjectSetup.ScenesDir + "/Bootstrap.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static string GenerateMainMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateOrthoCamera(new Color(0.969f, 0.949f, 0.910f, 1f), 5f, false, Vector2.zero, Vector2.zero);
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
            CreateOrthoCamera(new Color(0.969f, 0.949f, 0.910f, 1f), 5f, false, Vector2.zero, Vector2.zero);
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
            bool isHome = mapId == "home";

            Color skyBg = isHome
                ? new Color(0.20f, 0.17f, 0.15f, 1f)
                : new Color(0.79f, 0.88f, 0.82f, 1f);
            float defaultZoom = isHome ? 3.4f : 4.6f;
            Vector2 bMin = isHome ? new Vector2(-3.2f, 0.8f) : new Vector2(-18.5f, 1.5f);
            Vector2 bMax = isHome ? new Vector2(3.2f, 5.8f) : new Vector2(18.5f, 19.5f);

            GameObject camGo = CreateOrthoCamera(skyBg, defaultZoom, true, bMin, bMax);
            InstantiatePrefabRequired(UIBuilder.EventSystemPrefabPath);

            GameObject mapCtrlGo = new GameObject("WorldMap");
            WorldMapController mapCtrl = mapCtrlGo.AddComponent<WorldMapController>();
            SerializedObject mapSo = new SerializedObject(mapCtrl);
            mapSo.FindProperty("_mapId").stringValue = mapId;
            mapSo.ApplyModifiedPropertiesWithoutUndo();

            // Isometric 2:1 Grid + Tilemap (aligned with IsometricCoordinateHelper)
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

            IsometricGridMap logical = isHome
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
                    if (!isHome && k == TileKind.TreeObstacle && treePrefab != null)
                    {
                        // Place dense inner trees and spaced border trees for cozy framing
                        bool isInner = x > 0 && y > 0 && x < logical.Width - 1 && y < logical.Height - 1;
                        if (isInner || ((x + y) % 3 == 0))
                        {
                            GameObject tree = (GameObject)PrefabUtility.InstantiatePrefab(treePrefab);
                            tree.transform.SetParent(propsParent.transform, false);
                            Vector3 wp = IsometricCoordinateHelper.GridToWorld(x, y);
                            tree.transform.position = wp;
                            SortingGroup sg = tree.GetComponent<SortingGroup>();
                            if (sg != null) sg.sortingOrder = IsometricCoordinateHelper.ComputeSortingOrder(wp, 470);
                        }
                    }
                }
            }

            if (!isHome)
            {
                // 6 Upgraded 320x320 Buildings anchored accurately at south corner of each building footprint
                PlaceBuildingVisual(propsParent.transform, "HomeBuilding", "Nhà của bạn", "Assets/_Life/Art/Prototype/Buildings/bldg_home.png", new GridCoord(5, 22), 1.15f);
                PlaceBuildingVisual(propsParent.transform, "SchoolBuilding", "Trường học", "Assets/_Life/Art/Prototype/Buildings/bldg_school.png", new GridCoord(33, 22), 1.25f);
                PlaceBuildingVisual(propsParent.transform, "LibraryBuilding", "Thư viện", "Assets/_Life/Art/Prototype/Buildings/bldg_library.png", new GridCoord(24, 32), 1.15f);
                PlaceBuildingVisual(propsParent.transform, "ParkGazebo", "Công viên xanh", "Assets/_Life/Art/Prototype/Buildings/bldg_park_gazebo.png", new GridCoord(15, 35), 1.0f);
                PlaceBuildingVisual(propsParent.transform, "ShopBuilding", "Cửa hàng", "Assets/_Life/Art/Prototype/Buildings/bldg_shop.png", new GridCoord(12, 3), 1.15f);
                PlaceBuildingVisual(propsParent.transform, "WorkplaceBuilding", "Trung tâm việc làm", "Assets/_Life/Art/Prototype/Buildings/bldg_workplace.png", new GridCoord(24, 3), 1.15f);

                // Cozy Neighborhood streetlamps, benches, and flowerbeds
                PlacePropVisual(propsParent.transform, "Lamp", "Assets/_Life/Art/Prototype/Props/prop_lamp.png", new GridCoord(15, 18), 490);
                PlacePropVisual(propsParent.transform, "Lamp", "Assets/_Life/Art/Prototype/Props/prop_lamp.png", new GridCoord(25, 18), 490);
                PlacePropVisual(propsParent.transform, "Lamp", "Assets/_Life/Art/Prototype/Props/prop_lamp.png", new GridCoord(15, 24), 490);
                PlacePropVisual(propsParent.transform, "Lamp", "Assets/_Life/Art/Prototype/Props/prop_lamp.png", new GridCoord(25, 24), 490);
                PlacePropVisual(propsParent.transform, "Bench", "Assets/_Life/Art/Prototype/Props/prop_bench.png", new GridCoord(17, 23), 485);
                PlacePropVisual(propsParent.transform, "Bench", "Assets/_Life/Art/Prototype/Props/prop_bench.png", new GridCoord(23, 23), 485);
                PlacePropVisual(propsParent.transform, "Bench", "Assets/_Life/Art/Prototype/Props/prop_bench.png", new GridCoord(17, 33), 485);
                PlacePropVisual(propsParent.transform, "Flower", "Assets/_Life/Art/Prototype/Props/prop_flowerbed.png", new GridCoord(17, 17), 460);
                PlacePropVisual(propsParent.transform, "Flower", "Assets/_Life/Art/Prototype/Props/prop_flowerbed.png", new GridCoord(23, 17), 460);
                PlacePropVisual(propsParent.transform, "Flower", "Assets/_Life/Art/Prototype/Props/prop_flowerbed.png", new GridCoord(10, 21), 460);
            }
            else
            {
                // Cozy Home Interior Furniture matching blocked tiles
                PlacePropVisual(propsParent.transform, "Rug", "Assets/_Life/Art/Prototype/Props/prop_rug.png", new GridCoord(6, 5), -350);
                PlacePropVisual(propsParent.transform, "StudyDesk", "Assets/_Life/Art/Prototype/Props/prop_desk.png", new GridCoord(2, 9), 485);
                PlacePropVisual(propsParent.transform, "Bookshelf", "Assets/_Life/Art/Prototype/Props/prop_bookshelf.png", new GridCoord(3, 9), 485);
                PlacePropVisual(propsParent.transform, "CozyBed", "Assets/_Life/Art/Prototype/Props/prop_bed.png", new GridCoord(8, 9), 485);
                CreateWorldSign(propsParent.transform, "Ra khu phố", IsometricCoordinateHelper.GridToWorld(6, 1) + new Vector3(0f, 0.7f, 0f));
            }

            // Portal markers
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
                    if (sg != null) sg.sortingOrder = IsometricCoordinateHelper.ComputeSortingOrder(wp, 515);
                }
            }

            // Spawn Player prefab
            GameObject player = InstantiatePrefabRequired(PrefabGenerator.PlayerPrefabPath);
            GridCoord spawnPos = isHome ? logical.Spawns["inside_door"] : logical.Spawns["home_door"];
            player.transform.position = IsometricCoordinateHelper.GridToWorld(spawnPos);
            IsometricCameraController camCtrl = camGo.GetComponent<IsometricCameraController>();
            if (camCtrl != null)
            {
                SerializedObject camSo = new SerializedObject(camCtrl);
                camSo.FindProperty("_target").objectReferenceValue = player.transform;
                camSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // Spawn NpcWorldPresenter
            GameObject npcRoot = new GameObject("NpcWorldPresenter");
            NpcWorldPresenter npcPres = npcRoot.AddComponent<NpcWorldPresenter>();
            SerializedObject npcSo = new SerializedObject(npcPres);
            npcSo.FindProperty("_worldMap").objectReferenceValue = mapCtrl;
            npcSo.FindProperty("_npcPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabGenerator.NpcPrefabPath);
            npcSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject hudGo = new GameObject("GameplayHudController");
            hudGo.AddComponent<GameplayHudController>();

            string path = ProjectSetup.ScenesDir + "/" + sceneName + ".unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static GameObject CreateOrthoCamera(Color bgColor, float orthoSize, bool addFollowController, Vector2 boundsMin, Vector2 boundsMax)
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
                IsometricCameraController cc = camGo.AddComponent<IsometricCameraController>();
                SerializedObject so = new SerializedObject(cc);
                so.FindProperty("_defaultOrthoSize").floatValue = orthoSize;
                so.FindProperty("_boundsMin").vector2Value = boundsMin;
                so.FindProperty("_boundsMax").vector2Value = boundsMax;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return camGo;
        }

        private static GameObject InstantiatePrefabRequired(string prefabPath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                throw new InvalidOperationException("Required prefab not found at " + prefabPath);
            }
            return (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        }

        private static void PlaceBuildingVisual(Transform parent, string name, string signLabel, string spritePath, GridCoord southAnchor, float scale)
        {
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sp == null) return;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Vector3 wp = IsometricCoordinateHelper.GridToWorld(southAnchor);
            go.transform.position = wp;
            go.transform.localScale = Vector3.one * scale;
            SortingGroup sg = go.AddComponent<SortingGroup>();
            sg.sortingOrder = IsometricCoordinateHelper.ComputeSortingOrder(wp, 475);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;

            CreateWorldSign(parent, signLabel, wp + new Vector3(0f, 3.85f * scale, 0f));
        }

        private static void PlacePropVisual(Transform parent, string name, string spritePath, GridCoord pos, int sortOffset)
        {
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sp == null) return;
            GameObject go = new GameObject(name + "_" + pos.X + "_" + pos.Y);
            go.transform.SetParent(parent, false);
            Vector3 wp = IsometricCoordinateHelper.GridToWorld(pos);
            go.transform.position = wp;
            SortingGroup sg = go.AddComponent<SortingGroup>();
            sg.sortingOrder = sortOffset < 0 ? sortOffset : IsometricCoordinateHelper.ComputeSortingOrder(wp, sortOffset);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
        }

        private static void CreateWorldSign(Transform parent, string text, Vector3 worldPos)
        {
            GameObject go = new GameObject("Sign_" + text);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UIBuilder.VietnameseFontAssetPath);
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = 3.2f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.15f, 0.20f, 0.27f, 1f);
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = new Color(0.98f, 0.96f, 0.92f, 0.98f);
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 1050;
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
