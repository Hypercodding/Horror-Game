"""Harrow Court round 3: who lives here (research/31 section 10: "each home tells who lives there"). Mr Hurst's upright
piano (2A); Mrs Rook's crochet doilies, her pill box and medicine (1A; her peephole stool is the Poly Haven
painted_wooden_stool, SM_PhStool); the Vales' wedding photograph and Eric Vale's work boots (2B); Harker's 35 mm camera
and his board of pinned contact sheets (3D); the porter's peaked cap and the key board with every flat's spare (G1).
Kit axes as props.py: +Z up, origin on the floor, back on y = 0, front toward -Y.
"""
from __future__ import annotations

import math

import bmesh
from mathutils import Matrix, Vector

import props as P
from fx_common import (CORK, CREPE, KEYS, LACE, LEATHER, NAVY, PATENT, PILLBLUE, TAG, WALNUT, BOARDPAINT, rbox)
import fx_common as C
import gold as G

WEDDING, CONTACT = 111, 112
C.LOOK[WEDDING] = ("#9A958A", "#A8A398", 0.35, 0.0, 0.0, "#9A958A")       # a black-and-white print, gone a little warm
C.LOOK[CONTACT] = ("#141312", "#1A1918", 0.4, 0.0, 0.0, "#141312")        # contact sheet: black rebate, frames painted in
C.CLEAN.update({WEDDING, CONTACT})


def _wedding(S, base, r):
    """The Vales on their wedding day, 1951, outside a chapel door: soft focus, a vignette. u across (-1..1), v up."""
    u = S.mul(S.x, 1 / 0.06)
    v = S.mul(S.m("SUBTRACT", S.z, 0.105), 1 / 0.08)
    srgb = G.srgb
    bg = S.mix(srgb("#5E5A52"), srgb("#B9B3A6"), S.ss(-1.0, 1.0, v))
    door = S.mul(S.ss(0.42, 0.36, S.m("ABSOLUTE", S.m("SUBTRACT", u, 0.05))), S.ss(-0.2, -0.1, v))
    col = S.mix(bg, srgb("#3A3631"), S.mul(door, 0.6))
    # the bride (left): veil, a white dress widening to the hem, a face
    du = S.m("SUBTRACT", u, -0.32)
    skirt = S.mul(S.ss(0.02, -0.02, S.m("SUBTRACT", S.m("ABSOLUTE", du), S.add(0.12, S.mul(S.m("SUBTRACT", 0.3, v), 0.28)))), S.ss(0.35, 0.28, v))
    veil = S.ss(0.34, 0.2, S.m("SQRT", S.add(S.mul(du, du), S.mul(S.m("SUBTRACT", v, 0.48), S.m("SUBTRACT", v, 0.48), 0.25))))
    face_b = S.ss(0.085, 0.06, S.m("SQRT", S.add(S.mul(du, du), S.mul(S.m("SUBTRACT", v, 0.5), S.m("SUBTRACT", v, 0.5)))))
    col = S.mix(col, srgb("#D8D4CA"), S.mul(veil, 0.55))
    col = S.mix(col, srgb("#E6E2D8"), skirt)
    col = S.mix(col, srgb("#9C9286"), face_b)
    bouquet = S.ss(0.07, 0.04, S.m("SQRT", S.add(S.mul(S.m("SUBTRACT", u, -0.2), S.m("SUBTRACT", u, -0.2)), S.mul(S.m("SUBTRACT", v, 0.1), S.m("SUBTRACT", v, 0.1)))))
    col = S.mix(col, srgb("#6E6A60"), bouquet)
    # the groom (right): a dark suit, a white shirt front, a face, hair
    dg = S.m("SUBTRACT", u, 0.25)
    suit = S.mul(S.ss(0.02, -0.02, S.m("SUBTRACT", S.m("ABSOLUTE", dg), S.add(0.15, S.mul(S.m("SUBTRACT", 0.3, v), 0.05)))), S.ss(0.38, 0.32, v))
    shirt = S.mul(S.ss(0.035, 0.02, S.m("ABSOLUTE", dg)), S.ss(0.0, 0.12, v), S.ss(0.36, 0.3, v))
    face_g = S.ss(0.085, 0.06, S.m("SQRT", S.add(S.mul(dg, dg), S.mul(S.m("SUBTRACT", v, 0.5), S.m("SUBTRACT", v, 0.5)))))
    hair = S.mul(face_g, S.ss(0.52, 0.56, v))
    col = S.mix(col, srgb("#26231F"), suit)
    col = S.mix(col, srgb("#D0CBBF"), shirt)
    col = S.mix(col, srgb("#968C80"), face_g)
    col = S.mix(col, srgb("#2A2622"), hair)
    vig = S.ss(0.6, 1.25, S.m("SQRT", S.add(S.mul(u, u), S.mul(v, v, 0.6))))
    col = S.mix(col, srgb("#2E2A24"), S.mul(vig, 0.5))
    col = S.mix(col, srgb("#C8BBA0"), S.mul(S.noise(900.0, None, 2.0, 0.5), 0.08))
    return col, S.add(r, 0.0)


