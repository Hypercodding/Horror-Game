"""Render the first-person arms as the player sees them: camera at the origin looking down -Y (Unity +Z), a dark
corridor lit by a dim, cool ambient and the torch (its beam leaves the lens; a little warm bounce comes back off the
lit walls).

Contact sheet (3 frames of every clip; the old default, 60 degree vertical FOV at 16:9):
    blender -b blender/warden/fp_arms.blend -P blender/scripts/warden/fp_view.py -- --out reports/warden/fp_view.png

As the game shows it (68 degree vertical FOV, a 20:9 phone at 1920x864), one frame per clip, the real kit torch on
torch_socket.R exactly as FirstPersonArms.cs parents it, plus a close-up of the grip:
    blender -b blender/warden/fp_arms.blend -P blender/scripts/warden/fp_view.py -- --each reports/screens/fp_hand/after \
        --fov 68 --w 1920 --h 864 --torch blender/kit/SM_HandTorch.blend --closeup
"""
import math
import sys
import tempfile
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import common as C  # noqa: E402
import torchprop  # noqa: E402

s = bpy.context.scene
rig = next(o for o in s.objects if o.type == "ARMATURE")
SOCKET = "torch_socket.R"


def kit_torch(path):
    """SM_HandTorch's LOD0 from its kit .blend, on the socket as Unity does it: the model's own axes are kit axes
    (beam -Y, top +Z, origin at its bottom); in the socket's frame the beam is +Z and the top +Y, and the game puts the
    model origin at (0, -0.034, 0) socket-local (Unity) = the same point in the bone's frame."""
    with bpy.data.libraries.load(str(path), link=False) as (src, dst):
        dst.objects = [n for n in src.objects if n.endswith("_LOD0") or n == "SM_HandTorch"]
    o = next(x for x in dst.objects if x is not None and x.type == "MESH")
    s.collection.objects.link(o)
    tex = C.ROOT / "unity/Assets/Art/Environment/Textures"
    for img in bpy.data.images:                        # the kit's relative image paths do not survive the append
        f = tex / Path(img.filepath).name
        if img.filepath and f.exists():
            img.filepath = str(f)
            img.reload()
    for slot in o.material_slots:                      # the game's MS/N maps too, so the metal reads as metal
        nt = slot.material.node_tree
        bsdf = nt.nodes["Principled BSDF"]
        a = next((n for n in nt.nodes if n.type == "TEX_IMAGE"), None)
        base = Path(a.image.filepath).name[:-6] if a and a.image else None
        if not base:
            continue
        for suffix, hook in (("_MS.png", "ms"), ("_N.png", "n")):
            f = tex / (base + suffix)
            if not f.exists():
                continue
            t = nt.nodes.new("ShaderNodeTexImage")
            t.image = bpy.data.images.load(str(f), check_existing=True)
            t.image.colorspace_settings.name = "Non-Color"
            t.image.alpha_mode = "CHANNEL_PACKED"
            if hook == "ms":
                sep = nt.nodes.new("ShaderNodeSeparateColor")
                nt.links.new(t.outputs["Color"], sep.inputs[0])
                nt.links.new(sep.outputs[0], bsdf.inputs["Metallic"])
                inv = nt.nodes.new("ShaderNodeMath")
                inv.operation = "SUBTRACT"
                inv.inputs[0].default_value = 1.0
                nt.links.new(t.outputs["Alpha"], inv.inputs[1])
                nt.links.new(inv.outputs[0], bsdf.inputs["Roughness"])
            else:
                nm = nt.nodes.new("ShaderNodeNormalMap")
                nt.links.new(t.outputs["Color"], nm.inputs["Color"])
                nt.links.new(nm.outputs[0], bsdf.inputs["Normal"])
        e = next((n for n in nt.nodes if n.type == "TEX_IMAGE" and n.image and n.image.name.endswith("_E.png")), None)
        if e:
            nt.links.new(e.outputs["Color"], bsdf.inputs["Emission Color"])
            bsdf.inputs["Emission Strength"].default_value = 1.0
    o.parent = None
    c = o.constraints.new("CHILD_OF")
    c.target, c.subtarget = rig, SOCKET
    c.inverse_matrix = Matrix.Identity(4)
    o.matrix_basis = Matrix.Translation((0, -0.034, 0)) @ Matrix.Rotation(math.radians(-90), 4, "X")
    return o


def torch_light():
    ld = bpy.data.lights.new("beam", "SPOT")
    ld.energy = float(C.arg("--beam", 60))
    ld.spot_size = math.radians(48)
    ld.spot_blend = 0.6
    ld.shadow_soft_size = 0.015
    ld.color = (1.0, 0.86, 0.66)                         # an incandescent bulb behind old glass
    lens = bpy.data.objects.new("beam", ld)
    s.collection.objects.link(lens)
    cl = lens.constraints.new("CHILD_OF")
    cl.target, cl.subtarget = rig, SOCKET
    cl.inverse_matrix = Matrix.Identity(4)
    lens.matrix_basis = Matrix.Translation((0, 0, 0.135)) @ Matrix.Rotation(math.pi, 4, "X")   # shine along +Z
    return lens


torch_path = C.arg("--torch")
if torch_path:
    kit_torch(torch_path)
    torch_light()
else:
    torchprop.build(rig, light=True)
s.render.engine = "CYCLES"
s.cycles.device = "GPU"
try:
    p = bpy.context.preferences.addons["cycles"].preferences
    p.compute_device_type = "METAL"
    p.get_devices()
    for d in p.devices:
        d.use = True
except Exception:
    s.cycles.device = "CPU"
