"""Harrow Court round 3: the wet fixtures (owner audit 2026-10-17: "no bath/sink fixtures"). A 1970s council bathroom
(pressed-steel bath in a panelled surround, close-coupled WC, pedestal basin, mirror cabinet, towel on a rail, bath mat),
the kitchen's gas water heater, and the basement laundry (twin tub, mangle, Belfast sink, a line of washing, milk crates).

Real dimensions (BS 1189 bath 1700 x 700, rim 0.55; WC seat 0.40; basin rim 0.82; Belfast sink 610 x 455 x 255; a pint
bottle 0.225 x 0.08). Kit axes as props.py: +Z up, origin on the floor, back on y = 0, front toward -Y.
"""
from __future__ import annotations

import math

from mathutils import Matrix

import props as P
import fx_common as C
from fx_common import (BATHMAT, BRICKP, COPPER, FOIL, GALV, IRON, MILK, PORCELAIN, ROLLER, RUBBERG, SEATW, SHEETW,
                       SHIRT, TEAL, TEATOWEL, TIMBER, TOWEL, cyl, elbow_path, rbox)
import gold as G

rrect = P.rrect


def ring_at(hx, hy, rc, z, cx=0.0, cy=0.0, n=3, side=4):
    return [(x + cx, y + cy, z) for (x, y) in rrect(hx, hy, rc, n, side)]


def ell(ax, ay, z, cx=0.0, cy=0.0, n=28):
    return [(cx + ax * math.cos(2 * math.pi * k / n), cy + ay * math.sin(2 * math.pi * k / n), z) for k in range(n)]


def cloth(m, loop_yz, x0, x1, nx=10, wave=0.0, phase=0.0, sag=None):
    """A thick strip of cloth: a closed (y, z) cross-section loop swept along X from x0 to x1, gently waved in Y
    (wave amplitude, metres) and sagging in Z by sag(t). Wound outward whatever the loop's direction."""
    a = sum(loop_yz[i][0] * loop_yz[(i + 1) % len(loop_yz)][1] - loop_yz[(i + 1) % len(loop_yz)][0] * loop_yz[i][1]
            for i in range(len(loop_yz)))
    loop = loop_yz if a > 0 else list(reversed(loop_yz))
    ztop = max(z for _, z in loop)
    rows = []
    for i in range(nx + 1):
        t = i / nx
        x = x0 + (x1 - x0) * t
        dy = wave * math.sin(t * math.pi * 3.0 + phase)
        dz = sag(t) if sag else 0.0
        rows.append([(x, y + dy * min(1.0, (ztop - z) * 3.0), z + dz) for (y, z) in loop])
    return m.quad_strip(rows, closed=True, cap0=True, cap1=True)


def over_bar(y_bar, z_bar, r_bar, front, back, t=0.006, n=5):
    """Cross-section of a cloth hung over a horizontal bar: `front` m down the -Y side, `back` m down the +Y side."""
    R0, R1 = r_bar + 0.001, r_bar + 0.001 + t
    pts = [(y_bar - R1, z_bar - front), (y_bar - R1, z_bar)]
    pts += [(y_bar - R1 * math.cos(math.radians(a)), z_bar + R1 * math.sin(math.radians(a))) for a in range(30, 180, 30)]
    pts += [(y_bar + R1, z_bar), (y_bar + R1, z_bar - back)]
    ins = [(y_bar + R0, z_bar - back + 0.004), (y_bar + R0, z_bar)]
    ins += [(y_bar + R0 * math.cos(math.radians(a)), z_bar + R0 * math.sin(math.radians(a))) for a in range(30, 180, 30)]
    ins += [(y_bar - R0, z_bar), (y_bar - R0, z_bar - front + 0.004)]
    return pts + ins


def pillar_tap(m, x, y, z, hot, scale=1.0, spout=-1):
    """A chrome pillar tap with a cross head and a red or blue index, its spout toward `spout` (-1: -Y)."""
    s = scale
    m.cur = P.CHROME
    m.lathe([(0.0, z), (0.024 * s, z), (0.022 * s, z + 0.012 * s), (0.015 * s, z + 0.02 * s), (0.014 * s, z + 0.09 * s),
             (0.017 * s, z + 0.1 * s), (0.017 * s, z + 0.11 * s), (0.006 * s, z + 0.115 * s), (0.0, z + 0.116 * s)], seg=14, centre=(x, y, 0))
    m.tube([(x, y, z + 0.075 * s), (x, y + spout * 0.06 * s, z + 0.07 * s), (x, y + spout * 0.08 * s, z + 0.045 * s)], 0.008 * s, seg=10)
    for a in range(4):
        ang = math.radians(45 + 90 * a)
        m.tube([(x, y, z + 0.116 * s), (x + math.cos(ang) * 0.035 * s, y + math.sin(ang) * 0.035 * s, z + 0.118 * s)], 0.005 * s, seg=6)
    m.cur = P.RED if hot else P.BOOKB
    m.lathe([(0.0, z + 0.118 * s), (0.007 * s, z + 0.118 * s), (0.007 * s, z + 0.124 * s), (0.0, z + 0.125 * s)], seg=10, centre=(x, y, 0))


