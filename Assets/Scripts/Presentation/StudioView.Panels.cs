using AfterFiring.Application;
using UnityEngine;
using UnityEngine.UI;

namespace AfterFiring.Presentation
{
    public partial class StudioView
    {
        private readonly Text[] _upgradeTitles = new Text[UpgradeShop.UpgradeCount];
        private readonly Text[] _upgradeLevels = new Text[UpgradeShop.UpgradeCount];
        private readonly Text[] _upgradeNotes = new Text[UpgradeShop.UpgradeCount];
        private readonly StudioButton[] _purchases = new StudioButton[UpgradeShop.UpgradeCount];
        private readonly RectTransform[] _priceCoins = new RectTransform[UpgradeShop.UpgradeCount];

        private RectTransform _shade;
        private RectTransform _pause;
        private RectTransform _shop;
        private Text _pauseTitle;
        private Text _musicTitle;
        private Text _effectsTitle;
        private Text _musicPercent;
        private Text _effectsPercent;
        private Text _languageTitle;
        private Text _hapticsTitle;
        private Text _shopTitle;
        private Text _wallet;
        private StudioRange _music;
        private StudioRange _effects;
        private StudioButton _resume;
        private StudioButton _language;
        private StudioButton _haptics;
        private StudioButton _leave;
        private StudioButton _closeShop;
        private StudioButton _sets;

        private void BuildPanels(RectTransform canvas)
        {
            _shade = CreateNode("Block input", canvas);
            Stretch(_shade);
            Paint(_shade, new Color32(9, 25, 40, 190), true);
            _shade.gameObject.SetActive(false);
            BuildSettings();
            BuildShop();
        }

        private void BuildSettings()
        {
            _pause = CreateNode("Settings", _shade);
            _pause.sizeDelta = new Vector2(504f, 650f);
            AddPaper(_pause);
            _pauseTitle = AddDisplay("Title", _pause, "", 36f, 16f, 260f, 72f, 52);
            AddRule("Title divider", _pause, 36f, 96f, 432f, 1f, _line);
            _musicTitle = AddSetting("Music volume", 112f);
            _musicPercent = AddPercent(112f);
            _music = AddSlider(_pause, "Music", StudioCommand.SetMusic, 24f, 148f, 456f);
            _effectsTitle = AddSetting("Effects volume", 238f);
            _effectsPercent = AddPercent(238f);
            _effects = AddSlider(_pause, "Effects", StudioCommand.SetEffects, 24f, 274f, 456f);
            _languageTitle = AddSetting("Language label", 372f);
            _language = AddAction(_pause, "Language", StudioCommand.ToggleLanguage, 36f, 350f, 432f, 80f);
            Position(_language.Label.rectTransform, 228f, 0f, 168f, 80f);
            _language.Label.alignment = TextAnchor.MiddleRight;
            _language.SetColors(Color.clear, _accent);
            AddButtonMark(_language, _atlas.Next, 408f, 24f, _accent);
            _hapticsTitle = AddSetting("Haptics label", 452f);
            _haptics = AddAction(_pause, "Haptics", StudioCommand.ToggleHaptics, 36f, 430f, 432f, 80f);
            Position(_haptics.Label.rectTransform, 228f, 0f, 204f, 80f);
            _haptics.Label.alignment = TextAnchor.MiddleRight;
            AddRule("Action divider", _pause, 36f, 518f, 432f, 1f, _line);
            _leave = AddAction(_pause, "Leave", StudioCommand.Leave, 36f, 522f, 432f, 80f);
            _leave.SetColors(Color.clear, _secondary);
            _resume = AddAction(_pause, "Resume", StudioCommand.Back, 64f, 602f, 376f, 102f, true);
        }

        private Text AddSetting(string name, float y)
        {
            return AddText(name, _pause, "", 36f, y, 252f, 36f, 24, _ink);
        }

        private Text AddPercent(float y)
        {
            Text number = AddText("Volume", _pause, "", 364f, y, 104f, 36f, 24, _accent);
            number.alignment = TextAnchor.MiddleRight;
            return number;
        }

        private void BuildShop()
        {
            _shop = CreateNode("Upgrade shop", _shade);
            _shop.sizeDelta = new Vector2(672f, 750f);
            AddPaper(_shop);
            _shopTitle = AddDisplay("Studio shop", _shop, "", 32f, 18f, 384f, 86f, 48);
            _wallet = AddText("Balance", _shop, "", 384f, 18f, 208f, 78f, 29, _accent);
            _wallet.alignment = TextAnchor.MiddleRight;
            _wallet.font = _buttonFont;
            _wallet.resizeTextMinSize = 14;
            AddCoin(_shop, 602f, 36f, 42f);
            BuildListing(Upgrade.Stencil, _atlas.Stencil);
            BuildListing(Upgrade.Kiln, _atlas.Kiln);
            BuildListing(Upgrade.Display, _atlas.Store);
            BuildListing(Upgrade.Fill, _atlas.Fill);
            AddRule("Bottom rule", _shop, 32f, 652f, 608f, 1f, _line);
            _closeShop = AddAction(_shop, "Close shop", StudioCommand.Back, 32f, 654f, 608f, 92f);
            _closeShop.SetColors(Color.clear, _accent);
            _sets = AddAction(_shop, "Dish sets", StudioCommand.Album, 32f, 654f, 304f, 92f);
            _sets.SetColors(Color.clear, _accent);
        }

