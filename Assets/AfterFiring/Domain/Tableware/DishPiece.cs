using System;
using System.Numerics;

namespace AfterFiring.Domain
{
    public partial class DishPiece
    {
        public const int InkCount = 3;
        public const int MaxTargets = 12;
        public const float PeelDistance = 1.44f;
        public const float FitAngle = 0.427f;

        private const float InputThreshold = 0.006f;
        private const float PeelThreshold = 0.44f;
        private const float BloomTime = 0.68f;
        private const float SettleTime = 0.24f;

        private readonly Vector2[] _targets = new Vector2[MaxTargets];
        private readonly float[] _values = new float[MaxTargets];
        private readonly int[] _inks = new int[MaxTargets];
        private Vector2 _start;
        private float _arc;
        private float _axis;
        private float _distance;
        private float _startTurn;
        private float _motionAge;
        private float _duration;
        private float _from;
        private float _to;
        private Vector2 _nib;

        public DishPiece(DishTechnique technique, int variant, LeafPrint print)
        {
            if (technique <= DishTechnique.None || technique > DishTechnique.Inlay || variant < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(technique));
            }

            Technique = technique;
            Variant = variant;
            Print = print.GetUsable();

            switch (technique)
            {
                case DishTechnique.Resist:
                case DishTechnique.Signature:
                    Mask = new BrushMask();
                    break;

                case DishTechnique.Etch:
                case DishTechnique.Bridge:
                    Mask = new BrushMask();
                    Path = new DishPath(technique, variant);
                    break;

                case DishTechnique.Marble:
                    Wet = new WetGlaze();
                    break;

                case DishTechnique.Align:
                    Turn = FitAngle;
                    break;
            }

            PrepareTargets();
        }

        public DishTechnique Technique { get; }
        public int Variant { get; }
        public BrushMask Mask { get; }
        public DishPath Path { get; }
        public WetGlaze Wet { get; }
        public LeafPrint Print { get; private set; }
        public LeafStroke Preview { get; private set; }
        public ResistStage Film { get; private set; }
        public DishMotion Motion { get; private set; }
        public int Ink { get; private set; }
        public int Count { get; private set; }
        public int TargetCount { get; private set; }
        public int Selected { get; private set; } = -1;
        public float Turn { get; private set; }
        public float Peel { get; private set; }
        public float Bloom { get; private set; }
        public float Polish { get; private set; }
        public float Depth { get; private set; }
        public float Tilt { get; private set; }
        public int BaseInk { get; private set; } = -1;
        public Vector2 Contact { get; private set; }
        public bool IsHeld { get; private set; }
        public bool IsStamped { get; private set; }
        public bool IsComplete { get; private set; }
        public bool IsGuided { get; private set; }

        public bool IsAligned()
        {
            return MathF.Abs(Turn - DishGeometry.GetSector(Turn)) <= DishGeometry.SnapAngle;
        }

        public bool IsReady()
        {
            switch (Technique)
            {
                case DishTechnique.Resist:
                    return Film == ResistStage.Reveal;

                case DishTechnique.Branch:
                    return Count == 2;

                case DishTechnique.Align:
                    return Bloom >= 1f;

                case DishTechnique.Marble:
                    return Wet.Count >= WetGlaze.Required;

                case DishTechnique.Stamp:
                    return IsStamped;

                default:
                    return Count == TargetCount;
            }
        }

        public bool UsesPalette()
        {
            switch (Technique)
            {
                case DishTechnique.Resist:
                    return Film == ResistStage.Paint;

                case DishTechnique.Branch:
                case DishTechnique.Marble:
                case DishTechnique.Beads:
                case DishTechnique.Dip:
                case DishTechnique.Drip:
                case DishTechnique.Etch:
                case DishTechnique.Emboss:
                case DishTechnique.Mix:
                case DishTechnique.Signature:
                    return IsReady() == false;

                default:
                    return false;
            }
        }

