"""HUD icons, drawn here (own work): white line icons on transparent, supersampled 4x for smooth edges.
    tools/.venv/bin/python -m tools.hl.icons   ->  unity/Assets/Art/UI/Icons/ic_*.png (128 px)"""
from __future__ import annotations

import math
from pathlib import Path

from PIL import Image, ImageDraw

OUT = Path(__file__).resolve().parents[2] / "unity/Assets/Art/UI/Icons"
S, SS = 128, 4               # final size, supersampling
W = S * SS
LINE = int(7 * SS)           # stroke at final size: 7 px


def canvas():
    im = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)


def p(x, y):
    return (x * W, y * W)


def line(d, pts, width=LINE):
    pts = [p(*q) for q in pts]
    d.line(pts, fill="white", width=width, joint="curve")
    for q in (pts[0], pts[-1]):
        r = width / 2
        d.ellipse((q[0] - r, q[1] - r, q[0] + r, q[1] + r), fill="white")


# Icons the HUD builds in code at runtime (no scene field to hold them) are loaded from Resources.
RUNTIME_OUT = Path(__file__).resolve().parents[2] / "unity/Assets/Resources/UI"


def save(im, name, out=None):
    out = out or OUT
    out.mkdir(parents=True, exist_ok=True)
    im.resize((S, S), Image.LANCZOS).save(out / f"ic_{name}.png")


def door_open():
    im, d = canvas()
    line(d, [(0.28, 0.86), (0.28, 0.14), (0.72, 0.14), (0.72, 0.86)])           # frame
    d.polygon([p(0.28, 0.14), p(0.56, 0.24), p(0.56, 0.94), p(0.28, 0.86)], fill="white")   # leaf swung in
    d.ellipse((*p(0.47, 0.53), *p(0.52, 0.58)), fill=(0, 0, 0, 0))
    line(d, [(0.18, 0.86), (0.82, 0.86)])
    save(im, "door_open")


def door_closed():
    im, d = canvas()
    line(d, [(0.28, 0.86), (0.28, 0.14), (0.72, 0.14), (0.72, 0.86)])
    line(d, [(0.18, 0.86), (0.82, 0.86)])
    d.ellipse((*p(0.6, 0.48), *p(0.67, 0.55)), fill="white")                  # knob
    save(im, "door_closed")


def figure(crouch):
    im, d = canvas()
    if crouch:
        d.ellipse((*p(0.5, 0.2), *p(0.66, 0.36)), fill="white")
        line(d, [(0.54, 0.4), (0.4, 0.58), (0.56, 0.68)])                      # bent back, hip
        line(d, [(0.4, 0.58), (0.62, 0.62), (0.62, 0.84)])                     # thigh, shin
        line(d, [(0.56, 0.68), (0.36, 0.76), (0.4, 0.86)])
        line(d, [(0.5, 0.46), (0.68, 0.52)])                                   # arm
    else:
        d.ellipse((*p(0.42, 0.1), *p(0.58, 0.26)), fill="white")
        line(d, [(0.5, 0.32), (0.5, 0.6)])
        line(d, [(0.5, 0.6), (0.4, 0.88)])
        line(d, [(0.5, 0.6), (0.6, 0.88)])
        line(d, [(0.34, 0.46), (0.5, 0.36), (0.66, 0.46)])
    save(im, "crouch" if crouch else "stand")


def sprint():
    im, d = canvas()
    for y in (0.38, 0.6):
        line(d, [(0.26, y + 0.12), (0.5, y - 0.1), (0.74, y + 0.12)], width=int(9 * SS))
    save(im, "sprint")


def lock():
    im, d = canvas()
    d.rounded_rectangle((*p(0.26, 0.46), *p(0.74, 0.86)), radius=0.06 * W, fill="white")
    d.arc((*p(0.34, 0.18), *p(0.66, 0.62)), 180, 360, fill="white", width=LINE)
    line(d, [(0.34, 0.4), (0.34, 0.48)])
    line(d, [(0.66, 0.4), (0.66, 0.48)])
    d.ellipse((*p(0.46, 0.6), *p(0.54, 0.68)), fill=(0, 0, 0, 0))
    save(im, "lock")


