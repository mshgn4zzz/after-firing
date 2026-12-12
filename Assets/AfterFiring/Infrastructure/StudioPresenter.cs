using System;
using AfterFiring.Application;
using R3;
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
        private readonly StudioHaptics _touch = new StudioHaptics();
        private readonly Subject<StudioFrame> _frames = new Subject<StudioFrame>();
        private readonly CompositeDisposable _bindings = new CompositeDisposable();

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
            _bindings.Add(_frames.Subscribe(_view.Render));
            _bindings.Add(_frames.Subscribe(_surface.Render));
            _bindings.Add(_frames.Subscribe(_touch.Render));

            foreach (IStudioFeedback feedback in _feedback)
            {
                _bindings.Add(_frames.Subscribe(feedback.Render));
            }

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
            _bindings.Dispose();
            _frames.Dispose();
            _touch.Dispose();
            _session.SaveSettings();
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
                _frames.OnNext(_session.GetFrame());
            }

            if (_coatingVersion != _session.Coating.Version)
            {
                _coatingVersion = _session.Coating.Version;
                _surface.UpdateCoating(_session.Coating);
            }
        }
    }
}
