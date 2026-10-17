"""Harrow Court's surface kit (Tomorrow's Files P6, research/31 sections 3 and 10): a 1964 council block, kept proud
and gone tired. CC0 photoscans from Poly Haven (licence in provenance/terms/), painted and aged by script (own edits).

Each set is written like the sanatorium kit (tools/hl/scans.py), into unity/Assets/Art/Environment/Harrow/:
    T_<Set>_A.png   albedo, the scan's ambient occlusion multiplied in
    T_<Set>_N.png   OpenGL normal (Unity's convention); chips and flaking add their own relief
    T_<Set>_MS.png  URP metallic (R) / smoothness (A)
WALL sets tile once per STOREY in V (3.0 m, the map's storey_height_m): HarrowMesh projects walls with V = world height
/ 3, so row heights in the texture are heights above each floor: the gloss dado, the rising damp, the kick scuffs and the
stains under the ceiling land at the same height on every level. U tiles every 3.0 m too.
FLOOR and TRIM sets tile in both directions at the size in SETS (metres; unity/Assets/Editor/Harrow/HarrowArt.cs reads it).

    tools/.venv/bin/python -m tools.hl.harrow_scans               # all sets (downloads cached in vendor_downloads/scans)
    tools/.venv/bin/python -m tools.hl.harrow_scans --sets HarrowLino --preview /tmp/sheet.jpg
"""
from __future__ import annotations

import argparse
import json
from pathlib import Path

import numpy as np
from PIL import Image

from tools.hl import scans as S

ROOT = S.ROOT
OUT = ROOT / "unity/Assets/Art/Environment/Harrow"
STOREY = 3.0

# set -> (poly haven id, px, tile size in metres (u, v), kind)
SETS = {
    "HarrowWallHall": ("plastered_wall_04", 2048, (3.0, 3.0), "wall"),        # corridors, stair, lobby: cream over a green gloss dado
    "HarrowWallFlat": ("decrepit_wallpaper", 2048, (3.0, 3.0), "wall"),       # flats' rooms: old wallpaper, damp blooms
    "HarrowWallWet": ("plastered_wall_04", 2048, (3.0, 3.0), "wall"),         # kitchens, bathrooms: gloss eau-de-nil, grease, mould
    "HarrowWallBare": ("concrete_wall_008", 1024, (3.0, 3.0), "wall"),        # basement and roof structures: limewashed block, damp
    "HarrowLino": ("linoleum_brown", 2048, (2.0, 2.0), "floor"),              # polished corridor and hall lino
    "HarrowTerrazzo": ("terrazzo_tiles", 2048, (2.0, 2.0), "floor"),          # lobby, stair landings
    "HarrowParquet": ("herringbone_parquet", 2048, (3.4, 3.4), "floor"),      # woodblock in the living rooms and bedrooms
    "HarrowKitchenLino": ("old_linoleum_flooring_01", 2048, (1.99, 1.99), "floor"),
    "HarrowStair": ("concrete_floor_worn_001", 1024, (3.0, 3.0), "floor"),    # stair treads, risers, soffits
    "HarrowRail": ("green_metal_rust", 1024, (1.0, 1.0), "trim"),             # painted steel: balusters, brackets, lift gate
    "HarrowGloss": ("wood_peeling_paint_weathered", 1024, (0.762, 0.762), "trim"),  # skirting, dado rail, architraves
    "HarrowBrick": ("red_brick_03", 1024, (1.0, 1.0), "floor"),               # the outside walls (soot and run-off by script)
}


def rgb(h: str) -> np.ndarray:
    """A hex colour as linear-ish albedo values (we stay in the PNG's sRGB space throughout, as scans.py does)."""
    return np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)], np.float32)


