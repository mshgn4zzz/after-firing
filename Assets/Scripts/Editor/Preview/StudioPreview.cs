using AfterFiring.Infrastructure;
using UnityEditor;
using UnityEngine.SceneManagement;

namespace AfterFiring.Editor
{
    public static class StudioPreview
    {
        public const string ScenePath = StudioScenes.Entry;

        [InitializeOnLoadMethod]
        private static void Register()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.ExitingEditMode ||
                StudioScenes.Contains(SceneManager.GetActiveScene().path) == false ||
                PlayModeWindow.GetViewType() != PlayModeWindow.PlayModeViewTypes.GameView)
            {
                return;
            }

            PlayModeWindow.GetRenderingResolution(out uint width, out uint height);

            if (width >= height)
            {
                PlayModeWindow.SetCustomRenderingResolution(720, 1280, "After Firing");
            }
        }
    }
}
