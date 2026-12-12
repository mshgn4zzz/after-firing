using System.Collections;
using System.Collections.Generic;
using AfterFiring.Application;
using AfterFiring.Domain;
using UnityEngine;
using Point = System.Numerics.Vector2;

namespace AfterFiring.Editor.QA
{
    public partial class AfterFiringSmokeRun
    {
        private IEnumerator ExerciseHandwork()
        {
            yield return CompleteDish();
            int[] sets = { 16, 24, 32, 40, 48, 56, 64, 72, 2 };

            foreach (int set in sets)
            {
                yield return SelectSet(set);
                yield return CompleteDish();
            }

            yield return SelectSet(2, 4);
            yield return SelectSet(3, 2);
            yield return SelectSet(4, 4);
            yield return SelectSet(6, 2);
            yield return SelectSet(7, 5);
            yield return SelectSet(8, 2);
            yield return SelectSet(65, 5);
            Debug.Log("PASS All tableware techniques through simulated touch.");
        }

        private IEnumerator SelectSet(int set, int last = 0)
        {
            Click("Dish album");
            yield return Wait(4);
            int page = set / SetCatalogue.PerCollection;
            int shift = (page - _studio.AlbumPage + SetCatalogue.Collections) % SetCatalogue.Collections;

            for (int i = 0; i < shift; i++)
            {
                Click("Next page");
                yield return Wait(3);
            }

            int slot = set % SetCatalogue.PerCollection;
            Click($"Set {slot}");
            yield return Wait(4);
            Click("Play set");
            yield return Wait(4);
            Require(_studio.Table.Set == set, $"Expected album set {set}.");

            while (_studio.Table.Order <= last && last > 0)
            {
                yield return CompleteDish();

                if (_studio.Table.Order == last)
                {
                    break;
                }

                Click("Dish action");
                yield return Wait(4);
                Require(_studio.Table.Set == set, $"Unexpected jump from {set}.");
            }
        }

        private IEnumerator CompleteDish()
        {
            TableSession table = _studio.Table;
            int start = table.Step;
            int balance = _studio.GetFrame().Profile.Balance;

            for (int index = start; index < table.Task.Count; index++)
            {
                DishPiece piece = table.Piece;
                string file = $"16-{table.Set}-{table.Order}-{index}-{piece.Technique}";
                Capture(file + "-start");
                yield return UseTechnique(piece);
                yield return Wait(3);
                Require(piece.IsReady(), $"Unable to finish {file}, count {piece.Count} / {piece.TargetCount}.");
                Capture(file + "-done");

                if (piece.IsComplete == false)
                {
                    Click("Dish action");
                    yield return Wait(4);

                    if (index + 1 == table.Task.Count)
                    {
                        yield return Wait(42);
                    }
                }
            }

            Require(table.Piece.IsComplete, $"Set {table.Set}, piece {table.Order} did not finish.");
            Require(_studio.GetFrame().Profile.Balance > balance, "Handwork fee is missing.");
            Capture($"17-{table.Set}-{table.Order}-done");
        }

        private IEnumerator UseTechnique(DishPiece piece)
        {
            Point start;
            Point end;

            switch (piece.Technique)
            {
                case DishTechnique.Dip:
                    yield return MoveNib(new Point(0f, 0.81f), piece.GetTarget(0));
                    break;

                case DishTechnique.Resist:
                    yield return Stroke(new Vector2(-0.49f, -0.75f), new Vector2(0.86f, -0.75f),
                        new Vector2(0.86f, -0.39f), new Vector2(-0.86f, -0.39f), new Vector2(-0.91f, 0),
                        new Vector2(0.91f, 0), new Vector2(0.86f, 0.39f), new Vector2(-0.86f, 0.39f),
                        new Vector2(-0.81f, 0.78f), new Vector2(0.81f, 0.78f));
                    Click("Dish action");
                    yield return Wait(35);
                    break;

                case DishTechnique.Branch:
                    yield return MoveNib(LeafStroke.GetRoot(0), new Point(-0.276f, -0.767f));
                    yield return MoveNib(LeafStroke.GetRoot(1), new Point(0.285f, -0.608f));
                    break;

                case DishTechnique.Marble:
                case DishTechnique.Etch:
                case DishTechnique.Bridge:
                    var positions = new List<Vector2>();

                    for (int i = 0; i <= 50; i++)
                    {
                        Point position = piece.GetPathPoint(i / 50f);

                        if (piece.Technique == DishTechnique.Marble)
                        {
                            position = DishGeometry.GetPolar(i * DishGeometry.Turn / 49f, DishGeometry.DropRing);
                        }

                        positions.Add(new Vector2(position.X, position.Y));
                    }

                    yield return Stroke(positions.ToArray());
                    break;

                case DishTechnique.Signature:

                    for (int row = 0; row < 3; row++)
                    {
                        yield return TapTable($"Ink {row + 1}");
                        var line = new List<Vector2>();

                        for (int i = 0; i <= 18; i++)
                        {
                            float x = i / 9f - 1f;
                            float y = Mathf.Sin(4.5f * x) * 0.147f + (row - 1) * 0.214f;
                            line.Add(new Vector2(x * 0.59f, y));
                        }

                        yield return Stroke(line.ToArray());
                    }

                    break;

                case DishTechnique.Stamp:
                    yield return Stroke(Vector2.zero, Vector2.right * 0.13f);
                    break;

                case DishTechnique.Lift:
                case DishTechnique.Twins:
                    yield return MoveNib(Point.Zero, piece.GetTarget(0));
                    break;

                case DishTechnique.Align:
                    yield return MoveNib(Point.Zero, new Point(-0.325f, 0f));
                    yield return Wait(45);
                    break;

                default:
                    for (int i = 0; i < piece.TargetCount; i++)
                    {
                        end = piece.GetTarget(i);
                        start = end;

                        switch (piece.Technique)
                        {
                            case DishTechnique.Drip:
                                start = new Point(end.X, DishPiece.Lip);
                                break;

                            case DishTechnique.Emboss:
                                end.X += piece.GetEmbossRadius(i);
                                break;

                            case DishTechnique.Mend:
                                start = DishGeometry.GetPolar(DishGeometry.Turn * i / DishPiece.Fragments, 0.68f);
                                end = DishGeometry.Rotate(start, -piece.GetValue(i));
                                break;

                            case DishTechnique.Mix:
                                int ink = (piece.Variant + i + 1) % 3;
                                yield return TapTable($"Ink {ink + 1}");
                                start = new Point(-0.59f, end.Y);
                                end.X = 0.59f;
                                break;

                            case DishTechnique.Shape:
                                start = new Point(piece.GetValue(i), end.Y);
                                break;
                        }

                        yield return MoveNib(start, end);
                    }

                    break;
            }
        }

        private IEnumerator MoveNib(Point start, Point end)
        {
            Vector2 first = new Vector2(start.X, start.Y);
            Vector2 second = new Vector2(end.X, end.Y);
            yield return Stroke(first, Vector2.Lerp(first, second, 0.5f), second);
        }
    }
}
