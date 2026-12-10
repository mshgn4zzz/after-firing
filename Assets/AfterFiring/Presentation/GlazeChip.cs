using UnityEngine;

namespace AfterFiring.Presentation
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasRenderer))]
    public class GlazeChip : UnityEngine.UI.MaskableGraphic
    {
        private const int Segments = 44;
        private const float Tau = Mathf.PI * 2f;
        private const float ApproachSpeed = 15f;

        private Color _pigment;
        private float _selected;
        private float _displaySelected;

        private void Update()
        {
            if (Mathf.Abs(_selected - _displaySelected) < 0.002f)
            {
                return;
            }

            _displaySelected = Mathf.Lerp(
                _displaySelected, _selected, 1f - Mathf.Exp(-Time.deltaTime * ApproachSpeed));
            SetVerticesDirty();
        }

        public void SetPigment(Color pigment)
        {
            _pigment = pigment;
            SetVerticesDirty();
        }

        public void SetSelected(bool isSelected)
        {
            _selected = 0f;
            if (isSelected)
            {
                _selected = 1f;
            }
        }

        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper mesh)
        {
            mesh.Clear();
            float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * 0.49f;
            Color ring = new Color32(70, 46, 79, 255);
            ring.a = _displaySelected;
            AddDisc(mesh, radius, ring, false);
            AddDisc(mesh, radius * 0.91f, new Color32(250, 239, 230, 255), false);
            AddDisc(mesh, radius * Mathf.Lerp(0.78f, 0.79f, _displaySelected), _pigment, true);
            AddGlint(mesh, radius * 0.68f);
        }

        private void AddDisc(UnityEngine.UI.VertexHelper mesh, float radius, Color pigment, bool isCeramic)
        {
            int centerIndex = mesh.currentVertCount;
            Color centerColor = pigment;
            if (isCeramic)
            {
                centerColor = Color.Lerp(pigment, Color.white, 0.10f);
            }

            mesh.AddVert(Vector3.zero, centerColor, Vector2.zero);
            for (int vertex = 0; vertex <= Segments; vertex++)
            {
                float angle = vertex * Tau / Segments;
                Vector3 edge = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                float handmade = 1f + 0.028f * Mathf.Cos(angle * 3f) + 0.012f * Mathf.Sin(angle * 7f);
                Color edgeColor = pigment;
                if (isCeramic)
                {
                    float reflection = 0.5f + 0.5f * Mathf.Cos(angle - 2.15f);
                    edgeColor = Color.Lerp(pigment * 0.70f, pigment, reflection);
                    edgeColor.a = 1f;
                }

                mesh.AddVert(edge * radius * handmade, edgeColor, Vector2.zero);
                if (vertex > 0)
                {
                    mesh.AddTriangle(centerIndex, centerIndex + vertex + 1, centerIndex + vertex);
                }
            }
        }

        private void AddGlint(UnityEngine.UI.VertexHelper mesh, float radius)
        {
            const int GlintSegments = 12;
            Color highlight = new Color(1f, 0.96f, 0.91f, 0.39f);
            int start = mesh.currentVertCount;
            for (int segment = 0; segment <= GlintSegments; segment++)
            {
                float along = (float)segment / GlintSegments;
                float angle = Mathf.Lerp(1.63f, 2.82f, along);
                Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                float thickness = Mathf.Sin(along * Mathf.PI);
                float edge = 0.79f + 0.13f * thickness;
                Color rimColor = highlight;
                Color insideColor = highlight;
                rimColor.a *= thickness;
                insideColor.a = 0f;
                mesh.AddVert(direction * radius * edge, rimColor, Vector2.zero);
                mesh.AddVert(direction * radius * 0.73f, insideColor, Vector2.zero);
                if (segment > 0)
                {
                    int next = start + segment * 2;
                    mesh.AddTriangle(next - 2, next + 1, next);
                    mesh.AddTriangle(next - 2, next - 1, next + 1);
                }
            }
        }
    }
}
