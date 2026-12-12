using AfterFiring.Application;
using AfterFiring.Art;
using AfterFiring.Domain;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

namespace AfterFiring.StudioUnity
{
    [DisallowMultipleComponent]
    public partial class StudioSurface : MonoBehaviour, IStudioSurface
    {
        private const float MaximumWheelRate = 298f;
        private const float MinimumWheelRate = 43f;
        private const float DisplayWheelRate = 28f;
        private const float FocusHeight = 1.05f;
        private const float MinimumHalfWidth = 1.711f;
        private const float RestingDistance = 6.3f;
        private const float RestingElevation = 1.83f;
        private const float DisplayDuration = 3.8f;

        [SerializeField] private Camera _camera;
        [SerializeField] private Transform _wheelHead;
        [SerializeField] private MeshFilter _shape;
        [SerializeField] private MeshCollider _clayCollider;
        [SerializeField] private MeshRenderer _clayRenderer;
        [SerializeField] private MeshRenderer _sweep;
        [SerializeField] private MeshRenderer _wheelLamp;
        [SerializeField] private LineRenderer _brushRing;
        [SerializeField] private Mesh[] _forms;
        [SerializeField] private StudioSound _sound;
        [SerializeField] private StudioHeatDisplay _heatDisplay;

        private readonly int _tideProperty = Shader.PropertyToID("_Tide");
        private readonly int _heatProperty = Shader.PropertyToID("_Heat");
        private readonly int _firedProperty = Shader.PropertyToID("_Fired");
        private readonly int _topTintProperty = Shader.PropertyToID("_TopTint");
        private readonly int _bottomTintProperty = Shader.PropertyToID("_BottomTint");
        private readonly int _baseColorProperty = Shader.PropertyToID("_BaseColor");

        private StudioSession _session;
        private IDishArtwork _art;
        private DishStand _stand;
        private StudioFrame _frame;
        private CoatingTextures _textures;
        private float _tide;
        private Material _clayMaterial;
        private Material _stageMaterial;
        private Material _lampMaterial;
        private float _renderedHeat = -1f;
        private float _renderedLamp = -1f;
        private float _cameraReveal = -1f;
        private float _cameraHeat = -1f;
        private Rect _cameraViewport;
        private Rect _cameraSafeArea;
        private Quaternion _azimuth = Quaternion.identity;
        private float _wheelRate;
        private float _displayAge;
        private float _seatAge;
        private Vector3 _shapeSeat;
        private Color _stageTop;
        private Color _stageBottom;
        private bool _isReady;

        private void Awake()
        {
            if (UnityEngine.Application.isMobilePlatform)
            {
                UnityEngine.Application.targetFrameRate = 60;
                Screen.orientation = ScreenOrientation.Portrait;
            }

            _clayMaterial = _clayRenderer.material;
            _stageMaterial = _sweep.material;
            _lampMaterial = _wheelLamp.material;
            _shapeSeat = _shape.transform.localPosition;
            _stageTop = Color.white;
            _stageBottom = Color.white;
            _stageMaterial.SetColor(_topTintProperty, _stageTop);
            _stageMaterial.SetColor(_bottomTintProperty, _stageBottom);
        }

        private void Update()
        {
            if (_isReady == false)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;

            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                _session.Apply(new StudioAction(StudioCommand.Back));
                return;
            }

            if (_frame.IsPaused || _session.Panel != StudioPanel.None)
            {
                HideBrush();
                return;
            }

            if (_frame.Phase == StudioPhase.Table || _frame.Phase == StudioPhase.Album)
            {
                UpdateStand();
                return;
            }

            float seconds = Time.deltaTime;
            UpdateWheel(seconds);
            UpdateStudioLook(seconds);
            UpdateBrush(seconds);
        }

