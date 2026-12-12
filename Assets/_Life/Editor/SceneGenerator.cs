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
    /// Deterministically generates all 11 scenes:
    /// - Bootstrap, MainMenu, CharacterCreator
    /// - 3 Connected Outdoor City Districts (Neighborhood, Campus, Downtown) with lush void-free forest aprons
    /// - 5 Enterable 2.5D Building Interiors (Home, SchoolInterior, LibraryInterior, ShopInterior, WorkplaceInterior)
    ///   complete with tall standing 2.5D isometric walls, sunlit windows, themed fixtures, and furniture!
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
                // 3 Outdoor City Districts
                new EditorBuildSettingsScene(GenerateWorldScene(SceneIds.Neighborhood, "neighborhood"), true),
                new EditorBuildSettingsScene(GenerateWorldScene(SceneIds.Campus, "campus"), true),
                new EditorBuildSettingsScene(GenerateWorldScene(SceneIds.Downtown, "downtown"), true),
                // 5 Enterable 2.5D Building Interiors
                new EditorBuildSettingsScene(GenerateWorldScene(SceneIds.Home, "home"), true),
                new EditorBuildSettingsScene(GenerateWorldScene(SceneIds.SchoolInterior, "school_interior"), true),
                new EditorBuildSettingsScene(GenerateWorldScene(SceneIds.LibraryInterior, "library_interior"), true),
                new EditorBuildSettingsScene(GenerateWorldScene(SceneIds.ShopInterior, "shop_interior"), true),
                new EditorBuildSettingsScene(GenerateWorldScene(SceneIds.WorkplaceInterior, "workplace_interior"), true)
            };

            EditorBuildSettings.scenes = buildScenes.ToArray();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LIFE.Editor] SceneGenerator.Run PASSED (11 scenes: 3 City Districts + 5 2.5D Building Interiors + 3 Menus).");
        }

        private static string GenerateBootstrapScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateOrthoCamera(new Color(0.969f, 0.949f, 0.910f, 1f), 5f, false, Vector2.zero, Vector2.zero, false);

            GameObject boot = new GameObject("Bootstrapper");
            boot.AddComponent<Bootstrapper>();

            string path = ProjectSetup.ScenesDir + "/Bootstrap.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static string GenerateMainMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateOrthoCamera(new Color(0.969f, 0.949f, 0.910f, 1f), 5f, false, Vector2.zero, Vector2.zero, false);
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
            CreateOrthoCamera(new Color(0.969f, 0.949f, 0.910f, 1f), 5f, false, Vector2.zero, Vector2.zero, false);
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
            IsometricGridMap logical = IsometricGridMap.CreateById(mapId);
            bool isIndoor = logical.IsIndoor;

            // Camera bounds computed strictly inside the tiled meadow apron so ZERO background void is ever visible outdoors!
            Color skyBg = isIndoor
                ? new Color(0.17f, 0.14f, 0.12f, 1f)
                : new Color(0.52f, 0.71f, 0.46f, 1f);
            float defaultZoom = isIndoor ? 3.2f : 4.2f;

            // For a WxW diamond with +12 tile decorative apron on all sides, the inscribed full-coverage box is generous!
            float halfSpanX = isIndoor ? 2.4f : (logical.Width * 0.44f);
            float minY = isIndoor ? 1.6f : (logical.Height * 0.12f);
            float maxY = isIndoor ? 5.6f : (logical.Height * 0.40f);
            Vector2 bMin = new Vector2(-halfSpanX, minY);
            Vector2 bMax = new Vector2(halfSpanX, maxY);

            GameObject camGo = CreateOrthoCamera(skyBg, defaultZoom, true, bMin, bMax, !isIndoor);
            WorldAmbientController ambient = camGo.AddComponent<WorldAmbientController>();
            SerializedObject ambSo = new SerializedObject(ambient);
            ambSo.FindProperty("_isIndoor").boolValue = isIndoor;
            ambSo.ApplyModifiedPropertiesWithoutUndo();
            InstantiatePrefabRequired(UIBuilder.EventSystemPrefabPath);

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

            Dictionary<TileKind, Tile> tiles = LoadAllTiles();
            GameObject propsParent = new GameObject("WorldProps");
            GameObject treePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabGenerator.TreePrefabPath);

            // 1. Outdoor lush decorative forest/meadow apron (-12..W+11) so camera NEVER sees blank void!
            if (!isIndoor && tiles.ContainsKey(TileKind.Grass))
            {
                Tile grassTile = tiles[TileKind.Grass];
                Tile parkTile = tiles.ContainsKey(TileKind.ParkGrass) ? tiles[TileKind.ParkGrass] : grassTile;
                const int Apron = 12;
                for (int ay = -Apron; ay < logical.Height + Apron; ay++)
                {
                    for (int ax = -Apron; ax < logical.Width + Apron; ax++)
                    {
                        if (ax >= 0 && ay >= 0 && ax < logical.Width && ay < logical.Height) continue;
                        groundMap.SetTile(new Vector3Int(ax, ay, 0), ((ax + ay) & 3) == 0 ? parkTile : grassTile);
                        // Dense scenic forest ring right outside the city boundary
                        bool nearEdge = ax >= -5 && ax <= logical.Width + 4 && ay >= -5 && ay <= logical.Height + 4;
                        if (nearEdge && treePrefab != null && ((Math.Abs(ax * 7 + ay * 13) % 5) == 0))
                        {
                            GameObject t = (GameObject)PrefabUtility.InstantiatePrefab(treePrefab);
                            t.transform.SetParent(propsParent.transform, false);
                            Vector3 wp = IsometricCoordinateHelper.GridToWorld(ax, ay);
                            t.transform.position = wp;
                            SortingGroup sg = t.GetComponent<SortingGroup>();
                            if (sg != null) sg.sortingOrder = IsometricCoordinateHelper.ComputeSortingOrder(wp, 500);
                        }
                    }
                }
            }

            // 2. Logical map tiles & trees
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
                    if (!isIndoor && k == TileKind.TreeObstacle && treePrefab != null)
                    {
                        bool isInner = x > 0 && y > 0 && x < logical.Width - 1 && y < logical.Height - 1;
                        if (isInner || ((x + y) % 2 == 0))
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

            // 3. Indoor 2.5D Standing Back Walls (NW & NE architectural walls with windows & themed fixtures!)
            if (isIndoor)
            {
                BuildStandingInteriorWalls(propsParent.transform, logical);
            }

            // 4. Single-source-of-truth HD 512x512 Buildings anchored strictly inside exact 4x4 blocked footprints
            for (int i = 0; i < logical.Buildings.Count; i++)
            {
                PlaceBuildingFromBlueprint(propsParent.transform, logical.Buildings[i]);
            }

            // 5. Single-source-of-truth Props & Furniture (1:1 with collision map)
            for (int i = 0; i < logical.Props.Count; i++)
            {
                MapPropPlacement p = logical.Props[i];
                PlacePropVisual(propsParent.transform, p.Name, p.SpritePath, p.Position, p.CustomSortOffset);
            }

            // 6. Portal markers & district road signs
            GameObject markerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabGenerator.MarkerPrefabPath);
            for (int i = 0; i < logical.Portals.Count; i++)
            {
                MapPortal p = logical.Portals[i];
                Vector3 wp = IsometricCoordinateHelper.GridToWorld(p.Position);
                if (markerPrefab != null)
                {
                    GameObject mk = (GameObject)PrefabUtility.InstantiatePrefab(markerPrefab);
                    mk.name = "Marker_" + p.PortalId;
                    mk.transform.SetParent(propsParent.transform, false);
                    mk.transform.position = wp;
                    SortingGroup sg = mk.GetComponent<SortingGroup>();
                    if (sg != null) sg.sortingOrder = IsometricCoordinateHelper.ComputeSortingOrder(wp, 515);
                }
                // Floating sign on indoor exits, interactive stations, and outdoor district road gates
                if (isIndoor || (p.PortalId != null && p.PortalId.StartsWith("gate_", StringComparison.Ordinal)))
                {
                    CreateWorldSign(propsParent.transform, p.Label, wp + new Vector3(0f, 0.85f, 0f));
                }
            }

            // 7. Spawn Player prefab
            GameObject player = InstantiatePrefabRequired(PrefabGenerator.PlayerPrefabPath);
            GridCoord spawnPos = ResolveDefaultSceneSpawn(logical);
            player.transform.position = IsometricCoordinateHelper.GridToWorld(spawnPos);
            IsometricCameraController camCtrl = camGo.GetComponent<IsometricCameraController>();
            if (camCtrl != null)
            {
                SerializedObject camSo = new SerializedObject(camCtrl);
                camSo.FindProperty("_target").objectReferenceValue = player.transform;
                camSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // 8. Spawn NpcWorldPresenter & GameplayHudController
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

        private static GridCoord ResolveDefaultSceneSpawn(IsometricGridMap logical)
        {
            string[] keys = new string[] { "inside_door", "home_door", "from_neighborhood", "campus_center", "downtown_center" };
            for (int i = 0; i < keys.Length; i++)
            {
                GridCoord c;
                if (logical.Spawns.TryGetValue(keys[i], out c)) return c;
            }
            return new GridCoord(logical.Width / 2, logical.Height / 2);
        }

        private static void BuildStandingInteriorWalls(Transform parent, IsometricGridMap logical)
        {
            string root = "Assets/_Life/Art/Prototype/Interiors/";
            Sprite nwPlain = AssetDatabase.LoadAssetAtPath<Sprite>(root + "wall_nw_plain.png");
            Sprite nePlain = AssetDatabase.LoadAssetAtPath<Sprite>(root + "wall_ne_plain.png");
            Sprite nwWin = AssetDatabase.LoadAssetAtPath<Sprite>(root + "wall_nw_window.png");
            Sprite neWin = AssetDatabase.LoadAssetAtPath<Sprite>(root + "wall_ne_window.png");
            Sprite nwChalk = AssetDatabase.LoadAssetAtPath<Sprite>(root + "wall_nw_chalkboard.png");
            Sprite neBooks = AssetDatabase.LoadAssetAtPath<Sprite>(root + "wall_ne_bookshelf.png");
            Sprite nwShop = AssetDatabase.LoadAssetAtPath<Sprite>(root + "wall_nw_shopshelf.png");
            Sprite neOffice = AssetDatabase.LoadAssetAtPath<Sprite>(root + "wall_ne_office.png");

            string theme = logical.InteriorTheme ?? "home";
            int topY = logical.Height - 2; // Inner north-west wall sits on y=10 (tiles 1..10)
            int rightX = logical.Width - 2; // Inner north-east wall sits on x=10 (tiles 1..10)

            // Back-left (NW) standing wall along y = topY, x = 1..rightX
            for (int x = 1; x <= rightX; x++)
            {
                Sprite sp = nwPlain;
                if (theme == "school" && (x == 4 || x == 5 || x == 6) && nwChalk != null) sp = nwChalk;
                else if (theme == "shop" && (x == 3 || x == 5 || x == 7) && nwShop != null) sp = nwShop;
                else if ((x == 3 || x == 7) && nwWin != null) sp = nwWin;

                PlaceWallSegment(parent, "WallNW_" + x, sp, x, topY);
            }

            // Back-right (NE) standing wall along x = rightX, y = 1..topY
            for (int y = 1; y <= topY; y++)
            {
                Sprite sp = nePlain;
                if (theme == "library" && (y == 3 || y == 5 || y == 7 || y == 9) && neBooks != null) sp = neBooks;
                else if (theme == "workplace" && (y == 3 || y == 6 || y == 8) && neOffice != null) sp = neOffice;
                else if ((y == 4 || y == 8) && neWin != null) sp = neWin;

                PlaceWallSegment(parent, "WallNE_" + y, sp, rightX, y);
            }
        }

        private static void PlaceWallSegment(Transform parent, string name, Sprite sp, int gx, int gy)
        {
            if (sp == null) return;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            // Wall sprite bottom-center (pivot 0.5, 0.0) anchors onto tile south vertex GridToWorld(gx, gy) - (0, 0.25, 0)
            Vector3 southVertex = IsometricCoordinateHelper.GridToWorld(gx, gy) - new Vector3(0f, 0.25f, 0f);
            go.transform.position = southVertex;
            SortingGroup sg = go.AddComponent<SortingGroup>();
            sg.sortingOrder = -500 + IsometricCoordinateHelper.ComputeSortingOrder(southVertex, 0);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
        }

        private static GameObject CreateOrthoCamera(Color bgColor, float orthoSize, bool addFollowController, Vector2 boundsMin, Vector2 boundsMax, bool clampByViewport)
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
                so.FindProperty("_clampByViewport").boolValue = clampByViewport;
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

            Vector3 southVertex = IsometricCoordinateHelper.GridToWorld(bp.OriginX, bp.OriginY) - new Vector3(0f, 0.25f, 0f);
            go.transform.position = southVertex + new Vector3(0f, 0.125f, 0f);
            go.transform.localScale = Vector3.one;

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
            tmp.fontSize = 3.4f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.12f, 0.17f, 0.24f, 1f);
            tmp.outlineWidth = 0.26f;
            tmp.outlineColor = new Color(1f, 0.99f, 0.95f, 0.98f);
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
