using System;
using AfterFiring.Application;
using AfterFiring.Domain;

namespace AfterFiring.Tests
{
    public class StudioCoreChecks
    {
        private const int RingSamples = 100;
        private const float TapSeconds = 1f / 60f;

        public static void Main()
        {
            WrapAndAccumulateCoat();
            KeepPackedCoatingInSyncWithThickness();
            FireVisibleRunsBelowOverloadedGlaze();
            AssessIntentionalRegionsAndColors();
            PreventCommandsOutsideTheirPhase();
            UpdateKilnExactlyOnceAndKeepResult();
            RetryOrderWithoutPersistingIt();
            CompleteWorkshopAndResumeAcceptedOrders();
            Console.WriteLine("Passed 8 After Firing core checks.");
        }

        private static void WrapAndAccumulateCoat()
        {
            GlazeCanvas coating = CreateCoating();
            Check(coating.Paint(0f, 0.60f, 1, TapSeconds), "An initial dab must deposit pigment.");
            int row = (int)(0.60f * coating.Height);
            float firstDab = coating.GetThickness(0, row, 1);
            Check(firstDab > 0f, "The touched texel must carry pigment.");
            Check(coating.GetThickness(coating.Width - 1, row, 1) > 0f,
                "The dab must carry continuously across the UV seam.");

            for (int dab = 0; dab < 12; dab++)
            {
                coating.Paint(1f, 0.60f, 1, TapSeconds);
            }

            float finalCoat = coating.GetThickness(0, row, 1);
            Check(finalCoat > firstDab * 8f, "Holding a touch must build a thicker glaze.");

            byte[] rgb = new byte[coating.Width * coating.Height * GlazeCanvas.ChannelCount];
            coating.CopyPacked(rgb);
            int index = row * coating.Width * GlazeCanvas.ChannelCount;
            Check(rgb[index] == 0 && rgb[index + 1] > 100 && rgb[index + 2] == 0,
                "Packed RGB channels must correspond to the actual pigments.");
        }

        private static void KeepPackedCoatingInSyncWithThickness()
        {
            GlazeCanvas coating = CreateCoating();
            byte[] rgb = new byte[coating.Width * coating.Height * GlazeCanvas.ChannelCount];

            Check(coating.Paint(0.99f, 0.61f, 0, TapSeconds), "Painting across the seam must change the coat.");
            Check(coating.Paint(0.02f, 0.65f, 2, TapSeconds), "A second pigment must change its own channel.");
            CheckPackedMatchesThickness(coating, rgb);

            float[] replacement = new float[rgb.Length];
            replacement[0] = 0.5f;
            replacement[1] = -0.5f;
            replacement[2] = 1.5f;
            replacement[^1] = 0.25f;
            coating.Replace(replacement);
            CheckPackedMatchesThickness(coating, rgb);
            Check(rgb[0] == 128 && rgb[1] == 0 && rgb[2] == 255 && rgb[^1] == 64,
                "Packing must round clamped amounts to the nearest byte.");

            Check(coating.Clear(), "Clearing a replaced coat must succeed.");
            CheckPackedMatchesThickness(coating, rgb);
            Check(rgb[0] == 0 && rgb[2] == 0 && rgb[^1] == 0, "Clearing must zero the rendering buffer.");
        }

        private static void CheckPackedMatchesThickness(GlazeCanvas coating, byte[] rgb)
        {
            coating.CopyPacked(rgb);
            int index = 0;
            for (int row = 0; row < coating.Height; row++)
            {
                for (int column = 0; column < coating.Width; column++)
                {
                    for (int channel = 0; channel < GlazeCanvas.ChannelCount; channel++)
                    {
                        float thickness = coating.GetThickness(column, row, channel);
                        byte expected = (byte)(thickness * byte.MaxValue + 0.5f);
                        if (rgb[index] != expected)
                        {
                            throw new InvalidOperationException($"Pigment byte {index} must match the stored amount.");
                        }

                        index++;
                    }
                }
            }
        }

