using AfterFiring.Application;
using UnityEngine;
using UnityEngine.UI;

namespace AfterFiring.Presentation
{
    public class SettingsView : MenuScreen
    {
        [SerializeField] private RectTransform _panel;
        [SerializeField] private Text _title;
        [SerializeField] private Text _musicTitle;
        [SerializeField] private Text _effectsTitle;
        [SerializeField] private Text _musicPercent;
        [SerializeField] private Text _effectsPercent;
        [SerializeField] private Text _languageTitle;
        [SerializeField] private Text _hapticsTitle;
        [SerializeField] private StudioRange _music;
        [SerializeField] private StudioRange _effects;
        [SerializeField] private Text _resume;
        [SerializeField] private Text _language;
        [SerializeField] private Text _haptics;
        [SerializeField] private Text _leave;
        [SerializeField] private RectTransform _resumeAction;
        [SerializeField] private StudioControl _leaveAction;

        public void SetVolumeControls(Text musicTitle, Text effectsTitle, Text musicPercent, Text effectsPercent,
            StudioRange music, StudioRange effects)
        {
            _musicTitle = musicTitle;
            _effectsTitle = effectsTitle;
            _musicPercent = musicPercent;
            _effectsPercent = effectsPercent;
            _music = music;
            _effects = effects;
        }

        public void SetActions(RectTransform panel, Text title, Text languageTitle, Text language,
            Text hapticsTitle, Text haptics, Text leave, Text resume)
        {
            _panel = panel;
            _title = title;
            _languageTitle = languageTitle;
            _language = language;
            _hapticsTitle = hapticsTitle;
            _haptics = haptics;
            _leave = leave;
            _resume = resume;
            _resumeAction = (RectTransform)resume.GetComponentInParent<StudioControl>().transform;
            _leaveAction = leave.GetComponentInParent<StudioControl>();
        }

        protected override bool IsVisible(StudioFrame frame)
        {
            return frame.Panel == StudioPanel.Pause;
        }

        protected override void RenderContent(StudioFrame frame)
        {
            int music = Mathf.RoundToInt(frame.Profile.Music * 100f);
            int effects = Mathf.RoundToInt(frame.Profile.Effects * 100f);
            _musicTitle.text = Copy.Pick("Музыка", "Music");
            _effectsTitle.text = Copy.Pick("Звуки", "Sound effects");
            _musicPercent.text = $"{music}%";
            _effectsPercent.text = $"{effects}%";
            _music.SetValue(frame.Profile.Music);
            _effects.SetValue(frame.Profile.Effects);
            _languageTitle.text = Copy.Pick("Язык", "Language");
            _language.text = Copy.Pick("English", "Русский");
            _hapticsTitle.text = Copy.Pick("Вибрация", "Haptics");
            _haptics.text = Copy.Pick("Вкл.", "On");
            _haptics.color = _language.color;

            if (frame.Profile.IsHapticsMuted)
            {
                _haptics.text = Copy.Pick("Выкл.", "Off");
                _haptics.color = _leave.color;
            }

            _leave.text = Copy.Pick("Выйти без сохранения", "Quit without saving");

            if (frame.Phase == StudioPhase.Table)
            {
                _leave.text = Copy.Pick("В главное меню", "Main menu");
            }

            _leaveAction.gameObject.SetActive(frame.Phase != StudioPhase.Cover);
            _panel.sizeDelta = new Vector2(504f, 730f);
            _resumeAction.anchoredPosition = new Vector2(64f, -602f);
            _title.text = Copy.Pick("Пауза", "Paused");
            _resume.text = Copy.Pick("Продолжить", "Resume");

            if (frame.Phase == StudioPhase.Cover)
            {
                _panel.sizeDelta = new Vector2(504f, 650f);
                _resumeAction.anchoredPosition = new Vector2(64f, -524f);
                _title.text = Copy.Pick("Настройки", "Settings");
                _resume.text = Copy.Pick("Готово", "Done");
            }
        }
    }
}
