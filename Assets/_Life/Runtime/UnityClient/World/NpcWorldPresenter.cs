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
    public sealed class NpcWorldActor : MonoBehaviour
    {
        public string NpcId;
        public string NpcName;
        public string LocationId;
        public GridCoord GridPos;
        public SpriteRenderer BodyRenderer;
        public SortingGroup SortGroup;
    }

    /// <summary>
    /// Renders active Living NPCs in the scene from authoritative GameSnapshot.
    /// Does NOT run quarter AI in Update (GDD Section 8.2 / 11).
    /// </summary>
    public sealed class NpcWorldPresenter : MonoBehaviour
    {
        [SerializeField] private WorldMapController _worldMap;
        [SerializeField] private GameObject _npcPrefab;

        private readonly Dictionary<string, NpcWorldActor> _spawned = new Dictionary<string, NpcWorldActor>(StringComparer.Ordinal);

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
                bool visibleHere = !isHome && npc.IsActive;
                if (isHome)
                {
                    visibleHere = string.Equals(npc.CurrentLocationId, "home", StringComparison.Ordinal);
                }

                NpcWorldActor actor;
                if (!_spawned.TryGetValue(npc.Id, out actor) || actor == null)
                {
                    actor = CreateActorObject(npc);
                    _spawned[npc.Id] = actor;
                }

                actor.gameObject.SetActive(visibleHere);
                if (visibleHere)
                {
                    GridCoord target = ResolveNpcGridSpot(npc, i);
                    actor.GridPos = target;
                    actor.LocationId = npc.CurrentLocationId;
                    Vector3 worldPos = IsometricCoordinateHelper.GridToWorld(target);
                    actor.transform.position = worldPos;
                    int order = IsometricCoordinateHelper.ComputeSortingOrder(worldPos, 500);
                    if (actor.SortGroup != null) actor.SortGroup.sortingOrder = order;
                    else if (actor.BodyRenderer != null) actor.BodyRenderer.sortingOrder = order;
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
                GameObject vis = new GameObject("Sprite");
                vis.transform.SetParent(go.transform, false);
                vis.transform.localPosition = new Vector3(0f, 0.35f, 0f);
                vis.AddComponent<SpriteRenderer>();
                go.AddComponent<SortingGroup>();
            }
            go.name = "NPC_" + npc.Name + "_" + npc.Id;
            NpcWorldActor actor = go.GetComponent<NpcWorldActor>() ?? go.AddComponent<NpcWorldActor>();
            actor.NpcId = npc.Id;
            actor.NpcName = npc.Name;
            actor.BodyRenderer = go.GetComponentInChildren<SpriteRenderer>();
            actor.SortGroup = go.GetComponent<SortingGroup>();

            // Tint slightly by NPC role if sharing prototype sprite
            if (actor.BodyRenderer != null)
            {
                if (npc.Id == "npc_nam") actor.BodyRenderer.color = new Color(0.86f, 0.94f, 1.0f, 1f);
                else if (npc.Id == "npc_linh") actor.BodyRenderer.color = new Color(1.0f, 0.93f, 0.85f, 1f);
                else actor.BodyRenderer.color = new Color(0.92f, 1.0f, 0.92f, 1f);
            }
            return actor;
        }

        private GridCoord ResolveNpcGridSpot(NpcState npc, int index)
        {
            if (string.Equals(_worldMap.MapId, "home", StringComparison.Ordinal))
            {
                return new GridCoord(5 + (index % 3), 5);
            }

            switch (npc.CurrentLocationId)
            {
                case "school": return new GridCoord(30, 21 + (index % 2));
                case "library": return new GridCoord(25 + (index % 2), 30);
                case "park": return new GridCoord(15 + (index % 2), 32);
                case "shop": return new GridCoord(14, 9);
                case "workplace": return new GridCoord(26, 9);
                default: return new GridCoord(19 + (index % 3), 20);
            }
        }
    }
}
