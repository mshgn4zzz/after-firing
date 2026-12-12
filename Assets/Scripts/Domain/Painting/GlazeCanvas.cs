using System;

namespace AfterFiring.Domain
{
    public partial class GlazeCanvas
    {
        public const int ChannelCount = 6;

        private const float BrushRadiusU = 0.079f;
        private const float BrushRadiusV = 0.098f;
        private const float DepositPerSecond = 3.65f;
        private const float MaximumStampSeconds = 0.25f;
        private const float StencilLimit = 0.64f;

        private readonly float[] _thickness;
        private readonly byte[] _packed;
        private int _coloredSamples;

        public GlazeCanvas(int width, int height)
        {
            if (width < 2 || height < 2)
            {
                throw new ArgumentException("The canvas must have at least two rows and columns.");
            }

            Width = width;
            Height = height;
            _thickness = new float[checked(width * height * ChannelCount)];
            _packed = new byte[_thickness.Length];
        }

        public int Width { get; }
        public int Height { get; }
        public int Version { get; private set; }

        public bool IsPainted()
        {
            return _coloredSamples > 0;
        }

        public bool Paint(float u, float v, int channel, float seconds, PaintTool tool = PaintTool.Brush,
            GlazeOrder stencil = null, float radius = 1f)
        {
            if (float.IsFinite(u) == false || float.IsFinite(v) == false || float.IsFinite(seconds) == false ||
                v < 0f || v > 1f || seconds <= 0f || channel < 0 || channel >= ChannelCount ||
                float.IsFinite(radius) == false || radius <= 0f || radius > 4f)
            {
                return false;
            }

            bool isGuided = tool == PaintTool.Stencil;
            bool isFill = tool == PaintTool.Fill;

            if ((isGuided || isFill) && (stencil == null || stencil.Width != Width || stencil.Height != Height))
            {
                throw new ArgumentException("A matching stencil is required.", nameof(stencil));
            }

            u -= MathF.Floor(u);

            if (isFill)
            {
                return TryFill(stencil, u, v, channel);
            }

            if (tool == PaintTool.Stamp)
            {
                return PressStamp(u, v, channel, stencil, BrushTip.Standard, default);
            }

            float strength = Math.Min(seconds, MaximumStampSeconds) * DepositPerSecond;

            if (isGuided)
            {
                strength *= 2.4f;
            }
            else if (tool == PaintTool.Detail)
            {
                strength *= 2.5f;
            }

            bool isChanged = ApplyDab(u, v, BrushRadiusU * radius, BrushRadiusV * radius, channel,
                strength, tool, stencil);

            if (isChanged)
            {
                Version++;
            }

            return isChanged;
        }

        public bool Clear()
        {
            if (IsPainted() == false)
            {
                return false;
            }

            Array.Clear(_thickness, 0, _thickness.Length);
            Array.Clear(_packed, 0, _packed.Length);
            _coloredSamples = 0;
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

        public float GetTotal(int x, int y)
        {
            int start = (y * Width + x) * ChannelCount;
            float total = 0f;

            for (int channel = 0; channel < ChannelCount; channel++)
            {
                total += _thickness[start + channel];
            }

            return total;
        }

        public void CopyPacked(byte[] rgb, int layer)
        {
            int length = Width * Height * 3;

            if (rgb == null || rgb.Length != length || layer < 0 || layer >= ChannelCount / 3)
            {
                throw new ArgumentException("Each layer must store three bytes per texel.", nameof(rgb));
            }

            Buffer.BlockCopy(_packed, length * layer, rgb, 0, length);
        }

        public void CopyTo(float[] destination)
        {
            Array.Copy(_thickness, destination, _thickness.Length);
        }

        public void Replace(float[] thickness)
        {
            if (thickness == null || thickness.Length != _thickness.Length)
            {
                throw new ArgumentException("The replacement must match the canvas.", nameof(thickness));
            }

            for (int index = 0; index < _thickness.Length; index++)
            {
                float amount = Math.Clamp(thickness[index], 0f, 1f);

                if (float.IsFinite(amount) == false)
                {
                    amount = 0f;
                }

                SetThickness(index, amount);
            }

            Version++;
        }

        private bool ApplyDab(float u, float v, float radiusU, float radiusV, int channel, float strength,
            PaintTool tool, GlazeOrder stencil, float protection = 0f)
        {
            int firstColumn = (int)MathF.Floor((u - radiusU) * Width);
            int lastColumn = (int)MathF.Ceiling((u + radiusU) * Width);
            int firstRow = Math.Max(0, (int)MathF.Floor((v - radiusV) * Height));
            int lastRow = Math.Min(Height - 1, (int)MathF.Ceiling((v + radiusV) * Height));
            bool isGuided = tool == PaintTool.Stencil;
            bool isChanged = false;

            for (int row = firstRow; row <= lastRow; row++)
            {
                float dy = ((row + 0.5f) / Height - v) / radiusV;

                for (int column = firstColumn; column <= lastColumn; column++)
                {
                    float dx = ((column + 0.5f) / Width - u) / radiusU;
                    float falloff = 1f - dx * dx - dy * dy;

                    if (falloff <= 0f)
                    {
                        continue;
                    }

                    int x = WrapColumn(column);

                    if (isGuided && stencil.GetTarget(x, row) != channel)
                    {
                        continue;
                    }

                    int start = (row * Width + x) * ChannelCount;

                    if (tool == PaintTool.Sponge)
                    {
                        int protectedChannel = GlazeOrder.Bare;

                        if (stencil != null && protection > 0f)
                        {
                            protectedChannel = stencil.GetTarget(x, row);
                        }

                        isChanged |= Erase(start, falloff * strength * 2f, protectedChannel, protection);
                        continue;
                    }

                    int index = start + channel;
                    float next = Math.Min(1f, _thickness[index] + falloff * falloff * strength);

                    if (isGuided)
                    {
                        next = Math.Min(StencilLimit, _thickness[index] + falloff * strength);
                    }

                    if (next > _thickness[index])
                    {
                        SetThickness(index, next);
                        isChanged = true;
                    }
                }
            }

            return isChanged;
        }

        private bool Erase(int start, float amount, int protectedChannel, float protection)
        {
            bool isChanged = false;

            for (int index = start; index < start + ChannelCount; index++)
            {
                if (_thickness[index] > 0f)
                {
                    float removal = amount;

                    if (index - start == protectedChannel)
                    {
                        removal *= 1f - protection;
                    }

                    SetThickness(index, Math.Max(0f, _thickness[index] - removal));
                    isChanged = true;
                }
            }

            return isChanged;
        }

        private void SetThickness(int index, float amount)
        {
            if (_thickness[index] > 0f)
            {
                _coloredSamples--;
            }

            if (amount > 0f)
            {
                _coloredSamples++;
            }

            _thickness[index] = amount;
            int layer = index % ChannelCount / 3;
            int offset = (layer * Width * Height + index / ChannelCount) * 3 + index % 3;
            _packed[offset] = (byte)(amount * byte.MaxValue + 0.5f);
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
