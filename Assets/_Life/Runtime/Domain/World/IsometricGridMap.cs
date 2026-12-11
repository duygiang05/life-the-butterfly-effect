using System;
using System.Collections.Generic;

namespace Life.Domain.World
{
    public struct GridCoord : IEquatable<GridCoord>
    {
        public int X;
        public int Y;

        public GridCoord(int x, int y)
        {
            X = x;
            Y = y;
        }

        public bool Equals(GridCoord other)
        {
            return X == other.X && Y == other.Y;
        }

        public override bool Equals(object obj)
        {
            return obj is GridCoord && Equals((GridCoord)obj);
        }

        public override int GetHashCode()
        {
            return (X * 397) ^ Y;
        }

        public static bool operator ==(GridCoord a, GridCoord b) { return a.X == b.X && a.Y == b.Y; }
        public static bool operator !=(GridCoord a, GridCoord b) { return !(a == b); }

        public int ManhattanDistance(GridCoord other)
        {
            return Math.Abs(X - other.X) + Math.Abs(Y - other.Y);
        }

        public override string ToString()
        {
            return "(" + X + "," + Y + ")";
        }
    }

    public enum TileKind
    {
        Grass = 0,
        Road = 1,
        Pavement = 2,
        Plaza = 3,
        Water = 4,
        BuildingFootprint = 5,
        ParkGrass = 6,
        TreeObstacle = 7,
        FloorWood = 8,
        Wall = 9
    }

    public sealed class MapPortal
    {
        public string PortalId;
        public string Label;
        public string TargetSceneId;
        public string TargetSpawnId;
        public string LocationId;
        public GridCoord Position;
        public GridCoord EntryStandPosition;
    }

    /// <summary>
    /// Pure C# logical grid map for the 40x40 Isometric Neighborhood & 12x12 Home Interior.
    /// Guarantees obstacle separation, deterministic layout, and BFS connectivity.
    /// </summary>
    public sealed class IsometricGridMap
    {
        public string MapId;
        public int Width;
        public int Height;
        public TileKind[] Tiles;
        public bool[] Blocked;
        public Dictionary<string, GridCoord> Spawns;
        public List<MapPortal> Portals;

        public IsometricGridMap(string mapId, int width, int height)
        {
            MapId = mapId;
            Width = width;
            Height = height;
            Tiles = new TileKind[width * height];
            Blocked = new bool[width * height];
            Spawns = new Dictionary<string, GridCoord>(StringComparer.Ordinal);
            Portals = new List<MapPortal>();
        }

        public bool InBounds(int x, int y)
        {
            return x >= 0 && y >= 0 && x < Width && y < Height;
        }

        public bool InBounds(GridCoord c)
        {
            return InBounds(c.X, c.Y);
        }

        public TileKind GetTile(int x, int y)
        {
            return InBounds(x, y) ? Tiles[y * Width + x] : TileKind.Wall;
        }

        public void SetTile(int x, int y, TileKind kind, bool isBlocked)
        {
            if (!InBounds(x, y)) return;
            int idx = y * Width + x;
            Tiles[idx] = kind;
            Blocked[idx] = isBlocked;
        }

        public bool IsWalkable(int x, int y)
        {
            return InBounds(x, y) && !Blocked[y * Width + x];
        }

        public bool IsWalkable(GridCoord c)
        {
            return IsWalkable(c.X, c.Y);
        }

        public void FillRect(int x0, int y0, int w, int h, TileKind kind, bool isBlocked)
        {
            for (int y = y0; y < y0 + h; y++)
            {
                for (int x = x0; x < x0 + w; x++)
                {
                    SetTile(x, y, kind, isBlocked);
                }
            }
        }