def plug_chain(m, top, bottom, links=10):
    """A bead chain from the overflow to a black rubber plug lying in the bowl."""
    m.cur = P.CHROME
    pts = []
    for k in range(links + 1):
        t = k / links
        pts.append((top[0] + (bottom[0] - top[0]) * t, top[1] + (bottom[1] - top[1]) * t,
                    top[2] + (bottom[2] - top[2]) * t - 0.03 * math.sin(math.pi * t)))
    m.tube(pts, 0.0018, seg=4)
    m.cur = P.RUBBER
    m.lathe([(0.0, bottom[2]), (0.02, bottom[2]), (0.018, bottom[2] + 0.012), (0.0, bottom[2] + 0.013)], seg=12, centre=(bottom[0], bottom[1], 0))


# ------------------------------------------------------------------ bathroom

def bath():
    """A 1970s pressed-steel bath, 1700 x 700 mm, rim 0.55 m, in a painted hardboard panel on the front and both ends
    (it is the flats' hide spot, a "tub": the inside is deep and real). White enamel, a sloped back at the -X end, two
    pillar taps and the overflow at the +X end, a plug on its chain. Back on y = 0."""
    m = G.Mesh()
    W, D, H = 1.7, 0.7, 0.55
    cy = -D / 2
    # the enamelled rim and the tub, one strip of rings from under the lip down to the bottom
    m.cur = PORCELAIN
    rings = [ring_at(0.85, 0.35, 0.03, H - 0.035, 0, cy), ring_at(0.852, 0.352, 0.032, H - 0.01, 0, cy),
             ring_at(0.845, 0.345, 0.03, H, 0, cy), ring_at(0.79, 0.296, 0.14, H + 0.002, -0.03, cy),
             ring_at(0.776, 0.284, 0.13, H - 0.015, -0.03, cy), ring_at(0.73, 0.268, 0.12, H - 0.13, 0.0, cy),
             ring_at(0.66, 0.248, 0.105, H - 0.3, 0.05, cy), ring_at(0.6, 0.232, 0.09, H - 0.375, 0.07, cy)]
    m.quad_strip(rings, closed=True, cap1=False)
    # the bottom, flat, facing up
    m.face(rings[-1], normal=(0, 0, 1))
    # panels: front and ends (painted hardboard, white gloss), a recessed plinth, cover beads at the corners
    m.cur = P.GLOSSW
    m.box((-W / 2 + 0.012, -D + 0.012, 0.05), (W / 2 - 0.012, -0.002, H - 0.036), skip=("+y", "+z", "-z"))
    m.cur = RUBBERG
    m.box((-W / 2 + 0.04, -D + 0.04, 0.0), (W / 2 - 0.04, -0.01, 0.05), skip=("+y", "+z"))
    m.cur = P.GLOSSW
    for sx in (-1, 1):
        m.box((sx * (W / 2 - 0.012) - 0.012, -D + 0.002, 0.05), (sx * (W / 2 - 0.012) + 0.012, -D + 0.026, H - 0.036), bevel=0.006, segments=2)
    m.box((-W / 2, -D + 0.004, 0.05), (W / 2, -D + 0.018, 0.075), bevel=0.004)          # the bottom bead
    # the taps on the deck at +X, the overflow on the end wall, the plug on its chain
    for y, hot in ((cy + 0.11, True), (cy - 0.11, False)):
        pillar_tap(m, 0.81, y, H, hot, 1.15, spout=0)
        m.cur = P.CHROME
        m.tube([(0.81, y, H + 0.08), (0.77, y, H + 0.078), (0.745, y, H + 0.05)], 0.0095, seg=10)
    m.cur = P.CHROME
    fs = m.lathe([(0.0, 0.0), (0.024, 0.0), (0.024, 0.004), (0.0, 0.006)], seg=14)
    m.move(fs, Matrix.Rotation(math.radians(-90), 3, "Y"), (0.745, cy, H - 0.09))
    m.lathe([(0.0, H - 0.374), (0.026, H - 0.374), (0.026, H - 0.372), (0.0, H - 0.371)], seg=14, centre=(0.6, cy, 0))
    plug_chain(m, (0.742, cy, H - 0.1), (0.55, cy - 0.06, H - 0.372))
    return m, [PORCELAIN, P.GLOSSW, RUBBERG, P.CHROME, P.RED, P.BOOKB, P.RUBBER]


