"""Lays out review renders (blender/scripts/harrow/round3_shots.py) as one labelled contact sheet.

    tools/.venv/bin/python -m tools.hl.round3_sheet --shots <dir> --out reports/screens/harrow_golden/props_round3.jpg [--cols 6]
A JSON of {name: caption} may be given with --captions (tris, texture size...).
"""
from __future__ import annotations

import argparse
import json
from pathlib import Path

from PIL import Image, ImageDraw


def main(argv=None):
    ap = argparse.ArgumentParser()
    ap.add_argument("--shots", required=True)
    ap.add_argument("--out", required=True)
    ap.add_argument("--cols", type=int, default=6)
    ap.add_argument("--tile", type=int, default=340)
    ap.add_argument("--captions")
    ap.add_argument("--only", nargs="*")
    a = ap.parse_args(argv)
    caps = json.loads(Path(a.captions).read_text()) if a.captions else {}
    files = sorted(Path(a.shots).glob("*.png"))
    if a.only:
        files = [f for f in files if f.stem in a.only]
    T, lab = a.tile, 34
    rows = (len(files) + a.cols - 1) // a.cols
    sheet = Image.new("RGB", (a.cols * T, rows * (T + lab)), (24, 24, 24))
    d = ImageDraw.Draw(sheet)
    for i, f in enumerate(files):
        x, y = (i % a.cols) * T, (i // a.cols) * (T + lab)
        sheet.paste(Image.open(f).convert("RGB").resize((T, T), Image.LANCZOS), (x, y))
        d.text((x + 6, y + T + 3), f.stem, fill=(235, 235, 235))
        if f.stem in caps:
            d.text((x + 6, y + T + 17), caps[f.stem], fill=(170, 170, 170))
    Path(a.out).parent.mkdir(parents=True, exist_ok=True)
    sheet.save(a.out, quality=88)
    print(f"[round3_sheet] {len(files)} props -> {a.out}")


if __name__ == "__main__":
    main()
