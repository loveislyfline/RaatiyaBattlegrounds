using UnityEngine;
using UnityEngine.EventSystems;

namespace Raatiya.UI
{
    /// <summary>
    /// Multi-touch safe virtual joystick for mobile landscape left thumb movement.
    /// Also works with mouse click-and-drag inside the Unity Editor.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField] private float handleRange = 1f;
        [SerializeField] private float deadZone = 0.08f;

        private Vector2 _direction;
        private int _activePointerId = -999;

        /// <summary>Normalized input direction in range [-1, 1] for X and Y.</summary>
        public Vector2 Direction => _direction;

        private void Awake()
        {
            if (background == null)
            {
                background = GetComponent<RectTransform>();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != -999) return;
            _activePointerId = eventData.pointerId;
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            if (background == null || handle == null) return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                background,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPoint))
            {
                Vector2 radius = background.sizeDelta * 0.5f;
                Vector2 raw = new Vector2(
                    radius.x > 0.01f ? localPoint.x / radius.x : 0f,
                    radius.y > 0.01f ? localPoint.y / radius.y : 0f
                );

                if (raw.magnitude > 1f)
                {
                    raw.Normalize();
                }

                _direction = raw.magnitude < deadZone ? Vector2.zero : raw;
                handle.anchoredPosition = _direction * (radius * handleRange);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            ResetJoystick();
        }

        private void OnDisable()
        {
            ResetJoystick();
        }

        public void ResetJoystick()
        {
            _activePointerId = -999;
            _direction = Vector2.zero;
            if (handle != null)
            {
                handle.anchoredPosition = Vector2.zero;
            }
        }

        public void ConfigureReferences(RectTransform bg, RectTransform thumb)
        {
            background = bg;
            handle = thumb;
        }
    }
}
