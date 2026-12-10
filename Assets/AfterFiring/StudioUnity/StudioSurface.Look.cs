using AfterFiring.Application;
using UnityEngine;

namespace AfterFiring.StudioUnity
{
    public partial class StudioSurface
    {
        private void UpdateStudioLook(float seconds)
        {
            _displayAge += seconds;
            _seatAge = Mathf.Min(0.45f, _seatAge + seconds);
            bool isFired = _frame.Phase == StudioPhase.Result || _frame.Phase == StudioPhase.Complete;
            bool isHeating = _frame.Phase == StudioPhase.Firing;
            float heat = 0f;
            float firingTint = 0f;
            if (isHeating)
            {
                heat = _frame.Heat01;
                firingTint = Mathf.Sin(heat * Mathf.PI);
            }
            else if (isFired)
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
            Color top = Color.Lerp(PaletteTop(_frame.OrderIndex), hue, heatTint * 0.52f);
            Color bottom = Color.Lerp(PaletteBottom(_frame.OrderIndex), hue, heatTint * 0.25f);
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

            if (reveal != _cameraReveal || heatTint != _cameraHeat)
            {
                _cameraReveal = reveal;
                _cameraHeat = heatTint;
                Vector3 offset = new Vector3(0f, RestingElevation + reveal * 0.34f, -RestingDistance);
                Vector3 focus = new Vector3(0f, FocusHeight, 0f);
                _camera.transform.position = focus + Quaternion.Euler(0f, -27f * reveal, 0f) * offset;
                _camera.transform.LookAt(focus);
                _camera.orthographicSize = 1.92f - 0.13f * heatTint - 0.18f * reveal;
            }

            float settle = 1f - Mathf.SmoothStep(0f, 1f, _seatAge / 0.45f);
            _shape.transform.localPosition = _shapeSeat + Vector3.up * (settle * settle * 0.085f);
        }

        private static Color PaletteTop(int order)
        {
            switch (order)
            {
                case 1:
                    return new Color32(241, 220, 150, 255);

                case 2:
                    return new Color32(186, 168, 218, 255);

                default:
                    return new Color32(196, 177, 225, 255);
            }
        }

        private static Color PaletteBottom(int order)
        {
            switch (order)
            {
                case 1:
                    return new Color32(251, 234, 181, 255);

                case 2:
                    return new Color32(225, 205, 235, 255);

                default:
                    return new Color32(239, 211, 221, 255);
            }
        }
    }
}
