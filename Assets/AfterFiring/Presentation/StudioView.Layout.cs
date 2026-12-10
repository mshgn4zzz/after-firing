using AfterFiring.Application;
using UnityEngine;

namespace AfterFiring.Presentation
{
    public partial class StudioView
    {
        private const float Margin = 34f;
        private const float PanelWidth = 240f;
        private const float PanelHeight = 636f;
        private const float PanelTop = 42f;
        private const float Gutter = 24f;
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

        private static UnityEngine.UI.Image Paint(RectTransform node, Color color, bool isTarget = false)
        {
            var image = node.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = isTarget;
            if (isTarget)
            {
                image.canvasRenderer.cullTransparentMesh = false;
            }
            return image;
        }

        private void BuildSheet()
        {
            GameObject anchor = new GameObject("After Firing | Workshop HUD", typeof(RectTransform), typeof(Canvas));
            anchor.transform.SetParent(transform, false);

            Canvas canvas = anchor.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = anchor.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(PageWidth, PageHeight);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;
            anchor.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            _safeArea = CreateNode("Device safe area", anchor.GetComponent<RectTransform>());
            Stretch(_safeArea);
            _sheet = CreateNode("Landscape sheet", _safeArea);
            _sheet.sizeDelta = new Vector2(PageWidth, PageHeight);
            RectTransform paper = CreateNode("Animated studio sheet", _sheet);
            Stretch(paper);
            _paperGroup = paper.gameObject.AddComponent<CanvasGroup>();

            BuildCover(paper);
            BuildOrder(paper);
            BuildPainting(paper);
            BuildFiring(paper);
            BuildResult(paper);
            _orderPanel.gameObject.SetActive(false);
            _painting.gameObject.SetActive(false);
            _firing.gameObject.SetActive(false);
            _result.gameObject.SetActive(false);
        }

        private void BuildCover(RectTransform parent)
        {
            _cover = CreateNode("Studio cover", parent);
            Position(_cover, Margin, 103f, PanelWidth + 18f, 488f);
            FillPanel(_cover);

            AddText("Workshop eyebrow", _cover, "Мастерская глазури", Gutter, 44f, ContentWidth + 18f, 27f, 14);
            _title = AddDisplay("Studio title", _cover, "После\nобжига",
                Gutter - 2f, 83f, ContentWidth + 20f, 155f, 69);
            _lead = AddText("Studio introduction", _cover,
                "Распишите глину на круге и посмотрите, как глазурь меняется в печи.",
                Gutter, 265f, ContentWidth + 18f, 103f, 19);
            _lead.alignment = TextAnchor.UpperLeft;
            CreateAction("Begin order", _cover, "Первый заказ", StudioCommand.Begin,
                Gutter, 389f, ContentWidth + 18f, 59f, true, out _beginText, out _);
        }

        private void BuildOrder(RectTransform parent)
        {
            _orderPanel = CreatePanel(parent, "Order and glaze", false);
            _orderCounter = AddText("Order counter", _orderPanel, "", Gutter, 36f, ContentWidth, 24f, 14);
            _orderTitle = AddDisplay("Order title", _orderPanel, "", Gutter - 2f, 69f, ContentWidth + 4f, 104f, 42);
            _orderTitle.alignment = TextAnchor.UpperLeft;
            _brief = AddText("Order brief", _orderPanel, "", Gutter, 172f, ContentWidth, 112f, 16);
            _brief.alignment = TextAnchor.UpperLeft;

            RectTransform drawing = CreateNode("Band and rim sketch", _orderPanel);
            const float SketchWidth = 174f;
            const float SketchHeight = 134f;
            const float SketchY = 320f;
            Position(drawing, 0f, 0f, SketchWidth, SketchHeight);
            CenterGraphic(drawing, PanelWidth * 0.5f, SketchY + SketchHeight * 0.5f);
            _sketch = drawing.gameObject.AddComponent<OrderSketch>();
            _sketch.color = Color.white;
            _sketch.canvasRenderer.cullTransparentMesh = false;
            _sketch.raycastTarget = false;
            AddText("Order sketch label", _orderPanel, "Эскиз глазури", Gutter, 283f, ContentWidth, 24f, 13);

            _palette = CreateNode("Glaze palette", _orderPanel);
            Position(_palette, 0f, 466f, PanelWidth, 160f);
            AddRule("Glazes separator", _palette, Gutter, 0f, ContentWidth, 1f, _line);
            AddText("Glazes label", _palette, "Глазури", Gutter, 13f, ContentWidth, 24f, 14);
            _glazeHint = AddText("Order pigments", _palette, "", Gutter, 137f, ContentWidth + 3f, 19f, 12);
            for (int glaze = 0; glaze < _chips.Length; glaze++)
            {
                BuildSwatch(glaze);
            }
        }

