using UnityEditor;
using UnityEngine.SceneManagement;

namespace AfterFiring.Editor
{
    public static class StudioPreview
    {
        public const string ScenePath = "Assets/AfterFiring/Scenes/AfterFiring.unity";

        [InitializeOnLoadMethod]
        private static void Register()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.ExitingEditMode || SceneManager.GetActiveScene().path != ScenePath ||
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