def _contact(S, base, r):
    """A 35 mm contact sheet: strips of six frames (36 x 24 mm) on black, sprocket holes, grey pictures of the block
    (windows, a doorway, figures) in each frame."""
    fu = S.m("FRACT", S.mul(S.x, 1 / 0.0335))
    fv = S.m("FRACT", S.mul(S.z, 1 / 0.0345))
    inside = S.mul(S.ss(0.05, 0.08, fu), S.ss(0.95, 0.92, fu), S.ss(0.2, 0.24, fv), S.ss(0.84, 0.8, fv))
    cell = S.vec(S.m("FLOOR", S.mul(S.x, 1 / 0.0335)), S.m("FLOOR", S.mul(S.z, 1 / 0.0345)), 0.0)
    tone = S.noise(3.0, cell, 1.0, 0.5)
    pic = S.mix(G.srgb("#3A3834"), G.srgb("#B4AEA2"), S.ss(0.25, 0.75, S.add(S.mul(S.noise(160.0, None, 3.0, 0.6), 0.6), S.mul(tone, 0.6))))
    win = S.mul(S.ss(0.45, 0.5, S.m("FRACT", S.mul(S.x, 1 / 0.006))), S.ss(0.45, 0.5, S.m("FRACT", S.mul(S.z, 1 / 0.007))))
    pic = S.mix(pic, G.srgb("#24221F"), S.mul(win, S.ss(0.5, 0.6, tone), 0.5))
    holes = S.mul(S.ss(0.4, 0.3, S.m("ABSOLUTE", S.m("SUBTRACT", S.m("FRACT", S.mul(S.x, 1 / 0.0047)), 0.5))),
                  S.add(S.ss(0.1, 0.07, S.m("ABSOLUTE", S.m("SUBTRACT", fv, 0.1))), S.ss(0.1, 0.07, S.m("ABSOLUTE", S.m("SUBTRACT", fv, 0.92)))))
    col = S.mix(base, pic, inside)
    col = S.mix(col, G.srgb("#8A8678"), S.clamp(holes))
    return col, r


C.EXTRA[WEDDING] = _wedding
C.EXTRA[CONTACT] = _contact


# ------------------------------------------------------------------ 2A: the piano

