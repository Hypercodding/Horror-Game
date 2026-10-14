"""First-person arms for the local player (SK_FPArms): the Warden's forearms and hands in the uniform's cuffs, the right
fist on the hand torch (same torch_socket.R as the teammates), built from the finished Warden (warden_final.blend).

Camera space (Blender): the camera sits at the origin looking down -Y with +Z up (Unity: origin, +Z forward, +Y up).
The rig is the Warden's own arm chain moved so his eye midpoint is the origin; parent the FBX root to the camera with
identity local transform. Clips (30 fps, loops): FP_Idle (breathing sway), FP_Walk (3 m/s bob), FP_Run (4 m/s),
FP_Crouch (crouch-walk). One 1024 atlas (T_FPArms_A / _N) re-baked from the Warden's two atlases.

    blender -b blender/warden/warden_final.blend -P blender/scripts/warden/fp_arms.py -- \
        --out blender/warden/fp_arms.blend --fbx blender/warden/out/SK_FPArms.fbx --tex blender/warden/out/textures
"""
from __future__ import annotations

import json
import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import common as C  # noqa: E402

OUT, FBX, TEX = Path(C.arg("--out")), Path(C.arg("--fbx")), Path(C.arg("--tex"))
scene = bpy.context.scene
rig = next(o for o in scene.objects if o.type == "ARMATURE")
KEEP = {"root"} | {f"{n}.{s}" for s in "LR" for n in ("clavicle", "upper_arm", "forearm", "hand", "fingers", "fingertips",
                                                       "thumb", "thumb_tip")} | {"torch_socket.R"}
ARMS = {f"{n}.{s}" for s in "LR" for n in ("forearm", "hand", "fingers", "fingertips", "thumb", "thumb_tip")}


def sel(*objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]


# ---------------------------------------------------------------- 1. the mesh: forearms, cuffs and hands only
for o in [o for o in scene.objects if o.type == "MESH" and not o.name.endswith("_LOD0")]:
    bpy.data.objects.remove(o)
src = next(o for o in scene.objects if o.type == "MESH")
rig.animation_data.action = None
for pb in rig.pose.bones:
    pb.location, pb.rotation_euler, pb.rotation_quaternion, pb.scale = (0, 0, 0), (0, 0, 0), (1, 0, 0, 0), (1, 1, 1)
src_copy = src.copy()                      # the bake source keeps the Warden's UVs and materials
src_copy.data = src.data.copy()
scene.collection.objects.link(src_copy)
src_copy.name = "fp_bake_src"
me = src.data
gi = {g.index: g.name for g in src.vertex_groups}
keep = set()
for v in me.vertices:
    w = sum(g.weight for g in v.groups if gi[g.group] in ARMS)
    if w > 0.5:
        keep.add(v.index)
bm = bmesh.new()
bm.from_mesh(me)
bm.verts.ensure_lookup_table()
bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.index not in keep], context="VERTS")
bm.to_mesh(me)
bm.free()
src.name = me.name = "SK_FPArms_LOD0"
# the eye point (between the eyes) becomes the origin
eye = Vector((0.0, C.EYES[0][1], C.EYES[0][2]))
eye = Vector((0.0, eye.y * C.SCALE, eye.z * C.SCALE + C.SOLE))
for o in (src, src_copy):
    mw = o.matrix_world.copy()
    o.parent = None
    o.matrix_world = mw
for o in (rig, src, src_copy):
    o.location -= eye
sel(rig, src, src_copy)
bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
src.parent = rig
src_copy.parent = rig

# ---------------------------------------------------------------- 2. the arm-only rig
sel(rig)
bpy.ops.object.mode_set(mode="EDIT")
eb = rig.data.edit_bones
for b in list(eb):
    if b.name not in KEEP:
        eb.remove(b)
for s in "LR":
    eb[f"clavicle.{s}"].parent = eb["root"]
eb["root"].head, eb["root"].tail = Vector((0, 0, 0)), Vector((0, -0.1, 0))      # the root = the camera
bpy.ops.object.mode_set(mode="OBJECT")
for g in list(src.vertex_groups):
    if g.name not in KEEP:
        src.vertex_groups.remove(g)
