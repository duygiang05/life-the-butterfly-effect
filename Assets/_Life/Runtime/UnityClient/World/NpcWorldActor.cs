using Life.Domain.World;
using Life.UnityClient.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Life.UnityClient.World
{
    /// <summary>
    /// Dedicated MonoBehaviour file for NpcBase.prefab (ensures clean Unity GUID/script binding on IL2CPP).
    /// Animates gentle strolling patrols purely on visualTime without mutating domain state.
    /// </summary>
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
        private bool _initialized;

        private static readonly GridCoord[] PatrolOffsets = new GridCoord[]
        {
            new GridCoord(0, 0), new GridCoord(1, 0), new GridCoord(1, 1), new GridCoord(0, 1), new GridCoord(-1, 0)
        };

        public void InitializeVisuals(WorldMapController map, GridCoord anchor, string sheetName, bool forceResetPosition)
        {
            _map = map;
            if (!_initialized || forceResetPosition || AnchorGrid != anchor)
            {
                AnchorGrid = anchor;
                GridPos = anchor;
                _stepTarget = anchor;
                _isWalking = false;
                _idleWait = 1.4f + (Mathf.Abs(NpcId != null ? NpcId.Length : 1) % 4) * 0.7f;
                transform.position = IsometricCoordinateHelper.GridToWorld(anchor);
            }

            if (Animator == null) Animator = GetComponent<CharacterSpriteAnimator>() ?? gameObject.AddComponent<CharacterSpriteAnimator>();
            if (!_initialized)
            {
                Animator.Configure(BodyRenderer, sheetName);
            }
            EnsureNameplate();
            UpdateSort();
            _initialized = true;
        }

        private void EnsureNameplate()
        {
            Transform existing = transform.Find("Nameplate");
            if (existing != null)
            {
                TextMeshPro oldTmp = existing.GetComponent<TextMeshPro>();
                if (oldTmp != null) oldTmp.text = NpcName;
                return;
            }
            GameObject labelGo = new GameObject("Nameplate");
            labelGo.transform.SetParent(transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 1.68f, 0f);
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
}
