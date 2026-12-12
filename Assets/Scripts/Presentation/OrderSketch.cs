using AfterFiring.Art;
using AfterFiring.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace AfterFiring.Presentation
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasRenderer))]
    public partial class OrderSketch : MaskableGraphic
    {
        private const int Columns = 36;
        private const int Rows = 40;
        private const float ViewSlope = 0.16f;
        private const float BodyHeight = 114f;
        private const float JarHeight = 108f;
        private const float PitcherScale = BodyHeight / 2.10f;

        private readonly Color32 _porcelain = new Color32(255, 242, 219, 255);
        private readonly Color32[] _colors = new Color32[GlazeCanvas.ChannelCount];
        private readonly Vector2[] _pitcher =
        {
            new(.52f, 0f), new(.56f, .102f), new(.719f, .282f), new(.806f, .461f), new(.858f, .68f),
            new(.87f, .886f), new(.842f, 1.084f), new(.766f, 1.286f), new(.55f, 1.621f), new(.512f, 1.764f),
            new(.536f, 1.902f), new(.596f, 1.998f), new(.647f, 2.054f), new(.618f, 2.10f)
        };
        private readonly Vector2[] _goblet =
        {
            new(.54f, 0f), new(.578f, .027f), new(.57f, .068f), new(.302f, .151f), new(.187f, .206f),
            new(.15f, .278f), new(.154f, .364f), new(.207f, .434f), new(.527f, .621f), new(.685f, .755f),
            new(.785f, .924f), new(.829f, 1.127f), new(.825f, 1.34f), new(.762f, 1.731f), new(.786f, 1.891f),
            new(.831f, 1.988f), new(.805f, 2.04f)
        };
        private readonly Vector2[] _jar =
        {
            new(.723f, 0f), new(.771f, .091f), new(.942f, .19f), new(1.016f, .288f), new(1.051f, .45f),
            new(1.06f, .715f), new(1.049f, .945f), new(1.003f, 1.066f), new(.901f, 1.16f), new(.766f, 1.218f),
            new(.697f, 1.27f), new(.696f, 1.33f), new(.768f, 1.36f), new(.801f, 1.406f), new(.796f, 1.45f),
            new(.758f, 1.48f), new(.694f, 1.486f)
        };

        private GlazeOrder _order;
        private Texture2D _design;
        private Color32[] _pixels;
        private bool _isPlain;

        public override Texture mainTexture
        {
            get
            {
                if (_design != null)
                {
                    return _design;
                }

                return base.mainTexture;
            }
        }

        protected override void OnDestroy()
        {
            if (_design != null)
            {
                Destroy(_design);
            }

            base.OnDestroy();
        }

        public void SetOrder(GlazeOrder order, bool isPlain)
        {
            if (order == _order && isPlain == _isPlain)
            {
                return;
            }

            _order = order;
            _profile = VesselProfile.Create(order.Form);
            _isPlain = isPlain;
            UpdatePattern();
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();

            if (_order == null)
            {
                return;
            }

            if (_profile != null)
            {
                DrawProfile(mesh);
                return;
            }

            float height = BodyHeight;
            float center = 0f;

            switch (_order.Form)
            {
                case VesselForm.Cup:
                    center = -16f;
                    AddHandle(mesh, center);
                    break;

                case VesselForm.Bowl:
                    height = 80f;
                    break;

                case VesselForm.Pitcher:
                    center = -14f;
                    AddPitcherHandle(mesh, center);
                    break;

                case VesselForm.Jar:
                    height = JarHeight;
                    break;
            }

            AddBody(mesh, height, center);
            float rim = GetRadius(1f);
            Vector2 mouth = new Vector2(center, height * 0.5f);
            AddOval(mesh, mouth, rim, rim * ViewSlope, Color.white);
            AddOval(mesh, mouth, rim - 3f, rim * ViewSlope - 1.8f, new Color32(186, 168, 150, 255));
        }

        private static void AddStrip(VertexHelper mesh, int previousRow)
        {
            int index = mesh.currentVertCount - 1;
            mesh.AddTriangle(index - previousRow - 1, index - 1, index);
            mesh.AddTriangle(index - previousRow - 1, index, index - previousRow);
        }

        private static float SampleRadius(Vector2[] outline, float v, float height, int rim = -1)
        {
            if (rim < 0)
            {
                rim = outline.Length - 1;
            }

            float fullHeight = outline[rim].y;
            float y = v * fullHeight;
            int row = 1;

            while (row < rim && outline[row].y < y)
            {
                row++;
            }

            Vector2 start = outline[row - 1];
            Vector2 end = outline[row];
            float t = Mathf.InverseLerp(start.y, end.y, y);
            return Mathf.Lerp(start.x, end.x, t) * height / fullHeight;
        }

        private static float GetSpoutLength(float v, float depth)
        {
            float across = depth / (.32f * PitcherScale);
            float taper = Mathf.Clamp01(1f - across * across);
            float along = Mathf.InverseLerp(1.76f, 2.10f, v * 2.10f);
            return .256f * PitcherScale * along * along * taper * taper;
        }

        private static void AddPitcherHandle(VertexHelper mesh, float center)
        {
            Vector2 basePoint = new Vector2(center, -BodyHeight * .5f);
            Vector2 top = new Vector2(.49f, 1.875f);
            Vector2 bottom = new Vector2(.77f, .445f);
            Vector2 upperControl = new Vector2(1.7f, 2.06f);
            Vector2 lowerControl = new Vector2(1.28f, .91f);

            for (int step = 0; step <= Columns; step++)
            {
                float t = (float)step / Columns;
                Vector2 upper = Vector2.Lerp(top, upperControl, t);
                Vector2 middle = Vector2.Lerp(upperControl, lowerControl, t);
                Vector2 lower = Vector2.Lerp(lowerControl, bottom, t);
                Vector2 start = Vector2.Lerp(upper, middle, t);
                Vector2 end = Vector2.Lerp(middle, lower, t);
                Vector2 point = basePoint + Vector2.Lerp(start, end, t) * PitcherScale;
                Vector2 edge = Vector2.Perpendicular(end - start).normalized * (.1f * PitcherScale);
                Color tint = Color.Lerp(Color.white, new Color(.8f, .8f, .8f), t);
                mesh.AddVert(point - edge, tint, Vector2.zero);
                mesh.AddVert(point + edge, tint, Vector2.zero);

                if (step > 0)
                {
                    AddStrip(mesh, 2);
                }
            }
        }

        private static void AddHandle(VertexHelper mesh, float center)
        {
            Vector2 anchor = new Vector2(center + 42f, 9f);

            for (int step = 0; step <= Columns; step++)
            {
                float angle = Mathf.PI * step / Columns;
                Vector2 direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                float light = 0.9f + 0.1f * direction.y;
                Color tint = new Color(light, light, light, 1f);
                mesh.AddVert(anchor + direction * 27f, tint, Vector2.zero);
                mesh.AddVert(anchor + direction * 40f, tint, Vector2.zero);

                if (step > 0)
                {
                    AddStrip(mesh, 2);
                }
            }
        }

        private void AddOval(VertexHelper mesh, Vector2 center, float width, float height, Color32 tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(center, tint, Vector2.zero);

            for (int step = 0; step <= Columns; step++)
            {
                float angle = 2f * Mathf.PI * step / Columns;
                Vector2 offset = new Vector2(Mathf.Sin(angle) * width, Mathf.Cos(angle) * height);

                if (_order.Form == VesselForm.Pitcher && offset.x < 0f)
                {
                    offset.x -= GetSpoutLength(1f, Mathf.Cos(angle) * width);
                }

                if (_profile != null && _profile.Flutes > 0)
                {
                    offset.y += Mathf.Cos(_profile.Flutes * angle) * 2.6f;
                }

                mesh.AddVert(center + offset, tint, Vector2.zero);

                if (step > 0)
                {
                    mesh.AddTriangle(start, start + step, start + step + 1);
                }
            }
        }

        private void UpdatePattern()
        {
            int width = _order.Width / 2;
            int height = _order.Height;

            if (_design == null || _design.width != width || _design.height != height)
            {
                if (_design != null)
                {
                    Destroy(_design);
                }

                _design = new Texture2D(width, height, TextureFormat.RGBA32, true)
                {
                    name = "Customer glaze reference",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Trilinear
                };
                _pixels = new Color32[width * height];
                SetMaterialDirty();
            }

            for (int channel = 0; channel < _colors.Length; channel++)
            {
                _colors[channel] = GlazePalette.GetColor(_order.GetPigment(channel));
            }

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int target = _order.GetTarget(width + x, y);
                    Color32 tint = _porcelain;

                    if (_isPlain == false && target != GlazeOrder.Bare)
                    {
                        tint = _colors[target];
                    }

                    _pixels[y * width + x] = tint;
                }
            }

            _design.SetPixels32(_pixels);
            _design.Apply();
        }

        private void AddBody(VertexHelper mesh, float height, float center, float offset = 0f)
        {
            for (int row = 0; row <= Rows; row++)
            {
                float v = (float)row / Rows;
                float radius = GetRadius(v);
                float y = height * (v - 0.5f) + offset;
                float textureHeight = v;

                if (_profile != null)
                {
                    textureHeight = _profile.GetGlazeHeight(v);
                }

                for (int column = 0; column <= Columns; column++)
                {
                    float u = (float)column / Columns;
                    float side = -Mathf.Cos(Mathf.PI * u);
                    float depth = Mathf.Sin(Mathf.PI * u);
                    float light = 0.84f + 0.16f * depth - 0.05f * side;
                    light *= 0.91f + 0.09f * Mathf.SmoothStep(0f, 1f, v * 5f);
                    Vector2 point = new Vector2(center + radius * side, y - radius * ViewSlope * depth);

                    if (_profile != null && _profile.Flutes > 0)
                    {
                        float lift = Mathf.InverseLerp(0.56f, 1f, v);
                        point.y += Mathf.Cos(_profile.Flutes * Mathf.PI * u) * lift * lift * 2.6f;
                    }

                    if (_order.Form == VesselForm.Pitcher && side < 0f)
                    {
                        point.x -= GetSpoutLength(v, depth * radius);
                    }

                    mesh.AddVert(point, new Color(light, light, light, 1f), new Vector2(u, textureHeight));

                    if (row > 0 && column > 0)
                    {
                        AddStrip(mesh, Columns + 1);
                    }
                }
            }
        }

        private float GetRadius(float height)
        {
            if (_profile != null)
            {
                return SampleRadius(_profile.Outline, height, _profile.SketchHeight, _profile.Rim);
            }

            switch (_order.Form)
            {
                case VesselForm.Pitcher:
                    return SampleRadius(_pitcher, height, BodyHeight);

                case VesselForm.Goblet:
                    return SampleRadius(_goblet, height, BodyHeight);

                case VesselForm.Jar:
                    return SampleRadius(_jar, height, JarHeight);

                case VesselForm.Bowl:
                    return 29f + 47f * Mathf.Sqrt(1f - (1f - height) * (1f - height));

                case VesselForm.Tumbler:
                    return 30f + 12f * height;

                case VesselForm.BudVase:
                    return 28f + 40f * Mathf.Sin(Mathf.PI * Mathf.Pow(height, 0.75f)) -
                        12f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.65f, 0.86f, height)) +
                        12f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.89f, 1f, height));

                case VesselForm.Vase:
                    return 21f + 23f * Mathf.Sin(Mathf.PI * Mathf.Pow(height, 0.66f)) -
                        9f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 0.85f, height)) +
                        6f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.86f, 1f, height));

                default:
                    return 34f + 17f * Mathf.SmoothStep(0f, 1f, Mathf.Sqrt(height * 3f)) +
                        3f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.85f, 1f, height));
            }
        }
    }
}
