"""Render the first-person arms as the player sees them: camera at the origin looking down -Y (Unity +Z), 60 degree
vertical field of view, 16:9, a dark corridor lit only by the torch (plus a faint fill so the arms read).

    blender -b blender/warden/fp_arms.blend -P blender/scripts/warden/fp_view.py -- --out reports/warden/fp_view.png
"""
import math
import sys
import tempfile
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import common as C  # noqa: E402
import torchprop  # noqa: E402

out = Path(C.arg("--out"))
s = bpy.context.scene
rig = next(o for o in s.objects if o.type == "ARMATURE")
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
s.cycles.samples = int(C.arg("--samples", 24))
s.cycles.use_denoising = True
s.view_settings.view_transform = "AgX"
w = bpy.data.worlds.new("w")
w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.01, 0.01, 0.012, 1)
s.world = w
# a corridor: floor 1.65 m below the eye, walls 1.1 m either side, far wall 7 m away
mat = bpy.data.materials.new("plaster")
mat.use_nodes = True
mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.35, 0.33, 0.3, 1)
for loc, rot, size in (((0, -4, -1.65), (0, 0, 0), 8), ((1.1, -4, 0), (0, math.pi / 2, 0), 8),
                       ((-1.1, -4, 0), (0, math.pi / 2, 0), 8), ((0, -7.5, 0), (math.pi / 2, 0, 0), 8),
                       ((0, -4, 1.0), (0, 0, 0), 8)):
    bpy.ops.mesh.primitive_plane_add(size=size, location=loc, rotation=rot)
    bpy.context.active_object.data.materials.append(mat)
fill = bpy.data.objects.new("fill", bpy.data.lights.new("fill", "POINT"))
fill.data.energy = 12
fill.location = (-0.5, -0.1, 0.25)
s.collection.objects.link(fill)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
s.collection.objects.link(cam)
s.camera = cam
cam.data.sensor_fit = "VERTICAL"
cam.data.angle_y = math.radians(60)
cam.data.clip_start = 0.02
cam.location = (0, 0, 0)
cam.rotation_euler = (math.radians(90), 0, math.pi)    # a camera looks down its -Z: turned to look down -Y
if C.arg("--debug"):
    pos = Vector(eval(C.arg("--debug")))
    cam.location = pos
    cam.rotation_euler = (Vector((-0.2, -0.45, -0.22)) - pos).to_track_quat("-Z", "Y").to_euler()
W, H = int(C.arg("--w", 640)), int(C.arg("--h", 360))
s.render.resolution_x, s.render.resolution_y = W, H
tmp = Path(tempfile.mkdtemp())
rows = []
for clip in C.arg("--clips", "FP_Idle,FP_Walk,FP_Run,FP_Crouch").split(","):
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