def wc():
    """A close-coupled WC (about 1970): a white vitreous-china pan on its foot, the cistern sitting on the pan's back
    with a chrome lever, a mahogany-effect seat and lid (down), the chrome feed pipe to its stop valve. Back on y = 0."""
    m = G.Mesh()
    m.cur = PORCELAIN
    yc = -0.455
    pan = [ell(0.105, 0.15, 0.0, 0, -0.33), ell(0.1, 0.145, 0.04, 0, -0.335), ell(0.098, 0.15, 0.16, 0, -0.35),
           ell(0.13, 0.2, 0.28, 0, -0.38), ell(0.168, 0.235, 0.36, 0, yc + 0.02), ell(0.178, 0.245, 0.385, 0, yc),
           ell(0.175, 0.24, 0.392, 0, yc), ell(0.14, 0.195, 0.392, 0, yc - 0.005), ell(0.1, 0.13, 0.3, 0, yc + 0.01)]
    m.quad_strip(pan, closed=True)
    m.cur = P.SCREEN                                                        # water in the trap (seen past the seat)
    m.face(pan[-1], normal=(0, 0, 1))
    m.cur = PORCELAIN
    m.box((-0.12, -0.26, 0.24), (0.12, -0.03, 0.4), bevel=0.03, segments=3, skip=("+y",))      # the pan's back, under the cistern
    m.box((-0.24, -0.205, 0.4), (0.24, -0.01, 0.775), bevel=0.022, segments=3)                  # cistern
    m.box((-0.248, -0.212, 0.775), (0.248, -0.004, 0.8), bevel=0.012, segments=2)               # its lid
    # seat and lid, down
    m.cur = SEATW
    seat = [ell(0.18, 0.235, 0.398, 0, yc), ell(0.183, 0.238, 0.41, 0, yc), ell(0.178, 0.233, 0.42, 0, yc),
            ell(0.125, 0.16, 0.42, 0, yc - 0.01), ell(0.12, 0.155, 0.405, 0, yc - 0.01)]
    m.quad_strip(seat, closed=True)
    lid = [ell(0.186, 0.24, 0.422, 0, yc), ell(0.19, 0.244, 0.432, 0, yc), ell(0.18, 0.234, 0.442, 0, yc),
           ell(0.12, 0.16, 0.446, 0, yc)]
    m.quad_strip(lid, closed=True, cap1=True)
    m.face(list(reversed(ell(0.186, 0.24, 0.422, 0, yc))), normal=(0, 0, -1))
    m.cur = P.CHROME
    for x in (-0.09, 0.09):                                                  # hinges
        m.box((x - 0.018, -0.225, 0.4), (x + 0.018, -0.19, 0.43), bevel=0.006, segments=2)
    m.box((-0.235, -0.215, 0.7), (-0.205, -0.205, 0.73), bevel=0.004)          # lever boss
    m.tube([(-0.22, -0.216, 0.715), (-0.17, -0.232, 0.715), (-0.12, -0.236, 0.708)], 0.005, seg=6)
    m.tube([(0.24, -0.08, 0.72), (0.29, -0.08, 0.72), (0.29, -0.08, 0.2), (0.29, -0.02, 0.2)], 0.0075, seg=8)     # feed pipe
    m.lathe([(0.0, 0.2), (0.016, 0.2), (0.016, 0.24), (0.0, 0.24)], seg=10, centre=(0.29, -0.08, 0))               # stop valve
    return m, [PORCELAIN, P.SCREEN, SEATW, P.CHROME]


def basin():
    """A pedestal wash basin in white vitreous china, 560 x 420 mm, rim at 0.82 m: a deep oval bowl with a soap
    hollow, two pillar taps on the back ledge, the overflow slot and a plug on its chain. Back on y = 0."""
    m = G.Mesh()
    m.cur = PORCELAIN
    cy = -0.21
    # the pedestal: an oval column, swelling to a foot
    ped = [ell(0.115, 0.1, 0.0, 0, -0.17), ell(0.12, 0.105, 0.012, 0, -0.17), ell(0.095, 0.08, 0.06, 0, -0.165),
           ell(0.082, 0.07, 0.4, 0, -0.16), ell(0.1, 0.085, 0.6, 0, -0.165), ell(0.14, 0.11, 0.66, 0, -0.18)]
    m.quad_strip(ped, closed=True)
    rings = [ring_at(0.25, 0.18, 0.1, 0.665, 0, cy + 0.02), ring_at(0.272, 0.2, 0.12, 0.75, 0, cy),
             ring_at(0.28, 0.21, 0.13, 0.805, 0, cy), ring_at(0.276, 0.206, 0.128, 0.82, 0, cy),
             ring_at(0.255, 0.188, 0.12, 0.824, 0, cy - 0.004), ring_at(0.215, 0.135, 0.12, 0.818, 0, cy - 0.03),
             ring_at(0.2, 0.125, 0.115, 0.78, 0, cy - 0.03), ring_at(0.16, 0.1, 0.095, 0.72, 0, cy - 0.03),
             ring_at(0.09, 0.06, 0.055, 0.69, 0, cy - 0.03)]
    m.quad_strip(rings, closed=True)
    m.face(rings[-1], normal=(0, 0, 1))
    m.face(list(reversed(rings[0])), normal=(0, 0, -1))
    m.box((-0.27, -0.03, 0.665), (0.27, 0.0, 0.82), skip=("+y",))           # the back against the wall
    for x, hot in ((-0.14, True), (0.14, False)):
        pillar_tap(m, x, -0.045, 0.822, hot)
    m.cur = P.CHROME
    m.lathe([(0.0, 0.691), (0.02, 0.691), (0.02, 0.693), (0.0, 0.694)], seg=12, centre=(0, cy - 0.03, 0))
    m.box((-0.02, -0.112, 0.79), (0.02, -0.108, 0.8))                         # overflow slot
    plug_chain(m, (0.0, -0.11, 0.792), (0.06, cy - 0.06, 0.694), 8)
    m.cur = P.CREAM                                                           # a cake of soap in the hollow
    m.box((-0.215, -0.09, 0.824), (-0.165, -0.06, 0.842), bevel=0.008, segments=2)
    return m, [PORCELAIN, P.CHROME, P.RED, P.BOOKB, P.RUBBER, P.CREAM]