        private void BuildSwatch(int glaze)
        {
            const float SwatchSize = 58f;
            const float SwatchWidth = 64f;
            RectTransform node = CreateNode($"Glaze {glaze + 1}", _palette);
            Position(node, Gutter + glaze * SwatchWidth, 42f, SwatchWidth, 90f);
            var hit = Paint(node, Color.clear, true);
            RectTransform visual = CreateNode("Ceramic sample", node);
            Stretch(visual);
            RectTransform disc = CreateNode("Glazed chip", visual);
            Position(disc, 0f, 0f, SwatchSize, SwatchSize);
            CenterGraphic(disc, SwatchWidth * 0.5f, SwatchSize * 0.5f);
            GlazeChip chip = disc.gameObject.AddComponent<GlazeChip>();
            chip.color = Color.white;
            chip.canvasRenderer.cullTransparentMesh = false;
            chip.raycastTarget = false;
            chip.SetPigment(GlazePalette.GetColor(glaze));
            _chips[glaze] = chip;

            string name = GlazePalette.GetName(glaze);
            var nameLabel = AddText("Glaze name", visual, name, 0f, 61f, SwatchWidth, 24f, 13, _ink);
            nameLabel.alignment = TextAnchor.MiddleCenter;
            StudioControl action = node.gameObject.AddComponent<StudioControl>();
            action.SetUp(hit, visual, StudioCommand.SelectGlaze, glaze);
            ConnectControl(action);
        }

        private void BuildPainting(RectTransform parent)
        {
            _painting = CreatePanel(parent, "Wheel and firing controls", true);
            AddDisplay("Wheel title", _painting, "Круг", Gutter - 2f, 37f, ContentWidth + 3f, 53f, 45);
            AddText("Wheel speed label", _painting, "Скорость", Gutter, 101f, 109f, 27f, 15, _ink);
            _speedValue = AddText("Wheel speed value", _painting, "", Gutter + 116f, 101f, 75f, 27f, 15, _ink);
            _speedValue.alignment = TextAnchor.MiddleRight;
            BuildRange(_painting);

            AddRule("Wheel divider", _painting, Gutter, 204f, ContentWidth, 1f, _line);
            var guide = AddText("Apply glaze instructions", _painting,
                "Проведите по глине. Задержитесь, чтобы сделать слой толще.",
                Gutter, 228f, ContentWidth, 110f, 16);
            guide.alignment = TextAnchor.UpperLeft;

            _clear = CreateAction("Clear glaze", _painting, "Смыть глазурь", StudioCommand.Clear,
                Gutter, 501f, ContentWidth, 47f, false, out _, out _);
            _fire = CreateAction("Fire vessel", _painting, "Обжечь", StudioCommand.Fire,
                Gutter, 558f, ContentWidth, 53f, true, out _, out _fireFace);
        }

        private void BuildRange(RectTransform panel)
        {
            RectTransform node = CreateNode("Wheel speed", panel);
            Position(node, Gutter - 12f, 129f, ContentWidth + 24f, 52f);
            Paint(node, Color.clear, true);
            RectTransform rail = AddRule("Track", node, 12f, 24f, ContentWidth, 4f, _line);
            RectTransform fill = AddRule("Track fill", rail, 0f, 0f, 0f, 4f, _accent);

            const int Intervals = 4;
            for (int mark = 0; mark <= Intervals; mark++)
            {
                float x = 12f + ContentWidth * mark / Intervals;
                AddRule("Speed scale line", node, x, 34f, 1f, 6f, _line);
            }

            RectTransform thumb = CreateNode("Speed handle", rail);
            thumb.anchorMin = new Vector2(0f, 0.5f);
            thumb.anchorMax = new Vector2(0f, 0.5f);
            thumb.sizeDelta = new Vector2(31f, 31f);
            GlazeChip enamel = thumb.gameObject.AddComponent<GlazeChip>();
            enamel.color = Color.white;
            enamel.canvasRenderer.cullTransparentMesh = false;
            enamel.raycastTarget = false;
            enamel.SetPigment(_accent);
            enamel.SetSelected(true);

            _speed = node.gameObject.AddComponent<StudioRange>();
            _speed.SetUp(rail, fill, thumb);
            _speed.Requested += OnRequested;
        }

        private void BuildFiring(RectTransform parent)
        {
            _firing = CreatePanel(parent, "Kiln status", true);
            AddDisplay("Kiln title", _firing, "В печи", Gutter - 2f, 39f, ContentWidth + 3f, 69f, 48);
            _heatLabel = AddText("Kiln stage", _firing, "", Gutter, 121f, ContentWidth, 34f, 16, _ink);
            AddRule("Kiln heat rail", _firing, Gutter, 172f, MeterWidth, 4f, _line);
            _heat = AddRule("Kiln heat progress", _firing, Gutter, 172f, 0f, 4f, new Color32(167, 91, 61, 255));
        }

