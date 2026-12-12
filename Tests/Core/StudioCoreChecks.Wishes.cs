using System;
using System.Collections.Generic;
using AfterFiring.Application;
using AfterFiring.Domain;

namespace AfterFiring.Tests
{
    public partial class StudioCoreChecks
    {
        private static void CheckWishPayout()
        {
            var progress = new MemoryStudioProgress
            {
                Profile = new StudioProfile(true)
                {
                    AcceptedOrders = OrderBonus.FirstIndex,
                    CompletedWishes = OrderBonus.WinsPerGlaze - 1
                }
            };

            var session = new StudioSession(progress);
            Apply(session, StudioCommand.Begin);
            Check(session.Wish == OrderWish.NoFill, "Wrong opening request.");
            Apply(session, StudioCommand.SelectTool, (int)PaintTool.Fill);
            PaintFirstMark(session);
            Check(session.Record.IsMissed && session.Record.Fills == 1, "Fill did not forfeit the request.");
            Apply(session, StudioCommand.Undo);
            Check(session.Record.IsMissed == false && session.Record.Count == 0, "Undo lost a request.");
            PaintFirstMark(session);
            FirePerfect(session);
            int expected = UpgradeShop.GetReward(session.CurrentResult.Score, 0) + OrderBonus.Reward;
            Check(session.Reward == expected, "Request bonus not included in the quote.");
            Apply(session, StudioCommand.Retry);
            Check(progress.SaveCount == 0 && session.WishBonus == 0, "Retry unlocked an extra glaze.");
            PaintFirstMark(session);
            FirePerfect(session);
            Apply(session, StudioCommand.Next);
            Reject(session, StudioCommand.Next);
            Check(progress.Profile.CompletedWishes == OrderBonus.WinsPerGlaze &&
                progress.Profile.Balance == expected, "Wish should pay once on delivery.");

            session = new StudioSession(progress);
            Apply(session, StudioCommand.FreePaint);
            GlazeOrder original = session.Order;
            Check(session.Wish == OrderWish.None, "Free painting inherited a request.");
            Apply(session, StudioCommand.SwapPalette);
            Apply(session, StudioCommand.SwapPalette);
            Check(session.Order.GetPigment(0) == Pigment.Celadon, "Earned glaze is not selectable.");
            Apply(session, StudioCommand.SwapPalette);
            Check(session.Order == original, "Third palette must wrap to the original.");

            Apply(session, StudioCommand.Pause);
            Apply(session, StudioCommand.Leave);
            Apply(session, StudioCommand.Begin);
            Check(session.Wish == OrderWish.HandTurn, "Progress did not restore the next request.");
            PaintFirstMark(session);
            FirePerfect(session);
            Check(session.WishBonus == 0 && session.Reward > 0, "Missing the request lost a regular payment.");
            Apply(session, StudioCommand.Next);
            Check(progress.Profile.CompletedWishes == OrderBonus.WinsPerGlaze, "Granted an unearned glaze.");
        }

        private static void CheckWishRules()
        {
            var seen = new HashSet<OrderWish>();

            for (int i = 0; i < OrderBonus.FirstIndex; i++)
            {
                Check(OrderBonus.GetWish(i) == OrderWish.None, "A request changed the original opening orders.");
            }

            for (int i = OrderBonus.FirstIndex; i < OrderBonus.FirstIndex + 9; i++)
            {
                var store = new MemoryStudioProgress { Profile = new StudioProfile(true) { AcceptedOrders = i } };
                var session = new StudioSession(store);
                Apply(session, StudioCommand.Begin);
                seen.Add(session.Wish);

                if (session.Wish == OrderWish.None)
                {
                    continue;
                }

                switch (session.Wish)
                {
                    case OrderWish.HandTurn:
                        Apply(session, StudioCommand.SetSpin, 0f);
                        break;

                    case OrderWish.Repeat:
                        Apply(session, StudioCommand.SelectTool, (int)PaintTool.Stencil);
                        break;

                    case OrderWish.FromMemory:
                        Apply(session, StudioCommand.ToggleGuide);
                        break;

                    case OrderWish.FastWheel:
                        Apply(session, StudioCommand.SetSpin, OrderBonus.SpeedPercent / 100f);
                        break;

                    case OrderWish.FewStrokes:
                        Apply(session, StudioCommand.SelectTool, (int)PaintTool.Brush);

                        for (int stroke = 0; stroke <= OrderBonus.StrokeLimit; stroke++)
                        {
                            Check(session.Paint(0.1f * stroke, 0.5f, Tap), "Missing a continuous brush stroke.");
                            session.EndStroke();
                        }

                        Check(session.Record.IsMissed, "Too many strokes were allowed.");
                        Apply(session, StudioCommand.Undo);
                        break;
                }

                if (session.Record.Count == 0)
                {
                    PaintFirstMark(session);
                }

                FirePerfect(session);
                Check(session.WishBonus == OrderBonus.Reward, $"Cannot earn {session.Wish}.");
                Apply(session, StudioCommand.Retry);
                PaintFirstMark(session);
                Apply(session, StudioCommand.Fire);
                session.Tick(StudioSession.FiringSeconds);
                Check(session.WishBonus == 0, "One tiny mark met a request.");
            }

            Check(seen.Count == Enum.GetValues<OrderWish>().Length, "Some requests are unreachable.");
            Check(OrderBonus.GetUnlockedCount(int.MaxValue) == OrderBonus.ExtraGlazes, "Extra palette overflow.");
        }

        private static void PaintFirstMark(StudioSession session)
        {
            GlazeOrder order = session.Order;

            for (int x = 0; x < order.Width; x++)
            {
                int row = FindTargetRow(order, x, 0);

                if (row >= 0)
                {
                    float u = (x + 0.5f) / order.Width;
                    float v = (row + 0.5f) / order.Height;
                    Check(session.Paint(u, v, Tap), "Could not paint the first section.");
                    session.EndStroke();
                    return;
                }
            }

            throw new InvalidOperationException("The selected order has no primary glaze.");
        }
    }
}
