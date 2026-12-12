using System.Numerics;

namespace AfterFiring.Domain
{
    public partial class DishPiece
    {
        public static DishPiece CreatePreview(DishTechnique technique, int variant, LeafPrint print, int ink)
        {
            var example = new DishPiece(technique, variant, print);
            example.PrepareExample(ink);
            return example;
        }

        private void PrepareExample(int ink)
        {
            Ink = ink;
            Count = TargetCount;

            for (int i = 0; i < TargetCount; i++)
            {
                _inks[i] = (ink + i) % InkCount;
                _values[i] = _targets[i].Y;

                switch (Technique)
                {
                    case DishTechnique.Shape:
                        _values[i] = _targets[i].X;
                        break;

                    case DishTechnique.Emboss:
                        _values[i] = GetEmbossRadius(i);
                        break;

                    case DishTechnique.Mix:
                        _values[i] = 1f;
                        break;
                }
            }

            switch (Technique)
            {
                case DishTechnique.Resist:
                    Film = ResistStage.Reveal;
                    Peel = 1f;
                    break;

                case DishTechnique.Branch:
                    Count = 2;
                    break;

                case DishTechnique.Marble:
                    Vector2 previous = WetGlaze.GetCentre(0);

                    for (int i = 1; i <= 136; i++)
                    {
                        float angle = DishGeometry.Turn * i / 132f;
                        Vector2 next = DishGeometry.GetPolar(angle, DishGeometry.DropRing);
                        Wet.Pull(previous, next);
                        previous = next;
                    }

                    break;

                case DishTechnique.Stamp:
                    IsStamped = true;
                    break;

                case DishTechnique.Align:
                    Turn = 0f;
                    Bloom = 1f;
                    break;

                case DishTechnique.Etch:
                case DishTechnique.Signature:
                case DishTechnique.Bridge:

                    for (int i = 0; i < 80; i++)
                    {
                        Mask.Sweep(GetPathPoint(i / 80f), GetPathPoint((i + 1) / 80f), SgraffitoRadius, Ink);
                    }

                    break;

                case DishTechnique.Dip:
                case DishTechnique.Lift:
                    Depth = _targets[0].Y;
                    Tilt = _targets[0].X;
                    break;

                case DishTechnique.Twins:
                    Depth = _targets[0].X;
                    break;

                case DishTechnique.Mix:
                    Ink = (Variant + 2) % InkCount;
                    BaseInk = (Variant + 1) % InkCount;
                    break;
            }
        }
    }
}
