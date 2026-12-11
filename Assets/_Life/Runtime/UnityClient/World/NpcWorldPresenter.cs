using System;
using System.Collections.Generic;
using Life.Domain.Commands;
using Life.Domain.Model;
using Life.Domain.World;
using Life.UnityClient.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Life.UnityClient.World
{
    public sealed class NpcWorldActor : MonoBehaviour
    {
        public string NpcId;
        public string NpcName;
        public string LocationId;
        public GridCoord AnchorGrid;
        public GridCoord GridPos;
        public SpriteRenderer BodyRenderer;
        public SortingGroup SortGroup;
        public CharacterSpriteAnimator Animator;

        private WorldMapController _map;
        private GridCoord _stepTarget;
        private Vector3 _stepStart;
        private Vector3 _stepEnd;
        private bool _isWalking;
        private float _stepT;
        private float _idleWait;
        private int _patrolCursor;
        private Vector2 _lastDir = new Vector2(1f, -0.5f);

        private static readonly GridCoord[] PatrolOffsets = new GridCoord[]
        {
            new GridCoord(0, 0), new GridCoord(1, 0), new GridCoord(1, 1), new GridCoord(0, 1), new GridCoord(-1, 0)
        };

        public void InitializeVisuals(WorldMapController map, GridCoord anchor, string sheetName)
        {
            _map = map;
            AnchorGrid = anchor;
            GridPos = anchor;
            _stepTarget = anchor;
            _isWalking = false;
            _idleWait = 1.4f + (Mathf.Abs(NpcId != null ? NpcId.Length : 1) % 4) * 0.7f;
            transform.position = IsometricCoordinateHelper.GridToWorld(anchor);

            if (Animator == null) Animator = GetComponent<CharacterSpriteAnimator>() ?? gameObject.AddComponent<CharacterSpriteAnimator>();
            Animator.Configure(BodyRenderer, sheetName);
            EnsureNameplate();
            UpdateSort();
        }

        private void EnsureNameplate()
        {
            if (transform.Find("Nameplate") != null) return;
            GameObject labelGo = new GameObject("Nameplate");
            labelGo.transform.SetParent(transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 1.48f, 0f);
            TextMeshPro tmp = labelGo.AddComponent<TextMeshPro>();
            TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts/LifeVietnameseFont");
            if (font != null) tmp.font = font;
            tmp.text = NpcName;
            tmp.fontSize = 2.6f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.15f, 0.20f, 0.27f, 0.95f);
            tmp.outlineWidth = 0.18f;
            tmp.outlineColor = new Color(0.98f, 0.96f, 0.92f, 0.95f);
            MeshRenderer mr = labelGo.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 1000;
        }

        private void Update()
        {
            if (_map == null || _map.LogicalMap == null) return;
            bool reduced = Bootstrapper.Instance != null && Bootstrapper.Instance.Settings != null && Bootstrapper.Instance.Settings.ReducedMotion;
            if (reduced)
            {
                if (Animator != null) Animator.SetMotion(false, _lastDir);
                return;
            }

            if (_isWalking)
            {
                _stepT += Time.deltaTime * 1.85f;
                if (_stepT >= 1f)
                {
                    transform.position = _stepEnd;
                    GridPos = _stepTarget;
                    _isWalking = false;
                    _stepT = 0f;
                    _idleWait = 2.6f + (_patrolCursor % 3) * 0.9f;
                }
                else
                {
                    transform.position = Vector3.Lerp(_stepStart, _stepEnd, _stepT);
                }
                UpdateSort();
            }
            else
            {
                _idleWait -= Time.deltaTime;
                if (_idleWait <= 0f)
                {
                    _patrolCursor = (_patrolCursor + 1) % PatrolOffsets.Length;
                    GridCoord candidate = new GridCoord(
                        AnchorGrid.X + PatrolOffsets[_patrolCursor].X,
                        AnchorGrid.Y + PatrolOffsets[_patrolCursor].Y);

                    if (candidate != GridPos && _map.LogicalMap.IsWalkable(candidate) && candidate.ManhattanDistance(GridPos) == 1)
                    {
                        _stepTarget = candidate;
                        _stepStart = IsometricCoordinateHelper.GridToWorld(GridPos);
                        _stepEnd = IsometricCoordinateHelper.GridToWorld(candidate);
                        Vector3 d = _stepEnd - _stepStart;
                        _lastDir = new Vector2(d.x, d.y);
                        _stepT = 0f;
                        _isWalking = true;
                    }
                    else
                    {
                        _idleWait = 1.8f;
                    }
                }
            }

            if (Animator != null) Animator.SetMotion(_isWalking, _lastDir);
        }

        private void UpdateSort()
        {
            int order = IsometricCoordinateHelper.ComputeSortingOrder(transform.position, 500);
            if (SortGroup != null) SortGroup.sortingOrder = order;
            else if (BodyRenderer != null) BodyRenderer.sortingOrder = order;
        }
    }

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
                if (!_spawned.TryGetValue(npc.Id, out actor) || actor == null)
                {
                    actor = CreateActorObject(npc);
                    _spawned[npc.Id] = actor;
                }

                actor.gameObject.SetActive(visibleHere);
                if (visibleHere)
                {
                    GridCoord target = ResolveNpcGridSpot(npc, i);
                    actor.LocationId = npc.CurrentLocationId;
                    string sheet = ResolveNpcSheet(npc, i);
                    actor.InitializeVisuals(_worldMap, target, sheet);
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
                GridCoord[] homeSpots = new GridCoord[] { new GridCoord(5, 5), new GridCoord(7, 6), new GridCoord(4, 6) };
                return homeSpots[index % homeSpots.Length];
            }

            GridCoord spot;
            switch (npc.CurrentLocationId)
            {
                case "school": spot = new GridCoord(30, 20 + (index % 3)); break;
                case "library": spot = new GridCoord(25 + (index % 3), 30); break;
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
