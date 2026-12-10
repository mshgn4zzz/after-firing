using System.Collections.Generic;
using AfterFiring.Application;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AfterFiring.StudioUnity
{
    public partial class StudioSurface
    {
        private const int RingSegments = 36;
        private const float BrushRadius = 0.064f;

        private readonly List<RaycastResult> _uiHits = new List<RaycastResult>();
        private readonly Vector3[] _ringPoints = new Vector3[RingSegments];
        private PointerEventData _pointer;
        private bool _wasPressed;
        private bool _startedOnUi;

        private void UpdateBrush(float seconds)
        {
            if (TryReadPointer(out Vector2 position, out bool isPressed, out bool isTouch) == false)
            {
                _wasPressed = false;
                HideBrush();
                return;
            }

            if (isPressed && _wasPressed == false)
            {
                _startedOnUi = IsOverUi(position);
            }

            _wasPressed = isPressed;
            if (_frame.Phase != StudioPhase.Painting || _session == null
                || (isPressed && _startedOnUi) || (isTouch && isPressed == false))
            {
                HideBrush();
                return;
            }

            Physics.SyncTransforms();
            Ray ray = _camera.ScreenPointToRay(position);
            if (_clayCollider.Raycast(ray, out RaycastHit hit, 30f) == false || hit.textureCoord2.x < 0.99f)
            {
                HideBrush();
                return;
            }

            UpdateRing(hit.point, hit.normal, isPressed);
            _sound.SetBrushContact(isPressed);
            if (isPressed)
            {
                Vector2 uv = hit.textureCoord;
                _session.Paint(uv.x, uv.y, seconds);
            }
        }

        private static bool TryReadPointer(out Vector2 position, out bool isPressed, out bool isTouch)
        {
            Touchscreen touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed)
            {
                position = touch.primaryTouch.position.ReadValue();
                isPressed = true;
                isTouch = true;
                return true;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                position = mouse.position.ReadValue();
                isPressed = mouse.leftButton.isPressed;
                isTouch = false;
                return true;
            }

            position = Vector2.zero;
            isPressed = false;
            isTouch = touch != null;
            return false;
        }

        private bool IsOverUi(Vector2 position)
        {
            EventSystem events = EventSystem.current;
            if (events == null)
            {
                return false;
            }

            if (_pointer == null)
            {
                _pointer = new PointerEventData(events);
            }

            _pointer.Reset();
            _pointer.position = position;
            events.RaycastAll(_pointer, _uiHits);
            return _uiHits.Count > 0;
        }

        private void UpdateRing(Vector3 center, Vector3 normal, bool isPressed)
        {
            Vector3 tangent = Vector3.Cross(normal, Vector3.up).normalized;
            Vector3 perpendicular = Vector3.Cross(normal, tangent);
            float radius = BrushRadius;
            if (isPressed)
            {
                radius *= 0.8f;
            }

            for (int index = 0; index < _ringPoints.Length; index++)
            {
                float angle = 2f * Mathf.PI * index / RingSegments;
                Vector3 edge = tangent * Mathf.Cos(angle) + perpendicular * Mathf.Sin(angle);
                _ringPoints[index] = center + normal * 0.016f + edge * radius;
            }

            _brushRing.startColor = BrushColor(_frame.GlazeIndex, isPressed);
            _brushRing.endColor = _brushRing.startColor;
            _brushRing.enabled = true;
            _brushRing.SetPositions(_ringPoints);
        }

        private void HideBrush()
        {
            _brushRing.enabled = false;
            _sound.SetBrushContact(false);
        }

        private static Color BrushColor(int glaze, bool isPressed)
        {
            if (isPressed)
            {
                return new Color32(255, 247, 235, 238);
            }

            switch (glaze)
            {
                case 1:
                    return new Color32(146, 86, 45, 205);

                case 2:
                    return new Color32(31, 101, 90, 205);

                default:
                    return new Color32(98, 56, 128, 205);
            }
        }
    }
}