def piano():
    """Mr Hurst's upright piano (an English overstrung upright of the 1930s): a French-polished walnut case 1.45 x 0.6 x
    1.25 m, the fall open on 85 keys (ivory and ebony), a music desk with an open book of Chopin-like music, brass candle
    sconces, two brass pedals, a carved panel above the keys. Back on y = 0."""
    m = G.Mesh()
    W, D, H = 1.45, 0.6, 1.25
    zk = 0.72                                                         # key top
    m.cur = WALNUT
    for s in (-1, 1):                                                  # the cheeks (sides) and the toe blocks
        x0, x1 = sorted((s * W / 2, s * (W / 2 - 0.035)))
        m.box((x0, -0.32, 0.0), (x1, 0.0, H), bevel=0.006, segments=2)
        m.box((x0, -D, zk - 0.12), (x1, -0.3, zk + 0.06), bevel=0.008, segments=2)       # key cheeks
        m.box((x0 - 0.005, -D + 0.02, 0.0), (x1 + 0.005, -0.3, 0.07), bevel=0.008, segments=2)
        m.tube([(s * (W / 2 - 0.02), -D + 0.05, 0.07), (s * (W / 2 - 0.02), -D + 0.07, zk - 0.12)], 0.022, seg=10)  # turned legs
    m.box((-W / 2 + 0.035, -0.3, 0.07), (W / 2 - 0.035, -0.02, 0.52), bevel=0.004)          # lower panel (kick board)
    for x0, x1 in ((-0.6, -0.04), (0.04, 0.6)):
        m.box((x0, -0.305, 0.13), (x1, -0.3, 0.46), bevel=0.003)                            # its fielded panels
    m.box((-W / 2 + 0.035, -D + 0.02, zk - 0.11), (W / 2 - 0.035, -0.3, zk - 0.03), bevel=0.004)   # the key bed
    m.box((-W / 2 + 0.035, -0.32, zk + 0.06), (W / 2 - 0.035, -0.05, H - 0.03), bevel=0.004)      # upper case
    m.box((-W / 2 - 0.01, -0.34, H - 0.03), (W / 2 + 0.01, 0.005, H), bevel=0.008, segments=2)   # the lid
    m.box((-0.58, -0.325, zk + 0.18), (0.58, -0.32, H - 0.08), bevel=0.003)                      # carved panel (plain field)
    # the fall, open (folded back against the upper case), and the music desk
    m.box((-W / 2 + 0.04, -0.34, zk + 0.05), (W / 2 - 0.04, -0.32, zk + 0.16), bevel=0.004)
    fs_n = C.mark(m)
    m.box((-0.36, -0.012, 0.0), (0.36, 0.0, 0.2), bevel=0.003)
    m.box((-0.36, -0.045, -0.005), (0.36, 0.0, 0.012), bevel=0.002)
    m.cur = P.PAGES
    m.box((-0.3, -0.016, 0.012), (0.0, -0.012, 0.24))
    m.box((0.0, -0.016, 0.012), (0.3, -0.012, 0.24))
    m.move(C.since(m, fs_n), Matrix.Rotation(math.radians(-12), 3, "X"), (0.0, -0.36, zk + 0.17))
    # keys: 52 naturals (ivory), 33 sharps (ebony) on an 85-note compass
    m.cur = P.IVORY
    kw = (W - 0.18) / 52
    x0 = -(W - 0.18) / 2
    for i in range(52):
        m.box((x0 + i * kw + 0.0006, -D + 0.005, zk - 0.025), (x0 + (i + 1) * kw - 0.0006, -0.3, zk), skip=("+y", "-z"))
    m.cur = P.BLACK
    pattern = [1, 1, 0, 1, 1, 1, 0]                                                           # sharps after C D (no E) F G A (no B)
    for i in range(51):
        if pattern[(i + 5) % 7]:
            xc = x0 + (i + 1) * kw
            m.box((xc - kw * 0.29, -D + 0.055, zk), (xc + kw * 0.29, -0.3, zk + 0.012), bevel=0.0015, skip=("+y",))
    m.cur = P.RED
    m.box((-W / 2 + 0.035, -0.31, zk - 0.005), (W / 2 - 0.035, -0.3, zk + 0.03))                # the felt strip
    # brass: candle sconces, pedals, hinges, lock
    m.cur = P.BRASS
    for s in (-1, 1):
        x = s * 0.55
        m.tube([(x, -0.325, zk + 0.33), (x, -0.42, zk + 0.3), (x, -0.45, zk + 0.33)], 0.006, seg=6)
        m.lathe([(0.0, zk + 0.31), (0.03, zk + 0.31), (0.032, zk + 0.33), (0.012, zk + 0.335), (0.0, zk + 0.36)], seg=12, centre=(x, -0.45, 0))
        m.cur = P.LINEN
        m.lathe([(0.0, zk + 0.36), (0.011, zk + 0.36), (0.011, zk + 0.46), (0.0, zk + 0.465)], seg=10, centre=(x, -0.45, 0))
        m.cur = P.BRASS
    for x in (-0.07, 0.07):
        m.box((x - 0.02, -0.42, 0.03), (x + 0.02, -0.3, 0.05), bevel=0.006, segments=2)
    return m, [WALNUT, P.PAGES, P.IVORY, P.BLACK, P.RED, P.BRASS, P.LINEN]


