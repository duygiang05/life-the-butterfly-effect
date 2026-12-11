using System;
using System.Collections.Generic;
using Life.Domain.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Life.Editor
{
    /// <summary>
    /// Generates deterministic Unity Tile assets and validates 40x40 Neighborhood & 12x12 Home connectivity (GDD Section 8.2 & 16.2).
    /// </summary>
    public static class MapGenerator
    {
        [MenuItem("LIFE/3. Generate Pilot Map Tiles")]
        public static void GeneratePilot()
        {
            ProjectSetup.EnsureFolder(ProjectSetup.TilesDir);

            CreateOrUpdateTile(TileKind.Grass, "Assets/_Life/Art/Prototype/Tiles/tile_grass.png");
            CreateOrUpdateTile(TileKind.Road, "Assets/_Life/Art/Prototype/Tiles/tile_road.png");
            CreateOrUpdateTile(TileKind.Pavement, "Assets/_Life/Art/Prototype/Tiles/tile_pavement.png");
            CreateOrUpdateTile(TileKind.Plaza, "Assets/_Life/Art/Prototype/Tiles/tile_plaza.png");
            CreateOrUpdateTile(TileKind.Water, "Assets/_Life/Art/Prototype/Tiles/tile_water.png");
            CreateOrUpdateTile(TileKind.BuildingFootprint, "Assets/_Life/Art/Prototype/Tiles/tile_footprint.png");
            CreateOrUpdateTile(TileKind.ParkGrass, "Assets/_Life/Art/Prototype/Tiles/tile_park.png");
            CreateOrUpdateTile(TileKind.TreeObstacle, "Assets/_Life/Art/Prototype/Tiles/tile_tree_ground.png");
            CreateOrUpdateTile(TileKind.FloorWood, "Assets/_Life/Art/Prototype/Tiles/tile_floor_wood.png");
            CreateOrUpdateTile(TileKind.Wall, "Assets/_Life/Art/Prototype/Tiles/tile_wall.png");

            // Validate logical map connectivity using BFS before generating scenes
            IsometricGridMap neighborhood = IsometricGridMap.CreatePilotNeighborhood();
            List<string> unreachable;
            if (!MapConnectivityValidator.AreAllPortalsConnected(neighborhood, neighborhood.Spawns["home_door"], out unreachable))
            {
                throw new InvalidOperationException("Neighborhood BFS connectivity failed: " + string.Join(", ", unreachable.ToArray()));
            }

            IsometricGridMap home = IsometricGridMap.CreateHomeInterior();
            if (!MapConnectivityValidator.AreAllPortalsConnected(home, home.Spawns["inside_door"], out unreachable))
            {
                throw new InvalidOperationException("Home interior BFS connectivity failed: " + string.Join(", ", unreachable.ToArray()));
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LIFE.Editor] MapGenerator.GeneratePilot PASSED (10 Tile assets + BFS connectivity verified).");
        }

        public static string GetTileAssetPath(TileKind kind)
        {
            return ProjectSetup.TilesDir + "/Tile_" + kind + ".asset";
        }

        private static void CreateOrUpdateTile(TileKind kind, string spritePath)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sprite == null)
            {
                throw new InvalidOperationException("Sprite not found for tile " + kind + " at " + spritePath + ". Run AssetPipeline.ImportAll first.");
            }

            string tilePath = GetTileAssetPath(kind);
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = sprite;
                tile.color = Color.white;
                tile.colliderType = Tile.ColliderType.None;
                AssetDatabase.CreateAsset(tile, tilePath);
            }
            else
            {
                tile.sprite = sprite;
                EditorUtility.SetDirty(tile);
            }
        }
    }
}
