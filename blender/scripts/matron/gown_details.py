"""The Matron's uniform details, painted into the gown texture by body position (owner: from behind she read as
bare-backed; the uniform was one plain, tight colour).

    blender -b blender/matron/matron_game.blend -P blender/scripts/matron/gown_details.py -- --tex unity/Assets/Art/Monsters/Textures

Rasterises the gown's UVs once into a position map (where on her body each texel is), then composes:
  - the cloth darkened to a filthy grey-green
  - a nurse's apron: a bib and a long front panel in stained, once-white cotton
  - apron straps crossing her back, and a dark belt at the waist (she reads as dressed from every side)
  - a button placket down the bodice; grime that climbs from the hem; tide-mark stains
The bake's own albedo (folds, shading) is kept underneath. It is idempotent: it always starts from the bake output,
kept beside the .blend as gown_base.png. Her front is -Y, her back +Y (Blender).
"""
from __future__ import annotations

import shutil
import sys
from pathlib import Path

import bpy
import numpy as np

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
TEX = Path(argv[argv.index("--tex") + 1])
OUT = TEX / "T_MatronGown_A.png"
BASE = Path(bpy.data.filepath).parent / "gown_base.png"
if not BASE.exists() or OUT.stat().st_mtime > BASE.stat().st_mtime + 1:
    shutil.copy2(OUT, BASE)                       # a fresh bake: it becomes the base

img = bpy.data.images.load(str(BASE))
W, H = img.size
base = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)[..., :3]   # bottom-up rows, linear? (sRGB file)

gown = bpy.data.objects["SK_Matron_Gown_LOD0"]
me = gown.data
me.calc_loop_triangles()
uv = me.uv_layers.active.data
mw = gown.matrix_world
pos_v = np.array([tuple(mw @ v.co) for v in me.vertices], dtype=np.float32)

# position map: rasterise every UV triangle (barycentric fill inside its bounding box)
P = np.zeros((H, W, 3), np.float32)
M = np.zeros((H, W), bool)
for tri in me.loop_triangles:
    t = np.array([uv[l].uv for l in tri.loops], np.float32) * [W, H]
    p = pos_v[list(tri.vertices)]
    x0, y0 = np.floor(t.min(0)).astype(int)
    x1, y1 = np.ceil(t.max(0)).astype(int)
    x0, y0 = max(x0, 0), max(y0, 0)
    x1, y1 = min(x1, W - 1), min(y1, H - 1)
    if x1 < x0 or y1 < y0:
        continue
    xs, ys = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
    (ax, ay), (bx, by), (cx, cy) = t
    den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
    if abs(den) < 1e-9:
        continue
    w0 = ((by - cy) * (xs - cx) + (cx - bx) * (ys - cy)) / den
    w1 = ((cy - ay) * (xs - cx) + (ax - cx) * (ys - cy)) / den
    w2 = 1 - w0 - w1
    inside = (w0 >= -0.02) & (w1 >= -0.02) & (w2 >= -0.02)
    if not inside.any():
        continue
    pts = w0[..., None] * p[0] + w1[..., None] * p[1] + w2[..., None] * p[2]
    sub_p = P[y0:y1 + 1, x0:x1 + 1]
    sub_m = M[y0:y1 + 1, x0:x1 + 1]
    sub_p[inside] = pts[inside]
    sub_m[inside] = True

x, y, z = P[..., 0], P[..., 1], P[..., 2]
front, back = y < 0.0, y > 0.0
rng = np.random.default_rng(1979)


