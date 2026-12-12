using System;

namespace AfterFiring.Domain
{
    public class GlazeKiln
    {
        private const float MeltSpread = 0.14f;
        private const float RunThreshold = 0.93f;
        private const float RunReach = 0.23f;
        private const float VisibleCoat = 0.045f;

        private float[] _melted = Array.Empty<float>();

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

            if (coating.Width != order.Width || coating.Height != order.Height)
            {
                throw new ArgumentException("Canvas and order must have the same resolution.");
            }

            if (coating.IsPainted() == false)
            {
                return default;
            }

            int length = coating.Width * coating.Height * GlazeCanvas.ChannelCount;

            if (_melted.Length != length)
            {
                _melted = new float[length];
            }

            float[] melted = _melted;
            SpreadPigment(coating, melted);
            int drainedTexels = RunGlaze(coating, melted);
            coating.Replace(melted);
            return GlazeAssessment.Measure(coating, order, drainedTexels);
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
                    float current = coating.GetTotal(x, y);

                    if (current <= RunThreshold || coating.GetTotal(x, y - 1) >= current * 0.84f)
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
    }
}
