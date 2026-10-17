"""Harrow Court's printed dressing and brand repaints (owner audit 2026-10-17). Drawn by script, own work; fonts are the
project's OFL / Apache UI fonts (unity/Assets/Art/UI/Fonts: Barlow Semi Condensed, Special Elite).

    prints   Assets/Art/Environment/Harrow/Dressing/ (HarrowFixtures makes M_Harrow<name> from them):
             T_HarrowSpill_A        tea and milk spilled on the 2B kitchen lino (RGBA, a tide-marked puddle)
             T_HarrowUniform_A      the 2D nurse's uniform on its hanger: striped dress, white collar and belt, fob watch
             T_HarrowSheetMusic_A   Mr Hurst's sheet music, an open book of invented staves (no real score)
             T_HarrowContactSheet_A Harker's contact sheets: strips of small abstract frames, a grease-pencil ring
             T_HarrowFlagPrint_A    Ade's framed print of the Nigerian flag (a national flag: no trademark)
    brands   the scanned props' trademarks painted out (CLAUDE.md: no real brands in shipped art):
             T_PhTV_A               the set's "VTECH"-style badge and the rating plate's "TRRA" become HARLAND (invented)
             T_PhCigarettes_A       the "Kentucky Ace" red-and-white pack becomes WEXFORD SUPERKINGS (invented), bottle
                                    green and gold, its own layout

    tools/.venv/bin/python -m tools.hl.harrow_dressing [prints] [brands]
"""
from __future__ import annotations

import argparse
import datetime
import hashlib
import json
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[2]
HARROW = ROOT / "unity/Assets/Art/Environment/Harrow"
DRESS = HARROW / "Dressing"
PROPS = HARROW / "Props"
PROV = ROOT / "provenance/assets.jsonl"
FONTS = ROOT / "unity/Assets/Art/UI/Fonts"
SANS = FONTS / "BarlowSemiCondensed-SemiBold.ttf"
TYPE = FONTS / "SpecialElite-Regular.ttf"


def rgb(h: str) -> np.ndarray:
    return np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)], np.float32)


def save(arr: np.ndarray, path: Path, mode="RGB"):
    Image.fromarray((np.clip(arr, 0, 1) * 255 + 0.5).astype(np.uint8), mode).save(path, optimize=True)


def _rows() -> list[dict]:
    return [json.loads(l) for l in PROV.read_text(encoding="utf-8").splitlines() if l.strip()]


def rel(path: Path) -> str:
    return str(path.relative_to(ROOT / "unity"))


def row_for(path: Path) -> dict | None:
    r = rel(path)
    return next((x for x in _rows() if x.get("path") == r), None)


def log(path: Path, tool: str, licence: str, edits: str, extra: dict | None = None, keep: dict | None = None):
    """One provenance line per file (replacing its old one; re-read just before writing, other tools write here too).
    `keep`: the old line, whose source fields stay (an edit of a CC0 scan keeps its source and authors)."""
    rows = _rows()
    r = rel(path)
    row = dict(keep) if keep else {}
    row.update({"asset": path.stem, "path": r, "date": datetime.date.today().isoformat(), "tool": tool, "plan": "n/a",
                "licence": licence, "prompt": "none (no AI generation)", "human_edits": edits})
    row.update(extra or {})
    row["sha256"] = hashlib.sha256(path.read_bytes()).hexdigest()
    rows = [x for x in rows if x.get("path") != r]
    rows.append(row)
    PROV.write_text("".join(json.dumps(x, ensure_ascii=False) + "\n" for x in rows), encoding="utf-8")


def font(path: Path, size: int) -> ImageFont.FreeTypeFont:
    return ImageFont.truetype(str(path), size)