def mirror_cabinet():
    """A bathroom wall cabinet, 0.46 x 0.14 x 0.56 m: white enamelled steel, a mirror door on a piano hinge with a chrome
    knob, a glass shelf under it with a tooth mug and two brushes. Hangs from its back (y = 0), origin at the bottom."""
    m = G.Mesh()
    W, D, H, Z0 = 0.46, 0.14, 0.56, 0.12
    m.cur = P.GLOSSW
    rbox(m, (-W / 2, -D + 0.02, Z0), (W / 2, 0.0, Z0 + H), 0.008, 2)
    m.box((-W / 2 + 0.008, -D + 0.002, Z0 + 0.008), (W / 2 - 0.008, -D + 0.02, Z0 + H - 0.008), bevel=0.005, segments=2)
    m.cur = P.MIRROR
    m.box((-W / 2 + 0.035, -D - 0.0005, Z0 + 0.035), (W / 2 - 0.035, -D + 0.003, Z0 + H - 0.035))
    m.cur = P.CHROME
    fs = m.lathe([(0.0, 0.0), (0.012, 0.0), (0.013, 0.01), (0.009, 0.016), (0.0, 0.018)], seg=10)
    m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (W / 2 - 0.05, -D, Z0 + H / 2))
    # the glass shelf on two chrome brackets, a mug, brushes
    m.cur = P.CHROME
    for x in (-0.18, 0.18):
        m.tube([(x, -0.002, 0.07), (x, -0.11, 0.022), (x, -0.11, 0.012)], 0.004, seg=6)
    m.slot, m.cur = 1, P.GLASS
    m.box((-0.22, -0.125, 0.006), (0.22, -0.01, 0.012))
    m.slot = 0
    m.cur = P.CERAMIC
    m.lathe([(0.0, 0.012), (0.032, 0.012), (0.034, 0.1), (0.031, 0.1), (0.029, 0.02), (0.0, 0.02)], seg=16, centre=(0.1, -0.065, 0))
    for k, (zone, a) in enumerate(((P.RED, 12.0), (TEAL, -8.0))):
        m.cur = zone
        fs = m.box((-0.004, -0.004, 0.0), (0.004, 0.004, 0.17))
        m.move(fs, Matrix.Rotation(math.radians(a), 3, "Y") @ Matrix.Rotation(math.radians(6 * (k * 2 - 1)), 3, "X"), (0.1 + 0.008 * (k * 2 - 1), -0.065, 0.03))
    import bmesh
    bmesh.ops.translate(m.bm, verts=list(m.bm.verts), vec=(0, 0, -0.006))
    return m, [P.GLOSSW, P.MIRROR, P.CHROME, P.CERAMIC, P.RED, TEAL]


def towel_rail():
    """A chrome towel rail (0.6 m, two posts) on the wall at 1.0 m, an avocado bath towel folded over it, a hand towel
    beside. Back on y = 0, origin at the towel's hem (0.55 m below the rail)."""
    m = G.Mesh()
    zb, yb = 0.55, -0.075
    m.cur = P.CHROME
    for x in (-0.3, 0.3):
        fs = m.lathe([(0.0, 0.0), (0.025, 0.0), (0.025, 0.006), (0.0, 0.008)], seg=12)
        m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (x, 0.0, zb))
        m.tube([(x, -0.002, zb), (x, yb, zb)], 0.009, seg=10)
    m.tube([(-0.31, yb, zb), (0.31, yb, zb)], 0.0095, seg=12)
    m.cur = TOWEL
    cloth(m, over_bar(yb, zb, 0.0095, 0.55, 0.42, 0.008), -0.24, 0.12, nx=12, wave=0.004)
    m.cur = SHEETW
    cloth(m, over_bar(yb, zb, 0.0095, 0.3, 0.26, 0.005), 0.15, 0.27, nx=5, wave=0.003, phase=1.0)
    return m, [P.CHROME, TOWEL, SHEETW]


def bath_mat():
    """A harvest-gold pile bath mat, 0.5 x 0.8 m, 12 mm. Centred on the origin."""
    m = G.Mesh()
    m.cur = BATHMAT
    P.cushion(m, 0.8, 0.5, 0.012, 0.04, 0.006)
    import bmesh
    bmesh.ops.translate(m.bm, verts=list(m.bm.verts), vec=(0, 0, 0.006))
    return m, [BATHMAT]


# ------------------------------------------------------------------ kitchen

