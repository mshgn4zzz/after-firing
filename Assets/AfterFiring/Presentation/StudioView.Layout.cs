using AfterFiring.Application;
using UnityEngine;
using UnityEngine.UI;

namespace AfterFiring.Presentation
{
    public partial class StudioView
    {
        private const float Margin = 37f;
        private const float PanelWidth = 245f;
        private const float Gutter = 17f;
        private const float ContentWidth = PanelWidth - Gutter * 2f;

        private static RectTransform CreateNode(string name, RectTransform parent)
        {
            GameObject node = new GameObject(name, typeof(RectTransform));
            RectTransform rect = node.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform node)
        {
            node.anchorMin = Vector2.zero;
            node.anchorMax = Vector2.one;
            node.offsetMin = Vector2.zero;
            node.offsetMax = Vector2.zero;
        }

        private static void Position(RectTransform node, float x, float y, float width, float height)
        {
            Vector2 start = new Vector2(0f, 1f);
            node.anchorMin = start;
            node.anchorMax = start;
            node.pivot = start;
            node.anchoredPosition = new Vector2(x, -y);
            node.sizeDelta = new Vector2(width, height);
        }

        private static void CenterGraphic(RectTransform node, float centerX, float centerY)
        {
            node.pivot = new Vector2(0.5f, 0.5f);
            node.anchoredPosition = new Vector2(centerX, -centerY);
        }

        private static Image Paint(RectTransform node, Color color, bool isTarget = false)
        {
            Image image = node.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = isTarget;
            image.canvasRenderer.cullTransparentMesh = isTarget == false;
            return image;
        }

        private static EnamelPlate GlazePlate(RectTransform node, Color light, Color shade, float radius)
        {
            EnamelPlate plate = node.gameObject.AddComponent<EnamelPlate>();
            plate.color = Color.white;
            plate.raycastTarget = false;
            plate.SetUp(light, shade, radius);
            return plate;
        }

        private static void AddInset(RectTransform parent, string name, float x, float y, float width, float height,
            Color light, Color shade, float radius)
        {
            RectTransform inset = CreateNode(name, parent);
            Position(inset, x, y, width, height);
            GlazePlate(inset, light, shade, radius);
        }

        private static RectTransform PlaceSide(RectTransform parent, string name, float top, float height,
            bool isRight)
        {
            RectTransform group = CreateNode(name, parent);
            Position(group, Margin, top, PanelWidth, height);
            if (isRight)
            {
                group.anchorMin = Vector2.one;
                group.anchorMax = Vector2.one;
                group.anchoredPosition = new Vector2(-Margin - PanelWidth, -top);
            }

            return group;
        }