        private static void FireVisibleRunsBelowOverloadedGlaze()
        {
            GlazeCanvas coating = CreateCoating();
            GlazeOrder order = GetFirstOrder();
            for (int dab = 0; dab < 25; dab++)
            {
                coating.Paint(0.61f, 0.69f, order.FirstGlaze, TapSeconds);
                coating.Paint(0.61f, 0.69f, order.SecondGlaze, TapSeconds);
            }

            int row = (int)(0.54f * coating.Height);
            Check(GetRowMass(coating, row) < 0.01f, "Below the brush there must be bare clay before firing.");
            GlazeResult result = new GlazeKiln().Fire(coating, order);
            Check(result.Runs01 > 0.05f && GetRowMass(coating, row) > 0.05f,
                "Thick glaze must run visibly down into the area beneath the brush.");
        }

        private static void AssessIntentionalRegionsAndColors()
        {
            GlazeOrder order = GetFirstOrder();
            GlazeCanvas preferred = CreateCoating();
            PaintOrderBand(preferred, order);

            GlazeCanvas stainedRim = CreateCoating();
            PaintOrderBand(stainedRim, order);
            PaintRing(stainedRim, 0.96f, order.SecondGlaze, 0.020f);

            GlazeCanvas singleColor = CreateCoating();
            PaintRing(singleColor, order.BandBottom + 0.055f, order.FirstGlaze, 0.023f);
            PaintRing(singleColor, order.BandTop - 0.055f, order.FirstGlaze, 0.023f);

            GlazeKiln kiln = new GlazeKiln();
            GlazeResult clean = kiln.Fire(preferred, order);
            GlazeResult stain = kiln.Fire(stainedRim, order);
            GlazeResult solitary = kiln.Fire(singleColor, order);
            Check(clean.Score >= 80 && clean.Mix01 > 0.90f && clean.Rim01 > 0.99f,
                $"A thin two-color belt with clean rim must rate well. Score: {clean.Score}.");
            Check(clean.Score > stain.Score && clean.Rim01 - stain.Rim01 > 0.60f,
                "Glazing the requested matte rim must hurt the result.");
            Check(clean.Score > solitary.Score && solitary.Mix01 == 0f,
                "A one-pigment belt misses the requested two-color overlap.");
        }

        private static void PreventCommandsOutsideTheirPhase()
        {
            StudioSession session = new StudioSession(new MemoryStudioProgress());
            Check(session.GetFrame().Phase == StudioPhase.Cover, "The workshop must start on its cover.");
            Check(session.Paint(0.5f, 0.5f, TapSeconds) == false, "Cover gestures cannot paint the waiting vessel.");
            Apply(session, StudioCommand.Begin);
            Check(session.Apply(new StudioAction(StudioCommand.Fire)) == false,
                "Bare clay cannot be sent to glaze firing.");
            Check(session.Apply(new StudioAction(StudioCommand.SelectGlaze, 1.5f)) == false,
                "A glaze selection must name a real swatch.");
            Apply(session, StudioCommand.SetSpin, 4f);
            Check(session.GetFrame().Spin01 == 1f, "The requested speed must stay in the wheel range.");
            Check(session.Paint(float.NaN, 0.5f, TapSeconds) == false,
                "Invalid hits must leave the texture untouched.");
            Paint(session);
            Apply(session, StudioCommand.Clear);
            Check(session.GetFrame().IsPainted == false, "Cleaning must immediately empty the editable coat.");
            Check(session.Apply(new StudioAction(StudioCommand.Next)) == false, "An unfired order cannot advance.");
        }

        private static void UpdateKilnExactlyOnceAndKeepResult()
        {
            StudioSession session = new StudioSession(new MemoryStudioProgress());
            Apply(session, StudioCommand.Begin);
            Paint(session);
            Apply(session, StudioCommand.Fire);
            int wetVersion = session.Coating.Version;
            Check(session.Tick(1f) && session.GetFrame().Phase == StudioPhase.Firing,
                "Early heat must keep firing active.");
            Check(session.Coating.Version == wetVersion, "Early heating must preserve the wet map.");
            Check(session.Paint(0.5f, 0.5f, TapSeconds) == false, "Firing must lock out painting.");
            Check(session.Tick(3f) && session.Coating.Version == wetVersion + 1,
                "The glaze must melt once at temperature.");
            session.Tick(3f);
            StudioFrame fired = session.GetFrame();
            Check(fired.Phase == StudioPhase.Result && fired.Heat01 == 1f && fired.Result.Score > 0,
                "The firing must finish and keep its assessment.");
            Check(session.Coating.Version == wetVersion + 1, "Cooling and inspection must preserve the final map.");
        }

