using System;
using System.Collections;
using AfterFiring.Application;
using AfterFiring.Infrastructure;
using Unity.Collections;
using UnityEngine;
using FingerPhase = UnityEngine.InputSystem.TouchPhase;

namespace AfterFiring.Editor.QA
{
    public partial class AfterFiringSmokeRun
    {
        private bool _isRecording;
        private float _peak;

        private static Vector2 GetRailPosition(RectTransform rail, float ratio)
        {
            Vector2 point = rail.rect.center;
            point.x = Mathf.Lerp(rail.rect.xMin, rail.rect.xMax, ratio);
            return RectTransformUtility.WorldToScreenPoint(null, rail.TransformPoint(point));
        }

        private static AudioSource FindShore()
        {
            GameObject sound = GameObject.Find("Recorded workshop and guitar");

            foreach (AudioSource source in sound.GetComponents<AudioSource>())
            {
                if (source.clip != null && source.clip.name == "Breakers")
                {
                    return source;
                }
            }

            throw new InvalidOperationException("The workshop is missing its shore loop.");
        }

        private IEnumerator ExerciseSound()
        {
            var progress = new PlayerPrefsStudioProgress();
            AudioSource guitar = GameObject.Find("Romanza.ogg").GetComponent<AudioSource>();
            AudioSource shore = FindShore();
            AudioSource wheel = GameObject.Find("Wheel.wav").GetComponent<AudioSource>();
            Require(Mathf.Abs(shore.volume - 0.017f) < 0.0001f, "Opening surf should be quiet.");
            yield return TapTable("Pause");
            yield return DragVolume("Music", 0.90f, 0.28f);
            StudioProfile saved = progress.Load();
            Require(saved.Music == 0.28f && saved.Effects == 0.85f, "Music release did not persist.");
            yield return DragVolume("Effects", 0.08f, 0.64f);
            yield return Wait(46);
            saved = progress.Load();
            Require(saved.Effects == 0.64f && saved.Music == 0.28f, "Sound release changed music.");
            Require(_studio.EffectsPreview == 1, "The volume preview must play once on release.");
            Require(Mathf.Abs(guitar.volume - 0.21f * saved.Music) < 0.0001f, "Wrong music mix.");
            Require(Mathf.Abs(shore.volume - 0.020f * saved.Effects) < 0.0001f, "Wrong surf mix.");
            Capture("06-volume");
            yield return DragVolume("Effects", 0.53f, 0f);
            Require(shore.mute && wheel.mute && guitar.mute == false && _studio.EffectsPreview == 1,
                "Effects mute did not isolate the guitar.");
            yield return DragVolume("Music", 0.32f, 0f);
            Require(guitar.mute && progress.Load().Music == 0f, "Zero percent music must be silent.");
            yield return TapTable("Resume");
            yield return TapTable("Pause");
            yield return DragVolume("Effects", 0f, 1f);
            Require(guitar.mute && shore.mute == false && wheel.mute == false && progress.Load().Effects == 1f,
                "The effects slider could not return to full volume.");
            yield return DragVolume("Effects", 1f, 0f);
            Debug.Log("PASS Independent sound sliders, lower surf, touch, mute, preview and save on release.");

            if (Environment.GetEnvironmentVariable("AF_CHECK_PCM") == "1")
            {
                yield return MeasureSound();
            }
        }

        private IEnumerator DragVolume(string name, float start, float level)
        {
            var rail = (RectTransform)GameObject.Find(name).transform.Find("Rail");
            Vector2 point = GetRailPosition(rail, level);
            int previews = _studio.EffectsPreview;

            _touchId++;
            SendTouch(GetRailPosition(rail, start), FingerPhase.Began);
            yield return Wait(3);
            SendTouch(point, FingerPhase.Moved);
            yield return Wait(3);
            StudioProfile active = _studio.GetFrame().Profile;
            float volume = active.Effects;

            if (name == "Music")
            {
                volume = active.Music;
            }

            Require(volume == level && _studio.EffectsPreview == previews, $"Bad live {name} level {volume}.");
            SendTouch(point, FingerPhase.Ended);
            yield return Wait(3);
        }

        private IEnumerator MeasureSound()
        {
            _isRecording = AudioRenderer.Start();
            Require(_isRecording && AudioSettings.outputSampleRate > 0,
                "Offline capture needs an active Unity audio system.");
            yield return CaptureMix(30);
            yield return CaptureMix(20);
            Require(_peak == 0f, $"Unexpected output with muted sliders {_peak}.");
            SetSlider("Music", 1f);
            yield return CaptureMix(90);
            AudioSource guitar = GameObject.Find("Romanza.ogg").GetComponent<AudioSource>();
            Require(_peak > 0.001f, $"Unexpected guitar peak {_peak}, volume {guitar.volume}, mute {guitar.mute}, " +
                $"playing {guitar.isPlaying} at {guitar.time}, clip {guitar.clip.loadState}, " +
                $"listener {AudioListener.volume}, paused {AudioListener.pause}, DSP {AudioSettings.dspTime}.");
            float music = _peak;
            SetSlider("Music", 0f);
            yield return CaptureMix(16);
            SetSlider("Effects", 1f);
            yield return CaptureMix(36);
            Require(_peak > 0.01f, "Missing ceramic test tap.");
            float preview = _peak;
            yield return CaptureMix(32);
            Require(_peak == 0f, "Effects preview looped or paused sources leaked.");
            Click("Resume");
            yield return CaptureMix(48);
            yield return CaptureMix(100);
            Require(_peak > 0.00005f && _peak < 0.024f, $"Invalid shoreline peak {_peak}.");
            Debug.Log($"PASS Unity audio output. Guitar peak {music}, tap peak {preview}, surf peak {_peak}.");
        }

        private IEnumerator CaptureMix(int frames)
        {
            _peak = 0f;
            int samples = 0;
            int channels = AudioSettings.speakerMode.ChannelCount();

            for (int i = 0; i < frames; i++)
            {
                yield return null;
                int count = AudioRenderer.GetSampleCountForCaptureFrame() * channels;
                using var buffer = new NativeArray<float>(count, Allocator.Temp);
                Require(AudioRenderer.Render(buffer), "Could not read the Unity audio mix.");
                samples += count;

                for (int j = 0; j < count; j++)
                {
                    _peak = Mathf.Max(_peak, Mathf.Abs(buffer[j]));
                }
            }

            Require(samples > 0, $"No audio at {AudioSettings.outputSampleRate} Hz on {channels} channels, " +
                $"capture rate {Time.captureFramerate}, DSP {AudioSettings.dspTime}.");
        }
    }
}
