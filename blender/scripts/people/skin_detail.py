"""The people's shared skin detail normal map (own work, procedural, no photo source): T_People_SkinDetail_N.png, a
512 px seamless tile of pores (small soft pits, a few larger), the fine crosshatch of skin lines and a faint
irregular relief. Unity's URP Lit puts it on every person's body material as the detail normal (PeopleSetup), masked
by T_<Tag>_Body_Mask (skin 1, lips half, eyes and the mouth's inside 0), tiled so one tile covers ~2 cm of face: pores
up close that a 2048 atlas cannot hold.

    tools/.venv/bin/python blender/scripts/people/skin_detail.py blender/people/out/textures
"""
from __future__ import annotations

import sys
from pathlib import Path

import numpy as np
from PIL import Image

S = 512


def tile_noise(rng, cells, octaves=3):
    """Seamless value noise (bicubic-ish via FFT low-pass of white noise)."""
    out = np.zeros((S, S))
    amp = 1.0
    for o in range(octaves):
        n = rng.standard_normal((S, S))
        f = np.fft.fft2(n)
        fy = np.fft.fftfreq(S)[:, None]
        fx = np.fft.fftfreq(S)[None, :]
        r = np.sqrt(fx ** 2 + fy ** 2) * S / (cells * 2 ** o)
        f *= np.exp(-r ** 2)
        out += amp * np.real(np.fft.ifft2(f))
        amp *= 0.5
    return out / np.abs(out).max()


def pores(rng, n, r0, r1, depth):
    h = np.zeros((S, S))
    yy, xx = np.mgrid[0:S, 0:S]
    for _ in range(n):
        cx, cy = rng.uniform(0, S, 2)
        r = rng.uniform(r0, r1)
        dx = (xx - cx + S / 2) % S - S / 2
        dy = (yy - cy + S / 2) % S - S / 2
        sel = (np.abs(dx) < 3 * r) & (np.abs(dy) < 3 * r)
        h[sel] -= depth * rng.uniform(0.6, 1.0) * np.exp(-(dx[sel] ** 2 + dy[sel] ** 2) / (r * r))
    return h


def main(out_dir: Path):
    rng = np.random.default_rng(1975)
    h = pores(rng, 2600, 1.2, 2.2, 1.0) + pores(rng, 260, 2.5, 3.6, 1.2)
    # skin lines: two families of fine creases at ~60 deg, broken up
    yy, xx = np.mgrid[0:S, 0:S] / S * 2 * np.pi
    warp = tile_noise(rng, 6) * 0.6
    l1 = np.abs(np.sin(xx * 23 + yy * 13 + warp * 3))
    l2 = np.abs(np.sin(xx * -11 + yy * 27 + warp * 3 + 1.3))
    lines = (np.exp(-(l1 / 0.08) ** 2) + np.exp(-(l2 / 0.08) ** 2)) * (0.5 + 0.5 * tile_noise(rng, 10))
    h -= 0.35 * np.clip(lines, 0, 1)
    h += 0.5 * tile_noise(rng, 24, 2)
    h -= h.mean()
    # normals (wrapped finite differences), strength chosen so the steepest pores tilt ~35 deg
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.5
    gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.5
    k = 0.7 / max(np.abs(gx).max(), np.abs(gy).max())
    n = np.dstack([-gx * k, gy * k, np.ones_like(h)])            # image rows go down: +y up in tangent space
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    rgb = ((n * 0.5 + 0.5) * 255).round().astype(np.uint8)
    out_dir.mkdir(parents=True, exist_ok=True)
    Image.fromarray(rgb, "RGB").save(out_dir / "T_People_SkinDetail_N.png")
    print(f"[people/skin_detail] -> {out_dir / 'T_People_SkinDetail_N.png'}")


if __name__ == "__main__":
    main(Path(sys.argv[1] if len(sys.argv) > 1 else "blender/people/out/textures"))
