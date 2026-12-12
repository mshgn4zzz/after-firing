using System;
using AfterFiring.Domain;

namespace AfterFiring.Application
{
    public partial class StudioSession
    {
        public bool Apply(StudioAction action)
        {
            if (float.IsFinite(action.Value) == false || float.IsFinite(action.Vertical) == false)
            {
                return false;
            }

            bool isChanged;

            if (Panel == StudioPanel.None && Phase == StudioPhase.Table)
            {
                isChanged = TryUseTable(action);
            }
            else if (Panel == StudioPanel.None && Phase == StudioPhase.Album)
            {
                isChanged = TryUseAlbum(action);
            }
            else if (Panel == StudioPanel.None)
            {
                isChanged = TryPlay(action.Command, action.Value);
            }
            else
            {
                isChanged = TryUsePanel(action.Command, action.Value);
            }

            if (isChanged)
            {
                EndStroke();
                RefreshProgress();
                Version++;
            }

            return isChanged;
        }

        public void Suspend()
        {
            if (Phase == StudioPhase.Table && Table.IsSampleOpen)
            {
                Apply(new StudioAction(StudioCommand.Sample));
            }

            if (Panel == StudioPanel.None && Phase != StudioPhase.Cover && Phase != StudioPhase.Album)
            {
                Apply(new StudioAction(StudioCommand.Pause));
            }

            SaveSettings();
        }

        private static bool IsIndex(float value, int count)
        {
            return value >= 0f && value < count && (int)value == value;
        }

        private bool TryUsePanel(StudioCommand command, float value)
        {
            if (command == StudioCommand.Back)
            {
                SaveSettings();
                Panel = StudioPanel.None;
                return true;
            }

            if (Panel == StudioPanel.Shop)
            {
                if (Phase == StudioPhase.Cover && command == StudioCommand.Album)
                {
                    Panel = StudioPanel.None;
                    OpenAlbum(_profile.NextSet);
                    return true;
                }

                if (command != StudioCommand.Purchase || IsIndex(value, UpgradeShop.UpgradeCount) == false ||
                    UpgradeShop.TryPurchase(ref _profile, (Upgrade)value) == false)
                {
                    return false;
                }

                _progress.Save(_profile);
                Signal(TouchCue.Join);
                return true;
            }

            switch (command)
            {
                case StudioCommand.SetMusic:
                    _profile.Music = Math.Clamp(value, 0f, 1f);
                    break;

                case StudioCommand.SetEffects:
                    _profile.Effects = Math.Clamp(value, 0f, 1f);
                    break;

                case StudioCommand.CommitMusic:
                case StudioCommand.CommitEffects:
                    SaveSettings();

                    if (command == StudioCommand.CommitEffects && _profile.Effects > 0f)
                    {
                        EffectsPreview++;
                    }

                    return true;

                case StudioCommand.ToggleHaptics:
                    _profile.IsHapticsMuted = _profile.IsHapticsMuted == false;

                    if (_profile.IsHapticsMuted == false)
                    {
                        Signal(TouchCue.Preview);
                    }

                    _progress.Save(_profile);
                    _isSettingsDirty = false;
                    return true;

                case StudioCommand.ToggleLanguage:
                    _profile.IsRussian = _profile.IsRussian == false;
                    break;

                case StudioCommand.Leave:
                    SaveSettings();
                    Panel = StudioPanel.None;
                    Table = null;
                    IsMixedOrder = false;
                    IsFree = false;
                    BeginOrder(CreateCommission());
                    Phase = StudioPhase.Cover;
                    return true;

                default:
                    return false;
            }

            _isSettingsDirty = true;
            return true;
        }

