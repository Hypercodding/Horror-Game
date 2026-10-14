"""The Warden for the game, step 4: in-place clips, LODs and the FBX for Unity (staged in blender/warden/out/).

Clips (30 fps, in place: Unity moves the character; root motion is not used):
  Warden_Idle    90 f (3.0 s) loop  breathing, weight shift, a slow look round (left, then right)
  Warden_Walk    30 f (1.0 s) loop  1.5 m/s: heel strike, roll, toe-off; contralateral arm swing
  Warden_Run     20 f (0.67 s) loop 4.0 m/s: flight phase, high heel recovery, pumping arms, forward lean
  Warden_Crouch  30 f (1.0 s) loop  crouch-walk at 1.5 m/s (data/controller/default.yaml), hips 32 cm lower
  Warden_Downed 120 f (4.0 s) loop  on his back on the floor, one knee up, an arm flung out, laboured breathing
The legs are authored with IK (foot targets that stay planted on the floor while the body passes over them, rolling
heel -> flat -> ball -> toe-off) and baked to plain FK keys on the deform bones; the IK helpers are then deleted, so
the FBX has only the deform skeleton. Upper body: FK, Euler, +X = bend forward (see body.py).

    blender -b blender/warden/warden_baked.blend -P blender/scripts/warden/animate.py -- --out blender/warden/warden_final.blend --fbx blender/warden/out/SK_Warden.fbx
"""
from __future__ import annotations

import json
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Euler, Matrix, Quaternion, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import common as C  # noqa: E402

OUT = Path(C.arg("--out"))
FBX = Path(C.arg("--fbx"))
FPS = 30
scene = bpy.context.scene
scene.render.fps = FPS
rig = bpy.data.objects["RIG-Warden"]
SIDES = (("L", 1.0), ("R", -1.0))
rad = math.radians


def select_only(*objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]


# ---------------------------------------------------------------- one skinned mesh, two materials
body, outfit = bpy.data.objects["GEO-Warden_body"], bpy.data.objects["GEO-Warden_outfit"]
select_only(body, outfit)
bpy.context.view_layer.objects.active = body
bpy.ops.object.join()
mesh = body
mesh.name = mesh.data.name = "SK_Warden_LOD0"
bpy.ops.object.vertex_group_limit_total(limit=4)
bpy.ops.object.vertex_group_normalize_all(lock_active=False)

# ---------------------------------------------------------------- IK helpers
select_only(rig)
bpy.ops.object.mode_set(mode="EDIT")
eb = rig.data.edit_bones
for s, k in SIDES:
    f = eb[f"foot.{s}"]
    ik = eb.new(f"ik_foot.{s}")
    ik.head, ik.tail, ik.roll = f.head.copy(), f.tail.copy(), f.roll
    ik.use_deform = False
    knee = eb[f"shin.{s}"].head
    pole = eb.new(f"pole_knee.{s}")
    pole.head = knee + Vector((0, -0.6, 0))
    pole.tail = pole.head + Vector((0, -0.1, 0))
    pole.parent = eb["hips"]
    pole.use_deform = False
bpy.ops.object.mode_set(mode="OBJECT")
for s, k in SIDES:
    c = rig.pose.bones[f"shin.{s}"].constraints.new("IK")
    c.name = "IK"
    c.target, c.subtarget = rig, f"ik_foot.{s}"
    c.pole_target, c.pole_subtarget = rig, f"pole_knee.{s}"
    c.chain_count = 2
    c2 = rig.pose.bones[f"foot.{s}"].constraints.new("COPY_ROTATION")
    c2.name = "FootRot"
    c2.target, c2.subtarget = rig, f"ik_foot.{s}"
for pb in rig.pose.bones:
    pb.rotation_mode = "QUATERNION" if pb.name in ("hips",) or pb.name.startswith("ik_") else "XYZ"

REST = {b.name: b.matrix_local.copy() for b in rig.data.bones}


def head(name):
    return REST[name].to_translation()


def leg_len(s):
    b = rig.data.bones
    return b[f"thigh.{s}"].length + b[f"shin.{s}"].length


