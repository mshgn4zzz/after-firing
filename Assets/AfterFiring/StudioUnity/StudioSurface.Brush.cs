using System.Collections.Generic;
using AfterFiring.Application;
using AfterFiring.Art;
using AfterFiring.Domain;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AfterFiring.StudioUnity
{
    public partial class StudioSurface
    {
        private const int RingSegments = 36;
        private const float BrushRadius = 0.064f;
        private const float DeckRadius = 1.45f;
        private const float DegreesPerWidth = 165f;
        private const string StrokeOutline = "_STROKE_OUTLINE";

        private readonly int _strokeUv = Shader.PropertyToID("_StrokeUV");
        private readonly int _strokeTint = Shader.PropertyToID("_StrokeTint");
        private readonly List<RaycastResult> _uiHits = new List<RaycastResult>();
        private readonly Vector3[] _ringPoints = new Vector3[RingSegments];
        private PointerEventData _pointer;
        private bool _isHeld;
        private bool _isBlockedUntilRelease;
        private bool _isUiGesture;
        private bool _isTurning;
        private bool _isOutlineVisible;
        private float _turningX;

        private void UpdateBrush(float seconds)
        {
            if (TryReadPointer(out Vector2 position, out bool isPressed, out bool isTouch) == false)
            {
                _session.EndStroke();
                _isHeld = false;
                _isTurning = false;
                _isBlockedUntilRelease = false;
                HideBrush();
                return;
            }

            if (isPressed == false)
            {
                _isBlockedUntilRelease = false;
                _session.EndStroke();
                _isTurning = false;
            }

            bool isPressStart = isPressed && _isHeld == false;

            if (isPressStart)
            {
                _isUiGesture = IsOverUi(position);
                _isTurning = false;
            }

            _isHeld = isPressed;

            if (_frame.Phase != StudioPhase.Painting
                || _isBlockedUntilRelease || (isPressed && _isUiGesture) || (isTouch && isPressed == false))
            {
                HideBrush();
                return;
            }

            if (_isTurning)
            {
                TurnByHand(position.x, seconds);
                return;
            }

            Physics.SyncTransforms();
            Ray ray = _camera.ScreenPointToRay(position);
            bool isPot = _clayCollider.Raycast(ray, out RaycastHit hit, 30f);

            if (isPot == false || hit.textureCoord2.x < 0.99f)
            {
                if (isPressStart && _frame.Spin01 <= WheelSpeed.StopThreshold && (isPot || IsOnDeck(position)))
                {
                    _isTurning = true;
                    _turningX = position.x;
                    _wheelRate = 0f;
                }

                _session.BreakContact();
                HideBrush();
                return;
            }

            UpdateRing(hit, isPressed);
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

            Pen pen = Pen.current;

            if (pen != null && pen.tip.isPressed)
            {
                position = pen.position.ReadValue();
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

        private bool IsOnDeck(Vector2 screen)
        {
            Vector3 center = _camera.WorldToScreenPoint(_wheelHead.TransformPoint(_shapeSeat));
            float scale = 2f * _camera.orthographicSize / _camera.pixelHeight;
            Vector2 point = (screen - (Vector2)center) * scale;
            float slope = Mathf.Max(0.1f, Mathf.Abs(_camera.transform.forward.y));
            point.y = Mathf.Max(point.y, 0f) + Mathf.Min(point.y + 0.18f, 0f);
            point.y /= slope;

            return point.sqrMagnitude <= DeckRadius * DeckRadius;
        }

        private void TurnByHand(float x, float seconds)
        {
            float scale = 2f * _camera.orthographicSize / _camera.pixelHeight;
            float degrees = (_turningX - x) * scale * DegreesPerWidth / (2f * DeckRadius);
            _turningX = x;
            _azimuth *= Quaternion.Euler(0f, degrees, 0f);
            _wheelHead.localRotation = _azimuth;
            float rate = Mathf.Abs(degrees) / Mathf.Max(seconds, 0.001f);
            _sound.SetWheelMotion(Mathf.Clamp01(rate / MaximumWheelRate), rate > 0.1f);
        }

        private void UpdateRing(RaycastHit hit, bool isPressed)
        {
            Color color = GlazePalette.GetColor(_frame.Order.GetPigment(_frame.GlazeIndex));

            if (isPressed || _frame.Tool == PaintTool.Sponge)
            {
                color = Color.white;
            }

            if (_frame.StrokeSize != BrushSize.Fixed)
            {
                ShowOutline(hit.textureCoord, color);
                return;
            }

            HideOutline();
            Vector3 center = hit.point;
            Vector3 normal = hit.normal;
            Vector3 tangent = Vector3.Cross(normal, Vector3.up).normalized;
            Vector3 perpendicular = Vector3.Cross(normal, tangent);
            float radius = BrushRadius * _session.GetBrushScale();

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

            _brushRing.startColor = color;
            _brushRing.endColor = _brushRing.startColor;
            _brushRing.enabled = true;
            _brushRing.SetPositions(_ringPoints);
        }

        private void ShowOutline(Vector2 uv, Color tint)
        {
            if (_isOutlineVisible == false)
            {
                _brushRing.enabled = false;
                _clayMaterial.EnableKeyword(StrokeOutline);
                _isOutlineVisible = true;
            }

            System.Numerics.Vector2 radii = GlazeCanvas.GetStrokeRadii(_frame.StrokeSize);
            _clayMaterial.SetVector(_strokeUv, new Vector4(uv.x, uv.y, 1f / radii.X, 1f / radii.Y));
            _clayMaterial.SetColor(_strokeTint, tint);
        }

        private void HideOutline()
        {
            if (_isOutlineVisible)
            {
                _clayMaterial.DisableKeyword(StrokeOutline);
                _isOutlineVisible = false;
            }
        }

        private void HideBrush()
        {
            HideOutline();
            _brushRing.enabled = false;
            _sound.SetBrushContact(false);
        }
    }
}
