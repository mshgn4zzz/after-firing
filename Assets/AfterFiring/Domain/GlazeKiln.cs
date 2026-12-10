using System;

namespace AfterFiring.Domain
{
    public class GlazeKiln
    {
        private const float MeltSpread = 0.14f;
        private const float RunThreshold = 0.93f;
        private const float RunReach = 0.23f;
        private const float BandEdgeTolerance = 0.065f;
        private const float VisibleCoat = 0.045f;
        private const float DesiredCoat = 0.40f;

        public GlazeResult Fire(GlazeCanvas coating, GlazeOrder order)
        {
            if (coating == null)
            {
                throw new ArgumentNullException(nameof(coating));
            }

            if (order == null)
            {
                throw new ArgumentNullException(nameof(order));
            }

            if (coating.HasGlaze == false)
            {
                return default;
            }

            float[] melted = new float[coating.Width * coating.Height * GlazeCanvas.ChannelCount];
            SpreadPigment(coating, melted);
            int drainedTexels = RunGlaze(coating, melted);
            coating.Replace(melted);
            return Assess(coating, order, drainedTexels);
        }

        private static void SpreadPigment(GlazeCanvas coating, float[] melted)
        {
            for (int y = 0; y < coating.Height; y++)
            {
                int below = Math.Max(0, y - 1);
                int above = Math.Min(coating.Height - 1, y + 1);
                for (int x = 0; x < coating.Width; x++)
                {
                    int start = (y * coating.Width + x) * GlazeCanvas.ChannelCount;
                    for (int channel = 0; channel < GlazeCanvas.ChannelCount; channel++)
                    {
                        float center = coating.GetThickness(x, y, channel);
                        float edges = coating.GetThickness(x, below, channel) +
                            coating.GetThickness(x, above, channel) +
                            coating.GetThickness(x - 1, y, channel) + coating.GetThickness(x + 1, y, channel);
                        melted[start + channel] = center * (1f - MeltSpread) + edges * (MeltSpread * 0.25f);
                    }
                }
            }
        }

        private static int RunGlaze(GlazeCanvas coating, float[] melted)
        {
            int drainedTexels = 0;
            for (int x = 0; x < coating.Width; x++)
            {
                float groove = GetGroove(x, coating.Width);
                for (int y = coating.Height - 1; y > 0; y--)
                {
                    float current = GetTotal(coating, x, y);
                    if (current <= RunThreshold || GetTotal(coating, x, y - 1) >= current * 0.84f)
                    {
                        continue;
                    }

                    float pressure = Math.Clamp((current - RunThreshold) * 1.15f, 0f, 1f);
                    int length = Math.Min(y, (int)(coating.Height * RunReach * pressure * groove));
                    if (length < 2)
                    {
                        continue;
                    }

                    drainedTexels += TransferRun(coating, melted, x, y, length, pressure);
                }
            }

            return drainedTexels;
        }

        private static float GetGroove(int x, int width)
        {
            float angle = x * (MathF.PI * 2f / width);
            float grooves = MathF.Sin(angle * 17f + MathF.Sin(angle * 5f) * 0.7f);
            return 0.18f + 0.82f * MathF.Pow((grooves + 1f) * 0.5f, 3f);
        }

        private static int TransferRun(GlazeCanvas coating, float[] melted, int x, int y, int length, float pressure)
        {
            int drainedTexels = 0;
            for (int step = 1; step <= length; step++)
            {
                float taper = 1f - (float)step / (length + 1);
                float rate = (0.25f + 0.49f * taper) * pressure;
                int row = y - step;
                int start = (row * coating.Width + x) * GlazeCanvas.ChannelCount;
                float exposed = 0f;

                for (int channel = 0; channel < GlazeCanvas.ChannelCount; channel++)
                {
                    float flowed = coating.GetThickness(x, y, channel) * rate;
                    float previous = melted[start + channel];
                    float thickness = Math.Max(previous, flowed);
                    melted[start + channel] = thickness;
                    exposed += thickness - previous;
                }

                if (exposed > VisibleCoat)
                {
                    drainedTexels++;
                }
            }

            return drainedTexels;
        }

        private static GlazeResult Assess(GlazeCanvas coating, GlazeOrder order, int drainedTexels)
        {
            float bandArea = 0f;
            float coatInBand = 0f;
            float pigmentInBand = 0f;
            float totalPigment = 0f;
            float rimPigment = 0f;
            float mixedPigment = 0f;
            float excess = 0f;
            float otherGlaze = 0f;
            int painted = 0;
            int rimTexels = 0;

            for (int y = 0; y < coating.Height; y++)
            {
                float v = (y + 0.5f) / coating.Height;
                float offsetFromBand = Math.Max(order.BandBottom - v, v - order.BandTop);
                float bandWeight = 1f - Math.Clamp(offsetFromBand / BandEdgeTolerance, 0f, 1f);
                bool isRim = v >= order.RimStart;
                bandArea += bandWeight * coating.Width;

                for (int x = 0; x < coating.Width; x++)
                {
                    float total = GetTotal(coating, x, y);
                    float first = coating.GetThickness(x, y, order.FirstGlaze);
                    float second = coating.GetThickness(x, y, order.SecondGlaze);
                    totalPigment += total;
                    coatInBand += Math.Min(total / DesiredCoat, 1f) * bandWeight;
                    pigmentInBand += total * bandWeight;
                    mixedPigment += 2f * Math.Min(first, second) * bandWeight;
                    otherGlaze += total - first - second;
                    excess += Math.Max(0f, total - RunThreshold);
                    if (isRim)
                    {
                        rimPigment += total;
                        rimTexels++;
                    }

                    if (total > VisibleCoat)
                    {
                        painted++;
                    }
                }
            }

            float coverage = coatInBand / Math.Max(bandArea, 1f);
            float centering = pigmentInBand / Math.Max(totalPigment, 0.001f);
            float band = 0.68f * coverage + 0.32f * centering;
            float rim = 1f - Math.Clamp(7f * rimPigment / Math.Max(rimTexels, 1), 0f, 1f);
            float mix = Math.Clamp(mixedPigment / Math.Max(pigmentInBand, 0.001f), 0f, 1f);
            float runs = Math.Clamp(4f * drainedTexels / Math.Max(painted, 1), 0f, 1f);
            float misuse = otherGlaze / Math.Max(totalPigment, 0.001f);
            float pooled = 3f * excess / Math.Max(painted, 1);
            float control = 1f - Math.Clamp(misuse * 1.6f + pooled + runs * 0.75f, 0f, 1f);
            float engagement = 0.30f + 0.70f * Math.Clamp(coverage / 0.58f, 0f, 1f);
            float quality = 0.44f * band + 0.25f * rim + 0.20f * mix + 0.11f * control;
            int score = (int)MathF.Round(100f * quality * engagement);
            return new GlazeResult(score, band, rim, mix, control, runs);
        }

        private static float GetTotal(GlazeCanvas coating, int x, int y)
        {
            return coating.GetThickness(x, y, 0) + coating.GetThickness(x, y, 1) + coating.GetThickness(x, y, 2);
        }
    }
}
