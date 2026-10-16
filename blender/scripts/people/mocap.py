"""A person's motion-captured clips (after hair.py): CMU takes retargeted onto the person's own skeleton with the
Wardens' retarget (warden/mocap_retarget.py: rotations, pelvis, planted feet, in-place cycles, loops, one-shot root
profiles), both arms captured, then the look's gait (people/mocap_clips.py): a stoop in the upper back with the head
brought back to the horizon, the arm swing scaled about its mean. Exported with the body, hair and LODs to
SK_<Tag>.fbx; the measured speeds, strides and root profiles go to SK_<Tag>.json for PeopleSetup.

    blender -b blender/people/<tag>/person_final.blend -P blender/scripts/people/mocap.py -- \
        --cmu blender/incoming/cmu --fbx blender/people/out/SK_<Tag>.fbx [--out blender/people/<tag>/person_mocap.blend]
"""
from __future__ import annotations

import json
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Quaternion

sys.path.insert(0, str(Path(__file__).resolve().parent))
import pcommon as P  # noqa: E402
import common as C  # noqa: E402
import cmu_amc as A  # noqa: E402
import mocap_retarget as R  # noqa: E402
import mocap_clips as MC  # noqa: E402  (people/mocap_clips.py: first on the path)

CMU = Path(C.arg("--cmu", str(C.ROOT / "blender/incoming/cmu")))
FBX = Path(C.arg("--fbx"))
OUT = C.arg("--out")
ONLY = C.arg("--only")
scene = bpy.context.scene
scene.render.fps = R.FPS
rig = bpy.data.objects[f"SK_{P.TAG}"]
FPS60 = ("77", "139", "143")


def build_rig():
    bones = {b.name: {"parent": b.parent.name if b.parent else None, "matrix_local": [list(r) for r in b.matrix_local],
                      "length": b.length, "mode": rig.pose.bones[b.name].rotation_mode} for b in rig.data.bones}
    idle = {b.name: {"q": [1.0, 0.0, 0.0, 0.0]} for b in rig.data.bones}       # the rest pose: relaxed hands
    return R.Rig(bones, idle, {})


_skel = {}


def motion(trial, mirror):
    s = trial.split("_")[0]
    if s not in _skel:
        _skel[s] = A.Skeleton(CMU / f"{s}.asf")
    m = A.Motion(_skel[s], CMU / f"{trial}.amc", 60 if s in FPS60 else 120)
    return R.mirror_motion(m) if mirror else m


def qmul(a, b):
    w1, x1, y1, z1 = a
    w2, x2, y2, z2 = b
    return np.array([w1 * w2 - x1 * x2 - y1 * y2 - z1 * z2, w1 * x2 + x1 * w2 + y1 * z2 - z1 * y2,
                     w1 * y2 - x1 * z2 + y1 * w2 + z1 * x2, w1 * z2 + x1 * y2 - y1 * x2 + z1 * w2])


def rx(deg):
    a = math.radians(deg) / 2
    return np.array([math.cos(a), math.sin(a), 0.0, 0.0])


def gait(clip, spec):
    """The look's gait on a finished clip (local rotations, Blender pose basis; +X bends a bone forward)."""
    Q = clip["Q"]
    st = spec.get("stoop", 0.0)
    if st:
        for b, share in (("spine", 0.35), ("chest", 0.65), ("neck", -0.45), ("head", -0.35)):
            if b in Q:
                r = rx(st * share)
                Q[b] = np.array([qmul(q, r) for q in Q[b]])
    sw = spec.get("swing", 1.0)
    if abs(sw - 1.0) > 1e-3:
        for b in ("upper_arm.L", "forearm.L", "upper_arm.R", "forearm.R"):
            if b not in Q:
                continue
            qs = R.continuous(Q[b])
            mean = qs.mean(0)
            mean /= np.linalg.norm(mean)
            Q[b] = np.array([R.slerp(mean, q, sw) for q in qs])


