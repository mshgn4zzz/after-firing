using System;
using AfterFiring.Application;
using AfterFiring.Domain;

namespace AfterFiring.Tests
{
    public partial class StudioCoreChecks
    {
        private static void CheckSizeSelection()
        {
            var progress = new MemoryStudioProgress
            {
                Profile = new StudioProfile(true) { BrushWidth = default, SpongeWidth = (BrushSize)77, Balance = 55 }
            };

            var studio = new StudioSession(progress);
            Reject(studio, StudioCommand.SelectBrushSize, (int)BrushSize.Fine);
            Apply(studio, StudioCommand.Begin);
            float stencilScale = studio.GetBrushScale();
            Reject(studio, StudioCommand.SelectBrushSize, (int)BrushSize.Wide);
            Apply(studio, StudioCommand.SelectTool, (int)PaintTool.Brush);
            Check(studio.GetFrame().StrokeSize == BrushSize.Fine, "An old profile needs a usable default.");
            Reject(studio, StudioCommand.SelectBrushSize, (int)BrushSize.Fixed);
            Reject(studio, StudioCommand.SelectBrushSize, 1.1f);
            Reject(studio, StudioCommand.SelectBrushSize, -1f);
            Reject(studio, StudioCommand.SelectBrushSize, (int)BrushSize.Wide + 1);
            Reject(studio, StudioCommand.SelectBrushSize, float.NaN);
            Reject(studio, StudioCommand.SelectBrushSize, (int)BrushSize.Fine);
            Check(progress.SaveCount == 0, "Invalid or repeated selections caused a write.");

            Apply(studio, StudioCommand.SelectBrushSize, (int)BrushSize.Hairline);
            Apply(studio, StudioCommand.SelectGlaze, 1);
            Apply(studio, StudioCommand.Pause);
            Reject(studio, StudioCommand.SelectBrushSize, (int)BrushSize.Wide);
            Apply(studio, StudioCommand.Back);
            Apply(studio, StudioCommand.SelectTool, (int)PaintTool.Sponge);
            Check(studio.GetBrushSize() == BrushSize.Fine, "Invalid sponge size or inherited brush width.");
            Apply(studio, StudioCommand.SelectBrushSize, (int)BrushSize.Medium);
            Apply(studio, StudioCommand.SelectGlaze, 0);
            Check(studio.GetBrushSize() == BrushSize.Hairline, "Palette selection reset the brush size.");
            Apply(studio, StudioCommand.SelectTool, (int)PaintTool.Stencil);
            Check(studio.GetBrushScale() == stencilScale, "Changing the brush resized the stencil.");
            Check(studio.GetFrame().IsUndoAvailable == false && studio.Record.Count == 0 && studio.GetFillsLeft() == 1,
                "A size choice consumed a stroke or a fill.");
            Check(progress.SaveCount == 2 && progress.Profile.Balance == 55, "Sizes must be free and persistent.");

            var restored = new StudioSession(progress);
            Apply(restored, StudioCommand.FreePaint);
            Check(restored.GetBrushSize() == BrushSize.Hairline, "Brush width was not restored.");
            Apply(restored, StudioCommand.SelectTool, (int)PaintTool.Brush);
            Reject(restored, StudioCommand.SelectBrushSize, (int)BrushSize.Wide);
            Apply(restored, StudioCommand.SelectTool, (int)PaintTool.Sponge);
            Check(restored.GetBrushSize() == BrushSize.Medium, "Sponge width was not restored.");
            Apply(restored, StudioCommand.SelectTool, (int)PaintTool.Sponge);
            Reject(restored, StudioCommand.SelectBrushSize, (int)BrushSize.Fine);
        }

        private static void CheckStrokeSpacing()
        {
            int previous = 0;

            for (BrushSize size = BrushSize.Hairline; size <= BrushSize.Wide; size++)
            {
                StudioSession studio = Begin();
                Apply(studio, StudioCommand.SelectTool, (int)PaintTool.Brush);
                studio.Apply(new StudioAction(StudioCommand.SelectBrushSize, (int)size));
                GlazeCanvas coating = studio.Coating;
                studio.Paint(0.94f, 0.5f, Tap);
                studio.Paint(0.06f, 0.5f, Tap);
                studio.EndStroke();
                int rows = CountWetRows(coating, 0);
                Check(rows > previous, $"The {size} brush did not produce a wider stroke.");
                previous = rows;
                Check(coating.GetTotal(coating.Width / 2, coating.Height / 2) == 0f, "Wrapped across the back.");

                for (int x = -17; x <= 17; x++)
                {
                    Check(coating.GetThickness(x, coating.Height / 2, 0) > 0.35f, $"Gap at {x} with {size}.");
                }

                CheckPacked(coating);
                Apply(studio, StudioCommand.Undo);
                Check(coating.IsPainted() == false && studio.GetBrushSize() == size,
                    "Interpolation consumed multiple undo entries or undid the size.");
                studio.Paint(0.1f, 0.5f, Tap);
                studio.BreakContact();
                studio.Paint(0.4f, 0.5f, Tap);
                studio.EndStroke();
                Check(coating.GetTotal(coating.Width / 4, coating.Height / 2) == 0f,
                    "The brush painted through a handle.");
            }

            GlazeCanvas fast = TraceBand(30);
            GlazeCanvas slow = TraceBand(120);

            for (int x = 0; x < fast.Width; x++)
            {
                int row = fast.Height / 2;
                float high = fast.GetTotal(x, row);
                float low = slow.GetTotal(x, row);
                Check(high > 0.35f && MathF.Abs(high - low) < 0.03f, "Line density depends on frame rate.");
            }
        }

