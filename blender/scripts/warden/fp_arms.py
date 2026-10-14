"""First-person hero arms, stage 4: placement in the camera, the clips, checks and the FBX (SK_FPArms).

Stages (scripts/fp_arms.sh runs them in order):
  fp_src.py    hands from the CC0 base body at sculpt resolution, measured joints, rig, weights
  fp_grip.py   the right hand closes on the torch's real barrel, the left relaxes; both become the rest pose
  fp_skin.py   sleeves and cuffs, one 2048 atlas, baked albedo / normal / smoothness
  fp_arms.py   this: where the hands sit in view, FP_Idle / FP_Walk / FP_Run / FP_Crouch (30 fps loops), export

Camera space (Blender): the camera sits at the origin looking down -Y with +Z up (Unity: origin, +Z forward, +Y up).
Parent the FBX root to the camera with identity local transform. torch_socket.R: origin = the barrel's centre in the
fist, +Z = the beam, +Y = the torch's top (the thumb's side); the game parents SM_HandTorch to it at (0, -0.034, 0).

Each arm is a two-bone chain solved analytically: the hand (and so the torch) goes exactly where the shot needs it,
the elbow hangs down and out, the forearm takes the pronation and the wrist only what is left (logged). The fingers
never leave the grip; they only breathe (a slow squeeze on the barrel, a slight drift on the left hand).

    blender -b blender/warden/fp_skin.blend -P blender/scripts/warden/fp_arms.py -- \
        --out blender/warden/fp_arms.blend --fbx blender/warden/out/SK_FPArms.fbx
"""
from __future__ import annotations

import json
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import common as C  # noqa: E402
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "kit"))
import hand_torch_dims as TD  # noqa: E402

PEN = []

OUT, FBX = Path(C.arg("--out")), Path(C.arg("--fbx"))
scene = bpy.context.scene
rig = bpy.data.objects["SK_FPArms"]
mesh = bpy.data.objects["SK_FPArms_LOD0"]
REST = {b.name: b.matrix_local.copy() for b in rig.data.bones}
D2R = math.pi / 180
FINGERS = ("index", "middle", "ring", "pinky", "thumb")

# the shot (camera space, metres): where the torch's grip centre sits, where the beam points, how the fist is rolled;
# the left wrist low on the left, mostly below the frame
GRIP = Vector((float(C.arg("--gx", -0.200)), float(C.arg("--gy", -0.440)), float(C.arg("--gz", -0.240))))
# the beam's pitch UP and yaw toward the centre (degrees): held low, the torch points up toward the middle of the view
BEAM_PITCH, BEAM_YAW = float(C.arg("--pitch", 10.0)), float(C.arg("--yaw", 22.0))
ROLL = float(C.arg("--roll", -28.0))                                           # torch top leans this far to the left
L_WRIST = Vector((0.180, -0.350, -0.215))
_W = json.loads(scene["fp_grip"]).get("wrist", {}) if "fp_grip" in scene else {}
DEV_R, EXT_R = _W.get("R", (32.0, 10.0))
DEV_L, EXT_L = _W.get("L", (0.0, -16.0))      # wrist: ulnar deviation, extension
# the forearms come up into the shot from the lower corners (elbow -> wrist)
FORE_R = Vector((-0.35, -0.80, 0.50)).normalized()
# the fist held out like a torch is: thumb side forward along the beam, the back of the hand up and to the right,
# the wrist bent down a little so the beam reaches forward while the forearm rises from below
BACK_R = Vector((-0.90, -0.35, -0.10)).normalized()
FORE_L = Vector((0.30, -0.80, 0.52)).normalized()


def frame(head, y, z_hint):
    y = y.normalized()
    z = (z_hint - y * z_hint.dot(y)).normalized()
    x = y.cross(z)
    m = Matrix((x, y, z)).transposed().to_4x4()
    m.translation = head
    return m


