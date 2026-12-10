using System;
using AfterFiring.Application;
using UnityEngine;
using VContainer.Unity;

namespace AfterFiring.Infrastructure
{
    public class StudioPresenter : IStartable, ITickable, IDisposable
    {
        private readonly StudioSession _session;
        private readonly IStudioView _view;
        private readonly IStudioSurface _surface;
        private readonly IStudioFeedback[] _feedback;

        private int _frameVersion = -1;
        private int _coatingVersion = -1;

        public StudioPresenter(StudioSession session, IStudioView view, IStudioSurface surface,
            IStudioFeedback[] feedback)
        {
            _session = session;
            _view = view;
            _surface = surface;
            _feedback = feedback;
        }

        public void Start()
        {
            _view.Requested += OnRequested;
            _surface.SetUp(_session.Coating.Width, _session.Coating.Height);
            Refresh();
        }

        public void Tick()
        {
            _session.Tick(Time.deltaTime);
            Refresh();
        }

        public void Dispose()
        {
            _view.Requested -= OnRequested;
        }

        private void OnRequested(StudioAction action)
        {
            if (_session.Apply(action))
            {
                Refresh();
            }
        }

        private void Refresh()
        {
            if (_frameVersion != _session.Version)
            {
                _frameVersion = _session.Version;
                StudioFrame frame = _session.GetFrame();
                _view.Render(frame);
                _surface.Render(frame);
                foreach (IStudioFeedback feedback in _feedback)
                {
                    feedback.Render(frame);
                }
            }

            if (_coatingVersion != _session.Coating.Version)
            {
                _coatingVersion = _session.Coating.Version;
                _surface.UpdateCoating(_session.Coating);
            }
        }
    }
}