        /// <summary>
        /// Builds the deterministic 40x40 Neighborhood map matching GDD Section 8.2:
        /// [Park] -- [Library] / [Home] -- [Square] -- [School] / [Shop] -- [Workplace].
        /// </summary>
        public static IsometricGridMap CreatePilotNeighborhood()
        {
            IsometricGridMap map = new IsometricGridMap("neighborhood", 40, 40);
            map.FillRect(0, 0, 40, 40, TileKind.Grass, false);

            // Outer border trees/fence so player stays within bounds
            for (int i = 0; i < 40; i++)
            {
                map.SetTile(i, 0, TileKind.TreeObstacle, true);
                map.SetTile(i, 39, TileKind.TreeObstacle, true);
                map.SetTile(0, i, TileKind.TreeObstacle, true);
                map.SetTile(39, i, TileKind.TreeObstacle, true);
            }

            // Main east-west boulevard (y = 19..21) and north-south avenue (x = 19..21)
            map.FillRect(2, 19, 36, 3, TileKind.Road, false);
            map.FillRect(19, 2, 3, 36, TileKind.Road, false);
            // Secondary east ring road (x = 29..30, y = 8..32)
            map.FillRect(29, 8, 2, 24, TileKind.Pavement, false);
            // Secondary north & south connectors
            map.FillRect(10, 30, 21, 2, TileKind.Pavement, false);
            map.FillRect(10, 9, 21, 2, TileKind.Pavement, false);

            // Central Square (Plaza) at center (16..24, 16..24)
            map.FillRect(16, 16, 9, 9, TileKind.Plaza, false);
            map.Spawns["square_center"] = new GridCoord(20, 20);

            // 1. Home (West: footprint x=4..9, y=22..26, door at (8,21))
            PlaceBuilding(map, "home", "Nhà của bạn", "Home", "inside_door", 4, 22, 6, 5, new GridCoord(8, 21));
            map.Spawns["home_door"] = new GridCoord(8, 20);

            // 2. Park (North-Center: open park grass x=11..18, y=32..37, pond inside)
            map.FillRect(11, 32, 8, 6, TileKind.ParkGrass, false);
            map.FillRect(13, 34, 3, 2, TileKind.Water, true);
            map.Portals.Add(new MapPortal
            {
                PortalId = "portal_park",
                Label = "Công viên khu phố",
                TargetSceneId = "Neighborhood",
                TargetSpawnId = "park_entry",
                LocationId = "park",
                Position = new GridCoord(15, 32),
                EntryStandPosition = new GridCoord(15, 31)
            });
            map.Spawns["park_entry"] = new GridCoord(15, 31);

            // 3. Library (North-East: footprint x=24..28, y=32..36, door at (26,31))
            PlaceBuilding(map, "library", "Thư viện cộng đồng", "Neighborhood", "library_entry", 24, 32, 5, 5, new GridCoord(26, 31));
            map.Spawns["library_entry"] = new GridCoord(26, 30);

            // 4. School (East: footprint x=32..37, y=22..27, door at (31,22))
            PlaceBuilding(map, "school", "Trường học khu phố", "Neighborhood", "school_entry", 32, 22, 6, 6, new GridCoord(31, 21));
            map.Spawns["school_entry"] = new GridCoord(31, 20);

            // 5. Shop (South-Center: footprint x=11..16, y=3..7, door at (14,8))
            PlaceBuilding(map, "shop", "Cửa hàng tiện lợi", "Neighborhood", "shop_entry", 11, 3, 6, 5, new GridCoord(14, 8));
            map.Spawns["shop_entry"] = new GridCoord(14, 9);

            // 6. Workplace (South-East: footprint x=24..28, y=3..7, door at (26,8))
            PlaceBuilding(map, "workplace", "Trung tâm việc làm", "Neighborhood", "workplace_entry", 24, 3, 5, 5, new GridCoord(26, 8));
            map.Spawns["workplace_entry"] = new GridCoord(26, 9);

            // Decorative trees (guaranteed not on roads or doors)
            GridCoord[] trees = new GridCoord[]
            {
                new GridCoord(3, 15), new GridCoord(6, 15), new GridCoord(12, 26),
                new GridCoord(25, 25), new GridCoord(34, 14), new GridCoord(6, 33)
            };
            for (int i = 0; i < trees.Length; i++)
            {
                if (map.IsWalkable(trees[i]) && map.GetTile(trees[i].X, trees[i].Y) == TileKind.Grass)
                {
                    map.SetTile(trees[i].X, trees[i].Y, TileKind.TreeObstacle, true);
                }
            }

            return map;
        }