def two_bone(shoulder, target, L1, L2, pole):
    """Elbow position for a two-bone chain reaching `target`, bending toward `pole`."""
    d = target - shoulder
    dist = min(d.length, (L1 + L2) * 0.999)
    dn = d.normalized()
    a = (L1 * L1 + dist * dist - L2 * L2) / (2 * dist)
    h = math.sqrt(max(L1 * L1 - a * a, 0.0))
    p = pole - shoulder
    p = (p - dn * p.dot(dn)).normalized()
    return shoulder + dn * a + p * h


def set_world(name, M):
    pb = rig.pose.bones[name]
    pb.matrix = M
    bpy.context.view_layer.update()


def aim_matrix(pitch, yaw, roll):
    """Socket orientation: +Z (beam) forward (-Y) pitched down and yawed toward the centre, +Y (top) up, rolled."""
    beam = Matrix.Rotation(yaw * D2R, 3, "Z") @ Matrix.Rotation(-pitch * D2R, 3, "X") @ Vector((0, -1, 0))
    up = Vector((0, 0, 1))
    up = (up - beam * up.dot(beam)).normalized()
    up = Quaternion(beam, -roll * D2R) @ up
    x = up.cross(beam)
    return Matrix((x, up, beam)).transposed()


WRIST_LOG = []


def wrist_local(side, dev, ext):
    """Hand-local forearm direction (elbow -> wrist) for a wrist bent `dev` toward the little finger and `ext` back;
    the same formula fp_grip.py baked into the rest pose."""
    hb = REST[f"hand.{side}"]
    t = REST[f"index_01.{side}"].translation - REST[f"pinky_01.{side}"].translation     # toward the thumb side
    sgn = 1.0 if (hb.to_3x3() @ Vector((1, 0, 0))).dot(t) > 0 else -1.0
    return Vector((sgn * math.sin(dev * D2R) * math.cos(ext * D2R), math.cos(dev * D2R) * math.cos(ext * D2R),
                   -math.sin(ext * D2R)))


def radial_of(side, H):
    """The hand's thumb side for a world hand matrix H: its bone X axis, signed toward the thumb's MCP."""
    hb = REST[f"hand.{side}"]
    t = REST[f"thumb_02.{side}"].translation - hb.translation
    x = hb.to_3x3() @ Vector((1, 0, 0))
    sgn = 1.0 if x.dot(t) > 0 else -1.0
    return (H.to_3x3() @ Vector((sgn, 0, 0))).normalized()


def place_arm(side, hand_world, dev, ext):
    """The forearm from the wrist: the hand's own axis turned back by the wrist's deviation `dev` (degrees toward the
    thumb side: the hand is bent toward the little finger, as a hand holding a torch level is) and extension `ext`
    (degrees toward the palm: the hand cocked back). The elbow sits a forearm's length behind the wrist; the upper arm
    and clavicle (no mesh) follow it."""
    cl, ua, fa, hd = f"clavicle.{side}", f"upper_arm.{side}", f"forearm.{side}", f"hand.{side}"
    L1 = rig.data.bones[ua].length
    L2 = rig.data.bones[fa].length
    wrist = hand_world.translation.copy()
    H = hand_world.to_3x3()
    hy = (H @ Vector((0, 1, 0))).normalized()
    hz = (H @ Vector((0, 0, 1))).normalized()
    d = (H @ wrist_local(side, dev, ext)).normalized()
    elbow = wrist - d * L2
    shoulder_rest = REST[ua].translation
    up = (shoulder_rest - elbow).normalized()
    shoulder = elbow + up * L1
    C0 = REST[cl].copy()
    C0.translation += shoulder - shoulder_rest
    set_world(cl, C0)
    set_world(ua, frame(shoulder, elbow - shoulder, Vector((0, -1, 0))))
    set_world(fa, frame(elbow, wrist - elbow, hz))
    set_world(hd, hand_world)
    F = rig.pose.bones[fa].matrix.to_3x3()
    rest = REST[fa].to_3x3().inverted() @ REST[hd].to_3x3()
    WRIST_LOG.append((side, math.degrees((rest.inverted() @ F.inverted() @ H).to_quaternion().angle)))
    FORE_LOG.append((side, tuple(round(x, 2) for x in d)))


