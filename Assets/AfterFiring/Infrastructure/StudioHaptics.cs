using System;
using AfterFiring.Application;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace AfterFiring.Infrastructure
{
    public class StudioHaptics : IStudioFeedback, IDisposable
    {
        private readonly TouchRhythm _rhythm = new TouchRhythm();
        private int _observed;
        private bool _isMuted;
        private bool _isPaused;
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaClass _plugin;
        private bool _isMissing;
#endif

        public void Render(StudioFrame frame)
        {
            bool isMuted = frame.Profile.IsHapticsMuted;

            if ((isMuted && _isMuted == false) || (frame.IsPaused && _isPaused == false))
            {
                Play(TouchCue.None);
            }

            _isMuted = isMuted;
            _isPaused = frame.IsPaused;

            if (_observed == frame.TouchSequence)
            {
                return;
            }

            _observed = frame.TouchSequence;

            if (isMuted || (frame.IsPaused && frame.Cue != TouchCue.Preview && frame.Panel != StudioPanel.Shop))
            {
                return;
            }

            if (_rhythm.TryPlay(frame.Cue, Time.realtimeSinceStartupAsDouble))
            {
                Play(frame.Cue);
            }
        }

        public void Dispose()
        {
            Play(TouchCue.None);
#if UNITY_ANDROID && !UNITY_EDITOR
            _plugin?.Dispose();
            _plugin = null;
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal", EntryPoint = "AFGlazeTouch")]
        private static extern void PlayImpact(int cue);
#endif

        private void Play(TouchCue cue)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_isMissing || (_plugin == null && cue == TouchCue.None))
            {
                return;
            }

            try
            {
                if (_plugin == null)
                {
                    _plugin = new AndroidJavaClass("studio.afterfiring.touch.GlazeTouch");
                }

                _plugin.CallStatic("play", AndroidApplication.currentActivity, (int)cue);
            }
            catch (AndroidJavaException exception)
            {
                _isMissing = true;
                Debug.LogWarning($"Touch feedback is unavailable. {exception.Message}");
            }
#elif UNITY_IOS && !UNITY_EDITOR
            PlayImpact((int)cue);
#endif
        }
    }
}
