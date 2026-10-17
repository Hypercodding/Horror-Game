"""Harrow Court hero props (Tomorrow's Files P6, research/31 sections 3, 4 and 10): flat 2B's 1960s kitchen and the
fixtures the Echo's Laws read (the stopped kitchen clock, the darkroom safelight), the dumbwaiter hatch, the opal
ceiling light of the halls. Own work: modelled from real period dimensions with the golden helpers
(blender/scripts/kit/golden/gold.py), textures baked from procedural shading into one atlas per prop. No AI, no images.

Kit axes: +Z up, origin on the floor (or, for wall pieces, at the bottom centre of the back), centred in X, the BACK on
y = 0 and the FRONT toward -Y (Unity -Z after export). Wall pieces hang from their back plane.

    blender -b --factory-startup -P blender/scripts/harrow/props.py -- --out blender/harrow [--bake] [--only SM_HwCooker ...]
then per prop: scripts/asset_pipeline.sh blender/harrow/<name>.blend --class harrow_prop --no-unity
"""
from __future__ import annotations

import argparse
import json
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "kit" / "golden"))
import gold as G  # noqa: E402

TEX = G.ROOT / "unity/Assets/Art/Environment/Harrow/Props"

# zones (shared by every prop; each prop's shader reads the ones it uses)
ENAMEL, STEEL, CHROME, BLACK, LAMINATE, ALU, WOOD, PAINT, RUBBER, DIAL, HANDS, RED, BRASS, OPAL, FILTER, BAKELITE, GLASS, DOOR, DOORIN, FABRIC, RUG, PHOTO, TICKING, BLANKET, LINEN = range(25)

# zone -> (colour, second colour, roughness, metallic, chip amount (paint off to the under colour), under colour)
LOOK = {
    ENAMEL: ("#D9CDAE", "#CBBE9C", 0.32, 0.0, 0.25, "#2B2622"),       # cream stove enamel / steel cabinets, chips go black
    STEEL: ("#8E8C86", "#A9A7A0", 0.38, 1.0, 0.0, "#55524C"),         # stainless, brushed, water marks
    CHROME: ("#C4C4C0", "#D6D6D2", 0.12, 1.0, 0.25, "#6B5A3A"),       # chrome worn through to the brass
    BLACK: ("#121110", "#1C1A18", 0.45, 0.0, 0.15, "#5A5650"),        # black enamel hob, plinth
    LAMINATE: ("#B9B39C", "#A9A28A", 0.4, 0.0, 0.0, "#B9B39C"),      # 1960s grey-cream formica (fine spatter below)
    ALU: ("#9A9890", "#B3B1A9", 0.35, 1.0, 0.0, "#9A9890"),
    WOOD: ("#4E3524", "#6A4A31", 0.55, 0.0, 0.0, "#4E3524"),          # beech / teak
    PAINT: ("#A9B39C", "#9DA790", 0.35, 0.0, 0.3, "#C9BFA4"),         # eau-de-nil gloss (the hatch), cream under
    RUBBER: ("#1A1816", "#24211E", 0.8, 0.0, 0.0, "#1A1816"),
    DIAL: ("#E9E2CF", "#DED5BE", 0.5, 0.0, 0.0, "#E9E2CF"),
    HANDS: ("#151414", "#151414", 0.5, 0.2, 0.0, "#151414"),
    RED: ("#8E1C17", "#A32A20", 0.5, 0.0, 0.0, "#8E1C17"),
    BRASS: ("#7A6234", "#9B7F48", 0.35, 1.0, 0.0, "#5F4B2A"),
    OPAL: ("#E7E1D3", "#DCD5C4", 0.25, 0.0, 0.0, "#E7E1D3"),
    FILTER: ("#4A0806", "#5C0B08", 0.2, 0.0, 0.0, "#4A0806"),
    BAKELITE: ("#2A1A12", "#3A2418", 0.3, 0.0, 0.1, "#5A3A28"),
    DOOR: ("#3E211B", "#4A2A22", 0.3, 0.0, 0.18, "#B8AC8E"),          # council front-door gloss, oxblood; cream undercoat in chips
    DOORIN: ("#CFC6AE", "#C2B89E", 0.38, 0.0, 0.12, "#8C7A5C"),       # flats' inside doors: cream gloss gone yellow
    FABRIC: ("#5E4A26", "#7A6232", 0.85, 0.0, 0.0, "#5E4A26"),        # mustard-brown curtain print, sun-faded at the edges
    RUG: ("#3E1A17", "#4A221C", 0.95, 0.0, 0.0, "#3E1A17"),            # worn wool rug: red field, navy and cream borders
    PHOTO: ("#3A3632", "#8E8576", 0.35, 0.0, 0.0, "#3A3632"),         # a black-and-white photograph under glass
    TICKING: ("#B8AE96", "#A89E86", 0.9, 0.0, 0.0, "#B8AE96"),        # mattress ticking
    BLANKET: ("#4A3A30", "#5A4636", 0.95, 0.0, 0.0, "#4A3A30"),       # a brown wool blanket, a candlewick bedspread's worn twin
    LINEN: ("#CFC8B6", "#C2BAA6", 0.85, 0.0, 0.0, "#CFC8B6"),         # sheets and pillow, grey-white with age
}
GLOW = {OPAL: ("#FFE6C2", 1.0), FILTER: ("#FF1A0A", 1.0)}           # what lights up (emission map)


