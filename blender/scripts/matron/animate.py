"""The Matron for the game, step 4: animations, LODs and the FBX for Unity.

Clips (30 fps, in place; Unity moves her from the sim's positions):
  Matron_Idle     4.0 s loop  breathing, slow sway, fingers flexing, a sudden head twitch
  Matron_Walk     1.6 s loop  patrol 1.4 m/s: slow, stiff, the left leg drags
  Matron_Chase    0.8 s loop  chase 2.7-3.5 m/s: hunched forward, arms reaching
  Matron_Windup   0.8 s       straightens to full height, head jerks up, arms draw back (>= 0.6 s, CLAUDE.md rule 4)
  Matron_Strike   0.4 s       the lunge
  Matron_Recover  1.0 s       back to the rest pose
The rest pose is her approved hunched, peering pose; clips are offsets from it.
Bone axes (checked with anim_check.py, side view): +X rotation bends any bone forward (spine forward, arms raise
forward); +Z location on the hips moves her forward, +Y lifts her.

    blender -b blender/matron/matron_game.blend -P blender/scripts/matron/animate.py -- --out blender/matron/matron_game.blend --fbx unity/Assets/Art/Monsters/SK_Matron.fbx
"""
import math
import sys
from pathlib import Path

import bpy

argv = sys.argv[sys.argv.index("--") + 1:]
OUT = Path(argv[argv.index("--out") + 1])
FBX = Path(argv[argv.index("--fbx") + 1])
scene = bpy.context.scene
scene.render.fps = 30
rig = bpy.data.objects["RIG-Matron"]
rig.animation_data_create()
for pb in rig.pose.bones:
    pb.rotation_mode = "XYZ"

BONES = [b.name for b in rig.pose.bones]


def clip(name, frames, keys, loop=True):
    """keys: {bone: [(frame, (rx, ry, rz) degrees, (lx, ly, lz) metres or None), ...]}"""
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    rig.animation_data.action = act
    for pb in rig.pose.bones:
        pb.rotation_euler = (0, 0, 0)
        pb.location = (0, 0, 0)
    for bone in BONES:
        pb = rig.pose.bones[bone]
        ks = keys.get(bone, [(0, (0, 0, 0), None)])
        if loop and ks[-1][0] != frames:
            ks = ks + [(frames, ks[0][1], ks[0][2])]
        for f, rot, loc in ks:
            pb.rotation_euler = tuple(math.radians(a) for a in rot)
            pb.keyframe_insert("rotation_euler", frame=f + 1)
            pb.location = loc or (0, 0, 0)
            pb.keyframe_insert("location", frame=f + 1)
    act.frame_range = (1, frames + 1)
    return act


def wave(n, frames, amp, phase=0.0, cycles=1, axis=0, extra=None):
    """Keys for a sine on one rotation axis, n samples over the clip."""
    out = []
    for i in range(n + 1):
        f = round(frames * i / n)
        a = amp * math.sin(2 * math.pi * (cycles * i / n + phase))
        r = [0.0, 0.0, 0.0]
        r[axis] = a
        if extra:
            for ax, v in extra(i / n).items():
                r[ax] += v
        out.append((f, tuple(r), None))
    return out


# ---------------------------------------------------------------- Idle (120 frames)
idle = {
    "chest": wave(8, 120, 1.6, cycles=2),                       # breathing, slow
    "spine": wave(4, 120, 1.0, cycles=1, axis=2),               # a slow sway
    "neck_lower": wave(4, 120, 1.2, phase=0.25, axis=2),
    "hand.L": wave(6, 120, 6.0, cycles=1.5),                    # fingers flexing
    "hand.R": wave(6, 120, 5.0, phase=0.4, cycles=1.5),
    # the twitch: still, then the head snaps over 2 frames, holds, creeps back
    "head": [(0, (0, 0, 0), None), (66, (0, 0, 0), None), (68, (-6, 4, 14), None), (78, (-6, 4, 14), None),
             (104, (0, 0, 0), None), (120, (0, 0, 0), None)],
}
clip("Matron_Idle", 120, idle)

