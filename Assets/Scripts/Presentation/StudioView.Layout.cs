using AfterFiring.Application;
using UnityEngine;
using UnityEngine.UI;

namespace AfterFiring.Presentation
{
    public partial class StudioView
    {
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

        private static EnamelPlate GlazePlate(RectTransform node, Color color, float radius)
        {
            EnamelPlate plate = node.gameObject.AddComponent<EnamelPlate>();
            plate.color = color;
            plate.raycastTarget = false;
            plate.SetRadius(radius);
            return plate;
        }

        private static RectTransform PlaceBand(RectTransform parent, string name, float inset, float height,
            bool isBottom = false)
        {
            RectTransform group = CreateNode(name, parent);
            float edge = 1f;
            float offset = -inset;

            if (isBottom)
            {
                edge = 0f;
                offset = inset;
            }

            group.anchorMin = new Vector2(0.5f, edge);
            group.anchorMax = group.anchorMin;
            group.pivot = group.anchorMin;
            group.sizeDelta = new Vector2(PageWidth, height);
            group.anchoredPosition = new Vector2(0f, offset);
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
            _sheet = CreateNode("Portrait sheet", _safeArea);
            _sheet.sizeDelta = new Vector2(PageWidth, PageHeight);
            RectTransform sheet = CreateNode("Glaze and kiln controls", _sheet);
            Stretch(sheet);
            _phaseGroup = sheet.gameObject.AddComponent<CanvasGroup>();

            _rim = CreateNode("Glazed lip", anchor.GetComponent<RectTransform>());
            _rim.SetAsFirstSibling();
            _rim.anchorMin = Vector2.up;
            _rim.anchorMax = Vector2.one;
            _rim.pivot = new Vector2(0.5f, 1f);
            _rimSurface = AddGlaze(_rim, _coverLip, new Color32(36, 149, 151, 255));

            BuildHeader(sheet);
            BuildCover(sheet);
            BuildOrder(sheet);
            BuildHint(_orderPanel);
            BuildSizes(_orderPanel);
            BuildPalette(sheet);
            BuildPainting(sheet);
            BuildFiring(sheet);
            BuildResult(sheet);
            BuildPanels(anchor.GetComponent<RectTransform>());
            _orderPanel.gameObject.SetActive(false);
            _palette.gameObject.SetActive(false);
            _painting.gameObject.SetActive(false);
            _firing.gameObject.SetActive(false);
            _result.gameObject.SetActive(false);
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
            label.resizeTextMinSize = Mathf.FloorToInt(size * 0.58f);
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

        private StudioButton AddAction(RectTransform parent, string name, StudioCommand command,
            float x, float y, float width, float height, bool isPrimary = false, float value = 0f)
        {
            RectTransform node = CreateNode(name, parent);
            Position(node, x, y, width, height);
            Image hit = Paint(node, Color.clear, true);
            RectTransform visual = CreateNode("Button surface", node);
            Stretch(visual);
            Color face = Color.clear;
            Color ink = _paper;
            int fontSize = 25;

            Graphic surface;
            float labelHeight = height;

            if (isPrimary)
            {
                face = _clay;
                ink = _ink;
                fontSize = Mathf.Clamp(Mathf.RoundToInt(height * 0.28f), 21, 33);
                surface = AddGlaze(visual, new Rect(0f, 82f, 336f, 114f), face);
                labelHeight *= 0.86f;
            }
            else
            {
                surface = GlazePlate(visual, face, 16f);
            }

            Text label = AddText("Button label", visual, "", 8f, 0f, width - 16f, labelHeight, fontSize, ink);
            label.alignment = TextAnchor.MiddleCenter;
            label.font = _buttonFont;
            StudioControl action = node.gameObject.AddComponent<StudioControl>();
            action.SetUp(hit, visual, command, value);
            ConnectControl(action);
            return new StudioButton(action, surface, label);
        }

        private RectTransform AddCoin(RectTransform parent, float x, float y, float size)
        {
            RectTransform coin = CreateNode("Glaze coin", parent);
            Position(coin, x, y, size, size);
            RawImage image = coin.gameObject.AddComponent<RawImage>();
            image.texture = _coin;
            image.raycastTarget = false;
            return coin;
        }

        private RawImage AddGlaze(RectTransform node, Rect source, Color tint)
        {
            RawImage image = node.gameObject.AddComponent<RawImage>();
            image.texture = _transfers;
            image.material = _swatchMaterial;
            image.uvRect = GlazeChip.GetRegion(source);
            image.color = tint;
            image.raycastTarget = false;
            return image;
        }

        private RawImage AddPrint(RectTransform parent, string name, Rect region,
            float x, float y, float width, float height)
        {
            RectTransform target = CreateNode(name, parent);
            Position(target, x, y, width, height);
            return _atlas.Print(target, region);
        }

        private void AddPaper(RectTransform rect)
        {
            GlazePlate(rect, _paper, 24f).raycastTarget = true;
        }

        private void AddButtonMark(StudioButton button, Rect mark, float left, float size, Color ink)
        {
            RectTransform parent = (RectTransform)button.Label.transform.parent;
            float y = (parent.rect.height - size) * 0.5f;
            AddPrint(parent, "Mark", mark, left, y, size, size).color = ink;
        }

        private StudioRange AddSlider(RectTransform parent, string name, StudioCommand command,
            float x, float y, float width)
        {
            RectTransform node = CreateNode(name, parent);
            Position(node, x, y, width, 76f);
            Paint(node, Color.clear, true);
            RectTransform track = AddRule("Rail", node, 15f, 35f, width - 30f, 6f, _line);
            RectTransform fill = AddRule("Fill", track, 0f, 0f, 0f, 6f, _accent);
            RectTransform thumb = CreateNode("Handle", track);
            thumb.anchorMin = new Vector2(0f, 0.5f);
            thumb.anchorMax = thumb.anchorMin;
            thumb.sizeDelta = new Vector2(46f, 46f);
            AddGlaze(thumb, new Rect(0f, 0f, 80f, 80f), _accent);
            StudioRange slider = node.gameObject.AddComponent<StudioRange>();
            slider.SetUp(track, fill, command, thumb);
            slider.Requested += OnRequested;
            _sliders.Add(slider);
            return slider;
        }
    }
}
