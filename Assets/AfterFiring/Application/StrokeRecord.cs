using AfterFiring.Domain;

namespace AfterFiring.Application
{
    public struct StrokeRecord
    {
        public int Fills { get; private set; }
        public int Count { get; private set; }
        public bool IsMissed { get; private set; }

        public void RecordStroke(StudioSession session)
        {
            if (session.Tool == PaintTool.Fill)
            {
                Fills++;
            }

            Count++;

            switch (session.Wish)
            {
                case OrderWish.NoFill:
                    IsMissed = Fills > 0;
                    break;

                case OrderWish.HandTurn:
                    IsMissed |= session.Spin01 > WheelSpeed.StopThreshold;
                    break;

                case OrderWish.Repeat:
                    IsMissed |= session.Tip != BrushTip.Repeat;
                    break;

                case OrderWish.FromMemory:
                    IsMissed |= session.IsGuideVisible;
                    break;

                case OrderWish.FastWheel:
                    IsMissed |= session.Spin01 < OrderBonus.SpeedPercent / 100f;
                    break;

                case OrderWish.FewStrokes:
                    IsMissed = Count > OrderBonus.StrokeLimit;
                    break;
            }
        }
    }
}
