using AfterFiring.Application;
using UnityEngine;

namespace AfterFiring.StudioUnity
{
    [DisallowMultipleComponent]
    public class StudioSound : MonoBehaviour, IStudioFeedback
    {
        private const float GuitarVolume = 0.21f;

        [SerializeField] private AudioSource _guitar;
        [SerializeField] private AudioSource _wheel;
        [SerializeField] private AudioSource _brush;
        [SerializeField] private AudioSource _signals;
        [SerializeField] private AudioClip _kiln;
        [SerializeField] private AudioClip _cup;

        private StudioPhase _lastPhase;
        private int _lastGlaze;
        private float _wheelVolume;
        private float _wheelPitch = 1f;
        private float _brushVolume;
        private float _guitarVolume = GuitarVolume;
        private bool _hasFrame;

        private void Update()
        {
            float fade = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 12f);
            _wheel.volume = Mathf.Lerp(_wheel.volume, _wheelVolume, fade);
            _wheel.pitch = Mathf.Lerp(_wheel.pitch, _wheelPitch, fade);
            _brush.volume = Mathf.Lerp(_brush.volume, _brushVolume, fade);
            _guitar.volume = Mathf.Lerp(_guitar.volume, _guitarVolume, fade * 0.48f);
        }

        public void SetUp(AudioSource guitar, AudioSource turntable, AudioSource brush, AudioSource signals,
            AudioClip kiln, AudioClip cup)
        {
            _guitar = guitar;
            _wheel = turntable;
            _brush = brush;
            _signals = signals;
            _kiln = kiln;
            _cup = cup;
        }

        public void Render(StudioFrame frame)
        {
            if (_hasFrame && _lastPhase != frame.Phase)
            {
                if (frame.Phase == StudioPhase.Firing)
                {
                    _signals.PlayOneShot(_kiln, 0.57f);
                }
                else if (frame.Phase == StudioPhase.Result || frame.Phase == StudioPhase.Complete)
                {
                    _signals.PlayOneShot(_cup, 0.46f);
                }
            }

            if (_hasFrame && frame.Phase == StudioPhase.Painting && frame.GlazeIndex != _lastGlaze)
            {
                _signals.PlayOneShot(_cup, 0.24f);
            }

            _lastPhase = frame.Phase;
            _lastGlaze = frame.GlazeIndex;
            _hasFrame = true;
            _guitarVolume = GuitarVolume;
            if (frame.Phase == StudioPhase.Firing)
            {
                _guitarVolume *= 0.58f;
            }
        }

        public void SetWheelMotion(float speed, bool isWorking)
        {
            _wheelVolume = 0f;
            if (isWorking)
            {
                _wheelVolume = 0.22f * Mathf.Sqrt(speed);
            }

            _wheelPitch = Mathf.Lerp(0.65f, 1.21f, speed);
        }

        public void SetBrushContact(bool isTouching)
        {
            _brushVolume = 0f;
            if (isTouching)
            {
                _brushVolume = 0.17f;
            }
        }
    }
}