def ss(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


def lum(a: np.ndarray) -> np.ndarray:
    return a @ np.array([0.2126, 0.7152, 0.0722], np.float32)


def heights(px: int) -> np.ndarray:
    """Height above the floor (m) of every row; PNG row 0 is the top (V = 1)."""
    return ((1.0 - (np.arange(px, dtype=np.float32) + 0.5) / px) * STOREY)[:, None]


def paint(albedo: np.ndarray, colour, keep: float = 0.35) -> np.ndarray:
    """Paint over a scan: the paint colour carrying the scan's relative brightness (its texture), a little of the scan."""
    l = lum(albedo)[..., None]
    rel = np.clip(l / (l.mean() + 1e-4), 0.55, 1.45) ** 0.7
    return np.clip(np.asarray(colour, np.float32) * rel * (1 - keep) + albedo * keep * (np.asarray(colour).mean() / (albedo.mean() + 1e-4)), 0, 1)


def blot(px: int, scale: float, seed: int, thr: float, soft: float = 0.14, aniso=(1.0, 1.0)) -> np.ndarray:
    """A thresholded tileable noise mask (0..1)."""
    return ss(thr, thr + soft, S.periodic_noise(px, scale, seed, aniso=aniso))


def rim(mask: np.ndarray, width_px: int = 6) -> np.ndarray:
    """The tide line round a stain: where a blurred mask is half-way (water leaves its salts at the edge)."""
    k = max(1, width_px)
    blur = mask.copy()
    for ax in (0, 1):
        acc = np.zeros_like(blur)
        for s in range(-k, k + 1):
            acc += np.roll(blur, s, axis=ax)
        blur = acc / (2 * k + 1)
    return np.clip(1 - np.abs(blur - 0.5) * 4, 0, 1) * ss(0.05, 0.3, blur)


def relief(normal: np.ndarray, height: np.ndarray, strength: float) -> np.ndarray:
    """Adds the slopes of a height field (0..1, periodic) to an OpenGL normal map (0..1 encoded)."""
    gx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
    gy = (np.roll(height, 1, 0) - np.roll(height, -1, 0)) * strength     # +V is up the image
    n = normal * 2 - 1
    n[..., 0] -= gx
    n[..., 1] -= gy
    n /= np.linalg.norm(n, axis=-1, keepdims=True) + 1e-6
    return n * 0.5 + 0.5


# ------------------------------------------------------------------ walls (V = height in the storey)

def wall(name: str, a: np.ndarray, r: np.ndarray, n: np.ndarray, seed: int):
    px = a.shape[0]
    h = np.broadcast_to(heights(px), (px, px))
    big = S.periodic_noise(px, 0.14, seed)
    mid = S.periodic_noise(px, 0.035, seed + 1)
    fine = S.periodic_noise(px, 0.008, seed + 2)
    streak = S.periodic_noise(px, 0.01, seed + 3, aniso=(1.0, 14.0))     # long in V: run-down
    paint_h = np.zeros((px, px), np.float32)                            # paint layer height (for the normal relief)

    if name == "HarrowWallHall":
        upper = rgb("#BDAE8A")                      # magnolia gone to nicotine
        dado = rgb("#2C3A30")                       # municipal green gloss
        line = rgb("#3A2A1E")                       # the brown line painted along the dado's top
        top_dado = 1.2 + (fine - 0.5) * 0.004
        is_dado = (h < top_dado).astype(np.float32)
        col = paint(a, upper, 0.3) * (1 - is_dado[..., None]) + paint(a, dado, 0.12) * is_dado[..., None]
        band = ((h >= top_dado) & (h < top_dado + 0.018)).astype(np.float32)
        col = col * (1 - band[..., None]) + line * band[..., None]
        rough = 0.86 - 0.08 * fine
        rough = rough * (1 - is_dado) + (0.28 + 0.12 * mid) * is_dado
        # chips in the gloss where shoulders, trolleys and boots hit (the cream undercoat shows, then plaster)
        hit = ss(0.0, 0.05, h) * (1 - ss(0.45, 0.6, h)) * 0.8 + np.exp(-((h - 1.0) / 0.12) ** 2) * 0.6 + np.exp(-((h - top_dado) / 0.03) ** 2) * 0.8
        chip = blot(px, 0.006, seed + 4, 0.95 - hit * 0.08, 0.02) * is_dado
        under = paint(a, rgb("#4E5446"), 0.4)            # the older, paler green coat under the gloss
        col = col * (1 - chip[..., None]) + under * chip[..., None]
        rough = rough * (1 - chip) + 0.8 * chip
        paint_h += is_dado * (1 - chip) * 0.6
        # scuffs: dark rubber marks along the bottom of the dado
        scuff = blot(px, 0.004, seed + 5, 0.72, 0.04, aniso=(0.25, 1.0)) * ss(0.02, 0.06, h) * (1 - ss(0.25, 0.4, h))
        col = col * (1 - 0.55 * scuff[..., None])
        # hands along the wall at 0.9-1.5 m above the dado: a greasy grey band in the cream
        hands = S.periodic_noise(px, 0.02, seed + 6) * np.exp(-((h - 1.4) / 0.22) ** 2) * 0.12   # a faint grey band, no shapes
        col = col * (1 - hands[..., None] * 0.35)
        rough = rough - hands * 0.15
        damp_top = 0.38
    elif name == "HarrowWallWet":
        colour = rgb("#AEB8A0")                     # eau-de-nil gloss, kitchens and bathrooms
        col = paint(a, colour, 0.25)
        rough = 0.38 + 0.14 * mid
        # grease and steam: darker and yellower toward the ceiling, streaked down
        grease = ss(1.6, 2.6, h) * (0.45 + 0.55 * big) * 0.45 + ss(0.6, 0.85, streak) * ss(1.3, 2.4, h) * 0.3
        col = col * (1 - grease[..., None] * 0.35) + rgb("#7A6A3E") * grease[..., None] * 0.18
        rough = rough + grease * 0.25
        # black mould spotting in the top band and the lower corners' damp
        mould = blot(px, 0.003, seed + 7, 0.66, 0.05) * blot(px, 0.1, seed + 8, 0.55, 0.15) * ss(2.0, 2.55, h)
        col = col * (1 - mould[..., None] * 0.35)
        chip = blot(px, 0.005, seed + 4, 0.88, 0.02) * (0.4 + 0.6 * ss(0.0, 0.3, 1.2 - np.abs(h - 1.0)))
        col = col * (1 - chip[..., None]) + paint(a, rgb("#C9C2A8"), 0.5) * chip[..., None]
        rough = rough * (1 - chip) + 0.8 * chip
        paint_h += (1 - chip) * 0.5
        damp_top = 0.32
    elif name == "HarrowWallFlat":
        # the scan is old paper already: warm it toward a 1960s cream ground, keep its stains and seams
        col = S.desaturate(a, 0.35) * rgb("#E2D6B8") * 1.08
        rough = 0.82 + 0.1 * fine
        # paper lifting at the seams (every 0.53 m, a roll's width): a light edge and a shadow
        u = (np.arange(px, dtype=np.float32) + 0.5) / px * 3.0
        seam = np.exp(-(((u % 0.53) - 0.0) / 0.004) ** 2)[None, :] + np.exp(-(((u % 0.53) - 0.53) / 0.004) ** 2)[None, :]
        lift = seam * blot(px, 0.06, seed + 9, 0.6, 0.15)
        col = col * (1 - 0.25 * lift[..., None])
        paint_h += lift * 0.5
        # brown water stains with tide lines, blooming down from the ceiling and out of the corners
        bloom = blot(px, 0.12, seed + 10, 0.58 - 0.18 * ss(1.8, 2.6, h), 0.06) * ss(1.2, 2.5, h)
        col = col * (1 - bloom[..., None] * 0.1) + rgb("#8A6A3A") * (bloom * 0.06)[..., None]
        tide = rim(bloom, 9)
        col = col * (1 - tide[..., None] * 0.18)
        damp_top = 0.42
    else:                                           # HarrowWallBare: limewashed block, the basement and roof rooms
        col = paint(a, rgb("#A8A496"), 0.55)
        rough = np.clip(r * 0.6 + 0.35, 0, 1)
        lime = blot(px, 0.02, seed + 11, 0.62, 0.1)
        col = col * (1 - lime[..., None] * 0.1) + rgb("#5E5B50") * (lime * 0.08)[..., None]
        damp_top = 0.6

    # rising damp: a wavering tide mark, salt bloom inside it, darker wet plaster at the bottom
    edge = damp_top + (big - 0.5) * 0.22 + (mid - 0.5) * 0.05
    damp = 1 - ss(edge - 0.06, edge, h)
    tide = np.exp(-((h - edge) / 0.02) ** 2) * (0.3 + 0.4 * mid)
    salt = blot(px, 0.01, seed + 12, 0.68, 0.18) * damp * ss(0.05, 0.2, edge - h)
    col = col * (1 - damp[..., None] * 0.15) * (1 - tide[..., None] * 0.25)
    col = col + rgb("#5A4426") * (tide * 0.06)[..., None] + rgb("#E6E2D6") * (salt * 0.1)[..., None]
    rough = rough * (1 - damp) + (rough * 0.85 + 0.15) * damp
    paint_h -= salt * 0.4                            # paint blistered off by the salts
    # dust and soot under the ceiling (2.45-2.75 m) and dirt run-down below it
    soot = ss(2.35, 2.7, h) * (0.4 + 0.6 * big) * 0.25 + ss(0.62, 0.8, streak) * ss(1.5, 2.6, h) * 0.12
    col = col * (1 - soot[..., None] * 0.4)
    n = relief(n, np.clip(paint_h, -1, 1), 2.0)
    return np.clip(col, 0, 1), np.clip(rough, 0.04, 1), n


# ------------------------------------------------------------------ floors and trims

def floor(name: str, a: np.ndarray, r: np.ndarray, n: np.ndarray, seed: int):
    px = a.shape[0]
    big = S.periodic_noise(px, 0.14, seed)[..., None]
    mid = S.periodic_noise(px, 0.035, seed + 1)[..., None]
    if name == "HarrowLino":
        # oxblood-brown lino, buffed every Friday: deep gloss in the clean, grey traffic haze and heel marks
        a = S.desaturate(a, 0.35) * rgb("#8E6250") / max(lum(a).mean(), 1e-3) * 0.7
        haze = np.clip((big - 0.45) * 1.8, 0, 1) * 0.5
        a = a * (1 - haze * 0.25) + rgb("#6E6458") * a.mean() * haze * 0.3
        heel = blot(px, 0.003, seed + 3, 0.75, 0.03, aniso=(1.0, 0.3))[..., None]
        a = a * (1 - heel * 0.6)
        burn = blot(px, 0.0015, seed + 4, 0.86, 0.02)[..., None]
        a = a * (1 - burn * 0.7)
        r = np.clip(0.18 + haze[..., 0] * 0.35 + heel[..., 0] * 0.3 + (r - r.mean()) * 0.5, 0.06, 1)
    elif name == "HarrowTerrazzo":
        a = S.desaturate(a, 0.15) * 0.92
        grime = np.clip((big - 0.5) * 1.0, 0, 1) * 0.18
        a = a * (1 - grime) + S.GRIME * a.mean() * 1.3 * grime
        wet = blot(px, 0.2, seed + 2, 0.66, 0.2)
        a = a * (1 - 0.05 * wet[..., None])
        r = np.clip(r * 0.7 - wet * 0.12 + grime[..., 0] * 0.2, 0.05, 1)
    elif name == "HarrowParquet":
        # varnish worn grey where feet go, dust in the joints, a dark water ring where a plant stood
        a = S.desaturate(a, 0.5) * rgb("#A08262") / max(a.mean(0).mean(0).mean() * 2.2, 1e-3) * 0.85
        worn = np.clip((big - 0.45) * 1.2, 0, 1) * 0.35
        a = a * (1 - worn * 0.35) + rgb("#7A7266") * a.mean() * worn * 0.4
        ring = rim(blot(px, 0.06, seed + 5, 0.8, 0.02), 4)[..., None]
        a = a * (1 - ring * 0.4)
        r = np.clip(0.42 + worn[..., 0] * 0.4 + (r - r.mean()) * 0.6, 0.15, 1)
    elif name == "HarrowKitchenLino":
        # marbled sheet vinyl, terracotta and cream; burnt by a pan in front of the cooker, greasy round the edges
        a = S.tint(a, (0.66, 0.42, 0.30), 0.85) * 0.92
        a = S.desaturate(a, 0.2)
        dirt = np.clip((big - 0.5) * 1.0, 0, 1) * 0.2 + np.clip((mid - 0.6) * 1.5, 0, 1) * 0.1
        a = a * (1 - dirt) + S.GRIME * a.mean() * 1.3 * dirt
        r = np.clip(r * 0.8 + dirt[..., 0] * 0.2, 0.08, 1)
    elif name == "HarrowStair":
        # cast concrete, sealed once: shiny down the walking line, dusty at the sides (the sides are the tiled ends)
        a = S.desaturate(a, 0.3) * 0.88
        stain = blot(px, 0.12, seed + 6, 0.62, 0.12)[..., None]
        a = a * (1 - stain * 0.08)
        r = np.clip(r * 0.85 + 0.1, 0.1, 1)
    elif name == "HarrowBrick":
        # soot from the port's chimneys, white lime run-off under the floor bands
        a = S.desaturate(a, 0.15) * 0.82
        soot = np.clip((big - 0.45) * 1.6, 0, 1) * 0.35
        a = a * (1 - soot)
        lime = blot(px, 0.01, seed + 7, 0.72, 0.1, aniso=(1.0, 10.0))[..., None]
        a = a * (1 - lime * 0.2) + rgb("#CFCBBE") * lime * 0.15
    return np.clip(a, 0, 1), np.clip(r, 0.04, 1), n


def trim(name: str, a: np.ndarray, r: np.ndarray, n: np.ndarray, seed: int):
    px = a.shape[0]
    if name == "HarrowRail":
        # municipal gloss over steel: a darker bottle green, the scan's rust breaking through where hands go
        a = S.tint(a, (0.16, 0.25, 0.2), 0.55) * 0.75
        r = np.clip(r * 0.8, 0.12, 1)
    elif name == "HarrowGloss":
        # skirting and architrave gloss: dark brown over the scan's peeling layers (they show as the cream underneath)
        l = lum(a)[..., None]
        top = l < np.quantile(l, 0.62)
        a = np.where(top, rgb("#3B2A20") * (0.75 + 0.5 * l / (l.mean() + 1e-3)), S.desaturate(a, 0.5) * rgb("#D8CBA8") * 1.1)
        r = np.where(top[..., 0], 0.3 + r * 0.2, r)
    return np.clip(a, 0, 1), np.clip(r, 0.04, 1), n


# ------------------------------------------------------------------ build

def build(name: str, out: Path):
    asset, px, size, kind = SETS[name]
    maps, meta = S.fetch_ph(asset, "2k")
    urls = sorted({u for _, u in maps.values()})
    a = S.load(maps["diff"][0], px)
    r = S.load(maps["rough"][0], px, "L")
    n = S.load(maps["nor"][0], px)
    seed = sum(map(ord, name))
    if kind == "wall":
        a, r, n = wall(name, a, r, n, seed)
    elif kind == "floor":
        a, r, n = floor(name, a, r, n, seed)
    else:
        a, r, n = trim(name, a, r, n, seed)
    if "ao" in maps:
        ao = S.load(maps["ao"][0], px, "L")[..., None]
        a = a * (0.4 + 0.6 * ao)
    out.mkdir(parents=True, exist_ok=True)
    S.save(a, out / f"T_{name}_A.png")
    S.save(n, out / f"T_{name}_N.png")
    ms = np.zeros((px, px, 4), np.float32)
    ms[..., 3] = 1.0 - r
    S.save(ms, out / f"T_{name}_MS.png", "RGBA")
    note = (f"from {asset}: resized to {px} for a {size[0]:.2f} x {size[1]:.2f} m tile, AO multiplied into albedo; painted and aged by "
            f"script for Harrow Court ({kind}: " + {"wall": "paint colours, dado, chips, rising damp, stains by height in the storey",
                                                   "floor": "recolour, wear, grime, stains", "trim": "repaint, wear"}[kind] + ")")
    if out.resolve() == OUT.resolve():              # provenance only for what ships (a scratch --out is a preview)
        for m in ("A", "N", "MS"):
            p = out / f"T_{name}_{m}.png"
            S.provenance(p.stem, p, "ph", asset, meta, urls, note)
    print(f"[harrow_scans] {name:18s} <- ph:{asset:30s} {px}px  tile {size[0]:.2f} x {size[1]:.2f} m (scan {meta['size_m'][0]:.2f} m)")


def preview(names, path: Path, out: Path):
    """A contact sheet: each set's albedo (2 x 2 tiles to show the seams) beside its smoothness."""
    tiles = []
    for nme in names:
        A = Image.open(out / f"T_{nme}_A.png").convert("RGB").resize((256, 256))
        MS = Image.open(out / f"T_{nme}_MS.png").getchannel("A").convert("RGB").resize((256, 256))
        t = Image.new("RGB", (768, 512))
        for i in range(2):
            for j in range(2):
                t.paste(A, (i * 256, j * 256))
        t.paste(MS, (512, 0))
        tiles.append(t)
    sheet = Image.new("RGB", (768 * 2, 512 * ((len(tiles) + 1) // 2)))
    for k, t in enumerate(tiles):
        sheet.paste(t, ((k % 2) * 768, (k // 2) * 512))
    sheet.save(path, quality=88)
    print(f"[harrow_scans] preview -> {path}")


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", default=str(OUT))
    ap.add_argument("--sets", nargs="*")
    ap.add_argument("--preview")
    ap.add_argument("--sizes-json", help="write {set: [u, v]} tile sizes (metres) for HarrowArt.cs")
    a = ap.parse_args(argv)
    out = Path(a.out) if Path(a.out).is_absolute() else (ROOT / a.out)
    names = a.sets or list(SETS)
    for nme in names:
        if nme not in SETS:
            ap.error(f"unknown set {nme}; known: {', '.join(SETS)}")
        build(nme, out)
    if a.preview:
        preview(names, Path(a.preview), out)
    if a.sizes_json:
        Path(a.sizes_json).write_text(json.dumps({k: list(v[2]) for k, v in SETS.items()}, indent=1))


if __name__ == "__main__":
    main()