s.cycles.samples = int(C.arg("--samples", 48))
s.cycles.use_denoising = True
s.view_settings.view_transform = "AgX"
s.view_settings.look = "AgX - Medium High Contrast" if C.arg("--each") else "None"
s.view_settings.exposure = float(C.arg("--exposure", 0.0))
w = bpy.data.worlds.new("w")
w.use_nodes = True
bg = w.node_tree.nodes["Background"]
bg.inputs[0].default_value = (0.010, 0.014, 0.020, 1)     # dim and cool: night through dirty windows
bg.inputs[1].default_value = float(C.arg("--ambient", 1.0))
s.world = w
# a corridor: floor 1.65 m below the eye, walls 1.1 m either side, far wall 7 m away
mat = bpy.data.materials.new("plaster")
mat.use_nodes = True
mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.30, 0.31, 0.28, 1)
for loc, rot, size in (((0, -4, -1.65), (0, 0, 0), 8), ((1.1, -4, 0), (0, math.pi / 2, 0), 8),
                       ((-1.1, -4, 0), (0, math.pi / 2, 0), 8), ((0, -7.5, 0), (math.pi / 2, 0, 0), 8),
                       ((0, -4, 1.0), (0, 0, 0), 8)):
    bpy.ops.mesh.primitive_plane_add(size=size, location=loc, rotation=rot)
    bpy.context.active_object.data.materials.append(mat)
if C.arg("--each"):
    # bounce off the lit corridor ahead: a weak warm area light in front of and below the hands
    b = bpy.data.objects.new("bounce", bpy.data.lights.new("bounce", "AREA"))
    b.data.energy, b.data.size, b.data.color = 6.0, 1.2, (1.0, 0.88, 0.74)
    b.location = (-0.1, -1.4, -0.6)
    b.rotation_euler = (Vector((-0.1, -0.35, -0.25)) - b.location).to_track_quat("-Z", "Y").to_euler()
    s.collection.objects.link(b)
    # and a cool rim from a window behind on the left (the scene's moonlight)
    r = bpy.data.objects.new("rim", bpy.data.lights.new("rim", "AREA"))
    r.data.energy, r.data.size, r.data.color = 4.0, 1.0, (0.62, 0.74, 1.0)
    r.location = (1.2, 1.0, 0.6)
    r.rotation_euler = (Vector((-0.1, -0.35, -0.25)) - r.location).to_track_quat("-Z", "Y").to_euler()
    s.collection.objects.link(r)
else:
    fill = bpy.data.objects.new("fill", bpy.data.lights.new("fill", "POINT"))
    fill.data.energy = 12
    fill.location = (-0.5, -0.1, 0.25)
    s.collection.objects.link(fill)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
s.collection.objects.link(cam)
s.camera = cam
cam.data.sensor_fit = "VERTICAL"
cam.data.angle_y = math.radians(float(C.arg("--fov", 60)))
cam.data.clip_start = 0.02
cam.location = (0, 0, 0)
cam.rotation_euler = (math.radians(90), 0, math.pi)    # a camera looks down its -Z: turned to look down -Y
if C.arg("--debug"):
    pos = Vector(eval(C.arg("--debug")))
    cam.location = pos
    cam.rotation_euler = (Vector((-0.2, -0.45, -0.22)) - pos).to_track_quat("-Z", "Y").to_euler()
W, H = int(C.arg("--w", 640)), int(C.arg("--h", 360))
s.render.resolution_x, s.render.resolution_y = W, H
CLIPS = C.arg("--clips", "FP_Idle,FP_Walk,FP_Run,FP_Crouch").split(",")


def render(path):
    s.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
    print("[warden/fp_view]", path)


each = C.arg("--each")
if each:
    each = Path(each)
    each.parent.mkdir(parents=True, exist_ok=True)
    for clip in CLIPS:
        act = bpy.data.actions[clip]
        rig.animation_data.action = act
        f0, f1 = act.frame_range
        s.frame_set(int(round(f0 + (f1 - f0) / 3)))
        render(f"{each}_{clip}.png")
    if "--closeup" in C.args():
        # the grip from a little below and to the right of the eye, a 35 degree lens: knuckles, fingertips on the
        # barrel, the thumb, the wrist and the cuff
        rig.animation_data.action = bpy.data.actions["FP_Idle"]
        s.frame_set(1)
        bpy.context.view_layer.update()
        sock = rig.matrix_world @ rig.pose.bones[SOCKET].matrix
        c = sock.to_translation()
        for name, offs in (("closeup", Vector((0.10, 0.20, 0.11))), ("closeup_side", Vector((-0.26, 0.02, 0.05))),
                           ("closeup_under", Vector((0.05, -0.12, -0.22)))):
            cam.location = c + offs
            cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
            cam.data.angle_y = math.radians(35)
            render(f"{each}_{name}.png")
else:
    out = Path(C.arg("--out"))
    tmp = Path(tempfile.mkdtemp())
    rows = []
    for clip in CLIPS:
        act = bpy.data.actions[clip]
        rig.animation_data.action = act
        f0, f1 = act.frame_range
        tiles = []
        for i in range(3):
            s.frame_set(int(round(f0 + (f1 - f0) * i / 3)))
            s.render.filepath = str(tmp / f"{clip}{i}.png")
            bpy.ops.render.render(write_still=True)
            img = bpy.data.images.load(s.render.filepath)
            tiles.append(np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4))
            bpy.data.images.remove(img)
        rows.append(np.concatenate(tiles, axis=1))
    sheet = np.concatenate(rows[::-1], axis=0)
    img = bpy.data.images.new("sheet", sheet.shape[1], sheet.shape[0], alpha=True)
    img.pixels = sheet.ravel()
    img.filepath_raw = str(out)
    img.file_format = "PNG"
    img.save()
    print("[warden/fp_view]", out)
