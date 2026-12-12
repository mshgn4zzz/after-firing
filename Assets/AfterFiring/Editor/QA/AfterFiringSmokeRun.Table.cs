using System.Collections;
using System.Collections.Generic;
using AfterFiring.Application;
using AfterFiring.Domain;
using AfterFiring.Infrastructure;
using UnityEditor;
using UnityEngine;
using FingerPhase = UnityEngine.InputSystem.TouchPhase;

namespace AfterFiring.Editor.QA
{
    public partial class AfterFiringSmokeRun
    {
        private IEnumerator ExerciseTable()
        {
            int balance = _studio.GetFrame().Profile.Balance;
            int orders = _studio.GetFrame().Profile.AcceptedOrders;
            var store = new PlayerPrefsStudioProgress();
            yield return TapTable("Open shop");
            Require(_studio.Panel == StudioPanel.Shop, "The original shop shortcut did not open.");
            Capture("11-sets");
            yield return TapTable("Dish sets");
            Require(_studio.Phase == StudioPhase.Album, "The cover shop did not link to the album.");
            yield return TapTable("Close album");
            Require(_studio.Phase == StudioPhase.Cover, "Album back did not restore the cover.");
            yield return TapTable("Begin table");
            yield return Wait(24);
            Require(_studio.Phase == StudioPhase.Table, "The cover cup did not open the next dish.");
            GameObject clay = GameObject.Find("Throw and glaze");
            GameObject dish = GameObject.Find("Decorated ceramic");
            Require(clay.GetComponent<MeshRenderer>().enabled == false && dish != null &&
                dish.GetComponent<MeshRenderer>().enabled && dish.GetComponent<MeshFilter>().sharedMesh != null,
                "The dish needs to be a 3D ceramic on the wheel.");
            Capture("11-start");
            Click("Show sample");
            yield return Wait(5);
            Capture("11-sample");
            Click("Close sample");
            yield return Wait(6);
            yield return CheckTableLayout(720, 1600, "11-tall");
            yield return CheckTableLayout(960, 1280, "11-tablet");
            yield return CheckTableLayout(720, 1280, "11-phone");
            yield return CheckDishDial();
            yield return Stroke(new Vector2(-0.74f, -0.5f), new Vector2(0.74f, -0.5f));
            float coverage = _studio.Table.Piece.Mask.GetCoverage();
            Require(coverage > 0.1f && coverage < 0.5f, "Brush did not leave the expected trace.");
            Capture("11-stroke");
            yield return TapTable("Ink 3");
            yield return Stroke(new Vector2(-0.74f, 0.35f), new Vector2(0.74f, 0.35f));
            Capture("11-two-glazes");
            Click("Undo dish");
            yield return Wait(4);
            yield return TapTable("Ink 1");
            Click("Pause");
            yield return Wait(4);
            Click("Haptics");
            Require(store.Load().IsHapticsMuted, "Vibration setting was not saved.");
            Click("Language");
            yield return Wait(4);
            Capture("11-pause");
            Click("Leave");
            yield return Wait(5);
            Require(_studio.Phase == StudioPhase.Cover, "Did not return to cover.");
            Require(clay.GetComponent<MeshRenderer>().enabled && GameObject.Find("Plate stand") == null,
                "The original wheel was not restored on exit.");
            Click("Begin table");
            yield return Wait(4);
            Require(_studio.Table.Piece.Mask.GetCoverage() == coverage, "Leaving the table lost the brush work.");
            var restored = new StudioSession(store);
            Require(restored.Apply(new StudioAction(StudioCommand.BeginTable)), "Could not reload a table.");
            Require(restored.Table.Piece.Mask.GetCoverage() == coverage, "PlayerPrefs lost a stroke.");
            Click("Undo dish");
            yield return Wait(3);
            Click("Pause");
            yield return Wait(3);
            Click("Haptics");
            Require(store.Load().IsHapticsMuted == false, "Could not turn haptics back on.");
            Click("Language");
            Click("Resume");
            yield return Wait(5);
            yield return Stroke(new Vector2(-0.52f, -0.78f), new Vector2(0.84f, -0.78f),
                new Vector2(0.87f, -0.39f), new Vector2(-0.87f, -0.39f), new Vector2(-0.91f, 0f),
                new Vector2(0.91f, 0f), new Vector2(0.86f, 0.39f), new Vector2(-0.86f, 0.39f),
                new Vector2(-0.81f, 0.78f), new Vector2(0.81f, 0.78f));
            Capture("12-coated");
            Require(_studio.Table.Piece.Film == ResistStage.Peel, "Resist is not ready to peel.");
            yield return Stroke(new Vector2(0.79f, 0f), new Vector2(0.16f, 0f), new Vector2(-0.49f, 0f));
            yield return Wait(30);
            Capture("12-saucer");
            Require(_studio.Table.Piece.Film == ResistStage.Reveal, "Film stayed on the saucer.");
            Click("Dish action");
            yield return Wait(4);
            Capture("12-tree");
            yield return Stroke(new Vector2(-0.03f, -0.65f), new Vector2(-0.16f, -0.7f), new Vector2(-0.276f, -0.76f));
            Capture("12-leaf");
            yield return Stroke(new Vector2(0.01f, -0.58f), new Vector2(0.17f, -0.55f), new Vector2(0.335f, -0.603f));
            Require(_studio.Table.Piece.Count == 2, "Leaf gestures did not stick.");
            Capture("12-leaves");
            Click("Dish action");
            yield return Wait(6);
            Capture("12-match");
            yield return Stroke(new Vector2(0f, -0.41f), new Vector2(-0.088f, -0.41f), new Vector2(-0.17f, -0.38f));
            yield return Wait(46);
            Require(_studio.Table.Piece.IsComplete, "The saucer did not settle into the plate.");
            Require(store.Load().Balance > balance && store.Load().CompletedDishes[0] == 1, "Missing first set fee.");
            Capture("12-garden");
            Click("Save photo");
            Click("Dish action");
            yield return Wait(6);
            Require(_studio.Table.Piece.Technique == DishTechnique.Marble, "Expected wet glaze.");
            Capture("13-wet");
            var sweep = new List<Vector2>();

            for (int i = 0; i <= 76; i++)
            {
                float angle = DishGeometry.Turn * i / 74f;
                sweep.Add(new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * DishGeometry.DropRing);
            }

            yield return Stroke(sweep.ToArray());
            Capture("13-marble");
            Require(_studio.Table.Piece.Wet.Count == 12, "Unreached drops.");
            Click("Dish action");
            yield return Wait(4);
            Capture("13-stamp");
            yield return Stroke(Vector2.zero, Vector2.right * 0.157f);
            Require(_studio.Table.Piece.IsStamped && _studio.Table.Piece.Turn > 0f, "Did not stamp.");
            Click("Dish action");
            yield return Wait(46);
            Require(_studio.Table.Piece.IsComplete && store.Load().CompletedDishes[1] == 1, "Feather did not finish.");
            Require(_studio.GetFrame().Profile.AcceptedOrders == orders, "Tableware affected the wheel order.");
            Capture("13-feather");
            Click("Dish album");
            yield return Wait(4);
            Capture("14-album");
            Click("Set 0");
            yield return Wait(4);
            Capture("14-saved");
            Click("Close album");
            yield return Wait(3);
            Click("Next page");
            yield return Wait(3);
            Capture("14-lemonade");
            Click("Set 0");
            yield return Wait(4);
            Click("Play set");
            yield return Wait(3);
            Capture("15-dip");
            Require(_studio.Table.Piece.Technique == DishTechnique.Dip, "Wrong table from the album.");
            yield return ExerciseHandwork();
            Debug.Log("PASS Table gestures, progress, language, haptics preference, export and album.");
        }

