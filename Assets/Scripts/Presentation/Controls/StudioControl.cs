using System;
using AfterFiring.Application;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AfterFiring.Presentation
{
    [DisallowMultipleComponent]
    public class StudioControl : MonoBehaviour, IPointerClickHandler, IPointerDownHandler,
        IPointerUpHandler, IPointerExitHandler, ISubmitHandler
    {
        private const float PressScale = 0.965f;
        private const float PressSeconds = 0.095f;

        [SerializeField] private RectTransform _visual;
        [SerializeField] private UnityEngine.UI.Image _hit;
        [SerializeField] private StudioCommand _command;
        [SerializeField] private float _value;

        private bool _isAvailable = true;
        private Tween _motion;

        public event Action<StudioAction> Requested;

        private void OnDisable()
        {
            _motion?.Kill();

            if (_visual != null)
            {
                _visual.localScale = Vector3.one;
            }
        }

        public void SetUp(UnityEngine.UI.Image hit, RectTransform visual, StudioCommand command, float value = 0f)
        {
            _hit = hit;
            _visual = visual;
            _command = command;
            _value = value;
            SetAvailable(true);
        }

        public void SetAction(StudioCommand command, float value)
        {
            _command = command;
            _value = value;
        }

        public void SetAvailable(bool isAvailable)
        {
            _isAvailable = isAvailable;
            _hit.raycastTarget = isAvailable;

            if (isAvailable == false)
            {
                AnimatePress(1f);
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
            if (_isAvailable && eventData.button == PointerEventData.InputButton.Left)
            {
                AnimatePress(PressScale);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            AnimatePress(1f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            AnimatePress(1f);
        }

        public void OnSubmit(BaseEventData eventData)
        {
            RequestAction();
        }

        private void AnimatePress(float scale)
        {
            _motion?.Kill();

            if (gameObject.activeInHierarchy && Mathf.Abs(_visual.localScale.x - scale) > 0.001f)
            {
                _motion = _visual.DOScale(scale, PressSeconds).SetUpdate(true).SetEase(Ease.OutQuad);
            }
        }

        private void RequestAction()
        {
            if (_isAvailable)
            {
                Requested?.Invoke(new StudioAction(_command, _value));
            }
        }
    }
}
