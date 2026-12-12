using System;
using AfterFiring.Application;
using AfterFiring.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static AfterFiring.Presentation.StudioLayout;

namespace AfterFiring.Editor
{
    public partial class MenuAuthoring
    {
        private const string MaterialPath = "Assets/Resources/Materials/Menu Glaze.mat";
        private readonly Color _ink = new Color32(24, 48, 65, 255);
        private readonly Color _paper = new Color32(255, 249, 235, 255);
        private readonly Color _clay = new Color32(255, 171, 120, 255);
        private readonly Color _accent = new Color32(31, 90, 101, 255);
        private readonly Color _secondary = new Color32(66, 79, 81, 255);
        private readonly Color _line = new Color32(50, 89, 99, 80);
        private readonly StudioMarks _marks = new StudioMarks();
        private readonly StudioCopy _copy = new StudioCopy { IsRussian = true };
        private readonly Font _heading = Load<Font>("Fonts/Pacifico-Regular");
        private readonly Font _body = Load<Font>("Fonts/ShantellSans-DemiBoldBrush");
        private readonly Font _bold = Load<Font>("Fonts/ShantellSans-ExtraBoldBrush");
        private readonly Texture2D _glaze = Load<Texture2D>("Textures/UI/Glaze");
        private readonly Texture2D _coin = Load<Texture2D>("Textures/UI/Coin");
        private readonly Material _material;

        public MenuAuthoring()
        {
            _material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);

            if (_material == null)
            {
                _material = new Material(Load<Shader>("Shaders/Sample"));
                _material.SetTexture("_Microstructure", Load<Texture2D>("Textures/ClayGrain"));
                AssetDatabase.CreateAsset(_material, MaterialPath);
            }
        }

        public void CreateMainMenu()
        {
            RectTransform root = CreateCanvas("Main menu", 21);
            RectTransform safe = CreateNode("Safe area", root);
            Stretch(safe);
            RectTransform page = CreateNode("Portrait menu", safe);
            page.sizeDelta = new Vector2(PageWidth, PageHeight);
            RectTransform heading = PlaceBand(page, "Workshop name", 100f, 220f);
            Text title = AddText(heading, "Studio title", "После обжига", _heading, 94, _paper, 18, 22, 684, 178);
            title.lineSpacing = 0.91f;
            title.resizeTextMinSize = 54;
            RectTransform stroke = CreateNode("Glaze stroke", heading);
            Position(stroke, 192, 173, 336, 44);
            AddGlaze(stroke, new Rect(344, 94, 160, 32), _clay);

            RectTransform top = PlaceBand(page, "Collection", 34, 92);
            RectTransform album = AddAction(top, "Open album", StudioCommand.Album, 28, 0, 204, 92);
            AddMark(album, _marks.Flower, 12, 26, 40, _paper);
            Text albumText = AddText(album, "Label", "Альбом", _bold, 25, _paper, 62, 0, 136, 92);
            albumText.alignment = TextAnchor.MiddleLeft;

            RectTransform vessel = AddAction(page, "Cover vessel", StudioCommand.BeginTable, 0, 0, 322, 390);
            RectTransform touch = (RectTransform)vessel.parent;
            touch.anchorMin = new Vector2(0.5f, 0.5f);
            touch.anchorMax = touch.anchorMin;
            touch.pivot = touch.anchorMin;
            touch.anchoredPosition = new Vector2(0f, 52f);

            RectTransform start = PlaceBand(page, "Start painting", 44, 230, true);
            RectTransform begin = AddAction(start, "Begin order", StudioCommand.Begin, 132, 0, 456, 132);
            AddGlaze(begin, new Rect(0, 82, 336, 114), _clay);
            Text play = AddText(begin, "Label", "Играть", _bold, 33, _ink, 8, 0, 440, 114);

            RectTransform sets = AddAction(start, "Begin table", StudioCommand.BeginTable, 42, 138, 265, 92);
            Text setsText = AddText(sets, "Label", "Сервизы", _bold, 26, _paper, 0, 0, 265, 92);
            AddRule("Divider", start, 306, 167, 2, 34, new Color32(255, 249, 235, 132));
            RectTransform free = AddAction(start, "Free paint", StudioCommand.FreePaint, 309, 138, 370, 92);
            Text freeText = AddText(free, "Label", "Свободная роспись", _bold, 25, _paper, 0, 0, 370, 92);
            MainMenuView menu = root.gameObject.AddComponent<MainMenuView>();
            menu.SetUp(title, play, setsText, freeText, albumText);
            menu.SetLayout(safe, page);
        }

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            T asset = Resources.Load<T>(path);

            if (asset == null)
            {
                throw new InvalidOperationException($"Missing menu resource {path}.");
            }

            return asset;
        }

        private static RectTransform AddAction(RectTransform parent, string name, StudioCommand command,
            float x, float y, float width, float height, float value = 0f)
        {
            RectTransform node = CreateNode(name, parent);
            Position(node, x, y, width, height);
            Image hit = Paint(node, Color.clear, true);
            RectTransform visual = CreateNode("Button surface", node);
            Stretch(visual);
            StudioControl action = node.gameObject.AddComponent<StudioControl>();
            action.SetUp(hit, visual, command, value);
            return visual;
        }

        private static Text AddText(RectTransform parent, string name, string text, Font font, int size,
            Color color, float x, float y, float width, float height)
        {
            RectTransform rect = CreateNode(name, parent);
            Position(rect, x, y, width, height);
            Text label = rect.gameObject.AddComponent<Text>();
            label.text = text;
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAnchor.MiddleCenter;
            label.supportRichText = false;
            label.raycastTarget = false;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = Mathf.FloorToInt(size * 0.81f);
            label.resizeTextMaxSize = size;
            return label;
        }

        private RawImage AddGlaze(RectTransform node, Rect source, Color tint)
        {
            RawImage image = node.gameObject.AddComponent<RawImage>();
            image.texture = _glaze;
            image.material = _material;
            image.uvRect = GlazeChip.GetRegion(source);
            image.color = tint;
            image.raycastTarget = false;
            return image;
        }

        private RawImage AddMark(RectTransform parent, Rect mark, float x, float y, float size, Color tint)
        {
            RectTransform rect = CreateNode("Mark", parent);
            Position(rect, x, y, size, size);
            RawImage image = _marks.Print(rect, mark);
            image.color = tint;
            return image;
        }
    }
}
