using System;

namespace AfterFiring.Domain
{
    public class GlazeCanvas
    {
        public const int ChannelCount = 3;

        private const float BrushRadiusU = 0.079f;
        private const float BrushRadiusV = 0.098f;
        private const float DepositPerSecond = 3.65f;
        private const float MaximumStampSeconds = 0.25f;

        private readonly float[] _thickness;
        private readonly byte[] _packedThickness;

        public GlazeCanvas(int width, int height)
        {
            if (width < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(width));
            }

            if (height < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(height));
            }

            Width = width;
            Height = height;
            int channelLength = checked(width * height * ChannelCount);
            _thickness = new float[channelLength];
            _packedThickness = new byte[channelLength];
        }

        public int Width { get; }
        public int Height { get; }
        public int Version { get; private set; }
        public bool HasGlaze { get; private set; }

        public bool Paint(float u, float v, int channel, float seconds)
        {
            if (float.IsFinite(u) == false || float.IsFinite(v) == false || float.IsFinite(seconds) == false ||
                v < 0f || v > 1f || seconds <= 0f || channel < 0 || channel >= ChannelCount)
            {
                return false;
            }

            u -= MathF.Floor(u);
            float strength = Math.Min(seconds, MaximumStampSeconds) * DepositPerSecond;
            int firstColumn = (int)MathF.Floor((u - BrushRadiusU) * Width);
            int lastColumn = (int)MathF.Ceiling((u + BrushRadiusU) * Width);
            int firstRow = Math.Max(0, (int)MathF.Floor((v - BrushRadiusV) * Height));
            int lastRow = Math.Min(Height - 1, (int)MathF.Ceiling((v + BrushRadiusV) * Height));
            bool isPainted = false;

            for (int row = firstRow; row <= lastRow; row++)
            {
                float offsetV = ((row + 0.5f) / Height - v) / BrushRadiusV;
                for (int column = firstColumn; column <= lastColumn; column++)
                {
                    float offsetU = ((column + 0.5f) / Width - u) / BrushRadiusU;
                    float falloff = 1f - offsetU * offsetU - offsetV * offsetV;
                    if (falloff <= 0f)
                    {
                        continue;
                    }

                    int index = (row * Width + WrapColumn(column)) * ChannelCount + channel;
                    float next = Math.Min(1f, _thickness[index] + falloff * falloff * strength);
                    if (next > _thickness[index])
                    {
                        SetThickness(index, next);
                        isPainted = true;
                    }
                }
            }

            if (isPainted)
            {
                HasGlaze = true;
                Version++;
            }

            return isPainted;
        }

        public bool Clear()
        {
            if (HasGlaze == false)
            {
                return false;
            }

            Array.Clear(_thickness, 0, _thickness.Length);
            Array.Clear(_packedThickness, 0, _packedThickness.Length);
            HasGlaze = false;
            Version++;
            return true;
        }

        public float GetThickness(int x, int y, int channel)
        {
            if (y < 0 || y >= Height || channel < 0 || channel >= ChannelCount)
            {
                throw new ArgumentOutOfRangeException(nameof(y), "The glaze sample must use a valid row and channel.");
            }

            return _thickness[(y * Width + WrapColumn(x)) * ChannelCount + channel];
        }

        public void CopyPacked(byte[] rgb)
        {
            if (rgb == null || rgb.Length != _packedThickness.Length)
            {
                throw new ArgumentException("The destination must store three bytes per glaze texel.", nameof(rgb));
            }

            Buffer.BlockCopy(_packedThickness, 0, rgb, 0, _packedThickness.Length);
        }

        public void Replace(float[] thickness)
        {
            if (thickness == null || thickness.Length != _thickness.Length)
            {
                throw new ArgumentException(
                    "The replacement must store three channels per glaze texel.", nameof(thickness));
            }

            bool isPainted = false;
            for (int index = 0; index < _thickness.Length; index++)
            {
                float amount = Math.Clamp(thickness[index], 0f, 1f);
                SetThickness(index, amount);
                isPainted |= amount > 0f;
            }

            HasGlaze = isPainted;
            Version++;
        }

        private void SetThickness(int index, float amount)
        {
            _thickness[index] = amount;
            _packedThickness[index] = (byte)(amount * byte.MaxValue + 0.5f);
        }

        private int WrapColumn(int x)
        {
            int column = x % Width;
            if (column < 0)
            {
                column += Width;
            }

            return column;
        }
    }
}
