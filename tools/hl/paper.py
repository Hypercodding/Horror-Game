"""Paper for the 3D clues (owner: a clue should be the real object in front of you, turnable, with the writing on it).

  T_Paper_A.png      aged foolscap: yellowed, a fold, foxing spots, a coffee ring, ruled lines (own work, generated)
  T_PaperBack_A.png  the back of the same sheet: no lines, ink bleeding through faintly
  T_Photo<N>_A.png   old black-and-white prints made from our own in-game screenshots (reports/screens/tour), grain,
                     faded corners, a white border: the photographs the clues describe
Output: unity/Assets/Art/UI/Clues/ (+ provenance).

    tools/.venv/bin/python -m tools.hl.paper
"""
from __future__ import annotations

import datetime
import hashlib
import json
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "unity/Assets/Art/UI/Clues"
PROV = ROOT / "provenance/assets.jsonl"
rng = np.random.default_rng(1979)
PHOTOS = {  # clue photographs, from our own renders of the matching rooms
    "Photo1": "reports/screens/tour/casetest_04_tour_linen_store.png",   # coats on the hooks (linen store)
    "Photo2": "reports/screens/tour/casetest_03_tour_ward_lower.png",    # the beds that moved
    "Photo3": "reports/screens/tour/casetest_05_tour_annexe_hall.png",   # she stands somewhere else
}


def noise(w, h, cells, seed):
    r = np.random.default_rng(seed)
    n = Image.fromarray((r.random((cells, int(cells * h / w) + 1)) * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
    return np.asarray(n, np.float32) / 255.0


def paper(w=1024, h=1448, lines=True, seed=1):
    base = np.array([0.86, 0.81, 0.68], np.float32)
    tint = noise(w, h, 6, seed)[..., None] * 0.08 + noise(w, h, 60, seed + 1)[..., None] * 0.04
    img = base - tint
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); yy /= h; xx /= w
    edge = np.clip(np.minimum(np.minimum(xx, 1 - xx), np.minimum(yy, 1 - yy)) / 0.08, 0, 1)[..., None]
    img = img * (0.78 + 0.22 * edge)                                         # yellowed, darker edges
    fold = np.exp(-((yy - 0.5) / 0.004) ** 2)[..., None]
    img = img * (1 - 0.12 * fold)                                            # folded in half once
    for _ in range(18):                                                      # foxing
        cx, cy, r = rng.random(), rng.random(), rng.uniform(0.004, 0.02)
        d = np.hypot((xx - cx) * w / h, yy - cy)
        img = img * (1 - 0.25 * np.exp(-(d / r) ** 2))[..., None]
    if seed == 1:                                                            # a coffee ring
        d = np.hypot((xx - 0.78) * w / h, yy - 0.86)
        ring = np.exp(-((d - 0.07) / 0.006) ** 2) * 0.35 + np.clip((0.07 - d) / 0.07, 0, 1) * 0.06
        img = img * (1 - ring[..., None] * np.array([0.6, 0.8, 1.0]))
    out = Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8), "RGB")
    if lines:
        d = ImageDraw.Draw(out)
        for y in range(int(h * 0.12), int(h * 0.95), 52):
            d.line([(int(w * 0.08), y), (int(w * 0.94), y)], fill=(150, 160, 185), width=2)
        d.line([(int(w * 0.13), 0), (int(w * 0.13), h)], fill=(190, 120, 120), width=2)
    return out


def photo(src: Path, w=900, h=1100):
    im = Image.open(src).convert("L")
    sw, sh = im.size
    side = min(sw, sh)
    im = im.crop(((sw - side) // 2, 0, (sw + side) // 2, side)).resize((w - 120, w - 120))
    a = np.asarray(im, np.float32) / 255.0
    a = np.clip((a - 0.04) * 1.9, 0, 1) ** 0.85                              # lift the dark game frame into a print
    a = a + np.random.default_rng(3).normal(0, 0.06, a.shape)                # grain
    yy, xx = np.mgrid[0:a.shape[0], 0:a.shape[1]] / a.shape[0] - 0.5
    a = a * np.clip(1.15 - 1.3 * (xx ** 2 + yy ** 2), 0.3, 1)                # vignette
    sepia = np.stack([a * 0.95 + 0.05, a * 0.88 + 0.04, a * 0.74 + 0.03], -1)
    frame = Image.new("RGB", (w, h), (225, 218, 198))
    frame.paste(Image.fromarray((np.clip(sepia, 0, 1) * 255).astype(np.uint8)), (60, 60))
    return frame.filter(ImageFilter.GaussianBlur(0.6))


def provenance(path: Path, note: str, sources: list[str]):
    lines = [json.loads(l) for l in PROV.read_text().splitlines() if l.strip()]
    lines = [l for l in lines if l.get("asset") != path.stem]
    lines.append({"asset": path.stem, "path": str(path.relative_to(ROOT / "unity")), "date": datetime.date.today().isoformat(),
                  "tool": "tools/hl/paper.py", "plan": "n/a", "licence": "own work", "prompt": "none (no AI generation)",
                  "human_edits": note, "sources": sources, "sha256": hashlib.sha256(path.read_bytes()).hexdigest()})
    PROV.write_text("".join(json.dumps(l) + "\n" for l in lines))


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    p = OUT / "T_Paper_A.png"; paper().save(p); provenance(p, "generated aged paper (noise, fold, foxing, ring, ruled lines)", [])
    p = OUT / "T_PaperBack_A.png"; paper(lines=False, seed=2).transpose(Image.FLIP_LEFT_RIGHT).save(p); provenance(p, "generated paper back", [])
    for name, src in PHOTOS.items():
        s = ROOT / src
        if not s.exists():
            print("missing", s); continue
        p = OUT / f"T_{name}_A.png"; photo(s).save(p); provenance(p, "old print made from our own in-game screenshot", [src])
    print("[paper]", sorted(x.name for x in OUT.glob("T_*.png")))


if __name__ == "__main__":
    main()