def _noise(shape, scale, seed):
    rng = np.random.default_rng(seed)
    small = rng.random((max(2, shape[0] // scale), max(2, shape[1] // scale))).astype(np.float32)
    return np.asarray(Image.fromarray((small * 255).astype(np.uint8)).resize((shape[1], shape[0]), Image.BICUBIC), np.float32) / 255


# ------------------------------------------------------------------ prints

def spill(px=512):
    """Tea with milk in it, spilled from the cup: an irregular puddle, a darker tide line where it dried, a splash tail and
    droplets; mostly transparent (the lino shows through)."""
    yy, xx = np.mgrid[0:px, 0:px].astype(np.float32) / px
    n1, n2 = _noise((px, px), 48, 7), _noise((px, px), 12, 8)
    d = np.sqrt(((xx - 0.42) / 0.33) ** 2 + ((yy - 0.5) / 0.26) ** 2)
    tail = np.exp(-(((yy - 0.52 - (xx - 0.7) * 0.25) / 0.05) ** 2)) * (xx > 0.55) * (xx < 0.95) * 0.9
    field = 1.15 - d + (n1 - 0.5) * 0.55 + (n2 - 0.5) * 0.12 + tail
    puddle = np.clip((field - 0.25) / 0.04, 0, 1)
    drops = np.zeros_like(puddle)
    rng = np.random.default_rng(11)
    for _ in range(14):
        cx, cy, rr = rng.uniform(0.1, 0.95), rng.uniform(0.15, 0.85), rng.uniform(0.006, 0.018)
        drops = np.maximum(drops, np.clip((rr - np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2)) / 0.003, 0, 1))
    mask = np.maximum(puddle, drops)
    blur = np.asarray(Image.fromarray((mask * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(3)), np.float32) / 255
    rim = np.clip(1 - np.abs(blur - 0.55) * 5, 0, 1) * (blur > 0.1)
    col = rgb("#B49468")[None, None] * (0.92 + 0.12 * n2[..., None])
    col = col * (1 - rim[..., None] * 0.35) + rgb("#6E5234") * rim[..., None] * 0.35
    alpha = np.clip(mask * (0.42 + 0.18 * n2) + rim * 0.3, 0, 0.85)
    out = np.concatenate([col, alpha[..., None]], -1)
    path = DRESS / "T_HarrowSpill_A.png"
    save(out, path, "RGBA")
    return path, "tea and milk puddle, tide line and droplets drawn by script (numpy noise)"


def uniform(w=256, h=512):
    """A 1970s NHS staff nurse's dress on a wire hanger, front view: pale-blue and white pinstripe, short sleeves, a white
    Peter Pan collar, a white elastic belt with a silver buckle, the fob watch pinned at the breast, a pen in the pocket.
    Transparent outside the garment (alpha cut-out)."""
    S = 2
    im = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    W, H = w * S, h * S
    cx = W / 2
    sh, waist, hem = 0.06 * H, 0.44 * H, 0.985 * H
    body = [(cx - 0.2 * W, sh), (cx - 0.42 * W, sh + 0.035 * H), (cx - 0.48 * W, 0.2 * H), (cx - 0.36 * W, 0.215 * H),
            (cx - 0.33 * W, waist), (cx - 0.44 * W, hem), (cx + 0.44 * W, hem), (cx + 0.33 * W, waist), (cx + 0.36 * W, 0.215 * H),
            (cx + 0.48 * W, 0.2 * H), (cx + 0.42 * W, sh + 0.035 * H), (cx + 0.2 * W, sh)]
    d.polygon(body, fill=(255, 255, 255, 255))
    mask = np.asarray(im, np.float32)[..., 3] / 255
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    stripe = ((xx / (0.035 * W)) % 1.0) < 0.42
    base = np.where(stripe[..., None], rgb("#EEF0F1"), rgb("#8EA8C6"))
    fold = 0.9 + 0.1 * np.sin(xx / W * np.pi * 7 + yy / H * 1.5) * np.clip((yy - waist) / (hem - waist), 0, 1)
    shade = (0.93 + 0.07 * np.cos((xx - cx) / W * np.pi)) * fold
    col = base * shade[..., None]
    out = Image.fromarray((np.concatenate([np.clip(col, 0, 1), mask[..., None]], -1) * 255).astype(np.uint8), "RGBA")
    d = ImageDraw.Draw(out)
    white, steel = (240, 241, 238, 255), (176, 180, 186, 255)
    # collar: two rounded flaps either side of the neck
    d.ellipse([cx - 0.19 * W, sh - 0.01 * H, cx + 0.01 * W, sh + 0.07 * H], fill=white)
    d.ellipse([cx - 0.01 * W, sh - 0.01 * H, cx + 0.19 * W, sh + 0.07 * H], fill=white)
    d.rectangle([cx - 0.008 * W, sh + 0.02 * H, cx + 0.008 * W, waist], fill=(214, 220, 226, 255))           # the placket
    for k in range(5):
        y = sh + 0.09 * H + k * 0.065 * H
        d.ellipse([cx - 0.014 * W, y, cx + 0.014 * W, y + 0.014 * W], fill=white)
    d.rectangle([cx - 0.335 * W, waist - 0.022 * H, cx + 0.335 * W, waist + 0.022 * H], fill=white)            # belt
    d.ellipse([cx - 0.09 * W, waist - 0.034 * H, cx + 0.09 * W, waist + 0.034 * H], fill=steel, outline=(120, 124, 130, 255), width=S * 2)
    # the fob watch on the left breast, hanging from its brooch
    bx, by = cx + 0.2 * W, sh + 0.11 * H
    d.line([bx, by, bx + 0.015 * W, by + 0.05 * H], fill=steel, width=S * 2)
    d.ellipse([bx - 0.012 * W, by - 0.01 * W, bx + 0.012 * W, by + 0.012 * W], fill=steel)
    fx, fy, fr = bx + 0.015 * W, by + 0.085 * H, 0.06 * W
    d.ellipse([fx - fr, fy - fr, fx + fr, fy + fr], fill=steel, outline=(110, 114, 120, 255), width=S * 2)
    d.ellipse([fx - fr * 0.78, fy - fr * 0.78, fx + fr * 0.78, fy + fr * 0.78], fill=(244, 242, 232, 255))
    d.line([fx, fy, fx, fy - fr * 0.55], fill=(20, 20, 20, 255), width=S)
    d.line([fx, fy, fx + fr * 0.4, fy + fr * 0.1], fill=(20, 20, 20, 255), width=S)
    # breast pocket and a pen
    px0, py0 = cx - 0.3 * W, sh + 0.12 * H
    d.rectangle([px0, py0, px0 + 0.16 * W, py0 + 0.07 * H], outline=(120, 140, 166, 255), width=S)
    d.rectangle([px0 + 0.05 * W, py0 - 0.035 * H, px0 + 0.07 * W, py0 + 0.02 * H], fill=(30, 40, 70, 255))
    out = out.resize((w, h), Image.LANCZOS)
    path = DRESS / "T_HarrowUniform_A.png"
    out.save(path, optimize=True)
    return path, "nurse's uniform dress, collar, belt and buckle, fob watch, pen: drawn by script (PIL)"


def sheet_music(px=512):
    """An open book of piano music: two cream pages of invented staves and notes (random, not a real score), a
    typewritten title, the gutter's shadow; drawn for a 0.31 x 0.23 m quad (pre-squashed to a square texture)."""
    W, H = 620, 460
    im = Image.new("RGB", (W, H), (226, 216, 190))
    d = ImageDraw.Draw(im)
    rng = np.random.default_rng(1957)
    for page in (0, 1):
        x0 = 22 + page * (W // 2)
        x1 = x0 + W // 2 - 44
        if page == 0:
            d.text((x0 + 40, 18), "Nocturne in E flat", fill=(40, 34, 28), font=font(TYPE, 20))
        for s in range(7):
            y = 62 + s * 54
            for k in range(5):
                d.line([x0, y + k * 6, x1, y + k * 6], fill=(70, 62, 52), width=1)
            d.line([x0, y, x0, y + 24], fill=(70, 62, 52), width=1)
            x = x0 + 14
            while x < x1 - 10:
                if rng.random() < 0.12:
                    d.line([x, y, x, y + 24], fill=(60, 52, 44), width=1)          # bar line
                    x += 8
                    continue
                ny = y + 24 - int(rng.integers(-4, 13)) * 3
                d.ellipse([x - 4, ny - 3, x + 4, ny + 3], fill=(30, 26, 22))
                up = ny > y + 12
                d.line([x + (3 if up else -3), ny, x + (3 if up else -3), ny + (-20 if up else 20)], fill=(30, 26, 22), width=1)
                x += int(rng.integers(12, 22))
    arr = np.asarray(im, np.float32) / 255
    xx = np.arange(W, dtype=np.float32) / W
    gutter = 1 - 0.28 * np.exp(-((xx - 0.5) / 0.03) ** 2)
    edge = 1 - 0.12 * (np.exp(-(xx / 0.02) ** 2) + np.exp(-((1 - xx) / 0.02) ** 2))
    arr = arr * (gutter * edge)[None, :, None] * (0.96 + 0.06 * _noise((H, W), 16, 3)[..., None])
    out = Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8)).resize((px, px), Image.LANCZOS)
    path = DRESS / "T_HarrowSheetMusic_A.png"
    out.save(path, optimize=True)
    return path, "invented staves and notes, typewritten title (Special Elite, Apache 2.0): drawn by script (PIL)"


def contact_sheet(px=512):
    """A photographer's contact sheet: six strips of six 35 mm frames on black paper, each frame an abstract grey study
    (light, a window, a figure-less corridor: no real photographs), sprocket edge numbers, one frame ringed in red
    grease pencil; drawn for a 0.2 x 0.25 m quad."""
    W, H = 400, 500
    im = Image.new("RGB", (W, H), (18, 17, 16))
    d = ImageDraw.Draw(im)
    rng = np.random.default_rng(1974)
    fw, fh = 56, 38
    for row in range(6):
        y0 = 30 + row * 76
        d.rectangle([12, y0 - 10, W - 12, y0 + fh + 14], fill=(34, 32, 30))
        for col in range(6):
            x0 = 20 + col * 62
            g = rng.uniform(0.25, 0.8)
            fr = np.full((fh, fw), g, np.float32)
            yy, xx = np.mgrid[0:fh, 0:fw].astype(np.float32)
            kind = rng.integers(0, 3)
            if kind == 0:          # a window: a bright rectangle with a cross bar
                wx, wy = rng.integers(8, 30), rng.integers(4, 14)
                fr[wy:wy + 18, wx:wx + 16] = 0.95
                fr[wy + 8:wy + 10, wx:wx + 16] = 0.2
            elif kind == 1:        # a corridor: converging dark lines
                fr *= 0.6 + 0.4 * np.abs((xx - fw / 2) / (fw / 2))
            else:                  # a stair: diagonal bands
                fr *= 0.7 + 0.3 * (((xx + yy) // 6) % 2)
            fr = np.clip(fr + rng.normal(0, 0.04, fr.shape), 0, 1)
            im.paste(Image.fromarray((fr * 255).astype(np.uint8)).convert("RGB"), (x0, y0))
            d.text((x0 + 18, y0 + fh + 2), f"{row * 6 + col + 1}", fill=(170, 150, 90), font=font(SANS, 9))
    rx, ry = 20 + 3 * 62 - 6, 30 + 2 * 76 - 8
    d.ellipse([rx, ry, rx + fw + 12, ry + fh + 16], outline=(196, 40, 30), width=3)
    out = im.resize((px, px), Image.LANCZOS)
    path = DRESS / "T_HarrowContactSheet_A.png"
    out.save(path, optimize=True)
    return path, "contact sheet of abstract grey frames (no photographs), edge numbers (Barlow, OFL), grease-pencil ring: drawn by script"


def flag_print(px=512):
    """Ade's framed print: the Nigerian flag (green, white, green: a national flag, no trademark) on a cream mount in a
    dark wooden frame, a little faded; drawn for a 0.42 x 0.32 m quad."""
    W, H = 420, 320
    im = Image.new("RGB", (W, H), (58, 38, 24))
    d = ImageDraw.Draw(im)
    d.rectangle([18, 18, W - 19, H - 19], fill=(222, 212, 188))
    fx0, fy0, fx1, fy1 = 70, 62, W - 71, H - 82
    third = (fx1 - fx0) / 3
    d.rectangle([fx0, fy0, fx0 + third, fy1], fill=(36, 120, 74))
    d.rectangle([fx0 + third, fy0, fx0 + 2 * third, fy1], fill=(236, 234, 226))
    d.rectangle([fx0 + 2 * third, fy0, fx1, fy1], fill=(36, 120, 74))
    d.rectangle([fx0, fy0, fx1, fy1], outline=(150, 140, 120), width=1)
    d.text((W / 2, fy1 + 26), "NIGERIA  1 October 1960", fill=(70, 60, 48), font=font(TYPE, 18), anchor="mm")
    arr = np.asarray(im, np.float32) / 255
    arr = arr * (0.95 + 0.07 * _noise((H, W), 20, 5)[..., None])
    bevel = np.zeros((H, W), np.float32)
    bevel[:6, :] += 0.15; bevel[:, :6] += 0.15; bevel[-6:, :] -= 0.15; bevel[:, -6:] -= 0.15
    arr = arr * (1 + bevel[..., None])
    out = Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8)).resize((px, px), Image.LANCZOS)
    path = DRESS / "T_HarrowFlagPrint_A.png"
    out.save(path, optimize=True)
    return path, "framed print of the Nigerian national flag with a typed caption (Special Elite, Apache 2.0): drawn by script"


def prints():
    DRESS.mkdir(parents=True, exist_ok=True)
    for fn in (spill, uniform, sheet_music, contact_sheet, flag_print):
        path, edits = fn()
        log(path, tool="tools/hl/harrow_dressing.py (PIL, numpy)", licence="own work",
            edits=f"Harrow Court dressing (owner audit 2026-10-17): {edits}")
        print(f"[harrow_dressing] {rel(path)}")


# ------------------------------------------------------------------ brands

def _fill_text_box(im: Image.Image, box, fill, text, fnt, colour, rotate=0, stretch=1.0):
    """Paints a box with `fill` (a colour, or None to keep) and writes `text` centred in it, turned by `rotate`."""
    x0, y0, x1, y1 = box
    w, h = x1 - x0, y1 - y0
    if fill is not None:
        ImageDraw.Draw(im).rectangle(box, fill=fill)
    if not text:
        return
    tw, th = (w, h) if rotate in (0, 180) else (h, w)
    layer = Image.new("RGBA", (int(tw * 4), int(th * 4)), (0, 0, 0, 0))
    ld = ImageDraw.Draw(layer)
    size = fnt.size
    while size > 6:                                         # shrink to fit the box (88 % wide, 80 % high)
        l, t, r, b = ld.textbbox((0, 0), text, font=fnt, anchor="lt")
        if r - l <= layer.width * 0.88 and b - t <= layer.height * 0.8:
            break
        size = int(size * 0.9)
        fnt = ImageFont.truetype(fnt.path, size)
    ld.text((layer.width / 2, layer.height / 2), text, fill=colour, font=fnt, anchor="mm")
    layer = layer.resize((max(1, int(tw)), max(1, int(th))), Image.LANCZOS)
    if rotate:
        layer = layer.rotate(rotate, expand=True)
    im.alpha_composite(layer, (int(x0), int(y0))) if im.mode == "RGBA" else im.paste(layer, (int(x0), int(y0)), layer)


def tv():
    """T_PhTV_A (Poly Haven Television_01): the front badge, the side badge and the rating plate's maker painted out and
    lettered HARLAND, an invented maker; the normal map's raised letters smoothed under them."""
    path = PROPS / "T_PhTV_A.png"
    old = row_for(path)
    im = Image.open(path).convert("RGB")
    a = np.asarray(im, np.float32)

    def median(box):
        x0, y0, x1, y1 = box
        return tuple(int(v) for v in np.median(a[y0:y1, x0:x1].reshape(-1, 3), 0))

    front = (379, 709, 476, 730)            # inside the badge's frame
    side = (513, 758, 535, 849)
    plate = (853, 51, 880, 117)
    fcol, scol, pcol = median((440, 712, 474, 728)), median((513, 735, 535, 755)), median((854, 52, 858, 116))
    _fill_text_box(im, front, fcol, "HARLAND", font(SANS, 64), (150, 150, 146, 255))
    _fill_text_box(im, side, scol, "HARLAND", font(SANS, 64), (178, 176, 170, 255), rotate=90)
    _fill_text_box(im, plate, pcol, "HARLAND  22-T", font(SANS, 40), (40, 40, 40, 255), rotate=270)
    im.save(path, optimize=True)
    npath = PROPS / "T_PhTV_N.png"
    n = Image.open(npath).convert("RGB")
    for box in (front, side, plate):
        flat = Image.new("RGB", (box[2] - box[0], box[3] - box[1]), (128, 128, 255))
        n.paste(flat, box[:2])
    n.save(npath, optimize=True)
    edits = (old or {}).get("human_edits", "") + "; trademark removed (owner audit 2026-10-17): the VTECH-style badges and the TRRA plate painted out and lettered HARLAND (invented maker, Barlow Semi Condensed OFL), the normal map flattened under them"
    log(path, tool=(old or {}).get("tool", "") + " + tools/hl/harrow_dressing.py (PIL)", licence=(old or {}).get("licence", ""), edits=edits, keep=old)
    nold = row_for(npath)
    log(npath, tool=(nold or {}).get("tool", "") + " + tools/hl/harrow_dressing.py (PIL)", licence=(nold or {}).get("licence", ""),
        edits=(nold or {}).get("human_edits", "") + "; flattened under the repainted badges (trademark removed)", keep=nold)
    print(f"[harrow_dressing] {rel(path)}, {rel(npath)}")


# The Kentucky Ace atlas (512 px), in pixels: (box, kind, text, rotation). "panel": the pack's white label faces, become
# cream with a gold double rule and green lettering; "band": its red faces, become bottle green with gold lettering.
CIG_BOXES = [
    ((41, 381, 127, 504), "panel", "WEXFORD", 0),          # front face
    ((7, 384, 40, 504), "band", "WEXFORD", 90),            # front's left side
    ((128, 380, 168, 504), "band", "SUPERKINGS", 270),     # front's right side
    ((215, 374, 300, 504), "panel", "WEXFORD", 180),       # back face (upside down in the atlas)
    ((170, 374, 214, 504), "band", "20", 180),             # back's left side
    ((301, 374, 343, 504), "band", "SUPERKINGS", 270),     # back's right side
    ((212, 339, 304, 375), "band", "WEXFORD", 180),        # the lid's front band
    ((0, 302, 172, 366), "band", "WEXFORD", 180),          # the top flap
    ((446, 18, 511, 84), "panel", "WEXFORD", 0),           # the lid's face
    ((446, 84, 511, 120), "band", "WEXFORD", 0),
    ((462, 112, 500, 150), "band", None, 0),
    ((446, 190, 511, 246), "band", None, 0),
    ((446, 246, 511, 306), "panel", "WEXFORD", 270),
    ((446, 306, 511, 333), "band", "SUPERKINGS", 180),
    ((167, 165, 210, 206), "band", None, 0),               # the side flap's red
    ((165, 206, 200, 300), "panel", "WEXFORD", 270),       # the side flap's white strip with the crest
    ((165, 295, 210, 340), "band", None, 0),
]
GREEN, GOLD, CREAM = (30, 74, 51), (201, 166, 74), (232, 222, 196)


def cigarettes():
    """T_PhCigarettes_A (Poly Haven cigarette_pack): the "Kentucky Ace" red-and-white trade dress repainted as an invented
    1970s British brand, WEXFORD SUPERKINGS: a bottle-green pack, a cream label with a gold double rule, gold lettering;
    every remaining red of the old print turned green. The cigarettes and filters inside are left as they are."""
    path = PROPS / "T_PhCigarettes_A.png"
    old = row_for(path)
    im = Image.open(path).convert("RGBA")
    a = np.asarray(im, np.float32) / 255
    rgbv = a[..., :3]
    mx, mn = rgbv.max(-1), rgbv.min(-1)
    sat = (mx - mn) / (mx + 1e-6)
    red = (rgbv[..., 0] > rgbv[..., 1] * 1.6) & (rgbv[..., 0] > rgbv[..., 2] * 1.4) & (mx < 0.7) & (sat > 0.4)
    l = (rgbv @ np.array([0.2126, 0.7152, 0.0722], np.float32))
    shade = np.clip(l / max(float(l[red].mean()) if red.any() else 0.2, 1e-3), 0.6, 1.4)
    g = np.array(GREEN, np.float32) / 255
    rgbv = np.where(red[..., None], g * shade[..., None], rgbv)
    bg = mx < 0.04                                                   # outside the UV islands
    im = Image.fromarray((np.concatenate([rgbv, a[..., 3:]], -1) * 255).astype(np.uint8), "RGBA")
    for box, kind, text, rot in CIG_BOXES:
        x0, y0, x1, y1 = box
        layer = Image.new("RGBA", im.size, (0, 0, 0, 0))
        ld = ImageDraw.Draw(layer)
        if kind == "panel":
            ld.rectangle(box, fill=CREAM + (255,))
            for inset, wdt in ((3, 1), (6, 1)):
                ld.rectangle([x0 + inset, y0 + inset, x1 - inset, y1 - inset], outline=GOLD + (255,), width=wdt)
            colour = GREEN + (255,)
        else:
            ld.rectangle(box, fill=GREEN + (255,))
            ld.line([x0, y0 + 2, x1, y0 + 2], fill=GOLD + (255,), width=1)
            ld.line([x0, y1 - 3, x1, y1 - 3], fill=GOLD + (255,), width=1)
            colour = GOLD + (255,)
        if text:
            inner = (x0 + 7, y0 + 7, x1 - 7, y1 - 7) if kind == "panel" else (x0 + 2, y0 + 4, x1 - 2, y1 - 4)
            if kind == "panel" and rot in (0, 180) and (inner[3] - inner[1]) > 40:
                # the face: the name, a gold rule, SUPERKINGS, a small shield
                h = inner[3] - inner[1]
                top = (inner[0], inner[1] + int(h * (0.18 if rot == 0 else 0.52)), inner[2], inner[1] + int(h * (0.42 if rot == 0 else 0.76)))
                sub = (inner[0], inner[1] + int(h * (0.5 if rot == 0 else 0.3)), inner[2], inner[1] + int(h * (0.6 if rot == 0 else 0.4)))
                _fill_text_box(layer, top, None, text, font(SANS, 72), colour, rotate=rot)
                _fill_text_box(layer, sub, None, "SUPERKINGS", font(SANS, 40), GOLD + (255,), rotate=rot)
                sy = inner[1] + int(h * (0.7 if rot == 0 else 0.1))
                cxm = (inner[0] + inner[2]) // 2
                ImageDraw.Draw(layer).polygon([(cxm - 7, sy), (cxm + 7, sy), (cxm + 7, sy + 8), (cxm, sy + 14), (cxm - 7, sy + 8)], fill=GOLD + (255,))
            else:
                _fill_text_box(layer, inner, None, text, font(SANS, 64), colour, rotate=rot)
        # only over the island's pixels (keep the atlas's black outside)
        m = np.asarray(layer, np.float32)[..., 3] / 255
        m[bg] = 0
        layer.putalpha(Image.fromarray((m * 255).astype(np.uint8)))
        im.alpha_composite(layer)
    im.convert("RGB").save(path, optimize=True)
    npath = PROPS / "T_PhCigarettes_N.png"
    n = Image.open(npath).convert("RGB")
    narr = np.asarray(n).copy()
    for box, _, _, _ in CIG_BOXES:
        x0, y0, x1, y1 = box
        narr[y0:y1, x0:x1] = (128, 128, 255)                    # the old print's embossing gone
    Image.fromarray(narr).save(npath, optimize=True)
    edits = (old or {}).get("human_edits", "") + "; trademark removed (owner audit 2026-10-17): the Kentucky Ace red-and-white trade dress repainted as WEXFORD SUPERKINGS (invented brand): bottle green and gold, cream label, Barlow Semi Condensed (OFL)"
    log(path, tool=(old or {}).get("tool", "") + " + tools/hl/harrow_dressing.py (PIL)", licence=(old or {}).get("licence", ""), edits=edits, keep=old)
    nold = row_for(npath)
    log(npath, tool=(nold or {}).get("tool", "") + " + tools/hl/harrow_dressing.py (PIL)", licence=(nold or {}).get("licence", ""),
        edits=(nold or {}).get("human_edits", "") + "; flattened under the repainted label (trademark removed)", keep=nold)
    print(f"[harrow_dressing] {rel(path)}, {rel(npath)}")


def brands():
    for fn, path in ((tv, PROPS / "T_PhTV_A.png"), (cigarettes, PROPS / "T_PhCigarettes_A.png")):
        if "trademark removed" in ((row_for(path) or {}).get("human_edits", "")):
            print(f"[harrow_dressing] {rel(path)}: already repainted (restore the original to redo)")
            continue
        fn()


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("what", nargs="*", default=["prints"], choices=["prints", "brands"])
    a = ap.parse_args(argv)
    for w in a.what:
        {"prints": prints, "brands": brands}[w]()


if __name__ == "__main__":
    main()