        private void BuildListing(Upgrade upgrade, Rect picture)
        {
            int index = (int)upgrade;
            float y = 108f + index * 136f;
            AddRule("Equipment rule", _shop, 32f, y, 608f, 1f, _line);
            AddPrint(_shop, "Equipment", picture, 34f, y + 40f, 54f, 54f).color = _accent;
            _upgradeTitles[index] = AddText("Upgrade", _shop, "", 108f, y + 24f, 256f, 42f, 25, _ink);
            _upgradeLevels[index] = AddText("Level", _shop, "", 364f, y + 24f, 76f, 42f, 21);
            _upgradeLevels[index].alignment = TextAnchor.MiddleRight;
            _upgradeNotes[index] = AddText("Benefit", _shop, "", 108f, y + 70f, 344f, 38f, 21);
            _purchases[index] = AddAction(_shop, $"Upgrade {index}", StudioCommand.Purchase,
                456f, y + 24f, 188f, 92f, true, index);
            RectTransform price = (RectTransform)_purchases[index].Label.transform.parent;
            _priceCoins[index] = AddCoin(price, 110f, 23f, 34f);
        }

        private void RenderPanels(StudioFrame frame)
        {
            bool isVisible = frame.IsPaused == false && frame.Phase != StudioPhase.Album;
            _phaseGroup.gameObject.SetActive(isVisible);
            _rim.gameObject.SetActive(isVisible);

            _shade.gameObject.SetActive(frame.IsPaused);
            _pause.gameObject.SetActive(frame.Panel == StudioPanel.Pause);
            _shop.gameObject.SetActive(frame.Panel == StudioPanel.Shop);

            if (frame.Panel == StudioPanel.Pause)
            {
                int music = Mathf.RoundToInt(frame.Profile.Music * 100f);
                int effects = Mathf.RoundToInt(frame.Profile.Effects * 100f);
                _musicTitle.text = _copy.Pick("Музыка", "Music");
                _effectsTitle.text = _copy.Pick("Звуки", "Sound effects");
                _musicPercent.text = $"{music}%";
                _effectsPercent.text = $"{effects}%";
                _music.SetValue(frame.Profile.Music);
                _effects.SetValue(frame.Profile.Effects);
                _languageTitle.text = _copy.Pick("Язык", "Language");
                _language.Label.text = _copy.Pick("English", "Русский");
                _hapticsTitle.text = _copy.Pick("Вибрация", "Haptics");
                _haptics.Label.text = _copy.Pick("Вкл.", "On");
                _haptics.SetColors(Color.clear, _accent);

                if (frame.Profile.IsHapticsMuted)
                {
                    _haptics.Label.text = _copy.Pick("Выкл.", "Off");
                    _haptics.SetColors(Color.clear, _secondary);
                }

                _leave.Label.text = _copy.Pick("Выйти без сохранения", "Quit without saving");

                if (frame.Phase == StudioPhase.Table)
                {
                    _leave.Label.text = _copy.Pick("В главное меню", "Main menu");
                }

                _leave.SetVisible(frame.Phase != StudioPhase.Cover);
                _pause.sizeDelta = new Vector2(504f, 730f);
                _resume.SetTop(602f);
                _pauseTitle.text = _copy.Pick("Пауза", "Paused");
                _resume.Label.text = _copy.Pick("Продолжить", "Resume");

                if (frame.Phase == StudioPhase.Cover)
                {
                    _pause.sizeDelta = new Vector2(504f, 650f);
                    _resume.SetTop(524f);
                    _pauseTitle.text = _copy.Pick("Настройки", "Settings");
                    _resume.Label.text = _copy.Pick("Готово", "Done");
                }
            }
            else if (frame.Panel == StudioPanel.Shop)
            {
                bool isCover = frame.Phase == StudioPhase.Cover;
                _sets.SetVisible(isCover);
                _sets.Label.text = _copy.Pick("Сервизы", "Dish sets");
                _closeShop.SetBounds(32f, 654f, 608f, 92f);

                if (isCover)
                {
                    _closeShop.SetBounds(336f, 654f, 304f, 92f);
                }

                RenderShop(frame.Profile);
            }
        }

        private void RenderShop(StudioProfile profile)
        {
            _shopTitle.text = _copy.Pick("Улучшения", "Upgrades");
            _wallet.text = StudioCopy.FormatCoins(profile.Balance);
            _closeShop.Label.text = _copy.Pick("Закрыть", "Close");

            for (int i = 0; i < _purchases.Length; i++)
            {
                Upgrade upgrade = (Upgrade)i;
                int level = profile.GetLevel(upgrade);
                int price = UpgradeShop.GetPrice(upgrade, level);
                _upgradeTitles[i].text = _copy.GetUpgrade(upgrade);
                _upgradeLevels[i].text = $"{level}/{UpgradeShop.MaxLevel}";
                _upgradeNotes[i].text = _copy.GetBenefit(upgrade, level);
                bool isAvailable = price > 0 && profile.Balance >= price;
                _purchases[i].SetAvailable(isAvailable, 1f);
                _purchases[i].SetColors(_accent, _paper);
                _purchases[i].Label.text = StudioCopy.FormatCoins(price);
                _priceCoins[i].gameObject.SetActive(price > 0);
                Position(_purchases[i].Label.rectTransform, 24f, 0f, 86f, 78f);

                if (isAvailable == false)
                {
                    _purchases[i].SetColors(Color.clear, _secondary);
                }

                if (price == 0)
                {
                    Position(_purchases[i].Label.rectTransform, 4f, 0f, 180f, 78f);
                    _purchases[i].Label.text = _copy.Pick("Макс.", "Max");
                }
            }
        }
    }
}
