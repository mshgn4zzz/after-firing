using UnityEngine;
using UnityEngine.UI;

namespace AfterFiring.Presentation
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasRenderer))]
    public class EnamelPlate : MaskableGraphic
    {
        private const int CornerSegments = 10;
        private const int PerimeterSize = 4 * (CornerSegments + 1);

        [SerializeField] private float _radius;

        public void SetRadius(float radius)
        {
            _radius = radius;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect area = rectTransform.rect;

            if (area.width <= 0f || area.height <= 0f || color.a <= 0f)
            {
                return;
            }

            float radius = Mathf.Clamp(_radius, 0f, Mathf.Min(area.width, area.height) * 0.5f);
            mesh.AddVert(area.center, color, Vector2.zero);

            for (int corner = 0; corner < 4; corner++)
            {
                Vector2 center = FindCorner(area, corner, radius);

                for (int sample = 0; sample <= CornerSegments; sample++)
                {
                    float angle = (corner + sample / (float)CornerSegments) * Mathf.PI * 0.5f;
                    Vector2 edge = center + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;
                    mesh.AddVert(edge, color, Vector2.zero);
                }
            }

            for (int vertex = 0; vertex < PerimeterSize; vertex++)
            {
                mesh.AddTriangle(0, 1 + vertex, 1 + (vertex + 1) % PerimeterSize);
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
