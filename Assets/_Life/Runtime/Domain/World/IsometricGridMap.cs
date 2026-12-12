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

        public bool Equals(GridCoord other) { return X == other.X && Y == other.Y; }
        public override bool Equals(object obj) { return obj is GridCoord && Equals((GridCoord)obj); }
        public override int GetHashCode() { return (X * 397) ^ Y; }
        public static bool operator ==(GridCoord a, GridCoord b) { return a.X == b.X && a.Y == b.Y; }
        public static bool operator !=(GridCoord a, GridCoord b) { return !(a == b); }

        public int ManhattanDistance(GridCoord other)
        {
            return Math.Abs(X - other.X) + Math.Abs(Y - other.Y);
        }

        public override string ToString() { return "(" + X + "," + Y + ")"; }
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
        public bool IsSceneTransition;
        public GridCoord Position;
        public GridCoord EntryStandPosition;
    }

    /// <summary>
    /// Single source of truth for a building's exact blocked footprint and visual sprite anchor.
    /// Guarantees ZERO walk-through and exact isometric depth sorting.
    /// </summary>
    public sealed class MapBuildingPlacement
    {
        public string LocationId;
        public string Label;
        public string SpritePath;
        public int OriginX;
        public int OriginY;
        public int Width;
        public int Height;
    }

    public sealed class MapPropPlacement
    {
        public string Name;
        public string SpritePath;
        public GridCoord Position;
        public bool IsBlocked;
        public int CustomSortOffset;
    }

    /// <summary>
    /// Pure C# logical grid maps for the 3-District City (Neighborhood, Campus, Downtown)
    /// and 5 Enterable 2.5D Building Interiors (Home, School, Library, Shop, Workplace).
    /// Zero UnityEngine dependency, C# 5 compatible.
    /// </summary>
    public sealed class IsometricGridMap
    {
        public string MapId;
        public string InteriorTheme; // null/empty for outdoor; "home", "school", "library", "shop", "workplace"
        public int Width;
        public int Height;
        public TileKind[] Tiles;
        public bool[] Blocked;
        public Dictionary<string, GridCoord> Spawns;
        public List<MapPortal> Portals;
        public List<MapBuildingPlacement> Buildings;
        public List<MapPropPlacement> Props;

        public bool IsIndoor { get { return !string.IsNullOrEmpty(InteriorTheme); } }

        public IsometricGridMap(string mapId, int width, int height)
        {
            MapId = mapId;
            Width = width;
            Height = height;
            Tiles = new TileKind[width * height];
            Blocked = new bool[width * height];
            Spawns = new Dictionary<string, GridCoord>(StringComparer.Ordinal);
            Portals = new List<MapPortal>();
            Buildings = new List<MapBuildingPlacement>();
            Props = new List<MapPropPlacement>();
        }

        public static bool IsIndoorMapId(string mapId)
        {
            return string.Equals(mapId, "home", StringComparison.Ordinal) ||
                   string.Equals(mapId, "school_interior", StringComparison.Ordinal) ||
                   string.Equals(mapId, "library_interior", StringComparison.Ordinal) ||
                   string.Equals(mapId, "shop_interior", StringComparison.Ordinal) ||
                   string.Equals(mapId, "workplace_interior", StringComparison.Ordinal);
        }

        public static IsometricGridMap CreateById(string mapId)
        {
            if (string.IsNullOrEmpty(mapId)) return CreatePilotNeighborhood();
            switch (mapId)
            {
                case "campus": return CreateCampusDistrict();
                case "downtown": return CreateDowntownDistrict();
                case "home": return CreateHomeInterior();
                case "school_interior": return CreateSchoolInterior();
                case "library_interior": return CreateLibraryInterior();
                case "shop_interior": return CreateShopInterior();
                case "workplace_interior": return CreateWorkplaceInterior();
                default: return CreatePilotNeighborhood();
            }
        }

        public bool InBounds(int x, int y) { return x >= 0 && y >= 0 && x < Width && y < Height; }
        public bool InBounds(GridCoord c) { return InBounds(c.X, c.Y); }
        public TileKind GetTile(int x, int y) { return InBounds(x, y) ? Tiles[y * Width + x] : TileKind.Wall; }

        public void SetTile(int x, int y, TileKind kind, bool isBlocked)
        {
            if (!InBounds(x, y)) return;
            int idx = y * Width + x;
            Tiles[idx] = kind;
            Blocked[idx] = isBlocked;
        }

        public void SetBlocked(int x, int y, bool isBlocked)
        {
            if (!InBounds(x, y)) return;
            Blocked[y * Width + x] = isBlocked;
        }

        public bool IsWalkable(int x, int y) { return InBounds(x, y) && !Blocked[y * Width + x]; }
        public bool IsWalkable(GridCoord c) { return IsWalkable(c.X, c.Y); }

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
        /// District 1 (40x40): Khu Dân Cư Nắng Mới — Home (enterable), Park & Pond, Cozy Cafe, Neighbor Houses,
        /// plus road transitions to Campus (East) and Downtown (South).
        /// </summary>
        public static IsometricGridMap CreatePilotNeighborhood()
        {
            IsometricGridMap map = new IsometricGridMap("neighborhood", 40, 40);
            map.FillRect(0, 0, 40, 40, TileKind.Grass, false);
            AddBorderTrees(map);

            // Main boulevards & walking loops
            map.FillRect(2, 19, 36, 3, TileKind.Road, false);
            map.FillRect(19, 2, 3, 36, TileKind.Road, false);
            map.FillRect(29, 8, 2, 24, TileKind.Pavement, false);
            map.FillRect(10, 30, 21, 2, TileKind.Pavement, false);
            map.FillRect(10, 9, 21, 2, TileKind.Pavement, false);

            // Central Community Plaza
            map.FillRect(16, 16, 9, 9, TileKind.Plaza, false);
            map.Spawns["square_center"] = new GridCoord(20, 20);

            // 1. Player Home (enterable -> Home scene!)
            map.FillRect(4, 22, 6, 6, TileKind.Pavement, false);
            PlaceBuilding(map, "home", "Vào Nhà của bạn", "Home", "inside_door", true,
                "Assets/_Life/Art/Prototype/Buildings/bldg_home.png", 5, 23, 4, 4, new GridCoord(8, 22));
            map.Spawns["home_door"] = new GridCoord(8, 21);

            // 2. Green Park & Pond & Gazebo
            map.FillRect(10, 32, 9, 6, TileKind.ParkGrass, false);
            map.FillRect(10, 34, 3, 2, TileKind.Water, true);
            PlaceBuilding(map, "park", "Công viên xanh", "Neighborhood", "park_entry", false,
                "Assets/_Life/Art/Prototype/Buildings/bldg_park_gazebo.png", 14, 33, 4, 4, new GridCoord(15, 32));
            map.Spawns["park_entry"] = new GridCoord(15, 31);

            // 3. Cozy Neighbor Houses & Café (gives rich lived-in city density!)
            map.FillRect(23, 32, 6, 6, TileKind.Pavement, false);
            PlaceBuilding(map, "cafe_corner", "Quán Cà phê Góc phố", "Neighborhood", "square_center", false,
                "Assets/_Life/Art/Prototype/Buildings/bldg_cafe.png", 24, 33, 4, 4, new GridCoord(26, 32));

            map.FillRect(31, 22, 6, 6, TileKind.Pavement, false);
            PlaceBuilding(map, "neighbor_east", "Nhà hàng xóm Nam & Linh", "Neighborhood", "school_entry", false,
                "Assets/_Life/Art/Prototype/Buildings/bldg_house_a.png", 32, 23, 4, 4, new GridCoord(32, 22));
            map.Spawns["school_entry"] = new GridCoord(31, 21);

            map.FillRect(11, 10, 6, 6, TileKind.Pavement, false);
            PlaceBuilding(map, "neighbor_south", "Nhà Cô Lan & Vườn hoa", "Neighborhood", "shop_entry", false,
                "Assets/_Life/Art/Prototype/Buildings/bldg_house_b.png", 12, 11, 4, 4, new GridCoord(14, 10));
            map.Spawns["shop_entry"] = new GridCoord(14, 9);

            map.FillRect(23, 10, 6, 6, TileKind.Pavement, false);
            PlaceBuilding(map, "community_garden", "Vườn Rau Cộng đồng", "Neighborhood", "workplace_entry", false,
                "Assets/_Life/Art/Prototype/Buildings/bldg_farm.png", 24, 11, 4, 4, new GridCoord(26, 10));
            map.Spawns["workplace_entry"] = new GridCoord(26, 9);
            map.Spawns["library_entry"] = new GridCoord(26, 31);

            // District Road Gates (walkable scene transitions!)
            AddRoadGate(map, "gate_to_campus", "Sang Khu Học Xá →", "Campus", "from_neighborhood", "campus", new GridCoord(37, 20), new GridCoord(36, 20));
            map.Spawns["from_campus"] = new GridCoord(35, 20);

            AddRoadGate(map, "gate_to_downtown", "Sang Trung Tâm Thương Mại →", "Downtown", "from_neighborhood", "downtown", new GridCoord(20, 3), new GridCoord(20, 4));
            map.Spawns["from_downtown"] = new GridCoord(20, 5);

            // Cozy plaza props
            AddPlazaProps(map, 15, 25, 17, 24);
            ScatterGrassTrees(map, new GridCoord[]
            {
                new GridCoord(3, 15), new GridCoord(6, 15), new GridCoord(12, 26),
                new GridCoord(25, 25), new GridCoord(34, 14), new GridCoord(6, 33),
                new GridCoord(32, 33), new GridCoord(6, 6), new GridCoord(34, 6),
                new GridCoord(4, 29), new GridCoord(8, 35), new GridCoord(35, 31)
            });

            return map;
        }

        /// <summary>
        /// District 2 (36x36): Khu Học Xá & Tri Thức — School (enterable -> SchoolInterior),
        /// Community Library (enterable -> LibraryInterior), Study Café, Sports Courtyard,
        /// plus road transitions to Neighborhood (West) and Downtown (South).
        /// </summary>
        public static IsometricGridMap CreateCampusDistrict()
        {
            IsometricGridMap map = new IsometricGridMap("campus", 36, 36);
            map.FillRect(0, 0, 36, 36, TileKind.Grass, false);
            AddBorderTrees(map);

            map.FillRect(2, 16, 32, 3, TileKind.Road, false);
            map.FillRect(16, 2, 3, 32, TileKind.Road, false);
            map.FillRect(8, 25, 20, 2, TileKind.Pavement, false);
            map.FillRect(8, 9, 20, 2, TileKind.Pavement, false);
            map.FillRect(13, 13, 9, 9, TileKind.Plaza, false);
            map.Spawns["campus_center"] = new GridCoord(17, 17);

            // 1. School (ENTERABLE -> SchoolInterior!)
            map.FillRect(6, 20, 6, 6, TileKind.Pavement, false);
            PlaceBuilding(map, "school", "Vào Trường học Khu phố", "SchoolInterior", "inside_door", true,
                "Assets/_Life/Art/Prototype/Buildings/bldg_school.png", 7, 21, 4, 4, new GridCoord(9, 20));
            map.Spawns["school_door"] = new GridCoord(9, 19);

            // 2. Community Library (ENTERABLE -> LibraryInterior!)
            map.FillRect(22, 20, 6, 6, TileKind.Pavement, false);
            PlaceBuilding(map, "library", "Vào Thư viện Cộng đồng", "LibraryInterior", "inside_door", true,
                "Assets/_Life/Art/Prototype/Buildings/bldg_library.png", 23, 21, 4, 4, new GridCoord(25, 20));
            map.Spawns["library_door"] = new GridCoord(25, 19);

            // 3. Science Park & Study Café
            map.FillRect(13, 27, 9, 6, TileKind.ParkGrass, false);
            PlaceBuilding(map, "campus_gazebo", "Vườn Tri thức", "Campus", "campus_center", false,
                "Assets/_Life/Art/Prototype/Buildings/bldg_park_gazebo.png", 15, 28, 4, 4, new GridCoord(17, 27));

            map.FillRect(22, 10, 6, 6, TileKind.Pavement, false);
            PlaceBuilding(map, "study_cafe", "Cà phê Sách Học xá", "Campus", "campus_center", false,
                "Assets/_Life/Art/Prototype/Buildings/bldg_cafe.png", 23, 11, 4, 4, new GridCoord(25, 10));

            // District Road Gates
            AddRoadGate(map, "gate_to_neighborhood", "← Về Khu Dân Cư", "Neighborhood", "from_campus", "neighborhood", new GridCoord(3, 17), new GridCoord(4, 17));
            map.Spawns["from_neighborhood"] = new GridCoord(5, 17);

            AddRoadGate(map, "gate_to_downtown", "Sang Trung Tâm Thương Mại →", "Downtown", "from_campus", "downtown", new GridCoord(17, 3), new GridCoord(17, 4));
            map.Spawns["from_downtown"] = new GridCoord(17, 5);

            AddPlazaProps(map, 12, 22, 14, 21);
            ScatterGrassTrees(map, new GridCoord[]
            {
                new GridCoord(5, 8), new GridCoord(8, 12), new GridCoord(10, 29),
                new GridCoord(26, 29), new GridCoord(30, 12), new GridCoord(30, 26),
                new GridCoord(5, 28), new GridCoord(12, 6), new GridCoord(26, 6)
            });

            return map;
        }

        /// <summary>
        /// District 3 (36x36): Trung Tâm Thương Mại & Sự Nghiệp — Shop (enterable -> ShopInterior),
        /// Workplace / Career Hub (enterable -> WorkplaceInterior), Open Market, Health Clinic,
        /// plus road transitions to Neighborhood (North) and Campus (East).
        /// </summary>
        public static IsometricGridMap CreateDowntownDistrict()
        {
            IsometricGridMap map = new IsometricGridMap("downtown", 36, 36);
            map.FillRect(0, 0, 36, 36, TileKind.Grass, false);
            AddBorderTrees(map);

            map.FillRect(2, 16, 32, 3, TileKind.Road, false);
            map.FillRect(16, 2, 3, 32, TileKind.Road, false);
            map.FillRect(8, 25, 20, 2, TileKind.Pavement, false);
            map.FillRect(8, 9, 20, 2, TileKind.Pavement, false);
            map.FillRect(13, 13, 9, 9, TileKind.Plaza, false);
            map.FillRect(16, 16, 3, 3, TileKind.Water, true); // Central decorative fountain pool
            map.Spawns["downtown_center"] = new GridCoord(15, 15);

            // 1. Convenience & Lifestyle Shop (ENTERABLE -> ShopInterior!)
            map.FillRect(6, 20, 6, 6, TileKind.Pavement, false);
            PlaceBuilding(map, "shop", "Vào Cửa hàng Tiện lợi", "ShopInterior", "inside_door", true,
                "Assets/_Life/Art/Prototype/Buildings/bldg_shop.png", 7, 21, 4, 4, new GridCoord(9, 20));
            map.Spawns["shop_door"] = new GridCoord(9, 19);

            // 2. Workplace / Career Hub (ENTERABLE -> WorkplaceInterior!)
            map.FillRect(22, 20, 6, 6, TileKind.Pavement, false);
            PlaceBuilding(map, "workplace", "Vào Trung tâm Việc làm", "WorkplaceInterior", "inside_door", true,
                "Assets/_Life/Art/Prototype/Buildings/bldg_workplace.png", 23, 21, 4, 4, new GridCoord(25, 20));
            map.Spawns["workplace_door"] = new GridCoord(25, 19);

            // 3. Weekend Market & Health Clinic landmarks
            map.FillRect(6, 10, 6, 6, TileKind.Pavement, false);
            PlaceBuilding(map, "market", "Chợ Cuối tuần Phố Mới", "Downtown", "downtown_center", false,
                "Assets/_Life/Art/Prototype/Buildings/bldg_market.png", 7, 11, 4, 4, new GridCoord(9, 10));

            map.FillRect(22, 10, 6, 6, TileKind.Pavement, false);
            PlaceBuilding(map, "clinic", "Trạm Y tế & Chăm sóc Sức khỏe", "Downtown", "downtown_center", false,
                "Assets/_Life/Art/Prototype/Buildings/bldg_hospital.png", 23, 11, 4, 4, new GridCoord(25, 10));

            // District Road Gates
            AddRoadGate(map, "gate_to_neighborhood", "↑ Về Khu Dân Cư", "Neighborhood", "from_downtown", "neighborhood", new GridCoord(17, 32), new GridCoord(17, 31));
            map.Spawns["from_neighborhood"] = new GridCoord(17, 30);

            AddRoadGate(map, "gate_to_campus", "Sang Khu Học Xá →", "Campus", "from_downtown", "campus", new GridCoord(32, 17), new GridCoord(31, 17));
            map.Spawns["from_campus"] = new GridCoord(30, 17);

            AddPlazaProps(map, 12, 22, 14, 21);
            ScatterGrassTrees(map, new GridCoord[]
            {
                new GridCoord(5, 6), new GridCoord(11, 6), new GridCoord(26, 6),
                new GridCoord(30, 10), new GridCoord(30, 26), new GridCoord(5, 29),
                new GridCoord(11, 30), new GridCoord(26, 30)
            });

            return map;
        }

        // =====================================================================
        // 5 ENTERABLE 2.5D BUILDING INTERIORS (each with standing walls & furniture!)
        // =====================================================================
        public static IsometricGridMap CreateHomeInterior()
        {
            IsometricGridMap map = CreateRoomBase("home", "home", "Neighborhood", "home_door", "Ra Khu Dân Cư", "neighborhood");
            PlaceProp(map, "Rug", "Assets/_Life/Art/Prototype/Props/prop_rug.png", new GridCoord(6, 5), false, -350);
            PlaceProp(map, "StudyDesk", "Assets/_Life/Art/Prototype/Props/prop_desk.png", new GridCoord(2, 9), true, 500);
            PlaceProp(map, "Bookshelf", "Assets/_Life/Art/Prototype/Props/prop_bookshelf.png", new GridCoord(4, 9), true, 500);
            PlaceProp(map, "CozyBed", "Assets/_Life/Art/Prototype/Props/prop_bed.png", new GridCoord(8, 9), true, 500);
            PlaceProp(map, "Lamp", "Assets/_Life/Art/Prototype/Props/prop_lamp.png", new GridCoord(9, 7), true, 500);
            // In-room interactive activity station at study desk
            map.Portals.Add(new MapPortal
            {
                PortalId = "station_home_act", Label = "Nghỉ ngơi & Tự học tại nhà",
                TargetSceneId = "Home", TargetSpawnId = "inside_door", LocationId = "home", IsSceneTransition = false,
                Position = new GridCoord(3, 8), EntryStandPosition = new GridCoord(3, 8)
            });
            return map;
        }

        public static IsometricGridMap CreateSchoolInterior()
        {
            IsometricGridMap map = CreateRoomBase("school_interior", "school", "Campus", "school_door", "Ra Khu Học Xá", "campus");
            PlaceProp(map, "Rug", "Assets/_Life/Art/Prototype/Props/prop_rug.png", new GridCoord(6, 8), false, -350);
            PlaceProp(map, "TeacherDesk", "Assets/_Life/Art/Prototype/Props/prop_desk.png", new GridCoord(6, 9), true, 500);
            PlaceProp(map, "StudentDesk1", "Assets/_Life/Art/Prototype/Props/prop_desk.png", new GridCoord(3, 6), true, 500);
            PlaceProp(map, "StudentDesk2", "Assets/_Life/Art/Prototype/Props/prop_desk.png", new GridCoord(8, 6), true, 500);
            PlaceProp(map, "Bookshelf", "Assets/_Life/Art/Prototype/Props/prop_bookshelf.png", new GridCoord(9, 9), true, 500);
            map.Portals.Add(new MapPortal
            {
                PortalId = "station_school_act", Label = "Học tập & CLB Trường học",
                TargetSceneId = "SchoolInterior", TargetSpawnId = "inside_door", LocationId = "school", IsSceneTransition = false,
                Position = new GridCoord(6, 7), EntryStandPosition = new GridCoord(6, 7)
            });
            return map;
        }

        public static IsometricGridMap CreateLibraryInterior()
        {
            IsometricGridMap map = CreateRoomBase("library_interior", "library", "Campus", "library_door", "Ra Khu Học Xá", "campus");
            PlaceProp(map, "Rug", "Assets/_Life/Art/Prototype/Props/prop_rug.png", new GridCoord(6, 5), false, -350);
            PlaceProp(map, "Shelf1", "Assets/_Life/Art/Prototype/Props/prop_bookshelf.png", new GridCoord(2, 9), true, 500);
            PlaceProp(map, "Shelf2", "Assets/_Life/Art/Prototype/Props/prop_bookshelf.png", new GridCoord(4, 9), true, 500);
            PlaceProp(map, "Shelf3", "Assets/_Life/Art/Prototype/Props/prop_bookshelf.png", new GridCoord(8, 9), true, 500);
            PlaceProp(map, "ReadingDesk", "Assets/_Life/Art/Prototype/Props/prop_desk.png", new GridCoord(6, 6), true, 500);
            map.Portals.Add(new MapPortal
            {
                PortalId = "station_library_act", Label = "Đọc sách & Hỏi Cô Lan",
                TargetSceneId = "LibraryInterior", TargetSpawnId = "inside_door", LocationId = "library", IsSceneTransition = false,
                Position = new GridCoord(6, 5), EntryStandPosition = new GridCoord(6, 5)
            });
            return map;
        }

        public static IsometricGridMap CreateShopInterior()
        {
            IsometricGridMap map = CreateRoomBase("shop_interior", "shop", "Downtown", "shop_door", "Ra Trung Tâm Thương Mại", "downtown");
            PlaceProp(map, "Rug", "Assets/_Life/Art/Prototype/Props/prop_rug.png", new GridCoord(6, 3), false, -350);
            PlaceProp(map, "Counter", "Assets/_Life/Art/Prototype/Props/prop_desk.png", new GridCoord(6, 9), true, 500);
            PlaceProp(map, "Display1", "Assets/_Life/Art/Prototype/Props/prop_bookshelf.png", new GridCoord(2, 7), true, 500);
            PlaceProp(map, "Display2", "Assets/_Life/Art/Prototype/Props/prop_bookshelf.png", new GridCoord(9, 7), true, 500);
            map.Portals.Add(new MapPortal
            {
                PortalId = "station_shop_act", Label = "Mở Quầy Cửa hàng & Mua sắm",
                TargetSceneId = "ShopInterior", TargetSpawnId = "inside_door", LocationId = "shop", IsSceneTransition = false,
                Position = new GridCoord(6, 8), EntryStandPosition = new GridCoord(6, 8)
            });
            return map;
        }

        public static IsometricGridMap CreateWorkplaceInterior()
        {
            IsometricGridMap map = CreateRoomBase("workplace_interior", "workplace", "Downtown", "workplace_door", "Ra Trung Tâm Thương Mại", "downtown");
            PlaceProp(map, "Rug", "Assets/_Life/Art/Prototype/Props/prop_rug.png", new GridCoord(6, 5), false, -350);
            PlaceProp(map, "Workstation1", "Assets/_Life/Art/Prototype/Props/prop_desk.png", new GridCoord(3, 9), true, 500);
            PlaceProp(map, "Workstation2", "Assets/_Life/Art/Prototype/Props/prop_desk.png", new GridCoord(8, 9), true, 500);
            PlaceProp(map, "MeetingDesk", "Assets/_Life/Art/Prototype/Props/prop_desk.png", new GridCoord(6, 6), true, 500);
            map.Portals.Add(new MapPortal
            {
                PortalId = "station_workplace_act", Label = "Hồ sơ Nghề nghiệp & Dự án",
                TargetSceneId = "WorkplaceInterior", TargetSpawnId = "inside_door", LocationId = "workplace", IsSceneTransition = false,
                Position = new GridCoord(6, 5), EntryStandPosition = new GridCoord(6, 5)
            });
            return map;
        }

        private static IsometricGridMap CreateRoomBase(string mapId, string theme, string exitScene, string exitSpawn, string exitLabel, string exitLocId)
        {
            IsometricGridMap map = new IsometricGridMap(mapId, 12, 12);
            map.InteriorTheme = theme;
            map.FillRect(0, 0, 12, 12, TileKind.Wall, true);
            map.FillRect(1, 1, 10, 10, TileKind.FloorWood, false);
            map.Spawns["inside_door"] = new GridCoord(6, 2);
            map.Portals.Add(new MapPortal
            {
                PortalId = "portal_exit_" + mapId,
                Label = exitLabel,
                TargetSceneId = exitScene,
                TargetSpawnId = exitSpawn,
                LocationId = exitLocId,
                IsSceneTransition = true,
                Position = new GridCoord(6, 1),
                EntryStandPosition = new GridCoord(6, 2)
            });
            return map;
        }

        private static void AddBorderTrees(IsometricGridMap map)
        {
            for (int i = 0; i < map.Width; i++)
            {
                map.SetTile(i, 0, TileKind.TreeObstacle, true);
                map.SetTile(i, map.Height - 1, TileKind.TreeObstacle, true);
            }
            for (int j = 0; j < map.Height; j++)
            {
                map.SetTile(0, j, TileKind.TreeObstacle, true);
                map.SetTile(map.Width - 1, j, TileKind.TreeObstacle, true);
            }
        }

        private static void AddRoadGate(IsometricGridMap map, string id, string label, string targetScene, string targetSpawn, string targetLocId, GridCoord pos, GridCoord standPos)
        {
            map.SetTile(pos.X, pos.Y, TileKind.Road, false);
            map.SetTile(standPos.X, standPos.Y, TileKind.Road, false);
            map.Portals.Add(new MapPortal
            {
                PortalId = id,
                Label = label,
                TargetSceneId = targetScene,
                TargetSpawnId = targetSpawn,
                LocationId = targetLocId,
                IsSceneTransition = true,
                Position = pos,
                EntryStandPosition = standPos
            });
        }

        private static void AddPlazaProps(IsometricGridMap map, int xL, int xR, int yB, int yT)
        {
            PlaceProp(map, "Lamp", "Assets/_Life/Art/Prototype/Props/prop_lamp.png", new GridCoord(xL, yB), true, 500);
            PlaceProp(map, "Lamp", "Assets/_Life/Art/Prototype/Props/prop_lamp.png", new GridCoord(xR, yB), true, 500);
            PlaceProp(map, "Lamp", "Assets/_Life/Art/Prototype/Props/prop_lamp.png", new GridCoord(xL, yT), true, 500);
            PlaceProp(map, "Lamp", "Assets/_Life/Art/Prototype/Props/prop_lamp.png", new GridCoord(xR, yT), true, 500);
            PlaceProp(map, "Bench", "Assets/_Life/Art/Prototype/Props/prop_bench.png", new GridCoord(xL + 2, yT - 1), true, 500);
            PlaceProp(map, "Bench", "Assets/_Life/Art/Prototype/Props/prop_bench.png", new GridCoord(xR - 2, yT - 1), true, 500);
            PlaceProp(map, "Flower", "Assets/_Life/Art/Prototype/Props/prop_flowerbed.png", new GridCoord(xL + 2, yB), true, 495);
            PlaceProp(map, "Flower", "Assets/_Life/Art/Prototype/Props/prop_flowerbed.png", new GridCoord(xR - 2, yB), true, 495);
        }

        private static void ScatterGrassTrees(IsometricGridMap map, GridCoord[] coords)
        {
            for (int i = 0; i < coords.Length; i++)
            {
                if (map.IsWalkable(coords[i]) && map.GetTile(coords[i].X, coords[i].Y) == TileKind.Grass)
                {
                    map.SetTile(coords[i].X, coords[i].Y, TileKind.TreeObstacle, true);
                }
            }
        }

        private static void PlaceBuilding(
            IsometricGridMap map,
            string locationId,
            string label,
            string targetSceneId,
            string targetSpawnId,
            bool isSceneTransition,
            string spritePath,
            int x0, int y0, int w, int h,
            GridCoord doorPos)
        {
            map.FillRect(x0, y0, w, h, TileKind.BuildingFootprint, true);
            map.SetTile(doorPos.X, doorPos.Y, TileKind.Pavement, false);
            map.Buildings.Add(new MapBuildingPlacement
            {
                LocationId = locationId,
                Label = label,
                SpritePath = spritePath,
                OriginX = x0,
                OriginY = y0,
                Width = w,
                Height = h
            });
            map.Portals.Add(new MapPortal
            {
                PortalId = "portal_" + locationId,
                Label = label,
                TargetSceneId = targetSceneId,
                TargetSpawnId = targetSpawnId,
                LocationId = locationId,
                IsSceneTransition = isSceneTransition,
                Position = doorPos,
                EntryStandPosition = doorPos
            });
        }

        private static void PlaceProp(IsometricGridMap map, string name, string spritePath, GridCoord pos, bool blocked, int sortOffset)
        {
            if (blocked) map.SetBlocked(pos.X, pos.Y, true);
            map.Props.Add(new MapPropPlacement
            {
                Name = name,
                SpritePath = spritePath,
                Position = pos,
                IsBlocked = blocked,
                CustomSortOffset = sortOffset
            });
        }
    }

    public static class AStarPathfinder
    {
        private static readonly GridCoord[] Directions = new GridCoord[]
        {
            new GridCoord(0, 1), new GridCoord(1, 0),
            new GridCoord(0, -1), new GridCoord(-1, 0)
        };

        public static List<GridCoord> FindPath(IsometricGridMap map, GridCoord start, GridCoord goal, bool allowNearestWalkable)
        {
            List<GridCoord> empty = new List<GridCoord>();
            if (map == null || !map.IsWalkable(start)) return empty;

            GridCoord actualGoal = goal;
            if (!map.IsWalkable(actualGoal))
            {
                if (!allowNearestWalkable) return empty;
                GridCoord? nearest = FindNearestWalkable(map, goal, 5);
                if (!nearest.HasValue) return empty;
                actualGoal = nearest.Value;
            }

            if (start == actualGoal) return new List<GridCoord> { start };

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

                if (current == actualGoal) return ReconstructPath(cameFrom, current);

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
                        if (!open.Contains(next)) open.Add(next);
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

            for (int b = 0; b < map.Buildings.Count; b++)
            {
                MapBuildingPlacement bp = map.Buildings[b];
                for (int y = bp.OriginY; y < bp.OriginY + bp.Height; y++)
                {
                    for (int x = bp.OriginX; x < bp.OriginX + bp.Width; x++)
                    {
                        if (map.IsWalkable(x, y))
                        {
                            unreachablePortals.Add("UNBLOCKED_BUILDING_TILE:" + bp.LocationId + "@" + x + "," + y);
                        }
                    }
                }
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
                    if (map.IsWalkable(nxt) && visited.Add(nxt)) queue.Enqueue(nxt);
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