def water_heater():
    """The kitchen's instantaneous gas water heater over the sink (Ascot-style, no maker's name): a white enamelled
    case 0.26 x 0.16 x 0.46 m with rounded corners, a sight glass on the pilot, a chrome control knob, the long swivel
    spout, the gas and water pipes in copper down the wall. Back on y = 0; origin at the pipes' ends (0.4 m below)."""
    m = G.Mesh()
    z0 = 0.4
    m.cur = P.GLOSSW
    fs = P.cushion(m, 0.26, 0.16, 0.46, 0.04, 0.02)
    m.move(fs, None, (0, -0.085, z0 + 0.23))
    m.cur = P.CHROMEC                                                         # the flue hood on top
    m.box((-0.1, -0.14, z0 + 0.46), (0.1, -0.02, z0 + 0.5), bevel=0.01, segments=2)
    m.cur = P.SCREEN                                                          # sight glass
    fs = m.lathe([(0.0, 0.0), (0.018, 0.0), (0.018, 0.004), (0.0, 0.005)], seg=12)
    m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (0.0, -0.165, z0 + 0.12))
    m.cur = P.CHROMEC
    fs = m.lathe([(0.0, 0.0), (0.024, 0.0), (0.024, 0.006), (0.02, 0.022), (0.0, 0.024)], seg=14)
    m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (0.07, -0.165, z0 + 0.06))
    m.box((0.066, -0.19, z0 + 0.045), (0.074, -0.186, z0 + 0.075))
    # the swivel spout from the bottom, swung out over the sink
    m.tube(elbow_path([(-0.06, -0.09, z0), (-0.06, -0.09, z0 - 0.05), (-0.06, -0.35, z0 - 0.05), (-0.06, -0.37, z0 - 0.09)], 0.03), 0.009, seg=10)
    m.lathe([(0.0, z0 - 0.06), (0.016, z0 - 0.06), (0.016, z0), (0.0, z0)], seg=12, centre=(-0.06, -0.09, 0))
    m.cur = COPPER
    for x in (0.03, 0.08):
        m.tube(elbow_path([(x, -0.09, z0), (x, -0.09, z0 - 0.06), (x, -0.025, z0 - 0.1), (x, -0.025, 0.0)], 0.03), 0.0075, seg=8)
    m.cur = P.BRASS
    m.lathe([(0.0, z0 - 0.2), (0.014, z0 - 0.2), (0.014, z0 - 0.16), (0.0, z0 - 0.16)], seg=10, centre=(0.03, -0.025, 0))
    return m, [P.GLOSSW, P.CHROMEC, P.SCREEN, COPPER, P.BRASS]


# ------------------------------------------------------------------ laundry

def twin_tub():
    """A 1970s twin-tub washing machine, 0.76 x 0.46 x 0.86 m: a white enamelled cabinet on castors, wash tub (left)
    and spin drier (right) under blue-grey hinged lids, the control strip along the back with three knobs, the drain
    hose hooked over the side. Back on y = 0."""
    m = G.Mesh()
    W, D, H = 0.76, 0.46, 0.86
    m.cur = P.GLOSSW
    fs = P.cushion(m, W, D, H - 0.06, 0.04, 0.02)
    m.move(fs, None, (0, -D / 2, 0.04 + (H - 0.06) / 2))
    m.cur = P.CHROMEC
    m.box((-W / 2 + 0.02, -D - 0.002, 0.7), (W / 2 - 0.02, -D + 0.01, 0.712))          # trim band
    m.box((-0.08, -D - 0.003, 0.62), (0.08, -D + 0.01, 0.645), bevel=0.003)             # badge (no maker's name)
    m.cur = P.RUBBER
    for x in (-W / 2 + 0.06, W / 2 - 0.06):
        for y in (-D + 0.06, -0.06):
            m.lathe([(0.0, 0.0), (0.02, 0.0), (0.025, 0.02), (0.02, 0.04), (0.0, 0.04)], seg=10, centre=(x, y, 0))
    # lids
    m.cur = TEAL
    for x0, x1 in ((-W / 2 + 0.02, 0.07), (0.09, W / 2 - 0.02)):
        m.box((x0, -D + 0.02, H - 0.02), (x1, -0.12, H + 0.008), bevel=0.01, segments=2)
        m.cur = P.CHROMEC
        m.box(((x0 + x1) / 2 - 0.05, -D + 0.005, H - 0.012), ((x0 + x1) / 2 + 0.05, -D + 0.025, H + 0.004), bevel=0.003)
        m.cur = TEAL
    # control strip
    m.box((-W / 2 + 0.01, -0.12, H - 0.02), (W / 2 - 0.01, -0.005, H + 0.08), bevel=0.012, segments=2)
    m.cur = P.BAKELITE
    for x in (-0.22, 0.0, 0.22):
        fs = m.lathe([(0.0, 0.0), (0.02, 0.0), (0.021, 0.006), (0.017, 0.02), (0.0, 0.022)], seg=12)
        m.move(fs, Matrix.Rotation(math.radians(70), 3, "X"), (x, -0.118, H + 0.035))
    # the drain hose, out of the back corner and hooked over the left side
    m.cur = RUBBERG
    m.tube(elbow_path([(-W / 2 + 0.05, -0.02, 0.15), (-W / 2 - 0.03, -0.02, 0.15), (-W / 2 - 0.03, -0.2, 0.4),
                       (-W / 2 - 0.03, -0.25, H + 0.02), (-W / 2 + 0.02, -0.27, H + 0.03), (-W / 2 + 0.02, -0.28, H - 0.1)], 0.06), 0.014, seg=8)
    return m, [P.GLOSSW, P.CHROMEC, P.RUBBER, TEAL, P.BAKELITE, RUBBERG]


