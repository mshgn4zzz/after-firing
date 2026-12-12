using System;
using AfterFiring.Application;
using AfterFiring.Domain;

namespace AfterFiring.Presentation
{
    public partial class StudioCopy
    {
        public bool IsRussian { get; set; }

        public static string FormatCoins(int amount)
        {
            string digits = amount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            return digits.Replace(',', ' ');
        }

        public static string FormatCompactCoins(int amount)
        {
            if (amount >= 1000000000)
            {
                return $"{amount / 1000000000f:0.#}B";
            }

            if (amount >= 1000000)
            {
                return $"{amount / 1000000f:0.#}M";
            }

            if (amount >= 10000)
            {
                return $"{amount / 1000}K";
            }

            return amount.ToString();
        }

        public string Pick(string russian, string english)
        {
            if (IsRussian)
            {
                return russian;
            }

            return english;
        }

        public string GetForm(VesselForm form)
        {
            switch (form)
            {
                case VesselForm.Cup:
                    return Pick("Чашка", "Cup");

                case VesselForm.Bowl:
                    return Pick("Пиала", "Bowl");

                case VesselForm.Vase:
                    return Pick("Ваза", "Vase");

                case VesselForm.Tumbler:
                    return Pick("Стакан", "Tumbler");

                case VesselForm.BudVase:
                    return Pick("Вазочка", "Bud vase");

                case VesselForm.Pitcher:
                    return Pick("Кувшин", "Pitcher");

                case VesselForm.Goblet:
                    return Pick("Кубок", "Goblet");

                case VesselForm.Jar:
                    return Pick("Баночка", "Jar");

                case VesselForm.Amphora:
                    return Pick("Амфора", "Amphora");

                case VesselForm.Teapot:
                    return Pick("Чайник", "Teapot");

                case VesselForm.Coupe:
                    return Pick("Креманка", "Dessert bowl");

                case VesselForm.Bottle:
                    return Pick("Бутыль", "Bottle");

                default:
                    throw new ArgumentOutOfRangeException(nameof(form));
            }
        }

        public string GetPigment(Pigment pigment)
        {
            switch (pigment)
            {
                case Pigment.Lilac:
                    return Pick("Сирень", "Lilac");

                case Pigment.Honey:
                    return Pick("Мёд", "Honey");

                case Pigment.Jade:
                    return Pick("Нефрит", "Jade");

                case Pigment.Lagoon:
                    return Pick("Лагуна", "Lagoon");

                case Pigment.Coral:
                    return Pick("Коралл", "Coral");

                case Pigment.Lemon:
                    return Pick("Лимон", "Lemon");

                case Pigment.Indigo:
                    return Pick("Индиго", "Indigo");

                case Pigment.Rose:
                    return Pick("Роза", "Rose");

                case Pigment.Mint:
                    return Pick("Мята", "Mint");

                case Pigment.Tangerine:
                    return Pick("Манго", "Mango");

                case Pigment.Sky:
                    return Pick("Небо", "Sky");

                case Pigment.Plum:
                    return Pick("Слива", "Plum");

                case Pigment.Celadon:
                    return Pick("Селадон", "Celadon");

                case Pigment.Terracotta:
                    return Pick("Терракота", "Terracotta");

                case Pigment.Blackberry:
                    return Pick("Ежевика", "Blackberry");

                case Pigment.Cobalt:
                    return Pick("Кобальт", "Cobalt");

                case Pigment.Pistachio:
                    return Pick("Фисташка", "Pistachio");

                case Pigment.Apricot:
                    return Pick("Абрикос", "Apricot");

                default:
                    throw new ArgumentOutOfRangeException(nameof(pigment));
            }
        }

