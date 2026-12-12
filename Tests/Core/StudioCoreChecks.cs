using System;
using System.Collections.Generic;
using AfterFiring.Application;
using AfterFiring.Domain;

namespace AfterFiring.Tests
{
    public partial class StudioCoreChecks
    {
        private const int Channels = GlazeCanvas.ChannelCount;
        private const float Tap = 1f / 60f;

        public static void Main()
        {
            Action[] checks =
            {
                CheckWrappingAndPacking,
                CheckOverload,
                CheckOrders,
                CheckSpatialAccuracy,
                CheckStencil,
                CheckPaletteProgress,
                CheckWheel,
                CheckStrokeHistory,
                CheckPauseAndSettings,
                CheckVolumeCommit,
                CheckFiring,
                CheckDelivery,
                CheckFills,
                CheckStamp,
                CheckSizeSelection,
                CheckStrokeSpacing,
                CheckSpongeEdge,
                CheckBrushOnlyWaves,
                CheckRepeatingStencil,
                CheckFreeTips,
                CheckMarbling,
                CheckPrints,
                CheckAlternatePalette,
                CheckStreak,
                CheckWishPayout,
                CheckWishRules,
                CheckShop,
                CheckFreePainting,
                CheckLongSession,
                CheckRecovery,
                CheckSetCatalogue,
                CheckSetProgress,
                CheckResist,
                CheckDishColours,
                CheckDishPaths,
                CheckMotion,
                CheckWetGlaze,
                CheckHaptics,
                CheckEveryDish
            };

            foreach (Action check in checks)
            {
                check();
            }

            Console.WriteLine($"Passed {checks.Length} After Firing checks.");
        }

        private static void CheckWrappingAndPacking()
        {
            var canvas = new GlazeCanvas(96, 48);

            for (int channel = 0; channel < Channels; channel++)
            {
                Check(canvas.Paint(0f, 0.6f, channel, Tap), "Missing initial dab.");
                int row = (int)(0.6f * canvas.Height);
                float first = canvas.GetThickness(0, row, channel);
                Check(canvas.GetThickness(-1, row, channel) > 0f, "Brush must wrap at the seam.");
                canvas.Paint(1f, 0.6f, channel, 0.2f);
                Check(canvas.GetThickness(0, row, channel) > first * 8f, "Dabs should accumulate.");
                CheckPacked(canvas);
            }

            var replacement = new float[canvas.Width * canvas.Height * Channels];
            replacement[0] = -1f;
            replacement[1] = 0.5f;
            replacement[^1] = 3f;
            replacement[^2] = float.NaN;
            canvas.Replace(replacement);
            CheckPacked(canvas);
            Check(canvas.GetThickness(0, 0, 0) == 0f, "Negative amount.");
            Check(canvas.GetThickness(95, 47, Channels - 1) == 1f, "Overflow.");
            Check(canvas.Clear() && canvas.IsPainted() == false, "Cannot clear canvas.");
            CheckPacked(canvas);
        }

        private static void CheckPacked(GlazeCanvas canvas)
        {
            var rgb = new byte[canvas.Width * canvas.Height * 3];

            for (int layer = 0; layer < Channels / 3; layer++)
            {
                canvas.CopyPacked(rgb, layer);

                for (int index = 0; index < rgb.Length; index++)
                {
                    int channel = layer * 3 + index % 3;
                    int pixel = index / 3;
                    float value = canvas.GetThickness(pixel % canvas.Width, pixel / canvas.Width, channel);
                    Check(rgb[index] == (byte)(value * 255f + 0.5f), "Inconsistent rendering buffer.");
                }
            }
        }

        private static void CheckOverload()
        {
            var canvas = CreateCanvas();
            GlazeOrder order = new OrderBook().Create(0);

            for (int dab = 0; dab < 26; dab++)
            {
                canvas.Paint(0.61f, 0.69f, 0, Tap);
                canvas.Paint(0.61f, 0.69f, 5, Tap);
            }

            Check(GetRowMass(canvas, 0.54f) == 0f, "The lower row should be dry.");
            GlazeResult result = new GlazeKiln().Fire(canvas, order);
            Check(GetRowMass(canvas, 0.54f) > 0f && result.Runs01 > 0.01f, "Excess should run down the piece.");
        }

