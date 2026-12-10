using System;
using AfterFiring.Application;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AfterFiring.Presentation
{
    [DisallowMultipleComponent]
    public class StudioControl : MonoBehaviour, IPointerClickHandler, IPointerDownHandler,
        IPointerUpHandler, IPointerExitHandler, ISubmitHandler
    {
        private const float PressScale = 0.965f;
        private const float PressSpeed = 17f;

        private RectTransform _visual;
        private UnityEngine.UI.Image _hit;
        private StudioAction _action;
        private bool _isAvailable;
        private bool _isPressed;

        public event Action<StudioAction> Requested;

        private void Update()
        {
            if (_visual == null)
            {
                return;
            }

            float target = 1f;
            if (_isPressed)
            {
                target = PressScale;
            }

            float current = _visual.localScale.x;
            if (Mathf.Abs(current - target) < 0.001f)
            {
                return;
            }

            float response = 1f - Mathf.Exp(-Time.deltaTime * PressSpeed);
            float scale = Mathf.Lerp(current, target, response);
            _visual.localScale = Vector3.one * scale;
        }

        private void OnDisable()
        {
            _isPressed = false;
            if (_visual != null)
            {
                _visual.localScale = Vector3.one;
            }
        }

        public void SetUp(UnityEngine.UI.Image hit, RectTransform visual, StudioCommand command, float value = 0f)
        {
            _hit = hit;
            _visual = visual;
            _action = new StudioAction(command, value);
            SetAvailable(true);
        }

        public void SetAvailable(bool isAvailable)
        {
            _isAvailable = isAvailable;
            _hit.raycastTarget = isAvailable;
            if (isAvailable == false)
            {
                _isPressed = false;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                RequestAction();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _isPressed = _isAvailable && eventData.button == PointerEventData.InputButton.Left;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isPressed = false;
        }

        public void OnSubmit(BaseEventData eventData)
        {
            RequestAction();
        }

        private void RequestAction()
        {
            if (_isAvailable)
            {
                Requested?.Invoke(_action);
            }
        }
    }
}