        public bool CanRotate()
        {
            if (IsComplete || Motion != DishMotion.None || IsReady() || Film != ResistStage.Paint)
            {
                return false;
            }

            switch (Technique)
            {
                case DishTechnique.Resist:
                case DishTechnique.Marble:
                case DishTechnique.Beads:
                case DishTechnique.Etch:
                case DishTechnique.Emboss:
                case DishTechnique.Signature:
                case DishTechnique.Branch:
                    return true;

                default:
                    return false;
            }
        }

        public bool TryChoose(int ink)
        {
            if (IsHeld || IsComplete || Motion != DishMotion.None || UsesPalette() == false ||
                ink < 0 || ink >= InkCount || ink == Ink)
            {
                return false;
            }

            Ink = ink;
            return true;
        }

        public bool TryPress(Vector2 point)
        {
            if (IsHeld || IsComplete || Motion != DishMotion.None || IsFinite(point) == false ||
                (point.LengthSquared() > 1.2321f && Film != ResistStage.Peel && Technique != DishTechnique.Lift))
            {
                return false;
            }

            _start = point;
            Contact = point;
            _nib = DishGeometry.GuideNib(point);
            _startTurn = Turn;
            _distance = 0f;
            _arc = 0f;
            Selected = -1;

            switch (Technique)
            {
                case DishTechnique.Resist:

                    if (Film == ResistStage.Reveal)
                    {
                        return false;
                    }

                    if (Film == ResistStage.Paint)
                    {
                        Mask.Sweep(point, point, BrushMask.Radius, Ink);
                    }

                    break;

                case DishTechnique.Branch:

                    if (IsReady())
                    {
                        return false;
                    }

                    Preview = default;
                    _axis = DishGeometry.GetSector(DishGeometry.GetAngle(point));
                    break;

                case DishTechnique.Stamp:

                    if (IsStamped == false && point.LengthSquared() > 0.2025f)
                    {
                        return false;
                    }

                    IsStamped = true;
                    break;

                case DishTechnique.Align:
                case DishTechnique.Marble:
                    break;

                default:

                    if (TryStartDetail(point) == false)
                    {
                        return false;
                    }

                    break;
            }

            IsHeld = true;
            return true;
        }

        public bool TryMove(Vector2 point)
        {
            if (IsHeld == false || IsFinite(point) == false)
            {
                return false;
            }

            float distance = Vector2.Distance(Contact, point);

            if (distance < InputThreshold)
            {
                return false;
            }

            _distance += distance;

            switch (Technique)
            {
                case DishTechnique.Resist:

                    if (Film == ResistStage.Paint)
                    {
                        Mask.Sweep(Contact, point, BrushMask.Radius, Ink);
                    }
                    else
                    {
                        Peel = Math.Clamp((_start.X - point.X) / PeelDistance, 0f, 1f);
                    }

                    break;

                case DishTechnique.Branch:
                    Vector2 drag = point - _start;
                    Vector2 previous = Contact - _start;
                    _arc += 0.5f * (drag.X * previous.Y - drag.Y * previous.X);
                    Preview = LeafStroke.Draw(Count, DishGeometry.Rotate(drag, -_axis), _arc, Ink);
                    break;

                case DishTechnique.Align:
                case DishTechnique.Stamp:
                    Turn += DishGeometry.GetRotation(_start, Contact, point);
                    break;

                case DishTechnique.Marble:
                    Vector2 next = DishGeometry.GuideNib(point);

                    if (Wet.Pull(_nib, next))
                    {
                        _nib = next;
                    }

                    break;

                default:
                    MoveDetail(point);
                    break;
            }

            Contact = point;
            return true;
        }

