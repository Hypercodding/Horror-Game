"""Each Harrow Court household's own fabrics (owner audit 2026-10-17: "flats are clones"): colour variants of the kit's
baked fabric atlases, recoloured by script so every flat can hang its own curtains, lay its own rug and plump its own
cushions on the same meshes (HarrowFixtures.Identity swaps the material per household; HarrowFixtures.EnsureMaterials
makes M_<base>_<variant> from these).

The atlases are own work (T_HwCurtain, T_HwRug: Blender bakes of procedural shading) or Poly Haven CC0 (T_PhCushion).
Each pixel is sorted into the print's inks by hue, saturation and value (soft weights, so edges stay anti-aliased) and
each ink is replaced by the variant's colour carrying the pixel's own shading (its luminance against the ink's mean):
the folds, the weave and the bake's occlusion survive, only the dye changes.

    tools/.venv/bin/python -m tools.hl.harrow_variants            # all variants + provenance
    tools/.venv/bin/python -m tools.hl.harrow_variants --preview /tmp/v.jpg
"""
from __future__ import annotations

import argparse
from pathlib import Path

import numpy as np
from PIL import Image

from tools.hl import harrow_dressing as D

PROPS = D.HARROW / "Props"
OUT = D.HARROW / "Variants"


def hsv(rgb: np.ndarray):
    """Vectorised RGB (0..1) -> hue (degrees), saturation, value."""
    mx, mn = rgb.max(-1), rgb.min(-1)
    d = mx - mn + 1e-6
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    h = np.where(mx == r, (g - b) / d % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60.0
    s = np.where(mx > 1e-4, (mx - mn) / (mx + 1e-6), 0)
    return h, s, mx


def ss(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


def lum(a):
    return a @ np.array([0.2126, 0.7152, 0.0722], np.float32)


def recolour(a: np.ndarray, weights: dict[str, np.ndarray], colours: dict[str, str | None]) -> np.ndarray:
    """Replaces each ink (a soft weight map) by its new colour, carrying the pixel's shading; None keeps the ink."""
    out = a.copy()
    total = sum(weights.values())
    total = np.maximum(total, 1e-6)
    l = lum(a)
    new = np.zeros_like(a)
    keep = np.zeros(a.shape[:2], np.float32)
    for k, w in weights.items():
        wn = w / total
        c = colours.get(k)
        if c is None:
            keep += wn
            continue
        ref = float((l * w).sum() / max(w.sum(), 1e-6))
        shade = np.clip(l / max(ref, 1e-3), 0.55, 1.45)[..., None]
        new += wn[..., None] * D.rgb(c) * shade
    covered = np.clip(total, 0, 1)
    out = a * (1 - covered[..., None]) + covered[..., None] * (new + a * keep[..., None])
    return np.clip(out, 0, 1)


def curtain_inks(a):
    """The curtain print (props.py curtain: burnt-orange ground, mustard motif, brown dot; cream lining)."""
    h, s, v = hsv(a)
    lining = 1 - ss(0.18, 0.3, s)
    dark = (1 - lining) * (1 - ss(0.32, 0.45, v))
    motif = (1 - lining) * (1 - dark) * ss(27.0, 33.0, h) * (1 - ss(65.0, 75.0, h))
    ground = (1 - lining) * (1 - dark) * (1 - motif)
    return {"lining": lining, "ground": ground, "motif": motif, "dark": dark}


def rug_inks(a):
    """The rug (props.py rug: terracotta field, cream and plum-navy borders, a mustard medallion, a cream fringe).
    Cream and mustard share a hue (about 38 degrees): saturation tells them apart."""
    h, s, v = hsv(a)
    yellowish = ss(26.0, 31.0, h) * (1 - ss(50.0, 60.0, h))
    cream = np.maximum(1 - ss(0.2, 0.3, s), yellowish * (1 - ss(0.44, 0.52, s)) * ss(0.6, 0.66, v))
    rest = 1 - cream
    cool = rest * ss(255.0, 270.0, h)                                   # the plum-navy border
    medallion = rest * (1 - cool) * yellowish * ss(0.48, 0.56, s)
    field = rest * (1 - cool) * (1 - medallion)
    return {"cream": cream, "field": field, "medallion": medallion, "border": cool}


def cushion_inks(a):
    """The scanned cushion's zigzag (red-orange, orange, mustard, brown, cream)."""
    h, s, v = hsv(a)
    cream = 1 - ss(0.25, 0.4, s)
    rest = 1 - cream
    dark = rest * (1 - ss(0.22, 0.36, v))
    yellow = rest * (1 - dark) * ss(30.0, 38.0, h) * (1 - ss(70.0, 80.0, h))
    red = rest * (1 - dark) * (1 - yellow) * (1 - ss(12.0, 20.0, h % 360))
    orange = rest * (1 - dark) * (1 - yellow) * (1 - red)
    return {"cream": cream, "dark": dark, "yellow": yellow, "red": red, "orange": orange}


# variant -> new colour per ink (None: keep the kit's)
CURTAINS = {
    "Avocado": {"lining": None, "ground": "#6E7438", "motif": "#D8CDA0", "dark": "#4A3A22"},
    "Brown": {"lining": None, "ground": "#5C3E28", "motif": "#C8A050", "dark": "#2E2016"},
    "Blue": {"lining": None, "ground": "#41606E", "motif": "#D9D4C2", "dark": "#22323C"},
    "Mustard": {"lining": None, "ground": "#B3862A", "motif": "#5E3E22", "dark": "#3A2614"},
}
RUGS = {
    "Green": {"cream": None, "field": "#5C6B3C", "medallion": "#C9A54C", "border": None},
    "Blue": {"cream": None, "field": "#3E536A", "medallion": "#C4A258", "border": "#6A2E2A"},
    "Brown": {"cream": None, "field": "#6A4A30", "medallion": "#D0B272", "border": "#2E3A4A"},
}
CUSHIONS = {
    "Brown": {"cream": None, "dark": "#2E1E14", "yellow": "#C2A472", "red": "#5A3220", "orange": "#86603E"},
    "Green": {"cream": None, "dark": "#2E3420", "yellow": "#C9BE7A", "red": "#4E5E30", "orange": "#7E8A48"},
}

KINDS = {
    "HwCurtain": (curtain_inks, CURTAINS, "own work", "Blender bake of own procedural shading (blender/scripts/harrow/props.py)"),
    "HwRug": (rug_inks, RUGS, "own work", "Blender bake of own procedural shading (blender/scripts/harrow/props.py)"),
    "PhCushion": (cushion_inks, CUSHIONS, None, "Poly Haven CC0 scan (provenance line of T_PhCushion_A)"),
}


def build(base: str, variant: str):
    inks, table, licence, origin = KINDS[base]
    src = PROPS / f"T_{base}_A.png"
    im = Image.open(src)
    mode = im.mode
    arr = np.asarray(im.convert("RGBA"), np.float32) / 255.0
    rgb, alpha = arr[..., :3], arr[..., 3:]
    out = recolour(rgb, inks(rgb), table[variant])
    OUT.mkdir(parents=True, exist_ok=True)
    path = OUT / f"T_{base}_{variant}_A.png"
    full = np.concatenate([out, alpha], -1) if mode == "RGBA" else out
    D.save(full, path, "RGBA" if mode == "RGBA" else "RGB")
    base_row = D.row_for(src)
    lic = licence or (base_row or {}).get("licence", "")
    extra = {k: base_row[k] for k in ("source_asset", "source_authors", "sources") if base_row and k in base_row}
    D.log(path, tool="tools/hl/harrow_variants.py (numpy, PIL)", licence=lic,
          edits=f"{variant} colourway of {src.name} ({origin}): each ink of the print re-dyed by script, the pixel's own "
                f"shading kept (owner audit 2026-10-17: each household's own fabrics)", extra=extra)
    return path


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--preview")
    a = ap.parse_args(argv)
    made = []
    for base, (_, table, _, _) in KINDS.items():
        for v in table:
            made.append(build(base, v))
            print(f"[harrow_variants] {made[-1].relative_to(D.ROOT)}")
    if a.preview:
        tiles = [Image.open(PROPS / f"T_{b}_A.png").convert("RGB").resize((192, 192)) for b in KINDS] + \
                [Image.open(p).convert("RGB").resize((192, 192)) for p in made]
        sheet = Image.new("RGB", (192 * 6, 192 * ((len(tiles) + 5) // 6)))
        for i, t in enumerate(tiles):
            sheet.paste(t, ((i % 6) * 192, (i // 6) * 192))
        sheet.save(a.preview, quality=88)


if __name__ == "__main__":
    main()
