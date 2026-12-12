using System;
using AfterFiring.Application;
using AfterFiring.Art;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace AfterFiring.Infrastructure
{
    public class StudioScope : LifetimeScope
    {
        [SerializeField] private MonoBehaviour _view;
        [SerializeField] private MonoBehaviour _surface;
        [SerializeField] private MonoBehaviour _feedback;

        public void SetUp(MonoBehaviour view, MonoBehaviour surface, MonoBehaviour feedback = null)
        {
            _view = view;
            _surface = surface;
            _feedback = feedback;
        }

        protected override void Configure(IContainerBuilder builder)
        {
            if ((_view is IStudioView view) == false)
            {
                throw new InvalidOperationException("The workshop scene needs a component implementing IStudioView.");
            }

            if ((_surface is IStudioSurface surface) == false)
            {
                throw new InvalidOperationException(
                    "The workshop scene needs a component implementing IStudioSurface.");
            }

            IStudioFeedback[] feedback = Array.Empty<IStudioFeedback>();

            if (_feedback != null)
            {
                if ((_feedback is IStudioFeedback effects) == false)
                {
                    throw new InvalidOperationException("Workshop effects must implement IStudioFeedback.");
                }

                feedback = new[] { effects };
            }

            if ((_view is IDishArtwork artwork) == false)
            {
                throw new InvalidOperationException("The workshop view must provide the glaze for the dish stand.");
            }

            builder.RegisterInstance(view);
            builder.RegisterInstance(artwork);
            builder.RegisterInstance(feedback);
            builder.Register<IStudioProgress, PlayerPrefsStudioProgress>(Lifetime.Singleton);
            builder.Register<StudioSession>(Lifetime.Singleton);
            builder.RegisterComponent(surface);
            builder.RegisterEntryPoint<StudioPresenter>();
        }
    }
}