def mangle():
    """A cast-iron mangle (wringer) of the 1930s, still in use in a council laundry: two A-frame sides on castors joined
    by stretchers, a pair of sycamore rollers, the pressure screw and its wheel on top, the big hand wheel and crank,
    a slatted board under the rollers. 1.0 x 0.5 x 1.45 m. Back on y = 0 (it stands against the wall)."""
    m = G.Mesh()
    yc = -0.25
    m.cur = IRON
    for sx in (-1, 1):
        x = sx * 0.4
        for sy in (-1, 1):
            # the legs: tapered, splayed
            m.tube([(x, yc + sy * 0.2, 0.06), (x, yc + sy * 0.06, 0.95)], 0.022, seg=8)
        m.tube([(x, yc - 0.17, 0.3), (x, yc + 0.17, 0.3)], 0.016, seg=8)
        rbox(m, (x - 0.025, yc - 0.08, 0.92), (x + 0.025, yc + 0.08, 1.32), 0.01)        # the roller housing
        rbox(m, (x - 0.02, yc - 0.05, 1.32), (x + 0.02, yc + 0.05, 1.38), 0.008)
        m.cur = P.RUBBER
        for sy in (-1, 1):
            m.lathe([(0.0, 0.0), (0.03, 0.0), (0.035, 0.03), (0.03, 0.06), (0.0, 0.06)], seg=10, centre=(x, yc + sy * 0.2, 0))
        m.cur = IRON
    for z in (0.3, 0.92):
        m.tube([(-0.4, yc, z), (0.4, yc, z)], 0.016, seg=8)
    m.box((-0.42, yc - 0.03, 1.38), (0.42, yc + 0.03, 1.41), bevel=0.008)                      # top bar
    # rollers
    m.cur = ROLLER
    for z in (1.0, 1.13):
        m.tube([(-0.37, yc, z), (0.37, yc, z)], 0.06, seg=16)
    m.cur = IRON
    m.tube([(0.0, yc, 1.41), (0.0, yc, 1.5)], 0.012, seg=8)                                      # pressure screw
    m.tube([(-0.09, yc, 1.5), (0.09, yc, 1.5)], 0.008, seg=6)
    m.tube([(0.0, yc - 0.09, 1.5), (0.0, yc + 0.09, 1.5)], 0.008, seg=6)
    # hand wheel with spokes and a crank, on the +X side
    xw = 0.47
    pts = [(xw, yc + 0.24 * math.cos(2 * math.pi * k / 24), 1.06 + 0.24 * math.sin(2 * math.pi * k / 24)) for k in range(25)]
    m.tube(pts, 0.014, seg=6)
    for k in range(6):
        a = 2 * math.pi * k / 6
        m.tube([(xw, yc, 1.06), (xw, yc + 0.24 * math.cos(a), 1.06 + 0.24 * math.sin(a))], 0.009, seg=6, cap0=False)
    m.tube([(0.42, yc, 1.06), (0.5, yc, 1.06)], 0.02, seg=10)
    a = math.radians(40)
    m.tube([(xw + 0.01, yc + 0.22 * math.cos(a), 1.06 + 0.22 * math.sin(a)), (xw + 0.09, yc + 0.22 * math.cos(a), 1.06 + 0.22 * math.sin(a))], 0.012, seg=8)
    # the board under the rollers
    m.cur = ROLLER
    m.box((-0.36, yc - 0.3, 0.92), (0.36, yc - 0.06, 0.94), bevel=0.004)
    return m, [IRON, P.RUBBER, ROLLER]


