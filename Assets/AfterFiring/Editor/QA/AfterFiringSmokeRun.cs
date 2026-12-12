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
    public partial class AfterFiringSmokeRun
    {
        private readonly string _captureDirectory;
        private readonly DateTime _deadline = DateTime.UtcNow.AddMinutes(9);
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
                    EditorApplication.update -= OnUpdate;
                    scope.StartCoroutine(RunScenario());
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Finish(1);
            }
        }

        private IEnumerator RunScenario()
        {
            _steps.Push(Exercise());

            while (_steps.Count > 0)
            {
                AdvanceStep();
                yield return null;
            }
        }

        private void AdvanceStep()
        {
            try
            {
                Require(DateTime.UtcNow < _deadline, "Timed out testing the workshop.");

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
            bool isError = type == LogType.Error || type == LogType.Assert || type == LogType.Exception;

            if (isEditorIndex == false && isError)
            {
                _errors.Add(message);
            }
        }

        private IEnumerator Exercise()
        {
            yield return Wait(45);
            Require(PlayerSettings.defaultInterfaceOrientation == UIOrientation.Portrait,
                "The default orientation must be portrait.");
            VerifyPortrait(720, 1280);
            Require(_studio.GetFrame().Phase == StudioPhase.Cover, "The studio must open at the cover.");

            if (_studio.GetFrame().IsRussian == false)
            {
                Click("Pause");
                yield return Wait(4);
                Click("Language");
                Click("Resume");
            }

            yield return Wait(15);
            Capture("01-cover");
            Capture("01-tablet", 960, 1280);

            if (Environment.GetEnvironmentVariable("AF_SOUND_ONLY") == "1")
            {
                yield return ExerciseSound();
                yield break;
            }

            if (Environment.GetEnvironmentVariable("AF_SIZE_ONLY") == "1")
            {
                yield return ExerciseSizes();
                yield break;
            }

            if (Environment.GetEnvironmentVariable("AF_TABLE_ONLY") == "1")
            {
                yield return ExerciseTable();
                yield break;
            }

            if (Environment.GetEnvironmentVariable("AF_BRUSH_ONLY") == "1")
            {
                Click("Free paint");
                yield return ExerciseBrushTips();
                yield return ExerciseCoastPatterns();
                yield break;
            }

            Click("Begin order");
            yield return Wait(70);
            Capture("02-clay");
            yield return ExercisePortrait(960, 1280, "02-tablet");
            yield return ExercisePortrait(720, 1600, "02-tall");
            yield return ExercisePortrait(720, 1280, "02-phone");
            VerifyPreviousBalance();
            yield return TurnWheel();
            SetWheel(0f);
            Require(_studio.Spin01 == 0f, "The left stop must switch the wheel off.");
            Click("Tool 4");
            yield return Wait(20);
            yield return Paint(0.44f, 4, true);
            Require(_studio.GetFillsLeft() == 0 && _studio.Coverage.GetPercent(0) == 100,
                "Fill must travel around the cup.");
            Capture("02-fill");
            Click("Undo");
            Require(_studio.GetFillsLeft() == 1 && _studio.Coating.IsPainted() == false,
                "Undoing a fill must return the charge.");
            Click("Tool 1");
            yield return Wait(36);
            yield return Paint(0.69f, 85, false);
            Require(_studio.Coating.IsPainted(), "Mouse input did not transfer to glaze UVs.");
            Click("Clear glaze");
            Require(_studio.Coating.IsPainted() == false, "Clearing must empty the glaze map.");
            Click("Undo");
            Require(_studio.Coating.IsPainted(), "Undo must restore the glaze map.");
            Click("Glaze 2");
            yield return Paint(0.69f, 85, false);
            Click("Fire vessel");
            yield return Wait(50);
            Click("Pause");
            float heat = _studio.GetFrame().Heat01;
            Quaternion angle = GameObject.Find("Rotating head").transform.rotation;
            yield return Wait(18);
            Require(_studio.GetFrame().Heat01 == heat, "Pause must freeze the kiln.");
            Require(GameObject.Find("Rotating head").transform.rotation == angle, "Pause must freeze the wheel.");
            Click("Language");
            SetSlider("Music", 0f);
            SetSlider("Effects", 0f);
            yield return Wait(2);
            Require(GameObject.Find("Romanza.ogg").GetComponent<AudioSource>().mute, "Music did not mute.");
            Require(GameObject.Find("Wheel.wav").GetComponent<AudioSource>().mute, "Effects did not mute.");
            SetSlider("Music", 0.32f);
            SetSlider("Effects", 0.62f);
            yield return Wait(36);
            Capture("06-settings");
            Capture("06-tablet", 960, 1280);
            Click("Resume");
            yield return Wait(350);
            Require(_studio.GetFrame().Phase == StudioPhase.Result && _studio.CurrentResult.Runs01 > 0f,
                "A thick deposit on a stopped wheel must run down the cup.");
            Click("Retry order");
            Require(_studio.GetFrame().Phase == StudioPhase.Painting && _studio.Coating.IsPainted() == false,
                "A retry must start with bare clay.");

            const int formCount = (int)VesselForm.Jar + 1;

            for (int order = 0; order < formCount; order++)
            {
                yield return Wait(30);
                GlazeOrder brief = _studio.GetFrame().Order;
                Require((int)brief.Form == order, $"Expected to be working on form {order}.");
                if (order == 2)
                {
                    Capture("03-vase");
                    Capture("03-vase-tablet", 960, 1280);
                }

                if (order == 5)
                {
                    yield return WaitForCupHandle();
                    Capture("03-pitcher");
                }

                SetWheel(0.50f);
                yield return Wait(35);
                Require(Mathf.Abs(_studio.GetFrame().Spin01 - 0.50f) < 0.03f, "Wheel speed did not update.");
                yield return Paint(0.44f, 145, order > 0);
                Require(_studio.Coating.IsPainted(), $"Form {brief.Form} did not receive any glaze.");

                if (order == 0)
                {
                    InputSystem.QueueStateEvent(_mouse, new MouseState { position = Vector2.zero });
                    yield return Wait(4);
                    Capture("03-chalk");
                    Click("Pause");
                    yield return Wait(3);
                    Click("Language");
                    Click("Resume");
                    yield return Wait(2);
                    yield return TapGlaze(2);
                    Require(_studio.GlazeIndex == 1, "The first palette tap after resume was missed.");
                    yield return Paint(0.55f, 160, true);
                    Require(_studio.Coverage.GetPercent(1) > 80,
                        "First touch after resume failed to transfer pigment.");
                    Click("Glaze 3");
                    yield return Paint(0.69f, 160, true);
                    Require(_studio.Coverage.GetPercent(2) > 80 && _studio.Coverage.GetPercent(1) > 80,
                        "The palette must retain progress on inactive colours.");
                    yield return WaitForCupHandle();
                    Capture("03-painted");
                    Capture("03-tablet", 960, 1280);
                }

                for (int channel = 0; order > 0 && channel < GlazeCanvas.ChannelCount; channel++)
                {
                    if (brief.GetArea(channel) == 0)
                    {
                        continue;
                    }

                    Click($"Glaze {channel + 1}");

                    for (int y = 0; y < 5; y++)
                    {
                        for (int x = 0; x < 20; x++)
                        {
                            _studio.Paint(x / 20f, 0.28f + y * 0.14f, 0.11f);
                        }
                    }

                    _studio.EndStroke();
                }

                yield return Wait(35);
                Click("Fire vessel");
                yield return Wait(170);
                Require(_studio.GetFrame().Phase == StudioPhase.Firing, "Firing must take time.");

                if (order == 0)
                {
                    Capture("04-kiln");
                }

                yield return Wait(395);
                StudioFrame frame = _studio.GetFrame();
                Require(frame.Phase == StudioPhase.Result && frame.Result.Score >= 92,
                    $"Form {brief.Form} did not match its own guide. Score {frame.Result.Score}");
                Capture("05-fired-" + brief.Form.ToString().ToLowerInvariant());
                Debug.Log($"PASS After Firing {brief.Form} {frame.Result.Score}/100.");
                Click("Next order");

                if (order == 2)
                {
                    yield return Wait(30);
                    Click("Open shop");
                    yield return Wait(10);
                    Click("Upgrade 3");
                    yield return Wait(8);
                    Require(_studio.GetFillsLeft() == 2, "Purchased fill must apply to the current order.");
                    Click("Close shop");
                }

                if (order == 0)
                {
                    yield return Wait(30);
                    yield return Paint(0.44f, 22, true);
                    yield return Wait(5);
                    UnityEngine.UI.Text readout = GameObject.Find("Paint progress").GetComponent<UnityEngine.UI.Text>();
                    string before = readout.text;
                    Require(before.Length > 0, "No stroke progress before store visit.");
                    Click("Open shop");
                    yield return Wait(20);
                    Capture("07-shop");
                    Click("Upgrade 0");
                    yield return Wait(8);
                    Capture("07-purchased");
                    Require(_studio.GetFrame().Profile.Stencil == 1, "The shop purchase was lost.");
                    Click("Close shop");
                    yield return Wait(3);
                    Require(readout.text == before, "A purchase must not hide paint progress.");
                    Click("Undo");
                }
            }

            yield return Wait(40);
            StudioFrame next = _studio.GetFrame();
            Require(next.Phase == StudioPhase.Painting && next.Profile.AcceptedOrders == formCount,
                "The catalogue must cycle without a completion screen.");
            StudioProfile saved = new PlayerPrefsStudioProgress().Load();
            Require(saved.AcceptedOrders == formCount && saved.Stencil == 1 && saved.Fill == 1 &&
                saved.Music < 0.4f && saved.Effects > 0.55f,
                "The wallet, settings and orders must persist.");
            Require(saved.Balance == next.Profile.Balance && saved.Balance > 0, "Incorrect balance after purchase.");
            yield return WaitForCupHandle();
            Capture("08-endless");
            Click("Pause");
            yield return Wait(4);
            Click("Leave");
            yield return Wait(4);
            Click("Free paint");
            yield return Wait(20);
            Click("Change form");
            yield return Wait(15);
            Click("Tool 5");
            yield return Wait(10);
            yield return Paint(0.5f, 8, true);
            Require(_studio.Coating.IsPainted(), "Flower stamp did not work.");
            Capture("09-stamp");
            GlazeOrder original = _studio.Order;
            Click("Swap palette");
            yield return Wait(8);
            Require(original.GetPigment(0) != _studio.Order.GetPigment(0) && _studio.Coating.IsPainted(),
                "The second palette must recolour the existing art.");
            Click("Swap palette");
            Require(_studio.Order == original, "The original palette must be recoverable.");
            Click("Tool 3");
            Click("Glaze 6");
            Require(_studio.Tool == PaintTool.Detail, "Fine brush selection should survive a pigment change.");
            yield return Wait(25);
            yield return Paint(0.59f, 92, true);
            Require(_studio.GetFrame().IsFree && _studio.Coating.IsPainted(), "Free paint needs six colours.");
            Capture("09-free");
            Click("Fire vessel");
            yield return Wait(455);
            Require(_studio.GetFrame().Phase == StudioPhase.Result && _studio.Reward == 0, "Paid for free art.");
            Capture("10-gallery");
            Click("Next order");
            Require(_studio.GetFrame().Profile.AcceptedOrders == formCount, "Free paint consumed a paid order.");
            yield return ExerciseBrushTips();
            yield return ExerciseCoastPatterns();
            Debug.Log("PASS After Firing workshop, tools, shop, pause, localization and endless play.");

            if (Environment.GetEnvironmentVariable("AF_WHEEL_ONLY") == "1")
            {
                yield break;
            }

            yield return ExerciseTable();
        }

        private IEnumerator ExercisePortrait(int width, int height, string label)
        {
            PlayModeWindow.SetCustomRenderingResolution((uint)width, (uint)height, "After Firing");
            yield return Wait(12);
            VerifyPortrait(width, height);
            yield return TapGlaze(2);
            Require(_studio.GlazeIndex == 1, $"Missed glaze touch at {width}x{height}.");
            yield return TapGlaze(1);
            Require(_studio.GlazeIndex == 0, $"Missed first sample at {width}x{height}.");
            yield return Wait(20);
            Capture(label, width, height);
        }

        private static void VerifyPortrait(int width, int height)
        {
            PlayModeWindow.GetRenderingResolution(out uint renderWidth, out uint renderHeight);
            Vector2 gameView = Handles.GetMainGameViewSize();
            Camera camera = Camera.main;
            Debug.Log($"Workshop resolution {renderWidth}x{renderHeight}, screen {Screen.width}x{Screen.height}, " +
                $"camera {camera.pixelRect}, Game View {gameView}.");
            Require(width < height && renderWidth == width && renderHeight == height &&
                Screen.width == width && Screen.height == height && gameView == new Vector2(width, height) &&
                camera.targetTexture == null && camera.pixelWidth == width && camera.pixelHeight == height,
                $"Expected a portrait Game View at {width}x{height}.");
        }

        private static IEnumerator WaitForCupHandle()
        {
            Transform head = GameObject.Find("Rotating head").transform;

            for (int i = 0; i < 200; i++)
            {
                if (Mathf.Abs(Mathf.DeltaAngle(head.eulerAngles.y, 14f)) < 2f)
                {
                    yield break;
                }

                yield return null;
            }

            throw new InvalidOperationException("The rotating handle never reached the side of the cup.");
        }

        private IEnumerator Paint(float targetV, int frames, bool isTouch)
        {
            Vector2 position = FindPaintPosition(targetV);

            if (isTouch)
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

            if (isTouch)
            {
                SendTouch(position, FingerPhase.Ended);
            }
            else
            {
                InputSystem.QueueStateEvent(_mouse, new MouseState { position = position });
            }

            yield return Wait(4);
        }

        private IEnumerator TapGlaze(int number)
        {
            RectTransform target = GameObject.Find($"Glaze {number}").GetComponent<RectTransform>();
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, target.TransformPoint(target.rect.center));
            _touchId++;
            SendTouch(point, FingerPhase.Began);
            yield return Wait(3);
            SendTouch(point, FingerPhase.Ended);
            yield return Wait(3);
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
            StudioControl[] controls = Object.FindObjectsByType<StudioControl>();
            StudioControl target = Array.Find(controls, control => control.name == name);
            Require(target != null, $"Missing active control {name}.");
            PointerEventData pointer = PointAt(target.GetComponent<RectTransform>(), 0.5f);
            ExecuteEvents.Execute(target.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        private static void VerifyPreviousBalance()
        {
            const string Key = PlayerPrefsStudioProgress.TestProfileKey;
            string current = PlayerPrefs.GetString(Key, "");

            try
            {
                PlayerPrefs.SetString(Key, "{\"Shells\":341,\"AcceptedOrders\":12,\"Kiln\":2}");
                var progress = new PlayerPrefsStudioProgress();
                StudioProfile profile = progress.Load();
                Require(profile.Balance == 341 && profile.AcceptedOrders == 12 && profile.Kiln == 2,
                    "The previous profile must retain its balance, order and upgrades.");
                progress.Save(profile);
                Require(progress.Load().Balance == 341, "Balance changed after a second load.");
            }
            finally
            {
                if (current.Length > 0)
                {
                    PlayerPrefs.SetString(Key, current);
                }
                else
                {
                    PlayerPrefs.DeleteKey(Key);
                }

                PlayerPrefs.Save();
            }
        }

        private IEnumerator TurnWheel()
        {
            RectTransform dial = GameObject.Find("Wheel speed").GetComponent<RectTransform>();
            _touchId++;
            SendTouch(GetDialPoint(dial, -65f), FingerPhase.Began);
            yield return Wait(4);
            Require(_studio.Spin01 == 0.25f, "A tap on the dial scale must set the initial speed.");
            SendTouch(GetDialPoint(dial, 65f), FingerPhase.Moved);
            yield return Wait(4);
            Require(_studio.Spin01 == 0.75f, "Clockwise rotation must increase wheel speed.");
            SendTouch(GetDialPoint(dial, 140f), FingerPhase.Moved);
            yield return Wait(4);
            SendTouch(GetDialPoint(dial, -170f), FingerPhase.Moved);
            yield return Wait(4);
            Require(_studio.Spin01 == 1f, "The dial must not wrap from maximum to zero.");
            SendTouch(GetDialPoint(dial, 0f), FingerPhase.Moved);
            yield return Wait(4);
            Require(_studio.Spin01 == 0.50f, "Counterclockwise rotation must reduce wheel speed.");
            SendTouch(GetDialPoint(dial, 0f), FingerPhase.Ended);
            yield return Wait(4);
            Require(_studio.Coating.IsPainted() == false, "Turning the dial must not paint the vessel.");
        }

        private static Vector2 GetDialPoint(RectTransform dial, float angle)
        {
            float radians = angle * Mathf.Deg2Rad;
            Vector2 point = new Vector2(Mathf.Sin(radians), Mathf.Cos(radians)) * (dial.rect.width * 0.33f);
            return RectTransformUtility.WorldToScreenPoint(null, dial.TransformPoint(point));
        }

        private void SetWheel(float value)
        {
            RectTransform dial = GameObject.Find("Wheel speed").GetComponent<RectTransform>();
            float angle = Mathf.Lerp(KilnDial.StartAngle, KilnDial.EndAngle, value);
            Vector2 position = GetDialPoint(dial, angle);
            PointerEventData pointer = PointAt(dial, position);
            ExecuteEvents.Execute(dial.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(dial.gameObject, pointer, ExecuteEvents.pointerUpHandler);
        }

        private void SetSlider(string name, float value)
        {
            StudioRange range = GameObject.Find(name).GetComponent<StudioRange>();
            float position = Mathf.Lerp(0.0001f, 0.9999f, value);
            PointerEventData pointer = PointAt(range.GetComponent<RectTransform>(), position);
            ExecuteEvents.Execute(range.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(range.gameObject, pointer, ExecuteEvents.pointerUpHandler);
        }

        private PointerEventData PointAt(RectTransform target, float fraction)
        {
            Rect rect = target.rect;
            Vector2 local = new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, fraction), rect.center.y);
            return PointAt(target, RectTransformUtility.WorldToScreenPoint(null, target.TransformPoint(local)));
        }

        private PointerEventData PointAt(RectTransform target, Vector2 position)
        {
            PointerEventData pointer = new PointerEventData(EventSystem.current);
            pointer.button = PointerEventData.InputButton.Left;
            pointer.position = position;
            EventSystem.current.RaycastAll(pointer, _hits);
            Require(_hits.Count > 0, $"No hit at {target.name} coordinate {pointer.position}.");
            GameObject hit = ExecuteEvents.GetEventHandler<IPointerDownHandler>(_hits[0].gameObject);
            Require(hit == target.gameObject, $"Pointer at {target.name} landed on {_hits[0].gameObject.name}.");
            return pointer;
        }

        private void Capture(string label, int width = 720, int height = 1280)
        {
            if (string.IsNullOrEmpty(_captureDirectory))
            {
                return;
            }

            Directory.CreateDirectory(_captureDirectory);
            AfterFiringSmokeCapture.Write(Camera.main, Path.Combine(_captureDirectory, label + ".png"), width, height);
        }

        private void Finish(int exitCode)
        {
            if (_isRecording)
            {
                AudioRenderer.Stop();
                _isRecording = false;
            }

            EngineApplication.logMessageReceived -= OnLogReceived;
            EditorApplication.update -= OnUpdate;
            SessionState.EraseBool(AfterFiringSmoke.ArmedSessionKey);
            PlayerPrefsStudioProgress.ClearTestProfile();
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
