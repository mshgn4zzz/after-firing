using System;
using System.Collections.Generic;
using AfterFiring.Application;
using AfterFiring.Art;
using AfterFiring.Domain;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using static AfterFiring.Presentation.StudioLayout;

namespace AfterFiring.Presentation
{
    [DisallowMultipleComponent]
    public partial class StudioView : MonoBehaviour, IStudioView, IDishArtwork
    {
        [SerializeField] private Material _swatchMaterial;
        [SerializeField] private RectTransform _safeArea;
        [SerializeField] private RectTransform _sheet;
        [SerializeField] private CanvasGroup _phaseGroup;
        [SerializeField] private StudioHeader _navigation;

        private readonly Color _ink = new Color32(24, 48, 65, 255);
        private readonly Color _paper = new Color32(255, 249, 235, 255);
        private readonly Color _clay = new Color32(255, 171, 120, 255);
        private readonly Color _secondary = new Color32(66, 79, 81, 255);
        private readonly Color _accent = new Color32(31, 90, 101, 255);
        private readonly Color _line = new Color32(50, 89, 99, 80);
        private readonly List<StudioControl> _controls = new List<StudioControl>();
        private readonly StudioCopy _copy = new StudioCopy();

        private StudioMarks _atlas;
        private Texture2D _transfers;
        private Texture2D _coin;
        private Font _buttonFont;
        private Font _displayFont;
        private Font _textFont;
        private RectTransform _orderPanel;
        private RectTransform _palette;
        private RectTransform _painting;
        private RectTransform _firing;
        private RectTransform _result;
        private StudioFrame _frame;
        private Rect _lastArea;
        private Vector2 _lastSize;
        private Tween _transition;
        private int _heatPercent = -1;
        private bool _isReady;

        public event Action<StudioAction> Requested;

        private void Awake()
        {
            _atlas = new StudioMarks();
            _transfers = Resources.Load<Texture2D>("Textures/UI/Glaze");
            _coin = Resources.Load<Texture2D>("Textures/UI/Coin");
            _buttonFont = Resources.Load<Font>("Fonts/ShantellSans-ExtraBoldBrush");
            _displayFont = Resources.Load<Font>("Fonts/Pacifico-Regular");
            _textFont = Resources.Load<Font>("Fonts/ShantellSans-DemiBoldBrush");

            if (_transfers == null || _swatchMaterial == null || _coin == null || _buttonFont == null ||
                _displayFont == null || _textFont == null)
            {
                throw new InvalidOperationException("Missing glaze textures, shader or workshop fonts.");
            }

            ConnectControl(_navigation.Shop);
            ConnectControl(_navigation.Pause);
            BuildSheet();
            FitSafeArea();
            _isReady = true;
        }

        private void OnEnable()
        {
            Canvas.preWillRenderCanvases += FitSafeArea;
        }

        private void OnDisable()
        {
            Canvas.preWillRenderCanvases -= FitSafeArea;
        }

        private void OnDestroy()
        {
            _transition?.Kill();

            foreach (StudioControl action in _controls)
            {
                action.Requested -= OnRequested;
            }

            if (_speedInput != null)
            {
                _speedInput.Requested -= OnRequested;
            }

            DisposeTable();
        }

        public void SetLayout(Material material, RectTransform safeArea, RectTransform sheet, CanvasGroup phaseGroup,
            StudioHeader navigation)
        {
            _swatchMaterial = material;
            _safeArea = safeArea;
            _sheet = sheet;
            _phaseGroup = phaseGroup;
            _navigation = navigation;
        }