        private static float GetRowMass(GlazeCanvas canvas, float v)
        {
            float mass = 0f;

            for (int x = 0; x < canvas.Width; x++)
            {
                mass += canvas.GetTotal(x, (int)(canvas.Height * v));
            }

            return mass;
        }

        private static void CheckOrders()
        {
            var book = new OrderBook();
            var forms = new HashSet<VesselForm>();
            var motifs = new HashSet<GlazeMotif>();
            var colors = new HashSet<Pigment>();
            var palette = new HashSet<Pigment>();

            int formsCount = Enum.GetValues<VesselForm>().Length;
            int motifCount = Enum.GetValues<GlazeMotif>().Length;

            for (int i = 0; i < formsCount * motifCount; i++)
            {
                int unlocked = 0;

                if (i >= OrderBonus.FirstIndex)
                {
                    unlocked = OrderBonus.ExtraGlazes;
                }

                GlazeOrder order = book.Create(i, unlocked);
                GlazeOrder resumed = book.Create(i, unlocked);
                forms.Add(order.Form);
                motifs.Add(order.Motif);
                palette.Clear();
                int requested = 0;

                for (int channel = 0; channel < Channels; channel++)
                {
                    Pigment pigment = order.GetPigment(channel);
                    Check(palette.Add(pigment), "Duplicate pigment on tray.");
                    Check(pigment == resumed.GetPigment(channel), "Palette changed on resume.");

                    if (order.GetArea(channel) > 0)
                    {
                        colors.Add(pigment);
                        requested++;
                    }
                }

                Check(requested >= 2 && requested <= 4, "Unexpected colour count.");

                for (int y = 0; y < order.Height; y++)
                {
                    for (int x = 0; x < order.Width; x++)
                    {
                        int target = order.GetTarget(x, y);
                        Check(target == resumed.GetTarget(x, y), "Stencil changed on restart.");

                        if (y < order.Height * 0.15f || y > order.Height * 0.91f)
                        {
                            Check(target == GlazeOrder.Bare, "Motif reaches inaccessible clay.");
                        }
                    }
                }
            }

            Check(forms.Count == formsCount && motifs.Count == motifCount &&
                colors.Count == Enum.GetValues<Pigment>().Length, "Unreachable content.");
        }

        private static void CheckSpatialAccuracy()
        {
            var book = new OrderBook();
            var canvas = CreateCanvas();
            var kiln = new GlazeKiln();

            for (int i = 0; i < 14; i++)
            {
                GlazeOrder order = book.Create(i);
                Fill(canvas, order, 0, false);
                Check(GlazeAssessment.Measure(canvas, order).Score == 100, "Exact stencil did not score 100.");
                int clean = kiln.Fire(canvas, order).Score;
                Fill(canvas, order, 1, false);
                int wrong = kiln.Fire(canvas, order).Score;
                Fill(canvas, order, 0, true);
                int flooded = kiln.Fire(canvas, order).Score;
                Check(clean >= 95 && wrong <= 7 && flooded < 80, $"Scoring {i}: {clean}, {wrong}, {flooded}.");
                canvas.Clear();
                canvas.Paint(0.1f, 0.5f, 0, Tap);
                Check(GlazeAssessment.Measure(canvas, order).Score <= 1, "A single dab scored too high.");
            }
        }

        private static void CheckStencil()
        {
            var session = Begin();
            Check(session.Paint(0.5f, 0.95f, 0.2f) == false, "Stencil should keep the rim unglazed.");
            Apply(session, StudioCommand.SelectGlaze, 0);
            Check(session.Paint(0.55f, 0.45f, 0.25f), "Missed the first colour.");

            for (int y = 0; y < session.Coating.Height; y++)
            {
                for (int x = 0; x < session.Coating.Width; x++)
                {
                    if (session.Coating.GetTotal(x, y) > 0f)
                    {
                        Check(session.Order.GetTarget(x, y) == 0, "Stencil leaked across a boundary.");
                    }
                }
            }

            Apply(session, StudioCommand.SelectGlaze, 5);
            Check(session.Tool == PaintTool.Brush, "Off-pattern colours need a free brush.");
            Apply(session, StudioCommand.SelectTool, 0);
            Check(session.GlazeIndex == 0 && session.Tool == PaintTool.Stencil, "Restore a usable stencil.");
        }

