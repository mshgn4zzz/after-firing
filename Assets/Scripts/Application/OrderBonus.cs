using System;
using AfterFiring.Domain;

namespace AfterFiring.Application
{
    public static class OrderBonus
    {
        public const int FirstIndex = 20;
        public const int Reward = 15;
        public const int TargetScore = 90;
        public const int StrokeLimit = 6;
        public const int SpeedPercent = 65;
        public const int WinsPerGlaze = 3;
        public const int ExtraGlazes = (int)Pigment.Apricot - (int)Pigment.Celadon + 1;

        public static OrderWish GetWish(int order)
        {
            if (order < FirstIndex)
            {
                return OrderWish.None;
            }

            switch ((order - FirstIndex) % 9)
            {
                case 0:
                    return OrderWish.NoFill;

                case 1:
                    return OrderWish.HandTurn;

                case 3:
                    return OrderWish.Repeat;

                case 4:
                    return OrderWish.FromMemory;

                case 6:
                    return OrderWish.FastWheel;

                case 7:
                    return OrderWish.FewStrokes;

                default:
                    return OrderWish.None;
            }
        }

        public static int GetUnlockedCount(int wins)
        {
            return Math.Clamp(wins / WinsPerGlaze, 0, ExtraGlazes);
        }

        public static Pigment GetGlaze(int index)
        {
            if (index < 0 || index >= ExtraGlazes)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return Pigment.Celadon + index;
        }
    }
}
