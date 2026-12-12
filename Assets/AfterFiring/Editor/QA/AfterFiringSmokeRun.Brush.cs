using System.Collections;
using AfterFiring.Application;
using AfterFiring.Domain;
using UnityEngine;
using FingerPhase = UnityEngine.InputSystem.TouchPhase;

namespace AfterFiring.Editor.QA
{
    public partial class AfterFiringSmokeRun
    {
        private IEnumerator ExerciseBrushTips()
        {
            yield return Wait(64);
            Require(_studio.IsFree && _studio.Tool == PaintTool.Brush && _studio.Tip == BrushTip.Standard,
                "Free painting should always start on the original clay brush.");
            yield return CheckManualTurn();
            yield return TapTable("Tool 1");
            Require(_studio.Tip == BrushTip.Ribbon, "Tapping the selected brush did not change tips.");
            SetWheel(1f);
            yield return Paint(0.52f, 115, true);

            if (_studio.Order.Form == VesselForm.Cup)
            {
                yield return WaitForCupHandle();
            }

            SetWheel(0f);
            yield return Wait(30);
            Require(_studio.Coating.IsPainted(), "Twin lines missed the vessel.");
            Capture("18-ribbon");

            yield return TapTable("Tool 3");
            yield return TapTable("Tool 3");
            Require(_studio.Tip == BrushTip.Marble, "The liner did not turn into the marbling tool.");
            Vector2 start = FindPaintPosition(0.44f);
            Vector2 end = FindPaintPosition(0.67f);
            int version = _studio.Coating.Version;
            _touchId++;
            SendTouch(start, FingerPhase.Began);
            yield return Wait(2);

            for (int i = 1; i <= 25; i++)
            {
                float t = i / 25f;
                Vector2 point = Vector2.Lerp(start, end, t) + Vector2.right * (18f * Mathf.Sin(t * 6.28f));
                SendTouch(point, FingerPhase.Moved);
                yield return Wait(2);
            }

            SendTouch(end, FingerPhase.Ended);
            yield return Wait(5);
            Require(_studio.Coating.Version > version, "Moving the liner across the stripes did not drag glaze.");
            Capture("18-marble");
            Click("Undo");
            yield return Wait(4);
            yield return TapTable("Tool 2");
            yield return TapTable("Tool 2");
            Require(_studio.Tip == BrushTip.Scribe, "Sponge did not switch to the scribe.");
            version = _studio.Coating.Version;
            yield return Paint(0.565f, 8, true);
            Require(_studio.Coating.Version > version, "The scribe did not cut the top stripe.");

            Click("Clear glaze");
            yield return Wait(4);
            Click("Tool 5");
            BrushTip[] designs = { BrushTip.Leaves, BrushTip.Fish, BrushTip.Sun };

            foreach (BrushTip tip in designs)
            {
                yield return TapTable("Tool 5");
                Require(_studio.Tip == tip, $"Missing {tip}.");
                yield return Paint(0.53f, 5, true);
                Require(_studio.Coating.IsPainted(), $"Could not print {tip}.");
                Capture($"18-{tip}");
                Click("Undo");
                yield return Wait(4);
                Require(_studio.Coating.IsPainted() == false, "One stamp should be one undo.");
            }

            Click("Pause");
            yield return Wait(4);
            Click("Leave");
            yield return Wait(8);
            Debug.Log("PASS Twin brush, wet glaze, fine scribe and three stamp shapes on 3D clay.");
        }

        private IEnumerator CheckManualTurn()
        {
            SetWheel(0f);
            yield return Wait(24);
            Transform head = GameObject.Find("Rotating head").transform;
            Vector3 rim = head.position + new Vector3(0f, .52f, -1.13f);
            Vector2 start = Camera.main.WorldToScreenPoint(rim);
            Vector2 end = start + new Vector2(157f, 85f);
            Quaternion initial = head.rotation;
            _touchId++;
            SendTouch(start, FingerPhase.Began);
            yield return Wait(4);
            SendTouch(end, FingerPhase.Moved);
            yield return Wait(4);
            SendTouch(end, FingerPhase.Ended);
            yield return Wait(4);
            Quaternion stopped = head.rotation;
            yield return Wait(4);
            Require(Quaternion.Angle(stopped, initial) > 27f && stopped == head.rotation,
                "Could not move and park a stopped wheel by its rim.");
            Require(_studio.Coating.IsPainted() == false && _studio.Spin01 == 0f,
                "Manual turning must not paint or start the motor.");
            Debug.Log("PASS Hand turning by the wheel rim.");
        }

