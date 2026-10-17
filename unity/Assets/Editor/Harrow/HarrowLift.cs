using System.Collections.Generic;
using System.Linq;
using HollowLaws.Game.Harrow;
using HollowLaws.Game.Presentation;
using HollowLaws.Sim.World;
using UnityEngine;

namespace HollowLaws.EditorTools.Harrow
{
    /// <summary>
    /// The greybox cage lift (core scene): a car of bars on a steel plate in the shaft, a sliding lattice gate on the car
    /// and on every landing, a button in the car; LiftView moves them from the sim's LiftCar. Built from the map's
    /// link.lift (stops, gates) and its lift rooms.
    /// </summary>
    public static class HarrowLift
    {
        public const float CarW = 1.3f, CarD = 1.6f, CarH = 2.2f, GateW = 1.1f;

        /// <summary>Tomorrow: the lift is jammed; its landing doors carry an OUT OF ORDER card.</summary>
        public static bool OutOfOrder;

        public static LiftView Build(WorldMap map, Transform parent, Transform player)
        {
            var link = map.Link("link.lift");
            float storey = map.Def.StoreyHeightM;
            var stop0 = link.Stops[0].Room;
            // the shaft inside its walls: the gate side (south, the corridor) is the lift room's y edge
            float cx = stop0.X + stop0.W / 2f;
            float gateZ = stop0.Y;                                   // the corridor wall line
            float cz = gateZ + 0.12f + CarD / 2f;
            var view = new GameObject("Lift").AddComponent<LiftView>();
            view.transform.SetParent(parent, false);
            view.linkId = link.Id;
            view.player = player;

            // ---- the car
            var car = new GameObject("LiftCar").transform;
            car.SetParent(view.transform, false);
            car.position = new Vector3(cx, link.Stops[0].Room.Floor * storey, cz);
            var mb = new HarrowMesh();
            float hw = CarW / 2f, hd = CarD / 2f;
            mb.Box("HW_Cage", new Vector3(-hw, -0.1f, -hd), new Vector3(hw, 0f, hd));
            mb.Box("HW_Cage", new Vector3(-hw, CarH, -hd), new Vector3(hw, CarH + 0.05f, hd));
            // bars on three sides (the gate side has its own sliding lattice)
            for (float x = -hw; x <= hw + 0.001f; x += 0.13f) mb.Box("HW_Cage", new Vector3(x - 0.01f, 0f, hd - 0.02f), new Vector3(x + 0.01f, CarH, hd));
            for (float z = -hd; z <= hd + 0.001f; z += 0.13f)
            {
                mb.Box("HW_Cage", new Vector3(-hw, 0f, z - 0.01f), new Vector3(-hw + 0.02f, CarH, z + 0.01f));
                mb.Box("HW_Cage", new Vector3(hw - 0.02f, 0f, z - 0.01f), new Vector3(hw, CarH, z + 0.01f));
            }
            mb.Box("HW_Cage", new Vector3(-hw, 1.0f, -hd), new Vector3(hw, 1.05f, hd));       // the handrail band
            var body = mb.Emit("LiftCarBody", car, false, null);
            body.transform.localPosition = Vector3.zero;
            var plate = car.gameObject.AddComponent<BoxCollider>();
            plate.center = new Vector3(0, -0.05f, 0); plate.size = new Vector3(CarW, 0.1f, CarD);
            view.car = car;
            view.carFloor = plate;
            foreach (var (c, s) in new[] { (new Vector3(0, CarH / 2f, hd), new Vector3(CarW, CarH, 0.04f)), (new Vector3(-hw, CarH / 2f, 0), new Vector3(0.04f, CarH, CarD)), (new Vector3(hw, CarH / 2f, 0), new Vector3(0.04f, CarH, CarD)) })
            {
                var b = car.gameObject.AddComponent<BoxCollider>(); b.center = c; b.size = s;
            }
            var block = new GameObject("CarGateBlock").AddComponent<BoxCollider>();
            block.transform.SetParent(car, false);
            block.center = new Vector3(0, CarH / 2f, -hd); block.size = new Vector3(CarW, CarH, 0.05f);
            view.carGateBlock = block;
            view.carGate = Lattice("CarGate", car, new Vector3(0, 0, -hd + 0.02f), CarW, CarH);
            // the button: a small plate inside, beside the gate (DoorView's centre is 0.49 m left of its hinge, 1.1 m up)
            var hinge = new GameObject("CarButton").transform;
            hinge.SetParent(car, false);
            var at = new Vector3(-hw + 0.06f, 1.25f, -hd + 0.3f);
            hinge.localPosition = at - new Vector3(-0.49f, 1.1f, 0f);
            var btn = hinge.gameObject.AddComponent<DoorView>();
            btn.openAngle = 0f;
            btn.useLabel = "LIFT";
            var pb = new HarrowMesh();
            pb.Box("PaintedWood", at + new Vector3(-0.02f, -0.12f, -0.07f), at + new Vector3(0.02f, 0.12f, 0.07f));
            pb.Emit("LiftButtonPlate", car, false, null);
            view.carButton = btn;

            // ---- the landing gates
            var gates = new List<Transform>();
            var blocks = new List<Collider>();
            var calls = new List<Vector3>();
            var callButtons = new List<DoorView>();
            var slow = new List<Transform>();
            var fast = new List<Transform>();
            foreach (var s in link.Stops)
            {
                var gate = map.Door(s.Def.Gate);
                float y = s.Room.Floor * storey;
                var root = new GameObject("LandingGate_" + s.Id.Substring(5)).transform;
                root.SetParent(view.transform, false);
                root.position = new Vector3(gate.Def.Pos[0], y, gate.Def.Pos[1] + 0.12f);
                // round 3: solid 1960s steel landing doors (two-speed) where the model exists; else the old lattice gate.
                // A shaft you can see into read as a cell and showed half a car (owner play test 2026-10-17)
                if (HarrowProps.Load("SM_HwLiftDoorLeaf") != null)
                {
                    var set = HarrowFixtures.LandingDoors(map, s.Def.Gate, view.transform, null, OutOfOrder);
                    gates.Add(null); slow.Add(set.LeafA); fast.Add(set.LeafB);
                }
                else { gates.Add(Lattice("Leaf", root, Vector3.zero, GateW, HarrowGeometry.DoorH)); slow.Add(null); fast.Add(null); }
                var bl = new GameObject("Block").AddComponent<BoxCollider>();
                bl.transform.SetParent(root, false);
                bl.center = new Vector3(0, HarrowGeometry.DoorH / 2f, 0); bl.size = new Vector3(GateW, HarrowGeometry.DoorH, 0.08f);
                blocks.Add(bl);
                calls.Add(new Vector3(gate.Def.Pos[0], y, gate.Def.Pos[1] - 0.8f));
                // the landing's CALL button (owner QA 2026-10-17: "unable to use lift"; standing at the gate was the only
                // way and nothing said so): a steel plate on the corridor wall beside the gate, used like a door
                var callAt = new Vector3(gate.Def.Pos[0] + GateW / 2f + 0.28f, y + 1.25f, gate.Def.Pos[1] - 0.17f);
                var ch = new GameObject("CallButton_" + s.Id.Substring(5)).transform;
                ch.SetParent(view.transform, false);
                ch.position = callAt - new Vector3(-0.49f, 1.1f, 0f);
                var cb = ch.gameObject.AddComponent<DoorView>();
                cb.openAngle = 0f;
                cb.useLabel = "CALL LIFT";
                callButtons.Add(cb);
                var cp = new HarrowMesh();
                cp.Box("HarrowRail", callAt + new Vector3(-0.06f, -0.1f, -0.015f), callAt + new Vector3(0.06f, 0.1f, 0.015f));
                cp.Emit("LiftCallPlate", ch, false, null);
            }
            view.landingGates = gates.ToArray();
            view.landingSlow = slow.ToArray();
            view.landingFast = fast.ToArray();
            view.landingBlocks = blocks.ToArray();
            view.callSpots = calls.ToArray();
            view.callButtons = callButtons.ToArray();
            return view;
        }

        /// <summary>A lattice gate (vertical bars and three rails) as a child that slides.</summary>
        private static Transform Lattice(string name, Transform parent, Vector3 local, float w, float h)
        {
            var mb = new HarrowMesh();
            for (float x = -w / 2f; x <= w / 2f + 0.001f; x += 0.11f) mb.Box("HW_Cage", new Vector3(x - 0.01f, 0.02f, -0.01f), new Vector3(x + 0.01f, h, 0.01f));
            foreach (float y in new[] { 0.05f, h / 2f, h - 0.05f }) mb.Box("HW_Cage", new Vector3(-w / 2f, y - 0.02f, -0.015f), new Vector3(w / 2f, y + 0.02f, 0.015f));
            var go = mb.Emit("Lattice_" + Mathf.RoundToInt(w * 100) + "x" + Mathf.RoundToInt(h * 100), parent, false, null);
            go.name = name;
            go.transform.localPosition = local;
            return go.transform;
        }
    }
}