FORE_LOG = []


def socket_rel():
    return REST["hand.R"].inverted() @ REST["torch_socket.R"]


def reset():
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"
        pb.location, pb.rotation_quaternion, pb.scale = (0, 0, 0), (1, 0, 0, 0), (1, 1, 1)
    bpy.context.view_layer.update()


def left_hand_world(wrist, t, k):
    """The relaxed left hand: fingers forward and a little in, the back of the hand up and out."""
    # ready, not reaching: the hand a little raised, fingers forward and slightly in, the back of the hand up and
    # out, so the player sees its back, the knuckles and the loose curl of the fingers
    fwd = Vector((-0.20, -1.0, 0.25 + 0.02 * math.sin(t))).normalized()
    back = Vector((0.45, 0.05, 0.89)).normalized()
    M = frame(wrist, fwd, back)
    return M


def pose(t, kind):
    """t in 0..1 over the loop."""
    reset()
    two = 2 * math.pi
    P = {"idle": dict(bob=0.003, sway=0.0025, br=1.0, swing=0.0, roll=0.4),
         "walk": dict(bob=0.014, sway=0.009, br=0.6, swing=4.0, roll=1.1),
         "run": dict(bob=0.026, sway=0.015, br=1.3, swing=9.0, roll=1.8),
         "crouch": dict(bob=0.009, sway=0.011, br=0.6, swing=2.5, roll=0.9)}[kind]
    br = math.sin(two * t)
    step = math.sin(two * t * 2)             # two steps per cycle: one bob per step
    side = math.sin(two * t)
    low = -0.025 if kind == "crouch" else 0.0
    off = Vector((P["sway"] * side, 0.0, -P["bob"] * abs(step) + 0.0025 * br * P["br"] + low))
    sw = P["swing"] * math.sin(two * t)
    # the torch: the grip centre rides the bob, the beam stays on what you look at (a small lag, a little roll)
    g = GRIP + off + Vector((0.0, 0.004 * sw / max(P["swing"], 1.0) if P["swing"] else 0.0, 0.0))
    R = aim_matrix(BEAM_PITCH + 0.6 * br * P["br"] + 0.25 * sw + (2.0 if kind == "crouch" else 0.0),
                   BEAM_YAW + 0.3 * P["roll"] * side, ROLL + P["roll"] * side)
    sock = R.to_4x4()
    sock.translation = g
    hand_r = sock @ socket_rel().inverted()
    place_arm("R", hand_r, DEV_R, EXT_R)
    lw = L_WRIST + off + Vector((0.0, -0.01 * sw / max(P["swing"], 1.0) if P["swing"] else 0.0,
                                 -0.012 * abs(math.sin(two * t)) * (P["swing"] > 5)))
    if kind == "crouch":
        lw = lw + Vector((-0.015, 0.03, -0.015))          # crouched: the free hand pulls in toward the body
    place_arm("L", left_hand_world(lw, two * t, kind), DEV_L, EXT_L)    # wrist loosely flexed: the hand droops
    # fingers breathe: the right hand squeezes the barrel a hair, the left drifts
    for f in FINGERS:
        for k in (1, 2, 3):
            amp_r = 0.8 if f != "thumb" else 0.5
            rig.pose.bones[f"{f}_0{k}.R"].rotation_quaternion = Quaternion((1, 0, 0), -amp_r * D2R * (0.5 + 0.5 * br))
            ph = {"index": 0.0, "middle": 0.4, "ring": 0.8, "pinky": 1.2, "thumb": 2.0}[f]
            amp_l = (2.2 if f != "thumb" else 1.2) * (1.6 if kind == "run" else 1.0)
            rig.pose.bones[f"{f}_0{k}.L"].rotation_quaternion = Quaternion(
                (1, 0, 0), -amp_l * D2R * math.sin(two * t + ph))
    bpy.context.view_layer.update()


CLIPS = {"FP_Idle": (96, "idle"), "FP_Walk": (24, "walk"), "FP_Run": (20, "run"), "FP_Crouch": (32, "crouch")}
SLEEVE_END = None


