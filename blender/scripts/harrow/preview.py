"""Quick look at the Harrow props: every .blend in a folder lined up, rendered front three-quarter (Eevee, baked
textures if present, else clay) to one image.  blender -b -P blender/scripts/harrow/preview.py -- --dir blender/harrow --out sheet.png"""
import argparse
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ap = argparse.ArgumentParser()
ap.add_argument("--dir", required=True)
ap.add_argument("--out", required=True)
ap.add_argument("--engine", default="BLENDER_EEVEE_NEXT")
a = ap.parse_args(argv)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
x = 0.0
for f in sorted(Path(a.dir).glob("SM_*.blend")):
    with bpy.data.libraries.load(str(f)) as (src, dst):
        dst.objects = [n for n in src.objects if n.endswith("_LOD0") or not "_LOD" in n]
    objs = [o for o in dst.objects if o is not None and o.type == "MESH"]
    w = max((max(v.co.x for v in o.data.vertices) - min(v.co.x for v in o.data.vertices)) for o in objs) if objs else 0.5
    for o in objs:
        scene.collection.objects.link(o)
        o.location.x += x + w / 2
    x += w + 0.15
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
scene.collection.objects.link(cam)
cam.data.type = "ORTHO"
cam.data.ortho_scale = x * 1.02
cam.location = (x / 2 - 1.2, -6.0, 3.0)
d = Vector((x / 2, 0, 0.7)) - cam.location
cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
scene.camera = cam
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
sun.data.energy = 3.0
sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(-30))
scene.collection.objects.link(sun)
scene.world = bpy.data.worlds.new("w")
scene.world.color = (0.25, 0.25, 0.27)
scene.render.engine = a.engine
scene.render.resolution_x, scene.render.resolution_y = 2400, 700
scene.render.filepath = a.out
bpy.ops.render.render(write_still=True)
print("[preview]", a.out)
