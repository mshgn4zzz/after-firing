using System;
using AfterFiring.Domain;

namespace AfterFiring.Application
{
    [Serializable]
    public struct StudioProfile
    {
        public int AcceptedOrders;
        public int Balance;
        public int Record;
        public int Stencil;
        public int Kiln;
        public int Display;
        public int Fill;
        public int Streak;
        public int CompletedWishes;
        public int[] CompletedDishes;
        public DishDraft[] Drafts;
        public int NextSet;
        public LeafPrint Print;
        public BrushSize BrushWidth;
        public BrushSize SpongeWidth;
        public float Music;
        public float Effects;
        public bool IsRussian;
        public bool IsHapticsMuted;

        public StudioProfile(bool isRussian) : this()
        {
            IsRussian = isRussian;
            BrushWidth = BrushSize.Fine;
            SpongeWidth = BrushSize.Fine;
            Music = 0.75f;
            Effects = 0.85f;
        }

        public void Normalize()
        {
            AcceptedOrders = Math.Clamp(AcceptedOrders, 0, int.MaxValue - 1);
            Balance = Math.Max(0, Balance);
            Record = Math.Clamp(Record, 0, 100);
            Stencil = Math.Clamp(Stencil, 0, UpgradeShop.MaxLevel);
            Kiln = Math.Clamp(Kiln, 0, UpgradeShop.MaxLevel);
            Display = Math.Clamp(Display, 0, UpgradeShop.MaxLevel);
            Fill = Math.Clamp(Fill, 0, UpgradeShop.MaxLevel);
            Streak = Math.Clamp(Streak, 0, UpgradeShop.MaxStreak);
            CompletedWishes = Math.Clamp(CompletedWishes, 0, int.MaxValue - 1);
            BrushWidth = NormalizeWidth(BrushWidth);
            SpongeWidth = NormalizeWidth(SpongeWidth);
            Music = ClampVolume(Music);
            Effects = ClampVolume(Effects);
        }

        public int GetLevel(Upgrade upgrade)
        {
            switch (upgrade)
            {
                case Upgrade.Stencil:
                    return Stencil;

                case Upgrade.Kiln:
                    return Kiln;

                case Upgrade.Display:
                    return Display;

                case Upgrade.Fill:
                    return Fill;

                default:
                    throw new ArgumentOutOfRangeException(nameof(upgrade));
            }
        }

        private static BrushSize NormalizeWidth(BrushSize size)
        {
            if (size < BrushSize.Hairline || size > BrushSize.Wide)
            {
                return BrushSize.Fine;
            }

            return size;
        }

        private static float ClampVolume(float volume)
        {
            if (float.IsFinite(volume) == false)
            {
                return 0.8f;
            }

            return Math.Clamp(volume, 0f, 1f);
        }
    }
}