def shader_for(zones):
    def shader(S):
        srgb = G.srgb
        edge = S.edge(0.003)
        cav = S.cavity(0.02)
        n1 = S.noise(45.0, None, 8.0, 0.65, 0.2)
        n2 = S.noise(160.0, None, 5.0, 0.6)
        n3 = S.noise(600.0, None, 3.0, 0.5)
        big = S.noise(6.0, None, 3.0, 0.5)
        z = S.z
        col = (0.0, 0.0, 0.0)
        rough = 0.0
        metal = 0.0
        height = S.mul(n3, 0.05)
        emit = (0.0, 0.0, 0.0)
        first = True
        for k in zones:
            c0, c1, r, mt, chip_amt, under = LOOK[k]
            zm = S.zm(k)
            base = S.mix(srgb(c0), srgb(c1), S.ss(0.3, 0.7, big))
            r_k = S.add(r, S.mul(n2, 0.12))
            if k == STEEL:      # brushed grain, water marks, a dull film
                grain = S.noise(900.0, S.scale3(0.03, 1.0, 1.0), 2.0, 0.5)
                base = S.mix(base, srgb("#6F6D66"), S.mul(S.ss(0.55, 0.75, n1), 0.5))
                r_k = S.add(r_k, S.mul(grain, 0.15), S.mul(S.ss(0.5, 0.8, n1), 0.2))
            if k == LAMINATE:   # the spatter pattern formica had, and a cup ring or two
                spat = S.ss(0.62, 0.64, S.noise(900.0, None, 1.0, 0.3))
                base = S.mix(base, srgb("#6A6455"), S.mul(spat, 0.6))
            if k == WOOD:       # grain along X
                grain = S.noise(40.0, S.scale3(0.15, 6.0, 6.0), 6.0, 0.6, 1.5)
                base = S.mix(srgb(c0), srgb(c1), grain)
            if k == FABRIC:     # a 1960s print: staggered ovals, woven, faded where the sun reaches the leading edge
                motif = S.ss(0.32, 0.28, S.voronoi(14.0, S.scale3(1.0, 1.0, 0.7)))
                base = S.mix(base, srgb("#2E2414"), S.mul(motif, 0.55))
                weave = S.noise(1200.0, None, 2.0, 0.5)
                base = S.mix(base, srgb("#9A8A60"), S.add(S.mul(weave, 0.08), S.mul(S.ss(0.6, 0.9, S.noise(3.0)), 0.25)))
            if k == RUG:        # field, two borders, a medallion; the pile worn to the weft down the middle
                ax, ay = S.m("ABSOLUTE", S.x), S.m("ABSOLUTE", S.y)
                edge_d = S.m("MINIMUM", S.m("SUBTRACT", 0.7, ax), S.m("SUBTRACT", 1.0, ay))
                band1 = S.mul(S.ss(0.05, 0.06, edge_d), S.ss(0.16, 0.15, edge_d))
                band2 = S.mul(S.ss(0.19, 0.2, edge_d), S.ss(0.25, 0.24, edge_d))
                medal = S.ss(0.36, 0.33, S.m("ADD", ax, S.mul(ay, 0.6)))
                base = S.mix(base, srgb("#191C26"), S.mul(band1, 0.85))
                base = S.mix(base, srgb("#6E6450"), S.mul(band2, 0.6))
                base = S.mix(base, srgb("#191C26"), S.mul(medal, 0.6))
                pile = S.noise(300.0, None, 3.0, 0.6)
                base = S.mix(base, srgb("#2A2018"), S.mul(pile, 0.3))
                worn = S.mul(S.ss(0.55, 0.0, ax), S.ss(0.9, 0.1, ay), S.ss(0.25, 0.7, n1))
                base = S.mix(base, srgb("#5E5446"), S.mul(worn, 0.55))
            if k == PHOTO:      # a soft black-and-white figure group (no one you could name), silvered at the edges
                blobs = S.ss(0.45, 0.6, S.noise(9.0, None, 2.0, 0.4))
                base = S.mix(srgb("#C9C0AE"), srgb("#2A2622"), blobs)
                base = S.mix(base, srgb("#6E6A60"), S.mul(S.noise(30.0), 0.25))
            if k == TICKING:    # blue-grey ticking stripes along the mattress
                stripe = S.ss(0.3, 0.35, S.m("ABSOLUTE", S.m("SINE", S.mul(S.x, 180.0))))
                base = S.mix(base, srgb("#5E6470"), S.mul(stripe, 0.5))
            if k == BLANKET:    # the weave, and pilling
                base = S.mix(base, srgb("#2E241E"), S.mul(S.noise(500.0, None, 2.0, 0.6), 0.35))
            if chip_amt > 0:
                wear = S.add(S.mul(edge, 0.7), S.mul(S.ss(0.12, 0.0, z), 0.3))
                chip = S.mul(S.ss(0.66, 0.7, S.add(S.mul(n1, 0.85), S.mul(wear, chip_amt * 1.6))), 1.0)
                base = S.mix(base, srgb(under), chip)
                r_k = S.add(r_k, S.mul(chip, 0.3))
                height = S.add(height, S.mul(S.mul(chip, zm), -0.5))
            # grime in the recesses, more on the low parts (mop water, feet)
            base = S.mix(base, srgb("#2E2A22"), S.mul(S.add(S.mul(cav, 0.55), S.mul(S.ss(0.15, 0.0, z), 0.25)), 0.8))
            col = base if first else S.mix(col, base, zm)
            rough = S.mul(zm, r_k) if first else S.add(rough, S.mul(zm, r_k))
            metal = S.mul(zm, mt) if first else S.add(metal, S.mul(zm, mt))
            if k in GLOW:
                hexc, s = GLOW[k]
                emit = S.mix(emit, srgb(hexc), S.mul(zm, s))
            first = False
        return S.finish(col, rough, metal, height, 0.0004, emit=emit)
    return shader


# ------------------------------------------------------------------ geometry helpers

def handle_d(m, x, z, w=0.1, vertical=False, depth=0.03, y0=-0.598):
    """A chrome D handle standing off a door face at y0 (y < 0 is out)."""
    m.cur = CHROME
    r = 0.005
    if vertical:
        pts = [(x, y0, z - w / 2), (x, y0 - depth, z - w / 2 + 0.01), (x, y0 - depth, z + w / 2 - 0.01), (x, y0, z + w / 2)]
    else:
        pts = [(x - w / 2, y0, z), (x - w / 2 + 0.01, y0 - depth, z), (x + w / 2 - 0.01, y0 - depth, z), (x + w / 2, y0, z)]
    m.tube(pts, r, seg=8)


def carcase(m, w, d, h, plinth=0.1, top=None):
    """A kitchen cabinet body: recessed black plinth, cream enamel box (front at y = -d)."""
    m.cur = BLACK
    m.box((-w / 2 + 0.01, -d + 0.06, 0.0), (w / 2 - 0.01, -0.02, plinth))
    m.cur = ENAMEL
    m.box((-w / 2, -d + 0.02, plinth), (w / 2, 0.0, h if top is None else top), bevel=0.004)


def door_panel(m, x0, x1, z0, z1, y, zone=ENAMEL, t=0.018):
    m.cur = zone
    m.box((x0 + 0.002, y - t, z0 + 0.002), (x1 - 0.002, y, z1 - 0.002), bevel=0.004, segments=2)


# ------------------------------------------------------------------ the props

