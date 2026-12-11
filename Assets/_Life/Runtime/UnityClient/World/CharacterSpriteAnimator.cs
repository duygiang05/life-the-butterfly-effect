using Life.UnityClient.Core;
using UnityEngine;

namespace Life.UnityClient.World
{
    /// <summary>
    /// 4-directional isometric character walk/idle animator using sliced 4x4 sprite sheets
    /// (rows: 0=SE, 1=SW, 2=NE, 3=NW; cols: 0..3 stride frames) plus footstep dust puffs.
    /// Runs purely on visualTime (Time.deltaTime).
    /// </summary>
    public sealed class CharacterSpriteAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private string _sheetResourceName = "char_player_sheet";
        [SerializeField] private float _walkFps = 8.5f;

        private Sprite[,] _frames; // [4 dirs, 4 cols]
        private Sprite _dustSprite;
        private int _facingDir;    // 0=SE, 1=SW, 2=NE, 3=NW
        private float _animTimer;
        private int _lastStepFrame = -1;
        private bool _isWalking;
        private Vector3 _baseLocalScale = Vector3.one;

        public void Configure(SpriteRenderer renderer, string sheetResourceName)
        {
            _renderer = renderer;
            _sheetResourceName = sheetResourceName;
            LoadSheet();
        }

        private void Awake()
        {
            if (_renderer == null) _renderer = GetComponentInChildren<SpriteRenderer>();
            if (_renderer != null) _baseLocalScale = _renderer.transform.localScale;
            LoadSheet();
        }

        public void LoadSheet()
        {
            _dustSprite = Resources.Load<Sprite>("UI/fx_dust_puff");
            if (string.IsNullOrEmpty(_sheetResourceName)) return;

            Sprite[] all = Resources.LoadAll<Sprite>("Characters/" + _sheetResourceName);
            if (all != null && all.Length >= 16)
            {
                _frames = new Sprite[4, 4];
                for (int i = 0; i < all.Length; i++)
                {
                    // Sub-sprites named "d{row}_f{col}"
                    string n = all[i].name;
                    int dIdx = n.IndexOf("_f");
                    if (n.StartsWith("d") && dIdx > 1)
                    {
                        int r, c;
                        if (int.TryParse(n.Substring(1, dIdx - 1), out r) &&
                            int.TryParse(n.Substring(dIdx + 2), out c) &&
                            r >= 0 && r < 4 && c >= 0 && c < 4)
                        {
                            _frames[r, c] = all[i];
                        }
                    }
                }
                ApplyFrame(0);
            }
        }

        public void SetMotion(bool isWalking, Vector2 worldMoveDelta)
        {
            _isWalking = isWalking;
            if (worldMoveDelta.sqrMagnitude > 0.0001f)
            {
                // Map world movement vector to isometric 4-way facing:
                // (+X, -Y) => SE (0); (-X, -Y) => SW (1); (+X, +Y) => NE (2); (-X, +Y) => NW (3)
                if (worldMoveDelta.y <= 0f)
                {
                    _facingDir = worldMoveDelta.x >= 0f ? 0 : 1;
                }
                else
                {
                    _facingDir = worldMoveDelta.x >= 0f ? 2 : 3;
                }
            }
        }

        public void FaceTowards(Vector3 targetWorldPos)
        {
            Vector3 d = targetWorldPos - transform.position;
            SetMotion(false, new Vector2(d.x, d.y));
        }

        private void Update()
        {
            if (_renderer == null) return;
            bool reduced = Bootstrapper.Instance != null && Bootstrapper.Instance.Settings != null && Bootstrapper.Instance.Settings.ReducedMotion;

            if (_isWalking && !reduced)
            {
                _animTimer += Time.deltaTime * _walkFps;
                int frameIdx = ((int)_animTimer) % 4;
                ApplyFrame(frameIdx);

                // Subtle squash/stretch step bounce
                float bounce = (frameIdx == 1 || frameIdx == 3) ? 1.03f : 0.99f;
                _renderer.transform.localScale = new Vector3(_baseLocalScale.x / bounce, _baseLocalScale.y * bounce, _baseLocalScale.z);

                // Spawn soft footstep dust on foot-plant frames (1 and 3)
                if ((frameIdx == 1 || frameIdx == 3) && frameIdx != _lastStepFrame)
                {
                    _lastStepFrame = frameIdx;
                    SpawnDustPuff();
                }
            }
            else
            {
                _animTimer += Time.deltaTime * 2.2f;
                _lastStepFrame = -1;
                ApplyFrame(0);
                // Gentle idle breathing
                if (!reduced)
                {
                    float breathe = 1f + Mathf.Sin(_animTimer) * 0.018f;
                    _renderer.transform.localScale = new Vector3(_baseLocalScale.x, _baseLocalScale.y * breathe, _baseLocalScale.z);
                }
                else
                {
                    _renderer.transform.localScale = _baseLocalScale;
                }
            }
        }

        private void ApplyFrame(int col)
        {
            if (_frames == null || _renderer == null) return;
            Sprite s = _frames[_facingDir, col % 4];
            if (s != null)
            {
                _renderer.sprite = s;
                _renderer.flipX = false; // Directional sheet already faces exact SE/SW/NE/NW
            }
        }

        private void SpawnDustPuff()
        {
            if (_dustSprite == null) return;
            GameObject puff = new GameObject("StepDust");
            puff.transform.position = transform.position + new Vector3(0f, -0.02f, 0f);
            SpriteRenderer sr = puff.AddComponent<SpriteRenderer>();
            sr.sprite = _dustSprite;
            sr.sortingOrder = IsometricCoordinateHelper.ComputeSortingOrder(transform.position, 490);
            sr.color = new Color(1f, 1f, 1f, 0.72f);
            puff.AddComponent<TransientFxPuff>();
        }
    }

    public sealed class TransientFxPuff : MonoBehaviour
    {
        private float _life;
        private const float Duration = 0.32f;
        private SpriteRenderer _sr;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            transform.localScale = Vector3.one * 0.45f;
        }

        private void Update()
        {
            _life += Time.deltaTime;
            float t = Mathf.Clamp01(_life / Duration);
            transform.localScale = Vector3.one * Mathf.Lerp(0.45f, 0.92f, t);
            transform.position += new Vector3(0f, Time.deltaTime * 0.28f, 0f);
            if (_sr != null)
            {
                Color c = _sr.color;
                c.a = Mathf.Lerp(0.72f, 0f, t);
                _sr.color = c;
            }
            if (_life >= Duration)
            {
                Destroy(gameObject);
            }
        }
    }
}
