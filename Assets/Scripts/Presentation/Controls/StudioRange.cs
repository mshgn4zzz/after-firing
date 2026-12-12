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

        [SerializeField] private RectTransform _rail;
        [SerializeField] private RectTransform _bar;
        [SerializeField] private StudioCommand _command;
        [SerializeField] private RectTransform _thumb;

        private float _value;
        private float _displayValue = -1f;
        private int _pointerId;
        private bool _isHeld;

        public event Action<StudioAction> Requested;

        private void Update()
        {
            if (_rail == null)
            {
                return;
            }

            if (Mathf.Abs(_displayValue - _value) < 0.001f)
            {
                return;
            }

            float blend = 1f - Mathf.Exp(-Time.unscaledDeltaTime * ApproachSpeed);
            SetDisplay(Mathf.Lerp(Mathf.Max(0f, _displayValue), _value, blend));
        }

        private void OnDisable()
        {
            _isHeld = false;
        }

        public void SetUp(RectTransform rail, RectTransform bar, StudioCommand command, RectTransform thumb)
        {
            if (command != StudioCommand.SetMusic && command != StudioCommand.SetEffects)
            {
                throw new ArgumentOutOfRangeException(nameof(command));
            }

            _rail = rail;
            _bar = bar;
            _command = command;
            _thumb = thumb;
        }

        public void SetValue(float value)
        {
            _value = Mathf.Clamp01(value);

            if (_isHeld || _displayValue < 0f)
            {
                SetDisplay(_value);
            }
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
            if (_isHeld == false || _pointerId != eventData.pointerId)
            {
                return;
            }

            RequestValue(eventData);
            _isHeld = false;
            StudioCommand commit = StudioCommand.CommitMusic;

            if (_command == StudioCommand.SetEffects)
            {
                commit = StudioCommand.CommitEffects;
            }

            Requested?.Invoke(new StudioAction(commit));
        }

        private void SetDisplay(float value)
        {
            _displayValue = value;
            _bar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, _rail.rect.width * _displayValue);
            _thumb.anchoredPosition = new Vector2(_rail.rect.width * _displayValue, 0f);
        }

        private void RequestValue(PointerEventData eventData)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_rail, eventData.position,
                    eventData.pressEventCamera, out Vector2 position) == false)
            {
                return;
            }

            float value = Mathf.InverseLerp(_rail.rect.xMin, _rail.rect.xMax, position.x);
            float level = Mathf.Round(value * 100f) / 100f;

            if (level != _value)
            {
                Requested?.Invoke(new StudioAction(_command, level));
            }
        }
    }
}
