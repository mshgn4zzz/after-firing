using System;

namespace AfterFiring.Domain
{
    public static partial class MotifDesign
    {
        private const float Tau = 2f * MathF.PI;
        private const int Bare = GlazeOrder.Bare;

        public static int Sample(GlazeMotif motif, float cycle, float height)
        {
            float x = cycle - MathF.Floor(cycle) - 0.5f;
            float y = height - 0.55f;
            float side = MathF.Abs(x);

            switch (motif)
            {
                case GlazeMotif.Surf:
                    return GetSurf(y - MathF.Cos(Tau * x) * 0.072f);

                case GlazeMotif.Sunset:

                    if (x * x + 5.5f * (y - 0.055f) * (y - 0.055f) < 0.115f && y > -0.02f)
                    {
                        return 1;
                    }

                    return GetBands(y + 0.13f + 0.03f * MathF.Cos(Tau * x), 0.073f, 0, 2);

                case GlazeMotif.Shells:
                    return GetBands(y - 0.15f * MathF.Sqrt(1f - 4f * x * x) + 0.045f, 0.124f, 1, 0);

                case GlazeMotif.Pennants:

                    if (y < 0.11f && y > -0.22f + side * 0.75f)
                    {
                        return 0;
                    }

                    if (y > -0.23f && y < -0.29f + side * 0.76f)
                    {
                        return 2;
                    }

                    return GetBorder(y, 0.17f, 0.21f);

                case GlazeMotif.Diamonds:
                    float distance = side + 1.8f * MathF.Abs(y);

                    if (distance < 0.19f)
                    {
                        return 1;
                    }

                    if (distance < 0.43f)
                    {
                        return 0;
                    }

                    return GetBorder(y, 0.245f, 0.285f);

                case GlazeMotif.Petals:
                    return GetFlower(x, y * 1.95f, 6, 0.11f);

                case GlazeMotif.Bubbles:

                    if (x * x + 4f * y * y < 0.081f)
                    {
                        return 0;
                    }

                    float gap = 0.5f - side;
                    float rise = MathF.Abs(y) - 0.12f;

                    if (gap * gap + 4f * rise * rise < 0.033f)
                    {
                        if (y > 0f)
                        {
                            return 1;
                        }

                        return 2;
                    }

                    return Bare;

                case GlazeMotif.Palms:

                    if (MathF.Abs(y) + side * 0.1f < 0.056f)
                    {
                        return 1;
                    }

                    float leaf = MathF.Abs(y) - 0.055f - side * 0.34f;

                    if (MathF.Abs(leaf) < 0.088f * MathF.Sin(side * Tau))
                    {
                        if (y > 0f)
                        {
                            return 0;
                        }

                        return 2;
                    }

                    return Bare;

                case GlazeMotif.Chevron:
                    return GetBands(y + 0.42f * side - 0.105f, 0.135f, 0, 1);

                case GlazeMotif.Stars:
                    return GetFlower(x, y * 1.85f, 5, 0.145f);

                case GlazeMotif.Fish:
                    return GetFish(x, y * 1.94f);

                case GlazeMotif.Hearts:
                    float heartX = x * 2.85f;
                    float heartY = y * 5.2f - 0.06f;
                    float heart = heartX * heartX + heartY * heartY - 1f;

                    if (heart * heart * heart <= heartX * heartX * heartY * heartY * heartY)
                    {
                        return 0;
                    }

                    if (side > 0.428f && MathF.Abs(y) < 0.04f)
                    {
                        return 1;
                    }

                    return GetBorder(y, 0.268f, 0.30f);

                case GlazeMotif.Citrus:
                    return GetCitrus(x, y * 1.95f);

                case GlazeMotif.Cherries:
                    return GetCherries(x, y * 1.82f);

                case GlazeMotif.Olives:
                    return GetOlives(x, y * 1.86f);

                case GlazeMotif.Regatta:
                    return GetRegatta(x, y * 1.95f);

                case GlazeMotif.Fans:
                    return GetFan(x, y * 1.86f);

                case GlazeMotif.Pears:
                    return GetPear(x, y * 1.91f);

                case GlazeMotif.Dragonflies:
                    return GetDragonfly(x, y * 1.85f);

                case GlazeMotif.Scales:
                    return GetScales(x, y * 1.94f);

                default:
                    throw new ArgumentOutOfRangeException(nameof(motif));
            }
        }

        private static int GetFish(float x, float y)
        {
            float eye = (x - 0.23f) * (x - 0.23f) + (y - 0.04f) * (y - 0.04f);

            if (eye < 0.0026f)
            {
                return 2;
            }

            float width = MathF.Abs(x - 0.076f);

            if (width * width + 1.75f * y * y < 0.105f)
            {
                if (MathF.Abs(x + 0.06f) < 0.047f)
                {
                    return 1;
                }

                return 0;
            }

            if (x > -0.44f && MathF.Abs(y) < -x - 0.225f)
            {
                return 1;
            }

            return Bare;
        }

        private static int GetCitrus(float x, float y)
        {
            float radius = MathF.Sqrt(x * x + y * y);

            if (radius > 0.42f)
            {
                return Bare;
            }

            if (radius >= 0.35f)
            {
                return 0;
            }

            if (radius < 0.072f || radius > 0.317f)
            {
                return Bare;
            }

            float segment = MathF.Atan2(x, y) * 4f;

            if (MathF.Abs(MathF.Sin(segment)) * radius < 0.065f)
            {
                return Bare;
            }

            if (MathF.Sin(segment) > 0f)
            {
                return 1;
            }

            return 2;
        }

        private static int GetCherries(float x, float y)
        {
            float side = MathF.Abs(x);
            float offset = y + 0.145f;
            float berry = side - 0.167f;

            if (berry * berry + offset * offset < 0.024f)
            {
                return 0;
            }

            if (y > -0.08f && y < 0.27f && MathF.Abs(side - (0.25f - y) * 0.51f) < 0.031f)
            {
                return 1;
            }

            float leaf = y - 0.265f - 0.35f * x;

            if ((x - 0.139f) * (x - 0.139f) + 4f * leaf * leaf < 0.025f)
            {
                return 2;
            }

            return Bare;
        }

        private static int GetSurf(float height)
        {
            if (height > 0.115f && height < 0.166f)
            {
                return 2;
            }

            return GetBands(height + 0.055f, 0.121f, 0, 1);
        }

        private static int GetBands(float y, float halfWidth, int lower, int upper)
        {
            if (MathF.Abs(y) >= halfWidth)
            {
                return Bare;
            }

            if (y > 0f)
            {
                return upper;
            }

            return lower;
        }

        private static int GetBorder(float y, float inner, float outer)
        {
            if (MathF.Abs(y) >= inner && MathF.Abs(y) <= outer)
            {
                return 2;
            }

            return Bare;
        }

        private static int GetFlower(float x, float y, int petals, float depth)
        {
            float radius = MathF.Sqrt(x * x + y * y);

            if (radius < 0.118f)
            {
                return 1;
            }

            float angle = MathF.Atan2(x, y);

            if (radius < 0.3f + depth * MathF.Cos(petals * angle))
            {
                return 0;
            }

            return GetBorder(y, 0.475f, 0.55f);
        }
    }
}
