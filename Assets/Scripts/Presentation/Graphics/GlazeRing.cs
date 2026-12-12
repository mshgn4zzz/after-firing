using UnityEngine;
using UnityEngine.UI;

namespace AfterFiring.Presentation
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasRenderer))]
    public class GlazeRing : MaskableGraphic
    {
        private const int Steps = 80;
        private const float Feather = 0.9f;

        private int _percent;
        private bool _isRequired;
        private bool _isSelected;

        public void SetState(bool isRequired, bool isSelected, int percent)
        {
            if (_isRequired == isRequired && _isSelected == isSelected && _percent == percent)
            {
                return;
            }

            _percent = Mathf.Clamp(percent, 0, 100);
            _isRequired = isRequired;
            _isSelected = isSelected;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float radius = rectTransform.rect.width * 0.5f - Feather;

            if (_isRequired)
            {
                Color track = color;
                track.a *= 0.48f;
                DrawArc(mesh, radius, 2.4f, 1f, track);
                DrawArc(mesh, radius, 4.5f, _percent / 100f, color);
            }

            if (_isSelected)
            {
                DrawArc(mesh, radius - 6f, 2f, 1f, color);
            }
        }

        private static void DrawArc(VertexHelper mesh, float outer, float width, float part, Color ink)
        {
            int count = Mathf.CeilToInt(Steps * part);

            if (count < 1)
            {
                return;
            }

            Color clear = ink;
            clear.a = 0f;
            float inner = outer - width;

            for (int step = 0; step <= count; step++)
            {
                float angle = step * (Mathf.PI * 2f * part / count);
                Vector2 direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                int start = mesh.currentVertCount;
                mesh.AddVert(direction * (inner - Feather), clear, Vector2.zero);
                mesh.AddVert(direction * inner, ink, Vector2.zero);
                mesh.AddVert(direction * outer, ink, Vector2.zero);
                mesh.AddVert(direction * (outer + Feather), clear, Vector2.zero);

                if (step > 0)
                {
                    for (int band = start; band < start + 3; band++)
                    {
                        mesh.AddTriangle(band - 4, band, band + 1);
                        mesh.AddTriangle(band - 4, band + 1, band - 3);
                    }
                }
            }
        }
    }
}
