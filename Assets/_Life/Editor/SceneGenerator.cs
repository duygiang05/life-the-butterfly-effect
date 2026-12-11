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
            WorldAmbientController ambient = camGo.AddComponent<WorldAmbientController>();
            SerializedObject ambSo = new SerializedObject(ambient);
            ambSo.FindProperty("_isIndoor").boolValue = isHome;
            ambSo.ApplyModifiedPropertiesWithoutUndo();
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
                            if (sg != null) sg.sortingOrder = IsometricCoordinateHelper.ComputeSortingOrder(wp, 500);
                        }
                    }
                }
            }

            // Single-source-of-truth HD 512x512 Buildings anchored strictly inside their exact 4x4 blocked footprints
            for (int i = 0; i < logical.Buildings.Count; i++)
            {
                PlaceBuildingFromBlueprint(propsParent.transform, logical.Buildings[i]);
            }

            // Single-source-of-truth Props & Home Furniture (1:1 with blocked collision map)
            for (int i = 0; i < logical.Props.Count; i++)
            {
                MapPropPlacement p = logical.Props[i];
                PlacePropVisual(propsParent.transform, p.Name, p.SpritePath, p.Position, p.CustomSortOffset);
            }

            if (isHome)
            {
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

        private static void PlaceBuildingFromBlueprint(Transform parent, MapBuildingPlacement bp)
        {
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(bp.SpritePath);
            if (sp == null) return;
            GameObject go = new GameObject("Building_" + bp.LocationId);
            go.transform.SetParent(parent, false);

            // Exact mathematical alignment:
            // South vertex of 4x4 footprint [OriginX..OriginX+3, OriginY..OriginY+3] is GridToWorld(OriginX, OriginY) - (0, 0.25, 0).
            // Adding +0.125f on Y centers our 3.5x1.75 HD building base diamond strictly inside the 4.0x2.0 blocked footprint!
            Vector3 southVertex = IsometricCoordinateHelper.GridToWorld(bp.OriginX, bp.OriginY) - new Vector3(0f, 0.25f, 0f);
            go.transform.position = southVertex + new Vector3(0f, 0.125f, 0f);
            go.transform.localScale = Vector3.one;

            // Depth sorting uses exact center of the 4x4 footprint with offset 500 (same as Player & NPCs!):
            // All walkable tiles in front have smaller Y (render IN FRONT); all tiles behind have larger Y (render BEHIND).
            Vector3 centerWorld = IsometricCoordinateHelper.GridToWorld(
                bp.OriginX + (bp.Width - 1) * 0.5f,
                bp.OriginY + (bp.Height - 1) * 0.5f);
            SortingGroup sg = go.AddComponent<SortingGroup>();
            sg.sortingOrder = IsometricCoordinateHelper.ComputeSortingOrder(centerWorld, 500);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;

            CreateWorldSign(parent, bp.Label, southVertex + new Vector3(0f, 3.65f, 0f));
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