        /// <summary>
        /// Builds the deterministic 12x12 Home Interior map with exit portal back to Neighborhood.
        /// </summary>
        public static IsometricGridMap CreateHomeInterior()
        {
            IsometricGridMap map = new IsometricGridMap("home", 12, 12);
            map.FillRect(0, 0, 12, 12, TileKind.Wall, true);
            map.FillRect(1, 1, 10, 10, TileKind.FloorWood, false);

            // Desk & bookshelf obstacles
            map.SetTile(2, 9, TileKind.BuildingFootprint, true);
            map.SetTile(3, 9, TileKind.BuildingFootprint, true);
            map.SetTile(8, 9, TileKind.BuildingFootprint, true);
            map.SetTile(9, 9, TileKind.BuildingFootprint, true);

            map.Spawns["inside_door"] = new GridCoord(6, 2);
            map.Portals.Add(new MapPortal
            {
                PortalId = "portal_exit_home",
                Label = "Ra khu phố",
                TargetSceneId = "Neighborhood",
                TargetSpawnId = "home_door",
                LocationId = "neighborhood",
                Position = new GridCoord(6, 1),
                EntryStandPosition = new GridCoord(6, 2)
            });

            return map;
        }

        private static void PlaceBuilding(
            IsometricGridMap map,
            string locationId,
            string label,
            string targetSceneId,
            string targetSpawnId,
            int x0, int y0, int w, int h,
            GridCoord doorPos)
        {
            map.FillRect(x0, y0, w, h, TileKind.BuildingFootprint, true);
            map.SetTile(doorPos.X, doorPos.Y, TileKind.Pavement, false);
            map.Portals.Add(new MapPortal
            {
                PortalId = "portal_" + locationId,
                Label = label,
                TargetSceneId = targetSceneId,
                TargetSpawnId = targetSpawnId,
                LocationId = locationId,
                Position = doorPos,
                EntryStandPosition = doorPos
            });
        }
    }

    public static class AStarPathfinder
    {
        private static readonly GridCoord[] Directions = new GridCoord[]
        {
            new GridCoord(0, 1),
            new GridCoord(1, 0),
            new GridCoord(0, -1),
            new GridCoord(-1, 0)
        };

