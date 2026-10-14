"""Rock salt (owner 2026-10-14: "there is no salt and I can't spread it"): own-work textures, generated.

  Environment/Textures/T_Salt_A.png, T_Salt_N.png   coarse grey-white rock salt crystals (the bin's heap, kit set "Salt")
  Environment/Textures/Decals/T_SaltLine_A.png      a poured line of salt across a doorway (RGBA: ragged, thicker in the
                                                    middle, stray grains at the edges)

    tools/.venv/bin/python -m tools.hl.salt
"""
from __future__ import annotations

import datetime
import hashlib
import json
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
TEX = ROOT / "unity/Assets/Art/Environment/Textures"
PROV = ROOT / "provenance/assets.jsonl"
rng = np.random.default_rng(1902)


def crystals(n=512, count=5200):
    """A height field of overlapping angular crystals (Voronoi cells with a random tilt), 0..1."""
    pts = rng.random((count, 2)) * n
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    h = np.zeros((n, n), np.float32)
    best = np.full((n, n), 1e9, np.float32)
    second = np.full((n, n), 1e9, np.float32)
    tilt = rng.normal(0, 1, (count, 2)).astype(np.float32)
    base = rng.random(count).astype(np.float32)
    owner = np.zeros((n, n), np.int32)
    for i, (px, py) in enumerate(pts):                                       # tileable: wrap distances
        x0, x1 = int(px) - 14, int(px) + 15
        y0, y1 = int(py) - 14, int(py) + 15
        ys = np.arange(y0, y1) % n
        xs = np.arange(x0, x1) % n
        dy = (np.arange(y0, y1) - py)[:, None]
        dx = (np.arange(x0, x1) - px)[None, :]
        d = np.hypot(dx, dy).astype(np.float32)
        sub_b = best[np.ix_(ys, xs)]
        sub_s = second[np.ix_(ys, xs)]
        closer = d < sub_b
        second[np.ix_(ys, xs)] = np.where(closer, sub_b, np.minimum(sub_s, d))
        best[np.ix_(ys, xs)] = np.where(closer, d, sub_b)
        o = owner[np.ix_(ys, xs)]
        owner[np.ix_(ys, xs)] = np.where(closer, i, o)
    xx_rel = (xx - pts[owner, 0] + n / 2) % n - n / 2
    yy_rel = (yy - pts[owner, 1] + n / 2) % n - n / 2
    h = base[owner] * 0.5 + (tilt[owner, 0] * xx_rel + tilt[owner, 1] * yy_rel) * 0.03
    edge = np.clip((second - best) / 2.5, 0, 1)                              # dark cracks between crystals
    h = (h - h.min()) / (np.ptp(h) + 1e-6)
    return h * (0.4 + 0.6 * edge), edge, base[owner]


def provenance(path: Path, note: str):
    lines = [json.loads(l) for l in PROV.read_text().splitlines() if l.strip()]
    lines = [l for l in lines if l.get("asset") != path.stem]
    lines.append({"asset": path.stem, "path": str(path.relative_to(ROOT / "unity")), "date": datetime.date.today().isoformat(),
                  "tool": "tools/hl/salt.py", "plan": "n/a", "licence": "own work", "prompt": "none (no AI generation)",
                  "human_edits": note, "sha256": hashlib.sha256(path.read_bytes()).hexdigest()})
    PROV.write_text("".join(json.dumps(l) + "\n" for l in lines))


def main():
    h, edge, tone = crystals()
    shade = 0.72 + 0.22 * tone + 0.12 * h
    shade = shade * (0.55 + 0.45 * edge)
    grime = np.asarray(Image.fromarray((rng.random((16, 16)) * 255).astype(np.uint8)).resize((512, 512), Image.BICUBIC), np.float32) / 255
    rgb = np.stack([shade * (0.97 - 0.05 * grime), shade * (0.96 - 0.06 * grime), shade * (0.93 - 0.1 * grime)], -1)
    a = TEX / "T_Salt_A.png"
    Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8), "RGB").save(a)
    provenance(a, "generated rock-salt crystals (Voronoi height field, cracks, grime)")
    gy, gx = np.gradient(h * 6.0)
    nrm = np.stack([-gx, -gy, np.ones_like(h)], -1)
    nrm /= np.linalg.norm(nrm, axis=-1, keepdims=True)
    nimg = TEX / "T_Salt_N.png"
    Image.fromarray(((nrm * 0.5 + 0.5) * 255).astype(np.uint8), "RGB").save(nimg)
    provenance(nimg, "normal map from the generated crystal height field")

    # the poured line: 1024 x 256, along x; dense ridge in the middle, ragged edges, scattered grains
    W, H = 1024, 256
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    wob = np.asarray(Image.fromarray((rng.random((1, 40)) * 255).astype(np.uint8)).resize((W, 1), Image.BICUBIC), np.float32)[0] / 255
    width = 34 + 26 * wob
    centre = H / 2 + (np.asarray(Image.fromarray((rng.random((1, 12)) * 255).astype(np.uint8)).resize((W, 1), Image.BICUBIC), np.float32)[0] / 255 - 0.5) * 30
    d = np.abs(yy - centre[None, :]) / width[None, :]
    dens = np.clip(1.2 - d, 0, 1) ** 1.5
    grain = rng.random((H, W)) < (dens * 0.9 + 0.006 * (d < 1.8))
    alpha = np.where(grain, 255, 0).astype(np.uint8)
    alpha = np.asarray(Image.fromarray(alpha).filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.GaussianBlur(0.7)))
    ends = np.clip(np.minimum(xx, W - 1 - xx) / 40, 0, 1)                    # thins out at the ends of the pour
    alpha = (alpha * ends).astype(np.uint8)
    tone = 0.8 + 0.2 * rng.random((H, W))
    rgba = np.dstack([(tone * 236).astype(np.uint8), (tone * 233).astype(np.uint8), (tone * 225).astype(np.uint8), alpha])
    line = TEX / "Decals/T_SaltLine_A.png"
    line.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray(rgba, "RGBA").save(line)
    provenance(line, "generated poured salt line (grain density ridge, ragged edges)")
    print("[salt]", a.name, nimg.name, line.name)


if __name__ == "__main__":
    main()
