using AfterFiring.Domain;
using UnityEngine;
using Point = System.Numerics.Vector2;

namespace AfterFiring.Presentation
{
    public partial class DishGuide
    {
        private void DrawDetail()
        {
            if (_piece.IsReady())
            {
                return;
            }

            switch (_piece.Technique)
            {
                case DishTechnique.Dip:
                    DrawDip();
                    break;

                case DishTechnique.Etch:
                case DishTechnique.Bridge:
                    DrawPath();
                    break;

                case DishTechnique.Mix:
                    DrawMixture();
                    break;

                case DishTechnique.Mend:
                    DrawShards();
                    break;

                case DishTechnique.Signature:

                    if (_piece.Count == 0 && _piece.IsHeld == false)
                    {
                        DrawDashes(new Point(-0.4f, 0.2f), new Point(0.4f, -0.2f), _dark);
                        DrawTarget(new Point(-0.4f, 0.2f), _gold);
                    }

                    break;

                default:
                    DrawMarks();
                    break;
            }
        }

        private void DrawDip()
        {
            Point goal = _piece.GetTarget(0);
            Point start = new Point(-0.665f, goal.Y - goal.X * 0.665f);
            Point end = new Point(0.665f, goal.Y + goal.X * 0.665f);
            DrawLine(start, end, 0.018f, _dark);
            DrawDashes(start, end, _light);
            DrawTarget(goal, _gold);

            if (_piece.IsHeld == false)
            {
                DrawArrow(new Point(goal.X, goal.Y + 0.113f), -Point.UnitY, _dark);
            }
        }

        private void DrawPath()
        {
            for (int i = 0; i < DishPath.Segments; i++)
            {
                if (_piece.Path.IsCovered(i))
                {
                    continue;
                }

                Point a = _piece.GetPathPoint((i + 0.17f) / DishPath.Segments);
                Point b = _piece.GetPathPoint((i + 0.83f) / DishPath.Segments);
                DrawLine(a, b, 0.021f, _dark);
                DrawLine(a, b, 0.009f, _light);
            }

            DrawTarget(_piece.Path.FindGap(), _gold);
        }

        private void DrawMixture()
        {
            int band = _piece.Count;
            Point center = _piece.GetTarget(band);
            Point start = new Point(-0.607f, center.Y);
            Point end = new Point(0.607f, center.Y);
            int ink = _piece.GetMixInk();
            Color target = _palette.GetColor(DishTechnique.Mix, _collection, ink);
            DrawDashes(start, end, _dark);
            DrawArrow(end, Point.UnitX, _dark);
            DrawDot(start, 0.091f, _light);
            DrawDot(start, 0.078f, target);
            DrawRing(start, 0.092f, 0.009f, _dark);
        }

        private void DrawShards()
        {
            for (int i = 0; i < DishPiece.Fragments; i++)
            {
                if (_piece.GetInk(i) >= 0)
                {
                    continue;
                }

                float angle = Tau * i / DishPiece.Fragments;
                float position = angle + _piece.GetValue(i);
                DrawTarget(DishGeometry.GetPolar(angle, 0.93f), _gold);
                DrawDot(DishGeometry.GetPolar(position, 0.786f), 0.046f, _dark);

                if (_piece.IsHeld == false)
                {
                    DrawArcArrow(0.784f, position, angle);
                }
            }
        }

        private void DrawMarks()
        {
            for (int i = 0; i < _piece.TargetCount; i++)
            {
                if (_piece.GetInk(i) >= 0)
                {
                    continue;
                }

                Point goal = _piece.GetTarget(i);
                Point origin = goal;

                switch (_piece.Technique)
                {
                    case DishTechnique.Drip:
                        origin = new Point(goal.X, DishPiece.Lip);
                        DrawDashes(origin, goal, _dark);
                        DrawRing(goal, 0.076f, 0.009f, _gold);
                        break;

                    case DishTechnique.Emboss:
                        DrawRing(goal, _piece.GetEmbossRadius(i), 0.009f, _dark);
                        break;

                    case DishTechnique.Shape:
                        origin = new Point(_piece.GetValue(i), goal.Y);
                        DrawDashes(origin, goal, _dark);
                        DrawRing(goal, 0.062f, 0.012f, _gold);
                        DrawDot(goal, 0.018f, _dark);
                        break;

                    case DishTechnique.Lift:
                    case DishTechnique.Twins:
                        origin = Point.Zero;
                        DrawDashes(origin, goal, _dark);
                        DrawArrow(goal, goal, _dark);
                        break;
                }

                if (i == _piece.FindTarget() && _piece.IsHeld == false)
                {
                    DrawTarget(origin, _gold);
                }
                else
                {
                    DrawRing(origin, 0.051f, 0.011f, _dark);
                    DrawRing(origin, 0.041f, 0.009f, _light);
                }
            }
        }
    }
}
