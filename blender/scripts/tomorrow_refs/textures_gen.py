"""Own-work printed matter for the Harrow Court reference renders (notices, tape, contact sheets, labels, folder).

    tools/.venv/bin/python blender/scripts/tomorrow_refs/textures_gen.py            # static textures
    tools/.venv/bin/python blender/scripts/tomorrow_refs/textures_gen.py cctv SRC   # CCTV still from a render
    tools/.venv/bin/python blender/scripts/tomorrow_refs/textures_gen.py photo SRC  # crime-scene print from a render

Everything here is drawn procedurally with PIL (no photographs, no AI). Fonts: Special Elite (Apache 2.0),
Caveat and Barlow Semi Condensed (OFL), from unity/Assets/Art/UI/Fonts. Output: vendor_downloads/tomorrow_refs/gen/.
"""
from __future__ import annotations

import math
import random
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[3]
GEN = ROOT / "vendor_downloads/tomorrow_refs/gen"
FONTS = ROOT / "unity/Assets/Art/UI/Fonts"
TYPE = str(FONTS / "SpecialElite-Regular.ttf")
HAND = str(FONTS / "Caveat.ttf")
SANS = str(FONTS / "BarlowSemiCondensed-SemiBold.ttf")
SANS_M = str(FONTS / "BarlowSemiCondensed-Medium.ttf")
R = random.Random(1964)


def font(path, size):
    return ImageFont.truetype(path, size)