        private IEnumerator CheckTableLayout(int width, int height, string label)
        {
            PlayModeWindow.SetCustomRenderingResolution((uint)width, (uint)height, "After Firing");
            yield return Wait(10);
            VerifyPortrait(width, height);
            yield return TapTable("Ink 2");
            Require(_studio.Table.Piece.Ink == 1, "Could not tap the second ink.");
            yield return TapTable("Ink 1");
            Require(_studio.Table.Piece.Ink == 0, "Could not tap the first ink.");
            Transform sample = GameObject.Find("Ink 1").transform.Find("Well");
            var ring = (RectTransform)sample.Find("Rim");
            var ink = (RectTransform)sample.Find("Ink");
            Vector3 center = ink.TransformPoint(ink.rect.center);
            Require(Vector3.Distance(center, ring.position) < 0.1f, "Colour ring moved off the selected ink.");
            Capture(label, width, height);
        }

        private IEnumerator CheckDishDial()
        {
            var dial = GameObject.Find("Plate dial").GetComponent<RectTransform>();
            var guide = GameObject.Find("Hand-painted ware").GetComponent<RectTransform>();
            Transform clay = GameObject.Find("Decorated ceramic").transform;
            _touchId++;
            SendTouch(GetDialPoint(dial, -65f), FingerPhase.Began);
            yield return Wait(4);
            Require(_studio.Table.Spin01 == 0.25f, "The dish dial did not pick the quarter mark.");
            SendTouch(GetDialPoint(dial, 65f), FingerPhase.Moved);
            yield return Wait(4);
            SendTouch(GetDialPoint(dial, 65f), FingerPhase.Ended);
            yield return Wait(6);
            Require(_studio.Table.Spin01 == 0.75f && Quaternion.Angle(clay.localRotation, Quaternion.identity) > 4f,
                "The wheel did not rotate the mesh.");
            Require(Quaternion.Angle(clay.localRotation, guide.localRotation) < 2f,
                "Dish touch coordinates and 3D glaze drifted apart.");
            Click("Pause");
            yield return Wait(3);
            Quaternion stopped = clay.localRotation;
            yield return Wait(10);
            Require(clay.localRotation == stopped, "The dish turned during pause.");
            Click("Resume");
            yield return Wait(4);

            var tip = new Vector2(guide.rect.width * 0.29f, 0f);
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, guide.TransformPoint(tip));
            _touchId++;
            SendTouch(point, FingerPhase.Began);
            yield return Wait(6);
            float first = _studio.Table.Piece.Mask.GetCoverage();
            yield return Wait(27);
            SendTouch(point, FingerPhase.Ended);
            yield return Wait(4);
            Require(first > 0f && _studio.Table.Piece.Mask.GetCoverage() > first + 0.035f,
                "A still finger did not paint along the spinning dish.");
            _touchId++;
            SendTouch(GetDialPoint(dial, -130f), FingerPhase.Began);
            yield return Wait(4);
            SendTouch(GetDialPoint(dial, -130f), FingerPhase.Ended);
            yield return Wait(5);
            Require(_studio.Table.Spin01 == 0f, "The dial did not stop the dish.");
            Click("Undo dish");
            yield return Wait(4);
            Require(_studio.Table.Piece.Mask.GetCoverage() == 0f, "A rotating stroke took more than one undo.");
            Debug.Log("PASS Dish speed dial, 3D spin, contact, pause and undo.");
        }

        private IEnumerator TapTable(string name)
        {
            RectTransform target = GameObject.Find(name).GetComponent<RectTransform>();
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, target.TransformPoint(target.rect.center));
            _touchId++;
            SendTouch(point, FingerPhase.Began);
            yield return Wait(3);
            SendTouch(point, FingerPhase.Ended);
            yield return Wait(4);
        }

        private IEnumerator Stroke(params Vector2[] positions)
        {
            var dish = GameObject.Find("Hand-painted ware").GetComponent<RectTransform>();
            _touchId++;
            Vector2 point = Vector2.zero;

            for (int i = 0; i < positions.Length; i++)
            {
                Vector2 position = positions[i];
                Vector2 local = new Vector2(position.x, -position.y) * (dish.rect.width * 0.5f);
                point = RectTransformUtility.WorldToScreenPoint(null, dish.TransformPoint(local));
                FingerPhase phase = FingerPhase.Moved;

                if (i == 0)
                {
                    phase = FingerPhase.Began;
                }

                SendTouch(point, phase);
                yield return Wait(2);
            }

            SendTouch(point, FingerPhase.Ended);
            yield return Wait(5);
        }
    }
}
