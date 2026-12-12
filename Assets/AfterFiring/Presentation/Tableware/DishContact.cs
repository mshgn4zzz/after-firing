using System;
using AfterFiring.Application;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AfterFiring.Presentation
{
    [DisallowMultipleComponent]
    public class DishContact : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler,
        IInitializePotentialDragHandler
    {
        private RectTransform _dish;
        private Vector2 _position;
        private Camera _camera;
        private int _pointer;
        private bool _isHeld;

        public event Action<StudioAction> Requested;

        private void OnDisable()
        {
            _isHeld = false;
        }

        public void SetUp(RectTransform dish)
        {
            _dish = dish;
        }

        public void FollowWheel()
        {
            if (_isHeld)
            {
                Send(StudioCommand.DishMove);
            }
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_isHeld || eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            _pointer = eventData.pointerId;
            _isHeld = true;
            Send(eventData, StudioCommand.DishPress);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_isHeld && _pointer == eventData.pointerId)
            {
                Send(eventData, StudioCommand.DishMove);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_isHeld && _pointer == eventData.pointerId)
            {
                _isHeld = false;
                Send(eventData, StudioCommand.DishRelease);
            }
        }

        private void Send(PointerEventData eventData, StudioCommand command)
        {
            _position = eventData.position;
            _camera = eventData.pressEventCamera;
            Send(command);
        }

        private void Send(StudioCommand command)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_dish, _position, _camera,
                out Vector2 position) == false)
            {
                _isHeld = false;
                Requested?.Invoke(new StudioAction(StudioCommand.CancelTouch));
                return;
            }

            Rect rect = _dish.rect;
            Vector2 point = (position - rect.center) * (2f / rect.width);
            Requested?.Invoke(new StudioAction(command, point.x, -point.y));
        }
    }
}
