using AfterFiring.Application;
using AfterFiring.Domain;
using UnityEngine;
using UnityEngine.UI;
using static AfterFiring.Presentation.StudioLayout;

namespace AfterFiring.Presentation
{
    public partial class StudioView
    {
        private const int SizeCount = (int)BrushSize.Wide;

        private readonly GlazeRing[] _sizeRings = new GlazeRing[SizeCount];
        private readonly RawImage[] _sizeMarks = new RawImage[SizeCount];
        private RectTransform _sizes;
        private Text _sizeLabel;

        private void BuildSizes(RectTransform panel)
        {
            _sizes = CreateNode("Stroke widths", panel);
            Position(_sizes, 44f, 216f, 402f, 82f);
            _sizeLabel = AddText("Width", _sizes, "", 0f, 0f, 92f, 82f, 20, _paper);

            for (int i = 0; i < SizeCount; i++)
            {
                BrushSize size = BrushSize.Hairline + i;
                RectTransform button = CreateNode($"Size {size}", _sizes);
                Position(button, 82f + i * 80f, 0f, 80f, 82f);
                Image hit = Paint(button, Color.clear, true);
                RectTransform visual = CreateNode("Sample", button);
                Stretch(visual);

                float diameter = 8f + GlazeCanvas.GetStrokeScale(size) * 40f;
                RectTransform ring = CreateNode("Selected size", visual);
                ring.sizeDelta = Vector2.one * (diameter + 28f);
                GlazeRing selection = ring.gameObject.AddComponent<GlazeRing>();
                selection.raycastTarget = false;
                selection.color = _paper;
                _sizeRings[i] = selection;

                RectTransform mark = CreateNode("Dab", visual);
                mark.sizeDelta = Vector2.one * diameter;
                _sizeMarks[i] = AddGlaze(mark, new Rect(0f, 0f, 80f, 80f), _paper);

                StudioControl action = button.gameObject.AddComponent<StudioControl>();
                action.SetUp(hit, visual, StudioCommand.SelectBrushSize, (int)size);
                ConnectControl(action);
            }

            _sizes.gameObject.SetActive(false);
        }

        private void RenderSizes(StudioFrame frame)
        {
            bool isVisible = frame.Phase == StudioPhase.Painting && frame.StrokeSize != BrushSize.Fixed;

            if (_sizes.gameObject.activeSelf != isVisible)
            {
                _sizes.gameObject.SetActive(isVisible);
                FitInstructions(isVisible);
            }

            if (isVisible == false)
            {
                return;
            }

            _sizeLabel.text = _copy.Pick("Толщина", "Size");

            if (frame.Tool == PaintTool.Sponge)
            {
                _sizeLabel.text = _copy.Pick("Размер", "Size");
            }

            for (int i = 0; i < SizeCount; i++)
            {
                bool isSelected = frame.StrokeSize == BrushSize.Hairline + i;
                _sizeRings[i].SetState(false, isSelected, 0);
                Color ink = _paper;

                if (isSelected)
                {
                    ink = _clay;
                }

                _sizeMarks[i].color = ink;
            }
        }
    }
}
