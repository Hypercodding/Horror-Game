"""Small effect textures, generated (own work).

  VFX/T_BulbHalo_A.png   the soft glow round a bare bulb in a dark, dusty room: a hot core, a wide gentle falloff,
                         faint grain so it never looks like a perfect gradient (RGBA, additive)

    tools/.venv/bin/python -m tools.hl.vfx
"""
from __future__ import annotations

import datetime
import hashlib
import json
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "unity/Assets/Art/VFX"
PROV = ROOT / "provenance/assets.jsonl"


def provenance(path: Path, note: str):
    lines = [json.loads(l) for l in PROV.read_text().splitlines() if l.strip()]
    lines = [l for l in lines if l.get("asset") != path.stem]
    lines.append({"asset": path.stem, "path": str(path.relative_to(ROOT / "unity")), "date": datetime.date.today().isoformat(),
                  "tool": "tools/hl/vfx.py", "plan": "n/a", "licence": "own work", "prompt": "none (no AI generation)",
                  "human_edits": note, "sha256": hashlib.sha256(path.read_bytes()).hexdigest()})
    PROV.write_text("".join(json.dumps(l) + "\n" for l in lines))


def bulb_halo(n=256):
    y, x = np.mgrid[0:n, 0:n].astype(np.float32)
    r = np.hypot(x - n / 2 + 0.5, y - n / 2 + 0.5) / (n / 2)
    core = np.exp(-(r / 0.07) ** 2)                      # the glass itself, overexposed
    glow = np.exp(-(r / 0.32) ** 1.6) * 0.55              # scattered light in the air round it
    wide = np.clip(1 - r, 0, 1) ** 3 * 0.18               # the faint room-sized bloom
    a = np.clip(core + glow + wide, 0, 1)
    grain = np.random.default_rng(5).normal(0, 0.012, a.shape).astype(np.float32)
    a = np.clip(a + grain * (a > 0.02), 0, 1) * np.clip((1 - r) / 0.08, 0, 1)   # fades to nothing before the edge
    rgba = np.dstack([np.full_like(a, 1.0), np.full_like(a, 0.93), np.full_like(a, 0.82), a])
    return Image.fromarray((rgba * 255).astype(np.uint8), "RGBA")


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    p = OUT / "T_BulbHalo_A.png"
    bulb_halo().save(p)
    provenance(p, "generated bulb glow (radial core, scatter and bloom falloff, grain)")
    print("[vfx]", p.name)


if __name__ == "__main__":
    main()
