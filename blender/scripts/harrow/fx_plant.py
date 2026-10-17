"""Harrow Court round 3: the basement plant and the core's steelwork (owner audit 2026-10-17: "black empty basement").
The coke-fired sectional boiler with its flue, gauges and lagged headers; the expansion tank on its stand; the coke
bunker; a circulating pump set; a tenant's storage cage (timber and welded mesh); the caged bulkhead light (lit / off);
the lift's sliding landing doors, their surround with the floor dial, the OUT OF ORDER card; a 1960s concrete street
lamp. Kit axes as props.py: +Z up, origin on the floor, back on y = 0, front toward -Y.
"""
from __future__ import annotations

import math

from mathutils import Matrix

import props as P
import fx_common as C
from fx_common import (CAGEPAINT, COKE, CONCRETE, COPPER, GALV, IRON, LIFTPAINT, PLANTPAINT, PUMPPAINT, RUST, SODIUM,
                       TIMBER, elbow_path, flange, gauge, rbox)
import fx_glyphs as T
import gold as G


def valve_wheel(m, centre, axis, r=0.07):
    """A gate valve's handwheel: rim, four spokes, boss; axis 'x' / 'y' / 'z' is the spindle."""
    cx, cy, cz = centre
    pts, spokes = [], []
    for k in range(17):
        a = 2 * math.pi * k / 16
        c, s = math.cos(a) * r, math.sin(a) * r
        pts.append({"z": (cx + c, cy + s, cz), "y": (cx + c, cy, cz + s), "x": (cx, cy + c, cz + s)}[axis])
    m.cur = P.RED
    m.tube(pts, 0.008, seg=6)
    for k in range(4):
        a = 2 * math.pi * k / 4 + 0.4
        c, s = math.cos(a) * r, math.sin(a) * r
        m.tube([centre, {"z": (cx + c, cy + s, cz), "y": (cx + c, cy, cz + s), "x": (cx, cy + c, cz + s)}[axis]], 0.006, seg=5, cap0=False)


def gate_valve(m, at, axis_pipe, r_pipe, spindle):
    """A cast gate valve body on a pipe (two flanges, a bonnet) with its wheel on the spindle side ('+y', '-y', '+x'...)."""
    x, y, z = at
    m.cur = IRON
    flange(m, (x, y, z - 0.06) if axis_pipe == "z" else (x - 0.06, y, z), axis_pipe, r_pipe + 0.035)
    flange(m, (x, y, z + 0.06) if axis_pipe == "z" else (x + 0.06, y, z), axis_pipe, r_pipe + 0.035)
    rbox(m, (x - r_pipe - 0.02, y - r_pipe - 0.02, z - r_pipe - 0.02), (x + r_pipe + 0.02, y + r_pipe + 0.02, z + r_pipe + 0.02), 0.01)
    sgn = -1 if spindle[0] == "-" else 1
    ax = spindle[1]
    tip = {"x": (x + sgn * 0.17, y, z), "y": (x, y + sgn * 0.17, z), "z": (x, y, z + sgn * 0.17)}[ax]
    m.tube([at, tip], 0.012, seg=6)
    valve_wheel(m, tip, ax)


def lagged(m, pts, r=0.03):
    """A pipe in canvas lagging (fatter, pale), with painted bands."""
    m.cur = P.LINEN
    m.tube(pts, r + 0.025, seg=10)


# ------------------------------------------------------------------ boiler room

