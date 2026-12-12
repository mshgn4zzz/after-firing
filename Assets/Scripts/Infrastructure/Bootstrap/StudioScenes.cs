using System;
using System.Collections.Generic;
using System.Threading;
using AfterFiring.Application;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AfterFiring.Infrastructure
{
    public static class StudioScenes
    {
        public const string Entry = "Assets/Scenes/AfterFiring.unity";
        public const string Workshop = "Assets/Scenes/Workshop.unity";
        public const string Interface = "Assets/Scenes/UI.unity";
        public const string Audio = "Assets/Scenes/Audio.unity";
        public const string Menu = "Assets/Scenes/MainMenu.unity";
        public const string Shop = "Assets/Scenes/Shop.unity";

        public static bool Contains(string path)
        {
            return path == Entry || path == Workshop || path == Interface || path == Audio ||
                path == Menu || path == Shop;
        }

        public static async UniTask LoadAsync(string path, CancellationToken token)
        {
            if (SceneManager.GetSceneByPath(path).isLoaded)
            {
                return;
            }

            token.ThrowIfCancellationRequested();
            AsyncOperation operation = SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);

            if (operation == null)
            {
                throw new InvalidOperationException($"Could not load {path}. Check the active build profile.");
            }

            await operation.ToUniTask(cancellationToken: token);
        }

        public static IStudioView[] GetViews()
        {
            var views = new List<IStudioView>();
            AddViews(Interface, views);
            AddViews(Menu, views);
            AddViews(Shop, views);
            return views.ToArray();
        }

        public static T RequireRoot<T>(string path) where T : class
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            T result = null;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.GetComponent<T>() is T component)
                {
                    if (result != null)
                    {
                        throw new InvalidOperationException($"Duplicate {typeof(T).Name} in {path}.");
                    }

                    result = component;
                }
            }

            if (result == null)
            {
                throw new InvalidOperationException($"Expected a root with {typeof(T).Name} in {path}.");
            }

            return result;
        }

        private static void AddViews(string path, List<IStudioView> views)
        {
            int before = views.Count;

            foreach (GameObject root in SceneManager.GetSceneByPath(path).GetRootGameObjects())
            {
                if (root.GetComponent<IStudioView>() is IStudioView view)
                {
                    views.Add(view);
                }
            }

            if (before == views.Count)
            {
                throw new InvalidOperationException($"No screen registered in {path}.");
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartFromOpenScene()
        {
            string path = SceneManager.GetActiveScene().path;

            if (path != Entry && Contains(path))
            {
                LoadAsync(Entry, UnityEngine.Application.exitCancellationToken).Forget();
            }
        }
    }
}
