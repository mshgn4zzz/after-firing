using System;
using AfterFiring.Domain;

namespace AfterFiring.Application
{
    public partial class StudioSession
    {
        public SetCatalogue Catalogue { get; } = new SetCatalogue();
        public TableSession Table { get; private set; }
        public bool IsMixedOrder { get; private set; }
        public DishTechnique FeaturedTechnique { get; private set; }
        public int AlbumPage { get; private set; }
        public int SelectedSet { get; private set; } = -1;

        private bool TryUseTable(StudioAction action)
        {
            if (Table.IsSampleOpen)
            {
                return Table.Apply(action);
            }

            switch (action.Command)
            {
                case StudioCommand.Next:

                    if (Table.Piece.IsComplete == false)
                    {
                        return false;
                    }

                    if (IsMixedOrder)
                    {
                        Table = null;
                        IsMixedOrder = false;
                        BeginOrder(CreateCommission());
                        return true;
                    }

                    BeginTable(_profile.NextSet);
                    return true;

                case StudioCommand.Retry:

                    if (Table.Piece.IsComplete == false)
                    {
                        return false;
                    }

                    Table = new TableSession(Catalogue, Table.Set, Table.Order, _profile.Print);
                    Reward = 0;
                    return true;

                case StudioCommand.Album:
                    OpenAlbum(Table.Set);
                    return true;

                case StudioCommand.Pause:
                case StudioCommand.Back:
                    PauseTable(StudioPanel.Pause);
                    return true;

                case StudioCommand.Shop:
                    PauseTable(StudioPanel.Shop);
                    return true;
            }

            int previous = Table.Step;

            if (Table.Apply(action) == false)
            {
                return false;
            }

            if (Table.Cue != TouchCue.None)
            {
                Signal(Table.Cue);
            }

            if (Table.Step != previous)
            {
                SaveSettings();
            }

            return true;
        }

        private bool TryUseAlbum(StudioAction action)
        {
            switch (action.Command)
            {
                case StudioCommand.Page:

                    if (SelectedSet >= 0 || (action.Value != -1f && action.Value != 1f))
                    {
                        return false;
                    }

                    AlbumPage = (AlbumPage + (int)action.Value + SetCatalogue.Collections) % SetCatalogue.Collections;
                    return true;

                case StudioCommand.OpenSet:

                    if (SelectedSet >= 0 || IsIndex(action.Value, SetCatalogue.PerCollection) == false)
                    {
                        return false;
                    }

                    SelectedSet = AlbumPage * SetCatalogue.PerCollection + (int)action.Value;
                    return true;

                case StudioCommand.PlaySet:

                    if (SelectedSet < 0 || IsIndex(action.Value, Catalogue.GetCount(SelectedSet) + 1) == false ||
                        action.Value > _profile.CompletedDishes[SelectedSet])
                    {
                        return false;
                    }

                    IsMixedOrder = false;
                    BeginTable(SelectedSet, (int)action.Value);
                    SelectedSet = -1;
                    return true;

                case StudioCommand.Back:

                    if (SelectedSet >= 0)
                    {
                        SelectedSet = -1;
                        return true;
                    }

                    Phase = StudioPhase.Cover;

                    if (Table != null)
                    {
                        Phase = StudioPhase.Table;
                    }

                    return true;

                default:
                    return false;
            }
        }

        private void OpenAlbum(int set)
        {
            if (Table != null)
            {
                Table.CancelGesture();
                SaveSettings();
            }

            SelectedSet = -1;
            AlbumPage = set / SetCatalogue.PerCollection;
            Phase = StudioPhase.Album;
        }

        private void BeginTable(int set, int order = -1)
        {
            if (order < 0 || order >= Catalogue.GetCount(set))
            {
                order = _profile.CompletedDishes[set] % Catalogue.GetCount(set);
            }

            Reward = 0;
            Phase = StudioPhase.Table;
            bool isCurrent = order == _profile.CompletedDishes[set];

            if (isCurrent)
            {
                _isSettingsDirty |= _profile.NextSet != set;
                _profile.NextSet = set;
            }

            int index = _profile.FindDraftIndex(set, order);

            if (index >= 0)
            {
                DishDraft draft = _profile.Drafts[index];
                Table = new TableSession(Catalogue, set, order, draft.Print);
                Table.TryRestore(draft);
                return;
            }

            Table = new TableSession(Catalogue, set, order, _profile.Print);
        }

        private void PauseTable(StudioPanel panel)
        {
            Table.CancelGesture();
            SaveSettings();
            Panel = panel;
        }

        private bool TickTable(float seconds)
        {
            if (Table.Tick(seconds) == false)
            {
                return false;
            }

            if (Table.Cue != TouchCue.None)
            {
                Signal(Table.Cue);
            }

            if (Table.Piece.IsComplete)
            {
                DeliverDish();
            }
            else if (Table.Piece.Motion == DishMotion.None)
            {
                SaveSettings();
            }

            Version++;
            return true;
        }

        private void DeliverDish()
        {
            _profile.Print = Table.GetPrint();
            int set = Table.Set;

            if (Table.Order == _profile.CompletedDishes[set])
            {
                Reward = UpgradeShop.GetDishReward(Table.Task.Count, _profile.Display, _profile.Service);
                _profile.Balance = (int)Math.Min(int.MaxValue, (long)_profile.Balance + Reward);
                _profile.CompletedDishes = (int[])_profile.CompletedDishes.Clone();
                _profile.CompletedDishes[set]++;
            }

            _profile.NextSet = Catalogue.GetNext(_profile.CompletedDishes, set);
            StoreDraft(true);
            _progress.Save(_profile);
            _isSettingsDirty = false;
        }

        private void StoreDraft(bool isComplete)
        {
            DishDraft draft = default;

            if (isComplete == false)
            {
                draft = Table.Capture();
            }

            int found = _profile.FindDraftIndex(Table.Set, Table.Order);

            if (isComplete || draft.Journal.Length == 0)
            {
                if (found >= 0)
                {
                    int last = _profile.Drafts.Length - 1;
                    _profile.Drafts[found] = _profile.Drafts[last];
                    Array.Resize(ref _profile.Drafts, last);
                }

                return;
            }

            if (found < 0)
            {
                found = _profile.Drafts.Length;
                Array.Resize(ref _profile.Drafts, found + 1);
            }

            _profile.Drafts[found] = draft;
        }
    }
}