def boiler():
    """A coke-fired cast-iron sectional boiler (the block's heating, about 1964): a green-grey steel jacket 1.4 x 0.85 x
    1.43 m on a concrete plinth, the cast front with its fire door, ash-pit door and draught slides, thermometer and
    altitude gauges, a safety valve, lagged flow and return headers rising to the ceiling at both sides, the flue up and
    back into the chimney breast. 2.2 x 1.3 x 2.75 m. Back on y = 0."""
    m = G.Mesh()
    m.cur = CONCRETE
    rbox(m, (-0.85, -1.22, 0.0), (0.85, -0.12, 0.12), 0.01)
    m.cur = PLANTPAINT
    rbox(m, (-0.7, -1.08, 0.12), (0.7, -0.25, 1.55), 0.02, 2)
    for z in (0.5, 0.9, 1.3):                                                   # jacket panel seams
        m.box((-0.705, -1.082, z - 0.005), (0.705, -0.245, z + 0.005))
    m.cur = IRON
    rbox(m, (-0.62, -1.13, 0.16), (0.62, -1.08, 1.48), 0.012, 2)                 # the cast front section
    rbox(m, (-0.27, -1.19, 0.74), (0.27, -1.13, 1.16), 0.012, 2)                 # fire door
    rbox(m, (-0.31, -1.17, 0.22), (0.31, -1.13, 0.52), 0.01, 2)                  # ash-pit door
    for z0 in (0.95, 0.3):                                                       # draught slides
        rbox(m, (-0.09, -1.205 if z0 > 0.5 else -1.185, z0), (0.09, -1.19 if z0 > 0.5 else -1.17, z0 + 0.08), 0.004)
    for sx in (-1, 1):                                                           # hinge knuckles
        for z in (0.8, 1.1):
            m.tube([(sx * 0.29, -1.16, z - 0.03), (sx * 0.29, -1.16, z + 0.03)], 0.018, seg=8)
    m.cur = P.CHROME
    m.tube([(0.2, -1.19, 1.0), (0.2, -1.25, 1.0), (0.12, -1.26, 1.0)], 0.01, seg=6)                # door handle
    m.tube([(0.24, -1.17, 0.4), (0.24, -1.22, 0.4)], 0.009, seg=6)
    gauge(m, -0.4, -1.13, 1.33, 0.055)
    gauge(m, 0.4, -1.13, 1.33, 0.055)
    # safety valve and its weighted lever on the top
    m.cur = IRON
    m.lathe([(0.0, 1.55), (0.06, 1.55), (0.05, 1.68), (0.035, 1.72), (0.0, 1.73)], seg=12, centre=(0.45, -0.8, 0))
    m.tube([(0.45, -0.8, 1.7), (0.15, -0.8, 1.74)], 0.01, seg=6)
    m.lathe([(0.0, 1.69), (0.04, 1.69), (0.04, 1.77), (0.0, 1.77)], seg=10, centre=(0.17, -0.8, 0))
    # flow (top, +X) and return (bottom, -X) headers: lagged, up to the ceiling, the return down to the floor
    lagged(m, elbow_path([(0.0, -0.55, 1.55), (0.0, -0.55, 1.75), (0.95, -0.55, 1.75), (0.95, -0.55, 2.75)], 0.12))
    lagged(m, elbow_path([(-0.7, -0.55, 0.35), (-0.95, -0.55, 0.35), (-0.95, -0.55, 2.75)], 0.12))
    m.cur = PLANTPAINT
    for x, z in ((0.95, 2.1), (-0.95, 1.2), (0.95, 2.5), (-0.95, 2.4)):         # painted bands on the lagging
        m.tube([(x, -0.55, z - 0.02), (x, -0.55, z + 0.02)], 0.058, seg=10)
    gate_valve(m, (0.95, -0.55, 1.45 + 0.6), "z", 0.035, "-y")
    gate_valve(m, (-0.95, -0.55, 0.9), "z", 0.035, "-y")
    # the flue: up from the back, a soot door, bent back into the chimney
    m.cur = RUST
    m.tube(elbow_path([(0.0, -0.4, 1.55), (0.0, -0.4, 2.15), (0.0, -0.05, 2.45), (0.0, 0.02, 2.45)], 0.15), 0.15, seg=16)
    m.cur = IRON
    flange(m, (0.0, -0.4, 1.9), "z", 0.175, 0.02)
    rbox(m, (-0.07, -0.565, 1.7), (0.07, -0.53, 1.82), 0.006)
    return m, [CONCRETE, PLANTPAINT, IRON, P.CHROME, P.BRASS, P.DIAL, P.HANDS, P.LINEN, P.RED, RUST]


