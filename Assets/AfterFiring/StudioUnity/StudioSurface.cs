using AfterFiring.Application;
using AfterFiring.Domain;
using UnityEngine;
using VContainer;

namespace AfterFiring.StudioUnity
{
    [DisallowMultipleComponent]
    public partial class StudioSurface : MonoBehaviour, IStudioSurface
    {
        private const float MaximumWheelRate = 298f;
        private const float MinimumWheelRate = 43f;
        private const float DisplayWheelRate = 28f;
        private const float FocusHeight = 1.27f;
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

        private readonly int _coatingProperty = Shader.PropertyToID("_Coating");
        private readonly int _heatProperty = Shader.PropertyToID("_Heat");
        private readonly int _firedProperty = Shader.PropertyToID("_Fired");
        private readonly int _topTintProperty = Shader.PropertyToID("_TopTint");
        private readonly int _bottomTintProperty = Shader.PropertyToID("_BottomTint");
        private readonly int _baseColorProperty = Shader.PropertyToID("_BaseColor");

        private StudioSession _session;
        private StudioFrame _frame;
        private Texture2D _coating;
        private byte[] _pixels;
        private Material _clayMaterial;
        private Material _stageMaterial;
        private Material _lampMaterial;
        private float _renderedHeat = -1f;
        private float _renderedLamp = -1f;
        private float _cameraReveal = -1f;
        private float _cameraHeat = -1f;
        private Quaternion _azimuth = Quaternion.identity;
        private float _wheelRate;
        private float _displayAge;
        private float _seatAge;
        private Vector3 _shapeSeat;
        private Color _stageTop;
        private Color _stageBottom;
        private bool _hasFrame;

        private void Awake()
        {
            _clayMaterial = _clayRenderer.material;
            _stageMaterial = _sweep.material;
            _lampMaterial = _wheelLamp.material;
            _shapeSeat = _shape.transform.localPosition;
            _stageTop = PaletteTop(0);
            _stageBottom = PaletteBottom(0);
            _stageMaterial.SetColor(_topTintProperty, _stageTop);
            _stageMaterial.SetColor(_bottomTintProperty, _stageBottom);
        }

        private void Update()
        {
            if (_hasFrame == false)
            {
                return;
            }

            float seconds = Time.deltaTime;
            UpdateWheel(seconds);
            UpdateStudioLook(seconds);
            UpdateBrush(seconds);
        }

        private void OnDestroy()
        {
            if (_coating != null)
            {
                Destroy(_coating);
            }

            Destroy(_clayMaterial);
            Destroy(_stageMaterial);
            Destroy(_lampMaterial);
        }

        [Inject]
        public void Construct(StudioSession session)
        {
            _session = session;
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
            _coating = new Texture2D(width, height, TextureFormat.RGB24, false, true);
            _coating.name = "Glaze thickness";
            _coating.wrapModeU = TextureWrapMode.Repeat;
            _coating.wrapModeV = TextureWrapMode.Clamp;
            _coating.filterMode = FilterMode.Bilinear;
            _pixels = new byte[width * height * 3];
            _coating.LoadRawTextureData(_pixels);
            _coating.Apply(false);
            _clayMaterial.SetTexture(_coatingProperty, _coating);
        }

        public void Render(StudioFrame frame)
        {
            if (_hasFrame == false || _frame.Order.Form != frame.Order.Form)
            {
                Mesh form = _forms[(int)frame.Order.Form];
                _shape.sharedMesh = form;
                _clayCollider.sharedMesh = form;
                _clayCollider.enabled = true;
                _seatAge = 0f;
            }

            if (_hasFrame == false || _frame.Phase != frame.Phase)
            {
                _displayAge = 0f;
            }

            _frame = frame;
            _hasFrame = true;
        }

        public void UpdateCoating(GlazeCanvas coating)
        {
            coating.CopyPacked(_pixels);
            _coating.LoadRawTextureData(_pixels);
            _coating.Apply(false);
        }

        private void UpdateWheel(float seconds)
        {
            float targetRate = DisplayWheelRate;
            if (_frame.Phase == StudioPhase.Painting)
            {
                targetRate = 0f;
                if (_frame.Spin01 > 0.002f)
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
