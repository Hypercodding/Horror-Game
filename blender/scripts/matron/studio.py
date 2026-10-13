"""Neutral studio render of the Matron (true material colours, no flashlight): front and three-quarter.
    blender -b blender/matron/matron_final.blend -P blender/scripts/matron/studio.py -- --out reports/matron/studio.png"""
import sys
import tempfile
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
out = Path(argv[argv.index("--out") + 1])
s = bpy.context.scene
s.render.engine = "CYCLES"
s.cycles.device = "GPU"
try:
    p = bpy.context.preferences.addons["cycles"].preferences
    p.compute_device_type = "METAL"; p.get_devices()
    for d in p.devices: d.use = True
except Exception:
    s.cycles.device = "CPU"
s.cycles.samples = 48
s.cycles.use_denoising = True
s.view_settings.view_transform = "AgX"
w = bpy.data.worlds.new("studio"); w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.05, 0.05, 0.055, 1)
w.node_tree.nodes["Background"].inputs[1].default_value = 1.0
s.world = w
def light(name, loc, power, size):
    l = bpy.data.objects.new(name, bpy.data.lights.new(name, "AREA"))
    l.data.energy = power; l.data.size = size
    s.collection.objects.link(l); l.location = loc
    l.rotation_euler = (Vector((0, 0, 1.4)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
light("key", (-2.0, -3.0, 3.0), 110, 2.0)
light("fill", (2.5, -2.0, 1.5), 30, 2.0)
light("rim", (0.5, 3.0, 3.0), 120, 1.0)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); s.collection.objects.link(cam)
cam.data.lens = 50; s.camera = cam
tmp = Path(tempfile.mkdtemp()); tiles = []
if "--face" in argv:
    # close-up of the face: from in front and below the head, looking up under the hair
    rig = bpy.data.objects["RIG-Matron"]
    hb = rig.pose.bones["head"]
    m = rig.matrix_world @ hb.matrix
    head = m @ Vector((0, hb.length * 0.45, 0))
    shots = (("face", head + Vector((0.12, -0.75, -0.28)), head), ("face_side", head + Vector((-0.45, -0.6, -0.2)), head))
    light("face_key", tuple(head + Vector((0.6, -1.2, -0.3))), 25, 0.6)
else:
    shots = (("front", Vector((0.0, -5.2, 1.3)), Vector((0.1, 0, 1.15))), ("tq", Vector((2.6, -4.4, 1.5)), Vector((0.1, 0, 1.15))))
for name, pos, look in shots:
    cam.location = pos
    cam.rotation_euler = (look - pos).to_track_quat("-Z", "Y").to_euler()
    s.render.resolution_x, s.render.resolution_y = 640, 960
    s.render.filepath = str(tmp / f"{name}.png")
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(s.render.filepath)
    tiles.append(np.array(img.pixels[:], dtype=np.float32).reshape(960, 640, 4))
sheet = np.concatenate(tiles, axis=1)
img = bpy.data.images.new("sheet", sheet.shape[1], sheet.shape[0], alpha=True)
img.pixels = sheet.ravel(); img.filepath_raw = str(out); img.file_format = "PNG"; img.save()
print(f"[studio] {out}")
