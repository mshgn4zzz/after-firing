using UnityEngine;
using UnityEngine.UI;

namespace AfterFiring.Presentation
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasRenderer))]
    public class KilnDial : MaskableGraphic
    {
        public const float StartAngle = -130f;
        public const float EndAngle = 130f;

        private const int DiscSegments = 88;
        private const int KnurlCount = 40;
        private const int ScaleSteps = 20;
        private const float Sweep = EndAngle - StartAngle;

        private Color _signal;
        private float _level;

        public void SetSignal(Color signal)
        {
            _signal = signal;
            SetVerticesDirty();
        }

        public void SetLevel(float level)
        {
            float bounded = Mathf.Clamp01(level);
            if (Mathf.Abs(_level - bounded) < 0.001f)
            {
                return;
            }

            _level = bounded;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * 0.48f;
            if (radius <= 0f)
            {
                return;
            }

            Color casing = new Color32(23, 41, 46, 255);
            Color ivory = new Color32(251, 242, 219, 255);
            Color metal = new Color32(161, 156, 142, 255);
            Color edge = new Color32(207, 194, 169, 255);
            AddDisc(mesh, new Vector2(0f, -3f), radius * 0.76f, casing, new Color32(8, 24, 28, 255));
            AddDisc(mesh, Vector2.zero, radius * 0.72f, edge, new Color32(100, 103, 99, 255));
            float angle = StartAngle + _level * Sweep;
            AddKnurl(mesh, radius, angle);
            AddDisc(mesh, Vector2.zero, radius * 0.645f, Color.white, metal);
            AddDisc(mesh, Vector2.zero, radius * 0.62f, ivory, edge);
            AddScale(mesh, radius);
            Vector2 marker = GetHeading(angle);
            AddRadialMark(mesh, marker, radius * 0.636f, radius * 0.426f, 5f, casing);
            AddDisc(mesh, Vector2.zero, radius * 0.414f, metal, ivory);
            AddDisc(mesh, Vector2.zero, radius * 0.391f, casing, new Color32(45, 70, 72, 255));
        }

        private static Vector2 GetHeading(float angle)
        {
            float radians = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(radians), Mathf.Cos(radians));
        }

        private static void AddDisc(VertexHelper mesh, Vector2 center, float radius, Color light, Color shade)
        {
            int origin = mesh.currentVertCount;
            mesh.AddVert(center, Color.Lerp(shade, light, 0.5f), Vector2.zero);
            for (int index = 0; index <= DiscSegments; index++)
            {
                Vector2 edge = GetHeading(index * 360f / DiscSegments);
                Color tint = Color.Lerp(shade, light, edge.y * 0.5f + 0.5f);
                mesh.AddVert(center + edge * radius, tint, Vector2.zero);
                if (index > 0)
                {
                    mesh.AddTriangle(origin, origin + index, origin + index + 1);
                }
            }
        }

        private static void AddRadialMark(
            VertexHelper mesh, Vector2 direction, float outer, float inner, float width, Color tint)
        {
            Vector2 side = new Vector2(direction.y, -direction.x) * (width * 0.5f);
            int vertex = mesh.currentVertCount;
            mesh.AddVert(direction * inner - side, tint, Vector2.zero);
            mesh.AddVert(direction * outer - side, tint, Vector2.zero);
            mesh.AddVert(direction * outer + side, tint, Vector2.zero);
            mesh.AddVert(direction * inner + side, tint, Vector2.zero);
            mesh.AddTriangle(vertex, vertex + 1, vertex + 2);
            mesh.AddTriangle(vertex, vertex + 2, vertex + 3);
        }

        private static void AddKnurl(VertexHelper mesh, float radius, float angle)
        {
            for (int tick = 0; tick < KnurlCount; tick++)
            {
                Vector2 direction = GetHeading(angle + tick * 360f / KnurlCount);
                AddRadialMark(mesh, direction, radius * 0.713f, radius * 0.645f, 1.8f,
                    new Color32(32, 45, 46, 145));
            }
        }

        private void AddScale(VertexHelper mesh, float radius)
        {
            for (int step = 0; step <= ScaleSteps; step++)
            {
                float scale = (float)step / ScaleSteps;
                Vector2 direction = GetHeading(StartAngle + scale * Sweep);
                float inner = radius * 0.83f;
                float width = 1.6f;
                if (step % 5 == 0)
                {
                    inner = radius * 0.79f;
                    width = 2.6f;
                }

                Color tint = new Color32(159, 180, 177, 220);
                if (scale <= _level)
                {
                    tint = _signal;
                }

                AddRadialMark(mesh, direction, radius * 0.92f, inner, width, tint);
            }
        }
    }
}