        private bool TryPlay(StudioCommand command, float value)
        {
            switch (command)
            {
                case StudioCommand.Pause:
                case StudioCommand.Back:
                    Panel = StudioPanel.Pause;
                    return true;

                case StudioCommand.Shop:

                    if (Phase == StudioPhase.Firing)
                    {
                        return false;
                    }

                    Panel = StudioPanel.Shop;
                    return true;

                case StudioCommand.Album:

                    if (Phase != StudioPhase.Cover)
                    {
                        return false;
                    }

                    OpenAlbum(_profile.NextSet);
                    return true;

                case StudioCommand.BeginTable:

                    if (Phase != StudioPhase.Cover)
                    {
                        return false;
                    }

                    BeginTable(_profile.NextSet);
                    return true;

                case StudioCommand.Begin:
                case StudioCommand.FreePaint:

                    if (Phase != StudioPhase.Cover)
                    {
                        return false;
                    }

                    IsFree = command == StudioCommand.FreePaint;

                    if (IsFree)
                    {
                        BeginOrder(_book.CreateFree(_freeIndex));
                    }
                    else
                    {
                        BeginOrder(Order);
                    }

                    return true;

                case StudioCommand.Retry:

                    if (Phase != StudioPhase.Result)
                    {
                        return false;
                    }

                    BeginOrder(Order);
                    return true;

                case StudioCommand.DeliverAndStartDish:

                    if (Phase != StudioPhase.Result || IsFree || _featuredSet < 0)
                    {
                        return false;
                    }

                    AcceptOrder(true);
                    return true;

                case StudioCommand.Next:

                    if (Phase != StudioPhase.Result && (IsFree == false || Phase != StudioPhase.Painting ||
                        Coating.IsPainted()))
                    {
                        return false;
                    }

                    AcceptOrder();
                    return true;
            }

            if (Phase != StudioPhase.Painting)
            {
                return false;
            }

            return TryUseWheel(command, value);
        }

        private bool IsToolAllowed(PaintTool tool)
        {
            switch (tool)
            {
                case PaintTool.Fill:
                    return IsFree == false && GetFillsLeft() > 0;

                case PaintTool.Stencil:
                    return IsFree == false;

                case PaintTool.Stamp:
                case PaintTool.Detail:
                    return IsFree;

                default:
                    return true;
            }
        }

        private bool TryUseWheel(StudioCommand command, float value)
        {
            switch (command)
            {
                case StudioCommand.SwapPalette:

                    if (IsFree == false)
                    {
                        return false;
                    }

                    SwapPalette();
                    return true;

                case StudioCommand.SelectGlaze:

                    if (IsIndex(value, GlazeCanvas.ChannelCount) == false)
                    {
                        return false;
                    }

                    if (GlazeIndex != (int)value)
                    {
                        Signal(TouchCue.Pick);
                    }

                    GlazeIndex = (int)value;

                    bool isGuided = Tool == PaintTool.Stencil || Tool == PaintTool.Fill;

                    if (Tool == PaintTool.Sponge || (isGuided && Order.GetArea(GlazeIndex) == 0))
                    {
                        Tool = PaintTool.Brush;
                        Tip = BrushTip.Standard;
                    }

                    return true;

                case StudioCommand.SelectTool:

                    if (IsIndex(value, (int)PaintTool.Stamp + 1) == false || IsToolAllowed((PaintTool)value) == false)
                    {
                        return false;
                    }

                    SelectTool((PaintTool)value);
                    return true;

                case StudioCommand.SelectBrushSize:
                    return TrySelectBrushSize(value);

                case StudioCommand.ToggleGuide:

                    if (IsFree)
                    {
                        return false;
                    }

                    IsGuideVisible = IsGuideVisible == false;
                    return true;

                case StudioCommand.SetSpin:
                    float spin = Math.Clamp(value, 0f, 1f);

                    if (WheelSpeed.GetNotch(spin) != WheelSpeed.GetNotch(Spin01))
                    {
                        Signal(TouchCue.Detent);
                    }

                    Spin01 = spin;
                    return true;

                case StudioCommand.Clear:

                    if (Coating.IsPainted() == false)
                    {
                        return false;
                    }

                    _history.Capture(Coating, _record);
                    _history.Commit(_profile.Undo);
                    return Coating.Clear();

                case StudioCommand.Undo:
                    return _history.TryUndo(Coating, ref _record);

                case StudioCommand.Fire:

                    if (Coating.IsPainted() == false)
                    {
                        return false;
                    }

                    _duration = FiringSeconds * (1f - _profile.Kiln * UpgradeShop.KilnPercent / 100f);
                    Phase = StudioPhase.Firing;
                    Signal(TouchCue.Lift);
                    return true;

                default:
                    return false;
            }
        }
    }
}
