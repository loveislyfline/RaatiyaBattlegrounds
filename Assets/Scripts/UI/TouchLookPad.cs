using UnityEngine;
using UnityEngine.EventSystems;
using Raatiya.Player;

namespace Raatiya.UI
{
    /// <summary>
    /// Transparent touch pad covering the right side of the landscape screen.
    /// Dragging rotates the TPP camera smoothly without blocking the left joystick
    /// or the action buttons layered above it.
    /// </summary>
    public class TouchLookPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private MobileInput mobileInput;
        private int _activePointerId = -999;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != -999) return;
            _activePointerId = eventData.pointerId;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            if (mobileInput != null)
            {
                mobileInput.AddLookDelta(eventData.delta);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            _activePointerId = -999;
        }

        private void OnDisable()
        {
            _activePointerId = -999;
        }

        public void ConfigureReferences(MobileInput inputRef)
        {
            mobileInput = inputRef;
        }
    }
}
