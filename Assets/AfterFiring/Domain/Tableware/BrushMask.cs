using System;
using System.Numerics;

namespace AfterFiring.Domain
{
    public class BrushMask
    {
        public const int Size = 256;
        public const float Radius = 0.259f;
        public const float Target = 0.86f;

        private const float CoatEdge = 0.945f;
        private const float Scale = Size / 2f;
        private const float Boundary = Scale * CoatEdge;
        private const float Centre = Scale - 0.5f;
        private const int Channels = 4;
        private const int Coverage = 3;

        private readonly int _area;
        private int _filled;

        public BrushMask()
        {
            for (int row = 0; row < Size; row++)
            {
                for (int column = 0; column < Size; column++)
                {
                    if (IsInside(column, row))
                    {
                        _area++;
                    }
                }
            }
        }

        public byte[] Pixels { get; } = new byte[Size * Size * Channels];
        public int Revision { get; private set; }

        public float GetCoverage()
        {
            return _filled / (float)_area;
        }

        public void Clear()
        {
            Array.Clear(Pixels, 0, Pixels.Length);
            _filled = 0;
            Revision++;
        }

        public bool Sweep(Vector2 from, Vector2 to, float radius, int ink = 0)
        {
            if (ink < 0 || ink >= DishPiece.InkCount || float.IsFinite(radius) == false || radius <= 0f)
            {
                return false;
            }

            Vector2 offset = new Vector2(Centre);
            Vector2 start = from * Scale + offset;
            Vector2 end = to * Scale + offset;
            float inner = radius * Scale;
            float outer = inner + 2.2f;
            int left = Math.Max(0, (int)(Math.Min(start.X, end.X) - outer));
            int right = Math.Min(Size - 1, (int)(Math.Max(start.X, end.X) + outer));
            int top = Math.Max(0, (int)(Math.Min(start.Y, end.Y) - outer));
            int bottom = Math.Min(Size - 1, (int)(Math.Max(start.Y, end.Y) + outer));
            bool isChanged = false;

            for (int row = top; row <= bottom; row++)
            {
                for (int column = left; column <= right; column++)
                {
                    int slot = (row * Size + column) * Channels;

                    if (Pixels[slot + ink] == byte.MaxValue || IsInside(column, row) == false)
                    {
                        continue;
                    }

                    float squared = DishGeometry.MeasureDistanceSquared(new Vector2(column, row), start, end - start);

                    if (squared >= outer * outer)
                    {
                        continue;
                    }

                    byte opacity = byte.MaxValue;
                    byte before = Pixels[slot + Coverage];

                    if (squared > inner * inner)
                    {
                        float weight = (outer - MathF.Sqrt(squared)) / (outer - inner);
                        opacity = (byte)(48f + weight * 161f);

                        if (before >= opacity)
                        {
                            continue;
                        }
                    }
                    else if (before < byte.MaxValue)
                    {
                        _filled++;
                    }

                    Pixels[slot] = 0;
                    Pixels[slot + 1] = 0;
                    Pixels[slot + 2] = 0;
                    Pixels[slot + ink] = opacity;
                    Pixels[slot + Coverage] = opacity;
                    isChanged = true;
                }
            }

            if (isChanged == false)
            {
                return false;
            }

            Revision++;
            return true;
        }

        private static bool IsInside(int column, int row)
        {
            float dx = column - Centre;
            float dy = row - Centre;
            return dx * dx + dy * dy <= Boundary * Boundary;
        }
    }
}
