using AfterFiring.Application;
using UnityEngine;
using UnityEngine.UI;
using static AfterFiring.Presentation.StudioLayout;

namespace AfterFiring.Presentation
{
    public partial class StudioView
    {
        private void BuildSheet()
        {
            RectTransform sheet = (RectTransform)_phaseGroup.transform;
            BuildOrder(sheet);
            BuildHint(_orderPanel);
            BuildSizes(_orderPanel);
            BuildPalette(sheet);
            BuildPainting(sheet);
            BuildFiring(sheet);
            BuildResult(sheet);
            _phaseGroup.gameObject.SetActive(false);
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
    }
}