def expansion_tank():
    """The heating's open expansion (feed) tank: a galvanised cylinder 0.65 m across on an angle-iron stand, its ball
    valve hatch, the cold feed and vent pipes and an overflow out through the wall. 1.0 x 1.0 x 1.8 m. Back on y = 0."""
    m = G.Mesh()
    yc = -0.5
    m.cur = PLANTPAINT
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * 0.3, yc + sy * 0.3
            m.box((x - 0.025, y - 0.025, 0.0), (x + 0.025, y + 0.025, 1.02), skip=())
            m.box((x - 0.045, y - 0.045, 0.0), (x + 0.045, y + 0.045, 0.006))
    for z in (0.35, 1.0):
        for a, b in (((-0.3, yc - 0.3), (0.3, yc - 0.3)), ((-0.3, yc + 0.3), (0.3, yc + 0.3))):
            m.box((a[0], a[1] - 0.02, z - 0.02), (b[0], b[1] + 0.02, z + 0.02))
        for x in (-0.3, 0.3):
            m.box((x - 0.02, yc - 0.3, z - 0.02), (x + 0.02, yc + 0.3, z + 0.02))
    m.cur = GALV
    m.lathe([(0.0, 1.02), (0.325, 1.02), (0.33, 1.04), (0.33, 1.72), (0.335, 1.74), (0.325, 1.75), (0.0, 1.75)], seg=28, centre=(0, yc, 0))
    for z in (1.25, 1.5):
        m.lathe([(0.333, z - 0.008), (0.338, z), (0.333, z + 0.008)], seg=28, centre=(0, yc, 0))
    m.lathe([(0.0, 1.75), (0.16, 1.75), (0.165, 1.77), (0.0, 1.78)], seg=16, centre=(0.08, yc - 0.05, 0))    # hatch
    m.cur = P.BRASS
    m.lathe([(0.0, 1.78), (0.015, 1.78), (0.015, 1.8), (0.0, 1.8)], seg=8, centre=(0.08, yc - 0.05, 0))
    m.cur = COPPER
    m.tube(elbow_path([(-0.2, yc, 1.02), (-0.2, yc, 0.6), (-0.2, -0.03, 0.6), (-0.2, -0.03, 0.0)], 0.05), 0.014, seg=8)     # cold feed
    m.tube(elbow_path([(0.15, yc + 0.2, 1.6), (0.15, -0.03, 1.6), (0.15, -0.03, 2.75)], 0.05), 0.012, seg=8)                # supply in
    m.tube(elbow_path([(0.3, yc + 0.15, 1.55), (0.42, yc + 0.15, 1.55), (0.42, 0.02, 1.55)], 0.05), 0.016, seg=8)          # overflow
    m.tube(elbow_path([(-0.12, yc + 0.18, 1.75), (-0.12, yc + 0.18, 2.4), (-0.12, -0.03, 2.4), (-0.12, -0.03, 2.75)], 0.05), 0.012, seg=8)  # vent
    return m, [PLANTPAINT, GALV, P.BRASS, COPPER]


def _heap(m, x0, x1, y0, y1, h_back, h_front, nx=14, ny=10, seed=3.0):
    """A heap of coke: a lumpy surface, high at the back (y1), low at the front."""
    rows = []
    for j in range(ny + 1):
        t = j / ny
        y = y0 + (y1 - y0) * t
        row = []
        for i in range(nx + 1):
            s = i / nx
            x = x0 + (x1 - x0) * s
            edge = min(1.0, s * 6, (1 - s) * 6)
            h = (h_front + (h_back - h_front) * t ** 0.8) * (0.55 + 0.45 * edge)
            h += 0.035 * math.sin(x * 23 + seed) * math.sin(y * 31 + seed * 2) + 0.02 * math.sin(x * 57 + y * 41)
            row.append((x, y, max(0.01, h)))
        rows.append(row)
    return m.quad_strip(list(reversed(rows)))


def coke_bin():
    """The coke bunker beside the boiler: three walls of sawn boards between timber posts, two loose boards across the
    front, a heap of coke, a shovel standing in it. 1.5 x 1.0 x 0.95 m. Back on y = 0."""
    m = G.Mesh()
    W, D, H = 1.5, 1.0, 0.95
    m.cur = TIMBER
    for x in (-W / 2, W / 2):
        for y in (-D, -0.04):
            m.box((x - 0.04 if x > 0 else x, y, 0.0), (x if x > 0 else x + 0.04, y + 0.04, H + 0.05), bevel=0.004)
    bh = 0.145
    for k in range(6):
        z0 = 0.02 + k * (bh + 0.008)
        m.box((-W / 2 + 0.04, -0.04, z0), (W / 2 - 0.04, -0.015, z0 + bh), bevel=0.003)          # back
        for x in (-W / 2, W / 2 - 0.025):
            m.box((x, -D + 0.04, z0), (x + 0.025, -0.04, z0 + bh), bevel=0.003)                  # ends
    for k in range(2):
        z0 = 0.02 + k * (bh + 0.008)
        m.box((-W / 2 + 0.04, -D, z0), (W / 2 - 0.04, -D + 0.025, z0 + bh), bevel=0.003)       # front boards
    m.cur = COKE
    _heap(m, -W / 2 + 0.03, W / 2 - 0.03, -D + 0.03, -0.045, 0.85, 0.32)
    # the shovel, stuck in the heap and leaning on the front board
    n0 = C.mark(m)
    m.cur = IRON
    m.box((-0.13, -0.008, 0.0), (0.13, 0.008, 0.3), bevel=0.004)
    m.cur = TIMBER
    m.tube([(0.0, 0.0, 0.3), (0.0, 0.0, 1.0)], 0.017, seg=8)
    m.tube([(-0.07, 0.0, 1.0), (0.07, 0.0, 1.0)], 0.014, seg=6)
    m.move(C.since(m, n0), Matrix.Rotation(math.radians(-28), 3, "X") @ Matrix.Rotation(math.radians(12), 3, "Z"), (0.35, -0.45, 0.3))
    return m, [TIMBER, COKE, IRON]


