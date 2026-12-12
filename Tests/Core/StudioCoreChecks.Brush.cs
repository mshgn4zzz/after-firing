using System;
using System.Collections.Generic;
using System.Numerics;
using AfterFiring.Application;
using AfterFiring.Domain;

namespace AfterFiring.Tests
{
    public partial class StudioCoreChecks
    {
        private static void CheckRepeatingStencil()
        {
            StudioSession session = Begin();
            Apply(session, StudioCommand.SelectTool, (int)PaintTool.Stencil);
            Check(session.GetFrame().Tip == BrushTip.Repeat, "Missing repeat option on the order stencil.");
            Check(session.Paint(0.55f, 0.45f, 0.25f), "Missed the first repeat.");
            session.EndStroke();

            GlazeCanvas coating = session.Coating;
            int repeat = session.Order.Repeat;
            var segments = new bool[repeat];

            for (int y = 0; y < coating.Height; y++)
            {
                for (int x = 0; x < coating.Width; x++)
                {
                    if (coating.GetTotal(x, y) <= 0f)
                    {
                        continue;
                    }

                    Check(session.Order.GetTarget(x, y) == 0, "A repeated stroke escaped the stencil.");
                    segments[x * repeat / coating.Width] = true;
                }
            }

            foreach (bool isCovered in segments)
            {
                Check(isCovered, "The brush missed a sector of the order.");
            }

            Apply(session, StudioCommand.Undo);
            Check(coating.IsPainted() == false && session.GetFillsLeft() == 1, "Undo lost a fill or a sector.");
            Apply(session, StudioCommand.SelectGlaze, 5);
            Check(session.Tool == PaintTool.Brush && session.Tip == BrushTip.Standard,
                "Automatic brush selection retained a repeating stencil.");
            Apply(session, StudioCommand.SelectTool, (int)PaintTool.Brush);
            Check(session.Tip == BrushTip.Standard, "A free brush attachment leaked into an order.");
        }

        private static void CheckFreeTips()
        {
            var session = new StudioSession(new MemoryStudioProgress());
            Apply(session, StudioCommand.FreePaint);
            Apply(session, StudioCommand.SelectTool, (int)PaintTool.Brush);
            Apply(session, StudioCommand.SelectGlaze, 5);
            Check(session.Tip == BrushTip.Ribbon && session.Paint(0f, 0.5f, 0.13f), "Missing twin brush.");
            session.EndStroke();

            GlazeCanvas coating = session.Coating;
            Check(coating.GetThickness(0, 87, 5) > 0.8f && coating.GetThickness(0, 104, 0) > 0.8f &&
                coating.GetTotal(0, 95) == 0f, "We need two separate lines, including a wrapped palette index.");
            Apply(session, StudioCommand.SelectTool, (int)PaintTool.Sponge);
            Apply(session, StudioCommand.SelectTool, (int)PaintTool.Sponge);
            Check(session.Tip == BrushTip.Scribe && session.Paint(0f, 0.455f, 0.2f), "No fine groove.");
            session.EndStroke();
            Check(coating.GetTotal(0, 87) == 0f && coating.GetTotal(0, 104) > 0.8f,
                "Scribing one line erased its neighbour.");
            Apply(session, StudioCommand.Undo);
            Check(coating.GetTotal(0, 87) > 0.8f, "Scribe undo lost the first ribbon.");
            Apply(session, StudioCommand.Undo);
            Check(coating.IsPainted() == false, "Ribbon took two undos.");
            Apply(session, StudioCommand.Next);
            Check(session.Tip == BrushTip.Standard, "New clay retained the previous attachment.");
        }

        private static void CheckMarbling()
        {
            var session = new StudioSession(new MemoryStudioProgress());
            Apply(session, StudioCommand.FreePaint);
            Apply(session, StudioCommand.SelectTool, (int)PaintTool.Detail);
            Check(session.Paint(0.967f, 0.5f, 0.19f), "No ink on the liner.");
            session.EndStroke();
            Apply(session, StudioCommand.SelectTool, (int)PaintTool.Detail);
            Apply(session, StudioCommand.SelectGlaze, 3);
            Check(session.Tip == BrushTip.Marble && session.Paint(0.967f, 0.5f, Tap) == false,
                "A stationary marbling point deposited colour.");

            GlazeCanvas coating = session.Coating;
            int version = coating.Version;
            session.BreakContact();
            Check(session.Paint(0.022f, 0.5f, Tap) == false && version == coating.Version,
                "A jump across the handle dragged wet glaze.");
            session.EndStroke();

            session.Paint(0.967f, 0.5f, Tap);
            Check(session.Paint(0.022f, 0.5f, Tap), "Could not drag wet glaze through the seam.");
            session.EndStroke();
            Check(coating.GetThickness(8, 96, 0) > 0.1f && coating.GetThickness(8, 96, 3) == 0f,
                "Marbling must move an existing pigment without depositing the selected colour.");
            Check(coating.GetTotal(192, 96) == 0f, "A short drag crossed the back of the vessel.");
            CheckPacked(coating);
            Apply(session, StudioCommand.Undo);
            Check(coating.GetTotal(8, 96) == 0f && coating.GetThickness(371, 96, 0) > 0.8f,
                "Marbling could not be undone as one movement.");
            Apply(session, StudioCommand.Undo);
            Check(coating.IsPainted() == false, "A stationary point consumed an undo.");
            Check(coating.Pull(Vector2.Zero, Vector2.One) == false, "Empty clay should stay clean.");
        }

        private static void CheckPrints()
        {
            var session = new StudioSession(new MemoryStudioProgress());
            Apply(session, StudioCommand.FreePaint);
            var prints = new HashSet<string>();
            BrushTip[] variants = { BrushTip.Standard, BrushTip.Leaves, BrushTip.Fish, BrushTip.Sun };

            foreach (BrushTip variant in variants)
            {
                Apply(session, StudioCommand.SelectTool, (int)PaintTool.Stamp);
                Check(session.Tip == variant, "Unexpected stamp order.");
                Check(session.Paint(0f, 0.5f, Tap), "Missing print on the seam.");
                Check(session.Paint(0.5f, 0.5f, Tap) == false, "Holding a stamp repeated the print.");
                session.EndStroke();
                Check(prints.Add(GetPrintHash(session.Coating)), "Different stamp shapes produced identical prints.");
                Apply(session, StudioCommand.Undo);
                Check(session.Coating.IsPainted() == false, "A stamp consumed more than one undo.");
            }

            Apply(session, StudioCommand.SelectTool, (int)PaintTool.Stamp);
            Check(session.Tip == BrushTip.Standard, "No return to the original flower.");

            var leaf = new LeafStroke(-0.15f, -0.78f, -0.04f, 2);
            var print = new LeafPrint(leaf, LeafStroke.GetSample(1));

            Check(session.Coating.PressStamp(0f, 0.5f, 0, session.Order, BrushTip.Leaves, print),
                "Missing personal leaves.");
            Check(prints.Add(GetPrintHash(session.Coating)), "Hand-drawn leaves lost their shape on the wheel.");
        }

        private static string GetPrintHash(GlazeCanvas coating)
        {
            var bytes = new byte[coating.Width * coating.Height * 3];
            coating.CopyPacked(bytes, 0);

            return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
        }
    }
}
