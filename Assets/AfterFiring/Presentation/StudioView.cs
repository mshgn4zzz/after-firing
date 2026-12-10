using System;
using System.Collections.Generic;
using AfterFiring.Application;
using AfterFiring.Domain;
using UnityEngine;

namespace AfterFiring.Presentation
{
    [DisallowMultipleComponent]
    public partial class StudioView : MonoBehaviour, IStudioView
    {
        private const float PageWidth = 1280f;
        private const float PageHeight = 720f;
        private const float TransitionSeconds = 0.30f;
        private const float MeterWidth = 197f;

        private readonly Color _ink = new Color32(54, 35, 57, 255);
        private readonly Color _secondary = new Color32(102, 75, 100, 255);
        private readonly Color _accent = new Color32(101, 63, 117, 255);
        private readonly Color _enamelText = new Color32(255, 246, 233, 255);
        private readonly Color _line = new Color32(120, 83, 123, 80);
        private readonly List<StudioControl> _controls = new List<StudioControl>();
        private readonly GlazeChip[] _chips = new GlazeChip[3];
        private readonly RectTransform[] _meterBars = new RectTransform[3];
        private readonly UnityEngine.UI.Text[] _meterNumbers = new UnityEngine.UI.Text[3];

        private Texture2D _transfers;
        private Font _displayFont;
        private Font _textFont;
        private RectTransform _safeArea;
        private RectTransform _sheet;
        private RectTransform _cover;
        private RectTransform _orderPanel;
        private RectTransform _palette;
        private RectTransform _painting;
        private RectTransform _firing;
        private RectTransform _result;
        private CanvasGroup _phaseGroup;
        private OrderSketch _sketch;
        private StudioRange _speed;
        private StudioControl _clear;
        private StudioControl _fire;
        private EnamelPlate _fireFace;
        private UnityEngine.UI.Text _title;
        private UnityEngine.UI.Text _lead;
        private UnityEngine.UI.Text _beginText;
        private UnityEngine.UI.Text _orderCounter;
        private UnityEngine.UI.Text _orderTitle;
        private UnityEngine.UI.Text _brief;
        private UnityEngine.UI.Text _glazeHint;
        private UnityEngine.UI.Text _speedValue;
        private UnityEngine.UI.Text _heatLabel;
        private UnityEngine.UI.Text _resultNumber;
        private UnityEngine.UI.Text _resultNote;
        private UnityEngine.UI.Text _nextText;
        private UnityEngine.UI.Text _heatValue;
        private KilnDial _heatDial;
        private StudioFrame _frame;
        private Rect _lastArea;
        private Vector2 _lastSize;
        private float _transitionAge;
        private int _heatPercent = -1;
        private bool _isReady;
        private bool _hasFrame;

        public event Action<StudioAction> Requested;

        private void Awake()
        {
            _transfers = Resources.Load<Texture2D>("AfterFiringHud/WorkshopTransfers");
            _displayFont = Resources.Load<Font>("AfterFiringFonts/CormorantGaramond-SemiBold");
            _textFont = Resources.Load<Font>("AfterFiringFonts/GolosText-Medium");
            if (_transfers == null || _displayFont == null || _textFont == null)
            {
                Debug.LogError("After Firing requires the sample atlas and two HUD fonts.", this);
                return;
            }

            BuildSheet();
            FitSafeArea();
            _isReady = true;
        }

        private void Update()
        {
            if (_isReady == false)
            {
                return;
            }

            FitSafeArea();
            if (_transitionAge >= TransitionSeconds)
            {
                return;
            }

            _transitionAge = Mathf.Min(TransitionSeconds, _transitionAge + Time.deltaTime);
            float easing = Mathf.SmoothStep(0f, 1f, _transitionAge / TransitionSeconds);
            _phaseGroup.alpha = Mathf.Lerp(0.67f, 1f, easing);
            _phaseGroup.transform.localPosition = new Vector3(0f, -6f * (1f - easing), 0f);
        }

        private void OnDestroy()
        {
            foreach (StudioControl action in _controls)
            {
                action.Requested -= OnRequested;
            }

            if (_speed != null)
            {
                _speed.Requested -= OnRequested;
            }
        }

        public void Render(StudioFrame frame)
        {
            if (_isReady == false)
            {
                return;
            }

            bool isNewPhase = _hasFrame == false || _frame.Phase != frame.Phase;
            bool isNewOrder = _hasFrame == false || _frame.OrderIndex != frame.OrderIndex;
            bool isNewSelection = _hasFrame == false || _frame.GlazeIndex != frame.GlazeIndex;
            bool isNewCoating = _hasFrame == false || _frame.IsPainted != frame.IsPainted;
            bool isNewSpeed = _hasFrame == false || _frame.Spin01 != frame.Spin01;
            _frame = frame;
            _hasFrame = true;

            if (isNewPhase || isNewOrder)
            {
                _transitionAge = 0f;
                RenderPhase(frame);
            }

            switch (frame.Phase)
            {
                case StudioPhase.Painting:
                    RenderPainting(frame, isNewPhase || isNewSelection,
                        isNewPhase || isNewCoating, isNewPhase || isNewSpeed);
                    break;

                case StudioPhase.Firing:
                    RenderFiring(frame.Heat01);
                    break;
            }
        }