# ------------------------------------------------------------------ 1A: Mrs Rook

def doily():
    """A cotton crochet doily, 0.3 m across, scalloped (the lace is cut out by the texture's alpha). Centred, lying flat."""
    m = G.Mesh()
    m.cur = LACE
    n = 72
    pts = [((0.15 + 0.008 * math.cos(12 * 2 * math.pi * k / n)) * math.cos(2 * math.pi * k / n),
            (0.15 + 0.008 * math.cos(12 * 2 * math.pi * k / n)) * math.sin(2 * math.pi * k / n), 0.0008) for k in range(n)]
    rings = [[(x * f, y * f, z) for (x, y, z) in pts] for f in (0.02, 0.33, 0.66, 1.0)]
    m.quad_strip(list(reversed(rings)), closed=True)
    m.face(rings[0], normal=(0, 0, 1))
    return m, [LACE]


def pill_box():
    """Mrs Rook's tablets by her chair: a round enamelled pill box (blue, gilt rim) open with its pills, a brown medicine
    bottle with a typed chemist's label, a glass of water. Centred."""
    m = G.Mesh()
    m.cur = P.BRASS
    m.lathe([(0.0, 0.0), (0.024, 0.0), (0.025, 0.004), (0.025, 0.014), (0.023, 0.014), (0.022, 0.003), (0.0, 0.003)], seg=20, centre=(0, 0, 0))
    m.cur = P.CREAM
    for k, (x, y) in enumerate(((-0.006, 0.004), (0.007, 0.002), (0.0, -0.008), (0.01, -0.006))):
        m.lathe([(0.0, 0.003), (0.0045, 0.003), (0.0048, 0.0055), (0.0, 0.0065)], seg=8, centre=(x, y, 0))
    m.cur = PILLBLUE
    lid = m.lathe([(0.0, 0.0), (0.0255, 0.0), (0.0255, 0.004), (0.0, 0.0045)], seg=20)
    m.move(lid, Matrix.Rotation(math.radians(-100), 3, "X"), (0.0, 0.025, 0.014))
    m.cur = P.SMOKED
    m.lathe([(0.0, 0.0), (0.022, 0.0), (0.023, 0.006), (0.023, 0.06), (0.012, 0.075), (0.01, 0.082), (0.0, 0.082)], seg=16, centre=(0.06, 0.02, 0))
    m.cur = C.LABEL
    m.lathe([(0.0234, 0.016), (0.0234, 0.05)], seg=16, centre=(0.06, 0.02, 0))
    m.cur = P.GLOSSW
    m.lathe([(0.0105, 0.08), (0.012, 0.096), (0.0, 0.097)], seg=12, centre=(0.06, 0.02, 0))
    m.slot, m.cur = 1, P.GLASS
    m.lathe([(0.0, 0.0), (0.026, 0.0), (0.03, 0.1), (0.028, 0.1), (0.024, 0.004), (0.0, 0.004)], seg=16, centre=(-0.06, 0.03, 0))
    m.slot = 0
    return m, [P.BRASS, P.CREAM, PILLBLUE, P.SMOKED, C.LABEL, P.GLOSSW]


# ------------------------------------------------------------------ 2B: the Vales

def wedding_photo():
    """The Vales' wedding photograph (1951) in a standing silver-plated frame, 0.18 x 0.23 m, a velvet strut behind.
    Centred, the picture facing -Y, leaning back 12 degrees."""
    m = G.Mesh()
    fs = P.framed(m, 0.07, 0.09, 0.006, 0.018, 0.012, P.CHROMEC, WEDDING, n=2, side=3)
    m.move(fs, Matrix.Rotation(math.radians(90 - 12), 3, "X"), (0.0, 0.0, 0.0))
    # the picture was built facing +Z, centred: after the turn it faces -Y; lift it to stand on its frame
    zmin = min(v.co.z for f in fs for v in f.verts)
    m.move(fs, None, (0, 0, -zmin))
    m.cur = P.GRILLE
    m.tube([(0.0, 0.006, 0.15), (0.0, 0.07, 0.004)], 0.007, seg=4)
    return m, [P.CHROMEC, WEDDING, P.GRILLE]


