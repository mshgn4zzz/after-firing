using System;
using AfterFiring.Application;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AfterFiring.Presentation
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(KilnDial))]
    public class WheelDialInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const float CenterRadius = 0.145f;
        private const float StopTolerance = 20f;

        private RectTransform _dial;
        private int _pointerId;
        private float _angle;
        private bool _isHeld;
        private bool _isTracking;

        public event Action<StudioAction> Requested;

        private void Awake()
        {
            _dial = GetComponent<RectTransform>();
        }

        private void OnDisable()
        {
            _isHeld = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_isHeld || eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            _pointerId = eventData.pointerId;
            _isHeld = true;
            _isTracking = false;
            eventData.useDragThreshold = false;
            ReadAngle(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_isHeld && _pointerId == eventData.pointerId)
            {
                ReadAngle(eventData);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_pointerId == eventData.pointerId)
            {
                _isHeld = false;
            }
        }

        private void ReadAngle(PointerEventData eventData)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_dial, eventData.position,
                    eventData.pressEventCamera, out Vector2 position) == false)
            {
                return;
            }

            float radius = _dial.rect.width * CenterRadius;

            if (position.sqrMagnitude < radius * radius)
            {
                return;
            }

            float angle = Mathf.Atan2(position.x, position.y) * Mathf.Rad2Deg;

            if (_isTracking)
            {
                angle = _angle + Mathf.DeltaAngle(_angle, angle);
            }
            else if (angle < KilnDial.StartAngle - StopTolerance || angle > KilnDial.EndAngle + StopTolerance)
            {
                return;
            }

            _isTracking = true;
            _angle = Mathf.Clamp(angle, KilnDial.StartAngle, KilnDial.EndAngle);
            float level = Mathf.InverseLerp(KilnDial.StartAngle, KilnDial.EndAngle, _angle);
            Requested?.Invoke(new StudioAction(StudioCommand.SetSpin, Mathf.Round(level * 100f) / 100f));
        }
    }
}
