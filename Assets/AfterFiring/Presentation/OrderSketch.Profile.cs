using AfterFiring.Art;
using UnityEngine;
using UnityEngine.UI;

namespace AfterFiring.Presentation
{
    public partial class OrderSketch
    {
        private VesselProfile _profile;

        private void DrawProfile(VertexHelper mesh)
        {
            float height = _profile.SketchHeight;
            float scale = height / _profile.Height;
            float offset = 0f;

            if (_profile.Lid != null)
            {
                offset = -(_profile.Lid[^1].y - _profile.Height) * scale * 0.5f;
            }

            Vector2 bottom = Vector2.up * (offset - height * 0.5f);

            if (_profile.Handle != null)
            {
                AddProfileHandle(mesh, bottom, scale, 1f);

                if (_profile.IsDoubleHandle)
                {
                    AddProfileHandle(mesh, bottom, scale, -1f);
                }
            }

            if (_profile.Spout != null)
            {
                AddProfileSpout(mesh, bottom, scale);
            }

            AddBody(mesh, height, 0f, offset);
            float rim = GetRadius(1f);
            Vector2 mouth = bottom + Vector2.up * height;
            AddOval(mesh, mouth, rim, rim * ViewSlope, Color.white);

            if (_profile.Lid == null)
            {
                Color32 shade = new Color32(186, 168, 150, 255);
                AddOval(mesh, mouth, rim - 3f, Mathf.Max(1f, rim * ViewSlope - 1.8f), shade);
            }
            else
            {
                AddProfileLid(mesh, bottom, scale);
            }
        }

        private void AddProfileHandle(VertexHelper mesh, Vector2 bottom, float scale, float side)
        {
            Vector2[] handle = _profile.Handle;

            for (int i = 0; i < handle.Length; i++)
            {
                Vector2 before = handle[Mathf.Max(0, i - 1)];
                Vector2 after = handle[Mathf.Min(handle.Length - 1, i + 1)];
                Vector2 normal = Vector2.Perpendicular(after - before).normalized * 0.094f;
                Vector2 center = handle[i];
                center.x *= side;
                normal.x *= side;
                mesh.AddVert(bottom + (center + normal) * scale, Color.white, Vector2.zero);
                mesh.AddVert(bottom + (center - normal) * scale, new Color(.86f, .86f, .86f), Vector2.zero);

                if (i > 0)
                {
                    AddStrip(mesh, 2);
                }
            }
        }

        private void AddProfileSpout(VertexHelper mesh, Vector2 bottom, float scale)
        {
            Vector3[] spout = _profile.Spout;

            for (int i = 0; i < spout.Length; i++)
            {
                Vector2 before = spout[Mathf.Max(0, i - 1)];
                Vector2 after = spout[Mathf.Min(spout.Length - 1, i + 1)];
                Vector2 center = spout[i];
                Vector2 normal = Vector2.Perpendicular(after - before).normalized * spout[i].z;
                mesh.AddVert(bottom + (center + normal) * scale, new Color(.87f, .87f, .87f), Vector2.zero);
                mesh.AddVert(bottom + (center - normal) * scale, Color.white, Vector2.zero);

                if (i > 0)
                {
                    AddStrip(mesh, 2);
                }
            }

            Vector2 mouth = bottom + (Vector2)spout[^1] * scale;
            AddOval(mesh, mouth, 5f, 2.8f, new Color32(186, 168, 150, 255));
        }

        private void AddProfileLid(VertexHelper mesh, Vector2 bottom, float scale)
        {
            Vector2[] lid = _profile.Lid;

            for (int i = 0; i < lid.Length; i++)
            {
                Vector2 point = lid[i];
                Vector2 center = bottom + Vector2.up * point.y * scale;
                Vector2 edge = Vector2.right * point.x * scale;
                mesh.AddVert(center + edge, new Color(.87f, .87f, .87f), Vector2.zero);
                mesh.AddVert(center - edge, Color.white, Vector2.zero);

                if (i > 0)
                {
                    AddStrip(mesh, 2);
                }
            }
        }
    }
}
