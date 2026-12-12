using System;

namespace AfterFiring.Domain
{
    public static class GlazeAssessment
    {
        private const float FullCoat = 0.36f;
        private const float Trace = 0.038f;
        private const float Overload = 0.95f;
        private const float PureColor = 0.92f;
        private const float VisibleSpillArea = 0.00032f;

        public static PigmentCoverage MeasurePigments(GlazeCanvas coating, GlazeOrder order)
        {
            if (coating.Width != order.Width || coating.Height != order.Height)
            {
                throw new ArgumentException("Canvas and order must have the same resolution.");
            }

            if (coating.IsPainted() == false)
            {
                return default;
            }

            Span<float> matches = stackalloc float[GlazeCanvas.ChannelCount];
            matches.Clear();
            float spill = 0f;
            float threshold = order.Width * order.Height * VisibleSpillArea;

            for (int y = 0; y < order.Height; y++)
            {
                for (int x = 0; x < order.Width; x++)
                {
                    int channel = order.GetTarget(x, y);

                    if (channel == GlazeOrder.Bare && spill >= threshold)
                    {
                        continue;
                    }

                    float load = coating.GetTotal(x, y);

                    if (load <= Trace)
                    {
                        continue;
                    }

                    if (channel == GlazeOrder.Bare)
                    {
                        spill += GetOpacity(load);
                        continue;
                    }

                    float amount = coating.GetThickness(x, y, channel);
                    matches[channel] += GetOpacity(load) * GetPurity(amount, load);
                }
            }

            return new PigmentCoverage(matches, order, spill >= threshold);
        }

        public static GlazeResult Measure(GlazeCanvas coating, GlazeOrder order, int drainedTexels = 0)
        {
            if (coating.Width != order.Width || coating.Height != order.Height)
            {
                throw new ArgumentException("Canvas and order must have the same resolution.");
            }

            if (coating.IsPainted() == false)
            {
                return default;
            }

            Span<float> matches = stackalloc float[GlazeCanvas.ChannelCount];
            matches.Clear();
            float covered = 0f;
            float correct = 0f;
            float spill = 0f;
            float excess = 0f;

            for (int y = 0; y < coating.Height; y++)
            {
                for (int x = 0; x < coating.Width; x++)
                {
                    float load = coating.GetTotal(x, y);

                    if (load <= Trace)
                    {
                        continue;
                    }

                    float opacity = GetOpacity(load);
                    excess += Math.Max(0f, load - Overload);
                    int target = order.GetTarget(x, y);

                    if (target == GlazeOrder.Bare)
                    {
                        spill += opacity;
                        continue;
                    }

                    float match = opacity * GetPurity(coating.GetThickness(x, y, target), load);
                    covered += opacity;
                    correct += match;
                    matches[target] += match;
                }
            }

            int colors = 0;
            float balanced = 0f;

            for (int channel = 0; channel < matches.Length; channel++)
            {
                int area = order.GetArea(channel);

                if (area > 0)
                {
                    colors++;
                    balanced += matches[channel] / area;
                }
            }

            float coverage = covered / order.PaintedArea;
            float color = correct / Math.Max(1f, covered);
            float precision = covered / Math.Max(1f, covered + 1.45f * spill);
            float runs = Math.Clamp(drainedTexels / Math.Max(1f, covered + spill), 0f, 1f);
            float overload = Math.Clamp(excess / Math.Max(1f, covered + spill), 0f, 1f);
            float craft = 1f - Math.Min(0.35f, 0.8f * runs + 0.5f * overload);
            float alignment = 0.58f * correct / order.PaintedArea + 0.42f * balanced / colors;
            float quality = alignment * MathF.Sqrt(precision) * craft;
            int score = Math.Clamp((int)MathF.Round(100f * quality), 0, 100);
            return new GlazeResult(score, coverage, color, precision, runs);
        }

        private static float GetOpacity(float load)
        {
            return Math.Min(1f, (load - Trace) / (FullCoat - Trace));
        }

        private static float GetPurity(float amount, float load)
        {
            return Math.Min(1f, amount / (load * PureColor));
        }
    }
}