# pole angle: the one that leaves the rest pose unchanged
def fit_pole():
    best = None
    for ang in (-90, 0, 90, 180):
        for s, _ in SIDES:
            rig.pose.bones[f"shin.{s}"].constraints["IK"].pole_angle = rad(ang)
        bpy.context.view_layer.update()
        err = sum((rig.pose.bones[f"shin.{s}"].head - head(f"shin.{s}")).length for s, _ in SIDES)
        if best is None or err < best[0]:
            best = (err, ang)
    for s, _ in SIDES:
        rig.pose.bones[f"shin.{s}"].constraints["IK"].pole_angle = rad(best[1])
    print(f"[warden/animate] IK pole angle {best[1]} deg (rest error {best[0] * 1000:.1f} mm)")


fit_pole()

ANKLE = {s: head(f"foot.{s}") for s, _ in SIDES}
BALL = {s: head(f"toe.{s}") for s, _ in SIDES}
HIP_PIVOT = head("hips")
REPORT = {}


# ---------------------------------------------------------------- posing helpers
def reset():
    for pb in rig.pose.bones:
        pb.location = (0, 0, 0)
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.rotation_euler = (0, 0, 0)
        pb.scale = (1, 1, 1)


def set_hips(offset, pry):
    """Hips: world offset of the pelvis pivot, and (pitch forward about X, roll about Y, yaw about Z) in degrees."""
    R = Euler(tuple(rad(a) for a in pry), "XYZ").to_matrix().to_4x4()
    M = Matrix.Translation(HIP_PIVOT + Vector(offset)) @ R @ Matrix.Translation(-HIP_PIVOT) @ REST["hips"]
    rig.pose.bones["hips"].matrix = M


def set_foot(s, pos, pitch_up, yaw):
    """The IK foot target: ankle at `pos`, toes up by `pitch_up` degrees, turned by `yaw` about the vertical."""
    R = Matrix.Rotation(rad(yaw), 4, "Z") @ Matrix.Rotation(rad(-pitch_up), 4, "X")
    rest_rot = REST[f"ik_foot.{s}"].to_3x3().to_4x4()
    rig.pose.bones[f"ik_foot.{s}"].matrix = Matrix.Translation(pos) @ R @ rest_rot


def rot(name, x=0.0, y=0.0, z=0.0):
    rig.pose.bones[name].rotation_euler = (rad(x), rad(y), rad(z))


def key_all(frame):
    for pb in rig.pose.bones:
        if pb.rotation_mode == "QUATERNION":
            pb.keyframe_insert("rotation_quaternion", frame=frame)
        else:
            pb.keyframe_insert("rotation_euler", frame=frame)
        pb.keyframe_insert("location", frame=frame)
    for s, _ in SIDES:
        for cn in ("IK", "FootRot"):
            rig.pose.bones[("shin." if cn == "IK" else "foot.") + s].constraints[cn].keyframe_insert("influence", frame=frame)


def set_ik(on: bool):
    for s, _ in SIDES:
        rig.pose.bones[f"shin.{s}"].constraints["IK"].influence = 1.0 if on else 0.0
        rig.pose.bones[f"foot.{s}"].constraints["FootRot"].influence = 1.0 if on else 0.0


def ease(u):
    return u * u * (3 - 2 * u)


