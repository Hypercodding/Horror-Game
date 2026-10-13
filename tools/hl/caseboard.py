"""The case board on the office wall (home screen), drawn here: cork, a typed case card, a Polaroid of the Matron
(cropped from our own render), a pencil floor plan of the ward, question cards, pins and red string. Own work.
    tools/.venv/bin/python -m tools.hl.caseboard  ->  unity/Assets/Art/Environment/Textures/T_CaseBoard_A.png"""
from __future__ import annotations

from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "unity/Assets/Art/Environment/Textures/T_CaseBoard_A.png"
FONT_B = ROOT / "unity/Assets/Art/UI/Fonts/BarlowSemiCondensed-SemiBold.ttf"
FONT_M = ROOT / "unity/Assets/Art/UI/Fonts/BarlowSemiCondensed-Medium.ttf"
W, H = 2048, 1280
rng = np.random.default_rng(1979)


def cork():
    base = rng.normal(0, 1, (H // 4, W // 4))
    img = Image.fromarray(((base - base.min()) / (np.ptp(base)) * 255).astype(np.uint8)).resize((W, H), Image.BILINEAR)
    n = np.asarray(img, dtype=np.float32) / 255
    fine = rng.normal(0, 1, (H, W)) * 0.08
    v = np.clip(0.55 + 0.3 * (n - 0.5) + fine, 0, 1)
    rgb = np.stack([v * 150 + 40, v * 105 + 28, v * 62 + 16], -1)
    rgb *= np.clip(1.15 - 0.6 * np.hypot(*np.meshgrid(np.linspace(-1, 1, W), np.linspace(-1, 1, H))) ** 2, 0.4, 1)[..., None]
    return Image.fromarray(rgb.astype(np.uint8)).convert("RGBA")


def paper(w, h, tone=(226, 218, 196)):
    p = Image.new("RGBA", (w, h), tone + (255,))
    d = ImageDraw.Draw(p)
    for _ in range(int(w * h / 900)):
        x, y = rng.integers(0, w), rng.integers(0, h)
        c = int(rng.integers(-18, 10))
        d.point((x, y), fill=(tone[0] + c, tone[1] + c, tone[2] + c, 255))
    stain = Image.new("L", (w, h), 0)
    ImageDraw.Draw(stain).ellipse((rng.integers(-w // 2, w // 2), rng.integers(-h // 2, h // 2), w, h), fill=40)
    p.putalpha(255)
    brown = Image.new("RGBA", (w, h), (120, 90, 50, 255))
    return Image.composite(brown, p, stain.filter(ImageFilter.GaussianBlur(30)).point(lambda a: a // 3))


def place(board, card, x, y, angle):
    card = card.rotate(angle, resample=Image.BICUBIC, expand=True)
    shadow = Image.new("RGBA", card.size, (0, 0, 0, 0))
    shadow.putalpha(card.split()[3].point(lambda a: a * 0.5))
    board.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(8)), (x + 8, y + 10))
    board.alpha_composite(card, (x, y))
    return (x + card.width // 2, y + 18)


def pin(d, xy, color=(170, 24, 20)):
    x, y = xy
    d.ellipse((x - 13, y - 13, x + 13, y + 13), fill=color + (255,))
    d.ellipse((x - 6, y - 8, x + 1, y - 1), fill=(255, 190, 180, 255))


def text_card(lines, w, h, size=44, bold=False):
    c = paper(w, h)
    d = ImageDraw.Draw(c)
    f = ImageFont.truetype(str(FONT_B if bold else FONT_M), size)
    y = 28
    for line in lines:
        d.text((30, y), line, fill=(38, 32, 28, 255), font=f)
        y += int(size * 1.25)
    return c


def polaroid():
    src = Image.open(ROOT / "reports/matron/studio_face_03.png").convert("RGB")
    s = min(src.size)
    photo = src.crop((60, 160, 60 + 520, 160 + 520)).resize((420, 420))
    photo = Image.blend(photo, Image.new("RGB", photo.size, (200, 180, 140)), 0.12)     # faded print
    c = Image.new("RGBA", (470, 560), (238, 234, 222, 255))
    c.paste(photo, (25, 25))
    f = ImageFont.truetype(str(FONT_M), 34)
    ImageDraw.Draw(c).text((40, 470), "east ward, 2 a.m.  (do not look)", fill=(60, 50, 50, 255), font=f)
    return c


def floor_plan():
    c = paper(560, 470, (214, 208, 190))
    d = ImageDraw.Draw(c)
    ink = (40, 40, 60, 255)
    d.rectangle((250, 30, 310, 440), outline=ink, width=4)
    for (x0, y0) in ((310, 110), (310, 300), (130, 50), (130, 250)):
        d.rectangle((x0, y0, x0 + 120, y0 + 110), outline=ink, width=3)
    f = ImageFont.truetype(str(FONT_M), 26)
    d.text((40, 440 - 30), "ground floor - ward wing", fill=ink, font=f)
    d.text((330, 330), "LAIR?", fill=(150, 20, 20, 255), font=f)
    d.ellipse((322, 320, 412, 366), outline=(150, 20, 20, 255), width=3)
    return c


def main():
    board = cork()
    d = ImageDraw.Draw(board)
    pins = []
    pins.append(place(board, text_card(["CASE 01", "SALTMARSH SANATORIUM", "Ward wing - 1979"], 620, 250, 50, True), 90, 90, -2))
    pins.append(place(board, polaroid(), 820, 120, 4))
    pins.append(place(board, floor_plan(), 1380, 140, -3))
    pins.append(place(board, text_card(["WHAT DOES SHE OBEY?"], 520, 110, 46, True), 170, 520, 3))
    pins.append(place(board, text_card(["Law I  - ?", "Law II - ?", "Law III - hidden"], 440, 230, 44), 140, 720, -4))
    pins.append(place(board, text_card(["She never runs", "until she does."], 440, 170, 42), 1420, 760, 5))
    pins.append(place(board, text_card(["Bind her. Then leave.", "Do not go alone."], 520, 170, 42), 820, 830, -2))
    for a, b in ((0, 1), (1, 3), (1, 2), (3, 4), (2, 5), (4, 6), (6, 5)):
        (x0, y0), (x1, y1) = pins[a], pins[b]
        sag = [(x0 + (x1 - x0) * k / 20, y0 + (y1 - y0) * k / 20 + 25 * np.sin(np.pi * k / 20)) for k in range(21)]
        d.line(sag, fill=(150, 18, 18, 255), width=5)
    for p in pins:
        pin(d, p)
    board.convert("RGB").save(OUT)
    print(f"case board -> {OUT}")


if __name__ == "__main__":
    main()