        private void LateUpdate()
        {
            if (_isReady && _frame.Phase == StudioPhase.Table && _frame.IsPaused == false &&
                _frame.Table.IsSampleOpen == false)
            {
                _stand.UpdatePose(_frame.Table.Piece.IsComplete, _camera.transform.rotation, Time.deltaTime);
            }
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused && _session != null)
            {
                _session.Suspend();
            }
        }

        private void OnApplicationFocus(bool isFocused)
        {
            if (isFocused == false && _session != null && UnityEngine.Application.isMobilePlatform)
            {
                _session.Suspend();
            }
        }

        private void OnDestroy()
        {
            _textures?.Dispose();
            _stand?.Dispose();

            Destroy(_clayMaterial);
            Destroy(_stageMaterial);
            Destroy(_lampMaterial);
        }

        [Inject]
        public void Construct(StudioSession session, IDishArtwork art)
        {
            _session = session;
            _art = art;
        }

        public void Configure(Camera camera, Transform wheelHead, MeshFilter shape, MeshCollider clayCollider,
            MeshRenderer clayRenderer, MeshRenderer sweep, MeshRenderer wheelLamp, LineRenderer brushRing, Mesh[] forms,
            StudioSound sound)
        {
            _camera = camera;
            _wheelHead = wheelHead;
            _shape = shape;
            _clayCollider = clayCollider;
            _clayRenderer = clayRenderer;
            _sweep = sweep;
            _wheelLamp = wheelLamp;
            _brushRing = brushRing;
            _forms = forms;
            _sound = sound;
        }

        public void SetHeatDisplay(StudioHeatDisplay display)
        {
            _heatDisplay = display;
        }

        public void SetUp(int width, int height)
        {
            _textures = new CoatingTextures(_clayMaterial, width, height);
        }

        public void Render(StudioFrame frame)
        {
            if (_isReady == false || _frame.Order.Form != frame.Order.Form)
            {
                Mesh form = _forms[(int)frame.Order.Form];
                _shape.sharedMesh = form;
                _clayCollider.sharedMesh = form;
                _clayCollider.enabled = true;
                _seatAge = 0f;
            }

            if (_isReady == false || _frame.Phase != frame.Phase)
            {
                _displayAge = 0f;

                if (frame.Phase == StudioPhase.Table || frame.Phase == StudioPhase.Album)
                {
                    _sound.SetWheelMotion(0f, false);
                    HideBrush();
                }

                if (frame.Table == null)
                {
                    _stand?.Hide();
                    _clayRenderer.enabled = true;
                    _clayCollider.enabled = true;
                }
            }

            if (_isReady == false || _frame.IsPaused != frame.IsPaused)
            {
                _heatDisplay.SetPaused(frame.IsPaused);
                HideBrush();
                _isHeld = false;
                _isTurning = false;
                _isBlockedUntilRelease = TryReadPointer(out _, out bool isPressed, out _) && isPressed;
            }

            if (_isReady == false || _frame.Order != frame.Order || _frame.GlazeIndex != frame.GlazeIndex ||
                _frame.Phase != frame.Phase || _frame.IsGuideVisible != frame.IsGuideVisible)
            {
                _textures.SetPattern(frame);
            }

            _frame = frame;
            _isReady = true;

            if (frame.Phase == StudioPhase.Table && frame.Table.IsSampleOpen == false && frame.IsPaused == false)
            {
                ShowStand(frame.Table);
            }
        }

        public void UpdateCoating(GlazeCanvas coating)
        {
            _textures.Upload(coating);
        }

        private void ShowStand(TableSession table)
        {
            if (_stand == null)
            {
                _stand = new DishStand(_wheelHead.parent, _clayMaterial.GetTexture("_Microstructure"), _art);
            }

            _clayRenderer.enabled = false;
            _clayCollider.enabled = false;
            _stand.Show(table, _shapeSeat.y);
            RefreshFraming(_camera.pixelRect, Screen.safeArea);
        }

        private void UpdateStand()
        {
            if (_frame.Phase != StudioPhase.Table || _frame.Table.IsSampleOpen)
            {
                return;
            }

            if (_cameraViewport != _camera.pixelRect || _cameraSafeArea != Screen.safeArea)
            {
                RefreshFraming(_camera.pixelRect, Screen.safeArea);
            }

            float spin = 0f;

            if (_frame.Table.Piece.CanRotate())
            {
                spin = _frame.Table.Spin01;
            }

            _sound.SetWheelMotion(spin, spin > WheelSpeed.StopThreshold);
            UpdateBackdrop(Time.deltaTime, _frame.Table.Piece.Polish);
        }

        private void UpdateWheel(float seconds)
        {
            float targetRate = DisplayWheelRate;

            if (_frame.Phase == StudioPhase.Painting)
            {
                targetRate = 0f;

                if (_frame.Spin01 > WheelSpeed.StopThreshold)
                {
                    targetRate = Mathf.Lerp(MinimumWheelRate, MaximumWheelRate, _frame.Spin01);
                }
            }
            else if (_frame.Phase == StudioPhase.Firing)
            {
                targetRate = Mathf.Lerp(68f, DisplayWheelRate, _frame.Heat01);
            }

            _wheelRate = Mathf.MoveTowards(_wheelRate, targetRate, 640f * seconds);

            if (_wheelRate > 0f)
            {
                _azimuth *= Quaternion.Euler(0f, _wheelRate * seconds, 0f);
                _wheelHead.localRotation = _azimuth;
            }

            _sound.SetWheelMotion(_wheelRate / MaximumWheelRate, _frame.Phase == StudioPhase.Painting);
        }
    }
}