# ---------------------------------------------------------------- gait
def foot_path(s, phi, g):
    """Ankle target, toe pitch and toe-bone bend for one foot at gait phase phi (0 = heel strike)."""
    S = g["speed"] * g["frames"] / FPS          # metres the body travels per cycle
    beta = g["duty"]
    a0, b0 = ANKLE[s].copy(), BALL[s].copy()
    k = 1.0 if s == "L" else -1.0
    dx = (g["width"] - abs(a0.x)) * k           # narrower track than the A-pose stance
    heel0 = Vector((a0.x + dx, a0.y + 0.07, 0.0))
    ball0 = Vector((b0.x + dx, b0.y, 0.0))
    a0 = a0 + Vector((dx, 0, 0))
    yaw = g["toe_out"] * k

    def planted(sv):
        yc = -S * beta / 2 + S * beta * sv       # ground contact slides back under the body
        hs, ho = g["heel_rocker"], g["heel_off"]
        if sv < hs:                               # heel rocker: pivot on the heel
            p = g["strike_pitch"] * (1 - ease(sv / hs))
            piv = heel0 + Vector((0, yc, 0))
            r = Matrix.Rotation(rad(-p), 3, "X") @ (a0 - heel0)
            return piv + r, p, 0.0
        if sv > ho:                               # heel off: pivot on the ball, toes stay flat
            p = -g["off_pitch"] * ease((sv - ho) / (1 - ho))
            piv = ball0 + Vector((0, yc, 0))
            r = Matrix.Rotation(rad(-p), 3, "X") @ (a0 - ball0)
            return piv + r, p, -p
        return a0 + Vector((0, yc, 0)), 0.0, 0.0

    if phi < beta:
        pos, p, toe = planted(phi / beta)
    else:
        u = (phi - beta) / (1 - beta)
        e_pos, e_p, e_toe = planted(1.0)
        s_pos, s_p, _ = planted(0.0)
        uy = ease(min(1.0, u ** g["swing_lag"]))
        pos = e_pos.lerp(s_pos, uy)
        lp = g["lift_peak"]
        w = 0.5 * u / lp if u < lp else 0.5 + 0.5 * (u - lp) / (1 - lp)
        pos.z += g["lift"] * math.sin(math.pi * w)
        pos.y += g["kick"] * math.sin(math.pi * min(1.0, u / 0.6))        # run: the heel comes up behind first
        p = e_p + (s_p - e_p) * ease(u) + g["swing_toe_up"] * math.sin(math.pi * u)
        toe = e_toe * (1 - ease(min(1.0, u * 2)))
    return pos, p, toe, yaw


def gait_pose(phi, g):
    """Full-body pose at phase phi of a gait cycle; left heel strike at 0, right at 0.5."""
    reset()
    set_ik(True)
    two = 2 * math.pi
    bob = -g["drop"] - g["bob"] * math.cos(2 * two * (phi - g["bob_phase"]))
    sway = g["sway"] * math.sin(two * phi)
    yaw = -g["yaw"] * math.cos(two * phi)
    roll = -g["roll"] * math.sin(two * phi)
    set_hips((sway, g["hip_fwd"], bob), (g["pelvis_pitch"], roll, yaw))
    for s, k in SIDES:
        ph = (phi + (0.0 if s == "L" else 0.5)) % 1.0
        pos, p, toe, fy = foot_path(s, ph, g)
        set_foot(s, pos, p, fy)
        rot(f"toe.{s}", toe)
        # reach
        hip = Vector(HIP_PIVOT + Vector((sway, g["hip_fwd"], bob))) + (head(f"thigh.{s}") - HIP_PIVOT)
        REPORT.setdefault(g["name"], []).append((pos - hip).length / leg_len(s))
    # trunk: lean, counter-rotation, breathing of effort
    rot("spine", g["lean"] * 0.4, yaw * -0.5, -roll * 0.4)
    rot("chest", g["lean"] * 0.6 + g["breath"] * math.sin(two * phi * 2), yaw * -0.9, -roll * 0.5)
    rot("neck", -g["lean"] * 0.5 + g["head_bob"] * math.cos(2 * two * phi), yaw * 0.6, 0)
    rot("head", -g["lean"] * 0.4 - g["pelvis_pitch"] * 0.5, yaw * 0.5, roll * 0.3)
    # arms: opposite to the legs (left arm forward when the right leg is forward), a beat behind
    for s, k in SIDES:
        sw = -k * g["arm_swing"] * math.cos(two * (phi - g["arm_lag"]))
        fwd = max(0.0, sw) / max(g["arm_swing"], 1e-6)
        rot(f"clavicle.{s}", 0, 0, 0)
        rot(f"upper_arm.{s}", g["arm_fwd"] + sw, -6 * k, -k * g["arm_in"])
        rot(f"forearm.{s}", g["elbow"] + g["elbow_swing"] * fwd, 0, 0)
        rot(f"hand.{s}", 4 + 6 * fwd, 0, -4 * k)
        rot(f"fingers.{s}", 0, 0, -k * g["fist"])
        rot(f"fingertips.{s}", 0, 0, -k * g["fist"])


