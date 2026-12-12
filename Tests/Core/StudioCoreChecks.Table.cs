using System;
using System.Collections.Generic;
using System.Numerics;
using AfterFiring.Application;
using AfterFiring.Domain;

namespace AfterFiring.Tests
{
    public partial class StudioCoreChecks
    {
        private static void CheckSetCatalogue()
        {
            var book = new OrderBook();
            var pairs = new HashSet<int>();

            int forms = Enum.GetValues<VesselForm>().Length;
            int motifCount = Enum.GetValues<GlazeMotif>().Length;

            for (int i = 0; i < forms * motifCount; i++)
            {
                GlazeOrder order = book.Create(i);
                Check(pairs.Add((int)order.Motif * forms + (int)order.Form), "Repeated shape and motif too soon.");
            }

            var collection = new SetCatalogue();
            var tasks = new int[6];
            var seen = new HashSet<DishTechnique>();

            for (int set = 0; set < SetCatalogue.SetCount; set++)
            {
                int group = 0;

                if (set % SetCatalogue.PerCollection >= SetCatalogue.MainSets)
                {
                    group = 3;
                }

                for (int index = 0; index < collection.GetCount(set); index++)
                {
                    DishTask dish = collection.GetTask(set, index);
                    tasks[group + dish.Count - 1]++;

                    for (int step = 0; step < dish.Count; step++)
                    {
                        seen.Add(dish.GetStep(step));
                    }
                }
            }

            for (int i = 0; i < 3; i++)
            {
                Check(tasks[i] == 120 && tasks[i + 3] == 30, "Unbalanced table catalogue.");
            }

            Check(seen.Count == Enum.GetValues<DishTechnique>().Length - 1, "An unused technique.");
        }

        private static void CheckSetProgress()
        {
            var store = new MemoryStudioProgress();
            var session = new StudioSession(store);
            Apply(session, StudioCommand.BeginTable);
            Apply(session, StudioCommand.SelectGlaze, 1f);
            DrawLine(session, new Vector2(-0.74f, -0.5f), new Vector2(0.74f, -0.5f));
            Apply(session, StudioCommand.Pause);
            float coverage = session.Table.Piece.Mask.GetCoverage();
            Reject(session, StudioCommand.DishPress);
            Reject(session, StudioCommand.Fire);
            Reject(session, StudioCommand.AdvanceDish);
            Apply(session, StudioCommand.Leave);
            Apply(session, StudioCommand.Album);
            Apply(session, StudioCommand.OpenSet, 2);
            Reject(session, StudioCommand.PlaySet, 1);
            Apply(session, StudioCommand.PlaySet, 0);
            PressDish(session, Vector2.UnitX * 0.63f);
            Apply(session, StudioCommand.CancelTouch);
            Apply(session, StudioCommand.Pause);
            Apply(session, StudioCommand.Leave);
            session = new StudioSession(store);
            Apply(session, StudioCommand.BeginTable);
            Check(session.Table.Set == 2, "The studio did not remember the latest set.");
            Apply(session, StudioCommand.Album);
            Apply(session, StudioCommand.OpenSet, 0);
            Apply(session, StudioCommand.PlaySet, 0);
            DishPiece piece = session.Table.Piece;
            Check(piece.Ink == 1 && piece.Mask.GetCoverage() == coverage, "Draft was not restored.");
            Apply(session, StudioCommand.Undo);
            Check(session.Table.Piece.Mask.GetCoverage() == 0f, "Undo did not remove the stroke.");
            Apply(session, StudioCommand.Sample);
            Reject(session, StudioCommand.DishPress);
            session.Suspend();
            Check(session.Panel == StudioPanel.Pause && session.Table.IsSampleOpen == false, "Zoom did not close.");
            Apply(session, StudioCommand.Back);
            Apply(session, StudioCommand.Album);
            Apply(session, StudioCommand.Page, -1f);
            Check(session.AlbumPage == 9, "Album pages do not wrap.");
            Apply(session, StudioCommand.Back);
            Check(session.Phase == StudioPhase.Table, "Leaving the album lost the work.");
        }