rig.name = rig.data.name = "SK_FPArms"
for pb in rig.pose.bones:
    pb.rotation_mode = "QUATERNION" if pb.name.startswith(("fingers", "fingertips", "thumb")) else "XYZ"

# reuse the teammates' posing code (grip, aim) on this rig
rig.name = "RIG-Warden"
import animate as A  # noqa: E402
rig.name = "SK_FPArms"
A.rig = rig
A.REST = {b.name: b.matrix_local.copy() for b in rig.data.bones}
R = A.REST["torch_socket.R"]
h = A.REST["hand.R"]
d = (h.to_3x3() @ Vector((0, 1, 0))).normalized()
th = A.REST["thumb.R"] @ Vector((0, rig.data.bones["thumb.R"].length, 0)) - h.to_translation()
radial = (th - d * th.dot(d)).normalized()
palm = d.cross(radial)
if palm.x < 0:
    palm = -palm
A.SOCKET.update(beam=R.to_3x3() @ Vector((0, 0, 1)), up=R.to_3x3() @ Vector((0, 1, 0)), palm=palm, radial=radial, d=d,
                centre=R.to_translation())
A.calibrate_curl()
rot = A.rot


def ik_solve(side, target, pole):
    """Blender's IK puts the wrist (hand head) on `target` with the elbow toward `pole`; returns the arm's local
    rotations (upper arm, forearm) as matrices to reuse as the clip's base pose."""
    A.reset()
    tg = bpy.data.objects.new(f"ik_t{side}", None)
    pl = bpy.data.objects.new(f"ik_p{side}", None)
    for o, loc in ((tg, target), (pl, pole)):
        scene.collection.objects.link(o)
        o.location = loc
    c = rig.pose.bones[f"forearm.{side}"].constraints.new("IK")
    c.target, c.pole_target, c.chain_count = tg, pl, 2
    best = None
    for ang in range(-180, 180, 15):
        c.pole_angle = math.radians(ang)
        bpy.context.view_layer.update()
        e = rig.pose.bones[f"forearm.{side}"].head
        score = (e - pole).length
        if best is None or score < best[0]:
            best = (score, ang)
    c.pole_angle = math.radians(best[1])
    bpy.context.view_layer.update()
    mats = {n: rig.pose.bones[n].matrix.copy() for n in (f"upper_arm.{side}", f"forearm.{side}")}
    miss = (rig.pose.bones[f"hand.{side}"].head - target).length
    rig.pose.bones[f"forearm.{side}"].constraints.remove(c)
    bpy.data.objects.remove(tg)
    bpy.data.objects.remove(pl)
    A.reset()
    out = {}
    for n in (f"upper_arm.{side}", f"forearm.{side}"):
        rig.pose.bones[n].matrix = mats[n]
        bpy.context.view_layer.update()
        out[n] = tuple(rig.pose.bones[n].rotation_euler)
    print(f"[warden/fp] {side} wrist on target within {miss * 1000:.0f} mm")
    return out


# where the hands sit in the camera's view (60 deg vertical FOV): the torch fist low right (wrist about 22 deg below
# and 20 deg right of the centre), the left hand low left, mostly below the frame; elbows down and out
W_R = Vector((-0.20, -0.38, -0.215))
W_L = Vector((0.21, -0.33, -0.33))
ROLL = float(C.arg("--roll", -40.0))
FR = ik_solve("R", W_R, Vector((-0.45, -0.05, -0.75)))
FL = ik_solve("L", W_L, Vector((0.45, -0.05, -0.75)))


def arm_base(base, side, d_fwd=0.0, d_el=0.0):
    ua, fa = f"upper_arm.{side}", f"forearm.{side}"
    e = base[ua]
    rig.pose.bones[ua].rotation_euler = (e[0] + math.radians(d_fwd), e[1], e[2])
    e = base[fa]
    rig.pose.bones[fa].rotation_euler = (e[0] + math.radians(d_el), e[1], e[2])