def sink_unit():
    """1.0 m pressed-steel sink unit: two doors, a stainless one-bowl sink top with a ribbed drainer, pillar taps."""
    m = G.Mesh()
    W, D, H = 1.0, 0.6, 0.9
    carcase(m, W, D, H - 0.035)
    door_panel(m, -W / 2, 0.0, 0.11, H - 0.045, -D + 0.02)
    door_panel(m, 0.0, W / 2, 0.11, H - 0.045, -D + 0.02)
    handle_d(m, -0.05, 0.72, 0.09, vertical=True, depth=0.025)
    handle_d(m, 0.05, 0.72, 0.09, vertical=True, depth=0.025)
    # the sink top: a 3.5 cm pressed tray, the bowl on the left, drainer ribs on the right
    m.cur = STEEL
    t0, t1 = H - 0.035, H
    bx0, bx1, by0, by1 = -0.44, -0.02, -0.5, -0.12
    m.box((-W / 2 - 0.01, -D - 0.015, t0), (W / 2 + 0.01, 0.0, t1), skip=("+z",))
    # top surface around the bowl (four plates)
    m.box((-W / 2 - 0.01, -D - 0.015, t1 - 0.002), (bx0, 0.0, t1), skip=("-z",))
    m.box((bx1, -D - 0.015, t1 - 0.002), (W / 2 + 0.01, 0.0, t1), skip=("-z",))
    m.box((bx0, -D - 0.015, t1 - 0.002), (bx1, by0, t1), skip=("-z",))
    m.box((bx0, by1, t1 - 0.002), (bx1, 0.0, t1), skip=("-z",))
    # the bowl: open box hanging under the hole, a drain
    bd = 0.17
    m.face([(bx0, by0, t1), (bx0, by1, t1), (bx0, by1, t1 - bd), (bx0, by0, t1 - bd)], normal=(1, 0, 0))
    m.face([(bx1, by0, t1), (bx1, by0, t1 - bd), (bx1, by1, t1 - bd), (bx1, by1, t1)], normal=(-1, 0, 0))
    m.face([(bx0, by0, t1), (bx0, by0, t1 - bd), (bx1, by0, t1 - bd), (bx1, by0, t1)], normal=(0, 1, 0))
    m.face([(bx0, by1, t1), (bx1, by1, t1), (bx1, by1, t1 - bd), (bx0, by1, t1 - bd)], normal=(0, -1, 0))
    m.face([(bx0, by0, t1 - bd), (bx0, by1, t1 - bd), (bx1, by1, t1 - bd), (bx1, by0, t1 - bd)], normal=(0, 0, 1))
    m.cur = CHROME
    m.lathe([(0.0, t1 - bd + 0.001), (0.022, t1 - bd + 0.001), (0.024, t1 - bd + 0.003), (0.0, t1 - bd + 0.003)], seg=16,
            centre=((bx0 + bx1) / 2, (by0 + by1) / 2, 0))
    # drainer ribs
    m.cur = STEEL
    for k in range(9):
        x = 0.06 + k * 0.045
        m.box((x - 0.006, -0.5, t1), (x + 0.006, -0.12, t1 + 0.004), bevel=0.002)
    # upstand at the back
    m.box((-W / 2 - 0.01, -0.012, t1), (W / 2 + 0.01, 0.0, t1 + 0.06), bevel=0.003)
    # two pillar taps (cross heads), behind the bowl
    for x, hot in ((-0.31, True), (-0.15, False)):
        m.cur = CHROME
        m.lathe([(0.0, t1), (0.024, t1), (0.022, t1 + 0.012), (0.015, t1 + 0.02), (0.014, t1 + 0.09), (0.017, t1 + 0.1),
                 (0.017, t1 + 0.11), (0.006, t1 + 0.115), (0.0, t1 + 0.116)], seg=14, centre=(x, -0.07, 0))
        m.tube([(x, -0.07, t1 + 0.075), (x, -0.13, t1 + 0.07), (x, -0.15, t1 + 0.045)], 0.008, seg=10)
        for a in range(4):
            ang = math.radians(45 + 90 * a)
            m.tube([(x, -0.07, t1 + 0.116), (x + math.cos(ang) * 0.035, -0.07 + math.sin(ang) * 0.035, t1 + 0.118)], 0.005, seg=6)
        m.cur = RED if hot else DIAL
        m.lathe([(0.0, t1 + 0.118), (0.007, t1 + 0.118), (0.007, t1 + 0.124), (0.0, t1 + 0.125)], seg=10, centre=(x, -0.07, 0))
    return m, [ENAMEL, BLACK, STEEL, CHROME, RED, DIAL]


def base_unit():
    """0.5 m base unit: a drawer over a door, a formica worktop with an aluminium edge."""
    m = G.Mesh()
    W, D, H = 0.5, 0.6, 0.9
    carcase(m, W, D, H - 0.03)
    door_panel(m, -W / 2, W / 2, H - 0.2, H - 0.035, -D + 0.02)
    door_panel(m, -W / 2, W / 2, 0.11, H - 0.21, -D + 0.02)
    handle_d(m, 0.0, H - 0.115, 0.12, depth=0.025)
    handle_d(m, 0.17, 0.6, 0.09, vertical=True, depth=0.025)
    m.cur = LAMINATE
    m.box((-W / 2, -D - 0.02, H - 0.03), (W / 2, 0.0, H), skip=("-y",))
    m.cur = ALU
    m.box((-W / 2, -D - 0.024, H - 0.03), (W / 2, -D - 0.02, H), bevel=0.0015)
    return m, [ENAMEL, BLACK, CHROME, LAMINATE, ALU]


def wall_unit():
    """1.0 m wall cupboard, two doors (origin at its bottom, back on the wall)."""
    m = G.Mesh()
    W, D, H = 1.0, 0.32, 0.6
    m.cur = ENAMEL
    m.box((-W / 2, -D + 0.02, 0.0), (W / 2, 0.0, H), bevel=0.004)
    door_panel(m, -W / 2, 0.0, 0.004, H - 0.004, -D + 0.02)
    door_panel(m, 0.0, W / 2, 0.004, H - 0.004, -D + 0.02)
    handle_d(m, -0.05, 0.1, 0.09, vertical=True, depth=0.025, y0=-0.318)
    handle_d(m, 0.05, 0.1, 0.09, vertical=True, depth=0.025, y0=-0.318)
    return m, [ENAMEL, CHROME]


