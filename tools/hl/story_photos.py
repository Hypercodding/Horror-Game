"""Story photos for the office (Tomorrow's Files): own Unity renders of Harrow Court, aged into prints.

The drawer's file photo is a police scene photo (sepia, soft vignette, grain); the paper's photos are newsprint
(grey, hard contrast, a coarse dot screen). Inputs are our own golden-shot renders in reports/screens/harrow_golden/.
Deterministic (seeded grain), so a re-run gives the same bytes for the same input.

    tools/.venv/bin/python -m tools.hl.story_photos
"""
from __future__ import annotations

import random
from pathlib import Path

from PIL import Image, ImageEnhance, ImageFilter, ImageOps

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "reports/screens/harrow_golden"
OUT = ROOT / "unity/Assets/Art/UI/Resources/StoryPhotos"

# photo id (dots -> underscores) -> (source render, style)
PHOTOS = {
    "photo_case1_kitchen_2b_scene": ("after_tomorrow_L3_kitchen2b_in.jpg", "police"),
    "photo_case1_empty_kitchen": ("after_tonight_L3_kitchen2b_in.jpg", "newsprint"),
}


def crop_43(im: Image.Image) -> Image.Image:
    w, h = im.size
    cw = min(w, h * 4 // 3)
    x = (w - cw) // 2
    return im.crop((x, 0, x + cw, h)).resize((800, 600), Image.LANCZOS)


def grain(im: Image.Image, seed: int, amount: int) -> Image.Image:
    rnd = random.Random(seed)
    noise = Image.new("L", im.size)
    noise.putdata([128 + rnd.randint(-amount, amount) for _ in range(im.size[0] * im.size[1])])
    noise = noise.filter(ImageFilter.GaussianBlur(0.6))
    return Image.blend(im.convert("L"), noise, 0.10) if im.mode == "L" else Image.merge(
        "RGB", [Image.blend(c, noise, 0.08) for c in im.split()])


def vignette(im: Image.Image, strength: float) -> Image.Image:
    w, h = im.size
    mask = Image.radial_gradient("L").resize((w, h))          # 0 centre .. 255 edge
    mask = mask.point(lambda v: int(min(255, v * strength)))
    dark = Image.new(im.mode, im.size, 0)
    return Image.composite(dark, im, mask)


def police(im: Image.Image) -> Image.Image:
    g = ImageOps.autocontrast(im.convert("L"), cutoff=1)
    g = ImageEnhance.Brightness(g).enhance(1.25)
    sep = ImageOps.colorize(g, black=(28, 20, 12), mid=(140, 112, 80), white=(236, 222, 190))
    sep = vignette(sep, 0.55)
    return grain(sep, 1979, 40)


def newsprint(im: Image.Image) -> Image.Image:
    g = ImageOps.autocontrast(im.convert("L"), cutoff=2)
    g = ImageEnhance.Contrast(g).enhance(1.2)
    # a coarse dot screen (error-diffused at half size), blended in lightly and softened so it scales well
    small = g.resize((g.width // 2, g.height // 2), Image.LANCZOS)
    dots = small.convert("1", dither=Image.FLOYDSTEINBERG).convert("L").resize(g.size, Image.NEAREST)
    out = Image.blend(g, dots, 0.16).filter(ImageFilter.GaussianBlur(0.5))
    return ImageOps.colorize(out, black=(30, 28, 26), white=(226, 220, 204))


def main() -> int:
    OUT.mkdir(parents=True, exist_ok=True)
    for name, (src, style) in PHOTOS.items():
        im = crop_43(Image.open(SRC / src).convert("RGB"))
        im = police(im) if style == "police" else newsprint(im)
        im.save(OUT / f"{name}.png", optimize=True)
        print(OUT / f"{name}.png")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
