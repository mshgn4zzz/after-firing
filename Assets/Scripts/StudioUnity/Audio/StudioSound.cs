using AfterFiring.Application;
using UnityEngine;

namespace AfterFiring.StudioUnity
{
    [DisallowMultipleComponent]
    public class StudioSound : MonoBehaviour, IStudioAudio
    {
        [Header("Music and ambience")] [SerializeField] private AudioSource _guitar;
        [SerializeField] private AudioSource _shore;
        [SerializeField] [Range(0f, 1f)] private float _musicGain = 0.21f;
        [SerializeField] [Range(0f, 1f)] private float _shoreGain = 0.020f;

        [Header("Workshop")] [SerializeField] private AudioSource _wheel;
        [SerializeField] private AudioSource _brush;
        [SerializeField] private AudioSource _signals;
        [SerializeField] private AudioClip _kiln;
        [SerializeField] private AudioClip _cup;
        [SerializeField] [Range(0f, 1f)] private float _wheelGain = 0.15f;
        [SerializeField] [Range(0f, 1f)] private float _brushGain = 0.60f;

        [Header("Interface")] [SerializeField] private AudioSource _buttons;
        [SerializeField] [Range(0f, 1f)] private float _previewGain = 0.26f;

        private StudioFrame _previous;
        private float _wheelVolume;
        private float _wheelPitch = 1f;
        private float _brushVolume;
        private bool _isReady;

        private void Awake()
        {
            _guitar.volume = 0f;
            _shore.volume = 0f;
        }

        private void Update()
        {
            if (_isReady == false)
            {
                return;
            }

            float fade = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 12f);
            float gain = _previous.Profile.Effects;
            float music = _musicGain * _previous.Profile.Music;

            if (_previous.Phase == StudioPhase.Firing)
            {
                music *= 0.58f;
            }

            _shore.volume = Mathf.Lerp(_shore.volume, _shoreGain * gain, fade);
            _wheel.volume = Mathf.Lerp(_wheel.volume, _wheelVolume * gain, fade);
            _wheel.pitch = Mathf.Lerp(_wheel.pitch, _wheelPitch, fade);
            _brush.volume = Mathf.Lerp(_brush.volume, _brushVolume * gain, fade);
            _guitar.volume = Mathf.Lerp(_guitar.volume, music, fade);
        }

        public void SetUp(AudioSource guitar, AudioSource turntable, AudioSource brush, AudioSource signals,
            AudioClip kiln, AudioClip cup, AudioSource shore, AudioSource buttons)
        {
            _guitar = guitar;
            _wheel = turntable;
            _brush = brush;
            _signals = signals;
            _kiln = kiln;
            _cup = cup;
            _shore = shore;
            _buttons = buttons;
        }

        public void Render(StudioFrame frame)
        {
            _signals.volume = frame.Profile.Effects;
            _buttons.volume = frame.Profile.Effects;
            _guitar.mute = frame.Profile.Music == 0f;
            _wheel.mute = frame.Profile.Effects == 0f;
            _brush.mute = _wheel.mute;
            _shore.mute = _wheel.mute;
            _buttons.mute = _wheel.mute;
            _signals.mute = _wheel.mute;

            if (_previous.IsPaused != frame.IsPaused)
            {
                SetPaused(frame.IsPaused);
            }

            if (_isReady)
            {
                PlayTransition(frame);
            }

            if (frame.Phase == StudioPhase.Table)
            {
                SetBrushContact(frame.Table.Piece.IsHeld && frame.IsPaused == false);
            }
            else if (_previous.Phase == StudioPhase.Table)
            {
                SetBrushContact(false);
            }

            _previous = frame;
            _isReady = true;
        }

        public void SetWheelMotion(float speed, bool isWorking)
        {
            _wheelVolume = 0f;

            if (isWorking)
            {
                _wheelVolume = _wheelGain * Mathf.Sqrt(speed);
            }

            _wheelPitch = Mathf.Lerp(0.65f, 1.21f, speed);
        }

        public void SetBrushContact(bool isTouching)
        {
            _brushVolume = 0f;

            if (isTouching)
            {
                _brushVolume = _brushGain;
            }
        }

        private void SetPaused(bool isPaused)
        {
            if (isPaused)
            {
                _signals.Pause();
                _shore.Pause();
                _wheel.Pause();
                _brush.Pause();
            }
            else
            {
                _signals.UnPause();
                _shore.UnPause();
                _wheel.UnPause();
                _brush.UnPause();
            }
        }

        private void PlayTableCue(TouchCue cue)
        {
            switch (cue)
            {
                case TouchCue.Fired:
                    _signals.PlayOneShot(_cup, 0.48f);
                    break;

                case TouchCue.Join:
                    _buttons.pitch = 1.24f;
                    _buttons.PlayOneShot(_cup, 0.25f);
                    break;

                case TouchCue.Pick:
                case TouchCue.Lift:
                    _buttons.pitch = 0.96f;
                    _buttons.PlayOneShot(_cup, 0.17f);
                    break;
            }
        }

        private void PlayTransition(StudioFrame frame)
        {
            if (frame.EffectsPreview != _previous.EffectsPreview && frame.Profile.Effects > 0f)
            {
                _buttons.Stop();
                _buttons.pitch = 1f;
                _buttons.PlayOneShot(_cup, _previewGain);
                return;
            }

            if (_previous.Phase != frame.Phase)
            {
                _signals.Stop();

                if (frame.Phase == StudioPhase.Firing)
                {
                    _signals.PlayOneShot(_kiln, 0.57f);
                }
                else if (frame.Phase == StudioPhase.Result)
                {
                    _signals.PlayOneShot(_cup, 0.46f);
                }
            }

            if (frame.Phase == StudioPhase.Table && frame.TouchSequence != _previous.TouchSequence &&
                frame.IsPaused == false && frame.Cue != TouchCue.Glaze)
            {
                PlayTableCue(frame.Cue);
            }
            else if (frame.Profile.Balance != _previous.Profile.Balance)
            {
                _buttons.pitch = 1.35f;
                _buttons.PlayOneShot(_cup, 0.40f);
            }
            else if (_previous.Panel != frame.Panel || _previous.GlazeIndex != frame.GlazeIndex ||
                _previous.Tool != frame.Tool || _previous.Tip != frame.Tip || _previous.IsRussian != frame.IsRussian ||
                _previous.IsGuideVisible != frame.IsGuideVisible || _previous.StrokeSize != frame.StrokeSize)
            {
                _buttons.pitch = 0.85f + 0.075f * frame.GlazeIndex;
                _buttons.PlayOneShot(_cup, 0.20f);
            }
        }
    }
}
