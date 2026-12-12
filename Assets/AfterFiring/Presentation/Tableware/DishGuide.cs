using AfterFiring.Domain;
using UnityEngine;
using UnityEngine.UI;
using Point = System.Numerics.Vector2;

namespace AfterFiring.Presentation
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasRenderer))]
    public partial class DishGuide : MaskableGraphic
    {
        private const float Tau = DishGeometry.Turn;
        private const float FrameSeconds = 1f / 24f;

        private readonly Color _dark = new Color32(23, 57, 62, 241);
        private readonly Color _light = new Color32(255, 246, 216, 255);
        private readonly Color _gold = new Color32(255, 186, 73, 255);

        private DishPiece _piece;
        private DishPalette _palette;
        private int _collection;
        private float _radius;
        private float _time;
        private float _interval;
        private bool _isPaused;
        private VertexHelper _mesh;

        private void Update()
        {
            if (_piece == null || _piece.IsHeld || _isPaused || _piece.IsComplete ||
                _piece.Motion != DishMotion.None || _piece.IsReady())
            {
                return;
            }

            _interval += Time.deltaTime;

            if (_interval >= FrameSeconds)
            {
                _time += _interval;
                _interval = 0f;
                SetVerticesDirty();
            }
        }

        public void SetPiece(DishPiece piece, DishPalette palette, int collection, bool isPaused)
        {
            _piece = piece;
            _palette = palette;
            _collection = collection;
            _isPaused = isPaused;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();

            if (_piece == null || _piece.IsComplete || _piece.Motion != DishMotion.None)
            {
                return;
            }

            _mesh = mesh;
            _radius = rectTransform.rect.width * 0.5f;

            switch (_piece.Technique)
            {
                case DishTechnique.Resist:
                    DrawBrush();
                    break;

                case DishTechnique.Branch:
                    DrawBranch();
                    break;

                case DishTechnique.Align:
                    DrawMatch();
                    break;

                case DishTechnique.Marble:
                    DrawMarble();
                    break;

                case DishTechnique.Stamp:

                    if (_piece.IsStamped == false)
                    {
                        DrawTarget(Point.Zero, _light);
                    }

                    break;

                default:
                    DrawDetail();
                    break;
            }

            _mesh = null;
        }

        private void DrawBrush()
        {
            if (_piece.Film != ResistStage.Paint)
            {
                return;
            }

            if (_piece.IsHeld)
            {
                DrawRing(_piece.Contact, BrushMask.Radius, 0.009f, _light);
            }
            else if (_piece.Mask.GetCoverage() == 0f)
            {
                Point origin = new Point(-0.54f, 0.21f);
                Point end = new Point(0.54f, -0.21f);
                DrawDashes(origin, end, new Color32(111, 73, 41, 154));
                float amount = 0.5f + 0.396f * Mathf.Sin(_time * 2.7f);
                Color ink = _palette.GetColor(_piece.Technique, _collection, _piece.Ink);
                DrawTarget(Point.Lerp(origin, end, amount), ink);
            }
        }

        private void DrawBranch()
        {
            if (_piece.Count >= 2 || _piece.IsHeld)
            {
                return;
            }

            Point start = LeafStroke.GetRoot(_piece.Count);
            LeafStroke leaf = LeafStroke.GetSample(_piece.Count);
            Point end = new Point(leaf.X, leaf.Y);
            DrawDashes(start, end, _dark);
            DrawArrow(end, end - start, _dark);
            DrawTarget(start, _light);
        }

        private void DrawMatch()
        {
            if (_piece.IsReady())
            {
                return;
            }

            for (int i = 0; i < 6; i++)
            {
                float angle = DishGeometry.Sector * i;
                Point outer = DishGeometry.GetPolar(angle, 0.525f);
                Point inner = DishGeometry.GetPolar(angle + _piece.Turn, 0.449f);
                Color ink = _gold;

                if (_piece.IsAligned())
                {
                    ink = new Color32(38, 196, 140, 255);
                }

                DrawDot(outer, 0.023f, _dark);
                DrawDot(outer, 0.014f, ink);
                DrawDot(inner, 0.021f, _light);
            }

            if (_piece.IsHeld == false)
            {
                float sign = Mathf.Sign(DishGeometry.GetSector(_piece.Turn) - _piece.Turn);
                float turn = 0.068f * Mathf.Sin(_time * 2f);
                DrawArcArrow(0.347f, turn - sign * 0.498f, turn + sign * 0.498f);
            }
        }

        private void DrawMarble()
        {
            if (_piece.IsHeld || _piece.IsReady())
            {
                return;
            }

            if (_piece.Wet.Count == 0)
            {
                DrawArcArrow(DishGeometry.DropRing, 0f, 0.908f);
            }

            DrawTarget(WetGlaze.GetCentre(_piece.Wet.FindNext()), _light);
        }

        private void DrawArcArrow(float radius, float from, float to)
        {
            DrawArc(Point.Zero, radius, from, to, 0.034f, _dark, 20);
            DrawArc(Point.Zero, radius, from, to, 0.015f, _light, 20);
            Point end = DishGeometry.GetPolar(to, radius);
            Point tangent = end - DishGeometry.GetPolar(to - 0.08f * Mathf.Sign(to - from), radius);
            DrawArrow(end, tangent, _light);
        }

        private void DrawTarget(Point point, Color tint)
        {
            float pulse = 0.073f + 0.009f * Mathf.Sin(_time * 4f);
            DrawRing(point, pulse, 0.009f, new Color32(25, 55, 62, 140));
            DrawDot(point, 0.051f, _light);
            DrawDot(point, 0.044f, _dark);
            DrawDot(point, 0.021f, tint);
        }

        private void DrawDashes(Point from, Point to, Color tint)
        {
            float length = Point.Distance(from, to);
            int steps = Mathf.Max(1, Mathf.RoundToInt(length / 0.068f));

            for (int i = 0; i < steps; i++)
            {
                Point a = Point.Lerp(from, to, i / (float)steps);
                Point b = Point.Lerp(from, to, (i + 0.48f) / steps);
                DrawLine(a, b, 0.012f, tint);
            }
        }

        private void DrawArrow(Point point, Point direction, Color tint)
        {
            Point unit = Point.Normalize(direction);
            Point offset = new Point(-unit.Y, unit.X) * 0.046f;
            Point tail = point - unit * 0.061f;
            DrawLine(tail + offset, point, 0.019f, tint);
            DrawLine(tail - offset, point, 0.019f, tint);
            DrawLine(point - unit * 0.103f, point, 0.016f, tint);
        }

        private void DrawRing(Point center, float radius, float width, Color tint)
        {
            int steps = Mathf.Clamp(Mathf.CeilToInt(radius * 200f), 24, 96);
            DrawArc(center, radius, 0, Tau, width, tint, steps);
        }

        private void DrawDot(Point center, float radius, Color tint)
        {
            DrawArc(center, radius * 0.5f, 0, Tau, radius, tint, 20);
        }

        private void DrawArc(Point center, float radius, float from, float to, float width, Color tint, int count)
        {
            int index = _mesh.currentVertCount;

            for (int i = 0; i <= count; i++)
            {
                float angle = Mathf.Lerp(from, to, i / (float)count);
                Point unit = DishGeometry.GetPolar(angle, 1f);
                AddPoint(center + unit * (radius - width * 0.5f), tint);
                AddPoint(center + unit * (radius + width * 0.5f), tint);

                if (i > 0)
                {
                    AddSegment(index);
                    index += 2;
                }
            }
        }

        private void DrawLine(Point start, Point end, float width, Color tint)
        {
            Point delta = end - start;

            if (delta.LengthSquared() < 0.000001f)
            {
                return;
            }

            Point normal = Point.Normalize(new Point(-delta.Y, delta.X)) * (width * 0.5f);
            int index = _mesh.currentVertCount;
            AddPoint(start - normal, tint);
            AddPoint(start + normal, tint);
            AddPoint(end - normal, tint);
            AddPoint(end + normal, tint);
            AddSegment(index);
        }

        private void AddPoint(Point point, Color tint)
        {
            _mesh.AddVert(new Vector3(_radius * point.X, -_radius * point.Y, 0f), tint, Vector2.zero);
        }

        private void AddSegment(int start)
        {
            _mesh.AddTriangle(start, start + 1, start + 3);
            _mesh.AddTriangle(start, start + 3, start + 2);
        }
    }
}
