using System.Collections;
using AfterFiring.Application;
using AfterFiring.Domain;
using AfterFiring.Infrastructure;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using FingerPhase = UnityEngine.InputSystem.TouchPhase;

namespace AfterFiring.Editor.QA
{
    public partial class AfterFiringSmokeRun
    {
        private IEnumerator ExerciseSizes()
        {
            yield return TapTable("Begin order");
            yield return Wait(46);
            Require(GameObject.Find("Stroke widths") == null, "A stencil does not need a width selector.");
            Capture("21-stencil");
            yield return WaitForCupHandle();
            SetWheel(0f);
            yield return Wait(20);
            yield return TapTable("Tool 1");
            Require(_studio.GetFrame().StrokeSize == BrushSize.Fine, "The default brush is too wide.");
            Capture("21-brush");
            yield return TapTable("Glaze 3");
            yield return TapTable("Size Hairline");
            Require(_studio.GetFrame().StrokeSize == BrushSize.Hairline, "Missed the thinnest size.");
            yield return TraceWave();
            GlazeResult match = GlazeAssessment.Measure(_studio.Coating, _studio.Order);
            Require(match.Precision01 > 0.98f && _studio.Coverage.GetPercent(2) > 0,
                $"The fine stroke did not fit the thin wave. Precision {match.Precision01}.");
            Require(_studio.Record.Count == 1, "A drag must count as one stroke.");
            Capture("21-wave");
            yield return CheckCleanup();
            yield return CheckSizeLayout(720, 1600, "21-tall", BrushSize.Medium);
            yield return CheckSizeLayout(960, 1280, "21-tablet", BrushSize.Wide);
            yield return CheckSizeLayout(720, 1280, "21-phone", BrushSize.Fine);

            yield return TapTable("Pause");
            Click("Language");
            Click("Resume");
            yield return Wait(6);
            Require(GameObject.Find("Width").GetComponent<Text>().text == "Size",
                "The size control was not localized.");
            yield return TapTable("Size Wide");
            yield return TapTable("Tool 2");
            Require(_studio.GetFrame().StrokeSize == BrushSize.Hairline, "The sponge lost its width.");
            yield return TapTable("Glaze 3");
            Require(_studio.GetFrame().StrokeSize == BrushSize.Wide, "The brush lost its width on palette selection.");
            var saved = new PlayerPrefsStudioProgress().Load();
            Require(saved.BrushWidth == BrushSize.Wide && saved.SpongeWidth == BrushSize.Hairline,
                "Brush and sponge widths must save separately.");
            yield return TapTable("Tool 0");
            Require(GameObject.Find("Stroke widths") == null && _studio.Coating.IsPainted(),
                "Switching back to the stencil damaged the work.");
            yield return CompleteWaveOrder();
            yield return TapTable("Pause");
            Click("Language");
            Click("Leave");
            yield return Wait(6);
            Click("Free paint");
            yield return Wait(36);
            Require(_studio.GetFrame().StrokeSize == BrushSize.Wide, "Free paint lost the selected brush.");
            yield return TapTable("Tool 1");
            Require(_studio.Tip == BrushTip.Ribbon && GameObject.Find("Stroke widths") == null,
                "Size buttons must not replace the twin tip.");
            yield return TapTable("Tool 1");
            yield return PaintSizeSamples();
            Debug.Log("PASS Width selector, narrow wave, precise cleanup, persisted sizes, free tips and portraits.");
        }

        private IEnumerator TraceWave()
        {
            Camera camera = Camera.main;
            MeshCollider collider = GameObject.Find("Throw and glaze").GetComponent<MeshCollider>();
            _touchId++;
            Vector2 point = Vector2.zero;
            FingerPhase phase = FingerPhase.Began;

            for (int x = 263; x <= 463; x += 5)
            {
                int first = -1;
                int last = -1;

                for (int y = 735; y < 900; y++)
                {
                    Ray ray = camera.ScreenPointToRay(new Vector2(x, y));

                    if (collider.Raycast(ray, out RaycastHit hit, 30f) == false || hit.textureCoord2.x < 0.99f)
                    {
                        continue;
                    }

                    int column = (int)(hit.textureCoord.x * StudioSession.CanvasWidth) % StudioSession.CanvasWidth;
                    int row = (int)(hit.textureCoord.y * StudioSession.CanvasHeight);

                    if (row >= StudioSession.CanvasHeight || _studio.Order.GetTarget(column, row) != 2)
                    {
                        continue;
                    }

                    if (first < 0)
                    {
                        first = y;
                    }

                    last = y;
                }

                Require(last > first, $"No visible wave at screen X={x}.");
                point = new Vector2(x, (first + last) * 0.5f);
                SendTouch(point, phase);
                yield return Wait(1);
                phase = FingerPhase.Moved;
            }

            SendTouch(point, FingerPhase.Ended);
            yield return Wait(5);
        }