        /// <summary>
        /// Finds a deterministic 4-direction shortest path on the grid.
        /// If target is blocked and allowNearestWalkable is true, routes to the nearest reachable walkable neighbor.
        /// </summary>
        public static List<GridCoord> FindPath(IsometricGridMap map, GridCoord start, GridCoord goal, bool allowNearestWalkable)
        {
            List<GridCoord> empty = new List<GridCoord>();
            if (map == null || !map.IsWalkable(start)) return empty;

            GridCoord actualGoal = goal;
            if (!map.IsWalkable(actualGoal))
            {
                if (!allowNearestWalkable) return empty;
                GridCoord? nearest = FindNearestWalkable(map, goal, 4);
                if (!nearest.HasValue) return empty;
                actualGoal = nearest.Value;
            }

            if (start == actualGoal)
            {
                return new List<GridCoord> { start };
            }

            Dictionary<GridCoord, GridCoord> cameFrom = new Dictionary<GridCoord, GridCoord>();
            Dictionary<GridCoord, int> gScore = new Dictionary<GridCoord, int>();
            Dictionary<GridCoord, int> fScore = new Dictionary<GridCoord, int>();
            HashSet<GridCoord> closed = new HashSet<GridCoord>();
            List<GridCoord> open = new List<GridCoord>();

            gScore[start] = 0;
            fScore[start] = start.ManhattanDistance(actualGoal);
            open.Add(start);

            while (open.Count > 0)
            {
                // Deterministic lowest fScore, tie-broken by Y then X
                int bestIdx = 0;
                GridCoord current = open[0];
                int bestF = fScore[current];
                for (int i = 1; i < open.Count; i++)
                {
                    GridCoord candidate = open[i];
                    int cf = fScore[candidate];
                    if (cf < bestF || (cf == bestF && (candidate.Y < current.Y || (candidate.Y == current.Y && candidate.X < current.X))))
                    {
                        bestIdx = i;
                        current = candidate;
                        bestF = cf;
                    }
                }

                if (current == actualGoal)
                {
                    return ReconstructPath(cameFrom, current);
                }

                open.RemoveAt(bestIdx);
                closed.Add(current);

                int currentG = gScore[current];
                for (int d = 0; d < Directions.Length; d++)
                {
                    GridCoord next = new GridCoord(current.X + Directions[d].X, current.Y + Directions[d].Y);
                    if (!map.IsWalkable(next) || closed.Contains(next)) continue;

                    int tentativeG = currentG + 1;
                    int prevG;
                    bool hasPrev = gScore.TryGetValue(next, out prevG);
                    if (!hasPrev || tentativeG < prevG)
                    {
                        cameFrom[next] = current;
                        gScore[next] = tentativeG;
                        fScore[next] = tentativeG + next.ManhattanDistance(actualGoal);
                        if (!open.Contains(next))
                        {
                            open.Add(next);
                        }
                    }
                }
            }

            return empty;
        }

        public static GridCoord? FindNearestWalkable(IsometricGridMap map, GridCoord origin, int maxRadius)
        {
            if (map.IsWalkable(origin)) return origin;
            for (int r = 1; r <= maxRadius; r++)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Abs(dx) + Math.Abs(dy) != r) continue;
                        GridCoord c = new GridCoord(origin.X + dx, origin.Y + dy);
                        if (map.IsWalkable(c)) return c;
                    }
                }
            }
            return null;
        }

        private static List<GridCoord> ReconstructPath(Dictionary<GridCoord, GridCoord> cameFrom, GridCoord current)
        {
            List<GridCoord> path = new List<GridCoord>();
            path.Add(current);
            GridCoord prev;
            while (cameFrom.TryGetValue(current, out prev))
            {
                current = prev;
                path.Add(current);
            }
            path.Reverse();
            return path;
        }
    }

    public static class MapConnectivityValidator
    {
        public static bool AreAllPortalsConnected(IsometricGridMap map, GridCoord origin, out List<string> unreachablePortals)
        {
            unreachablePortals = new List<string>();
            if (map == null || !map.IsWalkable(origin))
            {
                unreachablePortals.Add("INVALID_ORIGIN");
                return false;
            }

            HashSet<GridCoord> visited = new HashSet<GridCoord>();
            Queue<GridCoord> queue = new Queue<GridCoord>();
            visited.Add(origin);
            queue.Enqueue(origin);

            GridCoord[] dirs = new GridCoord[]
            {
                new GridCoord(0, 1), new GridCoord(1, 0),
                new GridCoord(0, -1), new GridCoord(-1, 0)
            };

            while (queue.Count > 0)
            {
                GridCoord cur = queue.Dequeue();
                for (int i = 0; i < dirs.Length; i++)
                {
                    GridCoord nxt = new GridCoord(cur.X + dirs[i].X, cur.Y + dirs[i].Y);
                    if (map.IsWalkable(nxt) && visited.Add(nxt))
                    {
                        queue.Enqueue(nxt);
                    }
                }
            }

            for (int i = 0; i < map.Portals.Count; i++)
            {
                MapPortal portal = map.Portals[i];
                if (!visited.Contains(portal.EntryStandPosition))
                {
                    unreachablePortals.Add(portal.PortalId + "@" + portal.EntryStandPosition);
                }
            }

            return unreachablePortals.Count == 0;
        }
    }
}