        private static void CheckDishColours()
        {
            var store = new MemoryStudioProgress();
            var session = new StudioSession(store);
            Apply(session, StudioCommand.BeginTable);
            DrawLine(session, new Vector2(-0.74f, -0.5f), new Vector2(0.74f, -0.5f));
            BrushMask mask = session.Table.Piece.Mask;
            float coverage = mask.GetCoverage();
            byte[] original = (byte[])mask.Pixels.Clone();
            Apply(session, StudioCommand.SelectGlaze, 1f);
            Check(original.AsSpan().SequenceEqual(mask.Pixels), "Picking another glaze recoloured old strokes.");
            DrawLine(session, new Vector2(-0.74f, 0.5f), new Vector2(0.74f, 0.5f));
            int top = (BrushMask.Size * 64 + 128) * 4;
            int bottom = (BrushMask.Size * 192 + 128) * 4;
            Check(mask.Pixels[top] == 255 && mask.Pixels[top + 1] == 0 &&
                mask.Pixels[bottom] == 0 && mask.Pixels[bottom + 1] == 255, "Different washes need their own ink.");
            float total = mask.GetCoverage();
            Apply(session, StudioCommand.SelectGlaze, 2f);
            DrawLine(session, new Vector2(-0.74f, -0.5f), new Vector2(0.74f, -0.5f));
            Check(mask.GetCoverage() == total && mask.Pixels[top + 2] == 255,
                "Overpainting must change the colour without double counting coverage.");
            session.Suspend();
            session = new StudioSession(store);
            Apply(session, StudioCommand.BeginTable);
            Check(mask.Pixels.AsSpan().SequenceEqual(session.Table.Piece.Mask.Pixels), "Replay lost painted colours.");
            Apply(session, StudioCommand.Undo);
            Apply(session, StudioCommand.Undo);
            Check(session.Table.Piece.Mask.GetCoverage() == coverage &&
                original.AsSpan().SequenceEqual(session.Table.Piece.Mask.Pixels), "Undo did not restore the wash.");
        }

        private static void CheckResist()
        {
            var store = new MemoryStudioProgress();
            var session = new StudioSession(store);
            Apply(session, StudioCommand.BeginTable);
            Reject(session, StudioCommand.AdvanceDish);
            Reject(session, StudioCommand.AssistDish);
            Apply(session, StudioCommand.SelectGlaze, 2);
            CoverDish(session);
            Check(session.Table.Piece.Film == ResistStage.Peel, "Not enough coverage.");
            DrawLine(session, Vector2.UnitX * 0.8f, new Vector2(0.56f, 0f));
            session.Tick(0.3f);
            Check(session.Table.Piece.Film == ResistStage.Peel && session.Table.Piece.Peel == 0f,
                "Premature release must roll the film back.");
            DrawLine(session, Vector2.UnitX * 0.8f, new Vector2(-0.37f, 0f));
            session.Tick(0.06f);
            Apply(session, StudioCommand.Pause);
            float amount = session.Table.Piece.Peel;
            session.Tick(3f);
            Check(session.Table.Piece.Peel == amount, "Film moved while paused.");
            Apply(session, StudioCommand.Back);
            session.Tick(1f);
            Apply(session, StudioCommand.AdvanceDish);
            Apply(session, StudioCommand.Undo);
            Check(session.Table.Piece.Film == ResistStage.Reveal, "Previous saucer is missing.");
            Apply(session, StudioCommand.Undo);
            Check(session.Table.Piece.Film == ResistStage.Paint && session.Table.Piece.Ink == 2,
                "Changing the resist lost the selected ink.");
            PressDish(session, Vector2.Zero);
            Apply(session, StudioCommand.CancelTouch);
            Check(session.Table.Piece.Mask.GetCoverage() == 0f, "Cancellation kept a partial stroke.");
        }

        private static void CheckDishPaths()
        {
            DishTechnique[] techniques = { DishTechnique.Signature, DishTechnique.Etch, DishTechnique.Bridge };

            foreach (DishTechnique technique in techniques)
            {
                for (int variant = 0; variant < 96; variant++)
                {
                    var path = new DishPath(technique, variant);
                    Vector2 previous = DishPath.GetPoint(technique, variant, 0f);

                    for (int i = 1; i <= DishPath.Segments; i++)
                    {
                        float t = i / (float)DishPath.Segments;
                        Vector2 point = DishPath.GetPoint(technique, variant, t);
                        Check(point.LengthSquared() <= 1f, "Path leaves the plate.");
                        path.Trace(previous, point);
                        previous = point;

                        if (i == DishPath.Segments / 4)
                        {
                            Check(path.IsGroupComplete(DishPiece.MaxTargets / 2) == false,
                                "A short stroke filled a distant section.");
                        }
                    }

                    for (int group = 0; group < DishPiece.MaxTargets; group++)
                    {
                        Check(path.IsGroupComplete(group), "Tracing the guide left a gap.");
                    }
                }
            }
        }

