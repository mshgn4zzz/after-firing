using System;
using System.Numerics;
using AfterFiring.Domain;

namespace AfterFiring.Application
{
    public partial class StudioSession
    {
        private const float RibbonSpacing = 0.045f;
        private const float ScribeScale = 0.245f;

        private Vector2? _lastTouch;

        public BrushTip Tip { get; private set; }

        public BrushSize GetBrushSize()
        {
            if (Tip != BrushTip.Standard)
            {
                return BrushSize.Fixed;
            }

            switch (Tool)
            {
                case PaintTool.Brush:
                    return _profile.BrushWidth;

                case PaintTool.Sponge:
                    return _profile.SpongeWidth;

                default:
                    return BrushSize.Fixed;
            }
        }

        public void BreakContact()
        {
            _lastTouch = null;
        }

        private bool TrySelectBrushSize(float value)
        {
            BrushSize current = GetBrushSize();

            if (current == BrushSize.Fixed || value < (int)BrushSize.Hairline ||
                IsIndex(value, (int)BrushSize.Wide + 1) == false || (BrushSize)value == current)
            {
                return false;
            }

            BrushSize size = (BrushSize)value;

            if (Tool == PaintTool.Sponge)
            {
                _profile.SpongeWidth = size;
            }
            else
            {
                _profile.BrushWidth = size;
            }

            Signal(TouchCue.Pick);
            _progress.Save(_profile);
            return true;
        }

        private void SelectTool(PaintTool tool)
        {
            BrushTip next = BrushTip.Standard;

            if (Tool == tool)
            {
                next = GetNextTip();
            }

            if (tool != Tool || Tip != next)
            {
                Signal(TouchCue.Pick);
            }

            Tool = tool;
            Tip = next;

            if ((tool == PaintTool.Stencil || tool == PaintTool.Fill) && Order.GetArea(GlazeIndex) == 0)
            {
                GlazeIndex = 0;
            }
        }

        private BrushTip GetNextTip()
        {
            if (Tool == PaintTool.Stencil && Tip == BrushTip.Standard)
            {
                return BrushTip.Repeat;
            }

            if (IsFree == false)
            {
                return BrushTip.Standard;
            }

            if (Tool == PaintTool.Stamp)
            {
                switch (Tip)
                {
                    case BrushTip.Standard:
                        return BrushTip.Leaves;

                    case BrushTip.Leaves:
                        return BrushTip.Fish;

                    case BrushTip.Fish:
                        return BrushTip.Sun;

                    default:
                        return BrushTip.Standard;
                }
            }

            if (Tip != BrushTip.Standard)
            {
                return BrushTip.Standard;
            }

            switch (Tool)
            {
                case PaintTool.Brush:
                    return BrushTip.Ribbon;

                case PaintTool.Sponge:
                    return BrushTip.Scribe;

                case PaintTool.Detail:
                    return BrushTip.Marble;

                default:
                    return BrushTip.Standard;
            }
        }

        private bool PaintWithTip(float u, float v, float seconds)
        {
            BrushSize size = GetBrushSize();
            Vector2 point = new Vector2(u, v);

            if (size != BrushSize.Fixed)
            {
                float protection = 0f;

                if (Tool == PaintTool.Sponge && IsFree == false)
                {
                    protection = _profile.Sponge * UpgradeShop.ProtectionPercent / 100f;
                }

                bool isApplied = Coating.PaintStroke(_lastTouch, point, GlazeIndex, seconds, Tool, size,
                    Order, protection);
                _lastTouch = point;
                return isApplied;
            }

            float radius = GetBrushScale();

            switch (Tip)
            {
                case BrushTip.Repeat:
                    bool isChanged = false;

                    for (int i = 0; i < Order.Repeat; i++)
                    {
                        float offset = u + i / (float)Order.Repeat;
                        isChanged |= Coating.Paint(offset, v, GlazeIndex, seconds, Tool, Order, radius);
                    }

                    return isChanged;

                case BrushTip.Ribbon:
                    int next = (GlazeIndex + 1) % GlazeCanvas.ChannelCount;
                    bool isLower = Coating.Paint(u, v - RibbonSpacing, GlazeIndex, seconds, PaintTool.Detail,
                        Order, radius);
                    bool isUpper = Coating.Paint(u, v + RibbonSpacing, next, seconds, PaintTool.Detail,
                        Order, radius);
                    return isLower || isUpper;

                case BrushTip.Scribe:
                    return Coating.Paint(u, v, GlazeIndex, seconds * 3f, Tool, Order, radius);

                case BrushTip.Marble:
                    bool isDragged = _lastTouch.HasValue && Coating.Pull(_lastTouch.Value, point);
                    _lastTouch = point;
                    return isDragged;

                case BrushTip.Fish:
                case BrushTip.Sun:
                case BrushTip.Leaves:
                    return Coating.PressStamp(u, v, GlazeIndex, Order, Tip, _profile.Print);

                default:
                    return Coating.Paint(u, v, GlazeIndex, seconds, Tool, Order, radius);
            }
        }

        private float GetStencilScale()
        {
            float upgrade = 1f + _profile.Stencil * UpgradeShop.StencilPercent / 100f;

            if (Tip == BrushTip.Repeat)
            {
                return Math.Min(0.82f * upgrade, 5.2f / Order.Repeat);
            }

            return 1.65f * upgrade;
        }
    }
}
