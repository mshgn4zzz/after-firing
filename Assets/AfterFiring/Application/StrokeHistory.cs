using AfterFiring.Domain;

namespace AfterFiring.Application
{
    public class StrokeHistory
    {
        private const int Capacity = 5;

        private readonly float[][] _history = new float[Capacity][];
        private readonly StrokeRecord[] _records = new StrokeRecord[Capacity];
        private float[] _pending;
        private StrokeRecord _pendingRecord;
        private int _next;

        public int Count { get; private set; }

        public void Capture(GlazeCanvas coating, StrokeRecord record)
        {
            if (_pending == null)
            {
                _pending = new float[coating.Width * coating.Height * GlazeCanvas.ChannelCount];
            }

            coating.CopyTo(_pending);
            _pendingRecord = record;
        }

        public void Commit()
        {
            float[] recycled = _history[_next];
            _history[_next] = _pending;
            _records[_next] = _pendingRecord;
            _pending = recycled;
            _next = (_next + 1) % Capacity;

            if (Count < Capacity)
            {
                Count++;
            }
        }

        public bool TryUndo(GlazeCanvas coating, ref StrokeRecord record)
        {
            if (Count == 0)
            {
                return false;
            }

            _next = (_next + Capacity - 1) % Capacity;
            coating.Replace(_history[_next]);
            record = _records[_next];
            Count--;
            return true;
        }

        public void Reset()
        {
            Count = 0;
            _next = 0;
        }
    }
}