def pump():
    """A heating circulator pump set on a concrete plinth: a blue-grey electric motor with cooling fins and its terminal
    box, the coupling guard, the cast volute, flanged suction and discharge pipes rising to the ceiling with gate valves
    and a gauge. 1.2 x 0.8 x 2.75 m. Back on y = 0."""
    m = G.Mesh()
    yc = -0.45
    m.cur = CONCRETE
    rbox(m, (-0.55, yc - 0.28, 0.0), (0.45, yc + 0.28, 0.15), 0.01)
    m.cur = PUMPPAINT
    # the motor along X, on feet
    fs = m.lathe([(0.0, -0.46), (0.13, -0.46), (0.135, -0.44), (0.135, -0.04), (0.12, -0.02), (0.0, -0.02)], seg=20)
    m.move(fs, Matrix.Rotation(math.radians(90), 3, "Y"), (0.0, yc, 0.33))
    for k in range(7):
        fs = m.lathe([(0.135, -0.4 + k * 0.05), (0.148, -0.395 + k * 0.05), (0.148, -0.385 + k * 0.05), (0.135, -0.38 + k * 0.05)], seg=20)
        m.move(fs, Matrix.Rotation(math.radians(90), 3, "Y"), (0.0, yc, 0.33))
    m.box((-0.42, yc - 0.12, 0.15), (-0.08, yc + 0.12, 0.2))
    rbox(m, (-0.3, yc - 0.06, 0.46), (-0.18, yc + 0.06, 0.53), 0.006)                       # terminal box
    m.cur = P.ENAMEL
    m.box((-0.02, yc - 0.08, 0.25), (0.12, yc + 0.08, 0.41), bevel=0.01)                     # coupling guard
    m.cur = IRON
    fs = m.lathe([(0.0, -0.06), (0.16, -0.06), (0.17, -0.03), (0.17, 0.03), (0.16, 0.06), (0.0, 0.06)], seg=20)
    m.move(fs, Matrix.Rotation(math.radians(90), 3, "Y"), (0.2, yc, 0.33))
    m.box((0.12, yc - 0.12, 0.15), (0.28, yc + 0.12, 0.2))
    # suction in along the axis, then up; discharge from the top, up; both to the ceiling and into the wall
    r = 0.045
    m.cur = PLANTPAINT
    m.tube(elbow_path([(0.26, yc, 0.33), (0.4, yc, 0.33), (0.4, yc, 2.45), (0.4, -0.03, 2.6)], 0.12), r, seg=12)
    m.tube(elbow_path([(0.2, yc - 0.1, 0.45), (0.2, yc - 0.1, 2.3), (0.2, -0.03, 2.45)], 0.12), r, seg=12)
    m.cur = IRON
    flange(m, (0.33, yc, 0.33), "x", r + 0.04)
    flange(m, (0.2, yc - 0.1, 0.52), "z", r + 0.04)
    gate_valve(m, (0.4, yc, 1.05), "z", r, "-y")
    gate_valve(m, (0.2, yc - 0.1, 1.35), "z", r, "-y")
    m.cur = IRON
    m.tube([(0.2, yc - 0.1 - r, 0.8), (0.2, yc - 0.2, 0.8)], 0.008, seg=6)
    gauge(m, 0.2, yc - 0.2, 0.8 + 0.06, 0.045)
    return m, [CONCRETE, PUMPPAINT, P.ENAMEL, IRON, PLANTPAINT, P.RED, P.BRASS, P.DIAL, P.HANDS]


