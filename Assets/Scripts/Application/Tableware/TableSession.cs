using System;
using System.Numerics;
using AfterFiring.Domain;

namespace AfterFiring.Application
{
    public class TableSession
    {
        private readonly DishJournal _journal = new DishJournal();
        private readonly DishPiece[] _pieces = new DishPiece[3];
        private readonly int[] _starts = new int[3];
        private readonly LeafPrint _initialPrint;

        public TableSession(SetCatalogue catalogue, int set, int order, LeafPrint print)
        {
            if (catalogue == null)
            {
                throw new ArgumentNullException(nameof(catalogue));
            }

            Task = catalogue.GetTask(set, order);
            Set = set;
            Order = order;
            _initialPrint = print.GetUsable();
            BeginStep(0);
        }

        public int Set { get; }
        public int Order { get; }
        public DishTask Task { get; }
        public DishPiece Piece { get; private set; }
        public int Step { get; private set; }
        public TouchCue Cue { get; private set; }
        public bool IsSampleOpen { get; private set; }
        public bool IsDirty { get; private set; }
        public bool IsUndoAvailable { get; private set; }
        public float Spin01 { get; private set; }

        public DishPiece GetPiece(int index)
        {
            return _pieces[index];
        }

        public int GetVariant(int step)
        {
            return Set * 73 + Order * 7 + step * 43;
        }

        public LeafPrint GetPrint()
        {
            return Piece.Print;
        }

        public bool TryRestore(DishDraft draft)
        {
            if (draft.Journal == null || draft.Set != Set || draft.Order != Order || _journal.Count > 0)
            {
                return false;
            }

            for (int i = 0; i < draft.Journal.Length; i++)
            {
                int code = draft.Journal[i];

                if (TryReplay(code, i == draft.Journal.Length - 1) == false)
                {
                    Clear();
                    return false;
                }

                _journal.Add(code);
            }

            if (Piece.IsHeld || Piece.IsComplete)
            {
                Clear();
                return false;
            }

            IsUndoAvailable = _journal.FindBoundary() >= 0;
            return true;
        }

        public DishDraft Capture()
        {
            IsDirty = false;
            return new DishDraft { Set = Set, Order = Order, Print = _initialPrint, Journal = _journal.Capture() };
        }

        public void CancelGesture()
        {
            if (Piece.IsHeld)
            {
                Rewind(_journal.FindBoundary());
            }
        }

        public bool Tick(float seconds)
        {
            Cue = TouchCue.None;

            if (IsSampleOpen || Piece.Tick(seconds) == false)
            {
                return false;
            }

            if (Piece.IsComplete)
            {
                Cue = TouchCue.Fired;
            }

            return true;
        }

        public bool Apply(StudioAction action)
        {
            Cue = TouchCue.None;

            if (IsSampleOpen)
            {
                if (action.Command != StudioCommand.Back && action.Command != StudioCommand.Sample)
                {
                    return false;
                }

                IsSampleOpen = false;
                return true;
            }

            if (Piece.IsComplete || Piece.Motion != DishMotion.None)
            {
                return false;
            }

            if (Piece.IsHeld && action.Command != StudioCommand.DishMove &&
                action.Command != StudioCommand.DishRelease && action.Command != StudioCommand.CancelTouch)
            {
                return false;
            }

            int code;
            Vector2 point = new Vector2(action.Value, action.Vertical);

            switch (action.Command)
            {
                case StudioCommand.SetSpin:

                    if (Piece.CanRotate() == false || float.IsFinite(action.Value) == false)
                    {
                        return false;
                    }

                    float speed = Math.Clamp(action.Value, 0f, 1f);

                    if (WheelSpeed.GetNotch(speed) != WheelSpeed.GetNotch(Spin01))
                    {
                        Cue = TouchCue.Detent;
                    }

                    Spin01 = speed;
                    return true;

                case StudioCommand.DishPress:
                    code = DishJournal.Encode(DishEntry.Press, point);
                    break;

                case StudioCommand.DishMove:
                    code = DishJournal.Encode(DishEntry.Move, point);
                    break;

                case StudioCommand.DishRelease:
                    code = DishJournal.Encode(DishEntry.Release, point);
                    break;

                case StudioCommand.SelectGlaze:

                    if (action.Value < 0f || action.Value >= DishPiece.InkCount || (int)action.Value != action.Value)
                    {
                        return false;
                    }

                    code = DishJournal.Encode(DishEntry.Choose, (int)action.Value);
                    break;

                case StudioCommand.AdvanceDish:
                    code = DishJournal.Encode(DishEntry.Advance);
                    break;

                case StudioCommand.AssistDish:
                    code = DishJournal.Encode(DishEntry.Assist);
                    break;

                case StudioCommand.Undo:
                    return TryUndo();

                case StudioCommand.CancelTouch:

                    if (Piece.IsHeld == false)
                    {
                        return false;
                    }

                    CancelGesture();
                    return true;

                case StudioCommand.Sample:
                    IsSampleOpen = true;
                    return true;

                default:
                    return false;
            }

            if (TryRun(code) == false)
            {
                return false;
            }

            _journal.Add(code);
            IsDirty = true;

            if (Piece.IsHeld == false)
            {
                IsUndoAvailable = _journal.FindBoundary() >= 0;
            }

            return true;
        }

