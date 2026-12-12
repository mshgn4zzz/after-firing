using System.Threading;
using AfterFiring.Application;
using AfterFiring.Art;
using Cysharp.Threading.Tasks;
using UnityEngine.SceneManagement;
using VContainer;
using VContainer.Unity;

namespace AfterFiring.Infrastructure
{
    public class StudioScope : LifetimeScope
    {
        private string _openingScene;

        protected override void Awake()
        {
            autoRun = false;
            base.Awake();
            _openingScene = SceneManager.GetActiveScene().path;
            OpenStudioAsync(destroyCancellationToken).Forget();
        }

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterInstance(StudioScenes.GetViews());
            builder.RegisterInstance(StudioScenes.RequireRoot<IDishArtwork>(StudioScenes.Interface));
            builder.RegisterInstance(StudioScenes.RequireRoot<IStudioAudio>(StudioScenes.Audio));
            builder.RegisterComponent(StudioScenes.RequireRoot<IStudioSurface>(StudioScenes.Workshop));
            builder.Register<IStudioProgress, PlayerPrefsStudioProgress>(Lifetime.Singleton);
            builder.Register(CreateSession, Lifetime.Singleton);
            builder.RegisterEntryPoint<StudioPresenter>();
        }

        private StudioSession CreateSession(IObjectResolver resolver)
        {
            var session = new StudioSession(resolver.Resolve<IStudioProgress>());

            if (_openingScene == StudioScenes.Shop)
            {
                session.Apply(new StudioAction(StudioCommand.Shop));
            }
            else if (_openingScene == StudioScenes.Workshop)
            {
                session.Apply(new StudioAction(StudioCommand.Begin));
            }

            return session;
        }

        private async UniTask OpenStudioAsync(CancellationToken token)
        {
            await UniTask.WhenAll(
                StudioScenes.LoadAsync(StudioScenes.Workshop, token),
                StudioScenes.LoadAsync(StudioScenes.Interface, token),
                StudioScenes.LoadAsync(StudioScenes.Audio, token),
                StudioScenes.LoadAsync(StudioScenes.Menu, token),
                StudioScenes.LoadAsync(StudioScenes.Shop, token));

            token.ThrowIfCancellationRequested();
            SceneManager.SetActiveScene(SceneManager.GetSceneByPath(StudioScenes.Workshop));
            Build();
        }
    }
}