        private static void CheckMotion()
        {
            var store = new MemoryStudioProgress();
            var session = new StudioSession(store);
            Apply(session, StudioCommand.BeginTable);
            CoverDish(session);
            Apply(session, StudioCommand.AssistDish);
            session.Tick(1f);
            Apply(session, StudioCommand.AdvanceDish);
            DrawLine(session, LeafStroke.GetRoot(0), LeafStroke.GetRoot(0) + new Vector2(0.016f, 0f));
            Check(session.Table.Piece.Count == 0, "A tap counted as a leaf.");
            Apply(session, StudioCommand.SelectGlaze, 1);
            DrawLine(session, LeafStroke.GetRoot(0), new Vector2(-0.2f, -0.69f));
            DrawLine(session, LeafStroke.GetRoot(1), new Vector2(0.28f, -0.51f));
            Check(session.Table.Piece.Count == 2 && session.Table.Piece.Print.Left.Ink == 1, "Leaves missing.");
            Apply(session, StudioCommand.Undo);
            Check(session.Table.Piece.Count == 1 && session.Table.Piece.Print.Left.Ink == 1, "Undo broke a leaf.");
            DrawLine(session, LeafStroke.GetRoot(1), new Vector2(0.28f, -0.51f));
            Apply(session, StudioCommand.AdvanceDish);
            session = new StudioSession(store);
            Apply(session, StudioCommand.BeginTable);
            Check(session.Table.Step == 2, "Unfinished assembly did not load.");
            DrawLine(session, Vector2.Zero, new Vector2(0.045f, 0f));
            Check(session.Table.Piece.IsComplete == false, "Mismatched branches joined.");
            Apply(session, StudioCommand.AssistDish);
            session.Tick(1f);
            Check(session.Table.Piece.IsAligned() && session.Table.Piece.IsComplete == false,
                "First hint should leave a final nudge.");
            Apply(session, StudioCommand.AssistDish);
            session.Tick(0.13f);
            session.Suspend();
            session = new StudioSession(store);
            Apply(session, StudioCommand.BeginTable);
            Check(session.Table.Piece.Motion == DishMotion.Bloom, "Closing during the join lost the set.");
            session.Tick(1f);
            int balance = session.GetFrame().Profile.Balance;
            Check(balance > 0 && session.GetFrame().Profile.Print.Left.Ink == 1, "No saved first stamp or fee.");
            Apply(session, StudioCommand.Retry);
            FinishDish(session);
            Check(session.GetFrame().Profile.Balance == balance, "Retry repeated the reward.");
            Apply(session, StudioCommand.Next);
            Check(session.Table.Set == 1 && session.Table.Piece.Technique == DishTechnique.Marble,
                "Second order must be the feather.");
        }

        private static void CheckWetGlaze()
        {
            var store = new MemoryStudioProgress();
            var session = new StudioSession(store);
            Apply(session, StudioCommand.Album);
            Apply(session, StudioCommand.OpenSet, 1);
            Apply(session, StudioCommand.PlaySet, 0);
            WetGlaze glaze = session.Table.Piece.Wet;
            byte[] pristine = (byte[])glaze.Pixels.Clone();
            DrawLine(session, Vector2.Zero, new Vector2(0.06f, 0f));
            Check(glaze.Count == 0, "A line through the centre hit the ring.");
            MakeFeather(session, 56);
            Check(glaze.Count < WetGlaze.Required, "Too few drops should not pass.");
            Reject(session, StudioCommand.AdvanceDish);
            Apply(session, StudioCommand.Undo);
            Check(pristine.AsSpan().SequenceEqual(session.Table.Piece.Wet.Pixels), "Undo changed the wet coat.");
            MakeFeather(session, 126);
            Check(session.Table.Piece.Wet.Count == 12, "Did not touch every drop.");
            Check(pristine.AsSpan().SequenceEqual(session.Table.Piece.Wet.Pixels) == false, "Wet glaze did not move.");
            Reject(session, StudioCommand.SelectGlaze, 0f);
            Apply(session, StudioCommand.AdvanceDish);
            Reject(session, StudioCommand.DishPress, 0.8f);
            Reject(session, StudioCommand.AdvanceDish);
            DrawLine(session, Vector2.Zero, new Vector2(0.25f, 0f));
            Check(session.Table.Piece.Turn > 0f && session.Table.Piece.IsStamped, "Could not spin the print.");
            Apply(session, StudioCommand.AdvanceDish);
            session.Tick(0.18f);
            session.Suspend();
            session = new StudioSession(store);
            Apply(session, StudioCommand.BeginTable);
            Check(session.Table.Piece.Motion == DishMotion.Polish, "Closing during firing lost the set.");
            Check(store.Profile.Balance == 0, "Paid out before firing.");
            session.Tick(1f);
            Check(session.Table.Piece.IsComplete, "Dish did not fire.");
            Check(store.Profile.Balance > 0 && store.Profile.Drafts.Length == 0, "Missing reward after resume.");
        }