        private void RenderPhase(StudioFrame frame)
        {
            bool isCover = frame.Phase == StudioPhase.Cover || frame.Phase == StudioPhase.Complete;
            _cover.gameObject.SetActive(isCover);
            _orderPanel.gameObject.SetActive(isCover == false);
            _palette.gameObject.SetActive(frame.Phase == StudioPhase.Painting);
            _painting.gameObject.SetActive(frame.Phase == StudioPhase.Painting);
            _firing.gameObject.SetActive(frame.Phase == StudioPhase.Firing);
            _result.gameObject.SetActive(frame.Phase == StudioPhase.Result);

            if (isCover)
            {
                RenderCover(frame);
                return;
            }

            GlazeOrder order = frame.Order;
            _orderCounter.text = $"Заказ {frame.OrderIndex + 1} из {frame.OrderCount}";
            int titleSize = 43;
            if (order.Form == VesselForm.Vase)
            {
                titleSize = 36;
            }

            _orderTitle.fontSize = titleSize;
            _orderTitle.resizeTextMinSize = Mathf.FloorToInt(titleSize * 0.81f);
            _orderTitle.resizeTextMaxSize = titleSize;
            _orderTitle.text = order.Title;
            _brief.text = order.Brief;
            _sketch.SetOrder(order);
            _glazeHint.text = $"Для заказа: {GlazePalette.GetName(order.FirstGlaze).ToLowerInvariant()} и " +
                GlazePalette.GetName(order.SecondGlaze).ToLowerInvariant();

            if (frame.Phase == StudioPhase.Result)
            {
                RenderResult(frame);
            }
        }

        private void RenderCover(StudioFrame frame)
        {
            if (frame.Phase == StudioPhase.Complete)
            {
                _title.text = "Серия\nготова";
                _lead.text = $"Обожжено {frame.CompletedCount} из {frame.OrderCount}. " +
                    "Можно снова взять первый заказ и попробовать другой слой.";
                _beginText.text = "Новая серия";
                return;
            }

            _title.text = "После\nобжига";
            _lead.text = "Распишите глину на круге и посмотрите, как глазурь меняется в печи.";
            _beginText.text = "Первый заказ";
            if (frame.CompletedCount >= frame.OrderCount)
            {
                _beginText.text = "Новая серия";
            }
            else if (frame.CompletedCount > 0)
            {
                _lead.text = $"Принято заказов: {frame.CompletedCount} из {frame.OrderCount}.";
                _beginText.text = "Продолжить серию";
            }
        }

        private void RenderPainting(StudioFrame frame, bool isNewSelection, bool isNewCoating, bool isNewSpeed)
        {
            if (isNewSelection)
            {
                for (int glaze = 0; glaze < _chips.Length; glaze++)
                {
                    _chips[glaze].SetSelected(glaze == frame.GlazeIndex);
                }
            }

            if (isNewCoating)
            {
                _fire.SetAvailable(frame.IsPainted);
                _clear.gameObject.SetActive(frame.IsPainted);
                _fireFace.color = Color.white;
                if (frame.IsPainted == false)
                {
                    _fireFace.color = new Color32(178, 153, 183, 199);
                }
            }

            if (isNewSpeed)
            {
                _speed.SetValue(frame.Spin01);
                _speedValue.text = $"{Mathf.RoundToInt(frame.Spin01 * 100f)}%";
            }
        }

        private void RenderFiring(float heat)
        {
            int percent = Mathf.RoundToInt(Mathf.Clamp01(heat) * 100f);
            if (percent != _heatPercent)
            {
                _heatPercent = percent;
                _heatValue.text = $"{percent}%";
                _heatDial.SetLevel(percent / 100f);
            }

            string label = "Печь набирает жар";
            if (heat >= 0.37f)
            {
                label = "Глазурь плавится";
            }

            if (heat >= 0.75f)
            {
                label = "Цвет проступает";
            }

            if (_heatLabel.text != label)
            {
                _heatLabel.text = label;
            }
        }

        private void RenderResult(StudioFrame frame)
        {
            GlazeResult result = frame.Result;
            _resultNumber.text = result.Score.ToString();
            SetMetric(0, result.Band01);
            SetMetric(1, result.Rim01);
            SetMetric(2, result.Mix01);
            _resultNote.text = "Глазурь легла без заметных подтёков.";
            if (result.Runs01 > 0.08f)
            {
                _resultNote.text = "Подтёки видны там, где слой был толще.";
            }

            _nextText.text = "Следующий заказ";
            if (frame.OrderIndex + 1 == frame.OrderCount)
            {
                _nextText.text = "Завершить серию";
            }
        }

        private void SetMetric(int index, float value)
        {
            float width = MeterWidth * Mathf.Clamp01(value);
            _meterBars[index].SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            _meterNumbers[index].text = $"{Mathf.RoundToInt(value * 100f)}%";
        }

        private void FitSafeArea()
        {
            Rect area = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0 || area.width <= 0f || area.height <= 0f)
            {
                return;
            }

            if (area != _lastArea)
            {
                _lastArea = area;
                _safeArea.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
                _safeArea.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
                _safeArea.offsetMin = Vector2.zero;
                _safeArea.offsetMax = Vector2.zero;
            }

            Vector2 size = _safeArea.rect.size;
            if (size == _lastSize || size.x <= 0f || size.y <= 0f)
            {
                return;
            }

            _lastSize = size;
            float scale = Mathf.Min(size.x / PageWidth, size.y / PageHeight);
            _sheet.sizeDelta = new Vector2(size.x / scale, PageHeight);
            _sheet.localScale = Vector3.one * scale;
        }

        private void ConnectControl(StudioControl control)
        {
            _controls.Add(control);
            control.Requested += OnRequested;
        }

        private void OnRequested(StudioAction action)
        {
            Requested?.Invoke(action);
        }
    }
}
