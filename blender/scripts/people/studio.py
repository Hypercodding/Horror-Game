"""Contact sheets of a person game asset (LOD0, baked textures, hair cards), Cycles:
  default        front / side / back / three-quarter, full body (+ --face: face, three-quarter face, profile, hands)
  --expressions  the face close up: neutral, talk, worried, afraid (the blend shapes)
  --tq           one neutral three-quarter face (600x750; round 4 before/after sheets)
  --eyes         round 5: the eyes close up: both eyes from the front, one eye three-quarter, Blink 1.0, Afraid 1.0
  --row          one contact-sheet row: neutral, talk, worried, afraid, 3/4, profile, full body front and 3/4
  --clips A,B    animation frames per clip (--frames n, --view side|front|tq)

    blender -b blender/people/<tag>/person_mocap.blend -P blender/scripts/people/studio.py -- --out reports/people/<tag>_studio.png --face
"""
import sys
import tempfile
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import pcommon as P  # noqa: E402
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
s.cycles.samples = int(C.arg("--samples", 24))
s.cycles.use_denoising = True
s.view_settings.view_transform = "AgX"
w = bpy.data.worlds.new("studio")
w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.05, 0.05, 0.055, 1)
s.world = w
for o in s.objects:
    if o.type == "MESH" and ("_LOD1" in o.name or "_LOD2" in o.name or o.name.endswith("_high")):
        o.hide_render = True
rig = next(o for o in s.objects if o.type == "ARMATURE")
lens = [m for m in bpy.data.materials if m.name.endswith("_Lens")]
for m in lens:                                   # round 3: as the game's lens, nearly invisible (no refracting glass:
    m.use_nodes = True                           # a thick IOR 1.5 lens mirrored the room like chrome)
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    (b.inputs.get("Transmission Weight") or b.inputs["Transmission"]).default_value = 0.0
    b.inputs["Roughness"].default_value = 0.35
    b.inputs["Alpha"].default_value = 0.06
    m.blend_method = "BLEND"
bpy.ops.mesh.primitive_plane_add(size=12)
floor = bpy.context.active_object
fm = bpy.data.materials.new("floor")
fm.use_nodes = True
fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.06, 0.055, 0.05, 1)
floor.data.materials.append(fm)


def light(name, loc, power, size, kind="AREA", target=(0, 0, 1.4), color=(1, 1, 1)):
    l = bpy.data.objects.new(name, bpy.data.lights.new(name, kind))
    l.data.energy = power
    l.data.color = color
    if kind == "AREA":
        l.data.size = size
    s.collection.objects.link(l)
    l.location = loc
    l.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    return l


# a warm tungsten key high to one side, a cool soft fill, a rim (portrait lighting, not flat)
light("key", (-1.6, -2.4, 2.6), 220, 1.2, color=(1.0, 0.84, 0.68))
light("fill", (2.4, -2.0, 1.6), 50, 2.5, color=(0.78, 0.85, 1.0))
light("rim", (0.9, 2.6, 2.4), 180, 1.0, color=(1.0, 0.95, 0.9))
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
s.collection.objects.link(cam)
s.camera = cam
tmp = Path(tempfile.mkdtemp())


def shot(name, pos, look, lens=50, w_=480, h_=800):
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


def face_keys(blink=0.0, worried=0.0, afraid=0.0, talk=0.0):
    for o in s.objects:
        if o.type == "MESH" and o.data.shape_keys:
            kb = o.data.shape_keys.key_blocks
            for k, v in (("Blink", blink), ("Worried", worried), ("Afraid", afraid), ("Talk", talk)):
                if k in kb:
                    kb[k].value = v


if "Person_Idle" in bpy.data.actions and rig.animation_data:
    rig.animation_data.action = bpy.data.actions["Person_Idle"]
s.frame_set(12)
hb = rig.pose.bones["head"]
head = rig.matrix_world @ hb.head + Vector((0, 0, 0.09))
rows = []
clips = C.arg("--clips")
if clips:
    n = int(C.arg("--frames", 6))
    view = C.arg("--view", "side")
    for clip in clips.split(","):
        if clip not in bpy.data.actions:
            continue
        rig.animation_data.action = bpy.data.actions[clip]
        f0, f1 = bpy.data.actions[clip].frame_range
        tiles = []
        for i in range(n):
            s.frame_set(int(round(f0 + (f1 - f0) * i / n)))
            pos = {"side": (5.5, 0.0, 1.0), "front": (0.0, -5.5, 1.0), "tq": (4.0, -4.0, 1.2)}[view]
            tiles.append(shot(f"{clip}_{i}", pos, (0, 0, 0.85), 50, 300, 420))
        rows.append(np.concatenate(tiles, axis=1))