def gear():
    im, d = canvas()
    c, teeth = 0.5, 8
    for i in range(teeth):
        a = 2 * math.pi * i / teeth
        x, y = c + 0.33 * math.cos(a), c + 0.33 * math.sin(a)
        d.regular_polygon((x * W, y * W, 0.085 * W), 4, rotation=math.degrees(a) + 45, fill="white")
    d.ellipse((*p(0.2, 0.2), *p(0.8, 0.8)), fill="white")
    d.ellipse((*p(0.38, 0.38), *p(0.62, 0.62)), fill=(0, 0, 0, 0))
    save(im, "settings")


def map_icon():
    im, d = canvas()
    pts = [(0.14, 0.24), (0.38, 0.14), (0.62, 0.24), (0.86, 0.14), (0.86, 0.76), (0.62, 0.86), (0.38, 0.76), (0.14, 0.86), (0.14, 0.24)]
    line(d, pts)
    line(d, [(0.38, 0.14), (0.38, 0.76)])
    line(d, [(0.62, 0.24), (0.62, 0.86)])
    save(im, "map")


def arrow():
    im, d = canvas()
    d.polygon([p(0.5, 0.08), p(0.84, 0.88), p(0.5, 0.7), p(0.16, 0.88)], fill="white")
    save(im, "player")


def check():
    im, d = canvas()
    line(d, [(0.22, 0.52), (0.42, 0.72), (0.8, 0.3)], width=int(11 * SS))
    save(im, "check")


def close():
    im, d = canvas()
    line(d, [(0.26, 0.26), (0.74, 0.74)], width=int(9 * SS))
    line(d, [(0.74, 0.26), (0.26, 0.74)], width=int(9 * SS))
    save(im, "close")


def headphones():
    im, d = canvas()
    d.arc((*p(0.18, 0.16), *p(0.82, 0.8)), 180, 360, fill="white", width=LINE)
    for x0 in (0.14, 0.7):
        d.rounded_rectangle((*p(x0, 0.5), *p(x0 + 0.16, 0.84)), radius=0.05 * W, fill="white")
    save(im, "headphones")


def back():
    im, d = canvas()
    line(d, [(0.62, 0.2), (0.32, 0.5), (0.62, 0.8)], width=int(10 * SS))
    save(im, "back")


def board():
    """The case board: a pinned card with lines of text and a thread."""
    im, d = canvas()
    line(d, [(0.14, 0.18), (0.86, 0.18), (0.86, 0.82), (0.14, 0.82), (0.14, 0.18)])
    for y in (0.36, 0.5, 0.64):
        line(d, [(0.28, y), (0.6, y)])
    d.ellipse([p(0.66, 0.3), p(0.78, 0.42)], fill="white")
    save(im, "board")


def read():
    """Read a clue: an open page."""
    im, d = canvas()
    line(d, [(0.5, 0.22), (0.5, 0.8)])
    line(d, [(0.5, 0.22), (0.14, 0.16), (0.14, 0.74), (0.5, 0.8), (0.86, 0.74), (0.86, 0.16), (0.5, 0.22)])
    for y in (0.36, 0.5):
        line(d, [(0.24, y), (0.4, y + 0.02)])
        line(d, [(0.6, y + 0.02), (0.76, y)])
    save(im, "read")


def hand():
    """Take an object."""
    im, d = canvas()
    line(d, [(0.3, 0.86), (0.24, 0.5), (0.3, 0.44), (0.36, 0.52), (0.36, 0.2), (0.44, 0.16), (0.5, 0.2), (0.5, 0.46),
             (0.5, 0.16), (0.58, 0.14), (0.64, 0.18), (0.64, 0.46), (0.64, 0.24), (0.72, 0.22), (0.78, 0.28), (0.78, 0.6), (0.7, 0.86)])
    save(im, "take")


