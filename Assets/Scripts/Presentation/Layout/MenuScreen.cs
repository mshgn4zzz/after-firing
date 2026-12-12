using System;
using AfterFiring.Application;
using UnityEngine;

namespace AfterFiring.Presentation
{
    [RequireComponent(typeof(Canvas))]
    public abstract class MenuScreen : MonoBehaviour, IStudioView
    {
        [SerializeField] private RectTransform _safeArea;
        [SerializeField] private RectTransform _sheet;
        [SerializeField] private StudioControl[] _controls;
        [SerializeField] private StudioRange[] _ranges;

        private Rect _lastArea;
        private Vector2 _lastSize;

        public event Action<StudioAction> Requested;

        protected StudioCopy Copy { get; } = new StudioCopy();

        protected virtual void Awake()
        {
            if (_safeArea == null || _sheet == null || _controls == null || _controls.Length == 0 ||
                _ranges == null)
            {
                throw new InvalidOperationException($"Incomplete screen layout in {gameObject.scene.path}.");
            }

            gameObject.SetActive(false);
        }

        protected void OnEnable()
        {
            foreach (StudioControl control in _controls)
            {
                control.Requested += OnRequested;
            }

            foreach (StudioRange range in _ranges)
            {
                range.Requested += OnRequested;
            }

            Canvas.preWillRenderCanvases += FitSafeArea;
            FitSafeArea();
        }

        protected void OnDisable()
        {
            foreach (StudioControl control in _controls)
            {
                control.Requested -= OnRequested;
            }

            foreach (StudioRange range in _ranges)
            {
                range.Requested -= OnRequested;
            }

            Canvas.preWillRenderCanvases -= FitSafeArea;
        }

        public void SetLayout(RectTransform safeArea, RectTransform sheet)
        {
            _safeArea = safeArea;
            _sheet = sheet;
            _controls = GetComponentsInChildren<StudioControl>(true);
            _ranges = GetComponentsInChildren<StudioRange>(true);
        }

        public void Render(StudioFrame frame)
        {
            bool isVisible = IsVisible(frame);

            if (gameObject.activeSelf != isVisible)
            {
                gameObject.SetActive(isVisible);
            }

            if (isVisible)
            {
                Copy.IsRussian = frame.IsRussian;
                RenderContent(frame);
            }
        }

        protected abstract bool IsVisible(StudioFrame frame);
        protected abstract void RenderContent(StudioFrame frame);

        private void FitSafeArea()
        {
            StudioLayout.TryFit(_safeArea, _sheet, ref _lastArea, ref _lastSize);
        }

        private void OnRequested(StudioAction action)
        {
            Requested?.Invoke(action);
        }
    }
}
