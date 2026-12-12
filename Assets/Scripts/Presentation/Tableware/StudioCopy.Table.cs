using System;
using AfterFiring.Application;
using AfterFiring.Domain;

namespace AfterFiring.Presentation
{
    public partial class StudioCopy
    {
        public string GetTechnique(DishTechnique technique)
        {
            switch (technique)
            {
                case DishTechnique.Resist:
                    return Pick("Блюдце", "Saucer");

                case DishTechnique.Branch:
                    return Pick("Тарелка", "Plate");

                case DishTechnique.Marble:
                    return Pick("Мокрая глазурь", "Wet glaze");

                case DishTechnique.Stamp:
                    return Pick("Оттиск", "Leaf stamp");

                case DishTechnique.Beads:
                    return Pick("Бусины", "Beads");

                case DishTechnique.Dip:
                    return Pick("Окунание", "Dip glaze");

                case DishTechnique.Drip:
                    return Pick("Потёки", "Drips");

                case DishTechnique.Etch:
                    return Pick("Гравировка", "Sgraffito");

                case DishTechnique.Emboss:
                    return Pick("Тиснение", "Embossing");

                case DishTechnique.Mend:
                    return Pick("Мозаика", "Mosaic");

                case DishTechnique.Mix:
                    return Pick("Два слоя", "Two layers");

                case DishTechnique.Shape:
                    return Pick("Форма", "Shaping");

                case DishTechnique.Signature:
                    return Pick("Своя роспись", "Freestyle");

                default:
                    return Pick("Сервиз", "Assembly");
            }
        }

        public string GetStage(TableSession table)
        {
            if (table.Piece.IsComplete)
            {
                return Pick("Заказ готов", "Order complete");
            }

            string name = GetTechnique(table.Piece.Technique);

            if (table.Task.Count == 1)
            {
                return name;
            }

            int step = table.Step + 1;
            return Pick($"{name}  ·  {step} из {table.Task.Count}", $"{name}  ·  {step} of {table.Task.Count}");
        }

        public string GetCounter(DishPiece piece)
        {
            if (piece.IsComplete)
            {
                return "";
            }

            switch (piece.Technique)
            {
                case DishTechnique.Resist:

                    if (piece.Film != ResistStage.Paint)
                    {
                        return "";
                    }

                    int value = Math.Min(100, (int)(piece.Mask.GetCoverage() * 100f / BrushMask.Target));
                    return $"{value}%";

                case DishTechnique.Branch:
                    return $"{piece.Count} / 2";

                case DishTechnique.Marble:
                    return $"{piece.Wet.Count} / {WetGlaze.Drops}";
            }

            if (piece.TargetCount > 1)
            {
                return $"{piece.Count} / {piece.TargetCount}";
            }

            return "";
        }

        public string GetDishAction(TableSession table)
        {
            if (table.Step + 1 == table.Task.Count)
            {
                return Pick("Обжечь", "Fire");
            }

            switch (table.Task.GetStep(table.Step + 1))
            {
                case DishTechnique.Branch:
                    return Pick("К тарелке", "Paint plate");

                case DishTechnique.Stamp:
                    return Pick("Взять оттиск", "Use my stamp");

                case DishTechnique.Align:
                case DishTechnique.Bridge:
                case DishTechnique.Inlay:
                case DishTechnique.Lift:
                case DishTechnique.Twins:
                    return Pick("Соединить", "Assemble");

                default:
                    return Pick("Вторая работа", "Next piece");
            }
        }

