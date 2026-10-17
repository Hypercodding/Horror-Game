"""The street outside Harrow Court (owner audit 2026-10-17: "no outside world"): one facade atlas for the buildings seen from
the windows, the roof and the street door, drawn by script over the block's own brick scan (T_HarrowBrick, Poly Haven
red_brick_03, CC0). HarrowFixtures.Outside (Unity editor) builds the boxes and maps each face to a region of it.

    T_HarrowFacade_A.png   albedo (2048 x 2048)
    T_HarrowFacade_N.png   OpenGL normal (the brick's, flattened on glass and paint)
    T_HarrowFacade_MS.png  metallic R / smoothness A (glass glossy, brick matt)
    T_HarrowFacade_E.png   emission: the windows lit at night (warm tungsten through curtains), black elsewhere

Regions (UV, v up; FACADE_REGIONS below is the one table HarrowFixtures copies):
    flats    u 0-1, v 0.5-1: a 1960s council slab, 4 bays x 2 storeys, bay 3.2 m, storey 2.8 m (12.8 x 5.6 m):
             a concrete floor band, brick, a wide steel-framed window per bay with curtains or nets, a concrete sill
    terrace  u 0-1, v 0-0.5: two Victorian terraced houses, 5.0 m each, 6.0 m to the gutter (10 x 6 m): a door with a
             fanlight, a canted bay painted flat, two sashes upstairs, stone lintels and sills, a string course

    tools/.venv/bin/python -m tools.hl.harrow_backdrop
"""
from __future__ import annotations

import datetime
import hashlib
import json
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "unity/Assets/Art/Environment/Harrow"
OUT = ROOT / "unity/Assets/Art/Environment/Harrow"
PROV = ROOT / "provenance/assets.jsonl"
PX = 2048

FACADE_REGIONS = {"flats": (0.0, 0.5, 1.0, 1.0, 12.8, 5.6), "terrace": (0.0, 0.0, 1.0, 0.5, 10.0, 6.0)}


def rgb(h):
    return np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)], np.float32)


def load(name, mode="RGB"):
    return np.asarray(Image.open(SRC / name).convert(mode), np.float32) / 255.0