        private static void CheckPaletteProgress()
        {
            StudioSession session = Begin();
            session.Paint(0.55f, 0.45f, 0.25f);
            session.EndStroke();
            PigmentCoverage initial = session.GetFrame().Coverage;
            Check(initial.GetPercent(0) > 0 && initial.GetPercent(1) == 0, "Incorrect partial coverage.");
            Apply(session, StudioCommand.SelectGlaze, 1);
            session.Paint(0.55f, 0.56f, 0.25f);
            session.Tick(0.24f);
            PigmentCoverage second = session.GetFrame().Coverage;
            Check(second.GetPercent(0) == initial.GetPercent(0) && second.GetPercent(1) > 0,
                "Painting another channel changed existing coverage.");
            session.EndStroke();
            Apply(session, StudioCommand.SelectTool, (int)PaintTool.Sponge);
            session.Paint(0.55f, 0.45f, 0.25f);
            session.EndStroke();
            Check(session.Coverage.GetPercent(0) < initial.GetPercent(0), "Sponge left stale progress.");
            Apply(session, StudioCommand.Undo);
            Check(session.Coverage.Equals(second), "Undo must restore all pigment percentages.");
            Apply(session, StudioCommand.Clear);
            Check(session.Coverage.Equals(default), "Washing the vessel must reset progress.");
            Apply(session, StudioCommand.Undo);
            Check(session.Coverage.Equals(second), "Undo after wash lost progress.");
        }

        private static void CheckWheel()
        {
            var session = new StudioSession(new MemoryStudioProgress());
            Check(session.Paint(0f, 0.5f, Tap) == false, "Cover must block input.");
            Apply(session, StudioCommand.Begin);
            Reject(session, StudioCommand.Fire);
            Reject(session, StudioCommand.Next);
            Reject(session, StudioCommand.SelectGlaze, 1.5f);
            Reject(session, StudioCommand.SelectTool, 3f);
            Reject(session, StudioCommand.SetSpin, float.NaN);
            Apply(session, StudioCommand.SetSpin, 4f);
            Check(session.Spin01 == 1f, "Wheel speed escaped range.");
            Check(session.Paint(float.NaN, 0.5f, Tap) == false, "Nonfinite position accepted.");
            Apply(session, StudioCommand.ToggleGuide);
            Check(session.IsGuideVisible == false, "Guide cannot be hidden.");
        }

        private static void CheckStrokeHistory()
        {
            var session = Begin();
            Apply(session, StudioCommand.SelectTool, 1);

            for (int i = 0; i < 7; i++)
            {
                session.Paint(i / 8f, 0.5f, Tap);
                session.Paint(i / 8f, 0.49f, Tap);
                session.EndStroke();
            }

            for (int i = 0; i < 5; i++)
            {
                Apply(session, StudioCommand.Undo);
            }

            Reject(session, StudioCommand.Undo);
            Check(session.Coating.IsPainted(), "Oldest strokes should survive.");
            Apply(session, StudioCommand.Clear);
            Check(session.Coating.IsPainted() == false, "Wash did not clear the canvas.");
            Apply(session, StudioCommand.Undo);
            Apply(session, StudioCommand.SelectTool, 2);
            Check(session.Paint(0f, 0.5f, 0.25f), "Sponge failed.");
            Check(session.Coating.GetTotal(0, session.Coating.Height / 2) == 0f, "Sponge left pigment.");
            Apply(session, StudioCommand.Undo);
            Check(session.Coating.GetTotal(0, session.Coating.Height / 2) > 0f, "Undo lost an erased stroke.");
        }

