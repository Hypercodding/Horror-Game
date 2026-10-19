"""Before/after sheet of the neutral three-quarter face (studio.py --tq), one column pair per person.

    tools/.venv/bin/python blender/scripts/people/compare_sheet.py reports/screens/people_round4_faces.jpg \
        reports/people/round3 reports/people/round4 irene martin dennis ade dorothy leonard
"""
from __future__ import annotations

import sys
from pathlib import Path

from PIL import Image, ImageDraw


def main(out: Path, before: Path, after: Path, names: list[str], label=("round 3", "round 4")):
    pairs = [(Image.open(before / f"{n}_tq.png").convert("RGB"), Image.open(after / f"{n}_tq.png").convert("RGB"))
             for n in names]
    w, h = pairs[0][0].size
    cols = 3                                        # three people (six tiles) per row
    rows = (len(pairs) + cols - 1) // cols
    head = 30
    sheet = Image.new("RGB", (cols * 2 * w + (cols - 1) * 16, rows * (h + head)), (24, 24, 26))
    d = ImageDraw.Draw(sheet)
    for i, (n, (a, b)) in enumerate(zip(names, pairs)):
        x = (i % cols) * (2 * w + 16)
        y = (i // cols) * (h + head)
        d.text((x + 8, y + 9), f"{n.title()}  -  {label[0]} (left) | {label[1]} (right), neutral three-quarter",
               fill=(230, 230, 225))
        sheet.paste(a, (x, y + head))
        sheet.paste(b, (x + w, y + head))
    out.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(out, quality=90)
    print(f"[people/compare] {len(pairs)} people -> {out}")


if __name__ == "__main__":
    main(Path(sys.argv[1]), Path(sys.argv[2]), Path(sys.argv[3]), sys.argv[4:])