# ---------------------------------------------------------------- Walk (48 frames, 2 steps)
def walk_keys(frames, swing, bob, drag=0.6, lean=0.0, arm_reach=0.0, arm_swing=4.0):
    k = {}
    n = 8
    k["thigh.L"] = [(round(frames * i / n), (swing * drag * math.sin(2 * math.pi * i / n), 0, 0), None) for i in range(n + 1)]
    k["thigh.R"] = [(round(frames * i / n), (-swing * math.sin(2 * math.pi * i / n), 0, 0), None) for i in range(n + 1)]
    k["shin.L"] = [(round(frames * i / n), (max(0.0, -swing * 1.1 * drag * math.sin(2 * math.pi * i / n - 0.6)), 0, 0), None) for i in range(n + 1)]
    k["shin.R"] = [(round(frames * i / n), (max(0.0, swing * 1.1 * math.sin(2 * math.pi * i / n - 0.6)), 0, 0), None) for i in range(n + 1)]
    # the hips only bob and sway; leaning happens above them so the legs stay under her
    k["hips"] = [(round(frames * i / n), (0, 0, 3.0 * math.sin(2 * math.pi * i / n)),
                  (0, bob * abs(math.cos(2 * math.pi * i / n)), 0)) for i in range(n + 1)]
    k["spine"] = [(round(frames * i / n), (lean * 0.5, 0, -2.0 * math.sin(2 * math.pi * i / n)), None) for i in range(n + 1)]
    k["chest"] = [(round(frames * i / n), (lean * 0.5, 0, -2.5 * math.sin(2 * math.pi * i / n)), None) for i in range(n + 1)]
    k["upper_arm.L"] = [(round(frames * i / n), (arm_reach - arm_swing * math.sin(2 * math.pi * i / n), 0, 0), None) for i in range(n + 1)]
    k["upper_arm.R"] = [(round(frames * i / n), (arm_reach * 1.2 + arm_swing * 0.6 * math.sin(2 * math.pi * i / n + 0.8), 0, 0), None) for i in range(n + 1)]
    k["neck_upper"] = [(round(frames * i / n), (1.5 * math.sin(4 * math.pi * i / n), 0, 0), None) for i in range(n + 1)]
    return k


clip("Matron_Walk", 48, walk_keys(48, swing=16, bob=0.015))
chase = walk_keys(24, swing=24, bob=0.03, drag=0.85, lean=16, arm_reach=38, arm_swing=10)
chase["neck_lower"] = [(0, (-10, 0, 0), None)]          # head comes up to keep looking at you while she leans in
chase["head"] = [(0, (-12, 0, 0), None), (12, (-10, 3, -4), None)]
clip("Matron_Chase", 24, chase)

# ---------------------------------------------------------------- Windup, Strike, Recover
up = {   # she straightens to her full height, the head jerks up, the arms draw back: the tell
    "hips": [(0, (0, 0, 0), None), (10, (0, 0, 0), (0, 0.06, 0)), (24, (0, 0, 0), (0, 0.09, 0))],
    "spine": [(0, (0, 0, 0), None), (10, (-12, 0, 0), None), (24, (-16, 0, 0), None)],
    "chest": [(0, (0, 0, 0), None), (10, (-10, 0, 0), None), (24, (-12, 0, 0), None)],
    "neck_lower": [(0, (0, 0, 0), None), (6, (-14, 0, 0), None), (24, (-18, 0, 0), None)],
    "head": [(0, (0, 0, 0), None), (3, (-24, -6, -10), None), (24, (-26, -6, -12), None)],
    "upper_arm.L": [(0, (0, 0, 0), None), (24, (-30, 0, -28), None)],
    "upper_arm.R": [(0, (0, 0, 0), None), (24, (-32, 0, 26), None)],
    "forearm.L": [(0, (0, 0, 0), None), (24, (30, 0, 0), None)],
    "forearm.R": [(0, (0, 0, 0), None), (24, (34, 0, 0), None)],
    "hand.L": [(0, (0, 0, 0), None), (24, (-25, 0, 0), None)],
    "hand.R": [(0, (0, 0, 0), None), (24, (-25, 0, 0), None)],
}
clip("Matron_Windup", 24, up, loop=False)
strike = {   # the lunge: everything forward, hands first
    "hips": [(0, (0, 0, 0), (0, 0.09, 0)), (6, (0, 0, 0), (0, 0.0, 0.32)), (12, (0, 0, 0), (0, -0.02, 0.38))],
    "spine": [(0, (-16, 0, 0), None), (6, (22, 0, 0), None), (12, (26, 0, 0), None)],
    "chest": [(0, (-12, 0, 0), None), (6, (18, 0, 0), None), (12, (20, 0, 0), None)],
    "neck_lower": [(0, (-18, 0, 0), None), (6, (-8, 0, 0), None)],
    "head": [(0, (-26, -6, -12), None), (5, (-18, 0, 0), None), (12, (-20, 4, 6), None)],
    "upper_arm.L": [(0, (-30, 0, -28), None), (5, (78, 0, -8), None), (12, (82, 0, -6), None)],
    "upper_arm.R": [(0, (-32, 0, 26), None), (5, (80, 0, 8), None), (12, (84, 0, 6), None)],
    "forearm.L": [(0, (30, 0, 0), None), (6, (6, 0, 0), None)],
    "forearm.R": [(0, (34, 0, 0), None), (6, (4, 0, 0), None)],
    "hand.L": [(0, (-25, 0, 0), None), (6, (-12, 0, 0), None)],
    "hand.R": [(0, (-25, 0, 0), None), (6, (-14, 0, 0), None)],
}
clip("Matron_Strike", 12, strike, loop=False)
recover = {b: [(0, k[-1][1], k[-1][2]), (30, (0, 0, 0), None)] for b, k in strike.items()}
clip("Matron_Recover", 30, recover, loop=False)
rig.animation_data.action = bpy.data.actions["Matron_Idle"]

