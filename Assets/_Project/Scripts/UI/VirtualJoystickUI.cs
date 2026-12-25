using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SurvivalTerminal.UI
{
    /// <summary>
    /// Multi-touch safe virtual thumbstick for Unity uGUI.
    /// Tracks a single pointerId so the player can drag with the left thumb
    /// while pressing action buttons simultaneously with the right thumb.
    /// </summary>
    public class VirtualJoystickUI : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField, Min(10f)] private float maxRadius = 64f;

        private int _activePointerId = int.MinValue;
        private Vector2 _value;

        public Vector2 Value => _value;
        public event Action<Vector2> OnValueChanged;

        public void Configure(RectTransform bg, RectTransform knob, float radius)
        {
            background = bg;
            handle = knob;
            maxRadius = Mathf.Max(10f, radius);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != int.MinValue)
            {
                return;
            }

            _activePointerId = eventData.pointerId;
            UpdateStick(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
            {
                return;
            }

            UpdateStick(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
            {
                return;
            }

            ResetStick();
        }

        private void OnDisable()
        {
            ResetStick();
        }

        private void UpdateStick(PointerEventData eventData)
        {
            RectTransform targetRect = background != null ? background : (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    targetRect,
                    eventData.position,
                    eventData.pressEventCamera,
                    out Vector2 localPoint))
            {
                return;
            }

            Vector2 normalized = localPoint / maxRadius;
            if (normalized.sqrMagnitude > 1f)
            {
                normalized.Normalize();
            }

            _value = normalized;
            if (handle != null)
            {
                handle.anchoredPosition = _value * maxRadius;
            }

            OnValueChanged?.Invoke(_value);
        }

        private void ResetStick()
        {
            _activePointerId = int.MinValue;
            _value = Vector2.zero;
            if (handle != null)
            {
                handle.anchoredPosition = Vector2.zero;
            }

            OnValueChanged?.Invoke(_value);
        }
    }
}
