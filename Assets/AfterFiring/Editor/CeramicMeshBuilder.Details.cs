using AfterFiring.Art;
using UnityEngine;

namespace AfterFiring.Editor
{
    public partial class CeramicMeshBuilder
    {
        private const int SpoutSegments = 32;
        private const float Wall = 0.045f;
        private const float Lip = Wall * 0.5f;

        public void AddDetails(VesselProfile profile)
        {
            for (int i = 0; i < _uv.Count; i++)
            {
                if (_regions[i].x > 0f)
                {
                    _uv[i] = new Vector2(_uv[i].x, profile.GetGlazeHeight(_uv[i].y));
                }
            }

            if (profile.Flutes > 0)
            {
                FluteRim(profile.Height, profile.Flutes);
            }

            if (profile.Handle != null)
            {
                AddHandle(profile.Handle);

                if (profile.IsDoubleHandle)
                {
                    var second = new Vector2[profile.Handle.Length];

                    for (int i = 0; i < second.Length; i++)
                    {
                        second[i] = new Vector2(-profile.Handle[i].x, profile.Handle[i].y);
                    }

                    AddHandle(second);
                }
            }

            if (profile.Lid != null)
            {
                Vector2[] lid = SmoothProfile(profile.Lid, SamplesPerProfileSpan);
                AddLatheStrip(lid, 0, lid.Length - 1, profile.Lid[^1].y, Vector2.zero);
            }

            if (profile.Spout != null)
            {
                AddSpout(profile.Spout);
            }
        }

        private static Vector2 GetAxis(Vector3[] spout, int index)
        {
            Vector2 previous = spout[Mathf.Max(0, index - 1)];
            Vector2 next = spout[Mathf.Min(spout.Length - 1, index + 1)];
            return (next - previous).normalized;
        }

        private void FluteRim(float height, int count)
        {
            const float amplitude = 0.043f;

            for (int i = 0; i < _positions.Count; i++)
            {
                Vector3 p = _positions[i];
                float t = Mathf.InverseLerp(0.56f * height, height, p.y);

                if (t <= 0f)
                {
                    continue;
                }

                float phase = Mathf.Atan2(p.z, p.x) * count;
                float crest = Mathf.Cos(phase) * amplitude * t * t;
                Vector3 radial = new Vector3(p.x, 0f, p.z).normalized;
                Vector3 tangent = new Vector3(-radial.z, 0f, radial.x);
                Vector3 normal = _normals[i];
                Vector3 lift = Vector3.up + radial * 0.445f;
                float turn = amplitude * t * t * Mathf.Sin(phase) * count / Mathf.Max(0.6f, p.magnitude);
                _positions[i] = p + lift * crest;
                _normals[i] = (normal + tangent * (turn * Vector3.Dot(normal, lift))).normalized;
            }
        }

        private void AddSpout(Vector3[] profile)
        {
            for (int i = 0; i < profile.Length; i++)
            {
                Vector3 previous = profile[Mathf.Max(0, i - 1)];
                Vector3 next = profile[Mathf.Min(profile.Length - 1, i + 1)];
                float slope = (next.z - previous.z) / Vector2.Distance(previous, next);
                float t = i / (profile.Length - 1f);
                AddSpoutRing(profile[i], GetAxis(profile, i), new Vector2(1f, -slope).normalized, t, false);
            }

            Vector3 lip = profile[^1];
            Vector2 axis = GetAxis(profile, profile.Length - 1);

            for (int i = 1; i < 6; i++)
            {
                float angle = Mathf.PI * i / 6f;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector3 bend = lip + (Vector3)axis * (Lip * direction.y);
                bend.z -= Lip * (1f - direction.x);
                AddSpoutRing(bend, axis, direction, 1f, false);
            }

            for (int i = profile.Length - 1; i >= 0; i--)
            {
                Vector3 point = profile[i];
                point.z -= Wall;
                float t = i / (profile.Length - 1f);
                AddSpoutRing(point, GetAxis(profile, i), Vector2.left, t, true);
            }
        }

        private void AddSpoutRing(Vector3 point, Vector2 axis, Vector2 normal, float t, bool isInner)
        {
            int start = _positions.Count;
            Vector3 side = new Vector3(axis.y, -axis.x, 0f);
            Vector3 center = new Vector3(point.x, point.y, 0f);
            Vector2 region = Vector2.zero;

            if (isInner)
            {
                region = Vector2.up;
            }

            for (int i = 0; i <= SpoutSegments; i++)
            {
                float turn = Tau * (i % SpoutSegments) / SpoutSegments;
                Vector3 radial = side * Mathf.Cos(turn) + Vector3.forward * Mathf.Sin(turn);
                Vector3 light = radial * normal.x + (Vector3)axis * normal.y;
                Vector2 uv = new Vector2(i / (float)SpoutSegments, t);
                AddVertex(center + radial * point.z, light, uv, region);
            }

            if (t > 0f || isInner)
            {
                StitchRings(start, SpoutSegments, true, true);
            }
        }
    }
}
