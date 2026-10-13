"""Grime for Saltmarsh: decal textures (RGBA, alpha = coverage) laid as thin quads on walls and floors.

  - Water leaks running down walls: ambientCG "Leaking" decals (CC0, photoscanned), colour x opacity -> RGBA
  - Floor stains (own work, generated here): old water pools with tide rings, dark grime that gathers at wall bases,
    rust-brown drip marks. No free scan source has these.
Output: unity/Assets/Art/Environment/Textures/Decals/T_<Name>_A.png (+ provenance).

    tools/.venv/bin/python -m tools.hl.decals
"""
from __future__ import annotations

import datetime
import hashlib
import json
import subprocess
import zipfile
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
CACHE = ROOT / "vendor_downloads/decals"
OUT = ROOT / "unity/Assets/Art/Environment/Textures/Decals"
PROV = ROOT / "provenance/assets.jsonl"
LEAKS = {"Leak01": "Leaking013A", "Leak02": "Leaking016B", "Leak03": "Leaking019A"}
ACG_LICENCE = "CC0 1.0, ambientCG (https://docs.ambientcg.com/license/; provenance/terms/ambientCG_CC0.txt)"


def provenance(stem, path, licence, note, sources):
    lines = [json.loads(l) for l in PROV.read_text().splitlines() if l.strip()]
    lines = [l for l in lines if l.get("asset") != stem]
    lines.append({"asset": stem, "path": str(path.relative_to(ROOT / "unity")), "date": datetime.date.today().isoformat(),
                  "tool": "tools/hl/decals.py", "plan": "n/a", "licence": licence, "prompt": "none (no AI generation)",
                  "human_edits": note, "sources": sources, "sha256": hashlib.sha256(path.read_bytes()).hexdigest()})
    PROV.write_text("".join(json.dumps(l) + "\n" for l in lines))


def leaks():
    for name, asset in LEAKS.items():
        z = CACHE / f"{asset}_1K-PNG.zip"
        z.parent.mkdir(parents=True, exist_ok=True)
        url = f"https://ambientcg.com/get?file={asset}_1K-PNG.zip"
        if not z.exists():
            subprocess.run(["curl", "-sSfL", "--retry", "4", "-o", str(z), url], check=True)
        with zipfile.ZipFile(z) as zf:
            names = zf.namelist()
            col = next(n for n in names if "_Color" in n)
            opa = next((n for n in names if "_Opacity" in n), None)
            c = Image.open(zf.open(col)).convert("RGB")
            a = Image.open(zf.open(opa)).convert("L") if opa else c.convert("L")
        rgba = np.dstack([np.asarray(c, np.float32), np.asarray(a.resize(c.size), np.float32)]) / 255.0
        rgba[..., :3] *= 0.55                                   # leak water carries dirt: darker than the scan's colour
        rgba[..., 3] *= 0.85
        p = OUT / f"T_{name}_A.png"
        Image.fromarray((np.clip(rgba, 0, 1) * 255).astype(np.uint8), "RGBA").save(p, optimize=True)
        provenance(p.stem, p, ACG_LICENCE, f"from {asset}: colour x opacity to RGBA, darkened", [url, f"https://ambientcg.com/a/{asset}"])


def noise(px, cells, seed):
    r = np.random.default_rng(seed)
    n = Image.fromarray((r.random((cells, cells)) * 255).astype(np.uint8)).resize((px, px), Image.BICUBIC)
    return np.asarray(n, np.float32) / 255.0


def stains():
    px = 512
    yy, xx = np.mgrid[0:px, 0:px] / px - 0.5
    r = np.hypot(xx, yy)
    made = {}
    # an old water pool: a dark ragged patch with a lighter tide ring at its edge
    edge = 0.36 + 0.08 * (noise(px, 6, 1) - 0.5) + 0.04 * (noise(px, 24, 2) - 0.5)
    inside = np.clip((edge - r) / 0.02, 0, 1)
    ring = np.exp(-((r - edge) / 0.012) ** 2)
    alpha = inside * (0.45 + 0.25 * noise(px, 16, 3)) + ring * 0.5
    col = np.dstack([np.full((px, px), 0.12), np.full((px, px), 0.1), np.full((px, px), 0.07)])
    col = col * (1 - ring[..., None]) + np.array([0.42, 0.36, 0.26]) * ring[..., None]
    made["StainPool"] = (col, alpha)
    # grime: soft dark blotches (wall bases, under beds)
    g = np.clip((noise(px, 10, 4) * 0.6 + noise(px, 40, 5) * 0.4 - 0.45) * 2.2, 0, 1) * np.clip((0.5 - r) / 0.2, 0, 1)
    made["StainGrime"] = (np.dstack([np.full((px, px), 0.05), np.full((px, px), 0.045), np.full((px, px), 0.04)]), g * 0.8)
    # rust: long thin streaks running down from a point (under pipes, radiators, window bars)
    cols = np.asarray(Image.fromarray((noise(px, 96, 7) * 255).astype(np.uint8)).resize((px // 8, 1)).resize((px, px), Image.BICUBIC), np.float32) / 255.0
    lines = np.clip((cols - 0.38) * 3, 0, 1)
    length = 0.35 + 0.6 * np.asarray(Image.fromarray((noise(px, 32, 8) * 255).astype(np.uint8)).resize((px // 8, 1)).resize((px, px), Image.BICUBIC), np.float32) / 255.0
    down = (yy + 0.5)                                         # 0 at the top of the texture, 1 at the bottom
    run = np.clip((length - down) / 0.15, 0, 1) * np.clip((0.45 - np.abs(xx)) / 0.1, 0, 1)
    made["StainRust"] = (np.dstack([np.full((px, px), 0.36), np.full((px, px), 0.17), np.full((px, px), 0.06)]), np.clip(lines * run, 0, 1) * 0.85)
    # wall water: a brown tide-marked bloom from the top with drips below (leaking ceilings, old floods upstairs)
    bloom_edge = 0.32 + 0.12 * (noise(px, 8, 9) - 0.5) + 0.05 * (noise(px, 32, 10) - 0.5)
    bloom = np.clip((bloom_edge - down) / 0.03, 0, 1) * np.clip((0.48 - np.abs(xx)) / 0.08, 0, 1)
    tide = np.exp(-((down - bloom_edge) / 0.01) ** 2) * np.clip((0.48 - np.abs(xx)) / 0.08, 0, 1)
    drips = lines * np.clip((bloom_edge + 0.35 * length - down) / 0.1, 0, 1) * (down > bloom_edge)
    a = np.clip(bloom * (0.3 + 0.2 * noise(px, 24, 11)) + tide * 0.6 + drips * 0.45, 0, 1)
    col = np.dstack([np.full((px, px), 0.3), np.full((px, px), 0.24), np.full((px, px), 0.13)])
    made["StainWallWater"] = (col * (1 - tide[..., None] * 0.4), a)
    for name, (col, alpha) in made.items():
        rgba = np.dstack([np.clip(col, 0, 1), np.clip(alpha, 0, 1)])
        img = Image.fromarray((rgba * 255).astype(np.uint8), "RGBA").filter(ImageFilter.GaussianBlur(0.8))
        p = OUT / f"T_{name}_A.png"
        img.save(p, optimize=True)
        provenance(p.stem, p, "own work", "generated in tools/hl/decals.py (noise, own work)", [])


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    stains()
    print("[decals]", sorted(x.name for x in OUT.glob("T_*.png")))


if __name__ == "__main__":
    main()