def check_frame():
    """Nearest vertex to the eye, and how far below the view the sleeves' open ends sit (degrees below centre)."""
    dg = bpy.context.evaluated_depsgraph_get()
    ev = mesh.evaluated_get(dg)
    me = ev.to_mesh()
    P = np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get("co", P)
    P = P.reshape(-1, 3)
    ev.to_mesh_clear()
    M = np.array(mesh.matrix_world)
    P = P @ M[:3, :3].T + M[:3, 3]
    near = float(np.linalg.norm(P, axis=1).min())
    # skin inside the torch: vertices in the socket's frame (z = beam, y = top, origin on the axis) against the
    # barrel's real radius profile
    S = np.array(rig.matrix_world @ rig.pose.bones["torch_socket.R"].matrix)
    L = (P - S[:3, 3]) @ S[:3, :3]
    rho = np.hypot(L[:, 0], L[:, 1])
    prof = sorted(TD.PROFILE)
    r = np.interp(-L[:, 2], [q[0] for q in prof], [q[1] for q in prof], left=0, right=0)
    inside = (r > 0) & (rho < r - 0.001)
    PEN.append(int(inside.sum()))
    behind = int((P[:, 1] > 0.0).sum())                              # behind the camera plane
    end = P[SLEEVE_END]
    # how far outside the view the sleeves' open ends are: below the bottom edge (vertical), or past the side edge
    # of the narrowest screen we ship (16:9 at the 55-degree setting: 43 degrees horizontally)
    below = np.degrees(np.arctan2(-end[:, 2], -end[:, 1]))
    side = np.degrees(np.arctan2(np.abs(end[:, 0]), -end[:, 1]))
    out = np.maximum(below - 45.0, side - 43.0)                      # > 0: off screen at every setting
    return near, behind, float(below.min()) if out.min() < 0 else 90.0


def best_roll():
    """The fist's roll about the beam, for the shot good first-person horror games use (Outlast, Alien: Isolation):
    torch pointing ahead, seen from a three-quarter view of its thumb side: the thumb along the top, the fingers
    wrapped round the barrel and visible, the back of the hand toward the right, the wrist nearly straight and the
    forearm running back and down to the lower right corner."""
    best = None
    for r in range(-180, 180, 2):
        R = aim_matrix(BEAM_PITCH, BEAM_YAW, r).to_4x4()
        R.translation = GRIP
        H = (R @ socket_rel().inverted()).to_3x3()
        hy, hz = H @ Vector((0, 1, 0)), H @ Vector((0, 0, 1))
        fore = (H @ wrist_local("R", DEV_R, EXT_R)).normalized()
        bend = math.degrees(hy.angle(fore))
        if "--rolls" in C.args() and r % 20 == 0:
            print(f"[fp_arms]   roll {r}: fore {tuple(round(x, 2) for x in fore)} back {tuple(round(x, 2) for x in hz)}")
        cost = math.degrees(hz.angle(BACK_R)) + 0.7 * math.degrees(fore.angle(FORE_R))
        if best is None or cost < best[0]:
            best = (cost, r, hy, hz, fore, bend)
    _, r, hy, hz, fore, bend = best
    print(f"[fp_arms] fist roll {r} deg: hand axis {tuple(round(x, 2) for x in hy)}, back of hand "
          f"{tuple(round(x, 2) for x in hz)}, forearm {tuple(round(x, 2) for x in fore)} ({bend:.0f} deg at the wrist)")
    return r


