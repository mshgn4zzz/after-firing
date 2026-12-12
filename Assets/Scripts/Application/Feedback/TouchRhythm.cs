using System;

namespace AfterFiring.Application
{
    public class TouchRhythm
    {
        private const double Window = 8d;
        private const int Capacity = 8;
        private const int Reserved = 2;
        private const double GestureInterval = 0.48d;
        private const double BrushInterval = 1.35d;
        private const double MinimumInterval = 0.16d;

        private readonly double[] _recent = new double[Capacity];
        private double _lastContact = double.NegativeInfinity;
        private double _lastStroke = double.NegativeInfinity;
        private int _next;
        private int _count;

        public bool TryPlay(TouchCue cue, double now)
        {
            if (cue == TouchCue.None || double.IsFinite(now) == false)
            {
                return false;
            }

            bool isMilestone = cue == TouchCue.Fired || cue == TouchCue.Join || cue == TouchCue.Lift;
            double interval = GestureInterval;

            if (isMilestone || cue == TouchCue.Preview)
            {
                interval = MinimumInterval;
            }

            if (now - _lastContact < interval || (cue == TouchCue.Glaze && now - _lastStroke < BrushInterval))
            {
                return false;
            }

            int allowance = Capacity;

            if (isMilestone == false && cue != TouchCue.Preview)
            {
                allowance -= Reserved;
            }

            int oldest = (_next + Capacity - allowance) % Capacity;

            if (_count >= allowance && now - _recent[oldest] < Window)
            {
                return false;
            }

            _lastContact = now;
            _recent[_next] = now;
            _count = Math.Min(Capacity, _count + 1);
            _next = (_next + 1) % Capacity;

            if (cue == TouchCue.Glaze)
            {
                _lastStroke = now;
            }

            return true;
        }
    }
}
