"""The Matron's veil alpha (own work): old gauze, torn. Used by game_bake.py; run alone to rewrite only the mask.

The first version cut the rips from blocky value noise (square holes with stair-step edges, read as broken pixels up
close) and kept the weave above the cutout everywhere. Now: smooth fractal noise (bilinear, several octaves) cuts
ragged rips; their edges fray into loose threads; the gauze thins to holes in places (alpha near the cutout, which
alpha-to-coverage turns into a soft see-through on MSAA tiers).

    blender -b blender/matron/matron_game.blend -P blender/scripts/matron/veil_mask.py -- --tex unity/Assets/Art/Monsters/Textures
"""
import sys
from pathlib import Path

import numpy as np


def smooth_noise(S, freqs, rng):
    yy, xx = np.mgrid[0:S, 0:S] / S
    out = np.zeros((S, S))
    for f in freqs:
        g = rng.random((f + 2, f + 2))
        x, y = xx * f, yy * f
        xi, yi = x.astype(int), y.astype(int)
        tx, ty = x - xi, y - yi
        tx, ty = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty)
        a = g[yi, xi] * (1 - tx) + g[yi, xi + 1] * tx
        b = g[yi + 1, xi] * (1 - tx) + g[yi + 1, xi + 1] * tx
        out += (a * (1 - ty) + b * ty) / f
    return out / sum(1.0 / f for f in freqs)


def island_depth(obj, S, steps=40):
    """Per texel: how many texels from the cloth's own border (capped at `steps`; 0 off the UVs). The veil
    is a crumpled cloth sim of thin triangles; its mesh border must never be the edge you see."""
    me = obj.data
    me.calc_loop_triangles()
    uv = np.array([d.uv[:] for d in me.uv_layers[0].data])
    cover = np.zeros((S, S), dtype=bool)
    yy, xx = np.mgrid[0:S, 0:S]
    px, py = (xx + 0.5) / S, (yy + 0.5) / S
    for t in me.loop_triangles:
        a, b, c = uv[list(t.loops)]
        x0, x1 = int(max(0, min(a[0], b[0], c[0]) * S - 1)), int(min(S, max(a[0], b[0], c[0]) * S + 2))
        y0, y1 = int(max(0, min(a[1], b[1], c[1]) * S - 1)), int(min(S, max(a[1], b[1], c[1]) * S + 2))
        if x1 <= x0 or y1 <= y0:
            continue
        X, Y = px[y0:y1, x0:x1], py[y0:y1, x0:x1]
        d = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if abs(d) < 1e-12:
            continue
        l1 = ((b[1] - c[1]) * (X - c[0]) + (c[0] - b[0]) * (Y - c[1])) / d
        l2 = ((c[1] - a[1]) * (X - c[0]) + (a[0] - c[0]) * (Y - c[1])) / d
        cover[y0:y1, x0:x1] |= (l1 >= -0.01) & (l2 >= -0.01) & (1 - l1 - l2 >= -0.01)
    # the cloth's real border (mesh boundary edges, not UV seams), drawn as lines in UV space
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(me)
    uvl = bm.loops.layers.uv.active
    border = np.zeros((S, S), dtype=bool)
    for e in bm.edges:
        if not e.is_boundary:
            continue
        lp = e.link_loops[0]
        p0, p1 = np.array(lp[uvl].uv), np.array(lp.link_loop_next[uvl].uv)
        n = int(np.linalg.norm(p1 - p0) * S * 2) + 2
        for t in np.linspace(0, 1, n):
            x, y = (p0 + (p1 - p0) * t) * S
            border[int(np.clip(y, 0, S - 1)), int(np.clip(x, 0, S - 1))] = True
    bm.free()
    # distance from the border (in texels, capped), by repeated dilation
    depth = np.full((S, S), float(steps))
    cur = border.copy()
    for k in range(steps):
        depth[cur & (depth > k)] = k
        n = cur.copy()
        n[1:, :] |= cur[:-1, :]
        n[:-1, :] |= cur[1:, :]
        n[:, 1:] |= cur[:, :-1]
        n[:, :-1] |= cur[:, 1:]
        cur = n
    depth[~cover] = 0.0
    return depth


def veil_mask(S=1024, seed=1979, depth=None):
    rng = np.random.default_rng(seed)
    yy, xx = np.mgrid[0:S, 0:S] / S
    rips = smooth_noise(S, (3, 6, 12, 24, 48), rng)
    fray = smooth_noise(S, (64, 128), rng)
    thin = smooth_noise(S, (5, 10, 20), rng)
    # threads along the warp: where a rip edge is near, only some threads survive (fraying)
    threads = (np.sin(xx * 2 * np.pi * 160 + 3 * fray) > 0.55).astype(float)
    r = rips + 0.06 * (fray - 0.5)
    hole = r > 0.70
    edge = (r > 0.64) & ~hole
    mask = 0.72 - 0.30 * np.clip((thin - 0.55) / 0.2, 0, 1)        # thin, worn gauze in patches
    mask = np.where(edge, 0.72 * threads, mask)
    mask = np.where(hole, 0.0, mask)
    if depth is not None:
        # the cloth's own border frays away: within ~3 % of an island's edge only loose threads, then nothing
        d = depth / 32.0 + 0.25 * (fray - 0.5)
        mask = np.where(d < 0.35, 0.0, np.where(d < 1.0, mask * threads, mask))
    return mask


if __name__ == "__main__":
    import bpy
    argv = sys.argv[sys.argv.index("--") + 1:]
    tex = Path(argv[argv.index("--tex") + 1])
    S = 1024
    src = next((o for o in bpy.data.objects if o.type == "MESH" and "Veil" in o.name and o.name.endswith("LOD0")), None) \
        or bpy.data.objects.get("GEO-Matron_veil")
    m = veil_mask(S, depth=island_depth(src, S) if src is not None else None)
    img = bpy.data.images.new("T_MatronVeil_Mask", S, S, alpha=False)
    img.colorspace_settings.name = "Non-Color"
    rgba = np.ones((S, S, 4), dtype=np.float32)
    rgba[..., 0] = rgba[..., 1] = rgba[..., 2] = m
    img.pixels = rgba.ravel()
    img.filepath_raw = str(tex / "T_MatronVeil_Mask.png")
    img.file_format = "PNG"
    img.save()
    print(f"[matron/veil_mask] {S} -> {tex}")