        private static void RetryOrderWithoutPersistingIt()
        {
            MemoryStudioProgress progress = new MemoryStudioProgress();
            StudioSession session = new StudioSession(progress);
            Apply(session, StudioCommand.Begin);
            PaintAndFire(session);
            int index = session.GetFrame().OrderIndex;
            Apply(session, StudioCommand.Retry);
            StudioFrame frame = session.GetFrame();
            Check(frame.Phase == StudioPhase.Painting && frame.OrderIndex == index && frame.IsPainted == false,
                "Retry must retain the order and return clean clay.");
            Check(progress.SaveCount == 0, "A discarded attempt must leave progress alone.");
        }

        private static void CompleteWorkshopAndResumeAcceptedOrders()
        {
            MemoryStudioProgress progress = new MemoryStudioProgress();
            StudioSession first = new StudioSession(progress);
            Apply(first, StudioCommand.Begin);
            PaintAndFire(first);
            Apply(first, StudioCommand.Next);
            Check(progress.AcceptedOrders == 1 && progress.SaveCount == 1, "Accepting a fired order must save it.");

            StudioSession resumed = new StudioSession(progress);
            Apply(resumed, StudioCommand.Begin);
            Check(resumed.GetFrame().Order.Form == VesselForm.Bowl,
                "The second order must resume from the saved progress.");
            PaintAndFire(resumed);
            Apply(resumed, StudioCommand.Next);
            Check(resumed.GetFrame().Order.Form == VesselForm.Vase, "The third order must use the final vessel.");
            PaintAndFire(resumed);
            Apply(resumed, StudioCommand.Next);
            Check(resumed.GetFrame().Phase == StudioPhase.Complete && resumed.GetFrame().CompletedCount == 3,
                "Accepting three fired orders must complete the workshop.");
            Apply(resumed, StudioCommand.Begin);
            Check(resumed.GetFrame().Order.Form == VesselForm.Cup && resumed.GetFrame().CompletedCount == 3,
                "Replay must start from the first order while retaining prior completion.");
        }

        private static GlazeCanvas CreateCoating()
        {
            return new GlazeCanvas(StudioSession.CanvasWidth, StudioSession.CanvasHeight);
        }

        private static GlazeOrder GetFirstOrder()
        {
            StudioSession session = new StudioSession(new MemoryStudioProgress());
            return session.GetFrame().Order;
        }

        private static void PaintOrderBand(GlazeCanvas coating, GlazeOrder order)
        {
            float lowerStroke = order.BandBottom + 0.055f;
            float upperStroke = order.BandTop - 0.055f;
            PaintRing(coating, lowerStroke, order.FirstGlaze, 0.013f);
            PaintRing(coating, lowerStroke, order.SecondGlaze, 0.013f);
            PaintRing(coating, upperStroke, order.FirstGlaze, 0.013f);
            PaintRing(coating, upperStroke, order.SecondGlaze, 0.013f);
        }

        private static void PaintRing(GlazeCanvas coating, float v, int channel, float seconds)
        {
            for (int index = 0; index < RingSamples; index++)
            {
                coating.Paint((float)index / RingSamples, v, channel, seconds);
            }
        }

        private static float GetRowMass(GlazeCanvas coating, int row)
        {
            float mass = 0f;
            for (int column = 0; column < coating.Width; column++)
            {
                mass += coating.GetThickness(column, row, 0) + coating.GetThickness(column, row, 1) +
                    coating.GetThickness(column, row, 2);
            }

            return mass;
        }

        private static void PaintAndFire(StudioSession session)
        {
            Paint(session);
            Apply(session, StudioCommand.Fire);
            session.Tick(StudioSession.FiringSeconds);
            Check(session.GetFrame().Phase == StudioPhase.Result, "A fired piece must open its result.");
        }

        private static void Paint(StudioSession session)
        {
            GlazeOrder order = session.GetFrame().Order;
            Check(session.Paint(0.5f, (order.BandBottom + order.BandTop) * 0.5f, TapSeconds),
                "Painting an active order must deposit the selected glaze.");
        }

        private static void Apply(StudioSession session, StudioCommand command, float value = 0f)
        {
            Check(session.Apply(new StudioAction(command, value)), $"Expected the workshop to accept {command}.");
        }

        private static void Check(bool isTrue, string message)
        {
            if (isTrue == false)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
