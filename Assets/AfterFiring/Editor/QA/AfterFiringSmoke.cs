using System;
using AfterFiring.Infrastructure;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using EngineApplication = UnityEngine.Application;

namespace AfterFiring.Editor.QA
{
    public static class AfterFiringSmoke
    {
        public const string ScenePath = "Assets/AfterFiring/Scenes/AfterFiring.unity";
        public const string ArmedSessionKey = "AfterFiring.QA.Armed";
        public const string CaptureSessionKey = "AfterFiring.QA.CaptureDirectory";

        public const string ProgressSessionKey = "AfterFiring.QA.Progress";

        public static void Run()
        {
            if (EngineApplication.isBatchMode == false)
            {
                throw new InvalidOperationException("Launch the smoke scenario in a separate batch-mode editor.");
            }

            try
            {
                string key = PlayerPrefsStudioProgress.AcceptedOrdersKey;
                SessionState.SetInt(ProgressSessionKey, PlayerPrefs.GetInt(key, -1));
                PlayerPrefs.DeleteKey(key);
                EditorSceneManager.OpenScene(ScenePath);
                SessionState.SetString(CaptureSessionKey, ReadCaptureDirectory(Environment.GetCommandLineArgs()));
                SessionState.SetBool(ArmedSessionKey, true);
                Resume();
                EditorApplication.EnterPlaymode();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        [InitializeOnLoadMethod]
        private static void Resume()
        {
            if (EngineApplication.isBatchMode && SessionState.GetBool(ArmedSessionKey, false))
            {
                AfterFiringSmokeRun scenario = new AfterFiringSmokeRun(SessionState.GetString(CaptureSessionKey, ""));
                scenario.Start();
            }
        }

        private static string ReadCaptureDirectory(string[] arguments)
        {
            int optionIndex = Array.IndexOf(arguments, "-afterFiringCaptures");
            if (optionIndex < 0)
            {
                return "";
            }

            if (optionIndex + 1 == arguments.Length)
            {
                throw new ArgumentException("-afterFiringCaptures requires an output directory.");
            }

            return arguments[optionIndex + 1];
        }
    }
}