        public void Render(StudioFrame frame)
        {
            if (_isReady == false)
            {
                return;
            }

            bool isNewPhase = _frame.Order != frame.Order || _frame.Phase != frame.Phase;
            bool isNewCopy = isNewPhase || _frame.IsRussian != frame.IsRussian;
            bool isNewPanel = _frame.Panel != frame.Panel;
            bool isNewBalance = _frame.Profile.Balance != frame.Profile.Balance;
            bool isNewTool = _frame.Tool != frame.Tool || _frame.Tip != frame.Tip;
            bool isNewSize = isNewCopy || isNewTool || _frame.StrokeSize != frame.StrokeSize;
            bool isNewTools = isNewCopy || isNewTool || _frame.GlazeIndex != frame.GlazeIndex ||
                _frame.IsGuideVisible != frame.IsGuideVisible || _frame.IsPainted != frame.IsPainted ||
                _frame.IsUndoAvailable != frame.IsUndoAvailable || _frame.FillsLeft != frame.FillsLeft;
            bool isNewProgress = isNewTools || _frame.Coverage.Equals(frame.Coverage) == false ||
                _frame.Strokes.IsMissed != frame.Strokes.IsMissed ||
                frame.Wish == OrderWish.FewStrokes && _frame.Strokes.Count != frame.Strokes.Count;
            bool isNewSpeed = isNewPhase || _frame.Spin01 != frame.Spin01;
            bool isStopped = _frame.Spin01 > WheelSpeed.StopThreshold && frame.Spin01 <= WheelSpeed.StopThreshold;
            _copy.IsRussian = frame.IsRussian;
            bool isNewHint = isNewCopy || isNewPanel || isNewTool ||
                _frame.IsGuideVisible != frame.IsGuideVisible || _frame.IsPainted != frame.IsPainted;
            bool isNewSpill = frame.Coverage.IsOutsideContour && _frame.Coverage.IsOutsideContour == false;
            _frame = frame;

            if (isNewSize)
            {
                RenderSizes(frame);
            }

            RenderHint(frame, isNewHint, isStopped, isNewSpill);

            if (isNewPhase)
            {
                _transition?.Kill();
                _phaseGroup.alpha = 0.62f;
                _transition = DOTween.To(ReadOpacity, SetOpacity, 1f, 0.24f);
            }

            if (isNewCopy || isNewPanel || isNewBalance)
            {
                bool isVisible = frame.IsPaused == false && frame.Phase != StudioPhase.Album;
                _phaseGroup.gameObject.SetActive(isVisible);
                _navigation.Render(frame, isVisible);
            }

            if (frame.Phase == StudioPhase.Table || frame.Phase == StudioPhase.Album)
            {
                if (isNewCopy)
                {
                    RenderPhase(frame);
                }

                RenderTable(frame, isNewCopy || isNewPanel);
                return;
            }

            if (isNewPhase && _tableRoot != null)
            {
                _tableRoot.gameObject.SetActive(false);
                _archive.ClearPreviews();
                _albumPage = -1;
            }

            if (isNewCopy)
            {
                RenderPhase(frame);
            }

            if (frame.Phase == StudioPhase.Painting)
            {
                if (isNewTools)
                {
                    RenderPainting(frame);
                }

                if (isNewProgress)
                {
                    RenderProgress(frame);
                }

                if (isNewSpeed)
                {
                    _speed.SetLevel(frame.Spin01);
                    int speed = Mathf.RoundToInt(frame.Spin01 * 100f);
                    _speedValue.text = $"{speed}%";
                }
            }
            else if (frame.Phase == StudioPhase.Firing)
            {
                RenderFiring(frame.Heat01);
            }
        }

        private float ReadOpacity()
        {
            return _phaseGroup.alpha;
        }

        private void SetOpacity(float opacity)
        {
            _phaseGroup.alpha = opacity;
        }

        private void RenderPhase(StudioFrame frame)
        {
            bool isCover = frame.Phase == StudioPhase.Cover;
            bool isPainting = frame.Phase == StudioPhase.Painting;
            bool isDishes = frame.Phase == StudioPhase.Table || frame.Phase == StudioPhase.Album;
            bool isOrderVisible = isCover == false && isDishes == false && (isPainting || frame.IsFree == false);
            _orderPanel.gameObject.SetActive(isOrderVisible);
            _palette.gameObject.SetActive(isPainting);
            _painting.gameObject.SetActive(isPainting);
            _firing.gameObject.SetActive(frame.Phase == StudioPhase.Firing);
            _result.gameObject.SetActive(frame.Phase == StudioPhase.Result);

            if (isCover || isDishes)
            {
                return;
            }

            GlazeOrder order = frame.Order;
            int number = frame.Profile.AcceptedOrders + 1;
            string form = _copy.GetForm(order.Form);
            _orderCounter.text = _copy.Pick($"Заказ {number}  ·  {form}", $"Order {number}  ·  {form}");
            _orderTitle.text = _copy.GetTitle(order.Motif);
            _brief.text = "";
            _sketch.SetOrder(order, frame.IsFree);
            _guide.SetVisible(isPainting && frame.IsFree == false);
            _nextForm.SetVisible(isPainting && frame.IsFree && frame.IsPainted == false);
            _swap.SetVisible(isPainting && frame.IsFree && frame.IsPainted);

            if (frame.IsFree)
            {
                _orderCounter.text = _copy.Pick("Свободная роспись", "Free painting");
                _orderTitle.text = form;
                _swap.Label.text = _copy.Pick("Сменить цвета", "Swap colours");
                _nextForm.Label.text = _copy.Pick("Сменить форму", "Change shape");
            }

            if (frame.Phase == StudioPhase.Result)
            {
                RenderResult(frame);
            }

            _heatTitle.text = _copy.Pick("В печи", "In the kiln");
            _speedTitle.text = _copy.Pick("Скорость", "Speed");
            _clear.Label.text = _copy.Pick("Смыть", "Wash");
            _undo.Label.text = _copy.Pick("Отмена", "Undo");
            _fire.Label.text = _copy.Pick("Обжечь", "Fire clay");

            for (int channel = 0; channel < _chips.Length; channel++)
            {
                Pigment pigment = order.GetPigment(channel);
                _chips[channel].color = GlazePalette.GetColor(pigment);
                _chipNames[channel].text = _copy.GetPigment(pigment);
            }
        }