        private IEnumerator ExerciseCoastPatterns()
        {
            Click("Begin order");
            yield return Wait(40);
            yield return TapTable("Tool 0");
            Require(_studio.Tip == BrushTip.Repeat, "Missing repeat stencil on a paid order.");
            yield return Paint(0.49f, 12, true);
            Require(_studio.Coating.IsPainted(), "The repeat stencil missed the vessel.");
            Capture("18-repeat");
            Click("Undo");
            yield return Wait(3);
            Require(_studio.Coating.IsPainted() == false, "One undo must remove all repeats.");
            Click("Tool 0");

            while (_studio.Order.Motif != GlazeMotif.Olives)
            {
                Require(_studio.GetFrame().Profile.AcceptedOrders < 20, "Coast patterns were unreachable.");
                PaintStencil();
                FinishOrder();
                yield return Wait(2);
            }

            for (int i = 0; i < 6; i++)
            {
                GlazeMotif motif = _studio.Order.Motif;
                yield return Wait(25);
                yield return WaitForCupHandle();
                SetWheel(0f);
                yield return Wait(25);
                yield return CheckVesselInput();
                PaintStencil();
                yield return Wait(12);
                Capture($"19-{motif}");
                FinishOrder();
                Require(_studio.CurrentResult.Score == 0, "A new piece inherited a previous score.");
                yield return Wait(3);
            }

            yield return ExerciseRequest();
            Click("Pause");
            yield return Wait(4);
            Click("Leave");
            yield return Wait(14);
            Debug.Log("PASS Repeating stencil and six new patterns on original wheel orders.");
        }

        private IEnumerator ExerciseRequest()
        {
            yield return Wait(20);
            Require(_studio.Wish == OrderWish.NoFill, "Expected the first bonus after twenty orders.");
            Capture("20-wish");
            PaintStencil();
            yield return Wait(8);
            Click("Fire vessel");
            _studio.Tick(StudioSession.FiringSeconds);
            yield return Wait(26);
            Require(_studio.WishBonus == OrderBonus.Reward, "A painted request did not earn its bonus.");
            Capture("20-earned");
            Click("Next order");
            yield return Wait(6);
            Require(_studio.GetFrame().Profile.CompletedWishes == 1, "Request was lost on delivery.");
            Debug.Log("PASS A request on the wheel gives a bonus on delivery.");
        }

        private IEnumerator CheckVesselInput()
        {
            string form = _studio.Order.Form.ToString();
            GameObject clay = GameObject.Find("Throw and glaze");
            Mesh mesh = clay.GetComponent<MeshFilter>().sharedMesh;
            Require(mesh.name == form && mesh == clay.GetComponent<MeshCollider>().sharedMesh,
                $"The visible {form} and touch surface must use the same mesh.");
            yield return TapTable("Tool 1");
            yield return Paint(0.54f, 9, true);
            Require(_studio.Coating.IsPainted(), $"Touch could not reach the {form}.");
            Click("Undo");
            yield return Wait(4);
            Require(_studio.Coating.IsPainted() == false, "Undo did not clean the vessel.");
            Click("Tool 0");
            Debug.Log($"PASS Touch and undo on {form}.");
        }

        private void PaintStencil()
        {
            GlazeOrder order = _studio.Order;

            for (int channel = 0; channel < GlazeCanvas.ChannelCount; channel++)
            {
                if (order.GetArea(channel) == 0)
                {
                    continue;
                }

                _studio.Apply(new StudioAction(StudioCommand.SelectGlaze, channel));

                for (int y = 0; y < 5; y++)
                {
                    for (int x = 0; x < 20; x++)
                    {
                        _studio.Paint(x / 20f, 0.28f + y * 0.14f, 0.11f);
                    }
                }

                _studio.EndStroke();
            }
        }

        private void FinishOrder()
        {
            Require(_studio.Apply(new StudioAction(StudioCommand.Fire)), "The glaze did not enter the kiln.");
            _studio.Tick(StudioSession.FiringSeconds);
            Require(_studio.CurrentResult.Score >= 92, $"Unpaintable motif {_studio.Order.Motif}.");
            Require(_studio.Apply(new StudioAction(StudioCommand.Next)), "Could not deliver a wheel order.");
        }
    }
}
