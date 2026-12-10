using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using AfterFiring.Application;
using AfterFiring.Domain;
using AfterFiring.Infrastructure;
using AfterFiring.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using VContainer;
using Object = UnityEngine.Object;
using EngineApplication = UnityEngine.Application;
using FingerPhase = UnityEngine.InputSystem.TouchPhase;

namespace AfterFiring.Editor.QA
{
    public sealed class AfterFiringSmokeRun
    {
        private readonly string _captureDirectory;
        private readonly DateTime _deadline = DateTime.UtcNow.AddSeconds(170);
        private readonly Stack<IEnumerator> _steps = new Stack<IEnumerator>();
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();
        private readonly List<string> _errors = new List<string>();

        private StudioSession _studio;
        private Mouse _mouse;
        private Touchscreen _touch;
        private int _touchId;
        private int _lastFrame = -1;

        public AfterFiringSmokeRun(string captureDirectory)
        {
            _captureDirectory = captureDirectory;
        }

        public void Start()
        {
            EditorApplication.update += OnUpdate;
            EngineApplication.logMessageReceived += OnLogReceived;
        }

        private void OnUpdate()
        {
            try
            {
                Require(DateTime.UtcNow < _deadline, "Timed out testing the workshop.");
                if (EditorApplication.isPlaying == false || _lastFrame == Time.frameCount)
                {
                    return;
                }

                _lastFrame = Time.frameCount;
                if (_studio == null)
                {
                    Time.captureDeltaTime = 1f / 60f;
                    if (Array.IndexOf(Environment.GetCommandLineArgs(), "-afterFiringMobileProfile") >= 0)
                    {
                        QualitySettings.SetQualityLevel(0, true);
                    }
                    InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings.editorInputBehaviorInPlayMode =
                        InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    _mouse = InputSystem.AddDevice<Mouse>();
                    _touch = InputSystem.AddDevice<Touchscreen>();
                    StudioScope scope = Object.FindAnyObjectByType<StudioScope>();
                    _studio = scope.Container.Resolve<StudioSession>();
                    _steps.Push(Exercise());
                }

                while (_steps.Count > 0)
                {
                    IEnumerator active = _steps.Peek();
                    if (active.MoveNext() == false)
                    {
                        _steps.Pop();
                        continue;
                    }

                    if (active.Current is IEnumerator next)
                    {
                        _steps.Push(next);
                    }
                    else
                    {
                        return;
                    }
                }

                Require(_errors.Count == 0, "Unity logged workshop errors:\n" + string.Join("\n", _errors));
                Finish(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Finish(1);
            }
        }

        private void OnLogReceived(string message, string stack, LogType type)
        {
            bool isEditorIndex = stack.Contains("UnityEditor.Search.SearchDatabase", StringComparison.Ordinal);
            if (isEditorIndex == false && (type == LogType.Error || type == LogType.Assert || type == LogType.Exception))
            {
                _errors.Add(message);
            }
        }

        private IEnumerator Exercise()
        {
            yield return Wait(45);
            Require(_studio.GetFrame().Phase == StudioPhase.Cover, "The studio must open at the cover.");
            Capture("01-cover");
            yield return Wait(2);
            Click("Begin order");
            yield return Wait(45);
            Capture("02-clay");
            SetWheel(0f);
            yield return Wait(36);
            yield return Paint(0.69f, 85, false);
            Require(_studio.Coating.HasGlaze, "Mouse input did not transfer to glaze UVs.");
            Click("Clear glaze");
            Require(_studio.Coating.HasGlaze == false, "Clearing must empty the glaze map.");
            yield return Paint(0.69f, 85, false);
            Click("Glaze 2");
            yield return Paint(0.69f, 85, false);
            Click("Fire vessel");
            yield return Wait(370);
            Require(_studio.GetFrame().Phase == StudioPhase.Result && _studio.CurrentResult.Runs01 > 0f,
                "A thick deposit on a stopped wheel must run down the cup.");
            Click("Retry order");
            Require(_studio.GetFrame().Phase == StudioPhase.Painting && _studio.Coating.HasGlaze == false,
                "A retry must start with bare clay.");

            for (int order = 0; order < 3; order++)
            {
                yield return Wait(32);
                GlazeOrder brief = _studio.GetFrame().Order;
                Require((int)brief.Form == order, $"Expected to be working on form {order}.");
                SetWheel(0.91f);
                yield return Wait(35);
                Require(_studio.GetFrame().Spin01 > 0.84f, "The wheel regulator did not update its speed.");
                float center = (brief.BandBottom + brief.BandTop) * 0.5f;
                bool useTouch = order > 0;
                yield return Paint(center - 0.035f, 109, useTouch);
                Require(_studio.Coating.HasGlaze, $"Form {brief.Form} did not receive any glaze.");
                Click("Glaze " + (brief.SecondGlaze + 1));
                yield return Paint(center + 0.035f, 109, useTouch);

                if (order == 0)
                {
                    Capture("03-chalk");
                    yield return Wait(2);
                }

                Click("Fire vessel");
                yield return Wait(170);
                Require(_studio.GetFrame().Phase == StudioPhase.Firing, "The firing stage must take time.");
                if (order == 0)
                {
                    Capture("04-kiln");
                }

                yield return Wait(395);
                StudioFrame frame = _studio.GetFrame();
                Require(frame.Phase == StudioPhase.Result && frame.Result.Score >= 64 && frame.Result.Mix01 > 0.10f,
                    $"Form {brief.Form} did not recognize the glazed band. Score {frame.Result.Score}");
                Capture("05-fired-" + brief.Form.ToString().ToLowerInvariant());
                yield return Wait(2);
                Debug.Log($"PASS After Firing {brief.Form}: {frame.Result.Score}/100, rim {frame.Result.Rim01:F2}, " +
                    $"band {frame.Result.Band01:F2}, mix {frame.Result.Mix01:F2}, runs {frame.Result.Runs01:F2}.");
                Click("Next order");
            }

            yield return Wait(40);
            Require(_studio.GetFrame().Phase == StudioPhase.Complete && _studio.GetFrame().CompletedCount == 3,
                "All three finished orders must close the workshop.");
            Require(PlayerPrefs.GetInt(PlayerPrefsStudioProgress.AcceptedOrdersKey) == 3,
                "All three orders must be persisted.");
            Capture("08-complete");
            Debug.Log("PASS After Firing: mouse, touch, wheel, clear, runs, retry, all three orders and persistence.");
        }

        private IEnumerator Paint(float targetV, int frames, bool useTouch)
        {
            Vector2 position = FindPaintPosition(targetV);
            if (useTouch)
            {
                _touchId++;
                SendTouch(position, FingerPhase.Began);
            }
            else
            {
                MouseState state = new MouseState { position = position };
                InputSystem.QueueStateEvent(_mouse, state.WithButton(MouseButton.Left));
            }

            yield return Wait(frames);
            if (useTouch)
            {
                SendTouch(position, FingerPhase.Ended);
            }
            else
            {
                InputSystem.QueueStateEvent(_mouse, new MouseState { position = position });
            }

            yield return Wait(4);
        }

        private void SendTouch(Vector2 position, FingerPhase phase)
        {
            TouchState touch = new TouchState { touchId = _touchId, position = position, phase = phase };
            InputSystem.QueueStateEvent(_touch, touch);
        }

        private static Vector2 FindPaintPosition(float target)
        {
            GameObject vessel = GameObject.Find("Throw and glaze");
            MeshCollider collider = vessel.GetComponent<MeshCollider>();
            Camera camera = Camera.main;
            Physics.SyncTransforms();
            float bestError = 1f;
            Vector2 best = Vector2.zero;
            for (int column = 0; column < 3; column++)
            {
                float x = Screen.width * (0.50f + column * 0.024f);
                for (int y = Screen.height / 4; y < Screen.height * 0.86f; y += 2)
                {
                    Vector2 candidate = new Vector2(x, y);
                    Ray ray = camera.ScreenPointToRay(candidate);
                    if (collider.Raycast(ray, out RaycastHit hit, 30f) == false || hit.textureCoord2.x < 0.99f)
                    {
                        continue;
                    }

                    float error = Mathf.Abs(target - hit.textureCoord.y) + column * 0.006f;
                    if (error < bestError)
                    {
                        best = candidate;
                        bestError = error;
                    }
                }
            }

            Require(bestError < 0.04f, $"Could not aim at vessel V={target:F2}.");
            return best;
        }

        private void Click(string name)
        {
            StudioControl target = Array.Find(Object.FindObjectsByType<StudioControl>(), control => control.name == name);
            Require(target != null, $"Missing active control {name}.");
            PointerEventData pointer = PointAt(target.GetComponent<RectTransform>(), 0.5f);
            ExecuteEvents.Execute(target.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        private void SetWheel(float value)
        {
            StudioRange range = Object.FindAnyObjectByType<StudioRange>();
            PointerEventData pointer = PointAt(range.GetComponent<RectTransform>(), Mathf.Lerp(0.0001f, 0.9999f, value));
            ExecuteEvents.Execute(range.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(range.gameObject, pointer, ExecuteEvents.pointerUpHandler);
        }

        private PointerEventData PointAt(RectTransform target, float fraction)
        {
            Rect rect = target.rect;
            Vector2 local = new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, fraction), rect.center.y);
            PointerEventData pointer = new PointerEventData(EventSystem.current);
            pointer.button = PointerEventData.InputButton.Left;
            pointer.position = RectTransformUtility.WorldToScreenPoint(null, target.TransformPoint(local));
            EventSystem.current.RaycastAll(pointer, _hits);
            Require(_hits.Count > 0, $"No hit at {target.name} coordinate {pointer.position}.");
            GameObject hit = ExecuteEvents.GetEventHandler<IPointerDownHandler>(_hits[0].gameObject);
            Require(hit == target.gameObject, $"Pointer at {target.name} landed on {_hits[0].gameObject.name}.");
            return pointer;
        }

        private void Capture(string label)
        {
            if (string.IsNullOrEmpty(_captureDirectory))
            {
                return;
            }

            Directory.CreateDirectory(_captureDirectory);
            AfterFiringSmokeCapture.Write(Camera.main, Path.Combine(_captureDirectory, label + ".png"));
        }

        private void Finish(int exitCode)
        {
            EngineApplication.logMessageReceived -= OnLogReceived;
            EditorApplication.update -= OnUpdate;
            SessionState.EraseBool(AfterFiringSmoke.ArmedSessionKey);
            string key = PlayerPrefsStudioProgress.AcceptedOrdersKey;
            int progress = SessionState.GetInt(AfterFiringSmoke.ProgressSessionKey, -1);
            if (progress < 0)
            {
                PlayerPrefs.DeleteKey(key);
            }
            else
            {
                PlayerPrefs.SetInt(key, progress);
            }

            PlayerPrefs.Save();
            EditorApplication.Exit(exitCode);
        }

        private static IEnumerator Wait(int frames)
        {
            for (int frame = 0; frame < frames; frame++)
            {
                yield return null;
            }
        }

        private static void Require(bool isTrue, string failure)
        {
            if (isTrue == false)
            {
                throw new InvalidOperationException(failure);
            }
        }
    }
}