def paper(w, h, base=(232, 226, 210), noise=10, yellow=0.0, seed=0):
    rng = np.random.default_rng(seed)
    a = np.ones((h, w, 3), np.float32) * np.array(base, np.float32)
    a *= 1 - yellow * np.linspace(0, 1, w)[None, :, None] * 0.0
    n = rng.normal(0, noise, (h // 4 + 1, w // 4 + 1))
    n = np.asarray(Image.fromarray(n.astype(np.float32)).resize((w, h), Image.BILINEAR))
    a += n[..., None]
    # foxing / age stains
    for _ in range(int(6 * yellow)):
        cx, cy, r = rng.uniform(0, w), rng.uniform(0, h), rng.uniform(w * 0.03, w * 0.15)
        y, x = np.ogrid[:h, :w]
        m = np.exp(-(((x - cx) ** 2 + (y - cy) ** 2) / (2 * r * r)))
        a -= m[..., None] * np.array([10, 18, 40]) * yellow
    # darker edges
    y, x = np.mgrid[:h, :w]
    e = np.minimum(np.minimum(x, w - 1 - x), np.minimum(y, h - 1 - y)) / (0.04 * min(w, h))
    a -= (np.clip(1 - e, 0, 1) ** 2)[..., None] * 25
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


def ink_text(d, xy, s, f, fill=(30, 28, 30), jitter=0.0):
    if not jitter:
        d.text(xy, s, font=f, fill=fill)
        return
    x, y = xy
    for ch in s:
        dy = R.uniform(-jitter, jitter)
        shade = int(R.uniform(-15, 25))
        d.text((x, y + dy), ch, font=f, fill=tuple(min(255, max(0, c + shade)) for c in fill))
        x += d.textlength(ch, font=f)


def save(img, name):
    GEN.mkdir(parents=True, exist_ok=True)
    img.save(GEN / name)
    print("gen:", name)


# ------------------------------------------------------------------ notices (lobby)

def notices():
    specs = [
        ("notice_lift.png", 600, 850, (236, 232, 218), [
            (SANS, 64, "NOTICE", True), (SANS_M, 30, "", False),
            (TYPE, 30, "The passenger lift is OUT", False), (TYPE, 30, "OF SERVICE until the engineer", False),
            (TYPE, 30, "has attended.", False), (TYPE, 30, "", False),
            (TYPE, 30, "Residents must NOT open", False), (TYPE, 30, "the landing gates.", False),
            (TYPE, 30, "", False), (TYPE, 26, "By order,", False), (TYPE, 26, "Housing Dept., Harrow Ct.", False)]),
        ("notice_chute.png", 520, 700, (246, 236, 160), [
            (SANS, 50, "REFUSE CHUTE", True), (TYPE, 26, "", False),
            (TYPE, 26, "Wrap all rubbish.", False), (TYPE, 26, "No bottles, no ashes,", False),
            (TYPE, 26, "no bulky items.", False), (TYPE, 26, "", False),
            (TYPE, 26, "Hatch to be closed after use", False), (TYPE, 26, "- the Porter", False)]),
        ("notice_coffee.png", 480, 620, (226, 234, 240), [
            (HAND, 64, "Coffee Morning", True), (HAND, 44, "Residents' Lounge", False),
            (HAND, 44, "Saturday 10 till 12", False), (HAND, 40, "all welcome!", False),
            (HAND, 40, "bring a cup - D. Rook 1A", False)]),
        ("notice_cat.png", 420, 560, (240, 238, 232), [
            (HAND, 56, "LOST", True), (HAND, 40, "grey tabby, answers", False), (HAND, 40, "to 'Smudge'", False),
            (HAND, 40, "", False), (HAND, 38, "please knock 3B", False)]),
        ("notice_rent.png", 600, 800, (232, 228, 214), [
            (SANS, 42, "RENT COLLECTION", True), (TYPE, 26, "", False),
            (TYPE, 26, "Mondays 9.00 - 12.00 at", False), (TYPE, 26, "the Porter's desk.", False), (TYPE, 26, "", False),
            (TYPE, 26, "Arrears will be referred", False), (TYPE, 26, "to the Committee.", False), (TYPE, 26, "", False),
            (TYPE, 22, "Ref. HC/64/112", False)]),
    ]
    for name, w, h, base, lines in specs:
        img = paper(w, h, base, noise=8, yellow=0.7, seed=hash(name) % 1000)
        d = ImageDraw.Draw(img)
        y = 50
        for fp, size, s, centre in lines:
            f = font(fp, size)
            tw = d.textlength(s, font=f)
            x = (w - tw) / 2 if centre else 50
            ink_text(d, (x, y), s, f, (35, 32, 36) if fp != HAND else (30, 40, 110), jitter=1.2 if fp == TYPE else 0)
            y += int(size * 1.35)
        if name == "notice_cat.png":   # a crude drawn cat
            d.ellipse((150, 380, 270, 470), outline=(40, 40, 60), width=4)
            d.polygon([(165, 395), (175, 360), (195, 388)], outline=(40, 40, 60), width=4)
            d.polygon([(245, 388), (255, 360), (262, 398)], outline=(40, 40, 60), width=4)
        save(img.filter(ImageFilter.GaussianBlur(0.6)), name)


# ------------------------------------------------------------------ police tape

def police_tape():
    w, h = 2048, 96
    img = Image.new("RGB", (w, h), (238, 240, 242))
    d = ImageDraw.Draw(img)
    blue = (22, 46, 120)
    f = font(SANS, 54)
    x = 0
    i = 0
    while x < w:
        if i % 2 == 0:
            d.rectangle((x, 0, x + 120, h), fill=blue)
            x += 120
        else:
            s = "POLICE LINE  DO NOT CROSS"
            tw = d.textlength(s, font=f)
            d.text((x + 30, 14), s, font=f, fill=blue)
            x += int(tw) + 60
        i += 1
    a = np.asarray(img).astype(np.float32)
    a += np.random.default_rng(3).normal(0, 4, a.shape[:2])[..., None]
    save(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)), "police_tape.png")


# ------------------------------------------------------------------ contact sheets (darkroom) and the photo