# ------------------------------------------------------------------ storage cages

def _mesh_panel(m, x0, x1, z0, z1, y, pitch=0.075, w=0.0016, along="x"):
    """Welded square mesh in a plane: y = const (along x) or x = const (along y)."""
    m.cur = GALV
    n_u = max(1, int(round((x1 - x0) / pitch)))
    n_v = max(1, int(round((z1 - z0) / pitch)))
    for i in range(n_u + 1):
        u = x0 + (x1 - x0) * i / n_u
        if along == "x":
            m.box((u - w, y - w, z0), (u + w, y + w, z1), skip=("-z", "+z"))
        else:
            m.box((y - w, u - w, z0), (y + w, u + w, z1), skip=("-z", "+z"))
    for j in range(n_v + 1):
        v = z0 + (z1 - z0) * j / n_v
        if along == "x":
            m.box((x0, y + w, v - w), (x1, y + 3 * w, v + w), skip=("-x", "+x"))
        else:
            m.box((y + w, x0, v - w), (y + 3 * w, x1, v + w), skip=("-y", "+y"))


def cage_bay():
    """One tenant's storage cage (2.0 x 1.4 x 2.2 m): sawn timber posts and rails, galvanised welded mesh on the front
    and both sides (the back is the basement wall), a mesh door with a hasp and a brass padlock, a painted flat number
    plate. Back on y = 0."""
    m = G.Mesh()
    W, D, H = 2.0, 1.4, 2.2
    p = 0.06
    m.cur = TIMBER
    for x in (-W / 2, W / 2 - p, 0.05, 0.95 - p):
        for y in (-D, -p):
            if y == -p and -W / 2 < x < W / 2 - p:
                continue
            m.box((x, y, 0.0), (x + p, y + p, H), bevel=0.004)
    for z in (0.0, H - 0.08):
        m.box((-W / 2, -D, z), (W / 2, -D + 0.05, z + 0.08), bevel=0.004)                   # front rails
        for x in (-W / 2, W / 2 - 0.05):
            m.box((x, -D, z), (x + 0.05, 0.0, z + 0.08), bevel=0.004)                        # side rails
    _mesh_panel(m, -W / 2 + p, 0.05, 0.08, H - 0.08, -D + 0.03)
    _mesh_panel(m, 0.95, W / 2 - p, 0.08, H - 0.08, -D + 0.03)
    _mesh_panel(m, -D + p, -p, 0.08, H - 0.08, -W / 2 + 0.03, along="y")
    _mesh_panel(m, -D + p, -p, 0.08, H - 0.08, W / 2 - 0.03, along="y")
    # the door: a timber frame with a diagonal brace, mesh, hinged on its right post
    dx0, dx1, dz0, dz1 = 0.12, 0.88, 0.1, 2.0
    m.cur = TIMBER
    for lo, hi in (((dx0, -D - 0.045, dz0), (dx1, -D - 0.005, dz0 + 0.07)), ((dx0, -D - 0.045, dz1 - 0.07), (dx1, -D - 0.005, dz1)),
                   ((dx0, -D - 0.045, dz0), (dx0 + 0.07, -D - 0.005, dz1)), ((dx1 - 0.07, -D - 0.045, dz0), (dx1, -D - 0.005, dz1)),
                   ((dx0, -D - 0.045, 1.02), (dx1, -D - 0.005, 1.09))):
        m.box(lo, hi, bevel=0.003)
    _mesh_panel(m, dx0 + 0.07, dx1 - 0.07, dz0 + 0.07, dz1 - 0.07, -D - 0.03)
    m.cur = IRON
    for z in (0.35, 1.75):
        m.box((dx1 - 0.3, -D - 0.052, z - 0.02), (dx1 + 0.05, -D - 0.045, z + 0.02))            # strap hinges
    m.box((dx0 - 0.07, -D - 0.052, 1.0), (dx0 + 0.12, -D - 0.045, 1.04))                      # hasp
    m.cur = P.BRASS
    rbox(m, (dx0 - 0.045, -D - 0.075, 0.9), (dx0 + 0.005, -D - 0.06, 0.96), 0.006)             # padlock
    m.cur = GALV
    m.tube([(dx0 - 0.04, -D - 0.067, 0.96), (dx0 - 0.04, -D - 0.067, 0.99), (dx0 - 0.02, -D - 0.06, 1.01), (dx0, -D - 0.067, 0.99), (dx0, -D - 0.067, 0.96)], 0.0035, seg=5)
    m.cur = P.DIAL
    rbox(m, (dx0 + 0.25, -D - 0.052, 1.6), (dx0 + 0.45, -D - 0.045, 1.7), 0.003)
    return m, [TIMBER, GALV, IRON, P.BRASS, P.DIAL]


