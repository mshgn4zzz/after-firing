using System;
using System.Numerics;

namespace AfterFiring.Domain
{
    public partial class DishPiece
    {
        public const int Fragments = 3;
        public const float LineRadius = 0.025f;
        public const float SgraffitoRadius = 0.054f;
        public const float Lip = -0.49f;
        public const float SaucerScale = 0.485f;

        private const float Segment = DishGeometry.Turn / Fragments;

        public Vector2 GetTarget(int index)
        {
            return _targets[index];
        }

        public float GetValue(int index)
        {
            return _values[index];
        }

        public int GetInk(int index)
        {
            return _inks[index];
        }

        public int FindTarget()
        {
            if (Technique == DishTechnique.Marble)
            {
                return Wet.FindNext();
            }

            for (int i = 0; i < TargetCount; i++)
            {
                if (_inks[i] < 0)
                {
                    return i;
                }
            }

            return -1;
        }

        public float GetEmbossRadius(int index)
        {
            return 0.121f + (Variant + index * 2) % 4 * 0.021f;
        }

        public float GetLiftScale()
        {
            float distance = MathF.Max(MathF.Abs(Tilt), MathF.Abs(Depth));
            return MathF.Min(SaucerScale, 0.984f - distance);
        }

        public float GetShapeWidth(int index)
        {
            float width = 0.28f + (Variant * 7 + index * 3) % 6 * 0.053f;

            if (index == 1)
            {
                width += 0.058f;
            }

            return width;
        }

        public Vector2 GetPathPoint(float progress)
        {
            return DishPath.GetPoint(Technique, Variant, progress);
        }

        public bool IsMixInk(int ink)
        {
            return ink == GetMixInk();
        }

        public int GetMixInk()
        {
            return (Variant + 1 + Count) % InkCount;
        }

        private void PrepareTargets()
        {
            Array.Fill(_inks, -1);

            switch (Technique)
            {
                case DishTechnique.Beads:
                    TargetCount = 5 + Variant % 5;

                    for (int i = 0; i < TargetCount; i++)
                    {
                        float angle = DishGeometry.Turn * i / TargetCount + Variant % 9 * 0.13f;
                        float radius = 0.637f + 0.102f * MathF.Sin(i * 2.73f + Variant);
                        _targets[i] = DishGeometry.GetPolar(angle, radius);
                    }

                    break;

                case DishTechnique.Dip:
                    TargetCount = 1;
                    _targets[0] = new Vector2((Variant % 7 - 3) * 0.156f, (Variant / 3 % 5 - 2) * 0.14f);
                    Depth = 1f;
                    break;

                case DishTechnique.Drip:
                    TargetCount = 3 + Variant % 3;

                    for (int i = 0; i < TargetCount; i++)
                    {
                        float x = -0.583f + 1.166f * i / (TargetCount - 1);
                        _targets[i] = new Vector2(x, 0.106f + 0.286f * MathF.Sin(Variant + i * 2.31f));
                        _values[i] = Lip;
                    }

                    break;

                case DishTechnique.Etch:
                case DishTechnique.Bridge:
                    TargetCount = MaxTargets;
                    break;

                case DishTechnique.Emboss:
                    TargetCount = 3 + Variant % 3;

                    for (int i = 0; i < TargetCount; i++)
                    {
                        float angle = DishGeometry.Turn * i / TargetCount + Variant % 7 * 0.2f;
                        _targets[i] = DishGeometry.GetPolar(angle, 0.514f);
                    }

                    break;

                case DishTechnique.Mend:
                    TargetCount = Fragments;

                    for (int i = 0; i < TargetCount; i++)
                    {
                        _values[i] = 0.34f + ((Variant + 2 * i) % 5) * 0.119f;

                        if ((Variant + i) % 2 == 1)
                        {
                            _values[i] *= -1f;
                        }
                    }

                    break;

                case DishTechnique.Mix:
                    TargetCount = 2;
                    _targets[0] = new Vector2(0f, -0.25f);
                    _targets[1] = new Vector2(0f, 0.25f);
                    break;

                case DishTechnique.Shape:
                    TargetCount = 2;
                    _targets[0] = new Vector2(GetShapeWidth(0), -0.374f);
                    _targets[1] = new Vector2(GetShapeWidth(1), 0.307f);
                    _values[0] = 0.61f;
                    _values[1] = 0.253f;
                    break;

                case DishTechnique.Signature:
                    TargetCount = 3;
                    break;

                case DishTechnique.Lift:
                    TargetCount = 1;
                    _targets[0] = new Vector2(0.56f, -0.51f);
                    break;

                case DishTechnique.Twins:
                    TargetCount = 1;
                    _targets[0] = new Vector2(0.24f + Variant % 5 * 0.062f, 0f);
                    break;

                case DishTechnique.Inlay:
                    TargetCount = 2;
                    _targets[0] = new Vector2(-0.489f, 0f);
                    _targets[1] = new Vector2(0.489f, 0f);
                    break;
            }

            if (Technique == DishTechnique.Etch || Technique == DishTechnique.Bridge)
            {
                for (int i = 0; i < TargetCount; i++)
                {
                    _targets[i] = GetPathPoint(i / (TargetCount - 1f));
                }
            }
        }