def tiny_photo(w, h, rng, kind, sister=False):
    """A small B&W frame shot across the street at night: facade, windows, one or two figures."""
    a = np.ones((h, w), np.float32) * rng.uniform(40, 90)
    if kind == "facade":
        # brick facade with a lit window grid, seen slightly from below
        for row in range(4):
            for col in range(5):
                if rng.random() < 0.35:
                    x0 = int(w * (0.08 + col * 0.19))
                    y0 = int(h * (0.08 + row * 0.22))
                    a[y0:y0 + int(h * 0.12), x0:x0 + int(w * 0.1)] = rng.uniform(150, 230)
        fig_y = 0.62
    elif kind == "door":
        a[int(h * 0.15):, int(w * 0.38):int(w * 0.62)] = rng.uniform(120, 190)  # lit doorway
        fig_y = 0.45
    else:  # street
        a[int(h * 0.7):] = rng.uniform(25, 55)
        cx = rng.uniform(0.2, 0.8)
        yy, xx = np.mgrid[:h, :w]
        a += 160 * np.exp(-(((xx - cx * w) ** 2) / (2 * (w * 0.08) ** 2) + ((yy - h * 0.15) ** 2) / (2 * (h * 0.1) ** 2)))
        fig_y = 0.5
    img = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    d = ImageDraw.Draw(img)
    n = 2 if (rng.random() < 0.3 and not sister) else 1
    for k in range(n):
        fx = w * rng.uniform(0.25, 0.75)
        fh = h * rng.uniform(0.35, 0.6)
        fy = h * fig_y + rng.uniform(-0.05, 0.08) * h
        tone = int(rng.uniform(10, 35))
        hw = fh * 0.12
        d.ellipse((fx - hw * 0.55, fy - fh * 0.5, fx + hw * 0.55, fy - fh * 0.5 + hw * 1.3), fill=tone)
        d.polygon([(fx - hw * 1.1, fy - fh * 0.5 + hw * 1.4), (fx + hw * 1.1, fy - fh * 0.5 + hw * 1.4),
                   (fx + hw * 1.4, fy + fh * 0.35), (fx - hw * 1.4, fy + fh * 0.35)], fill=tone)
        if sister:   # a lighter coat, face half-turned toward the camera
            d.polygon([(fx - hw * 1.1, fy - fh * 0.5 + hw * 1.4), (fx + hw * 1.1, fy - fh * 0.5 + hw * 1.4),
                       (fx + hw * 1.5, fy + fh * 0.4), (fx - hw * 1.5, fy + fh * 0.4)], fill=150)
            d.ellipse((fx - hw * 0.5, fy - fh * 0.5, fx + hw * 0.5, fy - fh * 0.5 + hw * 1.25), fill=120)
    img = img.filter(ImageFilter.GaussianBlur(rng.uniform(0.8, 1.8)))
    a = np.asarray(img).astype(np.float32)
    a += rng.normal(0, 14, a.shape)
    return np.clip(a, 0, 255)