def pose(t, kind):
    """t in 0..1 over the loop. Arms in camera space: the torch fist low right, the left hand low left."""
    A.reset()
    two = 2 * math.pi
    P = {"idle": dict(bob=0.004, sway=0.003, br=1.0, cyc=1, swing=0.0, roll=0.4),
         "walk": dict(bob=0.016, sway=0.010, br=0.6, cyc=1, swing=5.0, roll=1.2),
         "run": dict(bob=0.030, sway=0.016, br=1.4, cyc=1, swing=12.0, roll=2.0),
         "crouch": dict(bob=0.010, sway=0.012, br=0.6, cyc=1, swing=3.0, roll=1.0)}[kind]
    br = math.sin(two * t)
    step = math.sin(two * t * 2)             # two steps per cycle: one bob per step
    side = math.sin(two * t)                 # one sway per cycle
    root = rig.pose.bones["root"]
    low = -0.03 if kind == "crouch" else 0.0
    # root is the camera; the arms move against it (the game also bobs the camera itself)
    off = Vector((P["sway"] * side, 0.0, -P["bob"] * abs(step) + 0.003 * br * P["br"] + low))
    Rr = Matrix.Rotation(math.radians(0.6 * br * P["br"] + 0.5 * P["bob"] * 60 * abs(step)), 4, "X") @ \
        Matrix.Rotation(math.radians(P["roll"] * side), 4, "Y")
    root.matrix = Matrix.Translation(off) @ Rr @ A.REST["root"]
    bpy.context.view_layer.update()
    sw = P["swing"] * math.sin(two * t)
    arm_base(FR, "R", 0.4 * sw, 0.6 * sw)
    arm_base(FL, "L", -sw, -0.5 * sw)
    rot("clavicle.R", 0, 0, 0.8 * br * P["br"])
    rot("clavicle.L", 0, 0, -0.8 * br * P["br"])
    A.grip()
    A.relaxed_left(18.0 if kind == "run" else 6.0)
    A.aim_torch(9.0 + (2.0 if kind == "crouch" else 0.0) - 0.15 * sw, 3.0, strength=1.0, roll=ROLL)


CLIPS = {"FP_Idle": (96, "idle"), "FP_Walk": (24, "walk"), "FP_Run": (20, "run"), "FP_Crouch": (32, "crouch")}
for a in list(bpy.data.actions):
    bpy.data.actions.remove(a)
rig.animation_data_create()
for name, (frames, kind) in CLIPS.items():
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    rig.animation_data.action = act
    for f in range(frames + 1):
        pose(f / frames, kind)
        for pb in rig.pose.bones:
            pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == "QUATERNION" else "rotation_euler", frame=f + 1)
            pb.keyframe_insert("location", frame=f + 1)
    act.frame_range = (1, frames + 1)
print(f"[warden/fp] wrist correction max {max(A.WRIST):.1f} deg")

# ---------------------------------------------------------------- 3. one atlas: new UVs, bake from the Warden's atlases
rig.animation_data.action = None
for pb in rig.pose.bones:
    pb.location, pb.rotation_euler, pb.rotation_quaternion = (0, 0, 0), (0, 0, 0), (1, 0, 0, 0)
sel(src)
while len(src.data.uv_layers) > 1:
    src.data.uv_layers.remove(src.data.uv_layers[-1])
src.data.uv_layers.new(name="FP")
src.data.uv_layers.active = src.data.uv_layers["FP"]
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=0.004)
bpy.ops.uv.pack_islands(rotate=True, margin=0.004)
bpy.ops.object.mode_set(mode="OBJECT")
old = src.data.uv_layers[0]
src.data.uv_layers.remove(old)
src.data.uv_layers["FP"].active_render = True
for m in list(src.data.materials):
    pass
src.data.materials.clear()
mat = bpy.data.materials.new("M_FPArms")
mat.use_nodes = True
src.data.materials.append(mat)
for p in src.data.polygons:
    p.material_index = 0