        private bool TryStartDetail(Vector2 point)
        {
            if (IsReady() && Technique != DishTechnique.Signature)
            {
                return false;
            }

            switch (Technique)
            {
                case DishTechnique.Beads:
                    MarkAlong(point, point, 0.178f);
                    return true;

                case DishTechnique.Inlay:
                    MarkAlong(point, point, 0.35f);
                    return true;

                case DishTechnique.Emboss:
                    Selected = FindClosest(point, 0.23f);
                    return Selected >= 0;

                case DishTechnique.Drip:
                    Selected = FindDrip(point);

                    if (Selected < 0 || point.Y > Lip + 0.29f)
                    {
                        return false;
                    }

                    _values[Selected] = Lip;
                    return true;

                case DishTechnique.Shape:
                    Selected = 0;

                    if (point.Y > 0f)
                    {
                        Selected = 1;
                    }

                    return _inks[Selected] < 0;

                case DishTechnique.Mend:
                    Selected = GetFragment(point);
                    _startTurn = _values[Selected];
                    return _inks[Selected] < 0;

                case DishTechnique.Etch:
                case DishTechnique.Bridge:
                case DishTechnique.Signature:
                    return point.LengthSquared() <= 0.95f;

                case DishTechnique.Dip:
                case DishTechnique.Twins:
                    return true;

                case DishTechnique.Lift:
                    return point.LengthSquared() < 0.28f;

                case DishTechnique.Mix:
                    return MathF.Abs(_targets[Count].Y - point.Y) < 0.232f && point.X < -0.21f;

                default:
                    return false;
            }
        }

        private void MoveDetail(Vector2 point)
        {
            switch (Technique)
            {
                case DishTechnique.Beads:
                    MarkAlong(Contact, point, 0.128f);
                    break;

                case DishTechnique.Dip:
                    Depth = Math.Clamp(point.Y, -0.95f, 1f);
                    Tilt = Math.Clamp(point.X, -0.85f, 0.85f);
                    break;

                case DishTechnique.Drip:
                    _values[Selected] = Math.Clamp(point.Y, Lip, 0.62f);
                    break;

                case DishTechnique.Emboss:
                    _values[Selected] = Math.Clamp(Vector2.Distance(_targets[Selected], point), 0.06f, 0.25f);
                    break;

                case DishTechnique.Bridge:
                case DishTechnique.Etch:
                    float radius = LineRadius;

                    if (Technique == DishTechnique.Etch)
                    {
                        radius = SgraffitoRadius;
                    }

                    Mask.Sweep(Contact, point, radius);
                    Path.Trace(Contact, point);

                    for (int i = 0; i < TargetCount; i++)
                    {
                        if (_inks[i] < 0 && Path.IsGroupComplete(i))
                        {
                            Mark(i);
                        }
                    }

                    break;

                case DishTechnique.Mend:
                    _values[Selected] = MathF.IEEERemainder(_values[Selected] +
                        DishGeometry.GetRotation(_start, Contact, point), DishGeometry.Turn);
                    break;

                case DishTechnique.Mix:
                    _values[Count] = Math.Clamp((point.X - _start.X) / 1.16f, 0f, 1f);
                    break;

                case DishTechnique.Shape:
                    _values[Selected] = Math.Clamp(MathF.Abs(point.X), 0.2f, 0.72f);
                    break;

                case DishTechnique.Signature:
                    Mask.Sweep(Contact, point, 0.044f, Ink);
                    break;

                case DishTechnique.Lift:
                    Vector2 slide = point - _start;
                    float length = slide.Length();

                    if (length > 0.698f)
                    {
                        slide *= 0.698f / length;
                    }

                    Tilt = slide.X;
                    Depth = slide.Y;
                    break;

                case DishTechnique.Twins:
                    Depth = Math.Clamp(MathF.Abs(point.X), 0f, 0.94f);
                    break;
            }
        }

