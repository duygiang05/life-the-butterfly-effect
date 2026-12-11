using System.Collections.Generic;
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
    /// Isometric grid motor using Unity Input System (WASD + tap-to-move) and VirtualJoystick.
    /// Runs strictly on visualTime (Time.deltaTime) — NEVER alters lifeTick, age, or money.
    /// </summary>
    public sealed class GridMovementController : MonoBehaviour
    {
        [SerializeField] private WorldMapController _worldMap;
        [SerializeField] private float _moveCellsPerSecond = 4.2f;
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private SortingGroup _sortingGroup;

        private VirtualJoystick _joystick;
        private GridCoord _currentGrid;
        private GridCoord _targetGrid;
        private bool _isStepping;
        private float _stepProgress;
        private Vector3 _stepStartWorld;
        private Vector3 _stepEndWorld;
        private readonly Queue<GridCoord> _pathQueue = new Queue<GridCoord>();
        private bool _inputBlockedByModal;
        private float _bobTimer;
        private Vector3 _spriteBaseLocalPos;

        public GridCoord CurrentGrid { get { return _currentGrid; } }
        public bool IsMoving { get { return _isStepping || _pathQueue.Count > 0; } }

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
                _pathQueue.Clear();
            }
        }

        private void Start()
        {
            if (_worldMap == null) _worldMap = FindFirstObjectByType<WorldMapController>();
            if (_joystick == null) _joystick = FindFirstObjectByType<VirtualJoystick>();
            if (_spriteRenderer == null) _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (_sortingGroup == null) _sortingGroup = GetComponent<SortingGroup>();
            if (_spriteRenderer != null) _spriteBaseLocalPos = _spriteRenderer.transform.localPosition;

            PlaceAtInitialSpawn();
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
            _targetGrid = coord;
            _isStepping = false;
            _stepProgress = 0f;
            _pathQueue.Clear();
            transform.position = IsometricCoordinateHelper.GridToWorld(coord);
            UpdateDepthSorting();
        }

        public bool NavigateTo(GridCoord goal)
        {
            if (_worldMap == null || _worldMap.LogicalMap == null) return false;
            GridCoord start = _isStepping ? _targetGrid : _currentGrid;
            List<GridCoord> path = AStarPathfinder.FindPath(_worldMap.LogicalMap, start, goal, true);
            _pathQueue.Clear();
            for (int i = 1; i < path.Count; i++)
            {
                _pathQueue.Enqueue(path[i]);
            }
            return path.Count > 0;
        }

        private void Update()
        {
            if (_worldMap == null || _worldMap.LogicalMap == null) return;

            if (!_inputBlockedByModal)
            {
                HandleTapToMoveInput();
                Vector2 moveInput = ReadDirectionalInput();
                if (moveInput.sqrMagnitude > 0.12f)
                {
                    // Manual directional input cancels active A* path (GDD 8.2)
                    _pathQueue.Clear();
                    if (!_isStepping)
                    {
                        TryStepByVector(moveInput);
                    }
                }
            }

            if (_isStepping)
            {
                _stepProgress += Time.deltaTime * _moveCellsPerSecond;
                if (_stepProgress >= 1f)
                {
                    transform.position = _stepEndWorld;
                    _currentGrid = _targetGrid;
                    _isStepping = false;
                    _stepProgress = 0f;
                    NotifyPresentationPosition();
                }
                else
                {
                    transform.position = Vector3.Lerp(_stepStartWorld, _stepEndWorld, _stepProgress);
                }
            }

            if (!_isStepping && _pathQueue.Count > 0)
            {
                GridCoord next = _pathQueue.Dequeue();
                if (_worldMap.LogicalMap.IsWalkable(next))
                {
                    BeginStep(next);
                }
                else
                {
                    _pathQueue.Clear();
                }
            }

            UpdateDepthSorting();
            UpdateCozyBob();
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

            bool tapped = false;
            Vector2 screenPos = Vector2.zero;
            int pointerId = -1;

            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                tapped = true;
                screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
                pointerId = Touchscreen.current.primaryTouch.touchId.ReadValue();
            }
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                tapped = true;
                screenPos = Mouse.current.position.ReadValue();
            }

            if (!tapped) return;
            if (EventSystem.current != null && (EventSystem.current.IsPointerOverGameObject(pointerId) || EventSystem.current.IsPointerOverGameObject()))
            {
                return;
            }

            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
            world.z = 0f;
            GridCoord clicked = IsometricCoordinateHelper.WorldToGrid(world);
            if (_worldMap.LogicalMap.InBounds(clicked))
            {
                NavigateTo(clicked);
            }
        }

        private void TryStepByVector(Vector2 screenDir)
        {
            // Map screen direction to isometric 4-way cardinal grid step
            // Screen +X/+Y -> +X grid; Screen -X/+Y -> +Y grid; Screen -X/-Y -> -X grid; Screen +X/-Y -> -Y grid
            float isoX = screenDir.x + screenDir.y;
            float isoY = screenDir.y - screenDir.x;

            GridCoord candidate;
            if (Mathf.Abs(isoX) >= Mathf.Abs(isoY))
            {
                candidate = new GridCoord(_currentGrid.X + (isoX >= 0f ? 1 : -1), _currentGrid.Y);
            }
            else
            {
                candidate = new GridCoord(_currentGrid.X, _currentGrid.Y + (isoY >= 0f ? 1 : -1));
            }

            if (_worldMap.LogicalMap.IsWalkable(candidate))
            {
                BeginStep(candidate);
            }
        }

        private void BeginStep(GridCoord next)
        {
            _targetGrid = next;
            _isStepping = true;
            _stepProgress = 0f;
            _stepStartWorld = transform.position;
            _stepEndWorld = IsometricCoordinateHelper.GridToWorld(next);

            if (_spriteRenderer != null)
            {
                float dx = _stepEndWorld.x - _stepStartWorld.x;
                if (Mathf.Abs(dx) > 0.01f)
                {
                    _spriteRenderer.flipX = dx < 0f;
                }
            }
        }

        private void UpdateDepthSorting()
        {
            int order = IsometricCoordinateHelper.ComputeSortingOrder(transform.position, 500);
            if (_sortingGroup != null) _sortingGroup.sortingOrder = order;
            else if (_spriteRenderer != null) _spriteRenderer.sortingOrder = order;
        }

        private void UpdateCozyBob()
        {
            if (_spriteRenderer == null) return;
            bool reduced = Bootstrapper.Instance != null && Bootstrapper.Instance.Settings != null && Bootstrapper.Instance.Settings.ReducedMotion;
            if (IsMoving && !reduced)
            {
                _bobTimer += Time.deltaTime * 11f;
                float bob = Mathf.Abs(Mathf.Sin(_bobTimer)) * 0.06f;
                _spriteRenderer.transform.localPosition = _spriteBaseLocalPos + new Vector3(0f, bob, 0f);
            }
            else
            {
                _bobTimer = 0f;
                _spriteRenderer.transform.localPosition = _spriteBaseLocalPos;
            }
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
