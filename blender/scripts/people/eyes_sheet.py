"""Round 5: before/after sheet of the eyes close up (studio.py --eyes: both eyes front, one eye three-quarter, Blink,
Afraid), two rows per person.

    tools/.venv/bin/python blender/scripts/people/eyes_sheet.py reports/screens/people_round5_eyes.jpg \
        reports/people/round5_before reports/people/round5 irene martin dennis ade dorothy leonard
"""
from __future__ import annotations

import sys
from pathlib import Path

from PIL import Image, ImageDraw


def main(out: Path, before: Path, after: Path, names: list[str], label=("round 4", "round 5")):
    rows = []
    for n in names:
        for lab, folder in zip(label, (before, after)):
            f = folder / f"{n}_eyes.png"
            if f.exists():
                rows.append((f"{n.title()}  -  {lab}   (front | three-quarter | Blink 1.0 | Afraid 1.0)", Image.open(f).convert("RGB")))
    w = max(im.width for _, im in rows)
    head = 26
    sheet = Image.new("RGB", (w, sum(im.height + head for _, im in rows)), (24, 24, 26))
    d = ImageDraw.Draw(sheet)
    y = 0
    for text, im in rows:
        d.text((10, y + 7), text, fill=(230, 230, 225))
        sheet.paste(im, (0, y + head))
        y += im.height + head
    out.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(out, quality=90)
    print(f"[people/eyes_sheet] {len(rows)} rows -> {out}")


if __name__ == "__main__":
    main(Path(sys.argv[1]), Path(sys.argv[2]), Path(sys.argv[3]), sys.argv[4:])