        private static void CheckHaptics()
        {
            var store = new MemoryStudioProgress();
            var session = new StudioSession(store);
            Apply(session, StudioCommand.Pause);
            Check(session.GetFrame().Profile.IsHapticsMuted == false, "Existing profiles default to muted.");
            Apply(session, StudioCommand.ToggleHaptics);
            session = new StudioSession(store);
            Check(session.GetFrame().Profile.IsHapticsMuted, "Reopening the studio reset the haptics.");
            Reject(session, StudioCommand.ToggleHaptics);
            Apply(session, StudioCommand.Pause);
            Apply(session, StudioCommand.ToggleHaptics);
            Check(session.Cue == TouchCue.Preview && store.Profile.IsHapticsMuted == false, "Missing preview.");
            var rhythm = new TouchRhythm();

            for (int i = 0; i < 6; i++)
            {
                Check(rhythm.TryPlay(TouchCue.Pick, i * 0.55), "A spaced tap was swallowed.");
                Check(rhythm.TryPlay(TouchCue.Detent, i * 0.55 + 0.01) == false, "No gesture cooldown.");
            }

            Check(rhythm.TryPlay(TouchCue.Pick, 4d) == false, "A long sequence caused haptic chatter.");
            Check(rhythm.TryPlay(TouchCue.Fired, 4.1d), "Order completion did not have a reserved beat.");
            Check(rhythm.TryPlay(TouchCue.Join, 4.8d), "No alignment feedback.");
            Check(rhythm.TryPlay(TouchCue.Fired, 6d) == false, "No absolute frequency limit.");
            Check(rhythm.TryPlay(TouchCue.Glaze, 12.01d), "Too long to recover.");
            Check(rhythm.TryPlay(TouchCue.Glaze, 12.82d) == false, "Rapid brush pulses.");
        }

        private static void CheckEveryDish()
        {
            var store = new MemoryStudioProgress();
            var session = new StudioSession(store);
            Apply(session, StudioCommand.BeginTable);
            int completed = 0;

            for (int order = 0; order < 450; order++)
            {
                int set = session.Table.Set;
                int index = session.Table.Order;
                int before = session.GetFrame().Profile.Balance;
                Check(session.GetFrame().Profile.CompletedDishes[set] == index, "Skipped an order.");
                FinishDish(session);
                Check(session.Reward > 0 && store.Profile.Balance == before + session.Reward,
                    $"No fee for set {set}, order {index}.");
                Check(store.Profile.CompletedDishes[set] == index + 1, "Order progress mismatch.");
                Check(store.Profile.Drafts.Length == 0, "Stale draft after payment.");
                session.Tick(2f);
                Check(store.Profile.Balance == before + session.Reward, "Repeated reward.");
                completed++;

                if (completed % 15 == 0)
                {
                    session = new StudioSession(store);
                    Apply(session, StudioCommand.BeginTable);
                }
                else
                {
                    Apply(session, StudioCommand.Next);
                }
            }

            for (int set = 0; set < SetCatalogue.SetCount; set++)
            {
                Check(store.Profile.CompletedDishes[set] == session.Catalogue.GetCount(set), "Missing set.");
            }

            Check(store.Profile.AcceptedOrders == 0, "New plates consumed existing wheel orders.");
        }
    }
}