def contact_sheet(seed, name, sister_at=None):
    rng = np.random.default_rng(seed)
    W, H = 1000, 1250   # 8x10 inch
    sheet = np.ones((H, W), np.float32) * 238
    fw, fh, gap = 140, 94, 18
    x0, y0 = 50, 70
    for r in range(7):
        y = y0 + r * (fh + 70)
        # film rebate (black strip with sprocket holes and edge numbers)
        sheet[y - 26:y + fh + 26, x0 - 14:x0 + 6 * (fw + gap) + 4] = 18
        for k in range(0, 6 * (fw + gap), 22):
            sheet[y - 20:y - 10, x0 + k:x0 + k + 10] = 60
            sheet[y + fh + 10:y + fh + 20, x0 + k:x0 + k + 10] = 60
        for c in range(6):
            kind = rng.choice(["facade", "door", "street"])
            is_sis = sister_at == (r, c)
            ph = tiny_photo(fw, fh, rng, kind, sister=is_sis)
            sheet[y:y + fh, x0 + c * (fw + gap):x0 + c * (fw + gap) + fw] = ph
    img = Image.fromarray(np.clip(sheet, 0, 255).astype(np.uint8)).convert("RGB")
    d = ImageDraw.Draw(img)
    f = font(SANS_M, 14)
    for r in range(7):
        for c in range(6):
            d.text((x0 + c * (fw + gap) + 4, y0 + r * (fh + 70) + fh + 8), f"{r * 6 + c + 1}A", font=f, fill=(200, 160, 60))
    d.text((x0, 18), "KODAK SAFETY FILM  5063", font=font(SANS_M, 18), fill=(90, 90, 90))
    if sister_at:
        r, c = sister_at
        cx = x0 + c * (fw + gap) + fw // 2
        cy = y0 + r * (fh + 70) + fh // 2
        for t in range(5):  # red chinagraph circle, drawn twice
            d.ellipse((cx - 95 + t, cy - 70 + t, cx + 95 - t, cy + 70 - t), outline=(185, 30, 25))
        d.text((cx + 70, cy + 50), "her?", font=font(HAND, 46), fill=(185, 30, 25))
    for t in rng.integers(0, 6, 3):   # a few chinagraph ticks
        r = int(rng.integers(0, 7))
        d.line((x0 + int(t) * (fw + gap) + 8, y0 + r * (fh + 70) + 8, x0 + int(t) * (fw + gap) + 30,
                y0 + r * (fh + 70) + 30), fill=(190, 40, 30), width=4)
    a = np.asarray(img).astype(np.float32)
    # chemical stains and a drying ripple
    yy, xx = np.mgrid[:H, :W]
    for _ in range(3):
        cx, cy, rr = rng.uniform(0, W), rng.uniform(0, H), rng.uniform(60, 200)
        m = np.exp(-(((xx - cx) ** 2 + (yy - cy) ** 2) / (2 * rr * rr)))
        a -= m[..., None] * np.array([6, 12, 22])
    save(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)), name)


def negatives():
    rng = np.random.default_rng(9)
    w, h = 1200, 190
    a = np.ones((h, w), np.float32) * 70
    a[:, :] = 55
    for k in range(0, w, 26):
        a[8:24, k:k + 13] = 230
        a[h - 24:h - 8, k:k + 13] = 230
    for c in range(6):
        ph = tiny_photo(180, 130, rng, "facade")
        a[30:160, 10 + c * 196:190 + c * 196] = 255 - ph * 0.8
    img = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).convert("RGB")
    t = np.asarray(img).astype(np.float32) * np.array([1.0, 0.82, 0.62])   # orange-brown base
    save(Image.fromarray(np.clip(t, 0, 255).astype(np.uint8)), "negatives.png")


def chem_labels():
    for name, title, sub, col in [("label_dev.png", "D-76", "DEVELOPER", (230, 200, 60)),
                                  ("label_stop.png", "STOP BATH", "Acetic acid 28%", (220, 220, 210)),
                                  ("label_fix.png", "FIXER", "Hypo - rapid", (200, 215, 225)),
                                  ("label_cyan.png", "POTASSIUM", "CYANIDE  - POISON", (235, 228, 205))]:
        img = paper(400, 300, col, noise=6, yellow=1.2, seed=len(name))
        d = ImageDraw.Draw(img)
        d.rectangle((14, 14, 386, 286), outline=(40, 40, 40), width=4)
        f1, f2 = font(SANS, 70), font(SANS_M, 36)
        d.text(((400 - d.textlength(title, font=f1)) / 2, 50), title, font=f1, fill=(25, 25, 25))
        d.text(((400 - d.textlength(sub, font=f2)) / 2, 150), sub, font=f2, fill=(25, 25, 25))
        if "CYANIDE" in sub:
            d.text((120, 200), "X  TOXIC", font=font(SANS, 40), fill=(170, 20, 20))
        save(img.filter(ImageFilter.GaussianBlur(0.5)), name)