def belfast_sink():
    """A Belfast sink (610 x 455 x 255 mm white fireclay) on two brick piers with a deal draining board on the right,
    two brass bib taps on copper pipes out of the wall above it. 1.2 x 0.6 m, rim at 0.86 m. Back on y = 0."""
    m = G.Mesh()
    W, D, Ht, Hd = 0.61, 0.455, 0.86, 0.255
    xc = -0.29
    m.cur = BRICKP
    for x in (xc - 0.24, xc + 0.24):
        m.box((x - 0.06, -0.44, 0.0), (x + 0.06, -0.01, Ht - Hd), bevel=0.004)
    m.cur = PORCELAIN
    outer = [ring_at(W / 2, D / 2, 0.02, Ht - Hd, xc, -D / 2 - 0.005), ring_at(W / 2, D / 2, 0.02, Ht, xc, -D / 2 - 0.005),
             ring_at(W / 2 - 0.004, D / 2 - 0.004, 0.02, Ht + 0.004, xc, -D / 2 - 0.005),
             ring_at(W / 2 - 0.04, D / 2 - 0.04, 0.03, Ht + 0.002, xc, -D / 2 - 0.005),
             ring_at(W / 2 - 0.045, D / 2 - 0.045, 0.03, Ht - 0.02, xc, -D / 2 - 0.005),
             ring_at(W / 2 - 0.05, D / 2 - 0.05, 0.04, Ht - Hd + 0.04, xc, -D / 2 - 0.005)]
    m.quad_strip(outer, closed=True)
    m.face(outer[-1], normal=(0, 0, 1))
    m.face(list(reversed(outer[0])), normal=(0, 0, -1))
    m.cur = P.CHROME
    m.lathe([(0.0, Ht - Hd + 0.041), (0.03, Ht - Hd + 0.041), (0.03, Ht - Hd + 0.043), (0.0, Ht - Hd + 0.044)], seg=14, centre=(xc, -0.23, 0))
    # the draining board: ribbed deal on a bracket, sloping to the sink
    m.cur = TIMBER
    n0 = C.mark(m)
    m.box((0.0, -0.44, -0.015), (0.56, -0.01, 0.015), bevel=0.004)
    for k in range(9):
        m.box((0.04 + k * 0.055, -0.42, 0.015), (0.06 + k * 0.055, -0.03, 0.022))
    m.move(C.since(m, n0), Matrix.Rotation(math.radians(-2.5), 3, "Y"), (0.02, 0, Ht + 0.012))
    m.cur = IRON
    m.box((0.48, -0.4, 0.55), (0.5, -0.01, 0.58))
    m.tube([(0.49, -0.38, 0.58), (0.49, -0.38, Ht - 0.005), ], 0.01, seg=6)
    m.tube([(0.49, -0.02, 0.4), (0.49, -0.38, 0.58)], 0.01, seg=6)
    # bib taps on copper risers
    for x, hot in ((xc - 0.12, True), (xc + 0.12, False)):
        m.cur = COPPER
        m.tube([(x, -0.03, Ht + 0.0), (x, -0.03, Ht + 0.3)], 0.0075, seg=8)
        m.tube([(x, -0.03, Ht + 0.3), (x, -0.06, Ht + 0.3)], 0.0075, seg=8)
        m.cur = P.BRASS
        m.tube([(x, -0.055, Ht + 0.3), (x, -0.1, Ht + 0.3), (x, -0.12, Ht + 0.27), (x, -0.12, Ht + 0.24)], 0.011, seg=10)
        m.lathe([(0.0, Ht + 0.3), (0.012, Ht + 0.3), (0.012, Ht + 0.36), (0.0, Ht + 0.36)], seg=10, centre=(x, -0.09, 0))
        m.cur = P.RED if hot else P.BOOKB
        m.tube([(x - 0.035, -0.09, Ht + 0.365), (x + 0.035, -0.09, Ht + 0.365)], 0.007, seg=8)
    return m, [BRICKP, PORCELAIN, P.CHROME, TIMBER, IRON, COPPER, P.BRASS, P.RED, P.BOOKB]


def clothes_line():
    """A line of washing across the laundry: two ceiling drop rods (0.75 m) with eye bolts, a 3 m line at 2.0 m, a
    sheet folded over it, a work shirt, two tea towels and a pair of socks, wooden pegs. Origin at the lowest hem (the
    rods' tops are at 2.75 m above the floor: place it so)."""
    m = G.Mesh()
    zl = 2.0
    L = 1.5
    m.cur = GALV
    for x in (-L, L):
        m.tube([(x, 0.0, 2.75), (x, 0.0, zl + 0.03)], 0.008, seg=8)
        m.lathe([(0.0, 2.745), (0.05, 2.745), (0.05, 2.75), (0.0, 2.751)], seg=12, centre=(x, 0, 0))
        pts = [(x + 0.025 * math.cos(2 * math.pi * k / 10), 0.0, zl + 0.005 + 0.025 * math.sin(2 * math.pi * k / 10)) for k in range(11)]
        m.tube(pts, 0.004, seg=5)
    m.cur = SHEETW
    sag = lambda t: -0.06 * math.sin(math.pi * t)                                          # noqa: E731
    m.tube([(x, 0.0, zl + sag((x + L) / (2 * L))) for x in [(-L + 0.02) + k * (2 * L - 0.04) / 20 for k in range(21)]], 0.003, seg=5)

    def hang(zone, x0, x1, drop, back, t=0.004, wave=0.01):
        m.cur = zone
        mid = ((x0 + x1) / 2 + L) / (2 * L)
        z = zl + sag(mid) - 0.002
        cloth(m, over_bar(0.0, z, 0.003, drop, back, t), x0, x1, nx=max(4, int((x1 - x0) / 0.06)), wave=wave,
              sag=lambda tt: sag((x0 + (x1 - x0) * tt + L) / (2 * L)) - sag(mid))
        m.cur = TIMBER
        for x in (x0 + 0.04, x1 - 0.04):
            mm = (x + L) / (2 * L)
            m.box((x - 0.006, -0.009, zl + sag(mm) - 0.07), (x + 0.006, 0.009, zl + sag(mm) + 0.025), bevel=0.003)
    hang(SHEETW, -1.35, -0.25, 0.95, 0.9, 0.004, 0.02)
    hang(SHIRT, -0.1, 0.42, 0.62, 0.1, 0.005, 0.012)
    # the shirt's sleeves: two strips hanging down beside the body
    m.cur = SHIRT
    for x in (-0.13, 0.45):
        cloth(m, [(-0.012, zl - 0.06), (0.012, zl - 0.06), (0.012, zl - 0.6), (-0.012, zl - 0.6)], x - 0.05, x + 0.05, nx=3, wave=0.004)
    hang(TEATOWEL, 0.6, 0.98, 0.42, 0.2, 0.003)
    hang(TEATOWEL, 1.04, 1.36, 0.36, 0.22, 0.003)
    hang(P.BLANKET, 0.5, 0.56, 0.24, 0.05, 0.004)
    import bmesh
    zmin = min(v.co.z for v in m.bm.verts)
    bmesh.ops.translate(m.bm, verts=list(m.bm.verts), vec=(0, 0, -zmin))
    return m, [GALV, SHEETW, SHIRT, TEATOWEL, TIMBER, P.BLANKET]