def _bw(s):
    """Half width of the boot along its length (s = 0 the toe, 1 the heel): a rounded toe cap, the ball, a narrower heel."""
    return 0.022 + 0.034 * math.sin(math.pi * min(1.0, s * 1.45)) ** 0.5 - 0.012 * max(0.0, s - 0.72) / 0.28


def _boot(m, mirror=1.0):
    """One leather work boot, toe toward -Y (UK 10: 0.3 m long), sole and heel in crepe, laced through brass eyelets."""
    L = 0.3
    rings = []
    N = 16
    for j in range(N + 1):
        s = j / N
        y = -L / 2 + s * L
        # half width (the foot's outline, toe at s = 0), the upper's height
        w = _bw(s)
        h = 0.05 + 0.05 * min(1.0, s / 0.5) ** 1.5 + 0.1 * max(0.0, min(1.0, (s - 0.5) / 0.2)) ** 0.7
        ring = []
        for k in range(13):
            a = math.pi * k / 12
            ring.append((mirror * w * math.cos(a), y, 0.028 + (h - 0.028) * math.sin(a) ** 0.8))
        if mirror > 0:
            ring.reverse()
        rings.append(ring)
    m.cur = LEATHER
    fs = m.quad_strip(rings)
    m.face([rings[0][k] for k in range(13)], normal=(0, -1, 0))
    m.face([rings[-1][k] for k in range(13)], normal=(0, 1, 0))
    # the opening at the top of the shaft (dark), the tongue, laces
    m.cur = CREPE
    top = rings[-3]
    m.face([(x * 0.7, y - 0.01, z + 0.002) for (x, y, z) in top[3:10]], normal=(0, 0, 1))
    # the sole and heel: an extruded outline
    outline = []
    for j in range(N + 1):
        s = j / N
        y = -L / 2 - 0.006 + s * (L + 0.012)
        w = _bw(s) + 0.004
        outline.append((w, y))
    loop = [(x, y) for (x, y) in outline] + [(-x, y) for (x, y) in reversed(outline)]
    if mirror < 0:
        loop.reverse()
    rings2 = [[(mirror * x, y, z) for (x, y) in loop] for z in (0.0, 0.028)]
    m.quad_strip(rings2, closed=True)
    m.face([(mirror * x, y, 0.0) for (x, y) in loop], normal=(0, 0, -1))
    m.face([(mirror * x, y, 0.028) for (x, y) in loop], normal=(0, 0, 1))
    m.cur = C.ELASTIC
    for k in range(5):
        s = 0.42 + k * 0.06
        y = -L / 2 + s * L
        hgt = 0.05 + 0.05 * min(1.0, s / 0.5) ** 1.5 + 0.1 * max(0.0, min(1.0, (s - 0.5) / 0.2)) ** 0.7
        m.tube([(-0.02, y, hgt + 0.004), (0.02, y + 0.03, hgt + 0.006)], 0.0025, seg=4)
        m.tube([(0.02, y, hgt + 0.004), (-0.02, y + 0.03, hgt + 0.006)], 0.0025, seg=4)
    return fs


def work_boots():
    """Eric Vale's work boots by the door: a pair of brown leather lace-up boots with crepe soles, worn, one turned out.
    0.3 x 0.3 m. Centred."""
    m = G.Mesh()
    n0 = C.mark(m)
    _boot(m)
    m.move(C.since(m, n0), Matrix.Rotation(math.radians(-6), 3, "Z"), (-0.065, 0.0, 0.0))
    n1 = C.mark(m)
    _boot(m, -1.0)
    m.move(C.since(m, n1), Matrix.Rotation(math.radians(18), 3, "Z"), (0.075, 0.02, 0.0))
    return m, [LEATHER, CREPE, C.ELASTIC]


