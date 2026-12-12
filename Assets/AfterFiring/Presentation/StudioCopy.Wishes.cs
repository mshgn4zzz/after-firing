using System;
using AfterFiring.Application;
using AfterFiring.Domain;

namespace AfterFiring.Presentation
{
    public partial class StudioCopy
    {
        public string GetWish(OrderWish wish, int strokes)
        {
            string brief = GetCondition(wish, strokes);
            return $"{OrderBonus.TargetScore}% {brief}  +{OrderBonus.Reward}";
        }

        public string GetWishResult(int completed, int reward)
        {
            int unlocked = OrderBonus.GetUnlockedCount(completed);
            string bonus = Pick($"Пожелание  +{reward}", $"Request bonus  +{reward}");

            if (unlocked == OrderBonus.ExtraGlazes)
            {
                return bonus;
            }

            int remaining = OrderBonus.WinsPerGlaze - 1 - completed % OrderBonus.WinsPerGlaze;

            if (remaining == 0)
            {
                Pigment pigment = OrderBonus.GetGlaze(unlocked);
                string name = GetPigment(pigment);
                return bonus + Pick($"  ·  Сдай заказ и открой «{name}»", $"  ·  Deliver to unlock {name}");
            }

            return bonus + Pick($"  ·  До новой глазури ещё {remaining}", $"  ·  {remaining} more for a new glaze");
        }

        private string GetCondition(OrderWish wish, int strokes)
        {
            switch (wish)
            {
                case OrderWish.NoFill:
                    return Pick("без заливки", "without Fill");

                case OrderWish.HandTurn:
                    return Pick("без мотора", "with the motor off");

                case OrderWish.Repeat:
                    return Pick("только «Повтором»", "using only Repeat");

                case OrderWish.FromMemory:
                    return Pick("без разметки", "with pattern hidden");

                case OrderWish.FastWheel:
                    int speed = OrderBonus.SpeedPercent;
                    return Pick($"на скорости от {speed}%", $"at {speed}% speed or more");

                case OrderWish.FewStrokes:
                    int limit = OrderBonus.StrokeLimit;
                    return Pick($"за {limit} мазков", $"in {limit} strokes") + $"  {strokes}/{limit}";

                default:
                    throw new ArgumentOutOfRangeException(nameof(wish));
            }
        }
    }
}
