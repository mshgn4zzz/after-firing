using UnityEngine;
using UnityEngine.UI;

namespace AfterFiring.Presentation
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasRenderer))]
    public class KilnDial : MaskableGraphic
    {
        private const int DiscSegments = 56;
        private const int KnurlCount = 40;
        private const int ScaleSteps = 20;
        private const float Sweep = 256f;
        private const float StartAngle = -Sweep * 0.5f;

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

            Color casing = new Color32(75, 58, 80, 255);
            Color upper = new Color32(204, 180, 193, 255);
            Color lower = new Color32(93, 72, 100, 255);
            AddDisc(mesh, new Vector2(0f, -3f), radius * 0.76f, new Color32(29, 21, 33, 180), casing);
            AddDisc(mesh, Vector2.zero, radius * 0.73f, upper, lower);
            AddKnurl(mesh, radius);

            Color silver = new Color32(217, 191, 194, 255);
            AddDisc(mesh, Vector2.zero, radius * 0.62f, silver, casing);
            AddDisc(mesh, Vector2.zero, radius * 0.595f,
                new Color32(160, 131, 151, 255), new Color32(116, 94, 124, 255));
            AddScale(mesh, radius);

            Vector2 marker = Heading(StartAngle + _level * Sweep);
            AddRadialMark(mesh, marker, radius * 0.59f, radius * 0.45f, 3f, _signal);
            AddDisc(mesh, Vector2.zero, radius * 0.38f, new Color32(49, 39, 57, 255), casing);
            AddDisc(mesh, Vector2.zero, radius * 0.355f,
                new Color32(46, 34, 52, 255), new Color32(38, 29, 43, 255));
        }

        private static Vector2 Heading(float angle)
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
                Vector2 edge = Heading(index * 360f / DiscSegments);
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

        private static void AddKnurl(VertexHelper mesh, float radius)
        {
            for (int tick = 0; tick < KnurlCount; tick++)
            {
                Vector2 direction = Heading(tick * 360f / KnurlCount);
                AddRadialMark(mesh, direction, radius * 0.713f, radius * 0.645f, 1.8f,
                    new Color32(64, 49, 74, 175));
            }
        }

        private void AddScale(VertexHelper mesh, float radius)
        {
            for (int step = 0; step <= ScaleSteps; step++)
            {
                float scale = (float)step / ScaleSteps;
                Vector2 direction = Heading(StartAngle + scale * Sweep);
                float inner = radius * 0.83f;
                float width = 1.2f;
                if (step % 5 == 0)
                {
                    inner = radius * 0.79f;
                    width = 1.9f;
                }

                Color tint = new Color32(185, 157, 177, 235);
                if (scale <= _level)
                {
                    tint = _signal;
                }

                AddRadialMark(mesh, direction, radius * 0.92f, inner, width, tint);
            }
        }
    }
}
