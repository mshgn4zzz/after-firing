using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AfterFiring.StudioUnity
{
    public class PlateMesh : IDisposable
    {
        private const int Sides = 120;
        private const int Segments = 44;

        private readonly Vector3[] _vertices;
        private readonly Vector3[] _normals;
        private readonly Vector2[] _map;
        private readonly Vector2[] _rays;
        private readonly Color32[] _colors;
        private readonly Vector3[] _profile;

        private float _shoulder;
        private float _belly;

        private PlateMesh(string title, Vector3[] profile, int divisions)
        {
            _profile = profile;
            _rays = new Vector2[divisions];

            for (int i = 0; i < divisions; i++)
            {
                float angle = 2f * Mathf.PI * i / divisions;
                _rays[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }

            int count = profile.Length * divisions;
            _vertices = new Vector3[count];
            _normals = new Vector3[count];
            _map = new Vector2[count];
            _colors = new Color32[count];
            Mesh = new Mesh { name = title };
        }

        public Mesh Mesh { get; }

        public static PlateMesh CreatePlate()
        {
            Vector3[] curve =
            {
                new Vector3(0f, 0.036f, 1f),
                new Vector3(0.31f, 0.036f, 1f),
                new Vector3(0.534f, 0.031f, 1f),
                new Vector3(0.606f, 0.026f, 1f),
                new Vector3(0.665f, 0.015f, 1f),
                new Vector3(0.72f, -0.003f, 1f),
                new Vector3(0.799f, -0.039f, 1f),
                new Vector3(0.864f, -0.066f, 1f),
                new Vector3(0.939f, -0.084f, 1f),
                new Vector3(0.969f, -0.091f, 1f),
                new Vector3(0.984f, -0.091f, 1f),
                new Vector3(0.995f, -0.085f, 0.35f),
                new Vector3(1f, -0.073f, 0f),
                new Vector3(0.997f, -0.06f, 0f),
                new Vector3(0.979f, -0.042f, 0f),
                new Vector3(0.81f, 0.024f, 0f),
                new Vector3(0.664f, 0.084f, 0f),
                new Vector3(0.563f, 0.094f, 0f),
                new Vector3(0.51f, 0.099f, 0f),
                new Vector3(0.5f, 0.133f, 0f),
                new Vector3(0.493f, 0.139f, 0f),
                new Vector3(0.451f, 0.139f, 0f),
                new Vector3(0.441f, 0.132f, 0f),
                new Vector3(0.439f, 0.095f, 0f),
                new Vector3(0f, 0.095f, 0f)
            };

            var body = new PlateMesh("Porcelain rim and foot", curve, Sides);
            body.UpdateBody(false);
            body.JoinRings();
            return body;
        }

        public static PlateMesh CreateRest()
        {
            Vector3[] curve =
            {
                new Vector3(0f, -0.15f, 0f),
                new Vector3(0.038f, -0.147f, 0f),
                new Vector3(0.051f, -0.136f, 0f),
                new Vector3(0.051f, -0.111f, 0f),
                new Vector3(0.044f, -0.1f, 0f),
                new Vector3(0.039f, -0.019f, 0f),
                new Vector3(0.045f, 0.18f, 0f),
                new Vector3(0.033f, 0.19f, 0f),
                new Vector3(0f, 0.19f, 0f)
            };

            var body = new PlateMesh("Turned brass rest", curve, 28);
            body.UpdateBody(false);
            body.JoinRings();
            return body;
        }

        public static PlateMesh CreateVase()
        {
            var body = new PlateMesh("Hand-thrown vase", new Vector3[Segments + 9], 72);
            body.Mesh.MarkDynamic();
            body.Shape(0.45f, 0.36f);
            body.JoinRings();
            return body;
        }

        public void Dispose()
        {
            Object.Destroy(Mesh);
        }

        public void Shape(float shoulder, float belly)
        {
            if (_shoulder == shoulder && _belly == belly)
            {
                return;
            }

            _shoulder = shoulder;
            _belly = belly;
            _profile[0] = new Vector3(0f, -0.789f, 0f);
            _profile[1] = new Vector3(0.30f, -0.789f, 0f);

            for (int i = 0; i <= Segments; i++)
            {
                float height = Mathf.Lerp(-0.779f, 0.786f, i / (float)Segments);
                float blend = Mathf.InverseLerp(-0.307f, 0.374f, height);
                float radius = Mathf.SmoothStep(_belly, _shoulder, blend);
                radius = Mathf.SmoothStep(0.32f, radius, Mathf.InverseLerp(-0.821f, -0.307f, height));
                radius = Mathf.SmoothStep(radius, 0.269f, Mathf.InverseLerp(0.374f, 0.794f, height));
                _profile[i + 2] = new Vector3(radius, height, 1f);
            }

            _profile[Segments + 3] = new Vector3(0.264f, 0.799f, 0f);
            _profile[Segments + 4] = new Vector3(0.249f, 0.806f, 0f);
            _profile[Segments + 5] = new Vector3(0.228f, 0.804f, 0f);
            _profile[Segments + 6] = new Vector3(0.216f, 0.783f, 0f);
            _profile[Segments + 7] = new Vector3(0.205f, 0.437f, 0f);
            _profile[Segments + 8] = new Vector3(0f, 0.421f, 0f);
            UpdateBody(true);
        }

        private void UpdateBody(bool isVase)
        {
            for (int row = 0; row < _profile.Length; row++)
            {
                Vector3 section = _profile[row];
                Vector3 previous = _profile[Math.Max(0, row - 1)];
                Vector3 next = _profile[Math.Min(_profile.Length - 1, row + 1)];
                Vector2 normal = new Vector2(next.y - previous.y, previous.x - next.x).normalized;
                Color32 color = new Color32((byte)(section.z * 255f), 0, 0, 255);

                for (int i = 0; i < _rays.Length; i++)
                {
                    int slot = row * _rays.Length + i;
                    Vector2 radial = _rays[i];
                    Vector3 point = new Vector3(radial.x * section.x, radial.y * section.x, section.y);
                    Vector3 direction = new Vector3(radial.x * normal.x, radial.y * normal.x, normal.y);

                    if (isVase)
                    {
                        point = new Vector3(point.x, point.z, -point.y);
                        direction = new Vector3(direction.x, direction.z, -direction.y);
                    }

                    _vertices[slot] = point;
                    _normals[slot] = direction;
                    _map[slot] = new Vector2(point.x, point.y);
                    _colors[slot] = color;
                }
            }

            Mesh.vertices = _vertices;
            Mesh.normals = _normals;
            Mesh.uv = _map;
            Mesh.colors32 = _colors;
            Mesh.RecalculateBounds();
        }

        private void JoinRings()
        {
            int pitch = _rays.Length;
            int[] indices = new int[(_profile.Length - 1) * pitch * 6];
            int cursor = 0;

            for (int row = 0; row < _profile.Length - 1; row++)
            {
                for (int i = 0; i < pitch; i++)
                {
                    int start = row * pitch + i;
                    int end = row * pitch + (i + 1) % pitch;
                    indices[cursor++] = start;
                    indices[cursor++] = end;
                    indices[cursor++] = start + pitch;
                    indices[cursor++] = end;
                    indices[cursor++] = end + pitch;
                    indices[cursor++] = start + pitch;
                }
            }

            Mesh.triangles = indices;
        }
    }
}