# ------------------------------------------------------------------ light

def bulkhead():
    """A caged bulkhead light (oval, cast alloy painted, opal glass, three cage bars): the basement and stair fitting,
    lit or off (M_HwBulkhead / _Off). Hangs from its back (y = 0), origin at its bottom."""
    m = G.Mesh()
    zc = 0.09
    import fx_wet as W
    m.cur = CAGEPAINT
    rings = [W.ell(0.13, 0.085, 0.0), W.ell(0.135, 0.09, 0.012), W.ell(0.128, 0.083, 0.03), W.ell(0.11, 0.068, 0.034)]
    fs = m.quad_strip(rings, closed=True)
    m.cur = P.OPAL
    dome = [W.ell(0.11, 0.068, 0.034)] + [W.ell(0.11 * math.cos(a), 0.068 * math.cos(a), 0.034 + 0.07 * math.sin(a))
                                           for a in (math.radians(d) for d in (25, 50, 70, 85))]
    fs += m.quad_strip(dome, closed=True, cap1=True)
    m.cur = CAGEPAINT
    for x in (-0.06, 0.0, 0.06):
        f = math.sqrt(max(0.0, 1 - (x / 0.115) ** 2))
        pts = [(x, 0.068 * f * 1.12 * math.cos(math.radians(a)), 0.036 + (0.07 * f + 0.009) * math.sin(math.radians(a)))
               for a in range(0, 181, 20)]
        fs += m.tube(pts, 0.005, seg=5)
    fs += m.tube([(0.115 * 1.04 * math.cos(2 * math.pi * k / 24), 0.072 * 1.04 * math.sin(2 * math.pi * k / 24), 0.036) for k in range(25)], 0.005, seg=5)
    # built facing +Z: turn it to face -Y and hang it from the wall
    m.move(list({f for f in m.bm.faces}), Matrix.Rotation(math.radians(90), 3, "X"), (0, 0, zc))
    import bmesh
    zmin = min(v.co.z for v in m.bm.verts)
    bmesh.ops.translate(m.bm, verts=list(m.bm.verts), vec=(0, 0, -zmin))
    return m, [CAGEPAINT, P.OPAL]


def street_lamp():
    """A 1960s concrete street-lighting column (6 m, tapered, a door at the base), a swan-neck bracket and a low-pressure
    sodium lantern (lit: the orange glow of the street at night). Centred on the origin, the arm toward -Y."""
    m = G.Mesh()
    m.cur = CONCRETE
    m.lathe([(0.0, 0.0), (0.13, 0.0), (0.13, 0.04), (0.115, 0.06), (0.1, 1.2), (0.07, 5.9), (0.0, 5.92)], seg=10)
    rbox(m, (-0.05, -0.105, 0.5), (0.05, -0.09, 0.95), 0.004)
    m.cur = P.ALU
    m.tube(elbow_path([(0.0, 0.0, 5.8), (0.0, 0.0, 6.05), (0.0, -0.3, 6.35), (0.0, -1.0, 6.4), (0.0, -1.15, 6.35)], 0.25, 4), 0.035, seg=8)
    # the lantern: a canopy, the bowl
    m.cur = P.GLOSSW
    fs = m.lathe([(0.0, 0.1), (0.1, 0.09), (0.2, 0.04), (0.22, 0.0), (0.2, -0.01)], seg=16)
    m.move(fs, None, (0.0, -1.35, 6.3))
    m.cur = SODIUM
    import fx_wet as W
    rings = [W.ell(0.2, 0.32, 0.0, 0, -1.35), W.ell(0.17, 0.28, -0.06, 0, -1.35), W.ell(0.1, 0.18, -0.1, 0, -1.35)]
    fs = m.quad_strip([[(x, y, z + 6.29) for (x, y, z) in r] for r in rings], closed=True, cap1=True)
    return m, [CONCRETE, P.ALU, P.GLOSSW, SODIUM]


