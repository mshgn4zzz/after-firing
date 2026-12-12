using System;
using AfterFiring.Domain;

namespace AfterFiring.Application
{
    public partial class StudioSession
    {
        public const int CanvasWidth = 384;
        public const int CanvasHeight = 192;
        public const float FiringSeconds = 6f;

        private const int DishInterval = 2;
        private const float InitialSpin = 0.34f;
        private const float MeltingHeat = 0.60f;
        private const float ProgressInterval = 0.22f;

        private readonly IStudioProgress _progress;
        private readonly OrderBook _book = new OrderBook();
        private readonly GlazeKiln _kiln = new GlazeKiln();
        private readonly StrokeHistory _history = new StrokeHistory();

        private StudioProfile _profile;
        private float _firingAge;
        private float _duration = FiringSeconds;
        private GlazeOrder _firstPalette;
        private GlazeOrder _otherPalette;
        private GlazeOrder _earnedPalette;
        private int _freeIndex;
        private int _featuredSet = -1;
        private StrokeRecord _record;
        private int _measuredVersion = -1;
        private float _progressAge;
        private bool _isMelted;
        private bool _isDrawing;
        private bool _isStrokeSaved;
        private bool _isSettingsDirty;

        public StudioSession(IStudioProgress progress)
        {
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }

            _progress = progress;
            _profile = _progress.Load();
            _profile.Normalize();
            Catalogue.Normalize(ref _profile);
            Order = CreateCommission();
        }

        public GlazeCanvas Coating { get; } = new GlazeCanvas(CanvasWidth, CanvasHeight);
        public GlazeOrder Order { get; private set; }
        public StudioPhase Phase { get; private set; }
        public StudioPanel Panel { get; private set; }
        public PaintTool Tool { get; private set; }
        public int GlazeIndex { get; private set; }
        public float Spin01 { get; private set; } = InitialSpin;
        public bool IsFree { get; private set; }
        public bool IsGuideVisible { get; private set; } = true;
        public GlazeResult CurrentResult { get; private set; }
        public int Reward { get; private set; }
        public OrderWish Wish { get; private set; }
        public StrokeRecord Record => _record;
        public int WishBonus { get; private set; }
        public PigmentCoverage Coverage { get; private set; }
        public int Version { get; private set; }
        public int EffectsPreview { get; private set; }
        public TouchCue Cue { get; private set; }
        public int TouchSequence { get; private set; }

        public StudioFrame GetFrame()
        {
            return new StudioFrame(this, _profile, _firingAge / _duration, _history.Count);
        }

        public int GetFillsLeft()
        {
            return UpgradeShop.FirstFill + _profile.Fill - _record.Fills;
        }

        public bool Paint(float u, float v, float seconds)
        {
            if (Phase != StudioPhase.Painting || Panel != StudioPanel.None || float.IsFinite(u) == false ||
                float.IsFinite(v) == false || v < 0f || v > 1f || float.IsFinite(seconds) == false || seconds <= 0f)
            {
                BreakContact();
                return false;
            }

            bool isTap = Tool == PaintTool.Fill || Tool == PaintTool.Stamp;

            if ((isTap && _isStrokeSaved) || (Tool == PaintTool.Fill && GetFillsLeft() == 0))
            {
                return false;
            }

            if (_isDrawing == false)
            {
                _history.Capture(Coating, _record);
                _isDrawing = true;
            }

            bool isPainted = Coating.IsPainted();

            if (PaintWithTip(u, v, seconds) == false)
            {
                return false;
            }

            if (_isStrokeSaved == false)
            {
                _history.Commit(_profile.Undo);
                _record.RecordStroke(this);
                _isStrokeSaved = true;

                if (isTap)
                {
                    Signal(TouchCue.Join);
                }
                else
                {
                    Signal(TouchCue.Glaze);
                }

                Version++;
            }
            else if (isPainted != Coating.IsPainted())
            {
                Version++;
            }

            return true;
        }

        public float GetBrushScale()
        {
            switch (Tip)
            {
                case BrushTip.Marble:
                    return 0.85f;

                case BrushTip.Ribbon:
                    return 0.39f;

                case BrushTip.Scribe:
                    return ScribeScale;
            }

            switch (Tool)
            {
                case PaintTool.Brush:
                case PaintTool.Sponge:
                    return GlazeCanvas.GetStrokeScale(GetBrushSize());

                case PaintTool.Stencil:
                    return GetStencilScale();

                case PaintTool.Detail:
                    return 0.4f;

                default:
                    return 1f;
            }
        }

        public void EndStroke()
        {
            BreakContact();

            if (_isStrokeSaved)
            {
                RefreshProgress();
            }

            if (Tool == PaintTool.Fill && GetFillsLeft() == 0)
            {
                Tool = PaintTool.Stencil;
                Version++;
            }

            _isDrawing = false;
            _isStrokeSaved = false;
        }

