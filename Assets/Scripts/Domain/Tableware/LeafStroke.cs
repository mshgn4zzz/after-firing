using System;
using System.Numerics;

namespace AfterFiring.Domain
{
    [Serializable]
    public struct LeafStroke
    {
        public float X;
        public float Y;
        public float Bend;
        public int Ink;

        public LeafStroke(float x, float y, float bend, int ink)
        {
            X = x;
            Y = y;
            Bend = bend;
            Ink = ink;
        }

        public static Vector2 GetRoot(int side)
        {
            if (side == 0)
            {
                return new Vector2(-0.033f, -0.65f);
            }

            return new Vector2(0.013f, -0.582f);
        }

        public static LeafStroke GetSample(int side)
        {
            if (side == 0)
            {
                return new LeafStroke(-0.27f, -0.745f, 0.052f, 0);
            }

            return new LeafStroke(0.315f, -0.60f, -0.045f, 2);
        }

        public static LeafStroke Draw(int side, Vector2 drag, float arc, int ink)
        {
            Vector2 root = GetRoot(side);
            float width = Math.Clamp(drag.Length() * 0.9f, 0.02f, 0.305f);
            float bend = GetSample(side).Bend + Math.Clamp(arc * 4.2f, -0.057f, 0.057f);
            float depth = root.Y + drag.Y * 0.71f;

            if (side == 0)
            {
                return new LeafStroke(root.X - width, Math.Clamp(depth, -0.79f, -0.516f), bend, ink);
            }

            return new LeafStroke(root.X + width, Math.Clamp(depth, -0.74f, -0.53f), bend, ink);
        }

        public bool IsValid(int side)
        {
            Vector2 root = GetRoot(side);
            float width = MathF.Abs(X - root.X);
            return float.IsFinite(Bend) && MathF.Abs(Bend) < 0.115f && Y >= -0.80f && Y <= -0.51f &&
                width >= 0.093f && width < 0.31f && Ink >= 0 && Ink <= 2;
        }
    }
}
