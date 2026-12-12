using System;
using AfterFiring.Art;
using AfterFiring.Domain;
using UnityEngine;
using Point = System.Numerics.Vector2;

namespace AfterFiring.Presentation
{
    public partial class DishPrinter
    {
        private static Vector4 GetLeaf(DishPiece piece, int index, bool isPrint)
        {
            LeafStroke leaf = piece.Print.Left;

            if (index == 1)
            {
                leaf = piece.Print.Right;
            }

            if (isPrint)
            {
                Point delta = new Point(leaf.X, leaf.Y) - LeafStroke.GetRoot(index);
                float span = Mathf.Clamp(delta.Length(), 0.17f, 0.31f);
                float height = -0.222f - (span - 0.17f) * 0.345f;
                return new Vector4(0.029f, height, leaf.Bend * 0.57f, leaf.Ink);
            }

            if (index >= piece.Count)
            {
                if (piece.IsHeld == false || index != piece.Count || piece.Preview.X == 0f)
                {
                    return new Vector4(0f, 0f, 0f, -1f);
                }

                leaf = piece.Preview;
            }

            return new Vector4(leaf.X, leaf.Y, leaf.Bend, leaf.Ink);
        }

        private void Print(DishPiece piece, int index, RenderTexture[] surfaces)
        {
            RenderTexture target = surfaces[index];
            _palette.SetColors(_material, piece, _page);
            _material.SetVector("_State", new Vector4(piece.Tilt, piece.Depth, piece.Variant, piece.Polish));
            _material.SetVector("_Step", Vector4.zero);
            UpdateField(piece);

            switch (piece.Technique)
            {
                case DishTechnique.Resist:
                    SetStep((int)piece.Film, piece.Peel);
                    Draw(_bisque, target, "Coat");
                    break;

                case DishTechnique.Branch:
                    SetLeaves(piece, false);
                    Texture ground = _plate;

                    if (_current.Set == 0)
                    {
                        ground = _lemons;
                    }

                    Draw(ground, target, "Leaves");
                    break;

                case DishTechnique.Marble:
                    Draw(_feather, target, "Feather");
                    break;

                case DishTechnique.Stamp:
                    PrintStamp(piece, index, surfaces);
                    break;

                case DishTechnique.Align:
                case DishTechnique.Lift:
                    _material.SetTexture("_Inset", surfaces[0]);
                    float scale = DishPiece.SaucerScale;

                    if (piece.Technique == DishTechnique.Lift)
                    {
                        scale = piece.GetLiftScale();
                    }

                    SetStep(piece.Turn, piece.Bloom, scale);
                    Draw(surfaces[1], target, "Stack");
                    break;

                case DishTechnique.Inlay:
                    SetMarks(piece);
                    PrintPair(surfaces[0], surfaces[1], target, DishPlacement.PairOffset,
                        DishPlacement.PairScale, 0f, 1f);
                    break;

                case DishTechnique.Bridge:
                    PrintPair(surfaces[0], surfaces[1], target, DishPlacement.PairOffset,
                        DishPlacement.PairScale, 1f, 0f);
                    break;

                case DishTechnique.Twins:
                    float spacing = DishPlacement.GetSpacing(piece.Depth);
                    PrintPair(surfaces[0], surfaces[1], target, spacing, 0.404f, 0f, 0f);
                    break;

                default:
                    DrawDetail(piece, target);
                    break;
            }
        }

        private void PrintPair(RenderTexture left, RenderTexture right, RenderTexture output,
            float spacing, float scale, float stroke, float imprint)
        {
            _material.SetTexture("_Inset", right);
            _material.SetVector("_Step", new Vector4(spacing, scale, stroke, imprint));
            Draw(left, output, "Pairs");
        }

        private void PrintStamp(DishPiece piece, int index, RenderTexture[] surfaces)
        {
            Texture background = _feather;

            if (index > 0)
            {
                background = surfaces[index - 1];
            }

            float amount = 0.22f;

            if (piece.IsStamped)
            {
                amount = 1f;
            }

            SetLeaves(piece, true);
            SetStep(piece.Turn, amount);
            Draw(background, surfaces[index], "Stamp");
        }

        private void SetLeaves(DishPiece piece, bool isPrint)
        {
            _material.SetVector("_LeafA", GetLeaf(piece, 0, isPrint));
            _material.SetVector("_LeafB", GetLeaf(piece, 1, isPrint));
        }

        private void SetMarks(DishPiece piece)
        {
            for (int i = 0; i < _targets.Length; i++)
            {
                float hidden = 20f;
                float parameter = piece.GetValue(i);
                int ink = piece.GetInk(i);

                if (ink >= 0 || piece.Selected == i)
                {
                    hidden = 0f;
                }

                if (ink < 0)
                {
                    ink = piece.Ink;
                }

                if (piece.Technique == DishTechnique.Emboss || piece.Technique == DishTechnique.Beads)
                {
                    float radius = 0.086f;

                    if (piece.Technique == DishTechnique.Emboss)
                    {
                        radius = Mathf.Max(0.036f, parameter);
                    }

                    parameter = 1f / radius;
                }

                Point position = piece.GetTarget(i);
                _targets[i] = new Vector4(position.X, position.Y, parameter, hidden);
                _colors[i] = _palette.GetColor(piece.Technique, _page, ink).linear;
            }

            _material.SetVectorArray("_Mark", _targets);
            _material.SetVectorArray("_Pigment", _colors);
        }

        private void DrawDetail(DishPiece piece, RenderTexture target)
        {
            switch (piece.Technique)
            {
                case DishTechnique.Emboss:
                    SetStep(1f, 0f);
                    SetMarks(piece);
                    Draw(_plate, target, "DotWork");
                    break;

                case DishTechnique.Beads:
                    SetMarks(piece);
                    Draw(_plate, target, "DotWork");
                    break;

                case DishTechnique.Dip:
                    SetStep(piece.Depth, piece.Tilt);
                    Draw(_plate, target, "Immerse");
                    break;

                case DishTechnique.Drip:
                    SetMarks(piece);
                    Draw(_plate, target, "Honey");
                    break;

                case DishTechnique.Etch:
                    Draw(_plate, target, "Sgraffito");
                    break;

                case DishTechnique.Signature:
                    SetStep(1f, 0f);
                    Draw(_plate, target, "Sgraffito");
                    break;

                case DishTechnique.Mend:
                    SetMarks(piece);
                    SetStep(piece.Count / (float)DishPiece.Fragments, 0f);
                    Draw(_plate, target, "Repair");
                    break;

                case DishTechnique.Mix:
                    SetStep(piece.GetValue(0), piece.GetValue(1));
                    Draw(_plate, target, "Overlap");
                    break;

                case DishTechnique.Shape:
                    SetStep(piece.GetValue(0), piece.GetValue(1));
                    Draw(_plate, target, "ThrowClay");
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(piece));
            }
        }

        private void SetStep(float first, float second, float third = 0f)
        {
            _material.SetVector("_Step", new Vector4(first, second, third, 0f));
        }
    }
}
