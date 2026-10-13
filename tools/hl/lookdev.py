"""Look-development grades for the D-12 art-direction choice (research/16 section 6, docs/art-bible.md).

Takes a neutral Blender render and writes three candidate looks next to it:
  _A  Grounded Coastal Gothic Realism: neutral, natural contrast, a light vignette
  _B  Painterly Dread: Kuwahara paint filter, value discipline, limited palette
  _C  Analog Film Realism (1979): lifted blacks, warm highlights / cyan shadows, grain, halation, vignette
  _AC the owner's pick: A's realism with a light touch of C (subtle grain, split tone, halation)
These are post-process approximations of each direction; the real difference also lives in how assets are made.

    tools/lookdev reports/lookdev/corridor_base.png
"""
from __future__ import annotations

import sys
from pathlib import Path

import numpy as np
from PIL import Image

AMBER = np.array([0.91, 0.64, 0.24])
SEA_GLASS = np.array([0.50, 0.72, 0.69])


def load(path: Path) -> np.ndarray:
    img = Image.open(path)
    arr = np.asarray(img).astype(np.float32)
    return arr[..., :3] / (65535.0 if arr.max() > 255 else 255.0)


def save(arr: np.ndarray, path: Path) -> None:
    Image.fromarray((np.clip(arr, 0, 1) * 255 + 0.5).astype(np.uint8)).save(path)


def luma(a):
    return a @ np.array([0.2126, 0.7152, 0.0722])


def vignette(a, strength):
    h, w = a.shape[:2]
    y, x = np.mgrid[0:h, 0:w]
    r = np.hypot((x - w / 2) / (w / 2), (y - h / 2) / (h / 2)) / np.sqrt(2)
    return a * (1 - strength * r[..., None] ** 2)


def saturate(a, s):
    l = luma(a)[..., None]
    return l + (a - l) * s


def box_mean(x, r):
    """Mean over a (2r+1)^2 box via an integral image (edges clamped)."""
    p = np.pad(x, ((r + 1, r), (r + 1, r)) + ((0, 0),) * (x.ndim - 2), mode="edge")
    c = p.cumsum(0).cumsum(1)
    k = 2 * r + 1
    return (c[k:, k:] - c[:-k, k:] - c[k:, :-k] + c[:-k, :-k]) / (k * k)


def kuwahara(a, r=4):
    """Classic 4-quadrant Kuwahara: each pixel takes the mean colour of its least-varied quadrant."""
    l = luma(a)
    rr = max(1, r // 2)
    m, ml = box_mean(a, rr), box_mean(l, rr)
    v = box_mean(l * l, rr) - ml * ml
    means, varis = [], []
    for dy in (-rr, rr):
        for dx in (-rr, rr):
            means.append(np.roll(m, (dy, dx), axis=(0, 1)))
            varis.append(np.roll(v, (dy, dx), axis=(0, 1)))
    idx = np.argmin(np.stack(varis), axis=0)
    out = np.zeros_like(a)
    for i, mm in enumerate(means):
        out = np.where((idx == i)[..., None], mm, out)
    return out


def grade_a(a):
    out = saturate(a, 0.92)
    out = np.clip((out - 0.5) * 1.06 + 0.5, 0, 1)
    return vignette(out, 0.25)


def grade_b(a):
    paint = kuwahara(kuwahara(a, 5), 3)
    l = luma(paint)[..., None]
    # value discipline: pull values toward six bands (in a perceptual, square-root space) while keeping hue
    p = np.sqrt(np.clip(l, 0, 1))
    band = (np.round(p * 6) / 6) ** 2
    target = 0.45 * l + 0.55 * band
    out = paint * (target / np.maximum(l, 0.02))
    out = saturate(out, 0.7)
    # limited palette: shadows toward slate, lights toward bone and amber
    out = out + np.clip(0.12 - l, 0, 1) * (np.array([0.10, 0.12, 0.13]) - out) * 0.6
    out = out + np.clip(l - 0.45, 0, 1) * (AMBER - out) * 0.25
    out = np.clip(out * 1.1, 0, 1)
    return vignette(out, 0.3)


def grade_c(a, seed=1979):
    rng = np.random.default_rng(seed)
    out = saturate(a, 0.8)
    l = luma(out)[..., None]
    # split tone: cyan into the shadows, warm amber into the highlights
    shadow_w = np.clip(1 - l * 2.2, 0, 1)
    high_w = np.clip((l - 0.35) * 1.6, 0, 1)
    out = out + shadow_w * (SEA_GLASS - 0.5) * 0.10 + high_w * (AMBER - 0.5) * 0.12
    # halation: highlights bleed a red-orange glow
    hi = np.clip(l - 0.55, 0, 1) * np.array([1.0, 0.45, 0.2])
    glow = box_mean(box_mean(hi, 9), 9)
    out = out + glow * 0.9
    # faded film: blacks lifted to ~sRGB 12, whites rolled off
    out = 0.047 + out * (0.94 - 0.047)
    # fine grain, stronger in the mids
    grain = rng.normal(0, 1, out.shape[:2])[..., None]
    out = out + grain * 0.035 * (0.6 + 0.4 * np.sin(np.pi * np.clip(l, 0, 1)))
    # slight chromatic aberration at the edges (red out, blue in)
    h, w = out.shape[:2]
    out[..., 0] = np.asarray(Image.fromarray(out[..., 0].astype(np.float32), mode="F").resize((int(w * 1.003), int(h * 1.003)), Image.BILINEAR)
                             .crop((int(w * 0.0015), int(h * 0.0015), int(w * 0.0015) + w, int(h * 0.0015) + h)))
    return vignette(out, 0.32)


def grade_ac(a, seed=1979):
    """The owner's pick (2026-10-13): A's realism with a light touch of C's film."""
    rng = np.random.default_rng(seed)
    out = saturate(a, 0.9)
    l = luma(out)[..., None]
    out = out + np.clip(1 - l * 2.2, 0, 1) * (SEA_GLASS - 0.5) * 0.05 + np.clip((l - 0.35) * 1.6, 0, 1) * (AMBER - 0.5) * 0.06
    hi = np.clip(l - 0.6, 0, 1) * np.array([1.0, 0.5, 0.25])
    out = out + box_mean(box_mean(hi, 7), 7) * 0.4
    out = 0.02 + out * (0.97 - 0.02)
    out = out + rng.normal(0, 1, out.shape[:2])[..., None] * 0.015
    return vignette(out, 0.28)


def main(argv=None) -> int:
    argv = argv if argv is not None else sys.argv[1:]
    if not argv:
        print(__doc__)
        return 2
    for p in map(Path, argv):
        base = load(p)
        stem = p.stem.removesuffix("_base")
        for tag, fn in (("A_realism", grade_a), ("B_painterly", grade_b), ("C_film", grade_c), ("AC_chosen", grade_ac)):
            out = p.with_name(f"{stem}_{tag}.png")
            save(fn(base), out)
            print(f"lookdev: {out}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