        private IEnumerator CheckCleanup()
        {
            GlazeCanvas coating = _studio.Coating;
            int percent = _studio.Coverage.GetPercent(2);

            yield return TapTable("Size Fine");
            yield return Paint(0.85f, 4, true);
            Require(_studio.Coverage.IsOutsideContour, "Expected a spill above the pattern.");
            Require(GameObject.Find("Instruction").GetComponent<Text>().text.Contains("губк"),
                "No sponge hint on the first spill.");
            Capture("21-spill");
            yield return TapTable("Tool 2");
            Capture("21-sponge");
            yield return TapTable("Size Hairline");
            yield return Paint(0.85f, 9, true);
            Require(_studio.Coverage.GetPercent(2) == percent, "A cleanup pass reached the nearby wave.");
            yield return TapTable("Undo");
            yield return TapTable("Size Medium");
            yield return Paint(0.85f, 12, true);
            Require(_studio.Coverage.IsOutsideContour == false && coating.IsPainted(),
                "The sponge left excess glaze or wiped everything.");
            yield return TapTable("Undo");
            Require(_studio.Coverage.IsOutsideContour, "Undo did not restore the spill.");
            yield return Paint(0.85f, 12, true);
            Require(_studio.Coverage.IsOutsideContour == false && _studio.Record.Count == 3 &&
                _studio.Coverage.GetPercent(2) == percent, "Cleanup changed the wave or consumed extra strokes.");
            yield return TapTable("Size Hairline");
            yield return TapTable("Tool 1");
            Debug.Log("PASS A small brush follows the wave, a sponge removes stray glaze and undo restores it.");
        }

        private IEnumerator CheckSizeLayout(int width, int height, string label, BrushSize size)
        {
            int strokes = _studio.Record.Count;

            PlayModeWindow.SetCustomRenderingResolution((uint)width, (uint)height, "After Firing");
            yield return Wait(12);
            VerifyPortrait(width, height);
            CheckWidthSpacing();
            yield return TapTable($"Size {size}");
            Require(_studio.GetFrame().StrokeSize == size && _studio.Record.Count == strokes,
                $"Bad width selection at {width}x{height}.");

            Vector2 point = FindPaintPosition(0.5f);
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point });
            yield return Wait(6);

            Material material = GameObject.Find("Throw and glaze").GetComponent<MeshRenderer>().sharedMaterial;
            System.Numerics.Vector2 radii = GlazeCanvas.GetStrokeRadii(size);
            Vector4 outline = material.GetVector("_StrokeUV");
            Require(material.IsKeywordEnabled("_STROKE_OUTLINE") &&
                Mathf.Approximately(outline.z * radii.X, 1f) && Mathf.Approximately(outline.w * radii.Y, 1f),
                "Cursor does not follow the active brush footprint.");
            Capture(label, width, height);
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = Vector2.zero });
            yield return Wait(3);
            Require(material.IsKeywordEnabled("_STROKE_OUTLINE") == false, "The brush outline remained on the pot.");
        }

        private static void CheckWidthSpacing()
        {
            RectTransform label = GameObject.Find("Width").GetComponent<RectTransform>();
            Transform sample = GameObject.Find("Size Hairline").transform;
            RectTransform ring = (RectTransform)sample.Find("Sample/Selected size");
            float labelEnd = label.TransformPoint(label.rect.max).x;
            float ringStart = ring.TransformPoint(ring.rect.min).x;
            Require(ringStart > labelEnd, "The smallest selection ring overlaps the width label.");
        }

        private IEnumerator CompleteWaveOrder()
        {
            SetWheel(0.5f);
            yield return Wait(24);
            float[] heights = { 0.44f, 0.55f, 0.69f };

            for (int i = 0; i < heights.Length; i++)
            {
                yield return TapGlaze(i + 1);
                yield return Paint(heights[i], 160, true);
            }

            yield return TapTable("Fire vessel");
            Require(GameObject.Find("Stroke widths") == null, "Width control leaked into firing.");
            yield return Wait(425);
            GlazeResult result = _studio.CurrentResult;
            Require(_studio.Phase == StudioPhase.Result && result.Score >= 95 &&
                result.Precision01 > 0.99f && _studio.Record.Fills == 0,
                $"The first order did not survive cleanup and firing. Score {result.Score}.");
            Capture("21-result");
            Debug.Log($"PASS Touch painting with brush, sponge and stencil after firing: {result.Score}/100.");
        }

        private IEnumerator PaintSizeSamples()
        {
            SetWheel(0.8f);
            yield return Wait(35);
            BrushSize[] sizes = { BrushSize.Hairline, BrushSize.Fine, BrushSize.Medium, BrushSize.Wide };

            for (int i = 0; i < sizes.Length; i++)
            {
                yield return TapTable($"Size {sizes[i]}");
                yield return TapGlaze(i + 1);
                yield return Paint(0.77f - i * 0.15f, 93, true);
            }

            SetWheel(0.34f);
            yield return Wait(20);
            yield return WaitForCupHandle();
            Require(_studio.Record.Count == 4, "Expected four strokes for four width samples.");
            Capture("21-samples");
        }
    }
}
