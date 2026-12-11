using System;
using System.Collections.Generic;
using Life.Domain.World;
using UnityEngine;

namespace Life.UnityClient.World
{
    /// <summary>
    /// Holds the authoritative logical IsometricGridMap for the current scene (Neighborhood or Home)
    /// and resolves deterministic nearest interactables (portals & NPCs).
    /// </summary>
    public sealed class WorldMapController : MonoBehaviour
    {
        [SerializeField] private string _mapId = "neighborhood";

        public string MapId { get { return _mapId; } }
        public IsometricGridMap LogicalMap { get; private set; }

        private void Awake()
        {
            InitializeMap(_mapId);
        }

        public void InitializeMap(string mapId)
        {
            _mapId = string.IsNullOrEmpty(mapId) ? "neighborhood" : mapId;
            LogicalMap = string.Equals(_mapId, "home", StringComparison.Ordinal)
                ? IsometricGridMap.CreateHomeInterior()
                : IsometricGridMap.CreatePilotNeighborhood();
        }

        public GridCoord ResolveSpawn(string spawnId)
        {
            if (LogicalMap == null) InitializeMap(_mapId);
            GridCoord pos;
            if (!string.IsNullOrEmpty(spawnId) && LogicalMap.Spawns.TryGetValue(spawnId, out pos) && LogicalMap.IsWalkable(pos))
            {
                return pos;
            }
            foreach (KeyValuePair<string, GridCoord> kv in LogicalMap.Spawns)
            {
                if (LogicalMap.IsWalkable(kv.Value)) return kv.Value;
            }
            return new GridCoord(2, 2);
        }

        public MapPortal FindNearestPortal(GridCoord playerPos, int maxManhattanDistance)
        {
            if (LogicalMap == null) return null;
            MapPortal best = null;
            int bestDist = int.MaxValue;
            for (int i = 0; i < LogicalMap.Portals.Count; i++)
            {
                MapPortal p = LogicalMap.Portals[i];
                int d = playerPos.ManhattanDistance(p.Position);
                if (d <= maxManhattanDistance)
                {
                    if (d < bestDist || (d == bestDist && best != null && string.CompareOrdinal(p.PortalId, best.PortalId) < 0))
                    {
                        bestDist = d;
                        best = p;
                    }
                }
            }
            return best;
        }
    }
}
