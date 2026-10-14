"""Development harness: pose the rig at a few clip phases (IK live, nothing baked) and render a quick contact sheet
with the torch stand-in, to tune the arms and the grip.

    HL_CHAR=warden blender -b blender/warden/warden_baked.blend -P blender/scripts/warden/pose_test.py -- \
        --out /tmp/poses.png --poses walk:0,walk:0.25,idle:0 [--views front,side,hand] [--samples 12]
"""
import sys
import tempfile
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import common as C  # noqa: E402
import animate as A  # noqa: E402
import torchprop  # noqa: E402

out = Path(C.arg("--out"))
poses = C.arg("--poses", "idle:0").split(",")
views = C.arg("--views", "front,side,tq").split(",")
W, H = int(C.arg("--w", 300)), int(C.arg("--h", 420))
A.setup()
A.calibrate_curl()
rig = A.rig
torchprop.build(rig)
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
s.cycles.samples = int(C.arg("--samples", 12))
s.cycles.use_denoising = True
s.view_settings.view_transform = "AgX"
w = bpy.data.worlds.new("w")
w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.2, 0.2, 0.21, 1)
s.world = w
bpy.ops.mesh.primitive_plane_add(size=12)
for nm, loc, pw in (("key", (-2.2, -3.2, 3.2), 300), ("fill", (2.8, -2.2, 1.6), 120), ("rim", (0.8, 3.2, 3.0), 200)):
    l = bpy.data.objects.new(nm, bpy.data.lights.new(nm, "AREA"))
    l.data.energy, l.data.size = pw, 2.5
    s.collection.objects.link(l)
    l.location = loc
    l.rotation_euler = (Vector((0, 0, 1.0)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
s.collection.objects.link(cam)
s.camera = cam
tmp = Path(tempfile.mkdtemp())
GA = A.GAITS


def pose(spec):
    kind, u = spec.split(":")
    u = float(u)
    if kind in ("walk", "run", "crouch"):
        A.gait_pose(u, GA["Warden_" + kind.capitalize()])
    elif kind == "idle":
        A.idle_pose(u, 0)
    elif kind == "look":
        A.look_pose(u, 0)
    elif kind == "revive":
        A.revive_pose(u, 0)
    elif kind == "downed":
        A.downed_pose(u, 0)
    elif kind == "rest":
        A.reset()
        A.set_ik(False, arms=True, legs=True)
    bpy.context.view_layer.update()


def shot(name, pos, look, lens):
    cam.location = pos
    cam.data.lens = lens
    cam.rotation_euler = (Vector(look) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
    s.render.resolution_x, s.render.resolution_y = W, H
    s.render.filepath = str(tmp / f"{name}.png")
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(s.render.filepath)
    a = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
    bpy.data.images.remove(img)
    return a


rows = []
for spec in poses:
    pose(spec)
    hand = rig.matrix_world @ rig.pose.bones["hand.R"].head
    sm = rig.pose.bones["torch_socket.R"].matrix
    bz, by = sm.to_3x3() @ Vector((0, 0, 1)), sm.to_3x3() @ Vector((0, 1, 0))
    fa = rig.pose.bones["forearm.R"]
    print(f"[pose_test] {spec}: beam {tuple(round(x, 2) for x in bz)} up {tuple(round(x, 2) for x in by)} "
          f"grip at {tuple(round(x, 3) for x in sm.to_translation())} forearm dir "
          f"{tuple(round(x, 2) for x in (fa.tail - fa.head).normalized())} wrist {A.WRIST[-1] if A.WRIST else 0:.0f}")
    hips = rig.matrix_world @ rig.pose.bones["hips"].head
    tiles = []
    low = spec.startswith(("downed", "revive"))
    for v in views:
        c = Vector((0, 0, 0.45 if low else 0.95))
        if v == "front":
            tiles.append(shot(spec + v, (0, -3.6, 1.0), c, 50))
        elif v == "side":
            tiles.append(shot(spec + v, (-3.6, 0, 1.0), c, 50))
        elif v == "back":
            tiles.append(shot(spec + v, (0, 3.6, 1.0), c, 50))
        elif v == "tq":
            tiles.append(shot(spec + v, (-2.6, -2.6, 1.3), c, 50))
        elif v == "hand":
            tiles.append(shot(spec + v, hand + Vector((-0.35, -0.45, 0.1)), hand + Vector((0, -0.05, -0.04)), 70))
        elif v == "hand2":
            tiles.append(shot(spec + v, hand + Vector((0.25, -0.5, -0.05)), hand + Vector((0, -0.05, -0.04)), 70))
        elif v == "top":
            tiles.append(shot(spec + v, (-0.6, -1.2, 2.4), (0, -0.3, 0.6), 40))
    rows.append(np.concatenate(tiles, axis=1))
sheet = np.concatenate(rows[::-1], axis=0)
img = bpy.data.images.new("sheet", sheet.shape[1], sheet.shape[0], alpha=True)
img.pixels = sheet.ravel()
img.filepath_raw = str(out)
img.file_format = "PNG"
img.save()
print("[pose_test]", out)