def tile(img, w_px, h_px, per_m_x, per_m_y, src_m=1.0):
    """The 1 m brick tile resampled to the region's texel density and repeated over w x h pixels."""
    tx, ty = max(4, int(round(per_m_x * src_m))), max(4, int(round(per_m_y * src_m)))
    t = np.asarray(Image.fromarray((img * 255).astype(np.uint8)).resize((tx, ty), Image.LANCZOS), np.float32) / 255
    reps = (h_px // ty + 1, w_px // tx + 1) + ((1,) if t.ndim == 3 else ())
    return np.tile(t, reps)[:h_px, :w_px]


def rect(mask_shape, ppm_x, ppm_y, x0, z0, x1, z1, origin=(0, 0)):
    """A boolean mask of a rectangle given in metres (x right, z up) inside a region of mask_shape pixels."""
    h, w = mask_shape
    ox, oz = origin
    c0, c1 = int(round((x0 + ox) * ppm_x)), int(round((x1 + ox) * ppm_x))
    r1, r0 = h - int(round((z0 + oz) * ppm_y)), h - int(round((z1 + oz) * ppm_y))
    m = np.zeros(mask_shape, bool)
    m[max(0, r0):max(0, r1), max(0, c0):max(0, c1)] = True
    return m


def window(A, R, E, ppm, x0, z0, x1, z1, rng, lit, frame="#D9D5C9", mull=True, sash=False):
    """Paints one window: frame, glass with a sky reflection, curtains or nets, the lit interior (E)."""
    sh = A.shape[:2]
    px, py = ppm
    f = 0.06
    outer = rect(sh, px, py, x0, z0, x1, z1)
    inner = rect(sh, px, py, x0 + f, z0 + f, x1 - f, z1 - f)
    A[outer] = rgb(frame)
    R[outer] = 0.35
    rows = np.where(inner.any(1))[0]
    cols = np.where(inner.any(0))[0]
    if len(rows) == 0 or len(cols) == 0:
        return
    r0, r1, c0, c1 = rows[0], rows[-1] + 1, cols[0], cols[-1] + 1
    hh, ww = r1 - r0, c1 - c0
    t = np.linspace(0, 1, hh)[:, None]
    glass = rgb("#5E6874") * (1 - t[..., None]) * 0.9 + rgb("#20262C") * t[..., None]
    glass = np.broadcast_to(glass, (hh, ww, 3)).copy()
    glass *= (0.85 + 0.3 * rng.random())
    kind = rng.choice(["nets", "curtains", "open", "nets", "curtains", "blind"])
    cur = rgb(rng.choice(["#A4532A", "#6E6A32", "#7C2622", "#34503A", "#B3862E", "#25344E", "#8E7A5A"]))
    cover = np.zeros((hh, ww), np.float32)
    colour = np.broadcast_to(cur, (hh, ww, 3)).copy()
    xx = np.linspace(0, 1, ww)[None, :]
    if kind == "nets":
        cover[:] = 0.75
        colour[:] = rgb("#D4D0C2")
        colour *= (0.92 + 0.08 * np.sin(xx * ww * 0.9))[..., None]
    elif kind == "curtains":
        gap = 0.15 + 0.5 * rng.random()
        cover[:] = ((xx < (1 - gap) / 2) | (xx > (1 + gap) / 2)).astype(np.float32)
        colour *= (0.8 + 0.2 * np.sin(xx * ww * 0.6))[..., None]
    elif kind == "blind":
        cover[: int(hh * (0.3 + 0.4 * rng.random())), :] = 1.0
        colour[:] = rgb("#C9B98E")
    lit_col = np.broadcast_to(rgb("#E8A458"), (hh, ww, 3)) * (0.75 + 0.25 * t[..., None])
    a = glass * (1 - cover[..., None]) + colour * cover[..., None]
    A[r0:r1, c0:c1] = a
    R[r0:r1, c0:c1] = 0.06 * (1 - cover) + 0.85 * cover
    if lit:
        e = lit_col * (1 - cover[..., None]) * 0.9 + colour * rgb("#FFD8A0") * cover[..., None] * (0.85 if kind == "nets" else 1.4)
        E[r0:r1, c0:c1] = np.clip(e, 0, 1)
    # glazing bars: a mullion and a transom (steel casements), or a sash's meeting rail
    if mull:
        cm = c0 + ww // 2
        A[r0:r1, cm - 2:cm + 2] = rgb(frame)
        E[r0:r1, cm - 2:cm + 2] = 0
        rt = r0 + int(hh * (0.5 if sash else 0.25))
        A[rt - 2:rt + 2, c0:c1] = rgb(frame)
        E[rt - 2:rt + 2, c0:c1] = 0


def flats(brick, brick_n, brick_r, rng):
    W, H = 12.8, 5.6
    w, h = PX, PX // 2
    ppm = (w / W, h / H)
    A = tile(brick, w, h, *ppm)
    N = tile(brick_n, w, h, *ppm)
    R = tile(brick_r, w, h, *ppm)
    A *= np.array([0.95, 0.9, 0.88], np.float32) * 0.92
    E = np.zeros_like(A)
    for s in range(2):
        z = s * 2.8
        band = rect((h, w), *ppm, 0.0, z, W, z + 0.28)
        A[band] = rgb("#A29E94") * (0.95 + 0.05 * rng.random())
        N[band] = (0.5, 0.5, 1.0)
        R[band] = 0.85
        for b in range(4):
            x = b * 3.2
            sill = rect((h, w), *ppm, x + 0.5, z + 0.88, x + 2.7, z + 0.95)
            A[sill] = rgb("#B5B0A4")
            N[sill] = (0.5, 0.5, 1.0)
            window(A, R, E, ppm, x + 0.6, z + 0.95, x + 2.6, z + 2.4, rng, lit=rng.random() < 0.45, frame="#C8C6BC")
            win = rect((h, w), *ppm, x + 0.6, z + 0.95, x + 2.6, z + 2.4)
            N[win] = (0.5, 0.5, 1.0)
    # rain streaks down from the sills, soot under the bands
    streak = rng.random((1, w)).astype(np.float32)
    A *= (1 - 0.12 * (streak > 0.93))[..., None]
    return A, N, R, E


def terrace(brick, brick_n, brick_r, rng):
    W, H = 10.0, 6.0
    w, h = PX, PX // 2
    ppm = (w / W, h / H)
    A = tile(brick, w, h, *ppm) * np.array([0.82, 0.74, 0.7], np.float32)            # older, sootier brick
    N = tile(brick_n, w, h, *ppm)
    R = tile(brick_r, w, h, *ppm)
    E = np.zeros_like(A)
    stone = rgb("#BDB4A0")
    for k in range(2):
        x = k * 5.0
        door_c = rgb(rng.choice(["#2F4A3A", "#5A1E1A", "#2A3550", "#3A3A36"]))
        for (x0, z0, x1, z1, c) in ((x + 0.5, 0.0, x + 1.45, 2.15, None),):
            d = rect((h, w), *ppm, x0, z0, x1, z1)
            A[d] = door_c
            N[d] = (0.5, 0.5, 1.0)
            R[d] = 0.4
            for (px0, pz0, px1, pz1) in ((x0 + 0.12, 1.15, x1 - 0.12, 1.95), (x0 + 0.12, 0.2, x1 - 0.12, 1.0)):
                p = rect((h, w), *ppm, px0, pz0, px1, pz1)
                A[p] = door_c * 0.8
        window(A, R, E, ppm, x + 0.5, 2.2, x + 1.45, 2.55, rng, lit=rng.random() < 0.4, mull=False)          # fanlight
        lint = rect((h, w), *ppm, x + 0.4, 2.55, x + 1.55, 2.75)
        A[lint] = stone
        # the ground-floor bay (seen flat), upstairs two sashes; stone lintels and sills; a string course
        bay = rect((h, w), *ppm, x + 2.0, 0.0, x + 4.6, 0.6)
        A[bay] = stone * 0.85
        window(A, R, E, ppm, x + 2.1, 0.6, x + 4.5, 2.5, rng, lit=rng.random() < 0.35, frame="#E0DCD0", sash=True)
        A[rect((h, w), *ppm, x + 2.0, 2.5, x + 4.6, 2.75)] = stone
        for (sx0, sx1) in ((x + 0.6, x + 1.6), (x + 2.9, x + 4.1)):
            window(A, R, E, ppm, sx0, 3.6, sx1, 5.2, rng, lit=rng.random() < 0.3, frame="#E0DCD0", sash=True)
            A[rect((h, w), *ppm, sx0 - 0.08, 3.5, sx1 + 0.08, 3.6)] = stone
            A[rect((h, w), *ppm, sx0 - 0.08, 5.2, sx1 + 0.08, 5.38)] = stone
        dp = rect((h, w), *ppm, x + 4.93, 0.0, x + 5.0, 5.9)
        A[dp] = rgb("#1E1E1C")
    A[rect((h, w), *ppm, 0.0, 3.15, W, 3.3)] = stone * 0.9
    A[rect((h, w), *ppm, 0.0, 5.85, W, 6.0)] = rgb("#202020")                       # the gutter
    return A, N, R, E


def main():
    rng = np.random.default_rng(1964)
    brick = load("T_HarrowBrick_A.png")
    brick_n = load("T_HarrowBrick_N.png")
    brick_r = 1.0 - load("T_HarrowBrick_MS.png", "RGBA")[..., 3]
    fA, fN, fR, fE = flats(brick, brick_n, brick_r, rng)
    tA, tN, tR, tE = terrace(brick, brick_n, brick_r, rng)
    A = np.concatenate([fA, tA], 0)
    N = np.concatenate([fN, tN], 0)
    R = np.concatenate([fR, tR], 0)
    E = np.concatenate([fE, tE], 0)
    MS = np.zeros((PX, PX, 4), np.float32)
    MS[..., 3] = 1.0 - np.clip(R, 0.04, 1)
    files = {}
    for suffix, arr, mode in (("A", A, "RGB"), ("N", N, "RGB"), ("MS", MS, "RGBA"), ("E", E, "RGB")):
        p = OUT / f"T_HarrowFacade_{suffix}.png"
        Image.fromarray((np.clip(arr, 0, 1) * 255 + 0.5).astype(np.uint8), mode).save(p)
        files[suffix] = p
        print(f"[harrow_backdrop] {p.name}")
    rows = [json.loads(l) for l in PROV.read_text().splitlines() if l.strip()]
    for p in files.values():
        rel = str(p.relative_to(ROOT / "unity"))
        rows = [r for r in rows if r.get("path") != rel]
        rows.append({"asset": p.stem, "path": rel, "date": datetime.date.today().isoformat(),
                     "tool": "tools/hl/harrow_backdrop.py (numpy/PIL, drawn by script)", "plan": "n/a",
                     "licence": "own work over CC0 1.0 Poly Haven red_brick_03 (via T_HarrowBrick; provenance/terms/PolyHaven_CC0.txt)",
                     "prompt": "none (no AI generation)",
                     "human_edits": "facade atlas for the street backdrop: windows, curtains, bands, doors, lintels and the night-lit windows painted by script over the block's brick scan",
                     "sha256": hashlib.sha256(p.read_bytes()).hexdigest()})
    PROV.write_text("".join(json.dumps(r) + "\n" for r in rows))


if __name__ == "__main__":
    main()