def hide():
    """Hide: a figure ducking behind a half-closed door."""
    im, d = canvas()
    line(d, [(0.62, 0.12), (0.62, 0.88)])
    line(d, [(0.62, 0.12), (0.86, 0.2), (0.86, 0.8), (0.62, 0.88)])
    d.ellipse([p(0.3, 0.26), p(0.46, 0.42)], fill="white")
    line(d, [(0.38, 0.44), (0.38, 0.66), (0.26, 0.86)])
    line(d, [(0.38, 0.66), (0.5, 0.86)])
    line(d, [(0.22, 0.54), (0.38, 0.5), (0.54, 0.56)])
    save(im, "hide")


def leave():
    """Leave the hiding place: an arrow out of a door frame."""
    im, d = canvas()
    line(d, [(0.4, 0.14), (0.14, 0.14), (0.14, 0.86), (0.4, 0.86)])
    line(d, [(0.36, 0.5), (0.86, 0.5)])
    line(d, [(0.68, 0.32), (0.86, 0.5), (0.68, 0.68)])
    save(im, "leave")


def torch(on):
    """The torch switch: a hand torch pointing up-right; lit, three rays from the lens."""
    im, d = canvas()
    line(d, [(0.2, 0.8), (0.44, 0.56)])                                            # body: two long edges, a cap
    line(d, [(0.3, 0.9), (0.54, 0.66)])
    line(d, [(0.2, 0.8), (0.3, 0.9)])
    line(d, [(0.44, 0.56), (0.42, 0.42), (0.68, 0.68), (0.54, 0.66)])              # the flared head and its lens
    d.ellipse([p(0.33, 0.7), p(0.39, 0.76)], fill="white")                         # the switch
    if on:
        line(d, [(0.62, 0.42), (0.74, 0.3)])
        line(d, [(0.7, 0.54), (0.88, 0.48)])
        line(d, [(0.5, 0.34), (0.56, 0.16)])
    save(im, "torch_on" if on else "torch_off")


def wait_clock():
    """Tomorrow's Files, Today: WAIT (let the clock run on). A clock face, its rim an arrow running on clockwise round
    the top: time going forward. Loaded at runtime by StoryHud (Resources/UI/ic_wait)."""
    im, d = canvas()
    c, r = 0.5, 0.33
    w = int(7 * SS)
    d.arc([p(c - r, c - r), p(c + r, c + r)], start=-60, end=250, fill="white", width=w)      # the face, open at the top
    for a in (0, 90, 180, 270):                                                                 # four hour marks
        t = math.radians(a)
        line(d, [(c + math.cos(t) * r * 0.72, c + math.sin(t) * r * 0.72), (c + math.cos(t) * r * 0.8, c + math.sin(t) * r * 0.8)], width=int(5 * SS))
    line(d, [(c, c), (c, c - r * 0.6)])                                                         # the minute hand: up
    line(d, [(c, c), (c + r * 0.42, c + r * 0.12)])                                             # the hour hand: past ten-ish
    d.ellipse([p(c - 0.035, c - 0.035), p(c + 0.035, c + 0.035)], fill="white")
    # the arrow head at the clockwise end of the face (250 degrees: eleven o'clock), pointing on round the top
    t = math.radians(250)
    end = (c + math.cos(t) * r, c + math.sin(t) * r)
    tan = (-math.sin(t), math.cos(t))                 # clockwise in image coordinates (y down)
    nrm = (math.cos(t), math.sin(t))
    tip = (end[0] + tan[0] * 0.11, end[1] + tan[1] * 0.11)
    b1 = (end[0] - tan[0] * 0.02 + nrm[0] * 0.08, end[1] - tan[1] * 0.02 + nrm[1] * 0.08)
    b2 = (end[0] - tan[0] * 0.02 - nrm[0] * 0.08, end[1] - tan[1] * 0.02 - nrm[1] * 0.08)
    d.polygon([p(*tip), p(*b1), p(*b2)], fill="white")
    save(im, "wait", RUNTIME_OUT)


def main():
    torch(True); torch(False)
    headphones(); back(); board(); read(); hand(); hide(); leave()
    door_open(); door_closed(); figure(True); figure(False); sprint(); lock(); gear(); map_icon(); arrow(); check(); close()
    wait_clock()
    print(f"icons -> {OUT}: {sorted(x.name for x in OUT.glob('ic_*.png'))}")


if __name__ == "__main__":
    main()