def _pint(m, x, y, z, milk_top=0.212, full=True, seg=14):
    """A 1970s pint milk bottle: 0.225 m, 80 mm wide, a waisted neck, a foil cap. Milk up to milk_top; above it, glass
    (slot 1, the shared HarrowGlass)."""
    prof = ([(0.0, 0.0), (0.036, 0.0), (0.04, 0.008), (0.04, 0.11), (0.037, 0.14), (0.026, 0.17), (0.021, 0.19),
             (0.022, 0.212), (0.024, 0.218), (0.022, 0.222)] if seg > 10 else
            [(0.0, 0.0), (0.038, 0.0), (0.04, 0.11), (0.03, 0.16), (0.021, 0.19), (0.022, 0.212)])
    below = [(r, h) for (r, h) in prof if h <= milk_top]
    above = [(r, h) for (r, h) in prof if h >= milk_top]

    def r_at(h):
        for (r0, h0), (r1, h1) in zip(prof, prof[1:]):
            if h0 <= h <= h1 and h1 > h0:
                return r0 + (r1 - r0) * (h - h0) / (h1 - h0)
        return prof[-1][0]
    cut = (r_at(milk_top), milk_top)
    m.cur = MILK
    m.lathe([(r, z + h) for (r, h) in below + [cut]] + [(0.0, z + milk_top)], seg=seg, centre=(x, y, 0))
    if not full:
        m.slot, m.cur = 1, P.GLASS
        m.lathe([(r, z + h) for (r, h) in [cut] + above if h <= 0.218], seg=seg, centre=(x, y, 0))
        m.slot = 0
    m.cur = FOIL
    m.lathe([(0.0225, z + 0.212), (0.0245, z + 0.218), (0.022, z + 0.224), (0.0, z + 0.225)][0 if seg > 10 else 1:], seg=seg, centre=(x, y, 0))


def milk_crate():
    """A galvanised wire milk crate of twenty full pints (4 x 5), the dairy's delivery from the float (the case's milk
    is swapped in this laundry). 0.39 x 0.48 x 0.24 m. Centred on the origin."""
    m = G.Mesh()
    nx, ny, p = 4, 5, 0.092
    X, Y = nx * p / 2 + 0.01, ny * p / 2 + 0.01
    m.cur = GALV
    for z in (0.012, 0.09, 0.17):
        pts = [(-X, -Y, z), (X, -Y, z), (X, Y, z), (-X, Y, z), (-X, -Y, z)]
        m.tube(pts, 0.004, seg=5)
    for i in range(nx + 1):                                                  # the cell grid at mid height and the base
        x = -X + 0.01 + i * p
        for z in (0.012, 0.09):
            m.tube([(x, -Y, z), (x, Y, z)], 0.0028, seg=4)
    for j in range(ny + 1):
        y = -Y + 0.01 + j * p
        for z in (0.012, 0.09):
            m.tube([(-X, y, z), (X, y, z)], 0.0028, seg=4)
    for sx in (-1, 1):
        for sy in (-1, 1):
            m.tube([(sx * X, sy * Y, 0.0), (sx * X, sy * Y, 0.18)], 0.005, seg=5)
    for sy in (-1, 1):                                                       # carrying handles at the ends
        m.tube([(-0.08, sy * Y, 0.17), (-0.06, sy * (Y + 0.02), 0.2), (0.06, sy * (Y + 0.02), 0.2), (0.08, sy * Y, 0.17)], 0.005, seg=5)
    for i in range(nx):
        for j in range(ny):
            _pint(m, -X + 0.01 + (i + 0.5) * p, -Y + 0.01 + (j + 0.5) * p, 0.012, seg=9)
    return m, [GALV, MILK, FOIL]


def milk_bottle():
    """One pint, opened and half drunk (the case's clue on 2B's table): milk to 0.11 m, glass above, the foil cap pushed
    back on. Centred on the origin."""
    m = G.Mesh()
    _pint(m, 0, 0, 0, milk_top=0.105, full=False)
    return m, [MILK, FOIL]
