using System;

namespace AfterFiring.Domain
{
    public class GlazeOrder
    {
        public const int Bare = -1;

        private readonly Pigment[] _palette;
        private readonly sbyte[] _pattern;
        private readonly int[] _areas;

        public GlazeOrder(VesselForm form, GlazeMotif motif, Pigment[] palette, int repeat, float offset,
            int width, int height, bool isAlternating = false)
        {
            if (palette == null || palette.Length != GlazeCanvas.ChannelCount)
            {
                throw new ArgumentException("Supply one pigment for each channel.", nameof(palette));
            }

            if (width < 2 || height < 2 || repeat < 1 || float.IsFinite(offset) == false)
            {
                throw new ArgumentException("Invalid stencil dimensions or pattern parameters.");
            }

            if (isAlternating && repeat % 2 != 0)
            {
                throw new ArgumentException("Alternating motifs need an even repeat count.", nameof(repeat));
            }

            Form = form;
            Motif = motif;
            Repeat = repeat;
            Width = width;
            Height = height;
            _palette = (Pigment[])palette.Clone();
            _areas = new int[GlazeCanvas.ChannelCount];
            _pattern = new sbyte[checked(width * height)];

            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;

                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    float cycle = u * repeat + offset;
                    int channel = MotifDesign.Sample(motif, cycle, v);

                    if (isAlternating && channel == 0 && (int)MathF.Floor(cycle) % 2 == 1)
                    {
                        channel = 3;
                    }

                    _pattern[y * width + x] = (sbyte)channel;

                    if (channel != Bare)
                    {
                        _areas[channel]++;
                        PaintedArea++;
                    }
                }
            }

            if (PaintedArea == 0)
            {
                throw new ArgumentException("The stencil has no paintable cells.");
            }
        }

        public GlazeOrder(GlazeOrder source, Pigment[] palette)
        {
            if (source == null || palette == null || palette.Length != GlazeCanvas.ChannelCount)
            {
                throw new ArgumentException("Expected an order and a full set of replacement pigments.");
            }

            Form = source.Form;
            Motif = source.Motif;
            Repeat = source.Repeat;
            Width = source.Width;
            Height = source.Height;
            PaintedArea = source.PaintedArea;
            _pattern = source._pattern;
            _areas = source._areas;
            _palette = (Pigment[])palette.Clone();
        }

        public VesselForm Form { get; }
        public GlazeMotif Motif { get; }
        public int Repeat { get; }
        public int Width { get; }
        public int Height { get; }
        public int PaintedArea { get; }

        public int GetTarget(int x, int y)
        {
            return _pattern[y * Width + x];
        }

        public int GetArea(int channel)
        {
            return _areas[channel];
        }

        public Pigment GetPigment(int channel)
        {
            return _palette[channel];
        }
    }
}