# ---------------------------------------------------------------- skirt weights
# Copied body weights tie the skirt to the thighs and it tears when she walks. A long skirt hangs from the hips:
# fully hips at the waist, a little of each leg (by side) towards the hem.
gown = bpy.data.objects["GEO-Matron_gown"]
gz = [v.co.z for v in gown.data.vertices]
waist = 0.98 * max(z for z in gz if z < 1.25)        # top of the skirt part
floor = min(gz)
groups = {g.name: g for g in gown.vertex_groups}
names = {g.index: g.name for g in gown.vertex_groups}
for v in gown.data.vertices:
    if v.co.z > waist + 0.02:
        continue
    h = (v.co.z - floor) / max(waist - floor, 1e-3)    # 0 at the hem, 1 at the waist
    lx = max(-1.0, min(1.0, v.co.x / 0.15))
    legs = 0.45 * (1.0 - h)
    hang = {"hips": 1.0 - legs, "thigh.L": legs * (0.5 + 0.5 * lx), "thigh.R": legs * (0.5 - 0.5 * lx)}
    # the top band keeps the copied weights so the skirt and the bodice bend together at the waist (no gap)
    keep = max(0.0, min(1.0, (h - 0.82) / 0.18))
    copied = {names[g.group]: g.weight for g in v.groups}
    total = {n: hang.get(n, 0.0) * (1 - keep) + copied.get(n, 0.0) * keep for n in set(hang) | set(copied)}
    for g in v.groups[:]:
        gown.vertex_groups[g.group].remove([v.index])
    for n, w in total.items():
        if w > 0.005:
            groups[n].add([v.index], w, "REPLACE")

# ---------------------------------------------------------------- names, materials, LODs
PARTS = {"GEO-Matron_body": ("Body", "M_MatronSkin"), "GEO-Matron_gown": ("Gown", "M_MatronGown"),
         "GEO-Matron_veil": ("Veil", "M_MatronVeil"), "GEO-Matron_hair": ("Hair", "M_MatronHair")}
lod0 = []
for src, (part, mat) in PARTS.items():
    o = bpy.data.objects[src]
    o.name = f"SK_Matron_{part}_LOD0"
    o.data.name = o.name
    o.data.materials.clear()
    o.data.materials.append(bpy.data.materials.get(mat) or bpy.data.materials.new(mat))
    lod0.append(o)
for lod, ratio in ((1, 0.5), (2, 0.25)):
    for o in lod0:
        if "Hair" in o.name and f"GEO-Matron_hair_LOD{lod}" in bpy.data.objects:
            c = bpy.data.objects[f"GEO-Matron_hair_LOD{lod}"]      # hair_cards.py made fewer cards for this LOD
            c.name = c.data.name = o.name.replace("_LOD0", f"_LOD{lod}")
            c.data.materials.clear()
            c.data.materials.append(o.data.materials[0])
            continue
        c = o.copy()
        c.data = o.data.copy()
        c.name = c.data.name = o.name.replace("_LOD0", f"_LOD{lod}")
        scene.collection.objects.link(c)
        if "Hair" in c.name:
            continue        # cards are already cheap; dropping them would bald her at a distance
        d = c.modifiers.new("dec", "DECIMATE")
        d.ratio = ratio
        with bpy.context.temp_override(object=c, active_object=c):
            bpy.ops.object.modifier_move_to_index(modifier="dec", index=0)
            bpy.ops.object.modifier_apply(modifier="dec")
for o in scene.objects:
    if o.type == "MESH":
        t = sum(len(p.vertices) - 2 for p in o.data.polygons)
        print(f"[matron/animate] {o.name}: {t} triangles")
rig.name = "SK_Matron"

bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
FBX.parent.mkdir(parents=True, exist_ok=True)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(
    filepath=str(FBX), use_selection=True, object_types={"ARMATURE", "MESH"},
    apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
    add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X", use_armature_deform_only=True,
    bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
    bake_anim_simplify_factor=0.0, mesh_smooth_type="FACE", use_tspace=True, path_mode="STRIP")
print(f"[matron/animate] {len([a for a in bpy.data.actions if a.name.startswith('Matron_')])} clips -> {FBX}")
