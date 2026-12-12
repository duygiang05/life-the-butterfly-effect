using System;
using System.Collections.Generic;
using Life.Domain.Commands;
using Life.Domain.Model;
using Life.Domain.World;
using Life.UnityClient.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Life.UnityClient.World
{
    /// <summary>
    /// Renders active Living NPCs in the scene with animated 4-directional strolls & nameplates.
    /// Does NOT run quarter domain AI in Update (GDD Section 8.2 / 11).
    /// </summary>
    public sealed class NpcWorldPresenter : MonoBehaviour
    {
        [SerializeField] private WorldMapController _worldMap;
        [SerializeField] private GameObject _npcPrefab;

        private readonly Dictionary<string, NpcWorldActor> _spawned = new Dictionary<string, NpcWorldActor>(StringComparer.Ordinal);
        private static readonly string[] NpcSheets = new string[]
        {
            "char_npc_nam_sheet", "char_npc_linh_sheet", "char_npc_colan_sheet",
            "char_npc_family_sheet", "char_npc_elder_sheet"
        };

        private void OnEnable()
        {
            if (Bootstrapper.Instance != null)
            {
                Bootstrapper.Instance.SnapshotChanged += OnSnapshotChanged;
                if (Bootstrapper.Instance.CurrentSnapshot != null)
                {
                    RefreshFromSnapshot(Bootstrapper.Instance.CurrentSnapshot);
                }
            }
        }

        private void OnDisable()
        {
            if (Bootstrapper.Instance != null)
            {
                Bootstrapper.Instance.SnapshotChanged -= OnSnapshotChanged;
            }
        }

        private void OnSnapshotChanged(GameSnapshot snapshot)
        {
            RefreshFromSnapshot(snapshot);
        }

        public void RefreshFromSnapshot(GameSnapshot snapshot)
        {
            if (snapshot == null || snapshot.State == null) return;
            if (_worldMap == null) _worldMap = FindFirstObjectByType<WorldMapController>();
            if (_worldMap == null) return;

            bool isHome = string.Equals(_worldMap.MapId, "home", StringComparison.Ordinal);
            List<NpcState> npcs = snapshot.State.Npcs;

            for (int i = 0; i < npcs.Count; i++)
            {
                NpcState npc = npcs[i];
                bool isHomeNpc = string.Equals(npc.CurrentLocationId, "home", StringComparison.Ordinal) ||
                                 string.Equals(npc.Role, "family", StringComparison.Ordinal);
                bool visibleHere = isHome ? (npc.IsActive && isHomeNpc) : (npc.IsActive && !isHomeNpc);

                NpcWorldActor actor;
                bool justCreated = false;
                if (!_spawned.TryGetValue(npc.Id, out actor) || actor == null)
                {
                    actor = CreateActorObject(npc);
                    _spawned[npc.Id] = actor;
                    justCreated = true;
                }

                actor.gameObject.SetActive(visibleHere);
                if (visibleHere)
                {
                    bool locationChanged = !string.Equals(actor.LocationId, npc.CurrentLocationId, StringComparison.Ordinal);
                    GridCoord target = ResolveNpcGridSpot(npc, i);
                    actor.LocationId = npc.CurrentLocationId;
                    string sheet = ResolveNpcSheet(npc, i);
                    actor.InitializeVisuals(_worldMap, target, sheet, justCreated || locationChanged);
                }
            }
        }

        public NpcWorldActor FindNearestNpc(GridCoord playerPos, int maxDistance)
        {
            NpcWorldActor best = null;
            int bestDist = int.MaxValue;
            foreach (KeyValuePair<string, NpcWorldActor> kv in _spawned)
            {
                NpcWorldActor actor = kv.Value;
                if (actor == null || !actor.gameObject.activeSelf) continue;
                int dist = playerPos.ManhattanDistance(actor.GridPos);
                if (dist <= maxDistance)
                {
                    if (dist < bestDist || (dist == bestDist && best != null && string.CompareOrdinal(actor.NpcId, best.NpcId) < 0))
                    {
                        bestDist = dist;
                        best = actor;
                    }
                }
            }
            return best;
        }

        private NpcWorldActor CreateActorObject(NpcState npc)
        {
            GameObject go;
            if (_npcPrefab != null)
            {
                go = Instantiate(_npcPrefab, transform);
            }
            else
            {
                go = new GameObject("NPC_" + npc.Id);
                go.transform.SetParent(transform, false);
                GameObject vis = new GameObject("Visual");
                vis.transform.SetParent(go.transform, false);
                vis.AddComponent<SpriteRenderer>();
                go.AddComponent<SortingGroup>();
            }
            go.name = "NPC_" + npc.Name + "_" + npc.Id;
            NpcWorldActor actor = go.GetComponent<NpcWorldActor>() ?? go.AddComponent<NpcWorldActor>();
            actor.NpcId = npc.Id;
            actor.NpcName = npc.Name;
            actor.BodyRenderer = go.GetComponentInChildren<SpriteRenderer>();
            actor.SortGroup = go.GetComponent<SortingGroup>();
            return actor;
        }

        private static string ResolveNpcSheet(NpcState npc, int idx)
        {
            if (npc.Role == "family" || npc.Id == "npc_me_hanh" || npc.Id == "npc_bo_tuan") return "char_npc_family_sheet";
            if (npc.Id == "npc_chu_tung" || npc.Id == "npc_ba_ngoc" || npc.AgeYears >= 50) return "char_npc_elder_sheet";
            if (npc.Id == "npc_nam" || npc.Id == "npc_khanh" || npc.Id == "npc_anh_minh") return "char_npc_nam_sheet";
            if (npc.Id == "npc_linh" || npc.Id == "npc_thao" || npc.Id == "npc_chi_mai") return "char_npc_linh_sheet";
            if (npc.Id == "npc_colan" || npc.Id == "npc_thay_hung") return "char_npc_colan_sheet";
            return NpcSheets[idx % NpcSheets.Length];
        }

        private GridCoord ResolveNpcGridSpot(NpcState npc, int index)
        {
            if (string.Equals(_worldMap.MapId, "home", StringComparison.Ordinal))
            {
                GridCoord[] homeSpots = new GridCoord[] { new GridCoord(5, 5), new GridCoord(7, 6), new GridCoord(4, 6), new GridCoord(8, 5) };
                return homeSpots[index % homeSpots.Length];
            }

            GridCoord spot;
            switch (npc.CurrentLocationId)
            {
                case "school": spot = new GridCoord(30, 20 + (index % 3)); break;
                case "library": spot = new GridCoord(25 + (index % 3), 31); break;
                case "park": spot = new GridCoord(15 + (index % 3), 31); break;
                case "shop": spot = new GridCoord(13 + (index % 3), 9); break;
                case "workplace": spot = new GridCoord(25 + (index % 3), 9); break;
                default: spot = new GridCoord(18 + (index % 5), 19 + (index % 3)); break;
            }

            if (!_worldMap.LogicalMap.IsWalkable(spot))
            {
                GridCoord? nearest = AStarPathfinder.FindNearestWalkable(_worldMap.LogicalMap, spot, 4);
                if (nearest.HasValue) return nearest.Value;
            }
            return spot;
        }
    }
}