        private void RenderPainting(StudioFrame frame)
        {
            for (int i = 0; i < _tools.Length; i++)
            {
                Color ink = _paper;
                bool isSelected = i == (int)frame.Tool;
                BrushTip tip = BrushTip.Standard;

                if (isSelected)
                {
                    ink = _clay;
                    tip = frame.Tip;
                }

                _tools[i].Label.text = _copy.GetToolName((PaintTool)i, tip);
                _tools[i].SetColors(Color.clear, ink);
                _toolMarks[i].color = ink;
                _toolLines[i].gameObject.SetActive(isSelected);
                _toolLines[i].color = GlazePalette.GetColor(frame.Order.GetPigment(frame.GlazeIndex));
            }

            _tools[(int)PaintTool.Stencil].SetVisible(frame.IsFree == false);
            _tools[(int)PaintTool.Detail].SetVisible(frame.IsFree);
            _tools[(int)PaintTool.Stamp].SetVisible(frame.IsFree);
            StudioButton fill = _tools[(int)PaintTool.Fill];
            fill.SetVisible(frame.IsFree == false);
            fill.SetAvailable(frame.FillsLeft > 0);
            _fillCount.text = frame.FillsLeft.ToString();
            _clear.SetAvailable(frame.IsPainted);
            _fire.SetAvailable(frame.IsPainted, 0.72f);

            if (frame.IsPainted)
            {
                _fire.SetColors(_clay, _ink);
            }
            else
            {
                _fire.SetColors(new Color32(231, 211, 183, 255), _ink);
            }

            _undo.SetAvailable(frame.IsUndoAvailable);
            _nextForm.SetVisible(frame.IsFree && frame.IsPainted == false);
            _swap.SetVisible(frame.IsFree && frame.IsPainted);
            _guide.Label.text = _copy.Pick("Показать узор", "Show pattern");

            if (frame.IsGuideVisible)
            {
                _guide.Label.text = _copy.Pick("Скрыть узор", "Hide pattern");
            }
        }

