using Life.UnityClient.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Life.UnityClient.World
{
    /// <summary>
    /// Smooth orthographic follow camera with viewport-aware map bounds clamping so outdoor maps
    /// NEVER expose empty background void around the edges on ultrawide Android screens (20:9 / 16:9).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class IsometricCameraController : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private float _smoothTime = 0.14f;
        [SerializeField] private float _minOrthoSize = 2.8f;
        [SerializeField] private float _maxOrthoSize = 6.2f;
        [SerializeField] private float _defaultOrthoSize = 4.2f;
        [SerializeField] private Vector2 _boundsMin = new Vector2(-14f, 4f);
        [SerializeField] private Vector2 _boundsMax = new Vector2(14f, 16f);
        [SerializeField] private bool _clampByViewport = true;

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
            float minX = _boundsMin.x;
            float maxX = _boundsMax.x;
            float minY = _boundsMin.y;
            float maxY = _boundsMax.y;

            if (_clampByViewport && _cam != null)
            {
                float halfH = _cam.orthographicSize;
                float halfW = halfH * _cam.aspect;
                float effMinX = minX + halfW;
                float effMaxX = maxX - halfW;
                float effMinY = minY + halfH;
                float effMaxY = maxY - halfH;

                float cx = (effMinX <= effMaxX) ? Mathf.Clamp(pos.x, effMinX, effMaxX) : ((minX + maxX) * 0.5f);
                float cy = (effMinY <= effMaxY) ? Mathf.Clamp(pos.y, effMinY, effMaxY) : ((minY + maxY) * 0.5f);
                return new Vector3(cx, cy, -10f);
            }

            return new Vector3(
                Mathf.Clamp(pos.x, minX, maxX),
                Mathf.Clamp(pos.y, minY, maxY),
                -10f);
        }
    }
}