        private void EndDetail()
        {
            switch (Technique)
            {
                case DishTechnique.Dip:
                    float depthError = MathF.Abs(Depth - _targets[0].Y);
                    float rotationError = MathF.Abs(Tilt - _targets[0].X) * 0.69f;

                    if (depthError + rotationError <= 0.138f && _distance > 0.08f)
                    {
                        Mark(0);
                    }

                    break;

                case DishTechnique.Drip:

                    if (MathF.Abs(_values[Selected] - _targets[Selected].Y) <= 0.126f)
                    {
                        Mark(Selected);
                    }
                    else
                    {
                        _values[Selected] = Lip;
                    }

                    break;

                case DishTechnique.Mend:

                    if (MathF.Abs(_values[Selected]) <= 0.147f && _distance > 0.035f)
                    {
                        Mark(Selected);
                        _values[Selected] = 0f;
                    }

                    break;

                case DishTechnique.Emboss:

                    if (MathF.Abs(_values[Selected] - GetEmbossRadius(Selected)) <= 0.062f)
                    {
                        Mark(Selected);
                    }
                    else
                    {
                        _values[Selected] = 0f;
                    }

                    break;

                case DishTechnique.Mix:

                    if (_values[Count] >= 0.82f && BaseInk != Ink && IsMixInk(Ink))
                    {
                        _values[Count] = 1f;
                        Mark(Count);

                        if (Count == 1)
                        {
                            BaseInk = Ink;
                        }
                    }
                    else
                    {
                        _values[Count] = 0f;
                    }

                    break;

                case DishTechnique.Shape:

                    if (MathF.Abs(_values[Selected] - _targets[Selected].X) <= 0.076f && _distance > 0.04f)
                    {
                        Mark(Selected);
                    }

                    break;

                case DishTechnique.Signature:

                    if (_distance > 0.24f && Count < TargetCount && Mask.GetCoverage() >= (Count + 1) * 0.006f)
                    {
                        Mark(Count);
                    }

                    break;

                case DishTechnique.Lift:

                    if (Tilt * Tilt + Depth * Depth >= 0.41f)
                    {
                        Mark(0);
                    }
                    else
                    {
                        Tilt = 0f;
                        Depth = 0f;
                    }

                    break;

                case DishTechnique.Twins:

                    if (MathF.Abs(Depth - _targets[0].X) <= 0.073f && _distance > 0.06f)
                    {
                        Mark(0);
                    }

                    break;
            }
        }

        private int FindClosest(Vector2 point, float radius)
        {
            for (int index = 0; index < TargetCount; index++)
            {
                if (_inks[index] < 0 && Vector2.DistanceSquared(point, _targets[index]) < radius * radius)
                {
                    return index;
                }
            }

            return -1;
        }

        private int FindDrip(Vector2 point)
        {
            int best = -1;
            float distance = 0.268f;

            for (int i = 0; i < TargetCount; i++)
            {
                float dx = MathF.Abs(point.X - _targets[i].X);

                if (dx < distance && _inks[i] < 0)
                {
                    distance = dx;
                    best = i;
                }
            }

            return best;
        }

        private void MarkAlong(Vector2 from, Vector2 to, float radius)
        {
            for (int i = 0; i < TargetCount; i++)
            {
                float distance = DishGeometry.MeasureDistanceSquared(_targets[i], from, to - from);

                if (_inks[i] < 0 && distance < radius * radius)
                {
                    Mark(i);
                }
            }
        }

        private void Mark(int index)
        {
            _inks[index] = Ink;
            Count++;
        }

        private static int GetFragment(Vector2 point)
        {
            float angle = DishGeometry.GetAngle(point) + Segment * 0.5f + DishGeometry.Turn;
            return (int)(angle / Segment) % Fragments;
        }
    }
}
