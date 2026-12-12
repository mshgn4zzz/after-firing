using System;

namespace AfterFiring.Domain
{
    public readonly struct PigmentCoverage : IEquatable<PigmentCoverage>
    {
        private const int BitsPerChannel = 8;

        private readonly ulong _percentages;

        public PigmentCoverage(ReadOnlySpan<float> matches, GlazeOrder order, bool isOutsideContour = false)
        {
            if (order == null || matches.Length != GlazeCanvas.ChannelCount || matches.Length > sizeof(ulong))
            {
                throw new ArgumentException("Expected a complete set of glaze channels and an order.");
            }

            _percentages = 0;
            IsOutsideContour = isOutsideContour;

            for (int channel = 0; channel < matches.Length; channel++)
            {
                int area = order.GetArea(channel);

                if (area > 0)
                {
                    float coverage = Math.Clamp(matches[channel] / area, 0f, 1f);
                    ulong percent = (ulong)MathF.Round(coverage * 100f);
                    _percentages |= percent << (channel * BitsPerChannel);
                }
            }
        }

        public bool IsOutsideContour { get; }

        public int GetPercent(int channel)
        {
            if (channel < 0 || channel >= GlazeCanvas.ChannelCount)
            {
                throw new ArgumentOutOfRangeException(nameof(channel));
            }

            return (int)((_percentages >> (channel * BitsPerChannel)) & byte.MaxValue);
        }

        public bool Equals(PigmentCoverage other)
        {
            return _percentages == other._percentages && IsOutsideContour == other.IsOutsideContour;
        }

        public override bool Equals(object obj)
        {
            return obj is PigmentCoverage other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(_percentages, IsOutsideContour);
        }
    }
}
