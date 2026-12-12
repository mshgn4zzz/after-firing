using System;
using System.Numerics;

namespace AfterFiring.Domain
{
    public static class StampDesign
    {
        public static int Sample(BrushTip tip, float x, float y, LeafPrint print)
        {
            switch (tip)
            {
                case BrushTip.Standard:
                    float radius = MathF.Sqrt(x * x + y * y);
                    float edge = 0.78f + 0.22f * MathF.Cos(6f * MathF.Atan2(x, y));

                    if (radius > edge || radius < 0.22f)
                    {
                        return GlazeOrder.Bare;
                    }

                    return 0;

                case BrushTip.Fish:
                    return MotifDesign.Sample(GlazeMotif.Fish, 0.5f + x * 0.46f, 0.55f + y * 0.203f);

                case BrushTip.Leaves:
                    return GetLeaves(x, y, print);

                case BrushTip.Sun:
                    return GetSun(x, y);

                default:
                    throw new ArgumentOutOfRangeException(nameof(tip));
            }
        }

        private static int GetSun(float x, float y)
        {
            float radius = MathF.Sqrt(x * x + y * y);

            if (radius < 0.45f)
            {
                return 0;
            }

            float wave = MathF.Cos(10f * MathF.Atan2(x, y));

            if (radius > 0.54f && radius < 0.77f + wave * 0.23f)
            {
                return 1;
            }

            return GlazeOrder.Bare;
        }

        private static int GetLeaves(float x, float y, LeafPrint print)
        {
            Vector2 point = new Vector2(x * 0.343f, -0.626f - y * 0.302f);

            if (IsLeaf(point, LeafStroke.GetRoot(0), print.Left))
            {
                return 0;
            }

            if (IsLeaf(point, LeafStroke.GetRoot(1), print.Right))
            {
                return 1;
            }

            if (y > -0.72f && y < 0.42f && MathF.Abs(x + 0.26f * y + 0.032f) < 0.053f)
            {
                return 0;
            }

            return GlazeOrder.Bare;
        }

        private static bool IsLeaf(Vector2 point, Vector2 root, LeafStroke stroke)
        {
            Vector2 axis = new Vector2(stroke.X, stroke.Y) - root;
            Vector2 offset = point - root;
            float square = axis.LengthSquared();
            float t = Vector2.Dot(offset, axis) / square;

            if (t <= 0f || t >= 1f)
            {
                return false;
            }

            float arc = t * (1f - t);
            float length = MathF.Sqrt(square);
            float side = (offset.Y * axis.X - offset.X * axis.Y) / length;
            float distance = MathF.Abs(side - 2.91f * stroke.Bend * arc);

            return distance < 0.86f * length * arc && (t < 0.14f || t > 0.68f || distance > 0.038f * length);
        }
    }
}
