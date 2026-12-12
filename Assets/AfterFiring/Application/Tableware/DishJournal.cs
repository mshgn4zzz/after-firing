using System;
using System.Collections.Generic;
using System.Numerics;

namespace AfterFiring.Application
{
    public class DishJournal
    {
        private const int PositionBits = 14;
        private const int Offset = 1 << (PositionBits - 1);
        private const int Mask = (1 << PositionBits) - 1;
        private const int Precision = 4096;
        private const int KindBits = 2 * PositionBits;

        private readonly List<int> _events = new List<int>();
        private int _gesture = -1;

        public int Count => _events.Count;

        public static int Encode(DishEntry kind, Vector2 position)
        {
            int x = (int)MathF.Round(Math.Clamp(position.X, -1.25f, 1.25f) * Precision);
            int y = (int)MathF.Round(Math.Clamp(position.Y, -1.25f, 1.25f) * Precision);
            return ((int)kind << KindBits) | ((x + Offset) << PositionBits) | (y + Offset);
        }

        public static int Encode(DishEntry kind, int value = 0)
        {
            return ((int)kind << KindBits) | value;
        }

        public static DishEntry ReadKind(int code)
        {
            return (DishEntry)(code >> KindBits);
        }

        public static int ReadValue(int code)
        {
            return code & Mask;
        }

        public static Vector2 ReadPosition(int code)
        {
            int x = ((code >> PositionBits) & Mask) - Offset;
            int y = (code & Mask) - Offset;
            return new Vector2(x, y) / Precision;
        }

        public int ReadAt(int index)
        {
            return _events[index];
        }

        public void Add(int code)
        {
            DishEntry entry = ReadKind(code);

            if (entry == DishEntry.Press)
            {
                _gesture = Count;
            }
            else if (entry == DishEntry.Release)
            {
                _gesture = -1;
            }

            _events.Add(code);
        }

        public void Trim(int length)
        {
            _events.RemoveRange(length, Count - length);
            _gesture = -1;
        }

        public int FindBoundary()
        {
            for (int i = Count - 1; i >= 0; i--)
            {
                DishEntry entry = ReadKind(_events[i]);

                if (entry == DishEntry.Press || entry == DishEntry.Advance || entry == DishEntry.Assist)
                {
                    return i;
                }
            }

            return -1;
        }

        public int[] Capture()
        {
            int count = Count;

            if (_gesture >= 0)
            {
                count = _gesture;
            }

            int[] copy = new int[count];
            _events.CopyTo(0, copy, 0, count);
            return copy;
        }
    }
}