def cooker():
    """A 1960s free-standing gas cooker: cream enamel, black hob with four burners and pan supports, a splashback with
    the knobs, oven door with a window and a chrome bar, a grill drawer under the hob."""
    m = G.Mesh()
    W, D, H = 0.55, 0.6, 0.9
    carcase(m, W, D, H - 0.02)
    # oven door and grill drawer
    door_panel(m, -W / 2, W / 2, 0.12, 0.62, -D + 0.02)
    door_panel(m, -W / 2, W / 2, 0.64, 0.82, -D + 0.02)
    m.cur = GLASS
    m.box((-0.16, -D - 0.002, 0.3), (0.16, -D + 0.001, 0.5))
    m.cur = CHROME
    m.tube([(-0.22, -D + 0.002, 0.59), (-0.2, -D - 0.035, 0.59), (0.2, -D - 0.035, 0.59), (0.22, -D + 0.002, 0.59)], 0.007, seg=8)
    handle_d(m, 0.0, 0.79, 0.16, depth=0.022)
    # the hob
    m.cur = BLACK
    m.box((-W / 2, -D, H - 0.02), (W / 2, 0.0, H), bevel=0.004)
    for bx, by, r in ((-0.13, -0.42, 0.045), (0.13, -0.42, 0.04), (-0.13, -0.18, 0.04), (0.13, -0.18, 0.05)):
        m.cur = STEEL
        m.lathe([(0.0, H + 0.012), (r * 0.6, H + 0.012), (r * 0.62, H + 0.008), (r, H + 0.006), (r * 1.05, H), (r * 1.25, H)],
                seg=16, centre=(bx, by, 0))
        m.cur = BLACK
        m.lathe([(r * 0.35, H + 0.012), (r * 0.5, H + 0.016), (r * 0.5, H + 0.019), (0.0, H + 0.02)], seg=12, centre=(bx, by, 0))
        # cast pan support: four fingers on a ring
        pts = [(bx + 0.085 * math.cos(2 * math.pi * i / 24 * 0.995), by + 0.085 * math.sin(2 * math.pi * i / 24 * 0.995), H + 0.03)
               for i in range(25)]
        m.tube(pts, 0.005, seg=6)
        for a in range(4):
            ang = math.radians(45 + 90 * a)
            m.tube([(bx + 0.085 * math.cos(ang), by + 0.085 * math.sin(ang), H + 0.0),
                    (bx + 0.085 * math.cos(ang), by + 0.085 * math.sin(ang), H + 0.032),
                    (bx + 0.04 * math.cos(ang), by + 0.04 * math.sin(ang), H + 0.034)], 0.005, seg=6)
    # splashback with five knobs
    m.cur = ENAMEL
    m.box((-W / 2, -0.06, H), (W / 2, 0.0, H + 0.17), bevel=0.006, segments=2)
    for k in range(5):
        x = -0.2 + k * 0.1
        m.cur = BAKELITE
        fs = m.lathe([(0.0, 0.0), (0.019, 0.0), (0.02, 0.008), (0.017, 0.022), (0.0, 0.025)], seg=14)
        m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (x, -0.06, H + 0.09))
        m.cur = CHROME
        m.box((x - 0.002, -0.087, H + 0.075), (x + 0.002, -0.084, H + 0.105))
    return m, [ENAMEL, BLACK, STEEL, CHROME, BAKELITE]


def safelight():
    """Darkroom safelight: a black pressed-steel lamp house (26 x 21 x 10 cm) with a red filter in a slide-in frame, on a
    wall bracket, its flex hanging to a switch."""
    m = G.Mesh()
    m.cur = BLACK
    m.box((-0.03, -0.03, 1.0), (0.03, 0.0, 1.12), bevel=0.003)                   # (lifted 0.7 m below: hung at head height)                   # bracket plate
    m.box((-0.012, -0.11, 1.05), (0.012, -0.03, 1.065))                         # arm
    m.box((-0.13, -0.21, 0.94), (0.13, -0.11, 1.15), bevel=0.01, segments=2)     # lamp house
    for k in range(5):                                                         # vents on top
        x = -0.08 + k * 0.04
        m.box((x - 0.012, -0.19, 1.15), (x + 0.012, -0.13, 1.158), bevel=0.002)
    m.cur = ALU
    m.box((-0.115, -0.215, 0.955), (0.115, -0.209, 1.135), skip=("+y",))       # filter frame
    m.cur = FILTER
    m.box((-0.1, -0.218, 0.97), (0.1, -0.212, 1.12))                            # the red filter
    m.cur = RUBBER                                                              # the flex
    lift = list({v for f in m.bm.faces for v in f.verts})
    import bmesh
    bmesh.ops.translate(m.bm, verts=lift, vec=(0, 0, 0.7))
    m.tube([(0.1, -0.16, 1.64), (0.11, -0.16, 1.58), (0.12, -0.03, 1.4), (0.12, -0.01, 0.6), (0.12, -0.01, 0.35)], 0.004, seg=6)
    return m, [BLACK, ALU, FILTER, RUBBER]


def knife_block():
    """A beech knife block (slanted front), four riveted black handles and one empty slot."""
    m = G.Mesh()
    m.cur = WOOD
    prof = [(0.0, 0.0), (0.0, 0.2), (-0.06, 0.24), (-0.16, 0.24), (-0.16, 0.0)]      # (y, z): slanted top toward the front
    m.extrude([(p[0], p[1]) for p in prof], (-0.055, 0.0, 0.0), (0, 1, 0), (0, 0, 1), 0.0, 0.11)
    a = math.radians(-40)
    for k in range(5):
        x = -0.04 + k * 0.02
        if k == 2:      # the empty slot: a dark gash in the slanted top
            m.cur = BLACK
            fs = m.box((x - 0.0015, -0.05, -0.0005), (x + 0.0015, 0.05, 0.0005))
            m.move(fs, Matrix.Rotation(math.atan2(0.04, 0.06), 3, "X"), (0, -0.03, 0.22))
            continue
        m.cur = BAKELITE
        fs = m.box((-0.007, -0.011, 0.0), (0.007, 0.011, 0.11))
        m.move(fs, Matrix.Rotation(a, 3, "X"), (x, -0.03 - 0.02 * (k % 2), 0.215))
    return m, [WOOD, BAKELITE, BLACK]


def hatch_frame():
    """The dumbwaiter hatch in the kitchen wall: a painted timber lining and architrave round a 0.6 m square opening
    (the panel is SM_HwHatchPanel). Origin at the opening's bottom centre on the wall face."""
    m = G.Mesh()
    m.cur = PAINT
    O, A, T = 0.3, 0.06, 0.02
    m.box((-O - A, -T, -A), (-O, 0.0, 2 * O + A), bevel=0.004)
    m.box((O, -T, -A), (O + A, 0.0, 2 * O + A), bevel=0.004)
    m.box((-O, -T, 2 * O), (O, 0.0, 2 * O + A), bevel=0.004)
    m.box((-O - 0.02, -0.06, -A), (O + 0.02, 0.0, 0.0), bevel=0.004)            # the sill
    # the lining (into the wall) and the dark shaft behind
    m.box((-O, 0.0, 0.0), (-O + 0.012, 0.14, 2 * O))
    m.box((O - 0.012, 0.0, 0.0), (O, 0.14, 2 * O))
    m.cur = BLACK
    m.face([(-O, 0.14, 0.0), (O, 0.14, 0.0), (O, 0.14, 2 * O), (-O, 0.14, 2 * O)], normal=(0, -1, 0))
    m.cur = BRASS                                                               # the latch keep
    m.box((-0.02, -0.03, 2 * O + 0.005), (0.02, -0.01, 2 * O + 0.025))
    return m, [PAINT, BLACK, BRASS]