        private void BuildSheet()
        {
            GameObject anchor = new GameObject("After Firing | Workshop HUD", typeof(RectTransform), typeof(Canvas));
            anchor.transform.SetParent(transform, false);

            Canvas canvas = anchor.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            CanvasScaler scaler = anchor.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(PageWidth, PageHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            anchor.AddComponent<GraphicRaycaster>();

            _safeArea = CreateNode("Device safe area", anchor.GetComponent<RectTransform>());
            Stretch(_safeArea);
            _sheet = CreateNode("Landscape sheet", _safeArea);
            _sheet.sizeDelta = new Vector2(PageWidth, PageHeight);
            RectTransform sheet = CreateNode("Glaze and kiln controls", _sheet);
            Stretch(sheet);
            _phaseGroup = sheet.gameObject.AddComponent<CanvasGroup>();

            BuildCover(sheet);
            BuildOrder(sheet);
            BuildPalette(sheet);
            BuildPainting(sheet);
            BuildFiring(sheet);
            BuildResult(sheet);
            _orderPanel.gameObject.SetActive(false);
            _palette.gameObject.SetActive(false);
            _painting.gameObject.SetActive(false);
            _firing.gameObject.SetActive(false);
            _result.gameObject.SetActive(false);
        }

        private void BuildCover(RectTransform parent)
        {
            const float CoverWidth = 312f;
            const float InnerWidth = 250f;
            const float Inset = 31f;
            _cover = CreateNode("Studio cover", parent);
            Position(_cover, Margin, 131f, CoverWidth, 410f);
            GlazePlate(_cover, new Color32(252, 243, 244, 252), new Color32(237, 218, 228, 252), 40f);

            AddText("Workshop caption", _cover, "Мастерская глазури", Inset + 2f, 30f, InnerWidth, 26f, 15, _secondary);
            _title = AddDisplay("Studio title", _cover, "После\nобжига",
                Inset - 3f, 59f, InnerWidth + 4f, 172f, 79);
            _title.alignment = TextAnchor.UpperLeft;
            _title.verticalOverflow = VerticalWrapMode.Overflow;
            _lead = AddText("Studio introduction", _cover,
                "Распишите глину на круге и посмотрите, как глазурь меняется в печи.",
                Inset + 2f, 234f, InnerWidth - 3f, 89f, 18);
            _lead.alignment = TextAnchor.UpperLeft;
            CreateAction("Begin order", _cover, "Первый заказ", StudioCommand.Begin,
                Inset, 325f, InnerWidth, 54f, true, out _beginText, out _);
        }

        private void BuildOrder(RectTransform parent)
        {
            _orderPanel = PlaceSide(parent, "Glazed order tile", 59f, 412f, false);
            GlazePlate(_orderPanel, new Color32(252, 242, 229, 250), new Color32(239, 211, 199, 250), 29f);
            _orderCounter = AddText("Order counter", _orderPanel, "", Gutter + 3f, 16f, ContentWidth, 25f, 15);
            _orderTitle = AddDisplay("Order title", _orderPanel, "", Gutter, 43f, ContentWidth + 3f, 96f, 43);
            _orderTitle.alignment = TextAnchor.UpperLeft;
            _orderTitle.verticalOverflow = VerticalWrapMode.Overflow;
            _brief = AddText("Order brief", _orderPanel, "", Gutter + 3f, 142f, ContentWidth - 3f, 81f, 16);
            _brief.alignment = TextAnchor.UpperLeft;

            AddInset(_orderPanel, "Matte sketch recess", Gutter, 231f, ContentWidth, 159f,
                new Color32(228, 199, 190, 255), new Color32(250, 225, 208, 255), 21f);
            RectTransform drawing = CreateNode("Band and rim sketch", _orderPanel);
            Position(drawing, 0f, 0f, 183f, 129f);
            CenterGraphic(drawing, PanelWidth * 0.5f - 3f, 310f);
            _sketch = drawing.gameObject.AddComponent<OrderSketch>();
            _sketch.color = Color.white;
            _sketch.raycastTarget = false;
        }

        private void BuildPalette(RectTransform parent)
        {
            _palette = PlaceSide(parent, "Glaze sample tray", 491f, 164f, false);
            GlazePlate(_palette, new Color32(239, 217, 234, 252), new Color32(213, 183, 220, 252), 31f);
            AddText("Glaze tray label", _palette, "Глазури", Gutter + 3f, 10f, ContentWidth, 24f, 15, _ink);
            for (int glaze = 0; glaze < _chips.Length; glaze++)
            {
                BuildSwatch(glaze);
            }

            _glazeHint = AddText(
                "Requested colors", _palette, "", Gutter + 3f, 131f, ContentWidth - 4f, 22f, 13, _ink);
        }

        private void BuildSwatch(int glaze)
        {
            const float SwatchSize = 66f;
            const float SwatchWidth = 71f;
            RectTransform node = CreateNode($"Glaze {glaze + 1}", _palette);
            Position(node, Gutter + glaze * SwatchWidth, 32f, SwatchWidth, 94f);
            Image hit = Paint(node, Color.clear, true);
            RectTransform visual = CreateNode("Ceramic sample", node);
            Stretch(visual);
            RectTransform socket = CreateNode("Selected sample socket", visual);
            Position(socket, 0f, 0f, 58f, 58f);
            CenterGraphic(socket, SwatchWidth * 0.5f, SwatchSize * 0.5f);
            EnamelPlate selection = GlazePlate(socket, new Color32(119, 88, 130, 255),
                new Color32(86, 62, 100, 255), 29f);
            RectTransform disc = CreateNode("Glazed chip", visual);
            Position(disc, 0f, 0f, SwatchSize, SwatchSize);
            CenterGraphic(disc, SwatchWidth * 0.5f, SwatchSize * 0.50f);
            GlazeChip chip = disc.gameObject.AddComponent<GlazeChip>();
            chip.color = Color.white;
            chip.raycastTarget = false;
            chip.SetUp(_transfers, selection, glaze);
            _chips[glaze] = chip;

            string name = GlazePalette.GetName(glaze);
            Text label = AddText("Glaze name", visual, name, 0f, 67f, SwatchWidth, 22f, 14, _ink);
            label.alignment = TextAnchor.MiddleCenter;
            StudioControl action = node.gameObject.AddComponent<StudioControl>();
            action.SetUp(hit, visual, StudioCommand.SelectGlaze, glaze);
            ConnectControl(action);
        }

        private void BuildPainting(RectTransform parent)
        {
            _painting = PlaceSide(parent, "Wheel and firing controls", 93f, 562f, true);
            RectTransform console = CreateNode("Kiln controller housing", _painting);
            Position(console, 0f, 0f, PanelWidth, 324f);
            GlazePlate(console, new Color32(94, 70, 99, 255), new Color32(58, 44, 66, 255), 38f);
            AddText("Wheel title", console, "Скорость круга", Gutter + 2f, 15f, ContentWidth - 4f, 28f, 17,
                _enamelText).alignment = TextAnchor.MiddleCenter;

            BuildRange(console);
            AddText("Apply glaze instructions", _painting,
                "Проведите по глине. Задержите палец для плотного слоя.",
                Gutter + 4f, 341f, ContentWidth - 8f, 63f, 16, _ink);

            _clear = CreateAction("Clear glaze", _painting, "Смыть глазурь", StudioCommand.Clear,
                Gutter, 438f, ContentWidth, 47f, false, out _, out _);
            _fire = CreateAction("Fire vessel", _painting, "Обжечь", StudioCommand.Fire,
                Gutter, 495f, ContentWidth, 61f, true, out _, out _fireFace);
        }

        private void BuildRange(RectTransform panel)
        {
            RectTransform node = CreateNode("Wheel speed", panel);
            Position(node, 14f, 44f, PanelWidth - 28f, 260f);
            Paint(node, Color.clear, true);

            KilnDial dial = CreateDial(node, 12f, 0f, ContentWidth - 17f, new Color32(244, 195, 120, 255));
            _speedValue = AddText("Wheel speed value", node, "", 70f, 73f, 77f, 45f, 23, _enamelText);
            _speedValue.alignment = TextAnchor.MiddleCenter;
            RectTransform track = AddRule("Speed rail", node, 12f, 214f, PanelWidth - 52f, 4f,
                new Color32(132, 105, 142, 255));
            RectTransform indicator = AddRule("Speed signal", track, 0f, 0f, 0f, 4f,
                new Color32(248, 203, 121, 255));
            Text start = AddText("Slow end", node, "0", 12f, 224f, 20f, 20f, 13, _enamelText);
            start.alignment = TextAnchor.MiddleLeft;
            Text limit = AddText("Fast end", node, "100", 160f, 224f, 45f, 20f, 13, _enamelText);
            limit.alignment = TextAnchor.MiddleRight;

            _speed = node.gameObject.AddComponent<StudioRange>();
            _speed.SetUp(track, indicator, dial);
            _speed.Requested += OnRequested;
        }

        private void BuildFiring(RectTransform parent)
        {
            _firing = PlaceSide(parent, "Kiln status", 120f, 352f, true);
            GlazePlate(_firing, new Color32(96, 62, 86, 255), new Color32(61, 43, 62, 255), 36f);
            Text caption = AddDisplay("Kiln title", _firing, "В печи", Gutter, 13f, ContentWidth, 63f, 51);
            caption.color = _enamelText;
            caption.alignment = TextAnchor.MiddleCenter;
            _heatDial = CreateDial(_firing, 29f, 77f, 186f, new Color32(253, 182, 102, 255));
            _heatValue = AddText("Kiln heat value", _firing, "", 85f, 143f, 74f, 46f, 23, _enamelText);
            _heatValue.alignment = TextAnchor.MiddleCenter;
            _heatLabel = AddText("Kiln stage", _firing, "", 12f, 282f, 221f, 39f, 17, _enamelText);
            _heatLabel.alignment = TextAnchor.MiddleCenter;
        }

        private static KilnDial CreateDial(RectTransform parent, float x, float y, float size, Color signal)
        {
            RectTransform rect = CreateNode("Knurled dial", parent);
            Position(rect, x, y, size, size);
            CenterGraphic(rect, x + size * 0.5f, y + size * 0.5f);
            KilnDial dial = rect.gameObject.AddComponent<KilnDial>();
            dial.color = Color.white;
            dial.raycastTarget = false;
            dial.SetSignal(signal);
            return dial;
        }

        private void BuildResult(RectTransform parent)
        {
            _result = PlaceSide(parent, "Firing result", 56f, 600f, true);
            RectTransform verdict = CreateNode("Glaze quality tile", _result);
            Position(verdict, 0f, 0f, PanelWidth, 423f);
            GlazePlate(verdict, new Color32(251, 240, 216, 255), new Color32(232, 198, 180, 255), 35f);

            AddDisplay("Firing result title", verdict, "После печи", Gutter + 5f, 14f, ContentWidth, 61f, 48);
            _resultNumber = AddDisplay("Result score", verdict, "", Gutter + 3f, 69f, 115f, 100f, 91);
            AddText("Score maximum", verdict, "из 100", Gutter + 125f, 121f, 61f, 29f, 16, _ink);
            BuildMetric(verdict, 0, "Полоса", 196f);
            BuildMetric(verdict, 1, "Матовый край", 249f);
            BuildMetric(verdict, 2, "Смешение", 302f);
            _resultNote = AddText("Firing result note", verdict, "", Gutter + 5f, 350f, ContentWidth - 5f, 53f, 15);
            _resultNote.alignment = TextAnchor.UpperLeft;

            CreateAction("Retry order", _result, "Повторить заказ", StudioCommand.Retry,
                Gutter, 450f, ContentWidth, 55f, false, out _, out _);
            CreateAction("Next order", _result, "Следующий заказ", StudioCommand.Next,
                Gutter, 524f, ContentWidth, 67f, true, out _nextText, out _);
        }

        private void BuildMetric(RectTransform parent, int index, string name, float y)
        {
            const float Inset = Gutter + 5f;
            AddText(name + " label", parent, name, Inset, y - 10f, 135f, 24f, 15, _ink);
            Text value = AddText(name + " value", parent, "", Inset + 133f, y - 10f, 64f, 24f, 15, _ink);
            value.alignment = TextAnchor.MiddleRight;
            AddRule(name + " well", parent, Inset, y + 22f, MeterWidth, 4f, _line);
            _meterNumbers[index] = value;
            _meterBars[index] = AddRule(name + " pigment", parent, Inset, y + 22f, 0f, 4f, _accent);
        }

        private static RectTransform AddRule(
            string name, RectTransform parent, float x, float y, float width, float height, Color color)
        {
            RectTransform line = CreateNode(name, parent);
            Position(line, x, y, width, height);
            Paint(line, color);
            return line;
        }

        private Text AddDisplay(string name, RectTransform parent, string copy,
            float x, float y, float width, float height, int size)
        {
            Text label = AddText(name, parent, copy, x, y, width, height, size, _ink);
            label.font = _displayFont;
            label.lineSpacing = 0.91f;
            return label;
        }

        private Text AddText(
            string name, RectTransform parent, string copy, float x, float y, float width, float height, int size)
        {
            return AddText(name, parent, copy, x, y, width, height, size, _secondary);
        }

        private Text AddText(string name, RectTransform parent, string copy,
            float x, float y, float width, float height, int size, Color ink)
        {
            RectTransform rect = CreateNode(name, parent);
            Position(rect, x, y, width, height);
            Text label = rect.gameObject.AddComponent<Text>();
            label.text = copy;
            label.font = _textFont;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleLeft;
            label.lineSpacing = 1.15f;
            label.color = ink;
            label.supportRichText = false;
            label.raycastTarget = false;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = Mathf.FloorToInt(size * 0.81f);
            label.resizeTextMaxSize = size;
            return label;
        }

        private StudioControl CreateAction(string name, RectTransform parent, string copy, StudioCommand command,
            float x, float y, float width, float height, bool isPrimary, out Text text, out EnamelPlate face)
        {
            RectTransform node = CreateNode(name, parent);
            Position(node, x, y, width, height);
            Image hit = Paint(node, Color.clear, true);
            RectTransform visual = CreateNode("Button surface", node);
            Stretch(visual);

            Color background = new Color32(248, 231, 236, 255);
            Color shadow = new Color32(218, 182, 207, 255);
            Color foreground = _ink;
            if (isPrimary)
            {
                background = new Color32(114, 75, 120, 255);
                shadow = new Color32(80, 52, 94, 255);
                foreground = _enamelText;
            }

            face = GlazePlate(visual, background, shadow, height * 0.5f);
            text = AddText("Button label", visual, copy, 8f, 0f, width - 16f, height, 17, foreground);
            text.alignment = TextAnchor.MiddleCenter;

            StudioControl action = node.gameObject.AddComponent<StudioControl>();
            action.SetUp(hit, visual, command);
            ConnectControl(action);
            return action;
        }
    }
}
