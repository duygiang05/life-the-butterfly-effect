using System;
using System.Collections.Generic;
using System.Threading;
using Life.Domain.World;
using Life.UnityClient.Core;
using Life.UnityClient.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Life.UnityClient.World
{
    /// <summary>
    /// 360-degree continuous floating-point Isometric Free-Roam controller (tọa độ lẻ tự do!).
    /// - Smooth analog joystick & keyboard movement in any 360° direction with foot-ellipse wall sliding
    /// - Continuous A* steering for Tap-to-Move (with exact EventSystem.RaycastAll UI protection)
    /// - Zero building/prop walk-through via 4-point isometric footprint validation against LogicalMap
    /// - Runs strictly on visualTime (Time.deltaTime) — NEVER mutates lifeTick, age, or money.
    /// </summary>
    public sealed class GridMovementController : MonoBehaviour
    {
        [SerializeField] private WorldMapController _worldMap;
        [SerializeField] private float _moveWorldSpeed = 3.55f;
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private SortingGroup _sortingGroup;
        [SerializeField] private CharacterSpriteAnimator _animator;

        private VirtualJoystick _joystick;
        private GridCoord _currentGrid;
        private Vector3 _worldPos;
        private Vector2 _currentVelocity;
        private readonly Queue<Vector3> _waypointQueue = new Queue<Vector3>();
        private bool _inputBlockedByModal;
        private float _gateCooldown;
        private bool _isTransitioningGate;

        private GameObject _targetRingGo;
        private SpriteRenderer _targetRingSr;
        private Vector2 _lastMoveWorldDir = new Vector2(1f, -0.5f);
        private static readonly List<RaycastResult> _uiHits = new List<RaycastResult>(16);

        // Foot collision ellipse radii in 2:1 isometric world units (strictly prevents building/prop clipping)
        private const float FootRadiusX = 0.24f;
        private const float FootRadiusY = 0.12f;

        public GridCoord CurrentGrid { get { return _currentGrid; } }
        public bool IsMoving { get { return _currentVelocity.sqrMagnitude > 0.04f || _waypointQueue.Count > 0; } }

        public void BindDependencies(WorldMapController map, VirtualJoystick joystick)
        {
            _worldMap = map;
            _joystick = joystick;
        }

        public void SetModalBlocked(bool blocked)
        {
            _inputBlockedByModal = blocked;
            if (blocked)
            {
                _waypointQueue.Clear();
                _currentVelocity = Vector2.zero;
                HideTargetRing();
            }
        }

        private void Start()
        {
            if (_worldMap == null) _worldMap = FindFirstObjectByType<WorldMapController>();
            if (_joystick == null) _joystick = FindFirstObjectByType<VirtualJoystick>();
            if (_spriteRenderer == null) _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (_sortingGroup == null) _sortingGroup = GetComponent<SortingGroup>();
            if (_animator == null) _animator = GetComponent<CharacterSpriteAnimator>() ?? gameObject.AddComponent<CharacterSpriteAnimator>();
            _animator.Configure(_spriteRenderer, "char_player_sheet");

            _gateCooldown = 1.6f;
            CreateTargetRing();
            PlaceAtInitialSpawn();
        }

        private void CreateTargetRing()
        {
            Sprite ringSprite = Resources.Load<Sprite>("UI/fx_target_ring");
            if (ringSprite == null) return;
            _targetRingGo = new GameObject("TapTargetRing");
            _targetRingSr = _targetRingGo.AddComponent<SpriteRenderer>();
            _targetRingSr.sprite = ringSprite;
            _targetRingSr.sortingOrder = -400;
            _targetRingGo.SetActive(false);
        }

        private void ShowTargetRing(Vector3 worldPos)
        {
            if (_targetRingGo == null) return;
            _targetRingGo.transform.position = worldPos;
            _targetRingGo.SetActive(true);
        }

        private void HideTargetRing()
        {
            if (_targetRingGo != null) _targetRingGo.SetActive(false);
        }

        public void PlaceAtInitialSpawn()
        {
            if (_worldMap == null) return;
            string spawnId = null;
            if (Bootstrapper.Instance != null)
            {
                spawnId = Bootstrapper.Instance.PendingSpawnId;
                Bootstrapper.Instance.PendingSpawnId = null;
                if (string.IsNullOrEmpty(spawnId) && Bootstrapper.Instance.CurrentSnapshot != null)
                {
                    var pres = Bootstrapper.Instance.CurrentSnapshot.State.Presentation;
                    if (pres != null && pres.LocationId == _worldMap.MapId && _worldMap.LogicalMap.IsWalkable(pres.GridX, pres.GridY))
                    {
                        TeleportToGrid(new GridCoord(pres.GridX, pres.GridY));
                        return;
                    }
                    spawnId = pres != null ? pres.SpawnId : null;
                }
            }

            TeleportToGrid(_worldMap.ResolveSpawn(spawnId));
        }

        public void TeleportToGrid(GridCoord coord)
        {
            _currentGrid = coord;
            _worldPos = IsometricCoordinateHelper.GridToWorld(coord);
            _currentVelocity = Vector2.zero;
            _waypointQueue.Clear();
            HideTargetRing();
            transform.position = _worldPos;
            UpdateDepthSorting();
        }

        public bool NavigateTo(GridCoord goal)
        {
            return NavigateToWorld(IsometricCoordinateHelper.GridToWorld(goal));
        }

        public bool NavigateToWorld(Vector3 exactWorldGoal)
        {
            if (_worldMap == null || _worldMap.LogicalMap == null) return false;
            GridCoord goalGrid = IsometricCoordinateHelper.WorldToGrid(exactWorldGoal);
            List<GridCoord> path = AStarPathfinder.FindPath(_worldMap.LogicalMap, _currentGrid, goalGrid, true);
            _waypointQueue.Clear();

            if (path.Count == 0)
            {
                HideTargetRing();
                return false;
            }

            // Convert grid waypoints to continuous world points; final point uses exact tapped floating coordinate if walkable!
            for (int i = 1; i < path.Count; i++)
            {
                if (i == path.Count - 1 && IsFootprintWalkable(exactWorldGoal))
                {
                    _waypointQueue.Enqueue(exactWorldGoal);
                }
                else
                {
                    _waypointQueue.Enqueue(IsometricCoordinateHelper.GridToWorld(path[i]));
                }
            }

            if (_waypointQueue.Count == 0 && IsFootprintWalkable(exactWorldGoal))
            {
                _waypointQueue.Enqueue(exactWorldGoal);
            }

            if (_waypointQueue.Count > 0)
            {
                Vector3 finalPt = IsFootprintWalkable(exactWorldGoal)
                    ? exactWorldGoal
                    : IsometricCoordinateHelper.GridToWorld(path[path.Count - 1]);
                ShowTargetRing(finalPt);
            }
            else
            {
                HideTargetRing();
            }
            return true;
        }

        private void Update()
        {
            if (_worldMap == null || _worldMap.LogicalMap == null) return;
            if (_gateCooldown > 0f) _gateCooldown -= Time.deltaTime;

            Vector2 desiredVelocity = Vector2.zero;

            if (!_inputBlockedByModal && !_isTransitioningGate)
            {
                Vector2 moveInput = ReadDirectionalInput();
                if (moveInput.sqrMagnitude > 0.04f)
                {
                    // 360-degree continuous analog movement in screen/world space (tọa độ lẻ tự do!)
                    _waypointQueue.Clear();
                    HideTargetRing();
                    desiredVelocity = moveInput * _moveWorldSpeed;
                }
                else
                {
                    HandleTapToMoveInput();
                    if (_waypointQueue.Count > 0)
                    {
                        Vector3 wp = _waypointQueue.Peek();
                        Vector2 delta = new Vector2(wp.x - _worldPos.x, wp.y - _worldPos.y);
                        float dist = delta.magnitude;
                        if (dist <= 0.14f)
                        {
                            _waypointQueue.Dequeue();
                            if (_waypointQueue.Count == 0) HideTargetRing();
                        }
                        else
                        {
                            desiredVelocity = (delta / dist) * _moveWorldSpeed;
                        }
                    }
                }
            }

            // Smooth acceleration & crisp stopping
            float accel = desiredVelocity.sqrMagnitude > 0.01f ? 18f : 22f;
            _currentVelocity = Vector2.Lerp(_currentVelocity, desiredVelocity, Mathf.Clamp01(Time.deltaTime * accel));
            if (_currentVelocity.sqrMagnitude < 0.002f) _currentVelocity = Vector2.zero;

            if (_currentVelocity.sqrMagnitude > 0.002f)
            {
                Vector2 step = _currentVelocity * Time.deltaTime;
                ApplyContinuousSlideMovement(step);
                _lastMoveWorldDir = _currentVelocity.normalized;
            }

            if (_targetRingGo != null && _targetRingGo.activeSelf)
            {
                float pulse = 0.92f + Mathf.Sin(Time.time * 6f) * 0.10f;
                _targetRingGo.transform.localScale = Vector3.one * pulse;
            }

            if (_animator != null)
            {
                _animator.SetMotion(_currentVelocity.sqrMagnitude > 0.05f, _lastMoveWorldDir);
            }
            UpdateDepthSorting();
            CheckAutoRoadGateTransition();
        }

        private void ApplyContinuousSlideMovement(Vector2 delta)
        {
            Vector3 candidateFull = new Vector3(_worldPos.x + delta.x, _worldPos.y + delta.y, 0f);
            if (IsFootprintWalkable(candidateFull))
            {
                _worldPos = candidateFull;
            }
            else
            {
                // Independent X / Y axis sliding along isometric walls & buildings!
                Vector3 candX = new Vector3(_worldPos.x + delta.x, _worldPos.y, 0f);
                if (Mathf.Abs(delta.x) > 0.0001f && IsFootprintWalkable(candX))
                {
                    _worldPos = candX;
                }
                Vector3 candY = new Vector3(_worldPos.x, _worldPos.y + delta.y, 0f);
                if (Mathf.Abs(delta.y) > 0.0001f && IsFootprintWalkable(candY))
                {
                    _worldPos = candY;
                }
            }

            transform.position = _worldPos;
            GridCoord newGrid = IsometricCoordinateHelper.WorldToGrid(_worldPos);
            if (newGrid != _currentGrid && _worldMap.LogicalMap.IsWalkable(newGrid))
            {
                _currentGrid = newGrid;
                NotifyPresentationPosition();
            }
        }

        private bool IsFootprintWalkable(Vector3 pos)
        {
            IsometricGridMap map = _worldMap.LogicalMap;
            if (!map.IsWalkable(IsometricCoordinateHelper.WorldToGrid(pos))) return false;
            if (!map.IsWalkable(IsometricCoordinateHelper.WorldToGrid(new Vector3(pos.x + FootRadiusX, pos.y, 0f)))) return false;
            if (!map.IsWalkable(IsometricCoordinateHelper.WorldToGrid(new Vector3(pos.x - FootRadiusX, pos.y, 0f)))) return false;
            if (!map.IsWalkable(IsometricCoordinateHelper.WorldToGrid(new Vector3(pos.x, pos.y + FootRadiusY, 0f)))) return false;
            if (!map.IsWalkable(IsometricCoordinateHelper.WorldToGrid(new Vector3(pos.x, pos.y - FootRadiusY, 0f)))) return false;
            return true;
        }

        private async void CheckAutoRoadGateTransition()
        {
            if (_gateCooldown > 0f || _isTransitioningGate || _inputBlockedByModal) return;
            if (Bootstrapper.Instance == null || Bootstrapper.Instance.Router == null || Bootstrapper.Instance.Router.IsTransitioning) return;

            MapPortal near = _worldMap.FindNearestPortal(_currentGrid, 1);
            if (near != null && near.IsSceneTransition && near.PortalId != null && near.PortalId.StartsWith("gate_", StringComparison.Ordinal))
            {
                _isTransitioningGate = true;
                _waypointQueue.Clear();
                _currentVelocity = Vector2.zero;
                await Bootstrapper.Instance.SavePresentationAsync(near.LocationId, near.TargetSpawnId, near.EntryStandPosition.X, near.EntryStandPosition.Y);
                await Bootstrapper.Instance.Router.LoadSceneAsync(near.TargetSceneId, near.TargetSpawnId, CancellationToken.None);
            }
        }

        private Vector2 ReadDirectionalInput()
        {
            Vector2 dir = Vector2.zero;
            if (_joystick != null && _joystick.Direction.sqrMagnitude > 0.04f)
            {
                dir = _joystick.Direction;
            }
            else if (Keyboard.current != null)
            {
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) dir.y += 1f;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) dir.y -= 1f;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) dir.x += 1f;
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) dir.x -= 1f;
            }
            return dir.sqrMagnitude > 1f ? dir.normalized : dir;
        }

        private void HandleTapToMoveInput()
        {
            if (Bootstrapper.Instance != null && Bootstrapper.Instance.Settings != null && !Bootstrapper.Instance.Settings.TapToMoveEnabled)
            {
                return;
            }
            if (_joystick != null && _joystick.Direction.sqrMagnitude > 0.04f) return;

            bool tapped = false;
            Vector2 screenPos = Vector2.zero;

            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                tapped = true;
                screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
            }
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                tapped = true;
                screenPos = Mouse.current.position.ReadValue();
            }

            if (!tapped) return;
            if (IsScreenPointOverUi(screenPos)) return;

            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
            world.z = 0f;
            GridCoord clicked = IsometricCoordinateHelper.WorldToGrid(world);
            if (_worldMap.LogicalMap.InBounds(clicked))
            {
                NavigateToWorld(world);
            }
        }

        private static bool IsScreenPointOverUi(Vector2 screenPos)
        {
            if (EventSystem.current == null) return false;
            PointerEventData ped = new PointerEventData(EventSystem.current) { position = screenPos };
            _uiHits.Clear();
            EventSystem.current.RaycastAll(ped, _uiHits);
            for (int i = 0; i < _uiHits.Count; i++)
            {
                if (_uiHits[i].gameObject != null && _uiHits[i].gameObject.activeInHierarchy)
                {
                    return true;
                }
            }
            return false;
        }

        private void UpdateDepthSorting()
        {
            int order = IsometricCoordinateHelper.ComputeSortingOrder(transform.position, 500);
            if (_sortingGroup != null) _sortingGroup.sortingOrder = order;
            else if (_spriteRenderer != null) _spriteRenderer.sortingOrder = order;
        }

        private void NotifyPresentationPosition()
        {
            if (Bootstrapper.Instance != null && Bootstrapper.Instance.CurrentSnapshot != null && Bootstrapper.Instance.CurrentSnapshot.State != null)
            {
                var p = Bootstrapper.Instance.CurrentSnapshot.State.Presentation;
                p.LocationId = _worldMap.MapId;
                p.GridX = _currentGrid.X;
                p.GridY = _currentGrid.Y;
            }
        }
    }
}