def hatch_panel():
    """The hatch's sliding panel (rises in its grooves): a painted plywood panel with a brass finger pull and latch."""
    m = G.Mesh()
    m.cur = PAINT
    m.box((-0.296, 0.004, 0.0), (0.296, 0.022, 0.6), bevel=0.003)
    m.cur = BRASS
    m.box((-0.05, -0.004, 0.05), (0.05, 0.004, 0.08), bevel=0.003)
    m.box((-0.012, -0.012, 0.56), (0.012, 0.004, 0.6), bevel=0.002)
    return m, [PAINT, BRASS]


def kitchen_clock():
    """A 1960s electric kitchen clock, 28 cm: cream plastic case, baton dial, black hands stopped at 11:20, a red
    second hand at 47 s, a domed glass."""
    m = G.Mesh()
    R = 0.14
    m.cur = ENAMEL
    fs = m.lathe([(0.0, 0.0), (R - 0.01, 0.0), (R, 0.006), (R + 0.004, 0.025), (R, 0.045), (R - 0.012, 0.05), (R - 0.014, 0.044)], seg=40)
    m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (0, 0, 0))
    m.cur = DIAL
    fs = m.lathe([(0.0, 0.04), (R - 0.014, 0.04)], seg=40)
    m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (0, 0, 0))
    m.cur = HANDS
    for k in range(12):                                         # batons; double at 12
        a = math.radians(90 - 30 * k)
        L = 0.022 if k % 3 == 0 else 0.013
        for off in ((-0.004, 0.004) if k == 0 else (0.0,)):
            cx, cz = math.cos(a) * (R - 0.03 - L / 2) + off, math.sin(a) * (R - 0.03 - L / 2)
            fs = m.box((-0.0022, -0.0005, -L / 2), (0.0022, 0.0, L / 2))
            m.move(fs, Matrix.Rotation(math.radians(30 * k), 3, "Y"), (cx, -0.0405, cz))

    def hand(angle_deg, length, width, y, zone):
        m.cur = zone
        fs = m.box((-width / 2, -0.0008, -0.015), (width / 2, 0.0, length))
        m.move(fs, Matrix.Rotation(math.radians(angle_deg), 3, "Y"), (0, y, 0))
    hand(30 * 11 + 20 * 0.5, 0.07, 0.007, -0.042, HANDS)          # 11:20
    hand(20 * 6, 0.1, 0.005, -0.0435, HANDS)
    hand(47 * 6, 0.105, 0.0015, -0.045, RED)
    m.cur = RED
    fs = m.lathe([(0.0, 0.0), (0.004, 0.0), (0.004, 0.004), (0.0, 0.005)], seg=10)
    m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (0, -0.0455, 0))
    m.slot, m.cur = 1, GLASS
    fs = m.lathe([(0.0, 0.058), (0.06, 0.056), (0.1, 0.052), (R - 0.012, 0.047)], seg=40)
    m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (0, 0, 0))
    m.slot = 0
    return m, [ENAMEL, DIAL, HANDS, RED]


def ceiling_light():
    """The halls' opal flush light (1960s): a pressed-steel ceiling plate and gallery, an opal glass bowl held by three
    screws. Origin under the bowl; the plate is 0.196 m above it (on the ceiling)."""
    m = G.Mesh()
    m.cur = ENAMEL
    m.lathe([(0.0, 0.0), (0.12, 0.0), (0.125, -0.006), (0.118, -0.012), (0.1, -0.03), (0.098, -0.04), (0.0, -0.04)], seg=32)
    m.cur = BRASS
    for k in range(3):
        a = 2 * math.pi * k / 3
        m.lathe([(0.0, -0.045), (0.006, -0.045), (0.006, -0.03), (0.0, -0.03)], seg=8, centre=(0.098 * math.cos(a), 0.098 * math.sin(a), 0))
    m.cur = OPAL
    m.lathe([(0.093, -0.035), (0.096, -0.06), (0.094, -0.1), (0.085, -0.14), (0.068, -0.17), (0.042, -0.19), (0.0, -0.196)], seg=32)
    import bmesh
    bmesh.ops.translate(m.bm, verts=list(m.bm.verts), vec=(0, 0, 0.196))     # origin under the bowl (pivot on the floor rule)
    return m, [ENAMEL, BRASS, OPAL]


def kitchen_table():
    """A 1960s kitchen table, 0.9 x 0.75 m: a formica top in an aluminium edge band on a chrome tube frame, rubber feet.
    Free-standing: centred on the origin."""
    m = G.Mesh()
    W, D, H = 0.9, 0.75, 0.74
    m.cur = LAMINATE
    m.box((-W / 2, -D / 2, H - 0.028), (W / 2, D / 2, H), skip=("-x", "+x", "-y", "+y"))
    m.box((-W / 2 + 0.002, -D / 2 + 0.002, H - 0.028), (W / 2 - 0.002, D / 2 - 0.002, H - 0.001), skip=("+z",))
    m.cur = ALU
    for lo, hi in (((-W / 2 - 0.003, -D / 2 - 0.003), (W / 2 + 0.003, -D / 2)), ((-W / 2 - 0.003, D / 2), (W / 2 + 0.003, D / 2 + 0.003)),
                   ((-W / 2 - 0.003, -D / 2), (-W / 2, D / 2)), ((W / 2, -D / 2), (W / 2 + 0.003, D / 2))):
        m.box((lo[0], lo[1], H - 0.03), (hi[0], hi[1], H + 0.001))
    m.cur = ENAMEL                                                      # the apron under the top
    m.box((-W / 2 + 0.05, -D / 2 + 0.05, H - 0.1), (W / 2 - 0.05, D / 2 - 0.05, H - 0.028), skip=("+z", "-z"))
    m.cur = CHROME
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * (W / 2 - 0.06), sy * (D / 2 - 0.06)
            m.tube([(x * 1.03, y * 1.03, 0.012), (x, y, H - 0.03)], 0.0125, seg=12)
            m.cur = RUBBER
            m.lathe([(0.0, 0.0), (0.014, 0.0), (0.014, 0.014), (0.0, 0.014)], seg=10, centre=(x * 1.03, y * 1.03, 0))
            m.cur = CHROME
    m.tube([(-W / 2 + 0.06, -D / 2 + 0.07, 0.16), (W / 2 - 0.06, -D / 2 + 0.07, 0.16)], 0.008, seg=8)    # foot rail
    m.tube([(-W / 2 + 0.06, D / 2 - 0.07, 0.16), (W / 2 - 0.06, D / 2 - 0.07, 0.16)], 0.008, seg=8)
    return m, [LAMINATE, ALU, ENAMEL, CHROME, RUBBER]