        private static GlazeCanvas TraceBand(int frames)
        {
            StudioSession studio = Begin();
            Apply(studio, StudioCommand.SelectTool, (int)PaintTool.Brush);
            Apply(studio, StudioCommand.SelectBrushSize, (int)BrushSize.Hairline);

            for (int i = 0; i <= frames; i++)
            {
                studio.Paint(i / (float)frames, 0.5f, 1f / frames);
            }

            studio.EndStroke();
            return studio.Coating;
        }

        private static int CountWetRows(GlazeCanvas coating, int column)
        {
            int rows = 0;

            for (int row = 0; row < coating.Height; row++)
            {
                if (coating.GetTotal(column, row) > 0.1f)
                {
                    rows++;
                }
            }

            return rows;
        }

        private static void CheckSpongeEdge()
        {
            StudioSession studio = Begin();
            Apply(studio, StudioCommand.SelectTool, (int)PaintTool.Brush);
            Apply(studio, StudioCommand.SelectBrushSize, (int)BrushSize.Hairline);
            GlazeCanvas coating = studio.Coating;
            const int Edge = 161;
            const int Adjacent = Edge + 5;
            float upper = (Adjacent + 0.5f) / coating.Height;
            float lower = (Edge + 0.5f) / coating.Height;
            studio.Paint(0.8f, lower, Tap);
            studio.Paint(0.2f, lower, Tap);
            studio.EndStroke();
            Check(studio.Coverage.IsOutsideContour, "No warning on a visible spill.");
            Apply(studio, StudioCommand.SelectGlaze, 4);
            studio.Paint(0.8f, upper, Tap);
            studio.Paint(0.2f, upper, Tap);
            studio.EndStroke();
            Apply(studio, StudioCommand.SelectTool, (int)PaintTool.Sponge);
            Apply(studio, StudioCommand.SelectBrushSize, (int)BrushSize.Hairline);

            float before = coating.GetThickness(0, Adjacent, 4);
            studio.Paint(0.18f, lower, Tap);
            studio.Paint(0.82f, lower, Tap);
            studio.EndStroke();

            for (int column = -50; column <= 50; column++)
            {
                Check(coating.GetTotal(column, Edge) == 0f, "The sponge missed the center of the stray line.");
                Check(coating.GetThickness(column, Adjacent, 4) > 0.35f, "The sponge damaged a neighboring color.");
            }

            Check(coating.GetThickness(0, Adjacent, 4) == before, "Nearby line lost pigment.");
            Apply(studio, StudioCommand.Undo);
            Check(coating.GetTotal(0, Edge) > 0.35f, "Undo failed to restore a thin line.");
            Apply(studio, StudioCommand.Clear);
            Check(studio.Coverage.IsOutsideContour == false, "A spill outlived its paint.");
        }

        private static void CheckBrushOnlyWaves()
        {
            GlazeResult steady = PaintWaves(2, 0f, 94);
            Check(steady.Score >= 92 && steady.Precision01 > 0.94f, $"Brush-only wave scored {steady.Score}.");

            GlazeResult uneven = PaintWaves(4, 1.2f, 80);
            Check(uneven.Score >= 85 && uneven.Precision01 > 0.92f, $"Uneven wave scored {uneven.Score}.");
            Console.WriteLine($"Brush-only waves after firing: {steady.Score}% steady, {uneven.Score}% uneven.");
        }

        private static GlazeResult PaintWaves(int columnStep, float deviationRows, int minimumCoverage)
        {
            StudioSession studio = Begin();
            Apply(studio, StudioCommand.SelectTool, (int)PaintTool.Brush);

            for (int channel = 0; channel < 3; channel++)
            {
                Apply(studio, StudioCommand.SelectGlaze, channel);

                if (channel == 2)
                {
                    Apply(studio, StudioCommand.SelectBrushSize, (int)BrushSize.Hairline);
                }

                for (int pass = 0; pass < 3; pass++)
                {
                    DrawWave(studio, channel, pass, columnStep, deviationRows);
                }

                int coverage = studio.Coverage.GetPercent(channel);
                Check(coverage >= minimumCoverage, $"Brush-only wave {channel} only reached {coverage}%.");
            }

            Check(studio.Record.Count == 9 && studio.GetFillsLeft() == 1, "Unexpected brush charges.");
            Apply(studio, StudioCommand.Fire);
            studio.Tick(StudioSession.FiringSeconds);
            return studio.CurrentResult;
        }

        private static void DrawWave(StudioSession studio, int channel, int pass, int columnStep, float deviationRows)
        {
            const float PeriodColumns = 24f;
            GlazeOrder order = studio.Order;

            for (int column = 0; column <= order.Width; column += columnStep)
            {
                int x = column % order.Width;
                int first = FindTargetRow(order, x, channel);
                Check(first >= 0, "Expected a continuous wave.");
                int end = first + 1;

                while (end < order.Height && order.GetTarget(x, end) == channel)
                {
                    end++;
                }

                float y = first + (end - first) * (pass + 0.5f) / 3f;
                float phase = column / PeriodColumns + (pass + channel) / 3f;
                y += deviationRows * MathF.Sin(phase * 2f * MathF.PI);
                studio.Paint((x + 0.5f) / order.Width, y / order.Height, Tap);
            }

            studio.EndStroke();
        }
    }
}