# ------------------------------------------------------------------ the lift's landing doors

def lift_door_leaf():
    """One leaf of the 1960s two-leaf sliding landing door (the pair closes the 1.1 m gate opening): pressed steel,
    0.565 x 2.2 m x 30 mm, painted green-grey, a raised border, a narrow vision panel of wired glass at eye height, an
    aluminium kick plate. The same leaf both sides. Centred: origin at its bottom middle, faces at y = +/-0.015."""
    m = G.Mesh()
    W, H, T = 0.565, 2.2, 0.015
    wx0, wx1, wz0, wz1 = -0.055, 0.055, 1.32, 1.86
    m.cur = LIFTPAINT
    for lo, hi in (((-W / 2, -T, 0.0), (wx0, T, H)), ((wx1, -T, 0.0), (W / 2, T, H)),
                   ((wx0, -T, 0.0), (wx1, T, wz0)), ((wx0, -T, wz1), (wx1, T, H))):
        m.box(lo, hi, bevel=0.002)
    for s in (-1, 1):
        y0, y1 = (T, T + 0.003) if s > 0 else (-T - 0.003, -T)
        for lo, hi in (((-W / 2 + 0.03, y0, 0.25), (-W / 2 + 0.06, y1, H - 0.03)), ((W / 2 - 0.06, y0, 0.25), (W / 2 - 0.03, y1, H - 0.03)),
                       ((-W / 2 + 0.03, y0, H - 0.06), (W / 2 - 0.03, y1, H - 0.03)), ((-W / 2 + 0.03, y0, 0.22), (W / 2 - 0.03, y1, 0.25)),
                       ((wx0 - 0.02, y0, wz0 - 0.02), (wx1 + 0.02, y1, wz0)), ((wx0 - 0.02, y0, wz1), (wx1 + 0.02, y1, wz1 + 0.02)),
                       ((wx0 - 0.02, y0, wz0), (wx0, y1, wz1)), ((wx1, y0, wz0), (wx1 + 0.02, y1, wz1))):
            m.box(lo, hi, bevel=0.001)
        m.cur = P.ALU
        m.box((-W / 2 + 0.005, y0 - (0 if s > 0 else 0.0005), 0.01), (W / 2 - 0.005, y1 + 0.0005, 0.2), bevel=0.001)
        m.cur = LIFTPAINT
    m.cur = P.RUBBER
    for x in (-W / 2, W / 2 - 0.006):
        m.box((x, -T - 0.002, 0.0), (x + 0.006, T + 0.002, H))
    m.cur = IRON
    for i in range(5):                                           # the wire in the glass
        x = wx0 + (wx1 - wx0) * i / 4
        m.box((x - 0.0008, -0.0012, wz0), (x + 0.0008, 0.0012, wz1), skip=("-z", "+z"))
    for j in range(22):
        z = wz0 + (wz1 - wz0) * j / 21
        m.box((wx0, -0.0012, z - 0.0008), (wx1, 0.0012, z + 0.0008), skip=("-x", "+x"))
    m.slot, m.cur = 1, P.GLASS
    for y, nrm in ((-0.004, -1), (0.004, 1)):
        m.face([(wx0, y, wz0), (wx1, y, wz0), (wx1, y, wz1), (wx0, y, wz1)], normal=(0, nrm, 0))
    m.slot = 0
    return m, [LIFTPAINT, P.ALU, P.RUBBER, IRON]


