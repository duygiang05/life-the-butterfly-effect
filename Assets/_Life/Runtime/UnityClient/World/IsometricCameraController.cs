using Life.UnityClient.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Life.UnityClient.World
{
    /// <summary>
    /// Smooth orthographic follow camera with zoom limits and map bounds clamping (GDD 8.2).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class IsometricCameraController : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private float _smoothTime = 0.18f;
        [SerializeField] private float _minOrthoSize = 3.2f;
        [SerializeField] private float _maxOrthoSize = 7.2f;
        [SerializeField] private float _defaultOrthoSize = 4.8f;
        [SerializeField] private Vector2 _boundsMin = new Vector2(-22f, -2f);
        [SerializeField] private Vector2 _boundsMax = new Vector2(22f, 22f);

        private Camera _cam;
        private Vector3 _velocity;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _cam.orthographic = true;
            _cam.orthographicSize = _defaultOrthoSize;
        }

        private void Start()
        {
            if (_target == null)
            {
                GridMovementController player = FindFirstObjectByType<GridMovementController>();
                if (player != null) _target = player.transform;
            }
            if (_target != null)
            {
                Vector3 snap = ClampPos(_target.position);
                transform.position = new Vector3(snap.x, snap.y, -10f);
            }
        }

        public void SetTarget(Transform target)
        {
            _target = target;
        }

        private void LateUpdate()
        {
            if (_target == null) return;

            HandleZoom();

            Vector3 desired = ClampPos(_target.position);
            desired.z = -10f;

            bool reduced = Bootstrapper.Instance != null && Bootstrapper.Instance.Settings != null && Bootstrapper.Instance.Settings.ReducedMotion;
            if (reduced)
            {
                transform.position = desired;
            }
            else
            {
                transform.position = Vector3.SmoothDamp(transform.position, desired, ref _velocity, _smoothTime);
            }
        }

        private void HandleZoom()
        {
            if (_cam == null || Mouse.current == null) return;
            float scroll = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                _cam.orthographicSize = Mathf.Clamp(_cam.orthographicSize - scroll * 0.0025f, _minOrthoSize, _maxOrthoSize);
            }
        }

        private Vector3 ClampPos(Vector3 pos)
        {
            return new Vector3(
                Mathf.Clamp(pos.x, _boundsMin.x, _boundsMax.x),
                Mathf.Clamp(pos.y, _boundsMin.y, _boundsMax.y),
                -10f);
        }
    }
}