        public string GetDishPrompt(TableSession table)
        {
            DishPiece piece = table.Piece;

            if (piece.IsComplete)
            {
                if (table.Set == 0 && table.Order == 0)
                {
                    return Pick("Твои листья теперь на штампе", "Your leaves are now a stamp");
                }

                if (table.Set == 1 && table.Order == 0)
                {
                    return Pick("Оттиск с лимонной ветки", "Lemon leaf print");
                }

                return Pick("Работа в альбоме", "Saved to your album");
            }

            if (piece.IsReady())
            {
                return GetReadyPrompt(table);
            }

            switch (piece.Technique)
            {
                case DishTechnique.Resist:

                    if (piece.Film == ResistStage.Peel)
                    {
                        return Pick("Потяни за край плёнки влево", "Peel the film to the left");
                    }

                    if (piece.Mask.GetCoverage() >= BrushMask.Target)
                    {
                        return Pick("Отпусти, глазурь растечётся по краям", "Lift your finger to let the glaze settle");
                    }

                    if (piece.Mask.GetCoverage() > 0f)
                    {
                        return Pick("Закрась светлые участки", "Cover the pale areas");
                    }

                    return Pick("Закрась фон на блюдце", "Paint the saucer");

                case DishTechnique.Branch:

                    if (piece.Count == 0)
                    {
                        return Pick("Вытяни лист от точки по стрелке", "Pull a leaf along the arrow");
                    }

                    return Pick("Добавь лист с другой стороны", "Add a leaf on the other side");

                case DishTechnique.Marble:

                    if (piece.Wet.Count == 0)
                    {
                        return Pick("Проведи по кругу через капли", "Draw through the drops in a circle");
                    }

                    return Pick("Протяни оставшиеся капли", "Draw through the remaining drops");

                case DishTechnique.Stamp:
                    return Pick("Коснись центра, чтобы отпечатать листья", "Tap the centre to stamp your leaves");

                case DishTechnique.Align:

                    if (piece.Motion == DishMotion.Bloom)
                    {
                        return Pick("Ветки сошлись", "The branches meet");
                    }

                    if (piece.IsAligned() && piece.IsHeld)
                    {
                        return Pick("Отпусти блюдце", "Let go of the saucer");
                    }

                    if (piece.IsGuided)
                    {
                        return Pick("Чуть доверни блюдце за край", "Give the rim a little turn");
                    }

                    if (table.Set == 0)
                    {
                        return Pick("Поверни блюдце, чтобы ветки сошлись", "Turn the saucer to join the branches");
                    }

                    return Pick("Поверни блюдце до совпадения меток", "Turn the saucer to match the marks");

                default:
                    return GetDetailPrompt(piece);
            }
        }

        private string GetReadyPrompt(TableSession table)
        {
            if (table.Step + 1 == table.Task.Count)
            {
                if (table.Piece.Technique == DishTechnique.Stamp)
                {
                    return Pick("Поверни оттиск по вкусу", "Turn the stamp as you like");
                }

                return Pick("Можно обжигать", "Ready for the kiln");
            }

            if (table.Set == 0 && table.Order == 0)
            {
                if (table.Step == 0)
                {
                    return Pick("У каждой веточки будет лимон", "Each branch leads to a lemon");
                }

                return Pick("Теперь поставь блюдце в центр", "Place the saucer in the middle");
            }

            if (table.Task.GetStep(table.Step + 1) == DishTechnique.Stamp)
            {
                return Pick("Вплети листья в середину", "Stamp your leaves in the centre");
            }

            if (table.Step == 1)
            {
                return Pick("Пора соединить обе работы", "Bring the two pieces together");
            }

            return Pick("Первая работа готова", "The first piece is ready");
        }

        private string GetDetailPrompt(DishPiece piece)
        {
            switch (piece.Technique)
            {
                case DishTechnique.Beads:
                    return Pick("Поставь каплю в каждый кружок", "Dab glaze in every circle");

                case DishTechnique.Dip:
                    return Pick("Веди от края к точке, чтобы окунуть под углом",
                        "Drag from the rim to the dot to tilt the glaze");

                case DishTechnique.Drip:
                    return Pick("Тяни капли от каймы до меток", "Pull drips from the rim to the dots");

                case DishTechnique.Etch:
                    return Pick("Процарапай узор по пунктиру", "Scratch along the dotted path");

                case DishTechnique.Emboss:
                    return Pick("Тяни от центра метки до края круга", "Pull each print out to its ring");

                case DishTechnique.Mend:
                    return Pick("Поверни каждый осколок к золотой метке", "Turn each shard to its gold mark");

                case DishTechnique.Mix:

                    if (piece.Count == 1)
                    {
                        return Pick("Вторым цветом закрась нижнюю полосу", "Brush the lower band in the other colour");
                    }

                    return Pick("Закрась верхнюю полосу цветом метки", "Match the dot and brush the top band");

                case DishTechnique.Shape:
                    return Pick("Подгони бока вазы к меткам", "Pull the sides of the vase to the marks");

                case DishTechnique.Signature:
                    return Pick("Оставь три своих мазка", "Make three strokes of your own");

                case DishTechnique.Lift:
                    return Pick("Сдвинь блюдце и открой рисунок", "Slide the saucer off to reveal the design");

                case DishTechnique.Bridge:
                    return Pick("Соедини берега золотой линией", "Link the shores with a golden line");

                case DishTechnique.Twins:
                    return Pick("Раздвинь пару до метки", "Slide the pair apart to the mark");

                case DishTechnique.Inlay:
                    return Pick("Поставь одинаковый знак на обоих изделиях", "Stamp a matching mark on both pieces");

                default:
                    throw new ArgumentOutOfRangeException(nameof(piece));
            }
        }
    }
}
