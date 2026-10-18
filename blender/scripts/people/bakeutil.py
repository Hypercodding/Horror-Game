"""Image helpers for the people's bakes (numpy only, no Blender types): UV rasterising with barycentric values, margin
dilation, a soft albedo floor, a box blur. Images are (h, w, c) float arrays with row 0 at the BOTTOM (Blender's
pixel order), UVs in 0..1.
"""
from __future__ import annotations

import numpy as np


def raster(tris_uv, size, values=None, out=None, cover=None):
    """Rasterise UV triangles (n, 3, 2) into a (size, size) mask; with `values` (n, 3, c) also interpolate them into
    `out` (size, size, c). Returns the coverage mask (bool). A pixel is in a triangle when its centre is; edges are
    shared, so neighbouring triangles leave no cracks."""
    tris = np.asarray(tris_uv, dtype=np.float64) * size
    mask = cover if cover is not None else np.zeros((size, size), bool)
    for t in range(len(tris)):
        a, b, c = tris[t]
        x0 = max(int(np.floor(min(a[0], b[0], c[0]))), 0)
        x1 = min(int(np.ceil(max(a[0], b[0], c[0]))), size - 1)
        y0 = max(int(np.floor(min(a[1], b[1], c[1]))), 0)
        y1 = min(int(np.ceil(max(a[1], b[1], c[1]))), size - 1)
        if x1 < x0 or y1 < y0:
            continue
        xs, ys = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        den = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if abs(den) < 1e-12:
            continue
        w0 = ((b[1] - c[1]) * (xs - c[0]) + (c[0] - b[0]) * (ys - c[1])) / den
        w1 = ((c[1] - a[1]) * (xs - c[0]) + (a[0] - c[0]) * (ys - c[1])) / den
        w2 = 1.0 - w0 - w1
        ins = (w0 >= -1e-6) & (w1 >= -1e-6) & (w2 >= -1e-6)
        if not ins.any():
            continue
        yy, xx = np.nonzero(ins)
        yy += y0
        xx += x0
        mask[yy, xx] = True
        if values is not None:
            v = np.asarray(values[t], dtype=np.float64)
            out[yy, xx] = w0[ins][:, None] * v[0] + w1[ins][:, None] * v[1] + w2[ins][:, None] * v[2]
    return mask


def dilate(img, mask, iters=8):
    """Grow the pixels under `mask` outward by `iters` pixels (each empty pixel takes the mean of its filled
    4-neighbours): the bake margin, so mip levels never pull in the background."""
    img = img.copy()
    m = mask.copy()
    for _ in range(iters):
        acc = np.zeros_like(img)
        n = np.zeros(m.shape, np.float32)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            mm = np.roll(m, (dy, dx), axis=(0, 1))
            acc += np.roll(img, (dy, dx), axis=(0, 1)) * mm[..., None]
            n += mm
        grow = (~m) & (n > 0)
        if not grow.any():
            break
        img[grow] = acc[grow] / n[grow][:, None]
        m = m | grow
    return img, m


def box_blur(a, r=1):
    """A (2r+1)^2 box blur of a 2-D array (edges clamped)."""
    out = np.zeros_like(a, dtype=np.float64)
    p = np.pad(a, r, mode="edge")
    k = 2 * r + 1
    for dy in range(k):
        for dx in range(k):
            out += p[dy:dy + a.shape[0], dx:dx + a.shape[1]]
    return out / (k * k)


def albedo_floor(rgb, floor=0.2):
    """A soft floor on sRGB albedo luminance: nothing reads as a black hole under the game's low light (PBR's darkest
    real fabric is about sRGB 30-50); colours keep their hue, values well above the floor barely move."""
    L = rgb @ np.array([0.2126, 0.7152, 0.0722])
    L2 = np.sqrt(L ** 2 + floor ** 2) - floor * 0.35
    L2 = np.maximum(L2, L)
    k = np.where(L > 1e-4, L2 / np.maximum(L, 1e-4), 1.0)
    out = rgb * k[..., None]
    grey = L <= 1e-4
    out[grey] = L2[grey][:, None]
    return np.clip(out, 0, 1)