        private static void CheckPauseAndSettings()
        {
            var progress = new MemoryStudioProgress();
            var session = new StudioSession(progress);
            Apply(session, StudioCommand.Begin);
            Apply(session, StudioCommand.Pause);
            Check(session.Paint(0f, 0.55f, Tap) == false, "Paused strokes accepted.");
            Reject(session, StudioCommand.Fire);
            Apply(session, StudioCommand.SetMusic, -2f);
            Apply(session, StudioCommand.SetEffects, 0.52f);
            Apply(session, StudioCommand.ToggleLanguage);
            Apply(session, StudioCommand.Back);
            StudioProfile saved = new StudioSession(progress).GetFrame().Profile;
            Check(saved.Music == 0f && saved.Effects == 0.52f && saved.IsRussian == false, "Settings lost.");
            Apply(session, StudioCommand.Shop);
            Reject(session, StudioCommand.Purchase, 0);
            Reject(session, StudioCommand.SetSpin, 0);
            Apply(session, StudioCommand.Back);
            session.Suspend();
            Check(session.Panel == StudioPanel.Pause, "Backgrounding should pause the game.");
        }

        private static void CheckVolumeCommit()
        {
            var progress = new MemoryStudioProgress();
            var session = new StudioSession(progress);
            Reject(session, StudioCommand.SetMusic, 1f);
            Reject(session, StudioCommand.CommitEffects);
            Apply(session, StudioCommand.Pause);
            Apply(session, StudioCommand.SetMusic, 0.39f);
            Apply(session, StudioCommand.SetMusic, 0.23f);
            Check(progress.SaveCount == 0, "A slider wrote to storage during a drag.");
            Apply(session, StudioCommand.CommitMusic);
            Check(progress.SaveCount == 1 && progress.Profile.Music == 0.23f &&
                progress.Profile.Effects == 0.85f, "Changing music affected the sound effects.");
            Apply(session, StudioCommand.SetEffects, 0.24f);
            Apply(session, StudioCommand.SetEffects, 0f);
            Apply(session, StudioCommand.CommitEffects);
            Check(session.EffectsPreview == 0 && progress.Profile.Effects == 0f, "Played a muted preview.");
            Apply(session, StudioCommand.SetEffects, 0.61f);
            Check(session.EffectsPreview == 0, "A preview played before the end of the drag.");
            Apply(session, StudioCommand.CommitEffects);
            Check(session.EffectsPreview == 1 && progress.Profile.Music == 0.23f &&
                progress.Profile.Effects == 0.61f && session.TouchSequence == 0, "Wrong release feedback.");
            Apply(session, StudioCommand.Back);
            var restored = new StudioSession(progress);
            Check(restored.EffectsPreview == 0 && progress.SaveCount == 3, "Replayed feedback after reopening.");
        }

        private static void CheckFiring()
        {
            var session = Begin();
            Fill(session.Coating, session.Order, 0, false);
            Apply(session, StudioCommand.Fire);
            int version = session.Coating.Version;
            session.Tick(1f);
            Check(session.Coating.Version == version, "Melted too early.");
            Apply(session, StudioCommand.Pause);
            Check(session.Tick(20f) == false, "Firing progressed while paused.");
            Apply(session, StudioCommand.Back);
            session.Tick(3f);
            Check(session.Coating.Version == version + 1, "Glaze must melt once.");
            session.Tick(3f);
            Check(session.Coating.Version == version + 1 && session.Phase == StudioPhase.Result,
                "Firing did not finish cleanly.");
            Reject(session, StudioCommand.Fire);
        }

        private static void CheckDelivery()
        {
            var progress = new MemoryStudioProgress();
            var session = new StudioSession(progress);
            Apply(session, StudioCommand.Begin);
            GlazeOrder first = session.Order;
            FirePerfect(session);
            Apply(session, StudioCommand.Retry);
            Check(session.Order == first && progress.SaveCount == 0, "Retry changed the order or wallet.");
            FirePerfect(session);
            int reward = session.Reward;
            Apply(session, StudioCommand.Next);
            Reject(session, StudioCommand.Next);
            var restored = new StudioSession(progress);
            Check(reward > 0 && restored.GetFrame().Profile.Balance == reward, "Incorrect payment.");
            Check(restored.Order.Form == VesselForm.Bowl, "Next order was not saved.");
        }