def flat_door(front=True):
    """A flat's door leaf, same axes as the kit's SM_DoorLeaf (hinge on the origin, the leaf toward +X, 0.974 x 2.17 m,
    45 mm, both faces at y = +/-0.0225) so DoorView hangs it unchanged. Flush ply faces with a planted bead making two
    panels. The front door: brass letter plate at 1.0 m, a peephole at 1.5 m, a Yale night latch above a brass knob, on
    both faces (inside: the latch's case). Inside doors: a brass knob only."""
    m = G.Mesh()
    X0, X1, Z0, Z1, T = 0.003, 0.977, 0.006, 2.176, 0.0225
    zone = DOOR if front else DOORIN
    m.cur = zone
    m.box((X0, -T, Z0), (X1, T, Z1), bevel=0.003)
    for s in (-1, 1):
        for (a, b) in ((0.12, 0.85), (0.98, 2.04)):            # two planted-bead panels
            x0, x1 = 0.12, 0.857
            for lo, hi in (((x0, a), (x1, a + 0.018)), ((x0, b - 0.018), (x1, b)), ((x0, a), (x0 + 0.018, b)), ((x1 - 0.018, a), (x1, b))):
                y0, y1 = (T, T + 0.007) if s > 0 else (-T - 0.007, -T)
                m.box((lo[0], y0, lo[1]), (hi[0], y1, hi[1]), bevel=0.002)
        y = T if s > 0 else -T
        m.cur = BRASS
        # knob on a rose (60 mm backset from the latch edge)
        kx = X1 - 0.065
        fs = m.lathe([(0.0, 0.0), (0.028, 0.0), (0.029, 0.004), (0.012, 0.008), (0.009, 0.03), (0.024, 0.045), (0.026, 0.06), (0.018, 0.07), (0.0, 0.072)], seg=16)
        m.move(fs, Matrix.Rotation(math.radians(-90 if s > 0 else 90), 3, "X"), (kx, y, 0.98))
        if front:
            # letter plate with its flap
            m.box((0.37, y if s > 0 else y - 0.006, 1.02), (0.63, y + 0.006 if s > 0 else y, 1.075), bevel=0.002)
            m.cur = BLACK
            m.box((0.39, y + (0.0062 if s > 0 else -0.0068), 1.035), (0.61, y + (0.0068 if s > 0 else -0.0062), 1.06))
            m.cur = BRASS
            # peephole: a brass ring with a dark lens
            fs = m.lathe([(0.0, 0.0), (0.011, 0.0), (0.011, 0.004), (0.006, 0.006), (0.0, 0.006)], seg=12)
            m.move(fs, Matrix.Rotation(math.radians(-90 if s > 0 else 90), 3, "X"), (0.49, y, 1.52))
            m.cur = BLACK
            fs = m.lathe([(0.0, 0.0061), (0.0055, 0.0061)], seg=12)
            m.move(fs, Matrix.Rotation(math.radians(-90 if s > 0 else 90), 3, "X"), (0.49, y, 1.52))
            # Yale night latch: the cylinder outside, the case inside
            m.cur = BRASS
            if s < 0:
                fs = m.lathe([(0.0, 0.0), (0.017, 0.0), (0.016, 0.01), (0.0, 0.012)], seg=14)
                m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (kx, y, 1.32))
            else:
                m.box((kx - 0.045, y, 1.27), (kx + 0.03, y + 0.028, 1.37), bevel=0.003)
        m.cur = zone
    return m, [zone, BRASS, BLACK]


def curtain():
    """One floor-length curtain panel, 0.75 m gathered on a rail: pleated folds deepest at the top, hanging slack at
    the hem. Back toward the wall (y = 0), origin at the hem."""
    import bmesh
    m = G.Mesh()
    m.cur = FABRIC
    nx, nz, W, H = 48, 18, 0.75, 2.38
    rows = []
    for j in range(nz + 1):
        t = j / nz
        z = 0.02 + H * t
        amp = 0.035 + 0.02 * t
        rows.append([(W * i / nx - W / 2, -0.06 - amp * (0.5 + 0.5 * math.sin(2 * math.pi * 7 * i / nx + 0.3 * math.sin(3 * t))), z) for i in range(nx + 1)])
    # front and back sheets (both seen: from the room and through the glass)
    m.quad_strip(rows)
    back = [[(x, y + 0.004, z) for (x, y, z) in r] for r in rows]
    fs = m.quad_strip(back)
    for f in fs:
        f.normal_flip()
    # the rail and its end finials
    m.cur = BRASS
    m.tube([(-W / 2 - 0.06, -0.07, H + 0.06), (W / 2 + 0.06, -0.07, H + 0.06)], 0.009, seg=10)
    return m, [FABRIC, BRASS]


def rug():
    """A worn wool rug, 1.4 x 2.0 m, 8 mm pile, a fringe at the short ends. Centred on the origin."""
    m = G.Mesh()
    m.cur = RUG
    m.box((-0.7, -1.0, 0.0), (0.7, 1.0, 0.008), bevel=0.003)
    m.cur = DIAL
    for sy in (-1, 1):
        for i in range(28):
            x = -0.68 + i * 0.05
            m.box((x - 0.006, sy * 1.0 - (0.04 if sy < 0 else 0), 0.0), (x + 0.006, sy * 1.0 + (0.04 if sy > 0 else 0), 0.003))
    return m, [RUG, DIAL]


