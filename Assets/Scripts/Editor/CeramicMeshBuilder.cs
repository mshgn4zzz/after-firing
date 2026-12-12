using System.Collections.Generic;
using UnityEngine;

namespace AfterFiring.Editor
{
    public partial class CeramicMeshBuilder
    {
        private const int LatheSegments = 96;
        private const int SamplesPerProfileSpan = 2;
        private const int HandleSegments = 16;
        private const float Tau = Mathf.PI * 2f;

        private readonly List<Vector3> _positions = new();
        private readonly List<Vector3> _normals = new();
        private readonly List<Vector2> _uv = new();
        private readonly List<Vector2> _regions = new();
        private readonly List<int> _triangles = new();

        public void AddVessel(Vector2[] outline, int firstPaintableRing, int lastPaintableRing, float height,
            int rim = -1)
        {
            Vector2[] profile = SmoothProfile(outline, SamplesPerProfileSpan);
            int first = firstPaintableRing * SamplesPerProfileSpan;
            int last = lastPaintableRing * SamplesPerProfileSpan;
            AddLatheStrip(profile, 0, first, height, Vector2.zero);
            AddLatheStrip(profile, first, last, height, Vector2.right);

            if (rim > lastPaintableRing)
            {
                int lip = rim * SamplesPerProfileSpan;
                AddLatheStrip(profile, last, lip, height, Vector2.zero);
                last = lip;
            }

            AddLatheStrip(profile, last, profile.Length - 1, height, Vector2.up);
        }

        public void AddHandle(Vector2[] outline)
        {
            Vector2[] profile = SmoothProfile(outline, HandleSegments / 4, false);
            for (int ring = 0; ring < profile.Length; ring++)
            {
                Vector2 center = profile[ring];
                Vector2 tangent = GetTangent(profile, ring).normalized;
                Vector3 side = new(tangent.y, -tangent.x, 0f);
                float t = ring / (float)(profile.Length - 1);
                float width = .093f + .038f * Mathf.Pow(Mathf.Abs(t - .5f) * 2f, 2f);
                float join = Mathf.SmoothStep(0.52f, 1f, Mathf.Min(t, 1f - t) * 8f);
                width *= join;
                int start = _positions.Count;
                for (int segment = 0; segment <= HandleSegments; segment++)
                {
                    float u = segment / (float)HandleSegments;
                    float angle = segment % HandleSegments * Tau / HandleSegments;
                    Vector3 radial = side * Mathf.Cos(angle) + Vector3.forward * Mathf.Sin(angle);
                    Vector3 offset = radial * width;
                    offset.z *= 1.19f;
                    Vector3 normal = new(radial.x, radial.y, radial.z / 1.19f);
                    AddVertex((Vector3)center + offset, normal.normalized, new Vector2(u, t), Vector2.zero);
                }

                if (ring > 0)
                {
                    StitchRings(start, HandleSegments, true, true);
                }
            }
        }

        public Mesh Build(string name)
        {
            Mesh mesh = new();
            mesh.name = name;
            mesh.SetVertices(_positions);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _uv);
            mesh.SetUVs(1, _regions);
            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector2[] SmoothProfile(Vector2[] outline, int subdivisions, bool isLathe = true)
        {
            Vector2[] profile = new Vector2[(outline.Length - 1) * subdivisions + 1];
            for (int index = 0; index < outline.Length - 1; index++)
            {
                Vector2 start = outline[Mathf.Max(0, index - 1)];
                Vector2 from = outline[index];
                Vector2 to = outline[index + 1];
                Vector2 end = outline[Mathf.Min(index + 2, outline.Length - 1)];
                for (int step = 0; step < subdivisions; step++)
                {
                    float t = step / (float)subdivisions;
                    Vector2 sample = BlendSpan(start, from, to, end, t);
                    if (isLathe)
                    {
                        sample.x = Mathf.Max(0f, sample.x);
                    }

                    sample.y = Mathf.Max(0f, sample.y);
                    profile[index * subdivisions + step] = sample;
                }
            }

            profile[^1] = outline[^1];
            return profile;
        }

        private static Vector2 BlendSpan(Vector2 start, Vector2 from, Vector2 to, Vector2 end, float t)
        {
            float squared = t * t;
            float cubed = squared * t;
            return .5f * (2f * from + (to - start) * t
                + (2f * start - 5f * from + 4f * to - end) * squared
                + (-start + 3f * from - 3f * to + end) * cubed);
        }

        private static Vector2 GetTangent(Vector2[] profile, int ring)
        {
            int before = Mathf.Max(0, ring - 1);
            int after = Mathf.Min(ring + 1, profile.Length - 1);
            return profile[after] - profile[before];
        }

        private void AddLatheStrip(Vector2[] profile, int first, int last, float height, Vector2 region)
        {
            int ringWidth = LatheSegments + 1;
            for (int ring = first; ring <= last; ring++)
            {
                Vector2 outline = profile[ring];
                Vector2 tangent = GetTangent(profile, ring);
                int start = _positions.Count;
                for (int segment = 0; segment < ringWidth; segment++)
                {
                    float u = segment / (float)LatheSegments;
                    float angle = segment % LatheSegments * Tau / LatheSegments;
                    float v = Mathf.Clamp01(outline.y / height);
                    float radius = GetThrownRadius(outline.x, angle, v);
                    float cosine = Mathf.Cos(angle);
                    float sine = Mathf.Sin(angle);
                    float ripple = radius * Mathf.SmoothStep(0f, .0045f, v) * Mathf.Sin(3f * angle + v);
                    Vector3 position = new(radius * cosine, outline.y + ripple, radius * sine);
                    Vector3 normal = new(tangent.y * cosine, -tangent.x, tangent.y * sine);
                    AddVertex(position, normal.normalized, new Vector2(u, v), region);
                }

                if (ring > first)
                {
                    bool isPreviousOpen = profile[ring - 1].x > 0f;
                    bool isCurrentOpen = outline.x > 0f;
                    StitchRings(start, LatheSegments, isPreviousOpen, isCurrentOpen);
                }
            }
        }

        private static float GetThrownRadius(float radius, float angle, float height)
        {
            float wobble = .006f * Mathf.Sin(2f * angle + 1.1f * height)
                + .0034f * Mathf.Cos(3f * angle - .9f * height);
            return radius * (1f + wobble);
        }

        private void AddVertex(Vector3 position, Vector3 normal, Vector2 uv, Vector2 region)
        {
            _positions.Add(position);
            _normals.Add(normal);
            _uv.Add(uv);
            _regions.Add(region);
        }

        private void StitchRings(int current, int segments, bool isPreviousOpen, bool isCurrentOpen)
        {
            int previous = current - segments - 1;
            for (int segment = 0; segment < segments; segment++)
            {
                int a = previous + segment;
                int b = current + segment;

                if (isPreviousOpen)
                {
                    _triangles.Add(a);
                    _triangles.Add(b);
                    _triangles.Add(a + 1);
                }

                if (isCurrentOpen)
                {
                    _triangles.Add(a + 1);
                    _triangles.Add(b);
                    _triangles.Add(b + 1);
                }
            }
        }
    }
}