        private static void CheckFills()
        {
            var progress = new MemoryStudioProgress
            {
                Profile = new StudioProfile(true) { Balance = 1000 }
            };

            var session = new StudioSession(progress);
            Apply(session, StudioCommand.Begin);
            Reject(session, StudioCommand.SelectTool, (int)PaintTool.Stamp);
            Apply(session, StudioCommand.SelectTool, (int)PaintTool.Fill);
            Check(session.Paint(0f, 0.99f, Tap) == false && session.GetFillsLeft() == 1, "Charged an empty tap.");
            int row = FindTargetRow(session.Order, 0, 0);
            float v = (row + 0.5f) / session.Order.Height;
            Check(session.Paint(0f, v, Tap), "Fill missed the first wave.");
            session.EndStroke();
            Check(session.Coverage.GetPercent(0) == 100 && session.Coverage.GetPercent(1) == 0,
                "Fill must cross the UV seam and stay within one channel.");
            Reject(session, StudioCommand.SelectTool, (int)PaintTool.Fill);
            Apply(session, StudioCommand.Clear);
            Apply(session, StudioCommand.Undo);
            Check(session.GetFillsLeft() == 0, "Undoing a wash refunded an earlier fill.");
            Apply(session, StudioCommand.Undo);
            Check(session.GetFillsLeft() == 1 && session.Coating.IsPainted() == false, "Fill was not refunded.");
            Apply(session, StudioCommand.Shop);
            Apply(session, StudioCommand.Purchase, (int)Upgrade.Fill);
            Apply(session, StudioCommand.Back);
            Apply(session, StudioCommand.SelectTool, (int)PaintTool.Fill);
            Check(session.GetFillsLeft() == 2 && session.Paint(0f, v, Tap), "Upgrade did not add a fill.");
            session.EndStroke();
            Check(session.Paint(0f, v, Tap) == false && session.GetFillsLeft() == 1, "Charged a duplicate tap.");
            session.EndStroke();
            var restored = new StudioSession(progress);
            Check(restored.GetFillsLeft() == 2, "Fill upgrade must persist.");

            var petals = new OrderBook().Create(5);
            GlazeCanvas canvas = CreateCanvas();
            int x = 0;

            while (x < petals.Width && FindTargetRow(petals, x, 0) < 0)
            {
                x++;
            }

            Check(x < petals.Width, "Cannot find flower.");
            int y = FindTargetRow(petals, x, 0);
            canvas.Paint((x + 0.5f) / petals.Width, (y + 0.5f) / petals.Height, 0, Tap, PaintTool.Fill, petals);
            int percent = GlazeAssessment.MeasurePigments(canvas, petals).GetPercent(0);
            Check(percent > 0 && percent < 100, "A fill must stop between separate flowers.");
        }

        private static int FindTargetRow(GlazeOrder order, int x, int channel)
        {
            for (int y = 0; y < order.Height; y++)
            {
                if (order.GetTarget(x, y) == channel)
                {
                    return y;
                }
            }

            return -1;
        }

        private static void CheckStamp()
        {
            var session = new StudioSession(new MemoryStudioProgress());
            Apply(session, StudioCommand.FreePaint);
            Reject(session, StudioCommand.SelectTool, (int)PaintTool.Fill);
            Apply(session, StudioCommand.SelectTool, (int)PaintTool.Stamp);
            Check(session.Paint(0f, 0.5f, Tap), "Missing stamp.");
            Check(session.Paint(0.5f, 0.5f, Tap) == false, "Holding a stamp made a second flower.");
            session.EndStroke();
            Check(session.Coating.GetTotal(0, 96) == 0f && session.Coating.GetTotal(0, 106) > 0f,
                "The flower needs petals and an open centre.");
            Check(session.Coating.GetTotal(383, 106) > 0f, "Stamp did not cross the UV seam.");
            Apply(session, StudioCommand.Undo);
            Check(session.Coating.IsPainted() == false, "Stamp must undo in one step.");
        }