        private bool TryUndo()
        {
            int index = _journal.FindBoundary();

            if (index < 0)
            {
                return false;
            }

            int previousInk = Piece.Ink;
            bool isReset = Piece.Film != ResistStage.Paint;

            if (isReset)
            {
                index = _starts[Step];
            }

            Rewind(index);

            if (isReset && Piece.TryChoose(previousInk))
            {
                _journal.Add(DishJournal.Encode(DishEntry.Choose, previousInk));
            }

            return true;
        }

        private void Rewind(int index)
        {
            _journal.Trim(index);

            if (Step > 0 && index < _starts[Step])
            {
                _pieces[Step] = null;
                Step--;
                Piece = _pieces[Step];
            }
            else
            {
                int start = _starts[Step];
                BeginStep(Step);

                for (int i = start; i < _journal.Count; i++)
                {
                    if (TryReplay(_journal.ReadAt(i)) == false)
                    {
                        throw new InvalidOperationException("The dish gesture journal is inconsistent.");
                    }
                }
            }

            IsDirty = true;
            IsUndoAvailable = _journal.FindBoundary() >= 0;
            Cue = TouchCue.None;
        }

        private bool TryReplay(int code, bool isLast = false)
        {
            if (Piece.IsComplete || TryRun(code) == false)
            {
                return false;
            }

            bool isFinishing = Piece.Motion == DishMotion.Bloom || Piece.Motion == DishMotion.Polish;

            if (isLast == false || isFinishing == false)
            {
                Piece.Tick(2f);
            }

            Cue = TouchCue.None;
            return true;
        }

        private bool TryRun(int code)
        {
            int count = Piece.Count;
            ResistStage film = Piece.Film;
            Vector2 point = DishJournal.ReadPosition(code);

            switch (DishJournal.ReadKind(code))
            {
                case DishEntry.Press:
                    bool isNewStamp = Piece.IsStamped == false && Piece.Technique == DishTechnique.Stamp;

                    if (Piece.TryPress(point) == false)
                    {
                        return false;
                    }

                    if (isNewStamp || Piece.Count > count)
                    {
                        Cue = TouchCue.Join;
                    }
                    else if (Piece.Mask != null && film == ResistStage.Paint)
                    {
                        Cue = TouchCue.Glaze;
                    }

                    return true;

                case DishEntry.Move:
                    int drops = 0;

                    if (Piece.Wet != null)
                    {
                        drops = Piece.Wet.Count;
                    }

                    if (Piece.TryMove(point) == false)
                    {
                        return false;
                    }

                    if (Piece.Wet != null && drops / 4 != Piece.Wet.Count / 4)
                    {
                        Cue = TouchCue.Detent;
                    }

                    return true;

                case DishEntry.Release:

                    if (Piece.IsHeld == false || MathF.Abs(point.X) > 1.25f || MathF.Abs(point.Y) > 1.25f)
                    {
                        return false;
                    }

                    Piece.TryMove(point);
                    Piece.Release();

                    if (Piece.Motion == DishMotion.Unroll || film != Piece.Film)
                    {
                        Cue = TouchCue.Lift;
                    }
                    else if (Piece.Motion == DishMotion.Bloom || Piece.Count > count)
                    {
                        Cue = TouchCue.Join;
                    }

                    return true;

                case DishEntry.Choose:

                    if (Piece.TryChoose(DishJournal.ReadValue(code)) == false)
                    {
                        return false;
                    }

                    Cue = TouchCue.Pick;
                    return true;

                case DishEntry.Assist:

                    if (Piece.TryAssist() == false)
                    {
                        return false;
                    }

                    Cue = TouchCue.Lift;
                    return true;

                case DishEntry.Advance:

                    if (Piece.IsReady() == false || Piece.IsHeld || Piece.IsComplete)
                    {
                        return false;
                    }

                    if (Step + 1 == Task.Count)
                    {
                        Piece.Finish();
                    }
                    else
                    {
                        _starts[Step + 1] = _journal.Count + 1;
                        BeginStep(Step + 1);
                    }

                    Cue = TouchCue.Lift;
                    return true;

                default:
                    return false;
            }
        }

        private void BeginStep(int step)
        {
            Step = step;
            Spin01 = 0f;
            LeafPrint print = _initialPrint;

            if (step > 0)
            {
                print = _pieces[step - 1].Print;
            }

            int variant = GetVariant(step);
            Piece = new DishPiece(Task.GetStep(step), variant, print);
            _pieces[step] = Piece;
        }

        private void Clear()
        {
            _journal.Trim(0);
            Array.Clear(_pieces, 0, _pieces.Length);
            BeginStep(0);
            IsUndoAvailable = false;
            Cue = TouchCue.None;
        }
    }
}