def main():
    global SLEEVE_END, ROLL
    if C.arg("--roll") is None:
        ROLL = best_roll()
    s = np.zeros(len(mesh.data.vertices), dtype=np.float32)
    mesh.data.attributes["hl_s"].data.foreach_get("value", s)
    sl = np.zeros(len(mesh.data.vertices), dtype=np.float32)
    mesh.data.attributes["hl_sleeve"].data.foreach_get("value", sl)
    SLEEVE_END = np.where((sl > 0.5) & (s < s[sl > 0.5].min() + 1e-4))[0]
    for a in list(bpy.data.actions):
        bpy.data.actions.remove(a)
    rig.animation_data_create()
    worst = [1.0, 0, 90.0]
    for name, (frames, kind) in CLIPS.items():
        act = bpy.data.actions.new(name)
        act.use_fake_user = True
        rig.animation_data.action = act
        for f in range(frames + 1):
            pose(f / frames, kind)
            for pb in rig.pose.bones:
                pb.keyframe_insert("rotation_quaternion", frame=f + 1)
                pb.keyframe_insert("location", frame=f + 1)
            if f % 4 == 0:
                near, behind, below = check_frame()
                worst = [min(worst[0], near), max(worst[1], behind), min(worst[2], below)]
        act.frame_range = (1, frames + 1)
    wr = max(w for s_, w in WRIST_LOG if s_ == "R")
    wl = max(w for s_, w in WRIST_LOG if s_ == "L")
    print(f"[fp_arms] wrist rotation max: right {wr:.0f} deg, left {wl:.0f} deg; forearms (elbow->wrist) "
          f"R {next(v for s_, v in FORE_LOG if s_ == 'R')} L {next(v for s_, v in FORE_LOG if s_ == 'L')}")
    print(f"[fp_arms] nearest vertex to the eye {worst[0] * 1000:.0f} mm, vertices behind/at the eye {worst[1]}, "
          f"sleeve open ends at least {worst[2]:.0f} deg below the view centre (68 deg FOV edge: 34, 90: 45)")
    print(f"[fp_arms] skin vertices more than 1 mm inside the torch: max {max(PEN)} over {len(PEN)} sampled frames")
    if worst[0] < 0.12 or worst[1] > 0:
        print("[fp_arms] FAIL: the arms come within 0.12 m of the camera")
        if "--force" not in C.args():
            raise SystemExit(1)
    # export
    rig.animation_data.action = bpy.data.actions["FP_Idle"]
    scene.frame_set(1)
    scene["hl_provenance"] = json.dumps({
        "tool": f"Blender {bpy.app.version_string} (blender/scripts/warden/fp_src.py, fp_grip.py, fp_skin.py, fp_arms.py)",
        "plan": "n/a", "prompt": "none (no AI generation)",
        "licence": "own work on a CC0 base (Blender Studio Human Base Meshes v1.4.1, GEO-body_male_realistic)",
        "human_edits": "hero first-person arms: sculpt-resolution hands, per-finger rig, solved torch grip, sleeves, baked atlas"})
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = rig
    FBX.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=str(FBX), use_selection=True, object_types={"ARMATURE", "MESH"}, apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", add_leaf_bones=False, primary_bone_axis="Y",
        secondary_bone_axis="X", use_armature_deform_only=False, bake_anim=True, bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
        mesh_smooth_type="FACE", use_tspace=True, path_mode="STRIP")
    scene.frame_set(1)
    sock = rig.pose.bones["torch_socket.R"].matrix
    tris = sum(len(p.vertices) - 2 for p in mesh.data.polygons)
    info = {"triangles": tris, "texture": "T_FPArms_A / _N / _MS, 2048",
            "clips": {n: {"frames": f, "seconds": round(f / 30, 3), "loop": True} for n, (f, _) in CLIPS.items()},
            "bones": [b.name for b in rig.data.bones],
            "camera": "FBX root = camera (Blender origin looking -Y = Unity origin looking +Z); identity local transform",
            "idle_frame1_blender": {"torch_socket.R_pos": [round(x, 3) for x in sock.to_translation()],
                                    "beam": [round(x, 3) for x in sock.to_3x3() @ Vector((0, 0, 1))]},
            "checks": {"nearest_vertex_m": round(worst[0], 3), "sleeve_end_below_deg": round(worst[2], 1),
                       "wrist_max_deg": {"R": round(wr, 1), "L": round(wl, 1)}}}
    (FBX.parent / "SK_FPArms.json").write_text(json.dumps(info, indent=2) + "\n")
    print(f"[fp_arms] {tris} triangles -> {FBX}")


main()