def photo_frame():
    """A framed black-and-white photograph for a wall, 0.3 x 0.4 m: a dark stained moulding, a cream mount, glass.
    Back on the wall (y = 0), origin at the bottom."""
    m = G.Mesh()
    m.cur = WOOD
    w, h, f = 0.3, 0.4, 0.025
    for lo, hi in (((-w / 2, -0.02, 0.0), (w / 2, 0.0, f)), ((-w / 2, -0.02, h - f), (w / 2, 0.0, h)),
                   ((-w / 2, -0.02, 0.0), (-w / 2 + f, 0.0, h)), ((w / 2 - f, -0.02, 0.0), (w / 2, 0.0, h))):
        m.box(lo, hi, bevel=0.003)
    m.cur = DIAL
    m.box((-w / 2 + f, -0.012, f), (w / 2 - f, -0.006, h - f))
    m.cur = PHOTO
    m.box((-0.07, -0.0125, 0.1), (0.07, -0.012, 0.3))
    m.slot, m.cur = 1, GLASS
    m.face([(-w / 2 + f, -0.016, f), (w / 2 - f, -0.016, f), (w / 2 - f, -0.016, h - f), (-w / 2 + f, -0.016, h - f)], normal=(0, -1, 0))
    m.slot = 0
    return m, [WOOD, DIAL, PHOTO]


def wardrobe():
    """A 1960s teak-veneer wardrobe, 1.2 x 0.6 x 1.95 m on short splayed legs: two doors, brass pulls, a drawer below,
    a plinth moulding. Back on y = 0, front toward -Y."""
    m = G.Mesh()
    W, D, H, L = 1.2, 0.58, 1.95, 0.12
    m.cur = WOOD
    m.box((-W / 2, -D, L), (W / 2, 0.0, H), bevel=0.006, segments=2)
    for x0, x1 in ((-W / 2 + 0.01, -0.003), (0.003, W / 2 - 0.01)):
        m.box((x0, -D - 0.018, L + 0.27), (x1, -D, H - 0.03), bevel=0.003)
    m.box((-W / 2 + 0.01, -D - 0.018, L + 0.02), (W / 2 - 0.01, -D, L + 0.25), bevel=0.003)
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * (W / 2 - 0.06), -D / 2 + sy * (D / 2 - 0.06)
            m.tube([(x, y, L), (x + sx * 0.02, y + sy * 0.015, 0.0)], 0.014, seg=8)
    m.cur = BRASS
    for x in (-0.04, 0.04):
        m.box((x - 0.006, -D - 0.032, L + 1.0), (x + 0.006, -D - 0.018, L + 1.16), bevel=0.002)
    m.box((-0.07, -D - 0.03, L + 0.13), (0.07, -D - 0.018, L + 0.145), bevel=0.002)
    return m, [WOOD, BRASS]


def chest():
    """A 1960s teak chest of four drawers, 0.8 x 0.45 x 0.88 m, brass ring pulls. Back on y = 0."""
    m = G.Mesh()
    W, D, H, L = 0.8, 0.45, 0.88, 0.08
    m.cur = WOOD
    m.box((-W / 2, -D, L), (W / 2, 0.0, H), bevel=0.005, segments=2)
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * (W / 2 - 0.05), -D / 2 + sy * (D / 2 - 0.05)
            m.tube([(x, y, L), (x + sx * 0.015, y + sy * 0.01, 0.0)], 0.012, seg=8)
    hh = (H - L - 0.04) / 4
    for k in range(4):
        z0 = L + 0.02 + k * hh
        m.box((-W / 2 + 0.015, -D - 0.016, z0 + 0.004), (W / 2 - 0.015, -D, z0 + hh - 0.004), bevel=0.003)
        m.cur = BRASS
        for x in (-0.2, 0.2):
            m.tube([(x - 0.03, -D - 0.02, z0 + hh / 2), (x, -D - 0.028, z0 + hh / 2 - 0.012), (x + 0.03, -D - 0.02, z0 + hh / 2)], 0.004, seg=6)
        m.cur = WOOD
    return m, [WOOD, BRASS]


def bedding():
    """What lies on a single iron bed: a ticking mattress (0.9 x 1.9 m), a sheet, a brown wool blanket folded back,
    a pillow with a dent. Centred, origin under the mattress."""
    m = G.Mesh()
    m.cur = TICKING
    m.box((-0.44, -0.95, 0.0), (0.44, 0.95, 0.15), bevel=0.04, segments=3)
    m.cur = LINEN
    m.box((-0.46, -0.85, 0.12), (0.46, 0.6, 0.165), bevel=0.02, segments=2)
    # the blanket, with a soft fold back near the pillow
    m.cur = BLANKET
    rows = []
    for j in range(13):
        t = j / 12
        y = -0.97 + t * 1.45
        sag = 0.006 * math.sin(t * 9.0)
        # draped: flat over the top, falling over the mattress' sides
        rows.append([(-0.5 + 1.0 * i / 10, y, (0.19 if 1 <= i <= 9 else 0.1) + sag + 0.004 * math.sin(i * 1.3 + j)) for i in range(11)])
    m.quad_strip(rows)
    m.box((-0.47, 0.44, 0.17), (0.47, 0.6, 0.215), bevel=0.02, segments=2)   # the turned-down band
    m.cur = LINEN
    m.box((-0.33, 0.66, 0.15), (0.33, 0.93, 0.27), bevel=0.05, segments=3)  # pillow
    return m, [TICKING, LINEN, BLANKET]


def mailboxes():
    """The lobby's wall of letterboxes, 2.4 x 0.3 x 1.6 m: a stained timber case of 4 x 6 brass-fronted boxes, each with
    a slot, a lock and a card holder. Back on y = 0."""
    m = G.Mesh()
    W, D, H, Z0 = 2.4, 0.3, 1.6, 0.3
    m.cur = WOOD
    m.box((-W / 2, -D, Z0), (W / 2, 0.0, Z0 + H), bevel=0.006)
    m.box((-W / 2 + 0.03, -D + 0.03, 0.0), (W / 2 - 0.03, -0.02, Z0))       # plinth
    cols, rows = 6, 4
    cw, rh = (W - 0.08) / cols, (H - 0.08) / rows
    for i in range(cols):
        for j in range(rows):
            x0 = -W / 2 + 0.04 + i * cw + 0.008
            z0 = Z0 + 0.04 + j * rh + 0.008
            x1, z1 = x0 + cw - 0.016, z0 + rh - 0.016
            m.cur = BRASS
            m.box((x0, -D - 0.006, z0), (x1, -D, z1), bevel=0.002)
            m.cur = BLACK
            m.box((x0 + 0.04, -D - 0.0065, z1 - 0.07), (x1 - 0.04, -D - 0.0055, z1 - 0.05))     # the slot
            m.cur = DIAL
            m.box((x0 + 0.05, -D - 0.008, z0 + 0.06), (x1 - 0.05, -D - 0.006, z0 + 0.1))       # name card
            m.cur = BRASS
            m.box((x1 - 0.035, -D - 0.014, z0 + 0.03), (x1 - 0.02, -D - 0.006, z0 + 0.045))    # lock
    return m, [WOOD, BRASS, BLACK, DIAL]


