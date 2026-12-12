using AfterFiring.Application;
using AfterFiring.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace AfterFiring.Presentation
{
    public partial class StudioView
    {
        private const int ToolCount = (int)PaintTool.Stamp + 1;

        private readonly GlazeChip[] _chips = new GlazeChip[GlazeCanvas.ChannelCount];
        private readonly Text[] _chipNames = new Text[GlazeCanvas.ChannelCount];
        private readonly GlazeRing[] _rings = new GlazeRing[GlazeCanvas.ChannelCount];
        private readonly RectTransform[] _checks = new RectTransform[GlazeCanvas.ChannelCount];
        private readonly StudioButton[] _tools = new StudioButton[ToolCount];
        private readonly RawImage[] _toolMarks = new RawImage[ToolCount];
        private readonly RawImage[] _toolLines = new RawImage[ToolCount];
        private readonly Text[] _metricNames = new Text[3];
        private readonly Text[] _meterNumbers = new Text[3];

        private RectTransform _header;
        private StudioButton _shopButton;
        private StudioButton _begin;
        private StudioButton _free;
        private StudioButton _guide;
        private StudioButton _nextForm;
        private StudioButton _swap;
        private StudioButton _clear;
        private StudioButton _undo;
        private StudioButton _fire;
        private StudioButton _retry;
        private StudioButton _next;
        private KilnDial _speed;
        private WheelDialInput _speedInput;
        private Text _balance;
        private OrderSketch _sketch;
        private KilnDial _heatDial;
        private Text _title;
        private Text _fillCount;
        private RectTransform _rewardCoin;
        private Text _orderCounter;
        private Text _orderTitle;
        private Text _brief;
        private Text _speedTitle;
        private Text _speedValue;
        private Text _heatTitle;
        private Text _heatLabel;
        private Text _heatValue;
        private Text _resultTitle;
        private Text _resultNumber;
        private Text _reward;
        private Text _resultNote;
        private RectTransform _metrics;

        private void BuildHeader(RectTransform parent)
        {
            _header = PlaceBand(parent, "Studio navigation", 0f, 92f);
            _shopButton = AddAction(_header, "Open shop", StudioCommand.Shop, 374f, 0f, 220f, 92f);
            RectTransform shop = (RectTransform)_shopButton.Label.transform.parent;
            AddButtonMark(_shopButton, _atlas.Bag, 170f, 40f, _paper);
            AddCoin(shop, 107f, 25f, 42f);
            _balance = AddText("Balance", shop, "", 0f, 0f, 99f, 92f, 31, _paper);
            _balance.alignment = TextAnchor.MiddleRight;
            _balance.resizeTextMinSize = 12;
            _balance.font = _buttonFont;
            StudioButton pause = AddAction(_header, "Pause", StudioCommand.Pause, 604f, 0f, 100f, 92f);
            AddButtonMark(pause, _atlas.Pause, 28f, 44f, _paper);
        }

        private void BuildCover(RectTransform parent)
        {
            _cover = CreateNode("Studio cover", parent);
            Stretch(_cover);
            RectTransform heading = PlaceBand(_cover, "Workshop name", 100f, 220f);
            _title = AddDisplay("Studio title", heading, "", 18f, 22f, 684f, 178f, 94);
            _title.color = _paper;
            _title.alignment = TextAnchor.MiddleCenter;
            RectTransform swash = CreateNode("Glaze stroke", heading);
            Position(swash, 192f, 173f, 336f, 44f);
            AddGlaze(swash, new Rect(344f, 94f, 160f, 32f), _clay);
            RectTransform start = PlaceBand(_cover, "Start painting", 44f, 230f, true);
            _begin = AddAction(start, "Begin order", StudioCommand.Begin, 132f, 0f, 456f, 132f, true);
            _free = AddAction(start, "Free paint", StudioCommand.FreePaint, 120f, 138f, 480f, 92f);

            RectTransform vessel = CreateNode("Begin table", _cover);
            vessel.sizeDelta = new Vector2(322f, 390f);
            vessel.anchoredPosition = new Vector2(0f, 52f);
            Image hit = Paint(vessel, Color.clear, true);
            StudioControl action = vessel.gameObject.AddComponent<StudioControl>();
            action.SetUp(hit, vessel, StudioCommand.BeginTable, 0f);
            ConnectControl(action);
        }

        private void BuildOrder(RectTransform parent)
        {
            _orderPanel = PlaceBand(parent, "Order and sketch", 0f, 276f);
            _orderCounter = AddText("Order", _orderPanel, "", 44f, 8f, 320f, 92f, 23, _paper);
            _orderCounter.resizeTextMinSize = 16;
            _orderTitle = AddDisplay("Pattern title", _orderPanel, "", 40f, 66f, 392f, 111f, 60);
            _orderTitle.color = _paper;
            _brief = AddText("Paint progress", _orderPanel, "", 44f, 186f, 386f, 76f, 25, _paper);
            _brief.alignment = TextAnchor.UpperLeft;
            _brief.lineSpacing = 1.08f;
            RectTransform drawing = CreateNode("Pattern sketch", _orderPanel);
            Position(drawing, 0f, 0f, 192f, 128f);
            CenterGraphic(drawing, 566f, 151f);
            drawing.localScale = Vector3.one * 0.88f;
            _sketch = drawing.gameObject.AddComponent<OrderSketch>();
            _sketch.raycastTarget = false;
            _guide = AddAction(_orderPanel, "Toggle guide", StudioCommand.ToggleGuide, 446f, 92f, 240f, 184f);
            RectTransform visual = (RectTransform)_guide.Label.transform.parent;
            AddPrint(visual, "Guide", _atlas.Eye, 24f, 132f, 32f, 32f).color = _paper;
            Position(_guide.Label.rectTransform, 68f, 122f, 168f, 52f);
            _guide.Label.alignment = TextAnchor.MiddleLeft;
            _guide.Label.resizeTextMaxSize = 20;
            _nextForm = AddAction(_orderPanel, "Change form", StudioCommand.Next, 446f, 92f, 240f, 184f);
            Position(_nextForm.Label.rectTransform, 0f, 122f, 240f, 52f);
            _swap = AddAction(_orderPanel, "Swap palette", StudioCommand.SwapPalette, 446f, 92f, 240f, 184f);
            Position(_swap.Label.rectTransform, 0f, 122f, 240f, 52f);
        }

        private void BuildPalette(RectTransform parent)
        {
            _palette = PlaceBand(parent, "Glaze drops", 152f, 148f, true);

            for (int i = 0; i < _chips.Length; i++)
            {
                BuildSwatch(i);
            }
        }

        private void BuildSwatch(int channel)
        {
            const float Pitch = 110f;
            RectTransform node = CreateNode($"Glaze {channel + 1}", _palette);
            Position(node, 30f + channel * Pitch, 0f, Pitch, 148f);
            Image hit = Paint(node, Color.clear, true);
            RectTransform visual = CreateNode("Sample", node);
            Stretch(visual);
            RectTransform sample = CreateNode("Pigment", visual);
            Stretch(sample);
            RectTransform ring = CreateNode("Order coverage", sample);
            Position(ring, 0f, 0f, 104f, 104f);
            CenterGraphic(ring, 55f, 62f);
            _rings[channel] = ring.gameObject.AddComponent<GlazeRing>();
            _rings[channel].color = _paper;
            _rings[channel].raycastTarget = false;
            RectTransform disc = CreateNode("Glaze", sample);
            Position(disc, 5f, 12f, 100f, 100f);
            GlazeChip chip = disc.gameObject.AddComponent<GlazeChip>();
            chip.material = _swatchMaterial;
            chip.raycastTarget = false;
            chip.SetUp(_transfers, sample, channel);
            _chips[channel] = chip;

            RectTransform check = CreateNode("Complete", sample);
            Position(check, 77f, 83f, 28f, 28f);
            GlazePlate(check, _paper, 14f);
            AddPrint(check, "Tick", _atlas.Check, 2f, 2f, 24f, 24f).color = _ink;
            _checks[channel] = check;
            Text label = AddText("Pigment name", visual, "", 0f, 110f, Pitch, 36f, 21, _paper);
            label.alignment = TextAnchor.MiddleCenter;
            _chipNames[channel] = label;
            StudioControl action = node.gameObject.AddComponent<StudioControl>();
            action.SetUp(hit, visual, StudioCommand.SelectGlaze, channel);
            ConnectControl(action);
        }

        private void BuildPainting(RectTransform parent)
        {
            _painting = PlaceBand(parent, "Tools", 0f, 446f, true);
            BuildTool(PaintTool.Stencil, 0, _atlas.Stencil);
            BuildTool(PaintTool.Brush, 1, _atlas.Brush);
            BuildTool(PaintTool.Sponge, 3, _atlas.Sponge);
            BuildTool(PaintTool.Fill, 2, _atlas.Fill);
            BuildTool(PaintTool.Stamp, 2, _atlas.Flower);
            BuildTool(PaintTool.Detail, 0, _atlas.Liner);

            RectTransform fill = (RectTransform)_tools[(int)PaintTool.Fill].Label.transform.parent;
            _fillCount = AddText("Fills left", fill, "", 82f, 0f, 32f, 38f, 23, _clay);
            _fillCount.font = _buttonFont;

            _speed = CreateDial(_painting, 506f, -18f, 164f, _clay);
            _speed.name = "Wheel speed";
            _speed.raycastTarget = true;
            _speedInput = _speed.gameObject.AddComponent<WheelDialInput>();
            _speedInput.Requested += OnRequested;
            _speedValue = AddText("Speed", _painting, "", 552f, 44f, 72f, 40f, 21, _paper);
            _speedValue.alignment = TextAnchor.MiddleCenter;
            _speedTitle = AddText("Wheel title", _painting, "", 480f, 123f, 216f, 32f, 19, _paper);
            _speedTitle.alignment = TextAnchor.MiddleCenter;

            _undo = BuildCorrection(_painting, "Undo", StudioCommand.Undo, 30f, 294f, _atlas.Undo);
            _clear = BuildCorrection(_painting, "Clear glaze", StudioCommand.Clear, 166f, 294f, _atlas.Wash);
            _fire = AddAction(_painting, "Fire vessel", StudioCommand.Fire, 338f, 300f, 352f, 118f, true);
            RectTransform visual = (RectTransform)_fire.Label.transform.parent;
            AddPrint(visual, "Flame", _atlas.Flame, 74f, 30f, 42f, 42f).color = _ink;
            Position(_fire.Label.rectTransform, 116f, 0f, 168f, 102f);
        }

        private void BuildTool(PaintTool tool, int column, Rect artwork)
        {
            int index = (int)tool;
            StudioButton action = AddAction(_painting, $"Tool {index}", StudioCommand.SelectTool,
                17f + column * 117f, 2f, 117f, 136f, false, index);
            _tools[index] = action;
            Position(action.Label.rectTransform, 0f, 68f, 117f, 38f);
            action.Label.resizeTextMaxSize = 21;
            action.Label.resizeTextMinSize = 16;
            RectTransform holder = (RectTransform)action.Label.transform.parent;
            _toolMarks[index] = AddPrint(holder, "Tool", artwork, 32f, 10f, 54f, 54f);
            RectTransform line = CreateNode("Wet brush mark", holder);
            Position(line, 13f, 104f, 92f, 21f);
            _toolLines[index] = AddGlaze(line, new Rect(344f, 94f, 160f, 32f), _clay);
        }

        private StudioButton BuildCorrection(RectTransform parent, string name, StudioCommand command,
            float x, float y, Rect mark)
        {
            StudioButton button = AddAction(parent, name, command, x, y, 136f, 124f);
            RectTransform holder = (RectTransform)button.Label.transform.parent;
            AddPrint(holder, "Correction", mark, 46f, 16f, 44f, 44f).color = _paper;
            Position(button.Label.rectTransform, 0f, 66f, 136f, 36f);
            button.Label.resizeTextMaxSize = 21;
            return button;
        }

        private void BuildFiring(RectTransform parent)
        {
            _firing = PlaceBand(parent, "Kiln status", 40f, 332f, true);
            _heatTitle = AddDisplay("Kiln", _firing, "", 40f, 0f, 640f, 72f, 56);
            _heatTitle.color = _paper;
            _heatTitle.alignment = TextAnchor.MiddleCenter;
            _heatDial = CreateDial(_firing, 258f, 76f, 204f, _clay);
            _heatValue = AddText("Kiln heat", _firing, "", 312f, 154f, 96f, 48f, 26, _paper);
            _heatValue.alignment = TextAnchor.MiddleCenter;
            _heatLabel = AddText("Kiln stage", _firing, "", 40f, 274f, 640f, 48f, 26, _paper);
            _heatLabel.alignment = TextAnchor.MiddleCenter;
        }

        private void BuildResult(RectTransform parent)
        {
            _result = PlaceBand(parent, "Firing result", 24f, 368f, true);
            _resultTitle = AddDisplay("Result", _result, "", 48f, 0f, 304f, 86f, 50);
            _resultTitle.color = _paper;
            _resultNumber = AddDisplay("Score", _result, "", 342f, 0f, 166f, 86f, 58);
            _resultNumber.font = _buttonFont;
            _resultNumber.color = _paper;
            _resultNumber.alignment = TextAnchor.MiddleCenter;
            _reward = AddText("Reward", _result, "", 516f, 0f, 156f, 86f, 31, _clay);
            _reward.alignment = TextAnchor.MiddleRight;
            _reward.font = _buttonFont;
            _rewardCoin = AddCoin(_result, 630f, 20f, 46f);
            _metrics = CreateNode("Metrics", _result);
            Position(_metrics, 45f, 94f, 630f, 84f);

            for (int i = 0; i < _metricNames.Length; i++)
            {
                float x = 210f * i;
                _metricNames[i] = AddText("Metric", _metrics, "", x, 38f, 210f, 38f, 21, _paper);
                _metricNames[i].alignment = TextAnchor.MiddleCenter;
                _meterNumbers[i] = AddText("Percentage", _metrics, "", x, 0f, 210f, 42f, 28, _paper);
                _meterNumbers[i].alignment = TextAnchor.MiddleCenter;
            }

            _resultNote = AddText("Advice", _result, "", 30f, 180f, 660f, 60f, 23, _paper);
            _resultNote.alignment = TextAnchor.MiddleCenter;
            _retry = AddAction(_result, "Retry order", StudioCommand.Retry, 32f, 238f, 244f, 108f);
            _next = AddAction(_result, "Next order", StudioCommand.Next, 282f, 238f, 406f, 122f, true);
        }
    }
}