BASE = dict(speed=1.5, frames=30, duty=0.6, width=0.105, toe_out=-7.0, heel_rocker=0.16, heel_off=0.55,
            strike_pitch=16.0, off_pitch=38.0, swing_lag=1.0, lift=0.07, lift_peak=0.35, kick=0.0, swing_toe_up=10.0,
            drop=0.05, bob=0.016, bob_phase=0.05, sway=0.022, yaw=6.0, roll=4.0, hip_fwd=0.0, pelvis_pitch=0.0,
            lean=3.0, breath=0.0, head_bob=1.0, arm_swing=16.0, arm_lag=0.04, arm_fwd=2.0, arm_in=9.0, elbow=14.0,
            elbow_swing=14.0, fist=0.0)
GAITS = {
    "Warden_Walk": dict(BASE, name="Warden_Walk"),
    "Warden_Run": dict(BASE, name="Warden_Run", speed=4.0, frames=20, duty=0.36, width=0.075, heel_rocker=0.12,
                       heel_off=0.42, strike_pitch=8.0, off_pitch=42.0, swing_lag=1.6, lift=0.2, lift_peak=0.4, kick=0.16,
                       swing_toe_up=16.0, drop=0.1, bob=0.03, bob_phase=0.18, sway=0.012, yaw=9.0, roll=3.0,
                       hip_fwd=-0.03, pelvis_pitch=6.0, lean=9.0, breath=1.5, head_bob=1.5, arm_swing=38.0, arm_lag=0.02,
                       arm_fwd=12.0, arm_in=4.0, elbow=78.0, elbow_swing=18.0, fist=10.0),
    "Warden_Crouch": dict(BASE, name="Warden_Crouch", speed=1.5, frames=30, duty=0.66, width=0.13, heel_rocker=0.14,
                          heel_off=0.6, strike_pitch=8.0, off_pitch=30.0, lift=0.075, drop=0.33, bob=0.012, sway=0.03,
                          yaw=7.0, roll=2.0, hip_fwd=0.06, pelvis_pitch=14.0, lean=18.0, head_bob=0.5,
                          arm_swing=14.0, arm_fwd=26.0, arm_in=4.0, elbow=48.0, elbow_swing=12.0),
}


def make_clip(name, frames, pose_fn):
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    rig.animation_data.action = act
    for f in range(frames + 1):
        pose_fn(f / frames, f)
        key_all(f + 1)
    act.frame_range = (1, frames + 1)
    return act


# ---------------------------------------------------------------- idle and downed
def idle_pose(u, f):
    reset()
    set_ik(True)
    two = 2 * math.pi
    br = math.sin(two * u)                       # one breath per 3 s loop
    shift = math.sin(two * u + 0.6)
    set_hips((0.012 * shift, 0.0, -0.012 + 0.002 * br), (0.0, -1.2 * shift, 1.5 * shift))
    for s, k in SIDES:
        a = ANKLE[s].copy()
        a.x = 0.125 * k
        set_foot(s, a, 0.0, -9.0 * k)
    rot("spine", 1.0, 0, 0.6 * shift)
    rot("chest", -1.2 * br, 0, 0.5 * shift)
    for s, k in SIDES:
        rot(f"clavicle.{s}", 0, 0, 1.6 * k * br)
    # the look round: hold, glance left, hold, back past centre to the right, settle
    keys = [(0.0, 0.0, 0.0), (0.12, 0.0, 0.0), (0.3, 24.0, -3.0), (0.45, 24.0, -3.0), (0.68, -15.0, 2.0),
            (0.82, -15.0, 2.0), (1.0, 0.0, 0.0)]
    for (u0, y0, p0), (u1, y1, p1) in zip(keys, keys[1:]):
        if u0 <= u <= u1:
            t = ease((u - u0) / (u1 - u0))
            yy, pp = y0 + (y1 - y0) * t, p0 + (p1 - p0) * t
            break
    rot("neck", 0.6 * br + pp * 0.4, yy * 0.35, 0)
    rot("head", pp * 0.6 - 2.0, yy * 0.65, -1.0 * shift)
    for s, k in SIDES:
        rot(f"upper_arm.{s}", 1.5 + 1.0 * br, -4 * k, -k * 7.0)
        rot(f"forearm.{s}", 14 + 1.5 * br, 0, 0)
        rot(f"hand.{s}", 4, 0, -3 * k)


DOWN_Z = [0.0]


