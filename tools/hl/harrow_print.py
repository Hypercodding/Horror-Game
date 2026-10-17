"""Harrow Court's printed and cast surfaces (Tomorrow's Files P6), drawn with PIL (own work: no photographs, no AI):

    T_HarrowTape_A.png      1979 police tape, blue on white, 2048 x 96 (1.7 m of tape), repeats along U
    T_HarrowNumbers_A.png   cast brass door numerals and letters "0123ABCDG" in a 16-cell strip (alpha: the glyphs)
    T_HarrowNumbers_MS.png  their metallic / smoothness

Fonts from unity/Assets/Art/UI/Fonts: Barlow Semi Condensed (OFL). Output: unity/Assets/Art/Environment/Harrow/Props.
    tools/.venv/bin/python -m tools.hl.harrow_print
"""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "unity/Assets/Art/Environment/Harrow/Props"
SANS = str(ROOT / "unity/Assets/Art/UI/Fonts/BarlowSemiCondensed-SemiBold.ttf")
GLYPHS = "0123ABCDG"


def tape():
    w, h = 2048, 96
    img = Image.new("RGB", (w, h), (236, 238, 238))
    d = ImageDraw.Draw(img)
    blue = (24, 48, 118)
    f = ImageFont.truetype(SANS, 54)
    s = "POLICE LINE  DO NOT CROSS"
    unit = 120 + int(d.textlength(s, font=f)) + 60
    n = max(1, round(w / unit))
    scale = w / (n * unit)                       # stretch a whisker so the pattern closes on the tile
    x = 0.0
    for _ in range(n):
        d.rectangle((int(x), 0, int(x + 120 * scale), h), fill=blue)
        d.text((x + 120 * scale + 30 * scale, 14), s, font=f, fill=blue)
        x += unit * scale
    a = np.asarray(img).astype(np.float32)
    rng = np.random.default_rng(1979)
    a += rng.normal(0, 4, a.shape[:2])[..., None]
    crease = (np.sin(np.linspace(0, 40, w)) * 0.5 + 0.5)[None, :, None] * 10
    a -= crease
    Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(OUT / "T_HarrowTape_A.png", optimize=True)


def numbers():
    cell, n = 128, 16
    img = Image.new("RGBA", (cell * n, cell), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    f = ImageFont.truetype(SANS, 118)
    for i, g in enumerate(GLYPHS):
        tw = d.textlength(g, font=f)
        d.text((i * cell + (cell - tw) / 2, -14), g, font=f, fill=(255, 255, 255, 255))
    a = np.asarray(img).astype(np.float32) / 255
    mask = a[..., 3]
    # cast brass: a bevel from the blurred mask's slope, tarnish in the hollows, polish on the faces
    blur = np.asarray(Image.fromarray((mask * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(3)), np.float32) / 255
    gy = np.gradient(blur, axis=0)
    shade = np.clip(0.75 - gy * 6, 0.35, 1.0)
    rng = np.random.default_rng(64)
    tarnish = np.clip(np.asarray(Image.fromarray((rng.random((cell // 8, cell * n // 8)) * 255).astype(np.uint8)).resize((cell * n, cell), Image.BICUBIC), np.float32) / 255, 0, 1)
    brass = np.array([0.62, 0.48, 0.24])
    dark = np.array([0.28, 0.22, 0.12])
    col = brass[None, None] * shade[..., None]
    col = col * (1 - tarnish[..., None] * 0.45) + dark * tarnish[..., None] * 0.45
    rgba = np.dstack([np.clip(col, 0, 1), mask])
    Image.fromarray((rgba * 255).astype(np.uint8), "RGBA").save(OUT / "T_HarrowNumbers_A.png", optimize=True)
    ms = np.dstack([mask * 0.9, mask * 0.9, mask * 0.9, (0.55 - tarnish * 0.25) * mask])
    Image.fromarray((np.clip(ms, 0, 1) * 255).astype(np.uint8), "RGBA").save(OUT / "T_HarrowNumbers_MS.png", optimize=True)


def provenance():
    for name in ("T_HarrowTape_A", "T_HarrowNumbers_A", "T_HarrowNumbers_MS"):
        subprocess.run([str(ROOT / "tools/provenance"), "add", "--path", f"Assets/Art/Environment/Harrow/Props/{name}.png",
                        "--tool", "PIL, drawn by script (tools/hl/harrow_print.py)", "--licence", "own work",
                        "--human-edits", "Harrow Court print/cast texture (Tomorrow's Files P6); font Barlow Semi Condensed (OFL)",
                        "--prompt", "none (no AI generation)", "--plan", "n/a", "--replace"], check=True, stdout=subprocess.DEVNULL)


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    tape()
    numbers()
    if "--no-provenance" not in sys.argv:
        provenance()
    print("[harrow_print] tape and numbers ->", OUT)