# ------------------------------------------------------------------ 3D: Harker

def camera35():
    """Harker's 35 mm single-lens reflex (about 1970, no maker's name): chrome top and base plates, black leatherette,
    the pentaprism, a 50 mm lens with its focusing ring, wind lever, shutter dial, rewind crank, a leather strap. Lying on
    its base. 0.15 x 0.1 x 0.1 m. Centred."""
    m = G.Mesh()
    W, D = 0.142, 0.05
    m.cur = P.CHROMEC
    rbox(m, (-W / 2, -D / 2, 0.0), (W / 2, D / 2, 0.012), 0.003)
    rbox(m, (-W / 2, -D / 2, 0.068), (W / 2, D / 2, 0.088), 0.003)
    m.cur = P.BLACK
    rbox(m, (-W / 2 + 0.001, -D / 2 + 0.001, 0.011), (W / 2 - 0.001, D / 2 - 0.001, 0.069), 0.002)
    m.cur = P.CHROMEC                                                    # pentaprism housing
    prism = [(-0.03, 0.088), (0.03, 0.088), (0.02, 0.112), (-0.02, 0.112)]
    m.extrude([(x, z) for (x, z) in prism], (0, 0.018, 0), (1, 0, 0), (0, 0, 1), 0.0, 0.036)
    m.cur = P.BLACK
    m.box((-0.012, -0.0185, 0.092), (0.012, -0.0175, 0.104))
    # the lens toward -Y
    lens = []
    m.cur = P.CHROMEC
    lens += m.lathe([(0.0, 0.0), (0.024, 0.0), (0.024, 0.006)], seg=20)
    m.cur = P.BLACK
    lens += m.lathe([(0.024, 0.006), (0.026, 0.01), (0.026, 0.03), (0.028, 0.032), (0.028, 0.048), (0.025, 0.05), (0.022, 0.05)], seg=20)
    m.cur = P.SCREEN
    lens += m.lathe([(0.02, 0.049), (0.012, 0.051), (0.0, 0.052)], seg=16)
    m.move(lens, Matrix.Rotation(math.radians(90), 3, "X"), (0.0, -D / 2, 0.042))
    m.cur = P.CHROMEC
    m.lathe([(0.0, 0.088), (0.012, 0.088), (0.012, 0.096), (0.0, 0.097)], seg=14, centre=(0.045, 0.0, 0))           # shutter dial
    m.tube([(0.052, 0.008, 0.095), (0.075, 0.0, 0.097), (0.085, -0.012, 0.097)], 0.003, seg=5)                      # wind lever
    m.lathe([(0.0, 0.088), (0.01, 0.088), (0.01, 0.1), (0.0, 0.101)], seg=12, centre=(-0.05, 0.0, 0))                 # rewind
    for x in (-W / 2, W / 2):
        m.tube([(x, 0.0, 0.07), (x + (0.006 if x > 0 else -0.006), 0.0, 0.07)], 0.003, seg=5)
    m.cur = LEATHER
    pts = [(W / 2 + 0.008, 0.0, 0.07), (W / 2 + 0.04, -0.02, 0.01), (W / 2 + 0.05, -0.08, 0.004), (0.0, -0.11, 0.004),
           (-W / 2 - 0.05, -0.07, 0.004), (-W / 2 - 0.035, -0.02, 0.01), (-W / 2 - 0.008, 0.0, 0.07)]
    m.tube(pts, 0.004, seg=5)
    return m, [P.CHROMEC, P.BLACK, P.SCREEN, LEATHER]