        private void RenderProgress(StudioFrame frame)
        {
            int required = 0;
            int complete = 0;

            for (int channel = 0; channel < _chips.Length; channel++)
            {
                bool isSelected = channel == frame.GlazeIndex && frame.Tool != PaintTool.Sponge;
                bool isRequired = frame.IsFree == false && frame.Order.GetArea(channel) > 0;
                int percent = frame.Coverage.GetPercent(channel);
                _chips[channel].SetSelected(isSelected);
                _rings[channel].SetState(isRequired && percent < 100, isSelected, percent);
                _checks[channel].gameObject.SetActive(isRequired && percent == 100);
                _chipNames[channel].gameObject.SetActive(isSelected);

                if (isRequired)
                {
                    required++;
                    complete += percent;
                }
            }

            if (required > 0)
            {
                int percent = complete / required;
                _brief.text = "";

                if (percent > 0)
                {
                    _brief.text = _copy.Pick($"Готово на {percent}%", $"{percent}% painted");
                }

                if (frame.Wish != OrderWish.None && frame.Strokes.IsMissed == false)
                {
                    if (percent > 0)
                    {
                        _brief.text += "\n";
                    }

                    _brief.text += _copy.GetWish(frame.Wish, frame.Strokes.Count);
                }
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

            string label = _copy.Pick("Печь нагревается", "Heating up");

            if (heat >= 0.75f)
            {
                label = _copy.Pick("Цвет проступает", "Colours emerge");
            }
            else if (heat >= 0.37f)
            {
                label = _copy.Pick("Глазурь плавится", "Glaze melts");
            }

            _heatLabel.text = label;
        }

        private void RenderResult(StudioFrame frame)
        {
            _resultTitle.text = _copy.Pick("Сходство", "Match");
            _retry.Label.text = _copy.Pick("Ещё раз", "Try again");
            _next.SetAction(StudioCommand.Next);
            _next.Label.text = _copy.Pick("Сдать заказ", "Deliver");
            _stayOnWheel.SetVisible(false);
            _retry.SetBounds(32f, 238f, 244f, 108f);
            _next.SetBounds(282f, 238f, 406f, 122f);
            Position(_next.Label.rectTransform, 8f, 0f, 390f, 105f);
            _rewardCoin.gameObject.SetActive(frame.IsFree == false);
            _metrics.gameObject.SetActive(frame.IsFree == false);
            _resultNote.gameObject.SetActive(frame.IsFree == false);
            _resultNumber.gameObject.SetActive(frame.IsFree == false);

            if (frame.IsFree)
            {
                _result.sizeDelta = new Vector2(PageWidth, 268f);
                _resultTitle.text = _copy.GetForm(frame.Order.Form);
                _reward.text = _copy.Pick("Готово!", "Done!");
                Position(_reward.rectTransform, 356f, 0f, 316f, 86f);
                _retry.SetTop(116f);
                _next.SetTop(116f);
                _next.Label.text = _copy.Pick("Другая форма", "Next shape");
                return;
            }

            _result.sizeDelta = new Vector2(PageWidth, 368f);

            if (frame.FeaturedTechnique != DishTechnique.None)
            {
                _retry.SetBounds(18f, 238f, 166f, 108f);
                _stayOnWheel.SetVisible(true);
                int next = frame.Profile.AcceptedOrders + 2;
                _stayOnWheel.Label.text = _copy.Pick($"Заказ {next}", $"Order {next}");
                _next.SetAction(StudioCommand.DeliverAndStartDish);
                _next.SetBounds(390f, 238f, 306f, 122f);
                Position(_next.Label.rectTransform, 29f, 20f, 248f, 61f);
                _next.Label.resizeTextMinSize = 20;
                _next.Label.text = _copy.GetTechnique(frame.FeaturedTechnique) + " →";
            }

            Position(_reward.rectTransform, 492f, 0f, 130f, 86f);
            GlazeResult result = frame.Result;
            _resultNumber.text = $"{result.Score}%";
            _metricNames[0].text = _copy.Pick("Покрытие", "Coverage");
            _metricNames[1].text = _copy.Pick("Цвета", "Colours");
            _metricNames[2].text = _copy.Pick("В контуре", "Precision");
            _reward.text = "+" + StudioCopy.FormatCoins(frame.Reward);
            SetMetric(0, result.Coverage01);
            SetMetric(1, result.Color01);
            SetMetric(2, result.Precision01);
            _resultNote.text = _copy.GetAdvice(result);

            if (frame.WishBonus > 0)
            {
                _resultNote.text = _copy.GetWishResult(frame.Profile.CompletedWishes, frame.WishBonus);
            }
            else if (result.Score >= UpgradeShop.StreakTarget)
            {
                int extra = UpgradeShop.GetStreakBonus(result.Score, frame.Profile.Streak);

                if (extra > 0)
                {
                    _resultNote.text = _copy.Pick($"Бонус за серию  +{extra}", $"Streak bonus  +{extra}");
                }
                else
                {
                    _resultNote.text = _copy.Pick("Бонус за 90% в следующем заказе",
                        "Score 90% on the next order for a bonus");
                }
            }
        }

        private void SetMetric(int index, float value)
        {
            int percent = Mathf.RoundToInt(value * 100f);
            _meterNumbers[index].text = $"{percent}%";
        }

        private void FitSafeArea()
        {
            if (TryFit(_safeArea, _sheet, ref _lastArea, ref _lastSize) == false)
            {
                return;
            }

            FitTable();
        }

        private void ConnectControl(StudioControl control)
        {
            _controls.Add(control);
            control.Requested += OnRequested;
        }

        private void OnRequested(StudioAction action)
        {
            if (TryUseGallery(action))
            {
                return;
            }

            Requested?.Invoke(action);
        }
    }
}
