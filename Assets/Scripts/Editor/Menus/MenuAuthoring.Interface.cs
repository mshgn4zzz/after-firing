using AfterFiring.Application;
using AfterFiring.Presentation;
using UnityEngine;
using UnityEngine.UI;
using static AfterFiring.Presentation.StudioLayout;

namespace AfterFiring.Editor
{
    public partial class MenuAuthoring
    {
        public void CreateHud()
        {
            RectTransform root = CreateCanvas("Workshop HUD", 20);
            RectTransform rim = CreateNode("Glazed lip", root);
            rim.anchorMin = Vector2.up;
            rim.anchorMax = Vector2.one;
            rim.pivot = new Vector2(0.5f, 1f);
            rim.sizeDelta = new Vector2(0f, 96f);
            RawImage lip = AddGlaze(rim, new Rect(0, 198, 512, 58), new Color32(36, 149, 151, 255));

            RectTransform safe = CreateNode("Safe area", root);
            Stretch(safe);
            RectTransform page = CreateNode("Portrait sheet", safe);
            page.sizeDelta = new Vector2(PageWidth, PageHeight);
            RectTransform tools = CreateNode("Glaze and kiln controls", page);
            Stretch(tools);
            CanvasGroup group = tools.gameObject.AddComponent<CanvasGroup>();
            RectTransform header = PlaceBand(tools, "Studio navigation", 34f, 92f);
            RectTransform shop = AddAction(header, "Open shop", StudioCommand.Shop, 374f, 0f, 220f, 92f);
            shop.parent.gameObject.AddComponent<CanvasGroup>();
            AddMark(shop, _marks.Bag, 170, 26, 40, _paper);
            AddCoin(shop, 107, 25, 42);
            Text balance = AddText(shop, "Balance", "0", _bold, 31, _paper, 0, 0, 99, 92);
            balance.alignment = TextAnchor.MiddleRight;
            balance.resizeTextMinSize = 12;
            RectTransform pause = AddAction(header, "Pause", StudioCommand.Pause, 604, 0, 100, 92);
            AddMark(pause, _marks.Pause, 28, 24, 44, _paper);
            StudioHeader navigation = header.gameObject.AddComponent<StudioHeader>();
            navigation.SetUp(lip, balance, shop.GetComponentInParent<StudioControl>(),
                pause.GetComponentInParent<StudioControl>());
            StudioView hud = root.gameObject.AddComponent<StudioView>();
            hud.SetLayout(_material, safe, page, group, navigation);
        }

        public void CreateSettings()
        {
            RectTransform root = CreateCanvas("Pause and settings", 40);
            RectTransform blocker = CreateNode("Block input", root);
            Stretch(blocker);
            Paint(blocker, new Color32(9, 25, 40, 190), true);
            RectTransform safe = CreateNode("Safe area", root);
            Stretch(safe);
            RectTransform page = CreateNode("Portrait settings", safe);
            page.sizeDelta = new Vector2(PageWidth, PageHeight);
            RectTransform panel = CreateNode("Settings", page);
            panel.sizeDelta = new Vector2(504f, 730f);
            panel.localScale = Vector3.one * 1.16f;
            GlazePlate(panel, _paper, 24f).raycastTarget = true;
            Text title = AddText(panel, "Title", "Пауза", _heading, 52, _ink, 36, 16, 260, 72);
            title.alignment = TextAnchor.MiddleLeft;
            title.resizeTextMinSize = 30;
            AddRule("Title divider", panel, 36, 96, 432, 1, _line);
            Text music = AddSetting(panel, "Music volume", "Музыка", 112);
            Text musicValue = AddVolume(panel, 112);
            StudioRange musicSlider = AddSlider(panel, "Music", StudioCommand.SetMusic, 148, 0.75f);
            Text effects = AddSetting(panel, "Effects volume", "Звуки", 238);
            Text effectsValue = AddVolume(panel, 238);
            StudioRange effectsSlider = AddSlider(panel, "Effects", StudioCommand.SetEffects, 274, 0.85f);
            Text language = AddSetting(panel, "Language label", "Язык", 372);
            RectTransform locale = AddAction(panel, "Language", StudioCommand.ToggleLanguage, 36, 350, 432, 80);
            Text switchTo = AddText(locale, "Label", "English", _bold, 25, _accent, 228, 0, 168, 80);
            switchTo.alignment = TextAnchor.MiddleRight;
            AddMark(locale, _marks.Next, 408, 28, 24, _accent);
            Text haptics = AddSetting(panel, "Haptics label", "Вибрация", 452);
            RectTransform toggle = AddAction(panel, "Haptics", StudioCommand.ToggleHaptics, 36, 430, 432, 80);
            Text state = AddText(toggle, "Label", "Вкл.", _bold, 25, _accent, 228, 0, 204, 80);
            state.alignment = TextAnchor.MiddleRight;
            AddRule("Action divider", panel, 36, 518, 432, 1, _line);
            RectTransform exit = AddAction(panel, "Leave", StudioCommand.Leave, 36, 522, 432, 80);
            Text leave = AddText(exit, "Label", "В главное меню", _bold, 25, _secondary, 8, 0, 416, 80);
            RectTransform close = AddAction(panel, "Resume", StudioCommand.Back, 64, 602, 376, 102);
            AddGlaze(close, new Rect(0, 82, 336, 114), _clay);
            Text resume = AddText(close, "Label", "Продолжить", _bold, 29, _ink, 8, 0, 360, 88);
            SettingsView settings = root.gameObject.AddComponent<SettingsView>();
            settings.SetLayout(safe, page);
            settings.SetVolumeControls(music, effects, musicValue, effectsValue, musicSlider, effectsSlider);
            settings.SetActions(panel, title, language, switchTo, haptics, state, leave, resume);
        }

        private Text AddSetting(RectTransform panel, string name, string text, float y)
        {
            Text label = AddText(panel, name, text, _body, 24, _ink, 36, y, 252, 36);
            label.alignment = TextAnchor.MiddleLeft;
            return label;
        }

        private Text AddVolume(RectTransform panel, float y)
        {
            Text number = AddText(panel, "Volume", "", _body, 24, _accent, 364, y, 104, 36);
            number.alignment = TextAnchor.MiddleRight;
            return number;
        }

        private StudioRange AddSlider(RectTransform panel, string name, StudioCommand command, float y, float level)
        {
            RectTransform node = CreateNode(name, panel);
            Position(node, 24, y, 456, 76);
            Paint(node, Color.clear, true);
            RectTransform track = AddRule("Rail", node, 15, 35, 426, 6, _line);
            RectTransform fill = AddRule("Fill", track, 0, 0, 0, 6, _accent);
            RectTransform thumb = CreateNode("Handle", track);
            thumb.anchorMin = new Vector2(0f, 0.5f);
            thumb.anchorMax = thumb.anchorMin;
            thumb.sizeDelta = new Vector2(46f, 46f);
            AddGlaze(thumb, new Rect(0, 0, 80, 80), _accent);
            StudioRange slider = node.gameObject.AddComponent<StudioRange>();
            slider.SetUp(track, fill, command, thumb);
            slider.SetValue(level);
            return slider;
        }
    }
}
