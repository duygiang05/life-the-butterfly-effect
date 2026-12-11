using Life.UnityClient.Core;
using UnityEngine;

namespace Life.UnityClient.World
{
    /// <summary>
    /// Purely visual seasonal ambient palette controller (visualTime only — never alters simulation).
    /// Gently tints the camera backdrop across Q1 Xuân, Q2 Hạ, Q3 Thu, Q4 Đông for lively depth.
    /// </summary>
    public sealed class WorldAmbientController : MonoBehaviour
    {
        [SerializeField] private bool _isIndoor;
        private Camera _cam;
        private Color _targetColor;

        private static readonly Color SpringBg = new Color(0.79f, 0.89f, 0.83f, 1f);
        private static readonly Color SummerBg = new Color(0.75f, 0.87f, 0.92f, 1f);
        private static readonly Color AutumnBg = new Color(0.90f, 0.84f, 0.74f, 1f);
        private static readonly Color WinterBg = new Color(0.80f, 0.85f, 0.90f, 1f);
        private static readonly Color IndoorBg = new Color(0.18f, 0.15f, 0.13f, 1f);

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = Camera.main;
            _targetColor = _isIndoor ? IndoorBg : SpringBg;
        }

        private void OnEnable()
        {
            if (Bootstrapper.Instance != null)
            {
                Bootstrapper.Instance.SnapshotChanged += OnSnapshotChanged;
                if (Bootstrapper.Instance.CurrentSnapshot != null)
                {
                    ApplyQuarter(Bootstrapper.Instance.CurrentSnapshot.State.World.QuarterOfYear);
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

        private void OnSnapshotChanged(Life.Domain.Commands.GameSnapshot snapshot)
        {
            if (snapshot != null && snapshot.State != null)
            {
                ApplyQuarter(snapshot.State.World.QuarterOfYear);
            }
        }

        private void ApplyQuarter(int quarter)
        {
            if (_isIndoor)
            {
                _targetColor = IndoorBg;
                return;
            }
            switch (quarter)
            {
                case 1: _targetColor = SpringBg; break;
                case 2: _targetColor = SummerBg; break;
                case 3: _targetColor = AutumnBg; break;
                default: _targetColor = WinterBg; break;
            }
        }

        private void Update()
        {
            if (_cam == null) return;
            _cam.backgroundColor = Color.Lerp(_cam.backgroundColor, _targetColor, Time.deltaTime * 2.5f);
        }
    }
}