# ------------------------------------------------------------------ office: drawer label, folder, stamp

def drawer_label():
    img = paper(600, 200, (236, 229, 205), noise=6, yellow=1.0, seed=4)
    d = ImageDraw.Draw(img)
    f = font(TYPE, 64)
    s = "TOMORROW'S FILES"
    ink_text(d, ((600 - d.textlength(s, font=f)) / 2, 62), s, f, (28, 26, 30), jitter=2.0)
    save(img.filter(ImageFilter.GaussianBlur(0.4)), "drawer_label.png")


def folder():
    """Front of a manila case folder: typed tab label, red rubber stamp with tomorrow's date, ring stain."""
    W, H = 1300, 1000
    img = paper(W, H, (196, 162, 108), noise=9, yellow=1.4, seed=11)
    d = ImageDraw.Draw(img)
    # typed label sticker
    lab = paper(620, 150, (240, 236, 222), noise=4, seed=12)
    ld = ImageDraw.Draw(lab)
    ink_text(ld, (24, 22), "CASE 01 - VALE, Irene", font(TYPE, 40), (25, 25, 30), jitter=1.5)
    ink_text(ld, (24, 82), "Flat 2B, Harrow Court", font(TYPE, 34), (25, 25, 30), jitter=1.5)
    img.paste(lab, (80, 80))
    # rubber stamp (rotated, uneven ink)
    st = Image.new("L", (760, 300), 0)
    sd = ImageDraw.Draw(st)
    sd.rectangle((8, 8, 752, 292), outline=255, width=10)
    sd.text((40, 30), "DATED", font=font(SANS, 70), fill=255)
    sd.text((40, 120), "THU 18 OCT 1979", font=font(SANS, 110), fill=255)
    st = st.rotate(-7, expand=True, resample=Image.BICUBIC)
    m = np.asarray(st).astype(np.float32) / 255
    rng = np.random.default_rng(5)
    nz = rng.random(m.shape)
    blot = np.asarray(Image.fromarray((rng.random((m.shape[0] // 8, m.shape[1] // 8)) * 255).astype(np.uint8))
                      .resize(m.shape[::-1], Image.BILINEAR)).astype(np.float32) / 255
    m = m * np.clip(0.35 + blot * 0.9, 0, 1) * (nz > 0.08)
    a = np.asarray(img).astype(np.float32)
    ox, oy = 420, 560
    sub = a[oy:oy + m.shape[0], ox:ox + m.shape[1]]
    mm = m[:sub.shape[0], :sub.shape[1], None]
    a[oy:oy + m.shape[0], ox:ox + m.shape[1]] = sub * (1 - mm * 0.85) + np.array([170, 25, 30]) * mm * 0.85
    # tea/coffee ring
    yy, xx = np.mgrid[:H, :W]
    rr = np.hypot(xx - 1050, yy - 300)
    ring = np.exp(-((rr - 85) ** 2) / (2 * 4 ** 2)) * 0.6 + (rr < 85) * 0.08
    a -= ring[..., None] * np.array([30, 45, 60])
    # handwritten note
    img = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    d = ImageDraw.Draw(img)
    d.text((90, 300), "has not happened yet", font=font(HAND, 60), fill=(40, 45, 90))
    save(img.filter(ImageFilter.GaussianBlur(0.5)), "folder_front.png")


def calendar():
    img = paper(600, 900, (238, 236, 228), noise=5, yellow=0.6, seed=21)
    d = ImageDraw.Draw(img)
    # picture block (a harbour, flat colours)
    d.rectangle((30, 30, 570, 400), fill=(120, 140, 150))
    d.rectangle((30, 260, 570, 400), fill=(70, 90, 100))
    for k in range(6):
        d.rectangle((60 + k * 85, 200 - k * 7, 110 + k * 85, 262), fill=(90, 80, 70))
    d.text((40, 410), "OCTOBER 1979", font=font(SANS, 52), fill=(160, 40, 40))
    days = "M T W T F S S".split()
    f = font(SANS_M, 30)
    for i, s in enumerate(days):
        d.text((50 + i * 75, 490), s, font=f, fill=(60, 60, 60))
    day = 1
    col = 0   # 1 Oct 1979 was a Monday
    row = 0
    while day <= 31:
        x, y = 50 + col * 75, 540 + row * 60
        d.text((x, y), str(day), font=f, fill=(30, 30, 30))
        if day < 18:
            d.line((x - 4, y + 4, x + 34, y + 32), fill=(40, 60, 140), width=2)
        if day == 18:
            d.ellipse((x - 12, y - 8, x + 46, y + 42), outline=(170, 30, 30), width=3)
        day += 1
        col += 1
        if col == 7:
            col, row = 0, row + 1
    d.text((300, 845), "Martin late shift", font=font(HAND, 36), fill=(40, 50, 120))
    save(img, "calendar.png")


def newspaper():
    img = paper(900, 1250, (222, 216, 198), noise=7, yellow=1.0, seed=31)
    d = ImageDraw.Draw(img)
    d.text((40, 30), "THE HARBOUR EVENING POST", font=font(SANS, 70), fill=(25, 25, 25))
    d.line((40, 120, 860, 120), fill=(30, 30, 30), width=3)
    d.text((40, 140), "Thursday, 18 October 1979   5p", font=font(SANS_M, 26), fill=(40, 40, 40))
    d.text((40, 190), "DOCKS STRIKE TALKS", font=font(SANS, 84), fill=(20, 20, 20))
    d.text((40, 285), "GO ON INTO NIGHT", font=font(SANS, 84), fill=(20, 20, 20))
    d.rectangle((40, 400, 470, 700), fill=(110, 110, 105))
    rng = np.random.default_rng(2)
    f = font(SANS_M, 18)
    for col in range(3):
        x = 40 + col * 280 if col else 490
        y0 = 400 if col == 0 else 400
        if col == 0:
            y0 = 720
            x = 40
        for ln in range(40 if col else 25):
            n = int(rng.integers(18, 32))
            s = " ".join("".join(chr(97 + int(c)) for c in rng.integers(0, 26, int(rng.integers(2, 8)))) for _ in range(n // 5))
            d.text((x, y0 + ln * 22), s[:30], font=f, fill=(60, 60, 60))
    save(img.filter(ImageFilter.GaussianBlur(0.7)), "newspaper.png")


def logbook():
    img = paper(900, 650, (236, 233, 222), noise=5, yellow=0.6, seed=41)
    d = ImageDraw.Draw(img)
    for y in range(80, 650, 34):
        d.line((0, y, 900, y), fill=(150, 170, 200), width=1)
    d.line((90, 0, 90, 650), fill=(200, 120, 120), width=2)
    d.text((100, 30), "VISITORS - Thurs", font=font(SANS, 34), fill=(40, 40, 40))
    entries = ["21.05  Mr Hurst - post", "21.15  Nurse 2D out", "21.30  Rounds - all quiet",
               "22.10  Engineer?? no show", "22.40  lift stuck 1-2 again", "23.00  Rounds", "23.31  M. Vale in"]
    f = font(HAND, 38)
    for i, e in enumerate(entries):
        d.text((100, 84 + i * 34 - 6), e, font=f, fill=(30, 40, 100))
    save(img, "logbook.png")


# ------------------------------------------------------------------ from renders

def cctv(src):
    """Grainy monochrome CCTV still (camera over the stair) with timestamp burn-in and scanlines."""
    im = Image.open(src).convert("L").resize((640, 480), Image.BILINEAR)
    a = np.asarray(im).astype(np.float32) / 255
    a = np.clip(a * 1.6 + 0.04, 0, 1) ** 0.8
    rng = np.random.default_rng(7)
    a = np.asarray(Image.fromarray((a * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2))).astype(np.float32) / 255
    a += rng.normal(0, 0.06, a.shape)
    a *= 1 - 0.18 * (np.arange(480) % 3 == 0)[:, None]
    img = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).convert("RGB")
    d = ImageDraw.Draw(img)
    f = font(SANS_M, 26)
    d.text((20, 430), "CAM 2  STAIR 1-2", font=f, fill=(235, 235, 235))
    d.text((440, 430), "23:31:07", font=f, fill=(235, 235, 235))
    save(img, "cctv.png")


def photo(src):
    """Crime-scene print: flash-lit B&W, white border, evidence number."""
    im = Image.open(src).convert("L")
    w, h = 800, 560
    im = im.resize((w, h), Image.BILINEAR)
    a = np.asarray(im).astype(np.float32) / 255
    a = np.clip((a - 0.03) * 1.5, 0, 1) ** 0.9
    a += np.random.default_rng(1).normal(0, 0.03, a.shape)
    yy, xx = np.mgrid[:h, :w]
    a *= 1 - 0.45 * (np.hypot((xx - w / 2) / w, (yy - h / 2) / h) * 1.6) ** 2   # flash fall-off
    pic = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8))
    out = Image.new("L", (w + 60, h + 120), 238)
    out.paste(pic, (30, 30))
    d = ImageDraw.Draw(out)
    d.text((34, h + 44), "EXHIBIT 4  -  2B kitchen  23:52", font=font(TYPE, 34), fill=40)
    save(out.convert("RGB"), "crime_photo.png")


def street_night():
    """What you see through wired glass from the lobby: wet street, a sodium lamp, the terrace opposite."""
    W, H = 1200, 900
    rng = np.random.default_rng(17)
    yy, xx = np.mgrid[:H, :W].astype(np.float32)
    a = np.zeros((H, W, 3), np.float32)
    sky = np.clip(1 - yy / (H * 0.5), 0, 1)[..., None] * np.array([0.10, 0.07, 0.05])
    a += sky + 0.01
    # terrace opposite: dark mass with a few lit windows
    top = H * 0.18
    a[int(top):int(H * 0.62)] = np.array([0.025, 0.02, 0.018])
    for i in range(7):
        for j in range(2):
            x0, y0 = 60 + i * 165, int(H * 0.25 + j * 140)
            v = 0.5 if rng.random() < 0.18 else 0.03
            a[y0:y0 + 90, x0:x0 + 60] = np.array([1.0, 0.7, 0.4]) * v
    # sodium lamp, its halo, and the wet road reflecting it
    lx, ly = W * 0.7, H * 0.12
    halo = np.exp(-(((xx - lx) ** 2 + (yy - ly) ** 2) / (2 * 120 ** 2)))
    a += halo[..., None] * np.array([1.0, 0.45, 0.08]) * 1.4
    road = (yy > H * 0.62)
    streak = np.exp(-((xx - lx) ** 2) / (2 * 40 ** 2)) * np.clip((yy - H * 0.62) / (H * 0.38), 0, 1) ** 0.5
    a += (road * streak)[..., None] * np.array([1.0, 0.45, 0.08]) * 0.9
    a += road[..., None] * np.array([0.08, 0.04, 0.015])
    a += rng.normal(0, 0.01, a.shape)
    img = Image.fromarray((np.clip(a, 0, 1) ** (1 / 2.2) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(6))
    save(img, "street_night.png")


def main(argv):
    if argv and argv[0] == "cctv":
        cctv(argv[1])
        return 0
    if argv and argv[0] == "photo":
        photo(argv[1])
        return 0
    notices()
    police_tape()
    contact_sheet(11, "contact_1.png", sister_at=(2, 3))
    contact_sheet(12, "contact_2.png")
    contact_sheet(13, "contact_3.png")
    negatives()
    chem_labels()
    drawer_label()
    folder()
    calendar()
    newspaper()
    logbook()
    street_night()
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