def downed_pose(u, f):
    """On his back (head toward +Y), left knee up, right hand on the hip, the left arm flung out on the floor."""
    reset()
    set_ik(False)
    two = 2 * math.pi
    br = math.sin(two * u * 2)                    # two slow, laboured breaths in 4 s
    hz = HIP_PIVOT.z
    set_hips((0.0, 0.0, -hz + 0.115 + DOWN_Z[0]), (-87.0, 6.0, 8.0))
    rot("spine", -3.0 - 1.5 * br, 4.0, 0)
    rot("chest", -4.0 - 2.5 * br, 4.0, 0)
    rot("neck", 12.0 + 1.0 * br, 18.0, 0)
    rot("head", 8.0, 22.0 + 2.0 * math.sin(two * u), 6.0)
    for s, k in SIDES:
        rot(f"clavicle.{s}", 0, 0, 2.0 * k * br)
    rot("thigh.L", 48.0, 0, 6.0)                 # left knee up, the foot flat by the other shin
    rot("shin.L", -92.0, 0, 0)
    rot("foot.L", 40.0, 0, 0)
    rot("thigh.R", 4.0, 6.0, 4.0)
    rot("shin.R", -6.0, 0, 0)
    rot("foot.R", -28.0, 0, 0)
    rot("upper_arm.R", -2.0, 0.0, 8.0)         # right arm along the body, the hand by the hip
    rot("forearm.R", 8.0 + 1.0 * br, 0, 0)
    rot("hand.R", 10.0, 0, 8.0)
    rot("upper_arm.L", -3.0, 6.0, 26.0)         # left arm flung out on the floor
    rot("forearm.L", 10.0, 0, 0)
    rot("hand.L", -10.0, 0, 0)
    for s, k in SIDES:
        rot(f"fingers.{s}", 0, 0, -k * 10.0)
        rot(f"fingertips.{s}", 0, 0, -k * 10.0)
    for s, k in SIDES:
        set_foot(s, ANKLE[s], 0.0, 0.0)


def lowest_point(frames):
    deps = bpy.context.evaluated_depsgraph_get()
    lo = 9.0
    for f in frames:
        scene.frame_set(f)
        deps = bpy.context.evaluated_depsgraph_get()
        ev = mesh.evaluated_get(deps)
        me = ev.to_mesh()
        co = np.empty(len(me.vertices) * 3)
        me.vertices.foreach_get("co", co)
        lo = min(lo, float(co.reshape(-1, 3)[:, 2].min()))
        ev.to_mesh_clear()
    return lo


rig.animation_data_create()
make_clip("Warden_Idle", 90, idle_pose)
for name, g in GAITS.items():
    make_clip(name, g["frames"], lambda u, f, g=g: gait_pose(u, g))
make_clip("Warden_Downed", 120, downed_pose)
lo = lowest_point([1, 31, 61, 91])
DOWN_Z[0] = -lo + 0.004                            # rest exactly on the floor
bpy.data.actions.remove(bpy.data.actions["Warden_Downed"])
make_clip("Warden_Downed", 120, downed_pose)
print(f"[warden/animate] downed: lowest point was {lo:+.3f} m, corrected")
for name, r in REPORT.items():
    print(f"[warden/animate] {name}: max hip-ankle / leg length {max(r):.3f}")

# ---------------------------------------------------------------- bake IK -> FK, remove helpers
CLIPS = ["Warden_Idle", "Warden_Walk", "Warden_Run", "Warden_Crouch", "Warden_Downed"]
select_only(rig)
bpy.ops.object.mode_set(mode="POSE")
bpy.ops.pose.select_all(action="SELECT")
slide = {}
for name in CLIPS:
    act = bpy.data.actions[name]
    rig.animation_data.action = act
    f0, f1 = (int(x) for x in act.frame_range)
    # planted-foot check before baking: where the IK put the ball of each foot
    bpy.ops.nla.bake(frame_start=f0, frame_end=f1, only_selected=False, visual_keying=True, clear_constraints=False,
                     use_current_action=True, bake_types={"POSE"})
bpy.ops.object.mode_set(mode="OBJECT")
for pb in rig.pose.bones:
    for c in list(pb.constraints):
        pb.constraints.remove(c)
