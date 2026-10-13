"""The Matron for the game, step 2: hair cards from the hero hair (phones cannot draw 6,000 strands).

Strands are grouped into clumps (k-means on root + middle, so strands either side of the face parting never mix);
each clump becomes one ribbon that follows its average strand, as wide as the clump, facing away from the head.
A strand texture (alpha) is generated here: own work, no external images.
Skinning: roots follow the head, tips blend towards the neck so long hair swings with the body.

    blender -b blender/matron/matron_game.blend -P blender/scripts/matron/hair_cards.py -- --out blender/matron/matron_game.blend --tex unity/Assets/Art/Monsters/Textures
"""
import random
import sys
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
OUT = Path(argv[argv.index("--out") + 1])
TEX = Path(argv[argv.index("--tex") + 1])
TEX.mkdir(parents=True, exist_ok=True)
CARDS = 260
SEGMENTS = 12
random.seed(1979)
np.random.seed(1979)

hair = bpy.data.objects["HAIR-Matron"]
rig = bpy.data.objects["RIG-Matron"]
curves = hair.data
pts = np.array([hair.matrix_world @ p.position for p in curves.points])
n_pts = len(curves.curves[0].points)
strands = pts.reshape(-1, n_pts, 3)
print(f"[matron/hair_cards] {len(strands)} strands x {n_pts} points")

# ---- clumps: k-means on (root, middle) so the two sides of the parting stay apart
feat = np.concatenate([strands[:, 0, :], strands[:, n_pts // 2, :] * 1.5], axis=1)
cent = feat[np.random.choice(len(feat), CARDS, replace=False)]
for _ in range(12):
    lab = np.argmin(((feat[:, None, :] - cent[None, :, :]) ** 2).sum(-1), axis=1)
    for k in range(CARDS):
        m = lab == k
        if m.any():
            cent[k] = feat[m].mean(0)

head_c = np.array(rig.matrix_world @ rig.pose.bones["head"].head)


def resample(line, n):
    seg = np.linalg.norm(np.diff(line, axis=0), axis=1)
    s = np.concatenate([[0], np.cumsum(seg)])
    t = np.linspace(0, s[-1], n)
    return np.stack([np.interp(t, s, line[:, i]) for i in range(3)], axis=1)


bm = bmesh.new()
uv = bm.loops.layers.uv.new("UVMap")
tip_layer = []
for k in range(CARDS):
    members = strands[lab == k]
    if len(members) == 0:
        continue
    line = resample(members.mean(0), SEGMENTS + 1)
    spread = np.linalg.norm(members[:, n_pts // 2, :] - line[SEGMENTS // 2], axis=1)
    width = float(np.clip(2.2 * np.percentile(spread, 75), 0.012, 0.045))
    column = random.randrange(4)                 # which of the 4 strand variants in the texture
    verts = []
    for i, p in enumerate(line):
        tang = line[min(i + 1, SEGMENTS)] - line[max(i - 1, 0)]
        tang /= np.linalg.norm(tang) + 1e-9
        out = p - head_c
        out -= tang * out.dot(tang)
        out /= np.linalg.norm(out) + 1e-9
        side = np.cross(tang, out)
        w = width * (1.0 - 0.45 * i / SEGMENTS)  # locks thin towards the ends
        a = bm.verts.new(p - side * w / 2)
        b = bm.verts.new(p + side * w / 2)
        verts.append((a, b))
        tip_layer.append(i / SEGMENTS)
        tip_layer.append(i / SEGMENTS)
    for i in range(SEGMENTS):
        (a0, b0), (a1, b1) = verts[i], verts[i + 1]
        f = bm.faces.new((a0, b0, b1, a1))
        for loop, (u, v) in zip(f.loops, ((0, i), (1, i), (1, i + 1), (0, i + 1))):
            loop[uv].uv = ((column + u) / 4.0, 1.0 - v / SEGMENTS)
me = bpy.data.meshes.new("GEO-Matron_hair")
bm.to_mesh(me)
bm.free()
cards = bpy.data.objects.new("GEO-Matron_hair", me)
bpy.context.scene.collection.objects.link(cards)

# ---- skinning: roots on the head, tips blend into the neck and chest
for name in ("head", "neck_upper", "chest"):
    cards.vertex_groups.new(name=name)
for v, t in zip(me.vertices, tip_layer):
    # the ends hang from the shoulders more than the head: they lag behind a head jerk instead of swinging as a sheet
    cards.vertex_groups["head"].add([v.index], 1.0 - 0.85 * t, "REPLACE")
    cards.vertex_groups["neck_upper"].add([v.index], 0.25 * t, "REPLACE")
    cards.vertex_groups["chest"].add([v.index], 0.6 * t, "REPLACE")
arm = cards.modifiers.new("Armature", "ARMATURE")
arm.object = rig
cards.parent = rig

# ---- the strand texture: 4 variants side by side, many fine strands, alpha thinning towards the tips
W, H = 1024, 1024
rng = np.random.default_rng(1979)
col = np.zeros((H, W, 4), dtype=np.float32)
ys = np.linspace(0, 1, H)[:, None]      # 0 = tip (bottom of the image), 1 = root
for c in range(4):
    x0 = c * W // 4
    for _ in range(170):
        x = x0 + rng.uniform(3, W // 4 - 3)
        wpx = rng.uniform(0.6, 1.6)
        length = rng.uniform(0.55, 1.0)               # some strands end early: ragged tips
        wiggle = rng.uniform(-3, 3) * np.sin(ys * rng.uniform(2, 6) + rng.uniform(0, 6))
        xs = np.arange(x0, x0 + W // 4)[None, :]
        d = np.abs(xs - (x + wiggle))
        a = np.clip(1.0 - d / wpx, 0, 1) * (ys > (1.0 - length))
        shade = rng.uniform(0.02, 0.09)
        sl = col[:, x0:x0 + W // 4]
        sl[..., 3] = np.maximum(sl[..., 3], a)
        sl[..., :3] = np.where(a[..., None] > 0.2, shade, sl[..., :3])
col[..., 3] *= np.clip(ys * 3.0, 0.15, 1.0)   # thin out towards the tips
img = bpy.data.images.new("T_MatronHair_A", W, H, alpha=True)
img.pixels = col.ravel()     # row 0 is the bottom of the image: the tips (v = 0)
img.filepath_raw = str(TEX / "T_MatronHair_A.png")
img.file_format = "PNG"
img.save()

mat = bpy.data.materials.new("M_MatronHairCards")
mat.use_nodes = True
cards.data.materials.append(mat)
bpy.data.objects.remove(hair)
bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
print(f"[matron/hair_cards] {CARDS} cards, {sum(len(p.vertices) - 2 for p in me.polygons)} triangles -> {OUT}")
