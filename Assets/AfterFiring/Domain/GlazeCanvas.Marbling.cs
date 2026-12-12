using System;
using System.Numerics;

namespace AfterFiring.Domain
{
    public partial class GlazeCanvas
    {
        private const float PullRadius = 0.086f;
        private const float PullSpacing = 0.23f;
        private const float MaximumPull = 5f;

        public bool Pull(Vector2 start, Vector2 end)
        {
            if (IsPainted() == false || IsPointValid(start) == false || IsPointValid(end) == false)
            {
                return false;
            }

            start.X -= MathF.Floor(start.X);
            end.X -= MathF.Floor(end.X);

            Vector2 size = new Vector2(Width, Height);
            Vector2 change = end - start;
            change.X -= MathF.Round(change.X);
            change *= size;
            float length = change.Length();
            float radius = Math.Min(Width, Height) * PullRadius;

            if (length < 0.001f || length > MaximumPull * radius)
            {
                return false;
            }

            int count = (int)MathF.Ceiling(length / (radius * PullSpacing));
            Vector2 step = change / count;
            Vector2 cursor = start * size - new Vector2(0.5f);
            bool isChanged = false;

            for (int i = 0; i < count; i++)
            {
                cursor += step;
                isChanged |= PullPatch(cursor, step, radius);
            }

            if (isChanged)
            {
                Version++;
            }

            return isChanged;
        }

        private static bool IsPointValid(Vector2 point)
        {
            return float.IsFinite(point.X) && point.Y >= 0f && point.Y <= 1f;
        }

        private bool PullPatch(Vector2 center, Vector2 step, float radius)
        {
            int left = (int)MathF.Ceiling(center.X - radius);
            int right = (int)MathF.Floor(center.X + radius);
            int bottom = Math.Max(0, (int)MathF.Ceiling(center.Y - radius));
            int top = Math.Min(Height - 1, (int)MathF.Floor(center.Y + radius));
            int firstX = left;
            int firstY = bottom;
            int incrementX = 1;
            int incrementY = 1;

            if (step.X > 0f)
            {
                firstX = right;
                incrementX = -1;
            }

            if (step.Y > 0f)
            {
                firstY = top;
                incrementY = -1;
            }

            bool isChanged = false;
            float inverseSquare = 1f / (radius * radius);

            for (int y = firstY; y >= bottom && y <= top; y += incrementY)
            {
                float dy = y - center.Y;

                for (int x = firstX; x >= left && x <= right; x += incrementX)
                {
                    float dx = x - center.X;
                    float distance = (dx * dx + dy * dy) * inverseSquare;

                    if (distance >= 1f)
                    {
                        continue;
                    }

                    float weight = (1f - distance) * (1f - distance) / (1f + 2.4f * distance);
                    isChanged |= SamplePull(x, y, x - step.X * weight, y - step.Y * weight);
                }
            }

            return isChanged;
        }

        private bool SamplePull(int x, int y, float fromX, float fromY)
        {
            fromY = Math.Clamp(fromY, 0f, Height - 1f);

            int column = (int)MathF.Floor(fromX);
            int row = (int)MathF.Floor(fromY);
            int a = (row * Width + WrapColumn(column)) * ChannelCount;
            int b = (row * Width + WrapColumn(column + 1)) * ChannelCount;
            int stride = Math.Min(Height - 1 - row, 1) * Width * ChannelCount;
            int output = (y * Width + WrapColumn(x)) * ChannelCount;
            float fractionX = fromX - column;
            float fractionY = fromY - row;
            bool isChanged = false;

            for (int i = 0; i < ChannelCount; i++)
            {
                float lower = _thickness[a + i];
                float upper = _thickness[a + stride + i];
                lower += (_thickness[b + i] - lower) * fractionX;
                upper += (_thickness[b + stride + i] - upper) * fractionX;
                float amount = lower + (upper - lower) * fractionY;

                if (MathF.Abs(amount - _thickness[output + i]) > 0.00001f)
                {
                    SetThickness(output + i, amount);
                    isChanged = true;
                }
            }

            return isChanged;
        }
    }
}
