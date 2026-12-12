using System;
using System.Numerics;

namespace AfterFiring.Domain
{
    public partial class GlazeCanvas
    {
        private const float FineRadiusU = 0.037f;
        private const float StepInRadii = 0.45f;
        private const float DepositPerRadius = 0.57f;
        private const float ContactDeposit = 0.38f;

        public static float GetStrokeScale(BrushSize size)
        {
            switch (size)
            {
                case BrushSize.Hairline:
                    return 0.135f;

                case BrushSize.Fine:
                    return 0.30f;

                case BrushSize.Medium:
                    return 0.58f;

                case BrushSize.Wide:
                    return 1f;

                default:
                    throw new ArgumentOutOfRangeException(nameof(size));
            }
        }

        public static Vector2 GetStrokeRadii(BrushSize size)
        {
            float scale = GetStrokeScale(size);
            float horizontal = FineRadiusU;

            if (size == BrushSize.Wide)
            {
                horizontal = BrushRadiusU;
            }

            return new Vector2(horizontal * scale, BrushRadiusV * scale);
        }

        public bool PaintStroke(Vector2? previous, Vector2 point, int channel, float seconds, PaintTool tool,
            BrushSize size, GlazeOrder pattern = null, float protection = 0f)
        {
            if (tool != PaintTool.Brush && tool != PaintTool.Sponge || channel < 0 || channel >= ChannelCount ||
                size < BrushSize.Hairline || size > BrushSize.Wide || IsPointValid(point) == false ||
                previous.HasValue && IsPointValid(previous.Value) == false ||
                float.IsFinite(seconds) == false || seconds <= 0f)
            {
                return false;
            }

            if (pattern != null && (pattern.Width != Width || pattern.Height != Height ||
                float.IsFinite(protection) == false || protection < 0f || protection > 1f))
            {
                throw new ArgumentException("Expected a matching pattern and a protection factor from zero to one.");
            }

            Vector2 radii = GetStrokeRadii(size);
            Vector2 start = previous.GetValueOrDefault(point);
            start.X -= MathF.Floor(start.X);
            point.X -= MathF.Floor(point.X);
            Vector2 delta = point - start;
            delta.X -= MathF.Round(delta.X);

            float distance = (delta / radii).Length();
            int samples = Math.Max(1, (int)MathF.Ceiling(distance / StepInRadii));
            float timedDeposit = Math.Min(seconds, MaximumStampSeconds) * DepositPerSecond;
            float strength = Math.Max(distance * DepositPerRadius, timedDeposit);

            if (previous.HasValue == false)
            {
                strength = Math.Max(ContactDeposit, strength);
            }

            Vector2 step = delta / samples;
            float amount = strength / samples;
            bool isChanged = false;

            for (int i = 0; i < samples; i++)
            {
                Vector2 center = start + step * (i + 0.5f);
                isChanged |= ApplyDab(center.X, center.Y, radii.X, radii.Y, channel, amount, tool,
                    pattern, protection);
            }

            if (isChanged)
            {
                Version++;
            }

            return isChanged;
        }
    }
}
