using System;

namespace AfterFiring.Domain
{
    public partial class GlazeCanvas
    {
        private const float EvenCoat = 0.54f;
        private const float StampRadius = 0.11f;
        private int[] _queue;
        private bool[] _marked;

        public bool PressStamp(float u, float v, int channel, GlazeOrder order, BrushTip tip, LeafPrint print)
        {
            if (float.IsFinite(u) == false || v < 0f || v > 1f || float.IsFinite(v) == false ||
                channel < 0 || channel >= ChannelCount)
            {
                return false;
            }

            u -= MathF.Floor(u);

            if (tip == BrushTip.Leaves)
            {
                print = print.GetUsable();
            }

            float radius = Height * StampRadius;
            float radiusX = radius * GetStampAspect(order);
            float centerX = u * Width;
            float centerY = v * Height;
            int firstY = Math.Max(0, (int)(centerY - radius));
            int lastY = Math.Min(Height - 1, (int)(centerY + radius));
            int firstX = (int)MathF.Floor(centerX - radiusX);
            int lastX = (int)(centerX + radiusX);
            bool isChanged = false;

            for (int y = firstY; y <= lastY; y++)
            {
                float dy = (y + 0.5f - centerY) / radius;

                for (int x = firstX; x <= lastX; x++)
                {
                    float dx = (x + 0.5f - centerX) / radiusX;
                    int mark = StampDesign.Sample(tip, dx, dy, print);

                    if (mark == GlazeOrder.Bare)
                    {
                        continue;
                    }

                    int pigment = (channel + mark) % ChannelCount;
                    int index = (y * Width + WrapColumn(x)) * ChannelCount + pigment;

                    if (_thickness[index] < EvenCoat)
                    {
                        SetThickness(index, EvenCoat);
                        isChanged = true;
                    }
                }
            }

            if (isChanged)
            {
                Version++;
            }

            return isChanged;
        }

        private static float GetStampAspect(GlazeOrder order)
        {
            if (order == null)
            {
                return 1f;
            }

            switch (order.Form)
            {
                case VesselForm.Bowl:
                    return 0.47f;

                case VesselForm.BudVase:
                case VesselForm.Jar:
                case VesselForm.Teapot:
                    return 0.54f;

                case VesselForm.Coupe:
                    return 0.38f;

                case VesselForm.Bottle:
                    return 0.84f;

                case VesselForm.Tumbler:
                case VesselForm.Vase:
                case VesselForm.Amphora:
                    return 1f;

                default:
                    return 0.78f;
            }
        }

        private bool TryFill(GlazeOrder order, float u, float v, int channel)
        {
            int startX = WrapColumn((int)(u * Width));
            int startY = Math.Min(Height - 1, (int)(v * Height));

            if (order.GetTarget(startX, startY) != channel)
            {
                return false;
            }

            if (_queue == null)
            {
                _queue = new int[Width * Height];
                _marked = new bool[_queue.Length];
            }

            int count = 0;
            EnqueueCell(order, channel, startX, startY, ref count);
            bool isChanged = false;

            for (int i = 0; i < count; i++)
            {
                int cell = _queue[i];
                int x = cell % Width;
                int y = cell / Width;
                int start = cell * ChannelCount;

                if (_thickness[start + channel] != EvenCoat || GetTotal(x, y) != EvenCoat)
                {
                    Erase(start, 1f, GlazeOrder.Bare, 0f);
                    SetThickness(start + channel, EvenCoat);
                    isChanged = true;
                }

                EnqueueCell(order, channel, WrapColumn(x - 1), y, ref count);
                EnqueueCell(order, channel, WrapColumn(x + 1), y, ref count);
                EnqueueCell(order, channel, x, y - 1, ref count);
                EnqueueCell(order, channel, x, y + 1, ref count);
            }

            for (int i = 0; i < count; i++)
            {
                _marked[_queue[i]] = false;
            }

            if (isChanged)
            {
                Version++;
            }

            return isChanged;
        }

        private void EnqueueCell(GlazeOrder order, int channel, int x, int y, ref int count)
        {
            if (y < 0 || y >= Height || order.GetTarget(x, y) != channel)
            {
                return;
            }

            int cell = y * Width + x;

            if (_marked[cell] == false)
            {
                _marked[cell] = true;
                _queue[count++] = cell;
            }
        }
    }
}