def write_action(clip, rmode):
    name = clip["name"]
    if name in bpy.data.actions:
        bpy.data.actions.remove(bpy.data.actions[name])
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    n = len(clip["hips_loc"])
    frames = np.arange(1, n + 1, dtype=np.float64)

    def curve(path, idx, values, group):
        fc = act.fcurves.new(path, index=idx, action_group=group)
        fc.keyframe_points.add(n)
        co = np.empty(2 * n)
        co[0::2] = frames
        co[1::2] = values
        fc.keyframe_points.foreach_set("co", co)
        fc.keyframe_points.foreach_set("interpolation", [1] * n)
        fc.update()

    for b, qs in clip["Q"].items():
        pb = f'pose.bones["{b}"]'
        if rmode[b] == "QUATERNION":
            for j in range(4):
                curve(pb + ".rotation_quaternion", j, qs[:, j], b)
        else:
            eul, prev = [], None
            for q in qs:
                e = Quaternion(q).to_euler(rmode[b], prev) if prev is not None else Quaternion(q).to_euler(rmode[b])
                eul.append(tuple(e))
                prev = e
            eul = np.array(eul)
            for j in range(3):
                curve(pb + ".rotation_euler", j, eul[:, j], b)
        loc = clip["hips_loc"] if b == "hips" else np.zeros((n, 3))
        for j in range(3):
            curve(pb + ".location", j, loc[:, j], b)
    act.frame_range = (1, n)
    return act


def main():
    rr = build_rig()
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION" if pb.name == "hips" or pb.name.startswith(("fingers", "thumb")) else "XYZ"
    rmode = {pb.name: pb.rotation_mode for pb in rig.pose.bones}
    if rig.animation_data is None:
        rig.animation_data_create()
    report = {}
    for spec in MC.specs(P.GAIT):
        if ONLY and spec["name"] not in ONLY.split(","):
            continue
        clip = None
        m = motion(spec["trial"], spec.get("mirror", False))
        # a cycle is two real steps: if the plant finder paired a shuffle (a stride of a few frames), try the next plants
        for first in (0, 1, 2, 3):
            try:
                c = R.build_clip(rr, dict(spec, first_plant=first), m)
            except Exception as e:                    # a take that will not loop or plant: report, keep going
                P.log("mocap", f"{spec['name']} (plant {first}) FAILED: {e}")
                continue
            if spec["kind"] != "cycle" or c["meta"]["seconds"] >= 0.6:
                clip = c
                break
            P.log("mocap", f"{spec['name']}: a {c['meta']['seconds']} s cycle from plant {first}, trying the next")
        if clip is None:
            continue
        gait(clip, spec)
        write_action(clip, rmode)
        report[clip["name"]] = clip["meta"]
        m = {k: v for k, v in clip["meta"].items() if k != "root_profile"}
        P.log("mocap", f"{clip['name']}: {m}")
    for a in list(bpy.data.actions):
        if not a.name.startswith("Person_"):
            bpy.data.actions.remove(a)
    rig.animation_data.action = bpy.data.actions["Person_Idle"]
    scene.frame_set(1)
    prov = json.loads(scene.get("hl_provenance", "{}") or "{}")
    prov["tool"] = (prov.get("tool", "") + " + mocap.py (CMU mocap retarget)").strip(" +")
    scene["hl_provenance"] = json.dumps(prov)
    if OUT:
        bpy.ops.wm.save_as_mainfile(filepath=str(Path(OUT).resolve()), copy=True)
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    for o in scene.objects:
        if o.type == "MESH" and o.name.startswith(f"SK_{P.TAG}_"):
            o.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=str(FBX), use_selection=True, object_types={"ARMATURE", "MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X", use_armature_deform_only=False,
        bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, mesh_smooth_type="FACE", use_tspace=True,
        path_mode="STRIP", use_mesh_modifiers=False)
    info_path = FBX.parent / f"SK_{P.TAG}.json"
    info = json.loads(info_path.read_text()) if info_path.exists() else {}
    clips = {}
    for a in bpy.data.actions:
        n = int(a.frame_range[1] - a.frame_range[0])
        c = {"frames": n, "seconds": round(n / R.FPS, 3), "loop": True}
        if a.name in report:
            c.update({k: v for k, v in report[a.name].items() if k not in ("frames", "seconds")})
            c["source"] = "CMU mocap " + report[a.name]["source"]
        clips[a.name] = c
    info["clips"] = clips
    info["gait"] = P.GAIT
    info_path.write_text(json.dumps(info, indent=2) + "\n")
    P.log("mocap", f"{len(report)} captured clips -> {FBX}")


main()
