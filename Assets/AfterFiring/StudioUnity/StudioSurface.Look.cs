using AfterFiring.Application;
using AfterFiring.Domain;
using UnityEngine;

namespace AfterFiring.StudioUnity
{
    public partial class StudioSurface
    {
        private const float HeaderHeight = 272f;
        private const float ToolsHeight = 446f;
        private const float CupHalfHeight = 1.47f;
        private const float VaseHalfHeight = 1.66f;

        private StudioPhase _framedPhase;
        private VesselForm _framedForm;

        public void RefreshFraming(Rect viewport, Rect safeArea)
        {
            if (viewport.height <= 0f || safeArea.width <= 0f || safeArea.height <= 0f)
            {
                return;
            }

            _cameraViewport = viewport;
            _cameraSafeArea = safeArea;
            _framedPhase = _frame.Phase;
            _framedForm = _frame.Order.Form;

            if (_frame.Table != null && _stand != null)
            {
                Quaternion view = Quaternion.LookRotation(new Vector3(0f, -RestingElevation, RestingDistance));
                _stand.Frame(_camera, viewport, safeArea, view);
                return;
            }

            bool isTall = _framedForm == VesselForm.Vase || _framedForm == VesselForm.Tumbler ||
                _framedForm == VesselForm.Pitcher || _framedForm == VesselForm.Goblet ||
                _framedForm == VesselForm.Amphora || _framedForm == VesselForm.Bottle;
            float halfHeight = CupHalfHeight;
            float seat = FocusHeight;

            if (isTall)
            {
                halfHeight = VaseHalfHeight;
                seat += 0.20f;
            }

            float scale = Mathf.Min(safeArea.width / 720f, safeArea.height / 1280f);
            float top = HeaderHeight;
            float bottom = ToolsHeight;

            if (_framedPhase == StudioPhase.Cover || _framedPhase == StudioPhase.Album)
            {
                top = 340f;
                bottom = 308f;
            }
            else if (_framedPhase == StudioPhase.Firing || _framedPhase == StudioPhase.Result)
            {
                bottom = 416f;
            }

            float available = safeArea.height - (top + bottom) * scale;
            float center = safeArea.center.y + (bottom - top) * scale * 0.5f;
            float units = 2f * Mathf.Max(halfHeight / available, MinimumHalfWidth / safeArea.width);
            float zoom = 1f - 0.026f * _cameraHeat - 0.018f * _cameraReveal;
            float size = units * viewport.height * 0.5f * zoom;
            Vector3 offset = new Vector3(0f, RestingElevation + _cameraReveal * 0.34f, -RestingDistance);
            offset = Quaternion.Euler(0f, -27f * _cameraReveal, 0f) * offset.normalized;
            Quaternion rotation = Quaternion.LookRotation(-offset);
            Vector3 up = rotation * Vector3.up;
            float lift = (center - viewport.center.y) * units * zoom;
            Vector3 focus = Vector3.up * seat - up * lift;
            float distance = Mathf.Max(8f, (size * up.y - focus.y + 1f) / offset.y);
            _camera.transform.SetPositionAndRotation(focus + offset * distance, rotation);
            _camera.orthographicSize = size;
        }

        private void UpdateStudioLook(float seconds)
        {
            _displayAge += seconds;
            _seatAge = Mathf.Min(0.45f, _seatAge + seconds);
            bool isFired = _frame.Phase == StudioPhase.Result;
            bool isHeating = _frame.Phase == StudioPhase.Firing;
            float heat = 0f;
            float firingTint = 0f;

            if (isHeating)
            {
                heat = _frame.Heat01;
                firingTint = Mathf.Sin(heat * Mathf.PI);
            }
            else if (isFired || _frame.Phase == StudioPhase.Cover)
            {
                heat = 1f;
            }

            UpdateClay(heat);
            UpdateBackdrop(seconds, firingTint);

            if (_heatDisplay != null)
            {
                _heatDisplay.SetHeat(isHeating, heat);
            }

            UpdateCamera(isFired, firingTint);
        }

        private void UpdateClay(float heat)
        {
            if (Mathf.Approximately(_renderedHeat, heat))
            {
                return;
            }

            _renderedHeat = heat;
            float fired = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.52f, 0.97f, heat));
            _clayMaterial.SetFloat(_heatProperty, heat);
            _clayMaterial.SetFloat(_firedProperty, fired);
        }

        private void UpdateBackdrop(float seconds, float heatTint)
        {
            Color hue = new Color32(246, 165, 109, 255);
            _tide += seconds;
            _stageMaterial.SetFloat(_tideProperty, _tide);
            Color top = Color.Lerp(Color.white, hue, heatTint * 0.80f);
            Color bottom = Color.Lerp(Color.white, hue, heatTint * 0.42f);
            float fade = 1f - Mathf.Exp(-seconds * 4f);
            Color nextTop = Color.Lerp(_stageTop, top, fade);
            Color nextBottom = Color.Lerp(_stageBottom, bottom, fade);

            if (nextTop != _stageTop || nextBottom != _stageBottom)
            {
                _stageTop = nextTop;
                _stageBottom = nextBottom;
                _stageMaterial.SetColor(_topTintProperty, _stageTop);
                _stageMaterial.SetColor(_bottomTintProperty, _stageBottom);
            }

            if (Mathf.Approximately(_renderedLamp, heatTint) == false)
            {
                _renderedLamp = heatTint;
                _lampMaterial.SetColor(_baseColorProperty, Color.Lerp(new Color32(243, 211, 140, 255), hue, heatTint));
            }
        }

        private void UpdateCamera(bool isFired, float heatTint)
        {
            float reveal = 0f;

            if (isFired)
            {
                reveal = Mathf.SmoothStep(0f, 1f, _displayAge / DisplayDuration);
            }

            if (reveal != _cameraReveal || heatTint != _cameraHeat || _cameraViewport != _camera.pixelRect ||
                _cameraSafeArea != Screen.safeArea || _framedPhase != _frame.Phase || _framedForm != _frame.Order.Form)
            {
                _cameraReveal = reveal;
                _cameraHeat = heatTint;
                RefreshFraming(_camera.pixelRect, Screen.safeArea);
            }

            float settle = 1f - Mathf.SmoothStep(0f, 1f, _seatAge / 0.45f);
            _shape.transform.localPosition = _shapeSeat + Vector3.up * (settle * settle * 0.085f);
        }
    }
}