        public void Release()
        {
            if (IsHeld == false)
            {
                return;
            }

            IsHeld = false;

            switch (Technique)
            {
                case DishTechnique.Resist:
                    EndResist();
                    break;

                case DishTechnique.Branch:

                    if (Preview.IsValid(Count))
                    {
                        if (Count == 0)
                        {
                            Print = new LeafPrint(Preview, Print.Right);
                        }
                        else
                        {
                            Print = new LeafPrint(Print.Left, Preview);
                        }

                        Count++;
                        Ink = (Ink + 2) % InkCount;
                    }

                    Preview = default;
                    break;

                case DishTechnique.Align:

                    if (_distance > 0.025f && IsAligned())
                    {
                        BeginMotion(DishMotion.Bloom, Turn, DishGeometry.GetSector(Turn), BloomTime);
                    }

                    break;

                case DishTechnique.Marble:
                case DishTechnique.Stamp:
                    break;

                default:
                    EndDetail();
                    break;
            }

            Selected = -1;
        }

        public bool TryAssist()
        {
            if (IsHeld || Motion != DishMotion.None || IsComplete)
            {
                return false;
            }

            if (Film == ResistStage.Peel)
            {
                BeginMotion(DishMotion.Unroll, Peel, 1f, 0.46f);
                return true;
            }

            if (Technique != DishTechnique.Align)
            {
                return false;
            }

            if (IsAligned())
            {
                BeginMotion(DishMotion.Bloom, Turn, DishGeometry.GetSector(Turn), BloomTime);
                return true;
            }

            float target = DishGeometry.GetSector(Turn);
            float offset = MathF.Sign(Turn - target) * DishGeometry.SnapAngle * 0.78f;
            BeginMotion(DishMotion.Nudge, Turn, target + offset, 0.45f);
            IsGuided = true;
            return true;
        }

        public void Finish()
        {
            if (IsHeld == false && IsReady() && Motion == DishMotion.None && IsComplete == false)
            {
                BeginMotion(DishMotion.Polish, 0f, 1f, 0.62f);
            }
        }

        public bool Tick(float seconds)
        {
            if (Motion == DishMotion.None || seconds <= 0f || float.IsFinite(seconds) == false)
            {
                return false;
            }

            _motionAge = Math.Min(_duration, _motionAge + seconds);
            float time = _motionAge / _duration;
            float amount = _from + (_to - _from) * Smooth(time);

            switch (Motion)
            {
                case DishMotion.Retract:
                case DishMotion.Unroll:
                    Peel = amount;

                    if (time >= 1f && Motion == DishMotion.Unroll)
                    {
                        Film = ResistStage.Reveal;
                        Peel = 1f;
                    }

                    break;

                case DishMotion.Nudge:
                    Turn = amount;
                    break;

                case DishMotion.Bloom:
                    Turn = _from + (_to - _from) * Smooth(Math.Min(1f, _motionAge / SettleTime));
                    Bloom = Smooth(Math.Max(0f, (_motionAge - SettleTime) / (BloomTime - SettleTime)));
                    IsComplete = time >= 1f;
                    break;

                case DishMotion.Polish:
                    Polish = MathF.Sin(MathF.PI * time);
                    IsComplete = time >= 1f;
                    break;
            }

            if (time >= 1f)
            {
                Motion = DishMotion.None;
                Polish = 0f;
            }

            return true;
        }

        private static bool IsFinite(Vector2 point)
        {
            return MathF.Abs(point.X) <= 1.25f && MathF.Abs(point.Y) <= 1.25f;
        }

        private static float Smooth(float value)
        {
            return value * value * (3f - 2f * value);
        }

        private void BeginMotion(DishMotion motion, float from, float to, float duration)
        {
            Motion = motion;
            _from = from;
            _to = to;
            _duration = duration;
            _motionAge = 0f;
        }

        private void EndResist()
        {
            if (Film == ResistStage.Paint)
            {
                if (Mask.GetCoverage() >= BrushMask.Target)
                {
                    Film = ResistStage.Peel;
                }

                return;
            }

            if (Peel > PeelThreshold)
            {
                BeginMotion(DishMotion.Unroll, Peel, 1f, 0.42f * (1f - Peel) + 0.05f);
            }
            else
            {
                BeginMotion(DishMotion.Retract, Peel, 0f, 0.26f);
            }
        }
    }
}
