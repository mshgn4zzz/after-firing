using UnityEngine;
using UnityEngine.UI;

namespace AfterFiring.Presentation
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasRenderer))]
    public class EnamelPlate : MaskableGraphic
    {
        private const int CornerSegments = 7;
        private const int PerimeterSize = 4 * (CornerSegments + 1);
        private const float Bevel = 2.3f;

        private Color _light;
        private Color _shade;
        private float _radius;

        public void SetUp(Color light, Color shade, float radius)
        {
            _light = light;
            _shade = shade;
            _radius = radius;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect area = rectTransform.rect;
            if (area.width <= 0f || area.height <= 0f)
            {
                return;
            }

            Color top = Multiply(_light, color);
            Color bottom = Multiply(_shade, color);
            Color shade = bottom * new Color(0.55f, 0.53f, 0.57f, 0.30f);
            Rect shadow = Rect.MinMaxRect(area.xMin - 1f, area.yMin - 4f, area.xMax + 1f, area.yMax - 3f);
            AddSurface(mesh, shadow, _radius + 1f, shade, shade);

            Color borderTop = Color.Lerp(top, Color.white, 0.41f);
            borderTop.a = top.a;
            Color borderBottom = Color.Lerp(bottom, Color.black, 0.21f);
            borderBottom.a = bottom.a;
            AddSurface(mesh, area, _radius, borderTop, borderBottom);

            Rect inset = Rect.MinMaxRect(area.xMin + Bevel, area.yMin + Bevel, area.xMax - Bevel, area.yMax - Bevel);
            AddSurface(mesh, inset, _radius - Bevel, top, bottom);
        }

        private static Color Multiply(Color pigment, Color tint)
        {
            return new Color(pigment.r * tint.r, pigment.g * tint.g, pigment.b * tint.b, pigment.a * tint.a);
        }

        private static void AddSurface(VertexHelper mesh, Rect area, float radius, Color top, Color bottom)
        {
            float cornerRadius = Mathf.Clamp(radius, 0f, Mathf.Min(area.width, area.height) * 0.5f);
            int center = mesh.currentVertCount;
            mesh.AddVert(area.center, Color.Lerp(bottom, top, 0.5f), Vector2.zero);
            for (int corner = 0; corner < 4; corner++)
            {
                Vector2 cornerCenter = FindCorner(area, corner, cornerRadius);
                for (int sample = 0; sample <= CornerSegments; sample++)
                {
                    float angle = (corner + sample / (float)CornerSegments) * Mathf.PI * 0.5f;
                    Vector2 edge = cornerCenter + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * cornerRadius;
                    float height = Mathf.InverseLerp(area.yMin, area.yMax, edge.y);
                    mesh.AddVert(edge, Color.Lerp(bottom, top, height), Vector2.zero);
                }
            }

            for (int vertex = 0; vertex < PerimeterSize; vertex++)
            {
                mesh.AddTriangle(center, center + 1 + vertex, center + 1 + (vertex + 1) % PerimeterSize);
            }
        }

        private static Vector2 FindCorner(Rect area, int corner, float radius)
        {
            switch (corner)
            {
                case 0:
                    return new Vector2(area.xMax - radius, area.yMax - radius);

                case 1:
                    return new Vector2(area.xMax - radius, area.yMin + radius);

                case 2:
                    return new Vector2(area.xMin + radius, area.yMin + radius);

                default:
                    return new Vector2(area.xMin + radius, area.yMax - radius);
            }
        }
    }
}