        public string GetTitle(GlazeMotif motif)
        {
            switch (motif)
            {
                case GlazeMotif.Surf:
                    return Pick("Волны", "Waves");

                case GlazeMotif.Sunset:
                    return Pick("Закат", "Sundown");

                case GlazeMotif.Shells:
                    return Pick("Ракушки", "Seashells");

                case GlazeMotif.Pennants:
                    return Pick("Регата", "Regatta");

                case GlazeMotif.Diamonds:
                    return Pick("Мозаика", "Mosaic");

                case GlazeMotif.Petals:
                    return Pick("Цветы", "Flowers");

                case GlazeMotif.Bubbles:
                    return Pick("Жемчуг", "Pearls");

                case GlazeMotif.Palms:
                    return Pick("Пальмы", "Palm trees");

                case GlazeMotif.Chevron:
                    return Pick("Зигзаги", "Zigzags");

                case GlazeMotif.Stars:
                    return Pick("Звёзды", "Starfish");

                case GlazeMotif.Fish:
                    return Pick("Рыбки", "Fish");

                case GlazeMotif.Hearts:
                    return Pick("Сердечки", "Hearts");

                case GlazeMotif.Citrus:
                    return Pick("Дольки", "Citrus");

                case GlazeMotif.Cherries:
                    return Pick("Вишни", "Cherries");

                case GlazeMotif.Olives:
                    return Pick("Оливы", "Olives");

                case GlazeMotif.Regatta:
                    return Pick("Паруса", "Sailboats");

                case GlazeMotif.Fans:
                    return Pick("Веера", "Fans");

                case GlazeMotif.Pears:
                    return Pick("Груши", "Pears");

                case GlazeMotif.Dragonflies:
                    return Pick("Стрекозы", "Dragonflies");

                case GlazeMotif.Scales:
                    return Pick("Чешуя", "Scales");

                default:
                    throw new ArgumentOutOfRangeException(nameof(motif));
            }
        }

        public string GetAdvice(GlazeResult result)
        {
            if (result.Runs01 > 0.08f)
            {
                return Pick("Глазурь потекла. Нанеси слой потоньше.", "Some glaze ran. Try a thinner coat.");
            }

            if (result.Color01 < 0.78f && result.Coverage01 > 0.1f)
            {
                return Pick("Проверь цвета на образце.", "Check the colours against the sketch.");
            }

            if (result.Precision01 < 0.75f && result.Coverage01 > 0.1f)
            {
                return Pick("Сотри лишнее губкой.", "Use the sponge to tidy up before firing.");
            }

            if (result.Coverage01 < 0.86f)
            {
                return Pick("Закрась узор со всех сторон.", "Fill the hatching all the way around.");
            }

            return Pick("Готово!", "Done!");
        }

        public string GetUpgrade(Upgrade upgrade)
        {
            switch (upgrade)
            {
                case Upgrade.Stencil:
                    return Pick("Трафарет", "Stencil");

                case Upgrade.Kiln:
                    return Pick("Печь", "Better kiln");

                case Upgrade.Display:
                    return Pick("Витрина", "Display");

                case Upgrade.Fill:
                    return Pick("Заливка", "Fill");

                case Upgrade.Undo:
                    return Pick("Отмена мазков", "Undo strokes");

                case Upgrade.Sponge:
                    return Pick("Мягкая губка", "Soft sponge");

                case Upgrade.Service:
                    return Pick("Чаевые за сервиз", "Dish set tips");

                default:
                    throw new ArgumentOutOfRangeException(nameof(upgrade));
            }
        }

        public string GetBenefit(Upgrade upgrade, int level)
        {
            switch (upgrade)
            {
                case Upgrade.Stencil:
                    return FormatBenefit(Pick("Радиус", "Stencil radius"),
                        UpgradeShop.StencilPercent, level);

                case Upgrade.Kiln:
                    return FormatBenefit(Pick("Время", "Firing time"), -UpgradeShop.KilnPercent, level);

                case Upgrade.Display:
                    return FormatBenefit(Pick("Монеты", "Coins"), UpgradeShop.DisplayPercent, level);

                case Upgrade.Fill:
                    return FormatCount(Pick("На заказ", "Per order"), level, UpgradeShop.FirstFill, 1);

                case Upgrade.Undo:
                    return FormatCount(Pick("Шагов назад", "Undo steps"), level, UpgradeShop.FirstUndo, 1);

                case Upgrade.Sponge:
                    return FormatBenefit(Pick("Защита узора", "Pattern protection"),
                        UpgradeShop.ProtectionPercent, level);

                case Upgrade.Service:
                    return FormatCount(Pick("Монет за этап", "Coins per step"), level, 0, UpgradeShop.ServiceTip);

                default:
                    throw new ArgumentOutOfRangeException(nameof(upgrade));
            }
        }

        private static string FormatCount(string label, int level, int initial, int step)
        {
            int current = initial + level * step;

            if (level >= UpgradeShop.MaxLevel)
            {
                return $"{label}  {current}";
            }

            return $"{label}  {current} → {current + step}";
        }

        private static string FormatBenefit(string label, int step, int level)
        {
            string current = FormatPercent(step * level);

            if (level >= UpgradeShop.MaxLevel)
            {
                return $"{label}  {current}";
            }

            string next = FormatPercent(step * (level + 1));
            return $"{label}  {current} → {next}";
        }

        private static string FormatPercent(int value)
        {
            return value.ToString("+0;−0;0", System.Globalization.CultureInfo.InvariantCulture) + "%";
        }
    }
}
