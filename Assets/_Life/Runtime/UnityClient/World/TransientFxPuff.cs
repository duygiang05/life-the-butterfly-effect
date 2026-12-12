using UnityEngine;

namespace Life.UnityClient.World
{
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