def contact_board():
    """Harker's pin board: a cork board in a deal frame (0.9 x 0.6 m) with four contact sheets of the block's residents,
    three enlargements, a cutting from the evening paper, drawing pins, red grease-pencil rings round two frames. Hangs
    from its back (y = 0), origin at its bottom."""
    m = G.Mesh()
    Wd, Ht = 0.9, 0.6
    m.cur = C.PINE
    for lo, hi in (((-Wd / 2, -0.022, 0.0), (Wd / 2, 0.0, 0.03)), ((-Wd / 2, -0.022, Ht - 0.03), (Wd / 2, 0.0, Ht)),
                   ((-Wd / 2, -0.022, 0.0), (-Wd / 2 + 0.03, 0.0, Ht)), ((Wd / 2 - 0.03, -0.022, 0.0), (Wd / 2, 0.0, Ht))):
        m.box(lo, hi, bevel=0.003)
    m.cur = CORK
    m.box((-Wd / 2 + 0.03, -0.012, 0.03), (Wd / 2 - 0.03, 0.0, Ht - 0.03))
    pins = []
    for k, (x, z, a) in enumerate(((-0.3, 0.33, -3), (-0.08, 0.31, 2), (0.15, 0.34, -1), (-0.2, 0.06, 4))):
        m.cur = CONTACT
        fs = m.box((-0.1, -0.0005, 0.0), (0.1, 0.0, 0.24))
        m.move(fs, Matrix.Rotation(math.radians(a), 3, "Y"), (x, -0.0125 - 0.0003 * k, z - 0.06 if k == 3 else z - 0.25))
        pins.append((x, z - 0.03 if k < 3 else z + 0.15))
    for k, (x, z, a) in enumerate(((0.3, 0.32, 5), (0.33, 0.08, -4), (0.05, 0.05, 2))):
        m.cur = P.PHOTO
        fs = m.box((-0.065, -0.0005, 0.0), (0.065, 0.0, 0.09))
        m.move(fs, Matrix.Rotation(math.radians(a), 3, "Y"), (x, -0.0128 - 0.0003 * k, z))
        pins.append((x, z + 0.08))
    m.cur = P.PAGES
    fs = m.box((-0.05, -0.0005, 0.0), (0.05, 0.0, 0.13))
    m.move(fs, Matrix.Rotation(math.radians(-6), 3, "Y"), (0.2, -0.0131, 0.1))
    pins.append((0.2, 0.22))
    for k, (x, z) in enumerate(pins):
        m.cur = P.RED if k % 2 else P.BRASS
        fs = m.lathe([(0.0, 0.0), (0.006, 0.0), (0.006, 0.003), (0.003, 0.005), (0.0, 0.006)], seg=8)
        m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (x, -0.0135, z))
    m.cur = P.RED
    import fx_glyphs as T
    for (cx, cz) in ((-0.33, 0.25), (-0.06, 0.18)):
        pts = [(0.022 * math.cos(2 * math.pi * k / 14), 0.015 * math.sin(2 * math.pi * k / 14)) for k in range(16)]
        T.ribbon(m, pts, (cx, -0.0138, cz), (1, 0, 0), (0, 0, 1), (0, -1, 0), 0.0025)
    return m, [C.PINE, CORK, CONTACT, P.PHOTO, P.PAGES, P.RED, P.BRASS]


# ------------------------------------------------------------------ G1: Ade the porter

def porter_cap():
    """The porter's peaked cap (navy barathea, a black patent peak and chin strap, a brass badge), set down on its crown's
    rim. 0.26 x 0.28 x 0.11 m. Centred, the peak toward -Y."""
    m = G.Mesh()
    import fx_wet as W
    m.cur = NAVY
    rings = [W.ell(0.095, 0.105, 0.0, n=32), W.ell(0.097, 0.107, 0.05, n=32), W.ell(0.12, 0.135, 0.085, n=32),
             W.ell(0.128, 0.142, 0.1, n=32), W.ell(0.122, 0.136, 0.108, n=32)]
    m.quad_strip(rings, closed=True)
    m.face(rings[-1], normal=(0, 0, 1))
    m.cur = PATENT
    m.quad_strip([W.ell(0.098, 0.108, 0.0, n=32), W.ell(0.099, 0.109, 0.012, n=32)], closed=True)
    peak = []
    for k in range(9):
        a = math.radians(-160 + k * 17.5)
        r_in, r_out = 0.1, 0.165
        peak.append([(r * 0.95 * math.cos(a), r * 1.05 * math.sin(a), 0.012 - (r - r_in) * 0.35) for r in (r_in, r_out)])
    m.quad_strip(peak)
    under = [[(x, y, z - 0.003) for (x, y, z) in row] for row in peak]
    for f in m.quad_strip(under):
        f.normal_flip()
    arc = [math.radians(a) for a in range(200, 341, 10)]
    m.quad_strip([[(0.0985 * math.cos(a), 0.1085 * math.sin(a), z) for a in arc] for z in (0.035, 0.047)])
    m.cur = P.BRASS
    for a in (math.radians(200), math.radians(340)):
        fs = m.lathe([(0.0, 0.0), (0.006, 0.0), (0.006, 0.002), (0.0, 0.003)], seg=8)
        m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (0.099 * math.cos(a), 0.109 * math.sin(a), 0.041))
    badge = m.lathe([(0.0, 0.0), (0.016, 0.0), (0.016, 0.003), (0.012, 0.005), (0.0, 0.006)], seg=12)
    m.move(badge, Matrix.Rotation(math.radians(90 - 20), 3, "X"), (0.0, -0.118, 0.07))
    return m, [NAVY, PATENT, P.BRASS]


