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
        private readonly IStudioView[] _views;
        private readonly IStudioSurface _surface;
        private readonly IStudioAudio _audio;
        private readonly StudioHaptics _touch = new StudioHaptics();
        private readonly Subject<StudioFrame> _frames = new Subject<StudioFrame>();
        private readonly CompositeDisposable _bindings = new CompositeDisposable();

        private int _frameVersion = -1;
        private int _coatingVersion = -1;

        public StudioPresenter(StudioSession session, IStudioView[] views, IStudioSurface surface,
            IStudioAudio audio)
        {
            _session = session;
            _views = views;
            _surface = surface;
            _audio = audio;
        }

        public void Start()
        {
            _surface.SetUp(_session.Coating.Width, _session.Coating.Height);

            foreach (IStudioView view in _views)
            {
                view.Requested += OnRequested;
                _bindings.Add(_frames.Subscribe(view.Render));
            }

            _bindings.Add(_frames.Subscribe(_surface.Render));
            _bindings.Add(_frames.Subscribe(_touch.Render));
            _bindings.Add(_frames.Subscribe(_audio.Render));
            Refresh();
        }

        public void Tick()
        {
            _session.Tick(Time.deltaTime);
            Refresh();
        }

        public void Dispose()
        {
            foreach (IStudioView view in _views)
            {
                view.Requested -= OnRequested;
            }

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
