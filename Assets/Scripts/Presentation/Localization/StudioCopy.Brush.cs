using System;
using AfterFiring.Domain;

namespace AfterFiring.Presentation
{
    public partial class StudioCopy
    {
        public string GetToolName(PaintTool tool, BrushTip tip)
        {
            switch (tip)
            {
                case BrushTip.Standard:
                    return GetToolName(tool);

                case BrushTip.Repeat:
                    return Pick("Повтор", "Repeat");

                case BrushTip.Ribbon:
                    return Pick("Двойная", "Twin brush");

                case BrushTip.Scribe:
                    return Pick("Резец", "Scribe");

                case BrushTip.Marble:
                    return Pick("Мрамор", "Marble");

                case BrushTip.Leaves:
                    return Pick("Листья", "Leaves");

                case BrushTip.Sun:
                    return Pick("Солнце", "Sun");

                case BrushTip.Fish:
                    return Pick("Рыбка", "Fish");

                default:
                    throw new ArgumentOutOfRangeException(nameof(tip));
            }
        }

        public string GetToolInstruction(PaintTool tool)
        {
            switch (tool)
            {
                case PaintTool.Stencil:
                    return Pick("Веди по штриховке. Трафарет не даст выйти за край.",
                        "Paint the hatching. The stencil keeps you inside the lines.");

                case PaintTool.Sponge:
                    return Pick("Для краёв бери губку поменьше", "Use a small sponge along the edges");

                case PaintTool.Detail:
                    return Pick("На нуле круг остановится",
                        "Turn the dial to zero to stop the wheel.");

                case PaintTool.Fill:
                    return Pick("Коснись узора, чтобы залить цвет", "Tap a shape to fill it");

                case PaintTool.Stamp:
                    return Pick("Коснись посуды для отпечатка", "Tap the clay to stamp a flower");

                case PaintTool.Brush:
                    return Pick("Слева самая тонкая кисть", "Tap the leftmost dot for fine lines");

                default:
                    throw new ArgumentOutOfRangeException(nameof(tool));
            }
        }

        public string GetTipInstruction(BrushTip tip, bool isPainted)
        {
            switch (tip)
            {
                case BrushTip.Repeat:
                    return Pick("Мазок повторится по кругу", "Paint once to repeat it around the pot");

                case BrushTip.Ribbon:
                    return Pick("Две линии соседних цветов", "Draw with two colours side by side");

                case BrushTip.Scribe:
                    return Pick("Процарапай линию в глазури", "Scratch a line through the glaze");

                case BrushTip.Marble:

                    if (isPainted == false)
                    {
                        return Pick("Сначала нанеси глазурь кистью", "Add some glaze with the brush first");
                    }

                    return Pick("Потяни один цвет в другой", "Drag one colour into another");

                case BrushTip.Leaves:
                    return Pick("Форма листьев из сервиза", "Stamp the leaves from your tea set");

                case BrushTip.Fish:
                case BrushTip.Sun:
                    return Pick("Коснись посуды для отпечатка", "Tap the clay to leave a print");

                default:
                    throw new ArgumentOutOfRangeException(nameof(tip));
            }
        }

        private string GetToolName(PaintTool tool)
        {
            switch (tool)
            {
                case PaintTool.Stencil:
                    return Pick("Трафарет", "Stencil");

                case PaintTool.Brush:
                    return Pick("Кисть", "Brush");

                case PaintTool.Sponge:
                    return Pick("Губка", "Sponge");

                case PaintTool.Detail:
                    return Pick("Перо", "Liner");

                case PaintTool.Stamp:
                    return Pick("Штамп", "Stamp");

                case PaintTool.Fill:
                    return Pick("Заливка", "Fill");

                default:
                    throw new ArgumentOutOfRangeException(nameof(tool));
            }
        }
    }
}
