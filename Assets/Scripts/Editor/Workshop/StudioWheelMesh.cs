using UnityEngine;

namespace AfterFiring.Editor
{
    public static class StudioWheelMesh
    {
        private const int Sides = 96;
        private const int VerticesPerRing = Sides + 1;

        public static Mesh Create(string label, float radius, float bottom, float top, float bevel)
        {
            Vector2[] profile =
            {
                new Vector2(0f, bottom),
                new Vector2(radius - bevel, bottom),
                new Vector2(radius - bevel * 0.27f, bottom + bevel * 0.36f),
                new Vector2(radius, bottom + bevel),
                new Vector2(radius, top - bevel),
                new Vector2(radius - bevel * 0.27f, top - bevel * 0.36f),
                new Vector2(radius - bevel, top),
                new Vector2(0f, top)
            };

            Vector3[] vertices = new Vector3[VerticesPerRing * profile.Length];
            Vector3[] normals = new Vector3[vertices.Length];
            Vector2[] uv = new Vector2[vertices.Length];
            int[] triangles = new int[Sides * (profile.Length - 1) * 6];
            for (int ring = 0; ring < profile.Length; ring++)
            {
                Vector2 direction = ProfileNormal(profile, ring);
                for (int side = 0; side <= Sides; side++)
                {
                    float u = (float)side / Sides;
                    float angle = u * 2f * Mathf.PI;
                    float x = Mathf.Sin(angle);
                    float z = Mathf.Cos(angle);
                    int index = ring * VerticesPerRing + side;
                    vertices[index] = new Vector3(profile[ring].x * x, profile[ring].y, profile[ring].x * z);
                    normals[index] = new Vector3(direction.x * x, direction.y, direction.x * z);
                    uv[index] = new Vector2(u, (float)ring / (profile.Length - 1));
                }
            }

            int triangle = 0;
            for (int ring = 0; ring < profile.Length - 1; ring++)
            {
                for (int side = 0; side < Sides; side++)
                {
                    int start = ring * VerticesPerRing + side;
                    triangles[triangle++] = start;
                    triangles[triangle++] = start + 1;
                    triangles[triangle++] = start + VerticesPerRing;
                    triangles[triangle++] = start + 1;
                    triangles[triangle++] = start + VerticesPerRing + 1;
                    triangles[triangle++] = start + VerticesPerRing;
                }
            }

            Mesh mesh = new Mesh();
            mesh.name = label;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateScale(string name, float height)
        {
            const int MarkCount = 32;
            const float Radius = 1.20f;
            const float HalfWidth = 0.005f;
            Vector3[] vertices = new Vector3[MarkCount * 4];
            Vector3[] normals = new Vector3[vertices.Length];
            int[] indices = new int[MarkCount * 6];
            for (int mark = 0; mark < MarkCount; mark++)
            {
                float angle = 2f * Mathf.PI * mark / MarkCount;
                float halfLength = 0.021f;
                if (mark % 4 == 0)
                {
                    halfLength = 0.042f;
                }

                Vector3 radial = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                Vector3 side = new Vector3(radial.z, 0f, -radial.x) * HalfWidth;
                Vector3 length = radial * halfLength;
                Vector3 center = radial * Radius + Vector3.up * height;
                int vertex = mark * 4;
                vertices[vertex] = center - side + length;
                vertices[vertex + 1] = center + side + length;
                vertices[vertex + 2] = center - side - length;
                vertices[vertex + 3] = center + side - length;
                for (int offset = 0; offset < 4; offset++)
                {
                    normals[vertex + offset] = Vector3.up;
                }

                int index = mark * 6;
                indices[index] = vertex;
                indices[index + 1] = vertex + 1;
                indices[index + 2] = vertex + 2;
                indices[index + 3] = vertex + 2;
                indices[index + 4] = vertex + 1;
                indices[index + 5] = vertex + 3;
            }

            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.triangles = indices;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector2 ProfileNormal(Vector2[] profile, int ring)
        {
            int before = Mathf.Max(0, ring - 1);
            int after = Mathf.Min(profile.Length - 1, ring + 1);
            Vector2 tangent = (profile[after] - profile[before]).normalized;
            return new Vector2(tangent.y, -tangent.x);
        }
    }
}
