"""Contact sheet of the Warden game asset (LOD0, baked textures): neutral studio front / side / back / three-quarter,
optionally a face close-up and a torch-lit view, plus animation frames when --clips is given.

    blender -b blender/warden/warden_baked.blend -P blender/scripts/warden/studio.py -- --out reports/warden/studio.png [--face] [--torch]
    blender -b blender/warden/out/warden_anim.blend -P blender/scripts/warden/studio.py -- --out reports/warden/anim.png --clips Warden_Walk,Warden_Run --frames 6
"""
import sys
import tempfile
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import common as C  # noqa: E402

out = Path(C.arg("--out"))
out.parent.mkdir(parents=True, exist_ok=True)
argv = C.args()
s = bpy.context.scene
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
s.cycles.samples = int(C.arg("--samples", 32))
s.cycles.use_denoising = True
s.view_settings.view_transform = "AgX"
W, H = int(C.arg("--w", 480)), int(C.arg("--h", 800))
w = bpy.data.worlds.new("studio")
w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.16, 0.16, 0.17, 1)
s.world = w
for o in s.objects:
    if o.type == "MESH" and ("_LOD1" in o.name or "_LOD2" in o.name or o.name.endswith("_high")):
        o.hide_render = True
rig = next(o for o in s.objects if o.type == "ARMATURE")
if "torch_socket.R" in rig.data.bones and "--no-torch" not in argv:
    import torchprop
    torchprop.build(rig, light="--torch" in argv)

# floor
bpy.ops.mesh.primitive_plane_add(size=12)
floor = bpy.context.active_object
fm = bpy.data.materials.new("floor")
fm.use_nodes = True
fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.09, 0.09, 0.09, 1)
fm.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.7
floor.data.materials.append(fm)


def light(name, loc, power, size, kind="AREA", target=(0, 0, 1.2)):
    l = bpy.data.objects.new(name, bpy.data.lights.new(name, kind))
    l.data.energy = power
    if kind == "AREA":
        l.data.size = size
    else:
        l.data.spot_size = 0.7
        l.data.spot_blend = 0.6
    s.collection.objects.link(l)
    l.location = loc
    l.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    return l


torch = "--torch" in argv
if torch:
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.003, 0.003, 0.004, 1)
    light("torch", (0.35, -4.0, 1.55), 450, 0, "SPOT", (0, 0, 1.1))
else:
    light("key", (-2.2, -3.2, 3.2), 260, 2.5)
    light("fill", (2.8, -2.2, 1.6), 90, 2.5)
    light("rim", (0.8, 3.2, 3.0), 260, 1.2)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
s.collection.objects.link(cam)
s.camera = cam
tmp = Path(tempfile.mkdtemp())


def shot(name, pos, look, lens=50, w_=W, h_=H):
    cam.location = pos
    cam.data.lens = lens
    cam.rotation_euler = (Vector(look) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
    s.render.resolution_x, s.render.resolution_y = w_, h_
    s.render.filepath = str(tmp / f"{name}.png")
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(s.render.filepath)
    a = np.array(img.pixels[:], dtype=np.float32).reshape(h_, w_, 4)
    bpy.data.images.remove(img)
    return a


rows = []
clips = C.arg("--clips")
if clips:
    n = int(C.arg("--frames", 6))
    view = C.arg("--view", "side")
    for clip in clips.split(","):
        act = bpy.data.actions[clip]
        clip_low = clip in ("Warden_Downed", "Warden_Revive")
        rig.animation_data.action = act
        f0, f1 = act.frame_range
        tiles = []
        for i in range(n):
            s.frame_set(int(round(f0 + (f1 - f0) * i / n)))
            pos = {"side": (5.5, -0.0, 1.0), "front": (0.0, -5.5, 1.0), "tq": (4.0, -4.0, 1.2), "top": (3.0, -2.5, 4.0)}[view]
            tiles.append(shot(f"{clip}_{i}", pos, (0, 0, 0.3 if clip_low else 0.85), 50, 300, 420))
        rows.append(np.concatenate(tiles, axis=1))
else:
    look = (0, 0, 0.92)
    views = [("front", (0, -5.6, 1.1)), ("side", (5.6, 0, 1.1)), ("back", (0, 5.6, 1.1)), ("tq", (3.6, -4.3, 1.4))]
    tiles = [shot(nm, pos, look) for nm, pos in views]
    rows.append(np.concatenate(tiles, axis=1))
    if "--face" in argv:
        hb = rig.pose.bones["head"]
        head = rig.matrix_world @ hb.head + Vector((0, 0, 0.1))
        f = [shot("face", head + Vector((0.0, -0.9, 0.02)), head, 85, 480, 800),
             shot("face_tq", head + Vector((-0.55, -0.7, 0.05)), head, 85, 480, 800),
             shot("hands", (rig.matrix_world @ rig.pose.bones["hand.R"].head) + Vector((-0.45, -0.6, 0.12)),
                  (rig.matrix_world @ rig.pose.bones["hand.R"].head) + Vector((0.0, -0.06, -0.05)), 85, 480, 800),
             shot("boots", Vector((0.6, -1.4, 0.45)), Vector((0.0, 0.0, 0.12)), 85, 480, 800)]
        rows.append(np.concatenate(f, axis=1))
sheet = np.concatenate(rows[::-1], axis=0)
img = bpy.data.images.new("sheet", sheet.shape[1], sheet.shape[0], alpha=True)
img.pixels = sheet.ravel()
img.filepath_raw = str(out)
img.file_format = "PNG"
img.save()
print(f"[warden/studio] {out}")
