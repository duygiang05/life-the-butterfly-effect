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
    /// Silky-smooth Isometric grid motor with 4-directional walking animation, tap-to-move destination ring,
    /// carry-over step interpolation (no pause between tiles), A* obstacle avoidance, and virtual joystick.
    /// Runs strictly on visualTime (Time.deltaTime) — NEVER alters lifeTick, age, or money.
    /// </summary>
    public sealed class GridMovementController : MonoBehaviour
    {
        [SerializeField] private WorldMapController _worldMap;
        [SerializeField] private float _moveCellsPerSecond = 4.4f;
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private SortingGroup _sortingGroup;
        [SerializeField] private CharacterSpriteAnimator _animator;

        private VirtualJoystick _joystick;
        private GridCoord _currentGrid;
        private GridCoord _targetGrid;
        private bool _isStepping;
        private float _stepProgress;
        private Vector3 _stepStartWorld;
        private Vector3 _stepEndWorld;
        private readonly Queue<GridCoord> _pathQueue = new Queue<GridCoord>();
        private bool _inputBlockedByModal;

        private GameObject _targetRingGo;
        private SpriteRenderer _targetRingSr;
        private Vector2 _lastMoveWorldDir = new Vector2(1f, -0.5f);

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

        private void ShowTargetRing(GridCoord coord)
        {
            if (_targetRingGo == null) return;
            _targetRingGo.transform.position = IsometricCoordinateHelper.GridToWorld(coord);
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
            _targetGrid = coord;
            _isStepping = false;
            _stepProgress = 0f;
            _pathQueue.Clear();
            HideTargetRing();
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
            if (path.Count > 1)
            {
                ShowTargetRing(path[path.Count - 1]);
            }
            else
            {
                HideTargetRing();
            }
            return path.Count > 0;
        }

        private void Update()
        {
            if (_worldMap == null || _worldMap.LogicalMap == null) return;

            Vector2 moveInput = Vector2.zero;
            if (!_inputBlockedByModal)
            {
                HandleTapToMoveInput();
                moveInput = ReadDirectionalInput();
                if (moveInput.sqrMagnitude > 0.10f)
                {
                    _pathQueue.Clear();
                    HideTargetRing();
                    if (!_isStepping)
                    {
                        TryStepByVector(moveInput, 0f);
                    }
                }
            }

            if (_isStepping)
            {
                _stepProgress += Time.deltaTime * _moveCellsPerSecond;
                if (_stepProgress >= 1f)
                {
                    float carryOver = _stepProgress - 1f;
                    transform.position = _stepEndWorld;
                    _currentGrid = _targetGrid;
                    _isStepping = false;
                    _stepProgress = 0f;
                    NotifyPresentationPosition();

                    // Seamless continuation into next waypoint or held joystick direction (eliminates step-stop hitch!)
                    if (_pathQueue.Count > 0)
                    {
                        GridCoord next = _pathQueue.Dequeue();
                        if (_worldMap.LogicalMap.IsWalkable(next))
                        {
                            BeginStep(next, Mathf.Clamp01(carryOver));
                        }
                        else
                        {
                            _pathQueue.Clear();
                            HideTargetRing();
                        }
                    }
                    else if (!_inputBlockedByModal && moveInput.sqrMagnitude > 0.10f)
                    {
                        TryStepByVector(moveInput, Mathf.Clamp01(carryOver));
                    }
                    else
                    {
                        HideTargetRing();
                    }
                }
                else
                {
                    transform.position = Vector3.Lerp(_stepStartWorld, _stepEndWorld, _stepProgress);
                }
            }
            else if (_pathQueue.Count > 0)
            {
                GridCoord next = _pathQueue.Dequeue();
                if (_worldMap.LogicalMap.IsWalkable(next))
                {
                    BeginStep(next, 0f);
                }
                else
                {
                    _pathQueue.Clear();
                    HideTargetRing();
                }
            }

            // Pulse destination ring while walking
            if (_targetRingGo != null && _targetRingGo.activeSelf)
            {
                float pulse = 0.92f + Mathf.Sin(Time.time * 6f) * 0.10f;
                _targetRingGo.transform.localScale = Vector3.one * pulse;
            }

            if (_animator != null)
            {
                _animator.SetMotion(IsMoving, _lastMoveWorldDir);
            }
            UpdateDepthSorting();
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
            if (_joystick != null && _joystick.Direction.sqrMagnitude > 0.02f)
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
            if (IsScreenPointOverUi(screenPos, pointerId))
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

        private static readonly List<RaycastResult> UiRaycastBuffer = new List<RaycastResult>(16);

        private static bool IsScreenPointOverUi(Vector2 screenPos, int pointerId)
        {
            EventSystem es = EventSystem.current;
            if (es == null) return false;
            if (es.IsPointerOverGameObject(pointerId) || es.IsPointerOverGameObject()) return true;

            PointerEventData ped = new PointerEventData(es) { position = screenPos };
            UiRaycastBuffer.Clear();
            es.RaycastAll(ped, UiRaycastBuffer);
            return UiRaycastBuffer.Count > 0;
        }

        private void TryStepByVector(Vector2 screenDir, float initialProgress)
        {
            float isoX = screenDir.x + screenDir.y;
            float isoY = screenDir.y - screenDir.x;

            GridCoord primary;
            GridCoord secondary;
            if (Mathf.Abs(isoX) >= Mathf.Abs(isoY))
            {
                primary = new GridCoord(_currentGrid.X + (isoX >= 0f ? 1 : -1), _currentGrid.Y);
                secondary = new GridCoord(_currentGrid.X, _currentGrid.Y + (isoY >= 0f ? 1 : -1));
            }
            else
            {
                primary = new GridCoord(_currentGrid.X, _currentGrid.Y + (isoY >= 0f ? 1 : -1));
                secondary = new GridCoord(_currentGrid.X + (isoX >= 0f ? 1 : -1), _currentGrid.Y);
            }

            // Corner slide helper: if primary tile is blocked, smoothly slide along secondary axis when angled!
            if (_worldMap.LogicalMap.IsWalkable(primary))
            {
                BeginStep(primary, initialProgress);
            }
            else if (Mathf.Abs(isoX) > 0.25f && Mathf.Abs(isoY) > 0.25f && _worldMap.LogicalMap.IsWalkable(secondary))
            {
                BeginStep(secondary, initialProgress);
            }
        }

        private void BeginStep(GridCoord next, float initialProgress)
        {
            _targetGrid = next;
            _isStepping = true;
            _stepProgress = initialProgress;
            _stepStartWorld = IsometricCoordinateHelper.GridToWorld(_currentGrid);
            _stepEndWorld = IsometricCoordinateHelper.GridToWorld(next);
            Vector3 delta = _stepEndWorld - _stepStartWorld;
            _lastMoveWorldDir = new Vector2(delta.x, delta.y);
            transform.position = Vector3.Lerp(_stepStartWorld, _stepEndWorld, _stepProgress);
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
