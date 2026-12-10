using System;

namespace AfterFiring.Domain
{
    public class GlazeOrder
    {
        public GlazeOrder(VesselForm form, string title, string brief, int firstGlaze, int secondGlaze,
            float bandBottom, float bandTop, float rimStart)
        {
            if (firstGlaze < 0 || firstGlaze >= GlazeCanvas.ChannelCount)
            {
                throw new ArgumentOutOfRangeException(nameof(firstGlaze));
            }

            if (secondGlaze < 0 || secondGlaze >= GlazeCanvas.ChannelCount || firstGlaze == secondGlaze)
            {
                throw new ArgumentOutOfRangeException(nameof(secondGlaze));
            }

            if (bandBottom < 0f || bandBottom >= bandTop || bandTop >= rimStart || rimStart > 1f)
            {
                throw new ArgumentException("The order band must fit below the matte rim.");
            }

            Form = form;
            Title = title;
            Brief = brief;
            FirstGlaze = firstGlaze;
            SecondGlaze = secondGlaze;
            BandBottom = bandBottom;
            BandTop = bandTop;
            RimStart = rimStart;
        }

        public VesselForm Form { get; }
        public string Title { get; }
        public string Brief { get; }
        public int FirstGlaze { get; }
        public int SecondGlaze { get; }
        public float BandBottom { get; }
        public float BandTop { get; }
        public float RimStart { get; }
    }
}
