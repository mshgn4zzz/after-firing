using System;

namespace AfterFiring.Application
{
    public static class UpgradeShop
    {
        public const int UpgradeCount = (int)Upgrade.Service + 1;
        public const int MaxLevel = 4;
        public const int FirstUndo = 5;
        public const int ProtectionPercent = 20;
        public const int ServiceTip = 5;
        public const int FirstFill = 1;
        public const int MaxStreak = 6;
        public const int StreakTarget = 90;
        public const int StreakStep = 5;
        public const int StencilPercent = 20;
        public const int KilnPercent = 15;
        public const int DisplayPercent = 20;

        public static int GetPrice(Upgrade upgrade, int level)
        {
            if ((uint)upgrade >= UpgradeCount || level < 0 || level >= MaxLevel)
            {
                return 0;
            }

            int basePrice = 30 + 10 * (int)upgrade;
            return basePrice + 30 * level * (level + 1);
        }

        public static int GetReward(int score, int displayLevel)
        {
            int baseReward = score * (40 + score) / 250;
            return baseReward * (100 + displayLevel * DisplayPercent) / 100;
        }

        public static int GetDishReward(int steps, int displayLevel, int serviceLevel)
        {
            int baseReward = 24 + steps * 17;
            return baseReward * (100 + displayLevel * DisplayPercent) / 100 + steps * serviceLevel * ServiceTip;
        }

        public static int GetStreakBonus(int score, int previousStreak)
        {
            if (score < StreakTarget)
            {
                return 0;
            }

            return StreakStep * Math.Clamp(previousStreak, 0, MaxStreak - 1);
        }

        public static bool TryPurchase(ref StudioProfile profile, Upgrade upgrade)
        {
            if ((uint)upgrade >= UpgradeCount)
            {
                return false;
            }

            int level = profile.GetLevel(upgrade);
            int price = GetPrice(upgrade, level);

            if (price <= 0 || profile.Balance < price)
            {
                return false;
            }

            switch (upgrade)
            {
                case Upgrade.Stencil:
                    profile.Stencil++;
                    break;

                case Upgrade.Kiln:
                    profile.Kiln++;
                    break;

                case Upgrade.Display:
                    profile.Display++;
                    break;

                case Upgrade.Fill:
                    profile.Fill++;
                    break;

                case Upgrade.Undo:
                    profile.Undo++;
                    break;

                case Upgrade.Sponge:
                    profile.Sponge++;
                    break;

                case Upgrade.Service:
                    profile.Service++;
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(upgrade));
            }

            profile.Balance -= price;
            return true;
        }
    }
}