scene.render.engine = "CYCLES"
scene.cycles.device = "GPU"
try:
    pr = bpy.context.preferences.addons["cycles"].preferences
    pr.compute_device_type = "METAL"
    pr.get_devices()
    for dv in pr.devices:
        dv.use = True
except Exception:
    scene.cycles.device = "CPU"
scene.cycles.samples = 4
for m in src_copy.modifiers:
    m.show_render = m.show_viewport = False
for m in src.modifiers:
    m.show_render = m.show_viewport = False
imgs = {}
for kind, suffix in (("DIFFUSE", "A"), ("NORMAL", "N")):
    img = bpy.data.images.new(f"T_FPArms_{suffix}", 2048, 2048, alpha=False)
    img.colorspace_settings.name = "Non-Color" if kind == "NORMAL" else "sRGB"
    nt = mat.node_tree
    n = nt.nodes.new("ShaderNodeTexImage")
    n.image = img
    nt.nodes.active = n
    sel(src, src_copy)
    bpy.context.view_layer.objects.active = src
    kw = dict(type=kind, use_selected_to_active=True, cage_extrusion=0.004, max_ray_distance=0.01, margin=16)
    if kind == "DIFFUSE":
        kw["pass_filter"] = {"COLOR"}
    else:
        kw.update(normal_space="TANGENT")
    bpy.ops.object.bake(**kw)
    img.scale(1024, 1024)
    img.filepath_raw = str(TEX / f"T_FPArms_{suffix}.png")
    img.file_format = "PNG"
    img.save()
    nt.nodes.remove(n)
    imgs[suffix] = img
    print(f"[warden/fp] baked T_FPArms_{suffix}")
nt = mat.node_tree
b = nt.nodes["Principled BSDF"]
ta = nt.nodes.new("ShaderNodeTexImage")
ta.image = imgs["A"]
nt.links.new(ta.outputs["Color"], b.inputs["Base Color"])
tn = nt.nodes.new("ShaderNodeTexImage")
tn.image = imgs["N"]
nm = nt.nodes.new("ShaderNodeNormalMap")
nt.links.new(tn.outputs["Color"], nm.inputs["Color"])
nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
b.inputs["Roughness"].default_value = 0.7
for m in src.modifiers:
    m.show_render = m.show_viewport = True
bpy.data.objects.remove(src_copy)
for img in imgs.values():
    img.filepath = img.filepath_raw
    img.source = "FILE"

# ---------------------------------------------------------------- 4. export
tris = sum(len(p.vertices) - 2 for p in src.data.polygons)
rig.animation_data.action = bpy.data.actions["FP_Idle"]
scene.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
sel(rig, src)
bpy.ops.export_scene.fbx(
    filepath=str(FBX), use_selection=True, object_types={"ARMATURE", "MESH"}, apply_unit_scale=True,
    apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", add_leaf_bones=False, primary_bone_axis="Y",
    secondary_bone_axis="X", use_armature_deform_only=False, bake_anim=True, bake_anim_use_all_actions=True,
    bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
    mesh_smooth_type="FACE", use_tspace=True, path_mode="STRIP")
scene.frame_set(1)
sock = rig.pose.bones["torch_socket.R"].matrix
hand = rig.pose.bones["hand.R"].head
info = {"triangles": tris, "clips": {n: {"frames": f, "seconds": round(f / 30, 3), "loop": True} for n, (f, _) in CLIPS.items()},
        "bones": [b.name for b in rig.data.bones],
        "camera": "FBX root = camera (Blender origin looking -Y = Unity origin looking +Z); identity local transform",
        "idle_frame1_blender": {"hand.R_head": [round(x, 3) for x in hand],
                                "torch_socket.R_pos": [round(x, 3) for x in sock.to_translation()],
                                "beam": [round(x, 3) for x in sock.to_3x3() @ Vector((0, 0, 1))]}}
(FBX.parent / "SK_FPArms.json").write_text(json.dumps(info, indent=2) + "\n")
print(f"[warden/fp] {tris} triangles -> {FBX}")