        public bool Tick(float seconds)
        {
            if (Panel != StudioPanel.None || float.IsFinite(seconds) == false || seconds <= 0f)
            {
                return false;
            }

            if (Phase == StudioPhase.Table)
            {
                return TickTable(seconds);
            }

            if (Phase == StudioPhase.Painting && _isStrokeSaved && IsFree == false)
            {
                _progressAge += seconds;

                if (_progressAge >= ProgressInterval)
                {
                    return RefreshProgress();
                }
            }

            if (Phase != StudioPhase.Firing)
            {
                return false;
            }

            _firingAge = Math.Min(_duration, _firingAge + seconds);

            if (_isMelted == false && _firingAge >= _duration * MeltingHeat)
            {
                CurrentResult = _kiln.Fire(Coating, Order);
                _isMelted = true;
            }

            if (_firingAge >= _duration)
            {
                Phase = StudioPhase.Result;
                Signal(TouchCue.Fired);

                if (IsFree == false)
                {
                    if (Wish != OrderWish.None && _record.Count > 0 && _record.IsMissed == false &&
                        CurrentResult.Score >= OrderBonus.TargetScore)
                    {
                        WishBonus = OrderBonus.Reward;
                    }

                    OfferNextDish();
                    Reward = UpgradeShop.GetReward(CurrentResult.Score, _profile.Display)
                        + UpgradeShop.GetStreakBonus(CurrentResult.Score, _profile.Streak) + WishBonus;
                }
            }

            Version++;
            return true;
        }

        public void SaveSettings()
        {
            if (Table != null && Table.IsDirty && Table.Piece.IsComplete == false)
            {
                StoreDraft(false);
                _isSettingsDirty = true;
            }

            if (_isSettingsDirty)
            {
                _progress.Save(_profile);
                _isSettingsDirty = false;
            }
        }

        private static int GetNext(int index)
        {
            if (index >= int.MaxValue - 1)
            {
                return 0;
            }

            return index + 1;
        }

        private void Signal(TouchCue cue)
        {
            Cue = cue;
            TouchSequence++;
        }

        private bool RefreshProgress()
        {
            _progressAge = 0f;

            if (IsFree || Phase != StudioPhase.Painting || _measuredVersion == Coating.Version)
            {
                return false;
            }

            _measuredVersion = Coating.Version;
            PigmentCoverage coverage = GlazeAssessment.MeasurePigments(Coating, Order);

            if (coverage.Equals(Coverage))
            {
                return false;
            }

            Coverage = coverage;
            Version++;
            return true;
        }

        private GlazeOrder CreateCommission()
        {
            return _book.Create(_profile.AcceptedOrders, OrderBonus.GetUnlockedCount(_profile.CompletedWishes));
        }

        private void SwapPalette()
        {
            if (_otherPalette == null)
            {
                _firstPalette = Order;
                _otherPalette = _book.CreateAlternate(Order);
            }

            int unlocked = OrderBonus.GetUnlockedCount(_profile.CompletedWishes);

            if (Order == _firstPalette)
            {
                Order = _otherPalette;
            }
            else if (Order == _otherPalette && unlocked > 0)
            {
                if (_earnedPalette == null)
                {
                    _earnedPalette = _book.CreateBonusPalette(_firstPalette, unlocked);
                }

                Order = _earnedPalette;
            }
            else
            {
                Order = _firstPalette;
            }
        }

        private void BeginOrder(GlazeOrder order)
        {
            if (Order != order)
            {
                _firstPalette = null;
                _otherPalette = null;
                _earnedPalette = null;
            }

            _featuredSet = -1;
            FeaturedTechnique = DishTechnique.None;
            Order = order;
            GlazeIndex = 0;
            Spin01 = InitialSpin;
            _firingAge = 0f;
            _record = default;
            _isMelted = false;
            CurrentResult = default;
            Coverage = default;
            Reward = 0;
            WishBonus = 0;
            Wish = OrderBonus.GetWish(_profile.AcceptedOrders);
            Coating.Clear();
            _history.Reset();
            IsGuideVisible = IsFree == false;
            Tool = PaintTool.Stencil;
            Tip = BrushTip.Standard;

            if (IsFree)
            {
                Tool = PaintTool.Brush;
                Wish = OrderWish.None;
            }

            Phase = StudioPhase.Painting;
        }

        private void OfferNextDish()
        {
            if ((_profile.AcceptedOrders + 1) % DishInterval != 0)
            {
                return;
            }

            _featuredSet = Catalogue.FindFeaturedSet(_profile);

            if (_featuredSet < 0)
            {
                return;
            }

            int order = _profile.CompletedDishes[_featuredSet];
            DishTask task = Catalogue.GetTask(_featuredSet, order);
            int index = _profile.FindDraftIndex(_featuredSet, order);
            FeaturedTechnique = task.First;

            if (index >= 0)
            {
                FeaturedTechnique = _profile.Drafts[index].GetCurrentTechnique(task);
            }
        }

        private void AcceptOrder(bool isDishNext = false)
        {
            if (IsFree)
            {
                _freeIndex = GetNext(_freeIndex);
                BeginOrder(_book.CreateFree(_freeIndex));
                return;
            }

            _profile.AcceptedOrders = GetNext(_profile.AcceptedOrders);
            _profile.Balance = (int)Math.Min(int.MaxValue, (long)_profile.Balance + Reward);
            _profile.Record = Math.Max(_profile.Record, CurrentResult.Score);

            if (WishBonus > 0 && _profile.CompletedWishes < int.MaxValue - 1)
            {
                _profile.CompletedWishes++;
            }

            if (CurrentResult.Score >= UpgradeShop.StreakTarget)
            {
                _profile.Streak = Math.Min(_profile.Streak + 1, UpgradeShop.MaxStreak);
            }
            else
            {
                _profile.Streak = 0;
            }

            if (isDishNext)
            {
                IsMixedOrder = true;
                BeginTable(_featuredSet);
                _featuredSet = -1;
                FeaturedTechnique = DishTechnique.None;
                _isSettingsDirty = false;
            }
            else
            {
                BeginOrder(CreateCommission());
            }

            _progress.Save(_profile);
        }
    }
}