def basin():
    """A pedestal wash basin in white vitreous china (0.55 x 0.42 m, rim at 0.82 m), two brass-and-chrome pillar taps,
    crazed and stained under the taps. Back on y = 0."""
    m = G.Mesh()
    m.cur = ENAMEL
    m.lathe([(0.11, 0.0), (0.12, 0.01), (0.1, 0.05), (0.085, 0.4), (0.09, 0.62), (0.12, 0.66)], seg=20, centre=(0, -0.2, 0))
    m.box((-0.275, -0.42, 0.68), (0.275, 0.0, 0.82), bevel=0.03, segments=3, skip=("+z",))
    # the bowl's rim and a shallow sunk bowl
    m.box((-0.275, -0.42, 0.8), (0.275, 0.0, 0.82), bevel=0.01, skip=("-z",))
    m.cur = STEEL
    m.lathe([(0.0, 0.822), (0.17, 0.822)], seg=24, centre=(0, -0.22, 0))
    for x in (-0.12, 0.12):
        m.cur = CHROME
        m.lathe([(0.0, 0.82), (0.022, 0.82), (0.016, 0.84), (0.014, 0.9), (0.02, 0.92), (0.0, 0.93)], seg=12, centre=(x, -0.05, 0))
        m.tube([(x, -0.05, 0.89), (x, -0.11, 0.885), (x, -0.12, 0.865)], 0.007, seg=8)
    return m, [ENAMEL, STEEL, CHROME]


PROPS = {
    "SM_HwSinkUnit": sink_unit, "SM_HwBaseUnit": base_unit, "SM_HwWallUnit": wall_unit, "SM_HwCooker": cooker,
    "SM_HwSafelight": safelight, "SM_HwKnifeBlock": knife_block, "SM_HwHatchFrame": hatch_frame,
    "SM_HwHatchPanel": hatch_panel, "SM_HwKitchenClock": kitchen_clock, "SM_HwCeilingLight": ceiling_light,
    "SM_HwKitchenTable": kitchen_table, "SM_HwFlatDoor": lambda: flat_door(True), "SM_HwRoomDoor": lambda: flat_door(False),
    "SM_HwCurtain": curtain, "SM_HwRug": rug, "SM_HwPhotoFrame": photo_frame,
    "SM_HwWardrobe": wardrobe, "SM_HwChest": chest, "SM_HwBedding": bedding,
    "SM_HwMailboxes": mailboxes, "SM_HwBasin": basin,
}
SIZES = {"SM_HwPhotoFrame": 512, "SM_HwKnifeBlock": 512, "SM_HwHatchPanel": 512, "SM_HwKitchenClock": 512, "SM_HwCeilingLight": 512, "SM_HwSafelight": 512}


def glass_texture(tex_dir, size=256):
    """Shared old glass (oven window, clock glass): faintly grey, dust and grease film, alpha by film."""
    rng = np.random.default_rng(1964)
    # smooth tileable film: low-frequency noise built in the Fourier domain (no blocks), plus fine dust specks
    f = np.fft.fftfreq(size) * size
    fx, fy = np.meshgrid(f, f)
    spec = np.fft.fft2(rng.standard_normal((size, size))) * np.exp(-(np.sqrt(fx ** 2 + fy ** 2) / 6.0) ** 2)
    g = np.real(np.fft.ifft2(spec)).astype(np.float32)
    g = (g - g.min()) / (g.max() - g.min() + 1e-6)
    g = np.clip(g * 0.85 + (rng.random((size, size)) > 0.995) * 0.6, 0, 1)
    film = np.clip((g - 0.35) * 1.4, 0, 1)
    rgb = np.dstack([0.55 + film * 0.1, 0.56 + film * 0.08, 0.53 + film * 0.04])
    G.save_png(Path(tex_dir) / "T_HarrowGlass_A.png", np.dstack([rgb, 0.12 + film * 0.35]).astype(np.float32), True)
    ms = np.dstack([np.zeros_like(film)] * 3 + [0.92 - film * 0.4])
    G.save_png(Path(tex_dir) / "T_HarrowGlass_MS.png", ms.astype(np.float32), False)


def provenance(name):
    return {"tool": "Blender 4.2 LTS (procedural, scripted by Claude: blender/scripts/harrow/props.py)", "plan": "n/a",
            "licence": "own work", "prompt": "none (no AI generation)",
            "human_edits": f"Harrow Court hero prop ({name}, Tomorrow's Files P6): modelled to real 1960s dimensions; "
                           "textures baked from procedural shading (own work)"}


def build(name, bake, out):
    G.reset()
    m, zones = PROPS[name]()
    obj = m.to_object(name + "_LOD0", smooth_angle=35.0)
    set_name = name[3:]
    obj.data.materials.append(G.material(set_name, TEX))
    has_glass = any(f.material_index == 1 for f in obj.data.polygons)
    if has_glass:
        obj.data.materials.append(G.material("HarrowGlass", TEX))
    # the oven window is a box on slot 0 by construction: move GLASS faces to the glass slot
    zl = np.zeros(len(obj.data.polygons), np.int32)
    obj.data.attributes["hl_zone"].data.foreach_get("value", zl)
    if (zl == GLASS).any():
        if not has_glass:
            obj.data.materials.append(G.material("HarrowGlass", TEX))
        for p in obj.data.polygons:
            if zl[p.index] == GLASS:
                p.material_index = 1
    G.unwrap([obj], margin=0.004, angle=40.0)
    if bake:
        kinds = ("A", "N", "MS", "AO") + (("E",) if any(z in GLOW for z in zones) else ())
        G.bake([obj], shader_for(zones), set_name, SIZES.get(name, 1024), tex_dir=TEX, kinds=kinds)
        mat = bpy.data.materials["M_" + set_name]
        for n in list(mat.node_tree.nodes):
            if n.type == "TEX_IMAGE":
                mat.node_tree.nodes.remove(n)
        G.material(set_name, TEX)
    bpy.context.scene["hl_provenance"] = json.dumps(provenance(name))
    print(f"[harrow_props] {name}: {G.tris(obj)} tris")
    bpy.ops.wm.save_as_mainfile(filepath=str(Path(out) / f"{name}.blend"))


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    ap.add_argument("--bake", action="store_true")
    ap.add_argument("--only", nargs="*")
    a = ap.parse_args(argv)
    Path(a.out).mkdir(parents=True, exist_ok=True)
    TEX.mkdir(parents=True, exist_ok=True)
    if a.bake:
        glass_texture(TEX)
    for name in a.only or PROPS:
        build(name, a.bake, a.out)


if __name__ == "__main__":
    main()