        private static void CheckAlternatePalette()
        {
            var session = Begin();
            Reject(session, StudioCommand.SwapPalette);
            Apply(session, StudioCommand.Pause);
            Apply(session, StudioCommand.Leave);
            Apply(session, StudioCommand.FreePaint);

            var shapes = new HashSet<VesselForm>();

            for (int i = 0; i < Enum.GetValues<VesselForm>().Length; i++)
            {
                var colors = new HashSet<Pigment>();
                GlazeOrder original = session.Order;
                Check(shapes.Add(original.Form), "Repeated a shape in free painting.");
                session.Paint(0.25f, 0.50f, Tap);
                session.EndStroke();
                int version = session.Coating.Version;
                Apply(session, StudioCommand.SwapPalette);

                for (int channel = 0; channel < Channels; channel++)
                {
                    colors.Add(original.GetPigment(channel));
                    colors.Add(session.Order.GetPigment(channel));
                }

                Check(colors.Count == 12 && original.Form == session.Order.Form, "Expected two distinct palettes.");
                Apply(session, StudioCommand.SwapPalette);
                Check(session.Order == original && session.Coating.Version == version, "Swapping must be lossless.");
                Apply(session, StudioCommand.Undo);
                Check(session.Coating.IsPainted() == false, "Swapping colours should not consume stroke history.");
                Apply(session, StudioCommand.Next);
            }
        }

        private static void CheckStreak()
        {
            var progress = new MemoryStudioProgress();
            var session = new StudioSession(progress);
            Apply(session, StudioCommand.Begin);
            FirePerfect(session);
            int first = session.Reward;
            Apply(session, StudioCommand.Next);
            session = new StudioSession(progress);
            Apply(session, StudioCommand.Begin);
            FirePerfect(session);
            Check(session.Reward == first + UpgradeShop.StreakStep, "Missing streak bonus.");
            Apply(session, StudioCommand.Retry);
            Check(session.GetFrame().Profile.Streak == 1, "A retry must leave the streak intact.");
            Apply(session, StudioCommand.SelectTool, (int)PaintTool.Brush);
            session.Paint(0.5f, 0.5f, 0.2f);
            Apply(session, StudioCommand.Fire);
            session.Tick(StudioSession.FiringSeconds);
            Apply(session, StudioCommand.Next);
            Check(progress.Profile.Streak == 0, "A low score must reset the streak on delivery.");
        }

        private static void CheckShop()
        {
            var progress = new MemoryStudioProgress
            {
                Profile = new StudioProfile(true) { Balance = 10000 }
            };

            var session = new StudioSession(progress);
            Apply(session, StudioCommand.Shop);
            Reject(session, StudioCommand.Purchase, UpgradeShop.UpgradeCount);
            Reject(session, StudioCommand.Purchase, 0.5f);
            int expected = 10000;

            for (int i = 0; i < UpgradeShop.UpgradeCount; i++)
            {
                for (int level = 0; level < UpgradeShop.MaxLevel; level++)
                {
                    expected -= UpgradeShop.GetPrice((Upgrade)i, level);
                    Apply(session, StudioCommand.Purchase, i);
                }

                Reject(session, StudioCommand.Purchase, i);
            }

            var resumed = new StudioSession(progress);
            Check(resumed.GetFrame().Profile.Balance == expected, "Shop charged an incorrect amount.");
            Apply(resumed, StudioCommand.Begin);
            Fill(resumed.Coating, resumed.Order, 0, false);
            Apply(resumed, StudioCommand.Fire);
            resumed.Tick(2.5f);
            Check(resumed.Phase == StudioPhase.Result && resumed.Reward > 56, "Upgrades did not apply.");
        }

