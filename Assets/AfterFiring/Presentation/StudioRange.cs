using System;
using AfterFiring.Application;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AfterFiring.Presentation
{
    [DisallowMultipleComponent]
    public class StudioRange : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const float ApproachSpeed = 18f;

        private RectTransform _rail;
        private RectTransform _bar;
        private RectTransform _thumb;
        private float _value;
        private float _displayValue;
        private int _pointerId;
        private bool _isHeld;

        public event Action<StudioAction> Requested;

        private void Update()
        {
            if (_rail == null)
            {
                return;
            }

            _displayValue = Mathf.Lerp(_displayValue, _value, 1f - Mathf.Exp(-Time.deltaTime * ApproachSpeed));
            float length = _rail.rect.width;
            _bar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, length * _displayValue);
            _thumb.anchoredPosition = new Vector2(length * _displayValue, 0f);
        }

        private void OnDisable()
        {
            _isHeld = false;
        }

        public void SetUp(RectTransform rail, RectTransform bar, RectTransform thumb)
        {
            _rail = rail;
            _bar = bar;
            _thumb = thumb;
        }

        public void SetValue(float value)
        {
            _value = Mathf.Clamp01(value);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_isHeld || eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            _isHeld = true;
            _pointerId = eventData.pointerId;
            eventData.useDragThreshold = false;
            RequestValue(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_isHeld && _pointerId == eventData.pointerId)
            {
                RequestValue(eventData);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_pointerId == eventData.pointerId)
            {
                _isHeld = false;
            }
        }

        private void RequestValue(PointerEventData eventData)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_rail, eventData.position,
                    eventData.pressEventCamera, out Vector2 position) == false)
            {
                return;
            }

            float value = Mathf.InverseLerp(_rail.rect.xMin, _rail.rect.xMax, position.x);
            Requested?.Invoke(new StudioAction(StudioCommand.SetSpin, value));
        }
    }
}
