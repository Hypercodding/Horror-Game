"""Clay preview of any people stage (geometry check): front, side, three-quarter, back and a face close-up, every mesh
in a neutral clay (highs hidden unless --high). Workbench, so it is quick.

    blender -b blender/people/<tag>/person_dressed.blend -P blender/scripts/people/preview.py -- --out /tmp/p.png [--high]
"""
import sys
import tempfile
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
out = Path(argv[argv.index("--out") + 1])
high = "--high" in argv
face_only = "--face" in argv
s = bpy.context.scene
s.render.engine = "BLENDER_WORKBENCH"
s.display.shading.light = "STUDIO"
s.display.shading.color_type = "MATERIAL" if "--mat" in argv else "SINGLE"
s.display.shading.single_color = (0.62, 0.6, 0.57)
s.display.shading.show_cavity = True
s.display.shading.show_shadows = True
s.view_settings.view_transform = "Standard"
for o in s.objects:
    if o.type == "MESH":
        hi = o.name.endswith("_high")
        o.hide_render = (hi != high) or o.name.startswith("COL-") or "_LOD1" in o.name or "_LOD2" in o.name
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
s.collection.objects.link(cam)
s.camera = cam
tmp = Path(tempfile.mkdtemp())
rig = next((o for o in s.objects if o.type == "ARMATURE"), None)
zs = [(o.matrix_world @ v.co).z for o in s.objects if o.type == "MESH" and not o.hide_render for v in list(o.data.vertices)[::50]]
top = max(zs)


def shot(name, pos, look, lens, w, h):
    cam.location = pos
    cam.data.lens = lens
    cam.rotation_euler = (Vector(look) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
    s.render.resolution_x, s.render.resolution_y = w, h
    s.render.filepath = str(tmp / f"{name}.png")
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(s.render.filepath)
    a = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    bpy.data.images.remove(img)
    return a


head = Vector((0, -0.02, top - 0.12))
rows = []
if not face_only:
    tiles = [shot(n, p, (0, 0, 0.9), 50, 360, 640) for n, p in
             (("front", (0, -5.6, 1.1)), ("side", (5.6, 0, 1.1)), ("tq", (3.6, -4.3, 1.3)), ("back", (0, 5.6, 1.1)))]
    rows.append(np.concatenate(tiles, axis=1))
tiles = [shot("face", head + Vector((0, -0.75, 0.0)), head, 85, 480, 480),
         shot("face_tq", head + Vector((-0.5, -0.58, 0.04)), head, 85, 480, 480),
         shot("face_side", head + Vector((-0.75, 0.0, 0.0)), head, 85, 480, 480)]
row = np.concatenate(tiles, axis=1)
if rows and row.shape[1] != rows[0].shape[1]:
    pad = np.zeros((row.shape[0], rows[0].shape[1] - row.shape[1], 4), dtype=np.float32)
    pad[..., 3] = 1
    row = np.concatenate([row, pad], axis=1)
rows.append(row)
sheet = np.concatenate(rows[::-1], axis=0)
img = bpy.data.images.new("sheet", sheet.shape[1], sheet.shape[0], alpha=True)
img.pixels = sheet.ravel()
img.filepath_raw = str(out)
img.file_format = "PNG"
img.save()
print(f"[people/preview] {out}")
