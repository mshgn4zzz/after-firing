using AfterFiring.Domain;
using UnityEngine;

namespace AfterFiring.Presentation
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasRenderer))]
    public class OrderSketch : UnityEngine.UI.MaskableGraphic
    {
        private const int Samples = 34;
        private const float ProfileHeight = 114f;
        private const float ProfileBottom = -54f;

        private readonly Color _outline = new Color32(116, 87, 107, 255);
        private readonly Color _porcelain = new Color32(239, 221, 193, 255);
        private readonly Color _bare = new Color32(244, 224, 202, 255);

        private VesselForm _form;
        private float _bandBottom;
        private float _bandTop;
        private float _rimStart;
        private Color _lowerGlaze;
        private Color _upperGlaze;

        public void SetOrder(GlazeOrder order)
        {
            _form = order.Form;
            _bandBottom = order.BandBottom;
            _bandTop = order.BandTop;
            _rimStart = order.RimStart;
            _lowerGlaze = GlazePalette.GetColor(order.FirstGlaze);
            _upperGlaze = GlazePalette.GetColor(order.SecondGlaze);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper mesh)
        {
            mesh.Clear();
            if (_form == VesselForm.Cup)
            {
                AddHandle(mesh);
            }

            AddProfile(mesh);
            AddMeasure(mesh, _rimStart, new Color32(113, 86, 112, 145));
            AddMeasure(mesh, _bandBottom, new Color32(113, 86, 112, 86));
        }

        private static void AddStroke(
            UnityEngine.UI.VertexHelper mesh, Vector2 start, Vector2 end, float width, Color tint)
        {
            Vector2 delta = end - start;
            Vector2 side = new Vector2(-delta.y, delta.x).normalized * (width * 0.5f);
            AddQuad(mesh, start - side, end - side, end + side, start + side, tint, tint);
        }

        private static void AddQuad(UnityEngine.UI.VertexHelper mesh, Vector2 bottomLeft,
            Vector2 bottomRight, Vector2 topRight, Vector2 topLeft, Color bottomTint, Color topTint)
        {
            int index = mesh.currentVertCount;
            mesh.AddVert(bottomLeft, bottomTint, Vector2.zero);
            mesh.AddVert(bottomRight, bottomTint, Vector2.zero);
            mesh.AddVert(topRight, topTint, Vector2.zero);
            mesh.AddVert(topLeft, topTint, Vector2.zero);
            mesh.AddTriangle(index, index + 2, index + 1);
            mesh.AddTriangle(index, index + 3, index + 2);
        }

        private void AddProfile(UnityEngine.UI.VertexHelper mesh)
        {
            float lowerRadius = GetRadius(0f);
            float lowerY = ProfileBottom;
            Color lower = GetFill(0f);
            for (int segment = 1; segment <= Samples; segment++)
            {
                float height = (float)segment / Samples;
                float upperRadius = GetRadius(height);
                float upperY = ProfileBottom + height * ProfileHeight;
                Color upper = GetFill(height);
                Vector2 bottomLeft = new Vector2(-lowerRadius, lowerY);
                Vector2 topLeft = new Vector2(-upperRadius, upperY);
                Vector2 bottomRight = new Vector2(lowerRadius, lowerY);
                Vector2 topRight = new Vector2(upperRadius, upperY);
                AddQuad(mesh, bottomLeft, bottomRight, topRight, topLeft, lower, upper);
                AddStroke(mesh, bottomLeft, topLeft, 1.65f, _outline);
                AddStroke(mesh, bottomRight, topRight, 1.65f, _outline);

                lowerRadius = upperRadius;
                lowerY = upperY;
                lower = upper;
            }

            AddStroke(mesh, new Vector2(-GetRadius(0f), ProfileBottom),
                new Vector2(GetRadius(0f), ProfileBottom), 1.65f, _outline);
            AddStroke(mesh, new Vector2(-lowerRadius, lowerY), new Vector2(lowerRadius, lowerY), 1.65f, _outline);
        }

        private void AddHandle(UnityEngine.UI.VertexHelper mesh)
        {
            const int Count = 20;
            Vector2 previous = new Vector2(37f, -39f);
            for (int segment = 1; segment <= Count; segment++)
            {
                float angle = Mathf.PI * segment / Count;
                Vector2 edge = new Vector2(39f + Mathf.Sin(angle) * 26f, -39f + segment * 81f / Count);
                AddStroke(mesh, previous, edge, 6f, _outline);
                AddStroke(mesh, previous, edge, 3f, _bare);
                previous = edge;
            }
        }

        private void AddMeasure(UnityEngine.UI.VertexHelper mesh, float ratio, Color tint)
        {
            float y = ProfileBottom + ratio * ProfileHeight;
            float start = GetRadius(ratio) + 5f;
            for (float x = start; x < 82f; x += 8f)
            {
                AddStroke(mesh, new Vector2(x, y), new Vector2(x + 4f, y), 1f, tint);
                AddStroke(mesh, new Vector2(-x, y), new Vector2(-x - 4f, y), 1f, tint);
            }
        }

        private float GetRadius(float height)
        {
            switch (_form)
            {
                case VesselForm.Bowl:
                    return 20f + 42f * Mathf.Sqrt(height);

                case VesselForm.Vase:
                    return 25f + 22f * Mathf.Sin(Mathf.PI * Mathf.Pow(height, 0.64f)) +
                        4f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.87f, 1f, height));

                default:
                    return 34f + 8f * height + 4f * Mathf.Sin(Mathf.PI * height);
            }
        }

        private Color GetFill(float height)
        {
            if (height >= _rimStart)
            {
                return _bare;
            }

            if (height < _bandBottom || height > _bandTop)
            {
                return _porcelain;
            }

            float mix = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_bandBottom, _bandTop, height));
            return Color.Lerp(_lowerGlaze, _upperGlaze, mix);
        }
    }
}