elif "--row" in argv:
    # one contact-sheet row (round 2): neutral, talk, worried, afraid, three-quarter, profile, full body front, 3/4
    tiles = []
    for name, kw in (("neutral", {}), ("talk", {"talk": 1.0}), ("worried", {"worried": 1.0}), ("afraid", {"afraid": 1.0})):
        face_keys(**kw)
        tiles.append(shot(name, head + Vector((0.0, -0.75, 0.0)), head + Vector((0, 0, -0.03)), 85, 400, 500))
    face_keys()
    tiles.append(shot("tq", head + Vector((-0.48, -0.58, 0.03)), head + Vector((0, 0, -0.03)), 85, 400, 500))
    tiles.append(shot("prof", head + Vector((-0.75, 0.0, 0.0)), head + Vector((0, 0, -0.03)), 85, 400, 500))
    tiles.append(shot("full", (0, -4.6, 1.05), (0, 0, 0.88), 50, 300, 500))
    tiles.append(shot("full_tq", (2.9, -3.6, 1.2), (0, 0, 0.88), 50, 300, 500))
    rows.append(np.concatenate(tiles, axis=1))
elif "--tq" in argv:
    # round 4: one neutral three-quarter face, the same camera for every person and round (before/after sheets)
    face_keys()
    rows.append(shot("tq_neutral", head + Vector((-0.50, -0.64, 0.0)), head + Vector((0, 0, -0.065)), 85, 600, 750))
elif "--eyes" in argv:
    # round 5: the eyes close up (85 mm lens ~0.3 m away: about 12 cm across), the camera on the eyes' midpoint as the
    # head bone carries it (the rest-pose point between the eyeballs, through the posed head)
    hbm = rig.matrix_world @ hb.matrix @ hb.bone.matrix_local.inverted()
    mid = hbm @ (rig.matrix_world.inverted() @ C.place((0.0, -0.121, 1.5735)))
    fwd = (hbm.to_3x3() @ Vector((0.0, -1.0, 0.0))).normalized()
    side = (hbm.to_3x3() @ Vector((-1.0, 0.0, 0.0))).normalized()
    tiles = []
    for name, kw, pos in (("eyes", {}, mid + fwd * 0.30),
                          ("eye_tq", {}, mid + fwd * 0.20 + side * 0.13 + Vector((0, 0, 0.01))),
                          ("blink", {"blink": 1.0}, mid + fwd * 0.30),
                          ("afraid", {"afraid": 1.0}, mid + fwd * 0.30)):
        face_keys(**kw)
        look = mid + (side * 0.033 if name == "eye_tq" else Vector((0, 0, 0)))
        tiles.append(shot(name, pos, look, 85, 440, 260))
    face_keys()
    rows.append(np.concatenate(tiles, axis=1))
elif "--expressions" in argv:
    tiles = []
    for name, kw in (("neutral", {}), ("talk", {"talk": 1.0}), ("worried", {"worried": 1.0}), ("afraid", {"afraid": 1.0})):
        face_keys(**kw)
        tiles.append(shot(name, head + Vector((0.0, -0.8, 0.0)), head + Vector((0, 0, -0.02)), 85, 480, 600))
    face_keys()
    rows.append(np.concatenate(tiles, axis=1))
    tiles = [shot("tq", head + Vector((-0.5, -0.62, 0.03)), head, 85, 480, 600),
             shot("prof", head + Vector((-0.8, 0.0, 0.0)), head, 85, 480, 600),
             shot("close", head + Vector((0.0, -0.42, 0.0)), head + Vector((0, 0, 0.0)), 85, 480, 600),
             shot("tq2", head + Vector((0.55, -0.6, 0.02)), head, 85, 480, 600)]
    rows.append(np.concatenate(tiles, axis=1))
else:
    look = (0, 0, 0.9)
    views = [("front", (0, -5.6, 1.1)), ("side", (5.6, 0, 1.1)), ("back", (0, 5.6, 1.1)), ("tq", (3.6, -4.3, 1.4))]
    rows.append(np.concatenate([shot(nm, pos, look) for nm, pos in views], axis=1))
    if "--face" in argv:
        hr = rig.matrix_world @ rig.pose.bones["hand.R"].head
        f = [shot("face", head + Vector((0.0, -0.9, 0.02)), head, 85),
             shot("face_tq", head + Vector((-0.55, -0.7, 0.05)), head, 85),
             shot("face_side", head + Vector((-0.9, 0.0, 0.02)), head, 85),
             shot("hands", hr + Vector((-0.45, -0.6, 0.12)), hr + Vector((0.0, -0.06, -0.05)), 85)]
        rows.append(np.concatenate(f, axis=1))
sheet = np.concatenate(rows[::-1], axis=0)
img = bpy.data.images.new("sheet", sheet.shape[1], sheet.shape[0], alpha=True)
img.pixels = sheet.ravel()
img.filepath_raw = str(out)
img.file_format = "PNG"
img.save()
P.log("studio", f"{out}")
