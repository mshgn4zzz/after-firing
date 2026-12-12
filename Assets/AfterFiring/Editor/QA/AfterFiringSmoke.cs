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
        public const string ArmedSessionKey = "AfterFiring.QA.Armed";
        public const string CaptureSessionKey = "AfterFiring.QA.CaptureDirectory";

        public static void Run()
        {
            if (EngineApplication.isBatchMode == false)
            {
                throw new InvalidOperationException("Launch the smoke scenario in a separate batch-mode editor.");
            }

            try
            {
                CheckTarget();
                var progress = new PlayerPrefsStudioProgress();
                progress.VerifyTestProfile();
                PlayerPrefsStudioProgress.ClearTestProfile();
                Debug.Log("Workshop smoke uses isolated QA profile and order keys.");
                EditorSceneManager.OpenScene(StudioPreview.ScenePath);
                PlayModeWindow.SetCustomRenderingResolution(720, 720, "After Firing");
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

        private static void CheckTarget()
        {
            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
            string requested = Environment.GetEnvironmentVariable("AF_TARGET");

            if (string.IsNullOrEmpty(requested) == false && target.ToString() != requested)
            {
                throw new InvalidOperationException($"Requested {requested}, but the editor is using {target}.");
            }

            if (target == BuildTarget.Android)
            {
                const string plugin = "Assets/Plugins/Android/GlazeTouch.androidlib";
                var importer = AssetImporter.GetAtPath(plugin) as PluginImporter;

                if (importer == null || importer.GetCompatibleWithPlatform(target) == false)
                {
                    throw new InvalidOperationException("The Android haptics library was not imported for Android.");
                }
            }

            Debug.Log($"PASS Play Mode target {target}.");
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