def lift_surround():
    """The lift's landing surround (the gate opening 1.1 x 2.2 m): a pressed-steel architrave, an aluminium sill with
    the door track, and above it the 1960s floor indicator: a brass-bezelled half dial, B G 1 2 3 round it, its needle
    stopped at 2. Back on the corridor wall (y = 0), origin at the opening's bottom middle."""
    m = G.Mesh()
    O, Hd, A, Dp = 0.55, 2.2, 0.09, 0.03
    m.cur = LIFTPAINT
    m.box((-O - A, -Dp, 0.0), (-O, 0.0, Hd + A), bevel=0.004, segments=2)
    m.box((O, -Dp, 0.0), (O + A, 0.0, Hd + A), bevel=0.004, segments=2)
    m.box((-O, -Dp, Hd), (O, 0.0, Hd + A), bevel=0.004, segments=2)
    m.cur = P.ALU
    m.box((-O - 0.05, -0.1, -0.004), (O + 0.05, 0.02, 0.006), bevel=0.002)
    m.cur = P.BLACK
    m.box((-O, -0.045, 0.0055), (O, -0.035, 0.0065))
    # the indicator: a half dial over the opening
    zc, R = Hd + A + 0.06, 0.17
    m.cur = P.BRASS
    rim = [(0.0, 0.0)] + [(R * math.cos(math.radians(a)), R * math.sin(math.radians(a))) for a in range(0, 181, 10)]
    m.extrude([(u, v) for (u, v) in rim], (0, 0, zc), (1, 0, 0), (0, 0, 1), 0.0, 0.035)
    m.cur = P.DIAL
    face = [(0.0, 0.012)] + [((R - 0.018) * math.cos(math.radians(a)), 0.012 + (R - 0.03) * math.sin(math.radians(a))) for a in range(0, 181, 10)]
    m.face([(u, -0.036, zc + v) for (u, v) in face], normal=(0, -1, 0))
    m.cur = P.HANDS
    for k, ch in enumerate("BG123"):
        a = math.radians(160 - k * 35)
        rr = R - 0.055
        T.text(m, ch, (rr * math.cos(a), -0.0362, zc + 0.012 + rr * math.sin(a) - 0.016), (1, 0, 0), (0, 0, 1), (0, -1, 0), 0.032, stroke=0.0045)
        m.box((math.cos(a) * (R - 0.03) - 0.002, -0.0365, zc + 0.012 + math.sin(a) * (R - 0.03) - 0.002),
              (math.cos(a) * (R - 0.03) + 0.002, -0.0362, zc + 0.012 + math.sin(a) * (R - 0.03) + 0.002))
    a = math.radians(160 - 3 * 35)
    m.tube([(0.0, -0.039, zc + 0.012), ((R - 0.04) * math.cos(a), -0.039, zc + 0.012 + (R - 0.04) * math.sin(a))], 0.0025, seg=4)
    m.cur = P.BRASS
    fs = m.lathe([(0.0, 0.0), (0.012, 0.0), (0.012, 0.006), (0.0, 0.008)], seg=10)
    m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (0.0, -0.036, zc + 0.012))
    return m, [LIFTPAINT, P.ALU, P.BLACK, P.BRASS, P.DIAL, P.HANDS]


def out_of_order():
    """A hand-lettered card, OUT OF ORDER, hung on a string over the lift doors' meeting edge, a strip of tape. Back on
    y = 0, origin at its bottom."""
    m = G.Mesh()
    m.cur = P.DIAL
    m.box((-0.16, -0.003, 0.0), (0.16, 0.0, 0.2), bevel=0.0008)
    m.cur = P.HANDS
    T.text(m, "OUT OF", (0.0, -0.0032, 0.115), (1, 0, 0), (0, 0, 1), (0, -1, 0), 0.05, stroke=0.0065, spacing=0.3)
    T.text(m, "ORDER", (0.0, -0.0032, 0.035), (1, 0, 0), (0, 0, 1), (0, -1, 0), 0.055, stroke=0.0075, spacing=0.3)
    m.cur = P.RED
    m.box((-0.14, -0.0034, 0.022), (0.14, -0.0032, 0.027))
    m.cur = P.LINEN
    m.tube([(-0.12, -0.002, 0.19), (0.0, -0.002, 0.32), (0.12, -0.002, 0.19)], 0.0012, seg=4)
    m.cur = C.TAG                                                    # the strip of tape (paper-coloured, matt)
    m.box((-0.025, -0.0038, 0.29), (0.025, -0.003, 0.35))
    return m, [P.DIAL, P.HANDS, P.RED, P.LINEN, C.TAG]


FIXTURES = {
    "SM_HwBoiler": boiler, "SM_HwExpansionTank": expansion_tank, "SM_HwCokeBin": coke_bin, "SM_HwPump": pump,
    "SM_HwCageBay": cage_bay, "SM_HwBulkhead": bulkhead, "SM_HwStreetLamp": street_lamp,
    "SM_HwLiftDoorLeaf": lift_door_leaf, "SM_HwLiftSurround": lift_surround, "SM_HwOutOfOrder": out_of_order,
}
SIZES = {"SM_HwBulkhead": 512, "SM_HwOutOfOrder": 512, "SM_HwLiftDoorLeaf": 512, "SM_HwExpansionTank": 1024, "SM_HwBoiler": 2048,
         "SM_HwCageBay": 2048}
