using System;
using System.Numerics;
using AfterFiring.Application;
using AfterFiring.Domain;

namespace AfterFiring.Tests
{
    public partial class StudioCoreChecks
    {
        private static void PressDish(StudioSession session, Vector2 point)
        {
            bool isPressed = session.Apply(new StudioAction(StudioCommand.DishPress, point.X, point.Y));
            Check(isPressed, $"Missed press on {session.Table.Piece.Technique} at {point}.");
        }

        private static void MoveDish(StudioSession session, Vector2 point)
        {
            session.Apply(new StudioAction(StudioCommand.DishMove, point.X, point.Y));
        }

        private static void ReleaseDish(StudioSession session, Vector2 point)
        {
            Check(session.Apply(new StudioAction(StudioCommand.DishRelease, point.X, point.Y)), "Missed release.");
        }

        private static void DrawLine(StudioSession session, Vector2 start, Vector2 end)
        {
            PressDish(session, start);
            MoveDish(session, end);
            ReleaseDish(session, end);
        }

        private static void MakeFeather(StudioSession session, int segments)
        {
            Vector2 point = WetGlaze.GetCentre(0);
            PressDish(session, point);

            for (int i = 1; i <= segments; i++)
            {
                point = DishGeometry.GetPolar(i * DishGeometry.Turn / 124f, DishGeometry.DropRing);
                MoveDish(session, point);
            }

            ReleaseDish(session, point);
        }

        private static void CoverDish(StudioSession session)
        {
            Vector2 point = new Vector2(-0.52f, -0.78f);
            PressDish(session, point);

            for (int i = 0; i <= 4; i++)
            {
                float y = -0.78f + i * 0.39f;
                float sign = 1 - i % 2 * 2;
                MoveDish(session, new Vector2(-sign * 0.88f, y));
                point = new Vector2(sign * 0.88f, y);
                MoveDish(session, point);
            }

            ReleaseDish(session, point);
        }

        private static void FinishDish(StudioSession session)
        {
            for (int step = 0; step < session.Table.Task.Count; step++)
            {
                DishPiece piece = session.Table.Piece;
                DrawPiece(session, piece);
                session.Tick(1f);
                Check(piece.IsReady(), $"Unsolved {piece.Technique} in set {session.Table.Set}, " +
                    $"order {session.Table.Order}. {piece.Count} / {piece.TargetCount}.");

                if (piece.IsComplete == false)
                {
                    Apply(session, StudioCommand.AdvanceDish);
                    session.Tick(1f);
                }
            }

            Check(session.Table.Piece.IsComplete, "Unfinished request.");
        }

        private static void DrawPiece(StudioSession session, DishPiece piece)
        {
            Vector2 start;

            switch (piece.Technique)
            {
                case DishTechnique.Resist:
                    CoverDish(session);
                    DrawLine(session, new Vector2(0.78f, 0f), new Vector2(-0.77f, 0f));
                    break;

                case DishTechnique.Branch:
                    DrawLine(session, LeafStroke.GetRoot(0), new Vector2(-0.26f, -0.74f));
                    DrawLine(session, LeafStroke.GetRoot(1), new Vector2(0.27f, -0.6f));
                    break;

                case DishTechnique.Marble:
                    MakeFeather(session, 126);
                    break;

                case DishTechnique.Stamp:
                    DrawLine(session, Vector2.Zero, Vector2.Zero);
                    break;

                case DishTechnique.Align:
                    DrawLine(session, Vector2.Zero, new Vector2(-DishPiece.FitAngle / 1.3f, 0f));
                    break;

                case DishTechnique.Dip:
                    DrawLine(session, new Vector2(0f, 0.81f), piece.GetTarget(0));
                    break;

                case DishTechnique.Etch:
                case DishTechnique.Bridge:
                    PressDish(session, piece.GetPathPoint(0f));

                    for (int i = 1; i < 100; i++)
                    {
                        MoveDish(session, piece.GetPathPoint(i / 100f));
                    }

                    ReleaseDish(session, piece.GetPathPoint(1f));
                    break;

                case DishTechnique.Lift:
                case DishTechnique.Twins:
                    DrawLine(session, Vector2.Zero, piece.GetTarget(0));
                    break;

                case DishTechnique.Signature:

                    for (int i = 0; i < 3; i++)
                    {
                        float y = (i - 1) * 0.26f;
                        DrawLine(session, new Vector2(-0.51f, y), new Vector2(0.51f, y));
                    }

                    break;

                default:
                    for (int i = 0; i < piece.TargetCount; i++)
                    {
                        Vector2 target = piece.GetTarget(i);

                        switch (piece.Technique)
                        {
                            case DishTechnique.Shape:
                                start = new Vector2(0.21f, target.Y);
                                break;

                            case DishTechnique.Mix:
                                int ink = (piece.Variant + i + 1) % 3;

                                if (ink != piece.Ink)
                                {
                                    Apply(session, StudioCommand.SelectGlaze, ink);
                                }

                                start = new Vector2(-0.59f, target.Y);
                                target = new Vector2(0.61f, target.Y);
                                break;

                            case DishTechnique.Emboss:
                                start = target;
                                target.X += piece.GetEmbossRadius(i);
                                break;

                            case DishTechnique.Mend:
                                start = DishGeometry.GetPolar(DishGeometry.Turn * i / DishPiece.Fragments, 0.68f);
                                target = DishGeometry.Rotate(start, -piece.GetValue(i));
                                break;

                            case DishTechnique.Drip:
                                start = new Vector2(target.X, DishPiece.Lip);
                                break;

                            default:
                                start = target;
                                break;
                        }

                        DrawLine(session, start, target);
                    }

                    break;
            }
        }
    }
}
