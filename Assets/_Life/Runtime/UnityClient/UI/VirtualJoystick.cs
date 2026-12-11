using UnityEngine;
using UnityEngine.EventSystems;

namespace Life.UnityClient.UI
{
    /// <summary>
    /// Touch-friendly virtual thumbstick for Android landscape gameplay (GDD Section 8.2 / 9).
    /// </summary>
    public sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform _background;
        [SerializeField] private RectTransform _handle;
        [SerializeField] private float _maxRadius = 64f;

        public Vector2 Direction { get; private set; }

        public void Configure(RectTransform background, RectTransform handle, float maxRadius)
        {
            _background = background;
            _handle = handle;
            _maxRadius = maxRadius;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_background == null) return;
            Vector2 localPos;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_background, eventData.position, eventData.pressEventCamera, out localPos))
            {
                Vector2 clamped = Vector2.ClampMagnitude(localPos, _maxRadius);
                if (_handle != null) _handle.anchoredPosition = clamped;
                Direction = _maxRadius > 0.01f ? (clamped / _maxRadius) : Vector2.zero;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Direction = Vector2.zero;
            if (_handle != null) _handle.anchoredPosition = Vector2.zero;
        }

        private void OnDisable()
        {
            Direction = Vector2.zero;
            if (_handle != null) _handle.anchoredPosition = Vector2.zero;
        }
    }
}
