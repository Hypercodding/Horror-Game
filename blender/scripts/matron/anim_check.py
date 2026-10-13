"""Side-view clay strip of key frames from each Matron clip, to check the motion reads right.
    blender -b blender/matron/matron_game.blend -P blender/scripts/matron/anim_check.py -- --out reports/matron/anim_strip.png"""
import sys
import tempfile
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
out = Path(argv[argv.index("--out") + 1])
s = bpy.context.scene
s.render.engine = "BLENDER_WORKBENCH"
s.display.shading.light = "STUDIO"
s.display.shading.color_type = "SINGLE"
s.display.shading.single_color = (0.75, 0.74, 0.72)
s.view_settings.view_transform = "Standard"
s.world = s.world or bpy.data.worlds.new("w")
s.world.color = (0.3, 0.3, 0.32)
for o in s.objects:
    if o.type == "MESH" and "_LOD0" not in o.name:
        o.hide_render = True
rig = next(o for o in s.objects if o.type == "ARMATURE")
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
s.collection.objects.link(cam)
cam.data.type = "ORTHO"
cam.data.ortho_scale = 2.6
cam.location = (3.5, -0.3, 1.1)
cam.rotation_euler = (Vector((0, -0.3, 1.1)) - cam.location).to_track_quat("-Z", "Y").to_euler()
s.camera = cam
s.render.resolution_x, s.render.resolution_y = 220, 300
tmp = Path(tempfile.mkdtemp())
rows = []
for name in ("Matron_Idle", "Matron_Walk", "Matron_Chase", "Matron_Windup", "Matron_Strike", "Matron_Recover"):
    act = bpy.data.actions[name]
    rig.animation_data.action = act
    f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])
    tiles = []
    for i in range(6):
        s.frame_set(round(f0 + (f1 - f0) * i / 5))
        s.render.filepath = str(tmp / f"{name}_{i}.png")
        bpy.ops.render.render(write_still=True)
        img = bpy.data.images.load(s.render.filepath)
        tiles.append(np.array(img.pixels[:], dtype=np.float32).reshape(300, 220, 4))
        bpy.data.images.remove(img)
    rows.append(np.concatenate(tiles, axis=1))
sheet = np.concatenate(rows[::-1], axis=0)       # image rows are bottom-up: first clip on top
img = bpy.data.images.new("strip", sheet.shape[1], sheet.shape[0], alpha=True)
img.pixels = sheet.ravel()
img.filepath_raw = str(out)
img.file_format = "PNG"
img.save()
print(f"[anim_check] {out}")
