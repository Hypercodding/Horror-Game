"""The night shift's motion-captured clips (step 6, after hair.py): CMU takes retargeted onto each Warden's own
skeleton (mocap_retarget.py), written as actions and exported with the body, hair and LODs to SK_<Tag>.fbx.

Reads the hand-keyed clips from warden_final.blend (animate.py) for what capture cannot give: the torch carry and
grip of the right hand (the subjects' right hands were free), Downed and Revive (kept as they are). Never saves over
warden_final.blend: re-running always starts from the hand-keyed clips. Source takes (ASF/AMC, mocap.cs.cmu.edu) are
read from --cmu (blender/incoming/cmu/: the subject skeletons and the trials listed in mocap_clips.py).

    HL_CHAR=wardenF blender -b blender/warden/f/warden_final.blend -P blender/scripts/warden/mocap.py -- \
        --cmu blender/incoming/cmu --fbx blender/warden/out/SK_WardenF.fbx [--out /tmp/warden_mocap.blend] [--only A,B]
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Euler, Quaternion

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import cmu_amc as A  # noqa: E402
import common as C  # noqa: E402
import mocap_clips as MC  # noqa: E402
import mocap_retarget as R  # noqa: E402

CMU = Path(C.arg("--cmu", str(C.ROOT / "blender/incoming/cmu")))
FBX = Path(C.arg("--fbx"))
OUT = C.arg("--out")
ONLY = C.arg("--only")
scene = bpy.context.scene
scene.render.fps = R.FPS
rig = bpy.data.objects[f"SK_{C.TAG}"]
KEEP = ("Warden_Downed", "Warden_Revive")       # hand-keyed, kept


def basis_frames(action):
    """Every frame of a hand-keyed clip as local basis (quaternion + location) per bone."""
    rig.animation_data.action = action
    f0, f1 = (int(x) for x in action.frame_range)
    out = []
    for f in range(f0, f1 + 1):
        scene.frame_set(f)
        out.append({pb.name: list(pb.matrix_basis.to_quaternion()) + list(pb.matrix_basis.to_translation())
                    for pb in rig.pose.bones})
    return out


def build_rig():
    bones = {b.name: {"parent": b.parent.name if b.parent else None, "matrix_local": [list(r) for r in b.matrix_local],
                      "length": b.length, "mode": rig.pose.bones[b.name].rotation_mode} for b in rig.data.bones}
    clips = {a.name: basis_frames(a) for a in bpy.data.actions if a.name.startswith("Warden_")}
    idle = {n: {"q": v[:4]} for n, v in clips["Warden_Idle"][0].items()}
    return R.Rig(bones, idle, clips)


_skel = {}


def motion(trial, mirror):
    s = trial.split("_")[0]
    if s not in _skel:
        _skel[s] = A.Skeleton(CMU / f"{s}.asf")
    m = A.Motion(_skel[s], CMU / f"{trial}.amc", 60 if s in MC.FPS60 else 120)
    return R.mirror_motion(m) if mirror else m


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
        fc.keyframe_points.foreach_set("interpolation", [1] * n)       # LINEAR (every frame is keyed)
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
    rmode = {pb.name: pb.rotation_mode for pb in rig.pose.bones}
    report = {}
    for spec in MC.SPECS:
        if ONLY and spec["name"] not in ONLY.split(","):
            continue
        clip = R.build_clip(rr, spec, motion(spec["trial"], spec.get("mirror", False)))
        write_action(clip, rmode)
        report[clip["name"]] = clip["meta"]
        m = {k: v for k, v in clip["meta"].items() if k != "root_profile"}
        print(f"[warden/mocap] {clip['name']}: {m}")
    # hand-keyed clips replaced by capture are dropped; Downed and Revive stay
    names = {s["name"] for s in MC.SPECS}
    for a in list(bpy.data.actions):
        if a.name.startswith("Warden_") and a.name not in names and a.name not in KEEP:
            print(f"[warden/mocap] dropping hand-keyed {a.name}")
            bpy.data.actions.remove(a)
    rig.animation_data.action = bpy.data.actions["Warden_Idle"]
    scene.frame_set(1)
    prov = json.loads(scene.get("hl_provenance", "{}") or "{}")
    prov["tool"] = (prov.get("tool", "") + " + mocap.py (CMU mocap retarget)").strip(" +")
    scene["hl_provenance"] = json.dumps(prov)
    if OUT:
        bpy.ops.wm.save_as_mainfile(filepath=str(Path(OUT).resolve()), copy=True)
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    for o in scene.objects:
        if o.type == "MESH" and o.name.startswith(f"SK_{C.TAG}_"):
            o.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=str(FBX), use_selection=True, object_types={"ARMATURE", "MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X", use_armature_deform_only=False,
        bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, mesh_smooth_type="FACE", use_tspace=True,
        path_mode="STRIP")
    info_path = FBX.parent / f"SK_{C.TAG}.json"
    info = json.loads(info_path.read_text()) if info_path.exists() else {}
    clips = {}
    for a in bpy.data.actions:
        if not a.name.startswith("Warden_"):
            continue
        n = int(a.frame_range[1] - a.frame_range[0])
        c = {"frames": n, "seconds": round(n / R.FPS, 3), "loop": True}
        if a.name in report:
            c.update({k: v for k, v in report[a.name].items() if k not in ("frames", "seconds")})
            c["source"] = "CMU mocap " + report[a.name]["source"]
        else:
            c["source"] = "hand-keyed (animate.py)"
        clips[a.name] = c
    info["clips"] = clips
    info.pop("foot_drift_mm_per_frame", None)
    info.pop("max_reach", None)
    info_path.write_text(json.dumps(info, indent=2) + "\n")
    print(f"[warden/mocap] {len(report)} captured clips -> {FBX}")


main()
