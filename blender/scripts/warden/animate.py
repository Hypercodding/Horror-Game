"""The Warden (and the variants, common.CHAR) for the game, step 4: in-place clips, the torch socket, LODs and the FBX.

Clips (30 fps, in place: Unity moves the character; root motion is not used). The right hand carries the hand torch
in every clip but Downed (where it still grips it, lying on the floor):
  Warden_Idle        96 f (3.2 s) loop  breathing, small weight shifts, torch held low and forward
  Warden_Walk        32 f (1.07 s) loop 1.4 m/s searching walk (data/controller: search_speed); left arm swings
  Warden_Run         20 f (0.67 s) loop 4.0 m/s: flight phase, pumping left arm, the torch arm bent and steadier
  Warden_Crouch      32 f (1.07 s) loop crouch-walk at 1.2 m/s, hips ~30 cm lower
  Warden_Downed     120 f (4.0 s) loop  on the back, one knee up, laboured breathing
  Warden_Revive      60 f (2.0 s) loop  kneeling beside someone: the left hand presses on their chest, the torch fist
                                         pulls at their shoulder
  Warden_LookAround 120 f (4.0 s) loop  standing: the torch sweeps left and right, the head leads the beam
The variants differ in gait style (STYLE): stride/cadence per leg length, sway, arm swing, posture.
Legs (and the Revive arms) are authored with IK and baked to plain FK keys on the deform bones; the IK helpers are
then deleted. `torch_socket.R` (child of hand.R, no deform) is exported: origin = the centre of the grip, +Z (Unity
forward) = the beam, +Y = the top of the torch (the thumb lies along it).

    HL_CHAR=warden blender -b blender/warden/warden_baked.blend -P blender/scripts/warden/animate.py -- \
        --out blender/warden/warden_final.blend --fbx blender/warden/out/SK_Warden.fbx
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

FPS = 30
scene = bpy.context.scene
scene.render.fps = FPS
rig = bpy.data.objects["RIG-Warden"]
SIDES = (("L", 1.0), ("R", -1.0))
rad = math.radians

# the grip: where the barrel (3.8 cm) sits in the fist, in the hand's own frame (fractions/metres; see add_socket)
GRIP = dict(along=0.80, palm=0.030, radial=0.004, phi=52.0, curl1=72.0, curl2=88.0)

# per-character style (variety: the three of them never move alike)
STYLE = {
    "warden": dict(walk_frames=32, crouch_frames=32, run_frames=20, sway=1.0, swing=1.0, lean=0.0, width=1.0,
                   bob=1.0, head_pitch=0.0, stance=1.0, br_rate=1.0),
    "wardenF": dict(walk_frames=30, crouch_frames=30, run_frames=19, sway=1.35, swing=0.85, lean=-1.0, width=0.85,
                    bob=0.85, head_pitch=-2.0, stance=0.8, br_rate=1.25),
    "wardenB": dict(walk_frames=34, crouch_frames=34, run_frames=21, sway=1.2, swing=0.75, lean=4.0, width=1.2,
                    bob=1.2, head_pitch=4.0, stance=1.25, br_rate=0.85),
}[C.CHAR]


def select_only(*objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]


# ---------------------------------------------------------------- setup: one mesh, IK helpers, the socket
def setup():
    global mesh, REST, ANKLE, BALL, HIP_PIVOT
    body, outfit = bpy.data.objects["GEO-Warden_body"], bpy.data.objects["GEO-Warden_outfit"]
    select_only(body, outfit)
    bpy.context.view_layer.objects.active = body
    bpy.ops.object.join()
    mesh = body
    mesh.name = mesh.data.name = f"SK_{C.TAG}_LOD0"
    bpy.ops.object.vertex_group_limit_total(limit=4)
    bpy.ops.object.vertex_group_normalize_all(lock_active=False)

    select_only(rig)
    bpy.ops.object.mode_set(mode="EDIT")
    eb = rig.data.edit_bones
    add_socket(eb)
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
        h = eb[f"hand.{s}"]
        ikh = eb.new(f"ik_hand.{s}")
        ikh.head, ikh.tail, ikh.roll = h.head.copy(), h.tail.copy(), h.roll
        ikh.use_deform = False
        el = eb[f"forearm.{s}"].head
        pe = eb.new(f"pole_elbow.{s}")
        pe.head = el + Vector((0.25 * k, 0.5, 0))
        pe.tail = pe.head + Vector((0, 0.1, 0))
        pe.parent = eb["chest"]
        pe.use_deform = False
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
        a = rig.pose.bones[f"forearm.{s}"].constraints.new("IK")
        a.name = "IK"
        a.target, a.subtarget = rig, f"ik_hand.{s}"
        a.pole_target, a.pole_subtarget = rig, f"pole_elbow.{s}"
        a.chain_count = 2
        a2 = rig.pose.bones[f"hand.{s}"].constraints.new("COPY_ROTATION")
        a2.name = "HandRot"
        a2.target, a2.subtarget = rig, f"ik_hand.{s}"
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION" if pb.name in ("hips",) or pb.name.startswith(("ik_", "fingers", "thumb")) else "XYZ"
    REST = {b.name: b.matrix_local.copy() for b in rig.data.bones}
    fit_pole()
    ANKLE = {s: head(f"foot.{s}") for s, _ in SIDES}
    BALL = {s: head(f"toe.{s}") for s, _ in SIDES}
    HIP_PIVOT = head("hips")


SOCKET = {}


def add_socket(eb):
    """torch_socket.R: the centre of the barrel in the fist; Z = beam, Y = the top of the torch (the thumb's side).
    Power grip: the barrel crosses the palm obliquely, its beam end (thumb side) tilted `phi` from the hand's long axis
    toward the thumb (not 90: the little finger closes nearer the wrist)."""
    h, th = eb["hand.R"], eb["thumb.R"]
    d = (h.tail - h.head).normalized()
    t = th.tail - h.head
    radial = (t - d * t.dot(d)).normalized()
    palm = d.cross(radial)
    if palm.x < 0:                                   # the right palm faces the body's midline (+X) in the rest pose
        palm = -palm
    L = (h.tail - h.head).length
    centre = h.head + d * (L * GRIP["along"]) + palm * GRIP["palm"] + radial * GRIP["radial"]
    phi = rad(GRIP["phi"])
    beam = (d * math.cos(phi) + radial * math.sin(phi)).normalized()
    up = -d - beam * (-d).dot(beam)
    up.normalize()
    s = eb.new("torch_socket.R")
    s.head = centre
    s.tail = centre + up * 0.05
    s.align_roll(beam)
    s.parent = h
    s.use_deform = False
    SOCKET.update(beam=beam.copy(), up=up.copy(), palm=palm.copy(), radial=radial.copy(), d=d.copy(), centre=centre.copy())


def head(name):
    return REST[name].to_translation()


def leg_len(s):
    b = rig.data.bones
    return b[f"thigh.{s}"].length + b[f"shin.{s}"].length


def fit_pole():
    """Pole angles that leave the rest pose unchanged (legs and arms)."""
    for chain in ("shin", "forearm"):
        set_ik(True, arms=(chain == "forearm"), legs=(chain == "shin"))
        best = None
        for ang in (-90, 0, 90, 180):
            for s, _ in SIDES:
                rig.pose.bones[f"{chain}.{s}"].constraints["IK"].pole_angle = rad(ang)
            bpy.context.view_layer.update()
            err = 0.0
            for s, _ in SIDES:
                pb, b = rig.pose.bones[f"{chain}.{s}"], rig.data.bones[f"{chain}.{s}"]
                err += (pb.head - b.head_local).length + (pb.tail - b.tail_local).length
            if best is None or err < best[0]:
                best = (err, ang)
        for s, _ in SIDES:
            rig.pose.bones[f"{chain}.{s}"].constraints["IK"].pole_angle = rad(best[1])
        set_ik(False, arms=True, legs=True)
        print(f"[warden/animate] {chain} IK pole angle {best[1]} deg (rest error {best[0] * 1000:.1f} mm)")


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


def set_foot(s, pos, pitch_up, yaw, roll=0.0):
    """The IK foot target: ankle at `pos`, toes up by `pitch_up` degrees, turned by `yaw` about the vertical."""
    R = Matrix.Rotation(rad(yaw), 4, "Z") @ Matrix.Rotation(rad(-pitch_up), 4, "X") @ Matrix.Rotation(rad(roll), 4, "Y")
    rest_rot = REST[f"ik_foot.{s}"].to_3x3().to_4x4()
    rig.pose.bones[f"ik_foot.{s}"].matrix = Matrix.Translation(pos) @ R @ rest_rot


def set_hand(s, pos, rot_world: Matrix):
    """The IK hand target: wrist at `pos`, the hand turned by `rot_world` (3x3, applied to its rest orientation)."""
    rest_rot = REST[f"ik_hand.{s}"].to_3x3()
    rig.pose.bones[f"ik_hand.{s}"].matrix = Matrix.Translation(pos) @ (rot_world @ rest_rot).to_4x4()


def rot(name, x=0.0, y=0.0, z=0.0):
    rig.pose.bones[name].rotation_euler = (rad(x), rad(y), rad(z))


def rot_world_axis(name, axis_world: Vector, deg: float):
    """Rotate a (quaternion) bone about a direction given in armature rest space."""
    R = REST[name].to_3x3()
    a = (R.inverted() @ axis_world).normalized()
    rig.pose.bones[name].rotation_quaternion = Quaternion(a, rad(deg))


def key_all(frame):
    for pb in rig.pose.bones:
        if pb.rotation_mode == "QUATERNION":
            pb.keyframe_insert("rotation_quaternion", frame=frame)
        else:
            pb.keyframe_insert("rotation_euler", frame=frame)
        pb.keyframe_insert("location", frame=frame)
    for s, _ in SIDES:
        for bone, cn in (("shin.", "IK"), ("foot.", "FootRot"), ("forearm.", "IK"), ("hand.", "HandRot")):
            rig.pose.bones[bone + s].constraints[cn].keyframe_insert("influence", frame=frame)


def set_ik(on: bool, arms=False, legs=True):
    for s, _ in SIDES:
        if legs:
            rig.pose.bones[f"shin.{s}"].constraints["IK"].influence = 1.0 if on else 0.0
            rig.pose.bones[f"foot.{s}"].constraints["FootRot"].influence = 1.0 if on else 0.0
        if arms:
            rig.pose.bones[f"forearm.{s}"].constraints["IK"].influence = 1.0 if on else 0.0
            rig.pose.bones[f"hand.{s}"].constraints["HandRot"].influence = 1.0 if on else 0.0


def ease(u):
    return u * u * (3 - 2 * u)


def lerp_keys(keys, u):
    """Piecewise eased interpolation of (u, values...) tuples."""
    for k0, k1 in zip(keys, keys[1:]):
        if k0[0] <= u <= k1[0]:
            t = ease((u - k0[0]) / (k1[0] - k0[0]))
            return [a + (b - a) * t for a, b in zip(k0[1:], k1[1:])]
    return list(keys[-1][1:])


# ---------------------------------------------------------------- hands and arms
def grip(strength=1.0):
    """Right fist round the barrel: fingers curl about the barrel axis, the thumb lies along the top of the torch."""
    beam, up, palm = SOCKET["beam"], SOCKET["up"], SOCKET["palm"]
    for name, ang in (("fingers.R", GRIP["curl1"]), ("fingertips.R", GRIP["curl2"])):
        rot_world_axis(name, beam * CURL_SIGN[name], ang * strength)
    # thumb: from its rest direction to along the barrel's upper side, pressing in a little
    R = REST["thumb.R"].to_3x3()
    cur = (R @ Vector((0, 1, 0))).normalized()
    want = (beam * 0.86 + palm * 0.30 - up * 0.10).normalized()
    q = cur.rotation_difference(want)
    q = Quaternion().slerp(q, strength)
    ql = (R.inverted() @ q.to_matrix() @ R).to_quaternion()
    rig.pose.bones["thumb.R"].rotation_quaternion = ql
    rot_world_axis("thumb_tip.R", palm.cross(beam).normalized() * THUMB_SIGN[0], 12.0 * strength)


def relaxed_left(curl=0.0):
    """Left hand: the rest pose is already a relaxed curl; `curl` (deg) closes it a little more (run)."""
    for name in ("fingers.L", "fingertips.L"):
        b = rig.data.bones[name]
        rot_world_axis(name, CURL_AXIS_L * 1.0, curl)


CURL_SIGN = {}
THUMB_SIGN = [1.0]
CURL_AXIS_L = Vector((0, -1, 0))


def calibrate_curl():
    """Which way round the beam axis closes the fist (fingertips toward the palm)."""
    beam, centre = SOCKET["beam"], SOCKET["centre"]
    for name in ("fingers.R", "fingertips.R"):
        # the finger tip must close onto the barrel: rotating about the barrel axis (through the finger's own joint)
        # by the curl must bring the fingertip nearer the barrel's axis line
        R = REST[name]
        tail = R @ Vector((0, rig.data.bones[name].length, 0))
        hd = R.to_translation()

        def dist_axis(p):
            v = p - centre
            return (v - beam * v.dot(beam)).length
        best = None
        for sg in (1.0, -1.0):
            t2 = hd + Matrix.Rotation(rad(60) * sg, 3, beam) @ (tail - hd)
            if best is None or dist_axis(t2) < best[0]:
                best = (dist_axis(t2), sg)
        CURL_SIGN[name] = best[1]
    # the left hand curls about its own knuckle line (mirror of the right's radial direction)
    hd = REST["hand.L"]
    d = (hd.to_3x3() @ Vector((0, 1, 0))).normalized()
    th = REST["thumb.L"] @ Vector((0, rig.data.bones["thumb.L"].length, 0)) - hd.to_translation()
    radial = (th - d * th.dot(d)).normalized()
    palm_l = d.cross(radial)
    if palm_l.x > 0:
        palm_l = -palm_l
    v = (REST["fingers.L"].to_3x3() @ Vector((0, 1, 0)))
    r = Matrix.Rotation(rad(30), 3, radial) @ v
    global CURL_AXIS_L
    CURL_AXIS_L = radial if (r - v).dot(palm_l) > 0 else -radial
    print(f"[warden/animate] curl signs {CURL_SIGN}")


def torch_arm(fwd, abd, twist, elbow, pron, wrist_x=0.0, wrist_z=0.0):
    """Right (torch) arm, FK. fwd: upper arm raised forward; abd: brought in toward the body (deg from the A-pose);
    twist: upper arm internal rotation; elbow: flexion; pron: forearm twist; wrist: flexion / deviation."""
    rot("upper_arm.R", fwd, -twist, abd)
    rot("forearm.R", elbow, pron, 0)
    rot("hand.R", wrist_x, 0, wrist_z)


WRIST = []


def aim_torch(pitch, yaw, frame_yaw=0.0, strength=1.0, roll=0.0):
    """Turn the right hand (at the wrist) so the beam points at (pitch below horizontal, yaw to his left) in the
    character frame, by the smallest wrist rotation from where the arm pose already puts it. Logs the wrist angle."""
    pb = rig.pose.bones["hand.R"]
    rot("hand.R", 0, 0, 0)
    bpy.context.view_layer.update()
    S = REST["hand.R"].inverted() @ REST["torch_socket.R"]
    b = Matrix.Rotation(rad(yaw + frame_yaw), 3, "Z") @ Matrix.Rotation(rad(pitch), 3, "X") @ Vector((0, -1, 0))
    # 1. forearm pronation/supination does what it can (a twist about the forearm's own axis, limited to +-70 deg)
    fa = rig.pose.bones["forearm.R"]
    a = (fa.tail - fa.head).normalized()
    b0 = ((pb.matrix @ S).to_3x3() @ Vector((0, 0, 1))).normalized()
    p0, p1 = b0 - a * b0.dot(a), b - a * b.dot(a)
    if p0.length > 1e-4 and p1.length > 1e-4:
        th = p0.normalized().angle(p1.normalized())
        if a.dot(p0.cross(p1)) < 0:
            th = -th
        th = max(-rad(70), min(rad(70), th))
        F = fa.matrix.copy()
        fa.matrix = Matrix.Translation(F.to_translation()) @ (Matrix.Rotation(th, 3, a) @ F.to_3x3()).to_4x4()
        bpy.context.view_layer.update()
    # 2. the wrist takes the rest by the smallest rotation
    H0 = pb.matrix.copy()
    b0 = ((H0 @ S).to_3x3() @ Vector((0, 0, 1))).normalized()
    q = Quaternion().slerp(b0.rotation_difference(b), strength)
    if roll:
        q = Quaternion(b, rad(roll)) @ q          # turn the fist about the beam (first-person framing)
    WRIST.append(math.degrees(q.angle))
    pb.matrix = Matrix.Translation(H0.to_translation()) @ (q.to_matrix() @ H0.to_3x3()).to_4x4()
    bpy.context.view_layer.update()


def free_arm(fwd, abd, twist, elbow, wrist_x=4.0):
    """Left (free) arm, FK, the mirror conventions of torch_arm."""
    rot("upper_arm.L", fwd, twist, -abd)
    rot("forearm.L", elbow, 0, 0)
    rot("hand.L", wrist_x, 0, 3.0)


# carry pose of the torch arm (relaxed, hanging, forearm raised; the beam goes forward and a little down)
CARRY = dict(fwd=5.0, abd=17.0, twist=8.0, elbow=13.0, pron=0.0, pitch=12.0, yaw=4.0, aim=1.0)


def arms(swing_l, swing_r, elbow_l, carry=None, fwd_l=0.0, abd_l=17.0, curl_l=0.0, breath=0.0, aim=(0.0, 0.0)):
    """Both arms; the torch arm is posed by FK, then the wrist aims the beam (carry pitch/yaw + `aim` offsets)."""
    c = dict(CARRY, **(carry or {}))
    torch_arm(c["fwd"] + swing_r, c["abd"] + 0.6 * breath, c["twist"], c["elbow"] + 0.3 * swing_r, c["pron"])
    free_arm(fwd_l + swing_l, abd_l + 0.6 * breath, 6.0, elbow_l)
    grip()
    relaxed_left(curl_l)
    aim_torch(c["pitch"] + aim[0], c["yaw"] + aim[1], strength=c["aim"])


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
    set_ik(False, arms=True, legs=False)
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
        hip = Vector(HIP_PIVOT + Vector((sway, g["hip_fwd"], bob))) + (head(f"thigh.{s}") - HIP_PIVOT)
        REPORT.setdefault(g["name"], []).append((pos - hip).length / leg_len(s))
    br = math.sin(two * phi * 2)
    lean = g["lean"] + STYLE["lean"]
    rot("spine", lean * 0.4, yaw * -0.5, -roll * 0.4)
    rot("chest", lean * 0.6 + g["breath"] * br, yaw * -0.9, -roll * 0.5)
    rot("neck", -lean * 0.5 + g["head_bob"] * math.cos(2 * two * phi) + STYLE["head_pitch"] * 0.5, yaw * 0.6, 0)
    rot("head", -lean * 0.4 - g["pelvis_pitch"] * 0.5 + STYLE["head_pitch"] * 0.5, yaw * 0.5, roll * 0.3)
    # arms: opposite to the legs (left arm forward when the right leg is forward), a beat behind
    sw = math.cos(two * (phi - g["arm_lag"]))
    swing_l = -g["arm_swing"] * STYLE["swing"] * sw            # left arm forward at phi = 0.5 (right heel strike)
    swing_r = g["torch_swing"] * STYLE["swing"] * sw
    fwd_frac = max(0.0, -sw)
    arms(swing_l, swing_r, g["elbow"] + g["elbow_swing"] * fwd_frac, g["carry"], g["arm_fwd"], g["arm_in"],
         g["fist"], aim=(-0.5 * swing_r, 0.0))


BASE = dict(speed=1.4, frames=STYLE["walk_frames"], duty=0.61, width=0.10 * STYLE["width"], toe_out=-7.0,
            heel_rocker=0.16, heel_off=0.55, strike_pitch=15.0, off_pitch=34.0, swing_lag=1.0, lift=0.06,
            lift_peak=0.35, kick=0.0, swing_toe_up=10.0, drop=0.068, bob=0.014 * STYLE["bob"], bob_phase=0.05,
            sway=0.02 * STYLE["sway"], yaw=5.0, roll=3.5 * STYLE["sway"], hip_fwd=0.0, pelvis_pitch=0.0, lean=3.0,
            breath=0.0, head_bob=1.0, arm_swing=15.0, torch_swing=4.0, arm_lag=0.04, arm_fwd=1.0, arm_in=18.0,
            elbow=14.0, elbow_swing=12.0, fist=0.0, carry=None)
GAITS = {
    "Warden_Walk": dict(BASE, name="Warden_Walk"),
    "Warden_Run": dict(BASE, name="Warden_Run", speed=4.0, frames=STYLE["run_frames"], duty=0.36, width=0.075,
                       heel_rocker=0.12, heel_off=0.42, strike_pitch=8.0, off_pitch=42.0, swing_lag=1.6, lift=0.2,
                       lift_peak=0.4, kick=0.16, swing_toe_up=16.0, drop=0.1, bob=0.03 * STYLE["bob"], bob_phase=0.18,
                       sway=0.012, yaw=9.0, roll=3.0, hip_fwd=-0.03, pelvis_pitch=6.0, lean=9.0, breath=1.5,
                       head_bob=1.5, arm_swing=36.0, torch_swing=16.0, arm_lag=0.02, arm_fwd=10.0, arm_in=14.0,
                       elbow=80.0, elbow_swing=16.0, fist=25.0,
                       carry=dict(fwd=0.0, elbow=58.0, twist=6.0, pron=0.0, pitch=22.0, yaw=6.0, aim=0.5)),
    "Warden_Crouch": dict(BASE, name="Warden_Crouch", speed=1.2, frames=STYLE["crouch_frames"], duty=0.66,
                          width=0.13 * STYLE["width"], heel_rocker=0.14, heel_off=0.6, strike_pitch=8.0,
                          off_pitch=30.0, lift=0.07, drop=0.31, bob=0.012, sway=0.03, yaw=7.0, roll=2.0,
                          hip_fwd=0.06, pelvis_pitch=14.0, lean=18.0, head_bob=0.5, arm_swing=10.0, torch_swing=3.0,
                          arm_fwd=22.0, arm_in=12.0, elbow=44.0, elbow_swing=10.0,
                          carry=dict(fwd=16.0, elbow=30.0, abd=13.0, pitch=18.0, aim=0.85)),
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


# ---------------------------------------------------------------- idle, look-round, downed, revive
def stand(shift, br, a=0.012):
    set_ik(True)
    set_ik(False, arms=True, legs=False)
    set_hips((a * shift, 0.0, -0.012 + 0.002 * br), (0.0, -1.2 * shift, 1.5 * shift))
    st = STYLE["stance"]
    for s, k in SIDES:
        an = ANKLE[s].copy()
        an.x = 0.125 * k * st
        set_foot(s, an, 0.0, -9.0 * k)


def idle_pose(u, f):
    reset()
    two = 2 * math.pi
    br = math.sin(two * u)                       # one slow breath per loop
    shift = math.sin(two * u + 0.6)
    stand(shift, br)
    lean = STYLE["lean"]
    rot("spine", 1.0 + lean * 0.4, 0, 0.6 * shift)
    rot("chest", -1.2 * br + lean * 0.6, 0, 0.5 * shift)
    for s, k in SIDES:
        rot(f"clavicle.{s}", 0, 0, 1.4 * k * br)
    # a small glance: the eyes go where the beam goes, then back
    yy, pp = lerp_keys([(0.0, 0.0, 0.0), (0.25, 0.0, 0.0), (0.4, 9.0, 2.0), (0.6, 9.0, 2.0), (0.8, -4.0, 0.0),
                        (1.0, 0.0, 0.0)], u)
    rot("neck", 0.6 * br + pp * 0.4 + STYLE["head_pitch"] * 0.5, yy * 0.35, 0)
    rot("head", pp * 0.6 - 2.0 + STYLE["head_pitch"] * 0.5, yy * 0.65, -1.0 * shift)
    arms(0.6 * br, 0.4 * br, 12.0 + 1.0 * br, {"fwd": CARRY["fwd"] + 1.5 * math.sin(two * u)}, 1.0, 18.0, 0.0, br)


def look_pose(u, f):
    """Standing, searching: torch up a little and sweeping; head leads the beam; the body turns with it."""
    reset()
    two = 2 * math.pi
    br = math.sin(two * u * 3)
    shift = math.sin(two * u + 1.2)
    stand(shift, br, 0.008)
    # (u, yaw of the search in degrees (+ = his left), pitch of the beam)
    yw, pt = lerp_keys([(0.0, 0.0, 0.0), (0.08, 0.0, 0.0), (0.3, 38.0, -2.0), (0.42, 38.0, -2.0), (0.47, 30.0, 0.0),
                        (0.72, -36.0, 3.0), (0.84, -36.0, 3.0), (1.0, 0.0, 0.0)], u)
    hy, hp = lerp_keys([(0.0, 0.0, 0.0), (0.05, 0.0, 0.0), (0.24, 44.0, -3.0), (0.4, 40.0, -3.0), (0.45, 30.0, 0.0),
                        (0.66, -42.0, 3.0), (0.82, -40.0, 3.0), (0.96, 0.0, 0.0), (1.0, 0.0, 0.0)], u)  # leads
    set_hips((0.008 * shift, 0.0, -0.012 + 0.002 * br), (0.0, -1.2 * shift, 1.5 * shift + yw * 0.12))
    rot("spine", 1.5, yw * 0.18, 0)
    rot("chest", 2.0 - 1.0 * br - pt * 0.3, yw * 0.28, 0)
    rot("neck", 0.5 * br + hp * 0.4, (hy - yw * 0.58) * 0.4, 0)
    rot("head", hp * 0.6 - 2.0, (hy - yw * 0.58) * 0.6, 0)
    for s, k in SIDES:
        rot(f"clavicle.{s}", 0, 0, 1.2 * k * br)
    # the torch arm comes up to search: the arm swings across the body with the sweep, the wrist aims
    arms(0.4 * br, 0.0, 14.0, {"fwd": 20.0 - 0.05 * abs(yw), "elbow": 26.0, "aim": 0.85, "abd": 15.0 + 0.12 * yw,
                               "twist": 10.0 - 0.3 * yw, "pitch": 9.0 + pt, "yaw": 2.0},
         2.0, 18.0, 0.0, br, aim=(0.0, yw * 1.05))


DOWN_Z = [0.0]


def downed_pose(u, f):
    """On his back (head toward +Y), left knee up, the torch fist on the floor by the hip, the left arm flung out."""
    reset()
    set_ik(False, arms=True, legs=True)
    two = 2 * math.pi
    br = math.sin(two * u * 2)                    # two slow, laboured breaths in 4 s
    gasp = max(0.0, math.sin(two * u * 2)) ** 3
    hz = HIP_PIVOT.z
    set_hips((0.0, 0.0, -hz + 0.115 + DOWN_Z[0]), (-87.0, 6.0, 8.0))
    rot("spine", -3.0 - 1.5 * br, 4.0, 0)
    rot("chest", -4.0 - 3.0 * br - 1.5 * gasp, 4.0, 0)
    rot("neck", 12.0 + 1.0 * br, 18.0, 0)
    rot("head", 8.0 - 3.0 * gasp, 22.0 + 2.0 * math.sin(two * u), 6.0)
    for s, k in SIDES:
        rot(f"clavicle.{s}", 0, 0, 2.5 * k * br)
    rot("thigh.L", 48.0, 0, 6.0)                 # left knee up, the foot flat by the other shin
    rot("shin.L", -92.0, 0, 0)
    rot("foot.L", 40.0, 0, 0)
    rot("thigh.R", 4.0, 6.0, 4.0)
    rot("shin.R", -6.0, 0, 0)
    rot("foot.R", -28.0, 0, 0)
    torch_arm(-2.0, 22.0, -10.0, 26.0 + 1.0 * br, -40.0, 0.0, 0.0)    # the torch fist by the hip, still holding on
    grip(0.92)
    rot("upper_arm.L", -3.0, 6.0, 26.0)         # left arm flung out on the floor
    rot("forearm.L", 10.0, 0, 0)
    rot("hand.L", -10.0, 0, 0)
    relaxed_left(10.0)
    for s, k in SIDES:
        set_foot(s, ANKLE[s], 0.0, 0.0)


def revive_pose(u, f):
    """Kneeling on both knees beside a fallen teammate lying in front: the left palm pushes on their chest (two
    pushes a loop), the torch fist grips their shoulder and pulls on the off-beat; the trunk pumps with it."""
    reset()
    set_ik(True, arms=True, legs=True)
    two = 2 * math.pi
    push = 0.5 - 0.5 * math.cos(two * u * 2)            # 0..1 twice per loop (press)
    pull = 0.5 - 0.5 * math.cos(two * (u * 2 + 0.5))     # off-beat
    st = STYLE["stance"]
    sc = HIP_PIVOT.z / 0.991                             # the variants are shorter / taller
    set_hips((0.0, 0.065 * sc, 0.50 * sc - HIP_PIVOT.z - 0.03 * push), (24.0 + 6.0 * push, 0.0, 0.0))
    for s, k in SIDES:
        # shins on the floor, toes tucked under: the ankle behind the knee, the foot pitched toes-down
        knee = Vector((0.12 * k * st, -0.12 * sc, 0.06))
        an = knee + Vector((0.01 * k, 0.40 * sc, 0.03))
        set_foot(s, an, -80.0, -6.0 * k)
        rot(f"toe.{s}", 55.0)
        rig.pose.bones[f"pole_knee.{s}"].location = (0, 0, 0)
    rot("spine", 16.0 + 4.0 * push, 0, 0)
    rot("chest", 12.0 + 4.0 * push, -6.0, 0)
    rot("neck", -14.0, -4.0, 0)
    rot("head", -12.0 + 4.0 * pull, -6.0, 0)
    # hands: the patient's chest centre is ~0.55 m in front at 0.24 m up; their right shoulder at his right
    chest = Vector((0.05, -0.56, 0.25 - 0.045 * push))
    shoulder = Vector((-0.20, -0.48 + 0.05 * pull, 0.21 + 0.02 * pull))
    set_hand("L", chest + Vector((0.04, 0.06, 0.03)), Matrix.Rotation(rad(-70), 3, "X") @ Matrix.Rotation(rad(-30), 3, "Y"))
    set_hand("R", shoulder, Matrix.Rotation(rad(-55), 3, "X") @ Matrix.Rotation(rad(35), 3, "Y"))
    grip()
    relaxed_left(-6.0)


def lowest_point(frames):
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


REPORT = {}
CLIPS = ["Warden_Idle", "Warden_Walk", "Warden_Run", "Warden_Crouch", "Warden_Downed", "Warden_Revive",
         "Warden_LookAround"]
LENGTH = {"Warden_Idle": 96, "Warden_Downed": 120, "Warden_Revive": 60, "Warden_LookAround": 120}


def build_clips(only=None):
    rig.animation_data_create()
    calibrate_curl()
    want = only or CLIPS
    if "Warden_Idle" in want:
        make_clip("Warden_Idle", LENGTH["Warden_Idle"], idle_pose)
    for name, g in GAITS.items():
        if name in want:
            make_clip(name, g["frames"], lambda u, f, g=g: gait_pose(u, g))
    if "Warden_Downed" in want:
        make_clip("Warden_Downed", 120, downed_pose)
        lo = lowest_point([1, 31, 61, 91])
        DOWN_Z[0] = -lo + 0.004                            # rest exactly on the floor
        bpy.data.actions.remove(bpy.data.actions["Warden_Downed"])
        make_clip("Warden_Downed", 120, downed_pose)
        print(f"[warden/animate] downed: lowest point was {lo:+.3f} m, corrected")
    if "Warden_Revive" in want:
        make_clip("Warden_Revive", LENGTH["Warden_Revive"], revive_pose)
    if "Warden_LookAround" in want:
        make_clip("Warden_LookAround", LENGTH["Warden_LookAround"], look_pose)
    if WRIST:
        print(f"[warden/animate] torch wrist correction: mean {sum(WRIST) / len(WRIST):.1f} deg, max {max(WRIST):.1f} deg")
    for name, r in REPORT.items():
        print(f"[warden/animate] {name}: max hip-ankle / leg length {max(r):.3f}")


def bake_and_strip(clips):
    select_only(rig)
    bpy.ops.object.mode_set(mode="POSE")
    bpy.ops.pose.select_all(action="SELECT")
    for name in clips:
        act = bpy.data.actions[name]
        rig.animation_data.action = act
        f0, f1 = (int(x) for x in act.frame_range)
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


def foot_drift():
    """How far the planted ball of the foot drifts against the ground (in place, the floor moves back at the speed)."""
    slide = {}
    for name, g in GAITS.items():
        act = bpy.data.actions[name]
        rig.animation_data.action = act
        S = g["speed"] / FPS
        worst, tot, n = 0.0, 0.0, 0
        for s, _ in SIDES:
            pts = []
            for f in range(1, g["frames"] + 2):
                scene.frame_set(f)
                pts.append((f, rig.matrix_world @ rig.pose.bones[f"toe.{s}"].head))
            planted = [(f, p) for f, p in pts if p.z < BALL[s].z + 0.004]
            for (fa, pa), (fb, pb_) in zip(planted, planted[1:]):
                if fb == fa + 1:
                    drift = abs((pb_.y - pa.y) - S)
                    worst = max(worst, drift)
                    tot += drift
                    n += 1
        slide[name] = (worst, tot / max(n, 1))
        print(f"[warden/animate] {name}: planted ball drift vs ground max {worst * 1000:.1f} / mean "
              f"{tot / max(n, 1) * 1000:.1f} mm/frame")
    return slide


def socket_report():
    """The socket relative to hand.R, in Blender bone space and in Unity's (x mirrored) convention."""
    b = rig.data.bones["torch_socket.R"]
    h = rig.data.bones["hand.R"]
    M = h.matrix_local.inverted() @ b.matrix_local
    p = M.to_translation()
    z = M.to_3x3() @ Vector((0, 0, 1))
    y = M.to_3x3() @ Vector((0, 1, 0))
    q = M.to_quaternion()
    return {"parent": "hand.R", "blender_local_pos": [round(v, 4) for v in p],
            "blender_local_beam_axis": [round(v, 4) for v in z], "blender_local_up_axis": [round(v, 4) for v in y],
            "unity_local_pos": [round(-p.x, 4), round(p.y, 4), round(p.z, 4)],
            "unity_local_forward": [round(-z.x, 4), round(z.y, 4), round(z.z, 4)],
            "unity_local_up": [round(-y.x, 4), round(y.y, 4), round(y.z, 4)],
            "unity_local_rotation_xyzw": [round(q.x, 5), round(-q.y, 5), round(-q.z, 5), round(q.w, 5)]}


def lods_and_export(out, fbx, slide):
    lod0 = mesh
    for lod, ratio in ((1, 0.5), (2, 0.25)):
        c = lod0.copy()
        c.data = lod0.data.copy()
        c.name = c.data.name = f"SK_{C.TAG}_LOD{lod}"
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
    rig.name = f"SK_{C.TAG}"
    rig.data.name = f"SK_{C.TAG}"
    scene["hl_provenance"] = json.dumps({
        "tool": "Blender 4.2 (blender/scripts/warden: body, clothes, game_mesh, materials, game_bake, animate)",
        "plan": "n/a", "licence": f"own work on a CC0 base (Blender Studio Human Base Meshes v1.4.1, {C.BASE})",
        "prompt": "none (no AI generation)", "human_edits": "procedural uniform, rig, clips by script"})
    rig.animation_data.action = bpy.data.actions["Warden_Idle"]
    scene.frame_set(1)
    bpy.ops.wm.save_as_mainfile(filepath=str(out))
    fbx.parent.mkdir(parents=True, exist_ok=True)
    select_only(rig, *[o for o in scene.objects if o.name.startswith(f"SK_{C.TAG}_LOD")])
    bpy.ops.export_scene.fbx(
        filepath=str(fbx), use_selection=True, object_types={"ARMATURE", "MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X", use_armature_deform_only=False,
        bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, mesh_smooth_type="FACE", use_tspace=True,
        path_mode="STRIP")
    clips = {n: {"frames": int(bpy.data.actions[n].frame_range[1] - bpy.data.actions[n].frame_range[0]),
                 "seconds": round((bpy.data.actions[n].frame_range[1] - bpy.data.actions[n].frame_range[0]) / FPS, 3),
                 "loop": True} for n in CLIPS}
    for n, g in GAITS.items():
        clips[n]["speed_m_s"] = g["speed"]
        clips[n]["step_m"] = round(g["speed"] * g["frames"] / FPS / 2, 3)
    info = {"character": C.CHAR, "height_m": round(max(v.co.z for v in mesh.data.vertices), 3), "triangles": tri,
            "clips": clips, "foot_drift_mm_per_frame": {k: {"max": round(v[0] * 1000, 1), "mean": round(v[1] * 1000, 1)}
                                                        for k, v in slide.items()},
            "max_reach": {k: round(max(v), 3) for k, v in REPORT.items()}, "bones": [b.name for b in rig.data.bones],
            "torch_socket": socket_report()}
    (fbx.parent / f"SK_{C.TAG}.json").write_text(json.dumps(info, indent=2) + "\n")
    print(f"[warden/animate] {len(CLIPS)} clips -> {fbx}")


def main():
    out, fbx = Path(C.arg("--out")), Path(C.arg("--fbx"))
    setup()
    build_clips()
    bake_and_strip(CLIPS)
    slide = foot_drift()
    lods_and_export(out, fbx, slide)


if __name__ == "__main__":
    main()