def key_board():
    """The porter's key board behind the desk: a varnished board (0.6 x 0.45 m) with a moulded edge, 5 rows of 6 brass
    cup hooks, the flats' spare keys on numbered card tags (some hooks empty). Hangs from its back, origin at the bottom."""
    m = G.Mesh()
    Wd, Ht = 0.6, 0.45
    m.cur = BOARDPAINT
    rbox(m, (-Wd / 2, -0.02, 0.0), (Wd / 2, 0.0, Ht), 0.006, 2)
    m.cur = TAG
    m.box((-0.22, -0.0205, Ht - 0.055), (0.22, -0.019, Ht - 0.02))
    empty = {(0, 3), (1, 1), (2, 5), (3, 2), (4, 4), (4, 0)}
    for row in range(5):
        for col in range(6):
            x = -Wd / 2 + 0.06 + col * 0.096
            z = Ht - 0.1 - row * 0.078
            m.cur = P.BRASS
            m.tube([(x, -0.02, z), (x, -0.032, z), (x, -0.036, z + 0.008)], 0.0018, seg=4)
            if (row, col) in empty:
                continue
            m.cur = KEYS
            ky = -0.034
            m.tube([(x + 0.009 * math.cos(2 * math.pi * k / 10), ky, z - 0.011 + 0.009 * math.sin(2 * math.pi * k / 10)) for k in range(11)], 0.0014, seg=4)
            fs = m.box((-0.008, -0.001, -0.05), (0.008, 0.001, -0.02))
            fs += m.box((-0.002, -0.001, -0.06), (0.002, 0.001, -0.02))
            m.move(fs, Matrix.Rotation(math.radians(4 * ((col + row) % 3 - 1)), 3, "Y"), (x, ky, z))
            m.cur = TAG
            fs = m.lathe([(0.0, 0.0), (0.012, 0.0), (0.012, 0.001), (0.0, 0.0012)], seg=10)
            m.cur = P.RED
            fs += m.lathe([(0.0122, 0.0), (0.0122, 0.0013)], seg=10)
            m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (x + 0.012, ky - 0.002, z - 0.03))
    return m, [BOARDPAINT, TAG, P.BRASS, KEYS, P.RED]


FIXTURES = {
    "SM_HwPiano": piano, "SM_HwDoily": doily, "SM_HwPillBox": pill_box, "SM_HwWeddingPhoto": wedding_photo,
    "SM_HwWorkBoots": work_boots, "SM_HwCamera35": camera35, "SM_HwContactBoard": contact_board,
    "SM_HwPorterCap": porter_cap, "SM_HwKeyBoard": key_board,
}
SIZES = {"SM_HwDoily": 512, "SM_HwPillBox": 512, "SM_HwWeddingPhoto": 512, "SM_HwWorkBoots": 1024, "SM_HwCamera35": 512,
         "SM_HwContactBoard": 2048, "SM_HwPorterCap": 512, "SM_HwKeyBoard": 1024, "SM_HwPiano": 2048}
