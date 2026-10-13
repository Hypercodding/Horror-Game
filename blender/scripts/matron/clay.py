"""Quick clay check of the Matron: front, side, three-quarter and a 120 px silhouette in one PNG (Workbench, fast).
    blender -b blender/matron/matron_body.blend -P blender/scripts/matron/clay.py -- --out reports/matron/clay.png"""
import sys
import tempfile
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
out = Path(argv[argv.index("--out") + 1])
out.parent.mkdir(parents=True, exist_ok=True)
s = bpy.context.scene
if "--rest" in argv:
    for o in s.objects:
        if o.type == "ARMATURE": o.data.pose_position = "REST"
s.render.engine = "BLENDER_WORKBENCH"
s.display.shading.light = "STUDIO"
s.display.shading.color_type = "SINGLE"
s.display.shading.single_color = (0.75, 0.74, 0.72)
s.display.shading.show_cavity = True
s.display.shading.cavity_type = "BOTH"
s.view_settings.view_transform = "Standard"
if s.world is None:
    s.world = bpy.data.worlds.new("w")
s.world.color = (0.3, 0.3, 0.32)
deps = bpy.context.evaluated_depsgraph_get()
pts = []
for o in s.objects:
    if o.type == "MESH" and o.visible_get():
        ev = o.evaluated_get(deps)
        pts += [ev.matrix_world @ Vector(c) for c in ev.bound_box]
lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
c, size = (lo + hi) / 2, max((hi - lo).z, (hi - lo).x)
print(f"[clay] bounds {tuple(round(v, 2) for v in (hi - lo))}")
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
s.collection.objects.link(cam)
cam.data.type = "ORTHO"
cam.data.ortho_scale = size * 1.08
s.camera = cam
tmp = Path(tempfile.mkdtemp())
tiles = []
def shot(d, w, h, name):
    d = Vector(d).normalized()
    cam.location = c + d * 10
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    s.render.resolution_x, s.render.resolution_y = w, h
    s.render.filepath = str(tmp / f"{name}.png")
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(s.render.filepath)
    a = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    bpy.data.images.remove(img)
    return a
for name, d in (("front", (0, -1, 0)), ("side", (1, 0, 0)), ("tq", (0.8, -1, 0.15))):
    tiles.append(shot(d, 512, 768, name))
s.display.shading.light = "FLAT"
s.display.shading.single_color = (0, 0, 0)
sil = shot((0, -1, 0), 80, 120, "sil")
tile = np.ones((768, 512, 4), dtype=np.float32); tile[...] = sil[0, 0]
tile[324:444, 216:296] = sil
tiles.append(tile)
sheet = np.concatenate(tiles, axis=1)
img = bpy.data.images.new("sheet", sheet.shape[1], sheet.shape[0], alpha=True)
img.pixels = sheet.ravel()
img.filepath_raw = str(out); img.file_format = "PNG"; img.save()
print(f"[clay] {out}")
