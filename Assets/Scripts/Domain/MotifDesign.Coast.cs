using System;

namespace AfterFiring.Domain
{
    public static partial class MotifDesign
    {
        private static int GetOlives(float x, float y)
        {
            float branch = 0.125f * MathF.Sin(Tau * x);

            if (IsOval(x - 0.165f, y + 0.112f, 0.104f, 0.157f) ||
                IsOval(x + 0.175f, y - 0.116f, 0.102f, 0.158f))
            {
                return 0;
            }

            float side = MathF.Abs(x);
            float leaf = y - MathF.Sign(x) * (0.455f - 0.90f * side);
            float tip = MathF.Abs(0.5f - side - 0.186f);

            if (tip < 0.178f && MathF.Abs(leaf) < 0.099f * (1f - tip * tip * 31f))
            {
                return 1;
            }

            if (MathF.Abs(y - branch) < 0.031f || (MathF.Abs(side - 0.166f) < 0.023f && MathF.Abs(y) < 0.12f))
            {
                return 2;
            }

            return Bare;
        }

        private static int GetRegatta(float x, float y)
        {
            if (y > -0.084f && y < 0.44f && x < -0.037f && x > -0.033f - (0.44f - y) * 0.60f)
            {
                return 0;
            }

            if (x > 0.023f && y > -0.084f && y < 0.33f && x < 0.034f + (0.33f - y) * 0.70f)
            {
                return 1;
            }

            if (y < -0.13f && y > -0.268f && MathF.Abs(x) < 0.517f + 0.84f * y)
            {
                return 2;
            }

            if (MathF.Abs(y + 0.38f - 0.03f * MathF.Sin(2f * Tau * x)) < 0.036f)
            {
                return 1;
            }

            return Bare;
        }

        private static int GetFan(float x, float y)
        {
            float lift = y + 0.28f;
            float radius = MathF.Sqrt(x * x + lift * lift);

            if (radius < 0.082f)
            {
                return 2;
            }

            float angle = MathF.Abs(MathF.Atan2(x, lift));

            if (angle > 0.955f || radius < 0.116f)
            {
                return Bare;
            }

            float segment = 3.5f + angle * 3.7f;
            float edge = MathF.Abs(segment - MathF.Floor(segment) - 0.5f);
            float outer = 0.562f - edge * edge * 0.154f;

            if (radius > outer || edge > 0.456f)
            {
                return Bare;
            }

            if (radius > outer - 0.064f)
            {
                return 2;
            }

            return (int)segment % 2;
        }

        private static int GetPear(float x, float y)
        {
            float lean = x - 0.112f * (y + 0.12f);

            if (IsOval(x + 0.144f, y + 0.12f, 0.037f, 0.091f))
            {
                return Bare;
            }

            if (IsOval(lean, y + 0.144f, 0.268f, 0.248f) || IsOval(lean, y - 0.035f, 0.172f, 0.231f))
            {
                return 0;
            }

            if (IsOval(x - 0.222f, y - 0.319f - (x - 0.222f) * 0.471f, 0.164f, 0.073f))
            {
                return 1;
            }

            if (y > 0.17f && y < 0.43f && MathF.Abs(lean + (y - 0.225f) * 0.68f) < 0.036f)
            {
                return 2;
            }

            return Bare;
        }

        private static int GetDragonfly(float x, float y)
        {
            float side = MathF.Abs(x);

            if (IsOval(x, y - 0.254f, 0.082f, 0.074f) ||
                (y > -0.394f && y < 0.178f && side < 0.055f + y * 0.057f))
            {
                return 2;
            }

            if (IsOval(side - 0.253f, y - 0.029f - side * 0.492f, 0.192f, 0.105f))
            {
                return 0;
            }

            if (IsOval(side - 0.218f, y - 0.027f + side * 0.635f, 0.161f, 0.105f))
            {
                return 1;
            }

            return Bare;
        }

        private static int GetScales(float x, float y)
        {
            float upper = MathF.Sqrt(0.25f - x * x) * 0.576f;
            float offset = 0.5f - MathF.Abs(x);
            float lower = MathF.Sqrt(0.25f - offset * offset) * 0.576f - 0.268f;

            if (y > upper + 0.071f && y < upper + 0.145f)
            {
                return 1;
            }

            if (y > lower + 0.097f && y < upper + 0.036f)
            {
                return 0;
            }

            if (y < lower + 0.059f && y > lower - 0.073f)
            {
                return 2;
            }

            return Bare;
        }

        private static bool IsOval(float x, float y, float width, float height)
        {
            return x * x / (width * width) + y * y / (height * height) <= 1f;
        }
    }
}