select_only(rig)
bpy.ops.object.mode_set(mode="EDIT")
for n in [b.name for b in rig.data.edit_bones if b.name.startswith(("ik_", "pole_"))]:
    rig.data.edit_bones.remove(rig.data.edit_bones[n])
bpy.ops.object.mode_set(mode="OBJECT")
for act in bpy.data.actions:
    for fc in list(act.fcurves):
        if "ik_" in fc.data_path or "pole_" in fc.data_path or "constraints" in fc.data_path:
            act.fcurves.remove(fc)

# foot plant check on the baked FK: how far the planted ball of the foot drifts in the world (in place, the floor
# moves backward at the gait speed, so subtract that)
for name, g in GAITS.items():
    act = bpy.data.actions[name]
    rig.animation_data.action = act
    S = g["speed"] / FPS
    worst = 0.0
    for s, _ in SIDES:
        pts = []
        for f in range(1, g["frames"] + 2):
            scene.frame_set(f)
            p = rig.matrix_world @ rig.pose.bones[f"toe.{s}"].head
            pts.append((f, p))
        planted = [(f, p) for f, p in pts if p.z < BALL[s].z + 0.004]
        for (fa, pa), (fb, pb_) in zip(planted, planted[1:]):
            if fb == fa + 1:
                drift = abs((pb_.y - pa.y) - S)
                worst = max(worst, drift)
    slide[name] = worst
    print(f"[warden/animate] {name}: planted ball drift vs ground {worst * 1000:.1f} mm/frame")

# ---------------------------------------------------------------- LODs, names, export
lod0 = mesh
for lod, ratio in ((1, 0.5), (2, 0.25)):
    c = lod0.copy()
    c.data = lod0.data.copy()
    c.name = c.data.name = f"SK_Warden_LOD{lod}"
    scene.collection.objects.link(c)
    d = c.modifiers.new("dec", "DECIMATE")
    d.ratio = ratio
    d.use_collapse_triangulate = True
    with bpy.context.temp_override(object=c, active_object=c):
        bpy.ops.object.modifier_move_to_index(modifier="dec", index=0)
        bpy.ops.object.modifier_apply(modifier="dec")
    select_only(c)
    bpy.ops.object.vertex_group_limit_total(limit=4)      # collapsing edges can merge a fifth influence in
    bpy.ops.object.vertex_group_normalize_all(lock_active=False)
tri = {}
for o in scene.objects:
    if o.type == "MESH":
        tri[o.name] = sum(len(p.vertices) - 2 for p in o.data.polygons)
        print(f"[warden/animate] {o.name}: {tri[o.name]} triangles")
rig.name = "SK_Warden"
rig.data.name = "SK_Warden"
scene["hl_provenance"] = json.dumps({
    "tool": "Blender 4.2 (blender/scripts/warden: body, clothes, game_mesh, materials, game_bake, animate)",
    "plan": "n/a", "licence": "own work on a CC0 base (Blender Studio Human Base Meshes v1.4.1, GEO-body_male_realistic)",
    "prompt": "none (no AI generation)", "human_edits": "procedural uniform, rig, clips by script"})
rig.animation_data.action = bpy.data.actions["Warden_Idle"]
scene.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
FBX.parent.mkdir(parents=True, exist_ok=True)
select_only(rig, *[o for o in scene.objects if o.name.startswith("SK_Warden_LOD")])
bpy.ops.export_scene.fbx(
    filepath=str(FBX), use_selection=True, object_types={"ARMATURE", "MESH"},
    apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
    add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X", use_armature_deform_only=True,
    bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
    bake_anim_simplify_factor=0.0, mesh_smooth_type="FACE", use_tspace=True, path_mode="STRIP")
info = {"triangles": tri, "clips": {n: int(bpy.data.actions[n].frame_range[1] - bpy.data.actions[n].frame_range[0])
                                     for n in CLIPS}, "foot_drift_mm_per_frame": {k: round(v * 1000, 1) for k, v in slide.items()},
        "max_reach": {k: round(max(v), 3) for k, v in REPORT.items()}, "bones": [b.name for b in rig.data.bones]}
(FBX.parent / "SK_Warden.json").write_text(json.dumps(info, indent=2) + "\n")
print(f"[warden/animate] {len(CLIPS)} clips -> {FBX}")