def noise(scale, seed):
    """Smooth value noise over body position (metres)."""
    r = np.random.default_rng(seed)
    g = r.random((64, 64, 64)).astype(np.float32)
    q = ((P - P[M].min(0)) / scale) % 63
    i = q.astype(int)
    f = q - i
    f = f * f * (3 - 2 * f)
    def at(dx, dy, dz):
        return g[(i[..., 0] + dx) % 64, (i[..., 1] + dy) % 64, (i[..., 2] + dz) % 64]
    c00 = at(0, 0, 0) * (1 - f[..., 0]) + at(1, 0, 0) * f[..., 0]
    c10 = at(0, 1, 0) * (1 - f[..., 0]) + at(1, 1, 0) * f[..., 0]
    c01 = at(0, 0, 1) * (1 - f[..., 0]) + at(1, 0, 1) * f[..., 0]
    c11 = at(0, 1, 1) * (1 - f[..., 0]) + at(1, 1, 1) * f[..., 0]
    c0 = c00 * (1 - f[..., 1]) + c10 * f[..., 1]
    c1 = c01 * (1 - f[..., 1]) + c11 * f[..., 1]
    return c0 * (1 - f[..., 2]) + c1 * f[..., 2]


def band(d, half, soft=0.006):
    return np.clip((half - np.abs(d)) / soft + 0.5, 0, 1)


# her bind pose: hips at ~0.84 m, waist ~0.97, collar ~1.39 (body.py landmarks, 2.1 m tall)
shade = base / max(base[M].mean(), 1e-3)                       # keep the bake's folds and shading as relative light
cloth = np.array([0.30, 0.32, 0.29], np.float32)             # filthy grey-green
apron_col = np.array([0.62, 0.60, 0.53], np.float32)         # once-white cotton, gone yellow-grey
belt_col = np.array([0.07, 0.065, 0.06], np.float32)

bib = front & (np.abs(x) < 0.115 + (z - 1.0) * 0.05) & (z > 0.97) & (z < 1.31)
panel = front & (np.abs(x) < 0.21 + (0.97 - z) * 0.08) & (z < 0.97) & (z > 0.32)
strap = back & (z > 0.98) & (z < 1.36) & ((band(x - (z - 1.17) * 0.75, 0.022) > 0.5) | (band(x + (z - 1.17) * 0.75, 0.022) > 0.5))
shoulder_strap = (z > 1.3) & (z < 1.4) & ((np.abs(np.abs(x) - 0.1) < 0.022))
apron = (bib | panel | strap | shoulder_strap) & M
belt = band(z - 0.965, 0.022) * M
placket = front & (np.abs(x) < 0.007) & (z > 1.0) & (z < 1.385) & ~bib
buttons = front & (np.hypot(x * 1.0, ((z - 1.0) % 0.06) - 0.03) < 0.0055) & (z > 1.0) & (z < 1.38) & ~bib

col = np.where(apron[..., None], apron_col, cloth)
col = col * (1 - belt[..., None]) + belt_col * belt[..., None]
col = np.where(placket[..., None], col * 0.7, col)
col = np.where(buttons[..., None], np.array([0.5, 0.48, 0.42], np.float32), col)

# grime: climbs from the hem, gathers in tide marks, and darkens the apron where hands would be
grime = np.clip((0.55 - z) / 0.5, 0, 1) * 0.55
tide = np.clip((noise(0.25, 7) - 0.6) * 4, 0, 1) * 0.22
blotch = np.clip((noise(0.05, 11) - 0.66) * 4, 0, 1) * 0.22
handprints = apron & (np.clip((noise(0.05, 23) - 0.62) * 8, 0, 1) > 0.5)
dirt = np.clip(grime + tide + blotch + handprints * 0.3, 0, 0.85)
brown = np.array([0.16, 0.12, 0.08], np.float32)
col = col * (1 - dirt[..., None]) + brown * dirt[..., None] * 0.6
col = col * np.clip(0.75 + 0.25 * shade, 0.4, 1.4)

out = np.where(M[..., None], col, base)                       # texels outside the gown keep the bake (padding)
pixels = np.concatenate([np.clip(out, 0, 1), np.ones((H, W, 1), np.float32)], -1)
img.pixels[:] = pixels.ravel()
img.filepath_raw = str(OUT)
img.file_format = "PNG"
img.save()
print(f"[matron gown] {int(M.sum())} texels painted: apron {int(apron.sum())}, belt {int((belt > 0.5).sum())} -> {OUT}")