        private void BuildResult(RectTransform parent)
        {
            _result = CreatePanel(parent, "Firing result", true);
            AddDisplay("Firing result title", _result, "После печи", Gutter - 2f, 36f, ContentWidth + 5f, 73f, 43);
            _resultNumber = AddDisplay("Result score", _result, "", Gutter - 4f, 106f, 112f, 105f, 91);
            AddText("Score maximum", _result, "из 100", Gutter + 112f, 164f, 74f, 31f, 17);

            BuildMetric(0, "Полоса", 241f);
            BuildMetric(1, "Матовый край", 297f);
            BuildMetric(2, "Смешение", 353f);
            _resultNote = AddText("Firing result note", _result, "", Gutter, 411f, ContentWidth, 72f, 15);
            _resultNote.alignment = TextAnchor.UpperLeft;

            CreateAction("Retry order", _result, "Повторить заказ", StudioCommand.Retry,
                Gutter, 499f, ContentWidth, 47f, false, out _, out _);
            CreateAction("Next order", _result, "Следующий заказ", StudioCommand.Next,
                Gutter, 556f, ContentWidth, 55f, true, out _nextText, out _);
        }

        private void BuildMetric(int index, string name, float y)
        {
            AddText(name + " label", _result, name, Gutter, y - 15f, 136f, 24f, 15, _ink);
            var value = AddText(name + " value", _result, "", Gutter + 130f, y - 15f, 61f, 24f, 14, _ink);
            value.alignment = TextAnchor.MiddleRight;
            AddRule(name + " track", _result, Gutter, y + 15f, MeterWidth, 3f, _line);
            _meterNumbers[index] = value;
            _meterBars[index] = AddRule(name + " fill", _result, Gutter, y + 15f, 0f, 3f, _accent);
        }

        private RectTransform CreatePanel(RectTransform parent, string name, bool isRight)
        {
            RectTransform panel = CreateNode(name, parent);
            Position(panel, Margin, PanelTop, PanelWidth, PanelHeight);
            if (isRight)
            {
                panel.anchorMin = Vector2.one;
                panel.anchorMax = Vector2.one;
                panel.anchoredPosition = new Vector2(-Margin - PanelWidth, -PanelTop);
            }

            FillPanel(panel);
            return panel;
        }

        private void FillPanel(RectTransform panel)
        {
            Paint(panel, _paper);
            float width = panel.rect.width - Gutter * 2f;
            AddRule("Paper signature line", panel, Gutter, 21f, width, 1f, _line);
            AddRule("Paper signature accent", panel, Gutter, 20f, 21f, 3f, _accent);
        }

        private RectTransform AddRule(string name, RectTransform parent, float x, float y,
            float width, float height, Color color)
        {
            RectTransform line = CreateNode(name, parent);
            Position(line, x, y, width, height);
            Paint(line, color);
            return line;
        }

        private UnityEngine.UI.Text AddDisplay(string name, RectTransform parent, string copy,
            float x, float y, float width, float height, int size)
        {
            var label = AddText(name, parent, copy, x, y, width, height, size, _ink);
            label.font = _displayFont;
            label.lineSpacing = 0.88f;
            return label;
        }

        private UnityEngine.UI.Text AddText(string name, RectTransform parent, string copy,
            float x, float y, float width, float height, int size)
        {
            return AddText(name, parent, copy, x, y, width, height, size, _secondary);
        }

        private UnityEngine.UI.Text AddText(string name, RectTransform parent, string copy,
            float x, float y, float width, float height, int size, Color ink)
        {
            RectTransform rect = CreateNode(name, parent);
            Position(rect, x, y, width, height);
            var label = rect.gameObject.AddComponent<UnityEngine.UI.Text>();
            label.text = copy;
            label.font = _textFont;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleLeft;
            label.lineSpacing = 1.18f;
            label.color = ink;
            label.supportRichText = false;
            label.raycastTarget = false;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = Mathf.FloorToInt(size * 0.76f);
            label.resizeTextMaxSize = size;
            return label;
        }

        private StudioControl CreateAction(string name, RectTransform parent, string copy, StudioCommand command,
            float x, float y, float width, float height, bool isPrimary,
            out UnityEngine.UI.Text text, out UnityEngine.UI.Image face)
        {
            RectTransform node = CreateNode(name, parent);
            Position(node, x, y, width, height);
            var hit = Paint(node, Color.clear, true);
            RectTransform visual = CreateNode("Button surface", node);
            Stretch(visual);

            Color background = new Color32(224, 206, 220, 255);
            Color foreground = _ink;
            if (isPrimary)
            {
                background = _accent;
                foreground = _buttonText;
            }

            face = Paint(visual, background);
            text = AddText("Button label", visual, copy, 8f, 0f, width - 16f, height, 16, foreground);
            text.alignment = TextAnchor.MiddleCenter;

            StudioControl action = node.gameObject.AddComponent<StudioControl>();
            action.SetUp(hit, visual, command);
            ConnectControl(action);
            return action;
        }
    }
}