        private static void CheckFreePainting()
        {
            var progress = new MemoryStudioProgress();
            var session = new StudioSession(progress);
            Apply(session, StudioCommand.FreePaint);
            Apply(session, StudioCommand.Next);
            Reject(session, StudioCommand.SelectTool, 0);
            Reject(session, StudioCommand.ToggleGuide);
            session.Paint(0f, 0.5f, 0.1f);
            Reject(session, StudioCommand.Next);
            Apply(session, StudioCommand.Fire);
            session.Tick(10f);
            Apply(session, StudioCommand.Next);
            Check(progress.SaveCount == 0 && session.Reward == 0, "Free paint paid for a job.");
            Apply(session, StudioCommand.Pause);
            Apply(session, StudioCommand.Leave);
            Apply(session, StudioCommand.Begin);
            Check(session.IsFree == false && session.Order.Form == VesselForm.Cup, "Free paint consumed an order.");
        }

        private static void CheckLongSession()
        {
            var progress = new MemoryStudioProgress();
            var session = new StudioSession(progress);
            Apply(session, StudioCommand.Begin);

            for (int i = 0; i < 25; i++)
            {
                FirePerfect(session);
                Apply(session, StudioCommand.Next);
                Check(session.Phase == StudioPhase.Painting && progress.Profile.AcceptedOrders == i + 1,
                    "Unexpected terminal state.");
            }
        }

        private static void CheckRecovery()
        {
            var progress = new MemoryStudioProgress
            {
                Profile = new StudioProfile(true)
                {
                    AcceptedOrders = int.MaxValue, Balance = -1, Record = 150, Stencil = -1,
                    Kiln = 400, Music = float.NaN, Effects = -1f
                }
            };

            var session = new StudioSession(progress);
            StudioProfile profile = session.GetFrame().Profile;
            Check(profile.Balance == 0 && profile.Record == 100 && profile.Kiln == UpgradeShop.MaxLevel &&
                profile.Stencil == 0 && float.IsFinite(profile.Music) && profile.Effects == 0f,
                "Failed to normalize progress.");
            Apply(session, StudioCommand.Begin);
            FirePerfect(session);
            Apply(session, StudioCommand.Next);
            Check(session.GetFrame().Profile.AcceptedOrders == 0, "Index should wrap before overflowing.");
        }

        private static StudioSession Begin()
        {
            var session = new StudioSession(new MemoryStudioProgress());
            Apply(session, StudioCommand.Begin);
            return session;
        }

        private static GlazeCanvas CreateCanvas()
        {
            return new GlazeCanvas(StudioSession.CanvasWidth, StudioSession.CanvasHeight);
        }

        private static void FirePerfect(StudioSession session)
        {
            Fill(session.Coating, session.Order, 0, false);
            Apply(session, StudioCommand.Fire);
            session.Tick(StudioSession.FiringSeconds);
            Check(session.Phase == StudioPhase.Result, "A fired piece must open its result.");
        }

        private static void Fill(GlazeCanvas canvas, GlazeOrder order, int offset, bool isFlooded)
        {
            var thickness = new float[canvas.Width * canvas.Height * Channels];

            for (int y = 0; y < canvas.Height; y++)
            {
                for (int x = 0; x < canvas.Width; x++)
                {
                    int target = order.GetTarget(x, y);

                    if (target == GlazeOrder.Bare && isFlooded == false)
                    {
                        continue;
                    }

                    int channel = (Math.Max(0, target) + offset) % Channels;
                    thickness[(y * canvas.Width + x) * Channels + channel] = 0.53f;
                }
            }

            canvas.Replace(thickness);
        }

        private static void Apply(StudioSession session, StudioCommand command, float value = 0f)
        {
            Check(session.Apply(new StudioAction(command, value)), $"Expected the workshop to accept {command}.");
        }

        private static void Reject(StudioSession session, StudioCommand command, float value = 0f)
        {
            Check(session.Apply(new StudioAction(command, value)) == false, $"Unexpected command {command}.");
        }

        private static void Check(bool isTrue, string failure)
        {
            if (isTrue == false)
            {
                throw new InvalidOperationException(failure);
            }
        }
    }
}
