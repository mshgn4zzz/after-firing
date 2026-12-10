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
        private MaterialPropertyBlock _clayProperties;
        private MaterialPropertyBlock _stageProperties;
        private MaterialPropertyBlock _lampProperties;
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
            _clayProperties = new MaterialPropertyBlock();
            _stageProperties = new MaterialPropertyBlock();
            _lampProperties = new MaterialPropertyBlock();
            _shapeSeat = _shape.transform.localPosition;
            _stageTop = PaletteTop(0);
            _stageBottom = PaletteBottom(0);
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
            _clayProperties.SetTexture(_coatingProperty, _coating);
            _clayRenderer.SetPropertyBlock(_clayProperties);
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
            _azimuth *= Quaternion.Euler(0f, _wheelRate * seconds, 0f);
            _wheelHead.localRotation = _azimuth;
            _sound.SetWheelMotion(_wheelRate / MaximumWheelRate, _frame.Phase == StudioPhase.Painting);
        }

        private void UpdateStudioLook(float seconds)
        {
            _displayAge += seconds;
            _seatAge = Mathf.Min(0.45f, _seatAge + seconds);
            bool isFired = _frame.Phase == StudioPhase.Result || _frame.Phase == StudioPhase.Complete;
            bool isHeating = _frame.Phase == StudioPhase.Firing;
            float heat = 0f;
            float firingTint = 0f;
            if (isHeating)
            {
                heat = _frame.Heat01;
                firingTint = Mathf.Sin(heat * Mathf.PI);
            }
            else if (isFired)
            {
                heat = 1f;
            }

            float fired = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.52f, 0.97f, heat));
            _clayProperties.SetFloat(_heatProperty, heat);
            _clayProperties.SetFloat(_firedProperty, fired);
            _clayRenderer.SetPropertyBlock(_clayProperties);

            Color hue = new Color32(246, 165, 109, 255);
            Color top = Color.Lerp(PaletteTop(_frame.OrderIndex), hue, firingTint * 0.52f);
            Color bottom = Color.Lerp(PaletteBottom(_frame.OrderIndex), hue, firingTint * 0.25f);
            float fade = 1f - Mathf.Exp(-seconds * 4f);
            _stageTop = Color.Lerp(_stageTop, top, fade);
            _stageBottom = Color.Lerp(_stageBottom, bottom, fade);
            _stageProperties.SetColor(_topTintProperty, _stageTop);
            _stageProperties.SetColor(_bottomTintProperty, _stageBottom);
            _sweep.SetPropertyBlock(_stageProperties);
            _lampProperties.SetColor(_baseColorProperty, Color.Lerp(new Color32(243, 211, 140, 255), hue, firingTint));
            _wheelLamp.SetPropertyBlock(_lampProperties);
            UpdateCamera(isFired, isHeating);
        }

        private void UpdateCamera(bool isFired, bool isHeating)
        {
            float reveal = 0f;
            if (isFired)
            {
                reveal = Mathf.SmoothStep(0f, 1f, _displayAge / DisplayDuration);
            }

            float warmIn = 0f;
            if (isHeating)
            {
                warmIn = Mathf.Sin(_frame.Heat01 * Mathf.PI) * 0.13f;
            }

            Vector3 offset = new Vector3(0f, RestingElevation + reveal * 0.34f, -RestingDistance);
            Vector3 focus = new Vector3(0f, FocusHeight, 0f);
            _camera.transform.position = focus + Quaternion.Euler(0f, -27f * reveal, 0f) * offset;
            _camera.transform.LookAt(focus);
            _camera.orthographicSize = 1.92f - warmIn - 0.18f * reveal;
            float settle = 1f - Mathf.SmoothStep(0f, 1f, _seatAge / 0.45f);
            _shape.transform.localPosition = _shapeSeat + Vector3.up * (settle * settle * 0.085f);
        }

        private static Color PaletteTop(int order)
        {
            switch (order)
            {
                case 1:
                    return new Color32(241, 220, 150, 255);

                case 2:
                    return new Color32(186, 168, 218, 255);

                default:
                    return new Color32(196, 177, 225, 255);
            }
        }

        private static Color PaletteBottom(int order)
        {
            switch (order)
            {
                case 1:
                    return new Color32(251, 234, 181, 255);

                case 2:
                    return new Color32(225, 205, 235, 255);

                default:
                    return new Color32(239, 211, 221, 255);
            }
        }
    }
}
