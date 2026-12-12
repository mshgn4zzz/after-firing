using System;
using System.Numerics;

namespace AfterFiring.Domain
{
    public class WetGlaze
    {
        public const int Size = 384;
        public const int Drops = 12;
        public const int Required = 10;

        private const int Channels = 4;
        private const int RowLength = Size * Channels;
        private const int Patch = 64;
        private const float OuterLimit = 0.807f;
        private const float InnerLimit = 0.389f;
        private const float Scale = Size * 0.5f;
        private const float Centre = Scale - 0.5f;
        private const float DragRadius = Scale * 0.152f;
        private const float DropSize = 0.148f;
        private const float Step = 0.043f;
        private const int One = 256;

        private readonly byte[] _patch = new byte[Patch * Patch * Channels];
        private readonly Vector2[] _centres = new Vector2[Drops];
        private readonly bool[] _hits = new bool[Drops];

        public WetGlaze()
        {
            for (int i = 0; i < Drops; i++)
            {
                _centres[i] = GetCentre(i);
            }

            Reset();
        }

        public byte[] Pixels { get; } = new byte[RowLength * Size];
        public int Count { get; private set; }
        public int Revision { get; private set; }

        public static Vector2 GetCentre(int index)
        {
            return DishGeometry.GetPolar(DishGeometry.Turn * index / Drops, DishGeometry.DropRing);
        }

        public int FindNext()
        {
            return Array.IndexOf(_hits, false);
        }

        public void Reset()
        {
            Array.Clear(Pixels, 0, Pixels.Length);
            Array.Clear(_hits, 0, _hits.Length);
            Count = 0;

            foreach (Vector2 drop in _centres)
            {
                SeedDrop(drop * Scale + new Vector2(Centre));
            }

            Revision++;
        }

        public bool Pull(Vector2 start, Vector2 end)
        {
            Vector2 delta = end - start;
            float length = delta.Length();

            if (length < 0.012f || float.IsFinite(length) == false || length > 4f)
            {
                return false;
            }

            int steps = (int)MathF.Ceiling(length / Step);
            Vector2 movement = delta / steps;
            bool isMoved = false;

            for (int step = 0; step < steps; step++)
            {
                Vector2 point = start + movement * step;
                float squared = point.LengthSquared();

                if (squared < 0.053f || squared > 0.93f)
                {
                    continue;
                }

                for (int i = 0; i < Drops; i++)
                {
                    if (_hits[i] == false && Vector2.DistanceSquared(_centres[i], point) < DropSize * DropSize)
                    {
                        _hits[i] = true;
                        Count++;
                    }
                }

                Advect(point * Scale + new Vector2(Centre), movement * Scale);
                isMoved = true;
            }

            if (isMoved)
            {
                Revision++;
            }

            return isMoved;
        }

        private static float GetEdge(float radius, float distance)
        {
            return Math.Clamp((radius - distance) * Scale + 0.5f, 0f, 1f);
        }

        private void SeedDrop(Vector2 centre)
        {
            int extent = (int)(DropSize * Scale) + 1;

            for (int row = (int)centre.Y - extent; row <= centre.Y + extent; row++)
            {
                for (int column = (int)centre.X - extent; column <= centre.X + extent; column++)
                {
                    float distance = Vector2.Distance(new Vector2(column, row), centre) / Scale;
                    int pixel = row * RowLength + column * Channels;
                    float inner = GetEdge(0.121f, distance);
                    Pixels[pixel] = (byte)(255f * (GetEdge(0.146f, distance) - inner));
                    Pixels[pixel + 1] = (byte)(255f * (inner - GetEdge(0.097f, distance)));
                    Pixels[pixel + 2] = (byte)(255f * (GetEdge(0.075f, distance) - GetEdge(0.044f, distance)));
                    Pixels[pixel + 3] = (byte)(255f * (GetEdge(0.044f, distance) - GetEdge(0.023f, distance)));
                }
            }
        }

        private void Advect(Vector2 point, Vector2 velocity)
        {
            int left = Math.Clamp((int)point.X - Patch / 2, 0, Size - Patch);
            int top = Math.Clamp((int)point.Y - Patch / 2, 0, Size - Patch);
            const int stride = Patch * Channels;
            const float inner = Scale * InnerLimit;
            const float outer = Scale * OuterLimit;

            for (int row = 0; row < Patch; row++)
            {
                Buffer.BlockCopy(Pixels, (top + row) * RowLength + left * Channels, _patch, row * stride, stride);
            }

            for (int row = 0; row < Patch; row++)
            {
                float y = top + row;
                float dy = y - point.Y;
                float ry = y - Centre;

                for (int column = 0; column < Patch; column++)
                {
                    float x = column + left;
                    float dx = x - point.X;
                    float d = (dx * dx + dy * dy) / (DragRadius * DragRadius);

                    if (d >= 0.975f)
                    {
                        continue;
                    }

                    float rx = x - Centre;
                    float squared = rx * rx + ry * ry;

                    if (squared <= inner * inner || squared >= outer * outer)
                    {
                        continue;
                    }

                    float strength = (1f - d) * (1f - d) / (1f + 7.8f * d);
                    int u = (int)((column - velocity.X * strength) * One);
                    int v = (int)((row - velocity.Y * strength) * One);
                    int source = ((v >> 8) * Patch + (u >> 8)) * Channels;
                    int target = (top + row) * RowLength + (left + column) * Channels;
                    int fractionX = u & 255;
                    int fractionY = v & 255;

                    for (int channel = 0; channel < Channels; channel++)
                    {
                        int index = source + channel;
                        int a = _patch[index] * (One - fractionX) + _patch[index + Channels] * fractionX;
                        int b = _patch[index + stride] * (One - fractionX) +
                            _patch[index + stride + Channels] * fractionX;
                        Pixels[target + channel] = (byte)((a * (One - fractionY) + b * fractionY + 32768) >> 16);
                    }
                }
            }
        }
    }
}
