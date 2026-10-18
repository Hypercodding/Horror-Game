"""Stack the people's contact rows (studio.py --row: neutral, talk, worried, afraid, three-quarter, profile, full body
front and three-quarter) into one sheet with a label per row.

    tools/.venv/bin/python blender/scripts/people/contact_sheet.py reports/screens/people_round2.jpg reports/people/*_row.png
"""
from __future__ import annotations

import sys
from pathlib import Path

from PIL import Image, ImageDraw


def main(out: Path, rows: list[Path]):
    ims = [Image.open(r).convert("RGB") for r in rows]
    w = max(i.width for i in ims)
    label = 34
    sheet = Image.new("RGB", (w, sum(i.height + label for i in ims)), (24, 24, 26))
    d = ImageDraw.Draw(sheet)
    y = 0
    cols = "neutral | talk | worried | afraid | three-quarter | profile | full body | full body 3/4"
    for r, im in zip(rows, ims):
        d.text((12, y + 10), f"{r.stem.replace('_row', '').title()}   ({cols})", fill=(230, 230, 225))
        sheet.paste(im, (0, y + label))
        y += im.height + label
    out.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(out, quality=88)
    print(f"[people/contact] {len(rows)} rows -> {out}")


if __name__ == "__main__":
    main(Path(sys.argv[1]), [Path(a) for a in sys.argv[2:]])
