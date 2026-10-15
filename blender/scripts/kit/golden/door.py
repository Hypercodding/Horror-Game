"""Golden asset: the ward door (SM_DoorLeaf) and its frame (SM_DoorFrame), research/27 Day 44.

A 1950s-60s sanatorium ward door: a heavy painted timber leaf, stiles and rails with a raised-and-fielded lower panel and
a wired-glass vision panel in the upper one, held by beads; an aluminium kick plate on both faces, a push plate, a
chromed lever on a backplate worn through to the brass, three painted-over butt hinges. The frame: a timber lining with a
planted stop, moulded architraves mitred at the head on both faces of the wall, plinth blocks the skirting butts into, a
brass strike plate. Paint in three layers (tired hospital green over an older cream over bare pine), chipped where
hands, feet and trolleys hit, grime at hand height and along the bottom, dents and scratches.

Dimensions keep what SaltmarshBuilder expects (kit axes: wall along X, faces +/-Y, origin at the floor, centred):
  frame: opening 1.0 x 2.2 m in a 0.2 m wall, lining faces at x = +/-0.494 and z = 2.194, architraves to x = +/-0.6
  leaf: hinge axis at the leaf origin (x = 0, y = 0), 0.98 x 2.18 m swept toward +x (the builder puts the hinge at
  frame x = -0.49 Blender, +0.49 in Unity), 48 mm thick.
One atlas for both (T_WardDoor_*, 2048) plus the glass (T_WardDoorGlass_*, 1024, transparent).

    blender -b --factory-startup -P blender/scripts/kit/golden/door.py -- --out blender/kit [--bake] [--size 2048]
"""
from __future__ import annotations

import argparse
import json
import math
import sys
from pathlib import Path

import bpy
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
import gold as G  # noqa: E402

# zones
PAINT_LEAF, PAINT_FRAME, ALU, LEVER, HINGE, STRIKE, GLASS, BRASS, SCREW, LINING = range(10)

T = 0.024                      # half the leaf thickness
X0, X1, Z0, Z1 = 0.003, 0.977, 0.006, 2.176
PL = (0.115, 0.236, 0.865, 0.92)      # lower panel (x0, z0, x1, z1)
PU = (0.115, 1.12, 0.865, 2.061)      # upper panel
GL = (0.24, 1.34, 0.74, 1.94)         # wired glass
LX = 0.921                            # lever / push plate centre line (60 mm backset)


def inset(r, d):
    return (r[0] + d, r[1] + d, r[2] - d, r[3] - d)


def ring(m, r_out, r_in, y_out, y_in, s, inward=False):
    """Four quads between two concentric rects (x, z) at two depths on face side s (facing s*Y, or into the hole)."""
    a = [(r_out[0], s * y_out, r_out[1]), (r_out[2], s * y_out, r_out[1]), (r_out[2], s * y_out, r_out[3]), (r_out[0], s * y_out, r_out[3])]
    b = [(r_in[0], s * y_in, r_in[1]), (r_in[2], s * y_in, r_in[1]), (r_in[2], s * y_in, r_in[3]), (r_in[0], s * y_in, r_in[3])]
    cx, cz = (r_in[0] + r_in[2]) / 2, (r_in[1] + r_in[3]) / 2
    for i in range(4):
        j = (i + 1) % 4
        q = [a[i], a[j], b[j], b[i]]
        if inward:
            mx, mz = sum(p[0] for p in q) / 4, sum(p[2] for p in q) / 4
            m.face(q, normal=(cx - mx, 0, cz - mz))
        else:
            m.face(q, normal=(0, s, 0))


def plate(m, r, y, s):
    m.face([(r[0], s * y, r[1]), (r[2], s * y, r[1]), (r[2], s * y, r[3]), (r[0], s * y, r[3])], normal=(0, s, 0))


def holed(m, outer, holes, y, s):
    """A flat face at depth y on side s: the outer rect minus rect holes (grid cells)."""
    xs = sorted({outer[0], outer[2], *[h[0] for h in holes], *[h[2] for h in holes]})
    zs = sorted({outer[1], outer[3], *[h[1] for h in holes], *[h[3] for h in holes]})
    for i in range(len(xs) - 1):
        for k in range(len(zs) - 1):
            cx, cz = (xs[i] + xs[i + 1]) / 2, (zs[k] + zs[k + 1]) / 2
            if any(h[0] < cx < h[2] and h[1] < cz < h[3] for h in holes):
                continue
            plate(m, (xs[i], zs[k], xs[i + 1], zs[k + 1]), y, s)


def leaf():
    m = G.Mesh()
    m.cur = PAINT_LEAF
    c0 = 0.004                                   # the arris on the leaf's edges
    for s in (-1, 1):
        ring(m, (X0, Z0, X1, Z1), inset((X0, Z0, X1, Z1), c0), T - c0, T, s)
        holed(m, inset((X0, Z0, X1, Z1), c0), [PL, PU], T, s)
        # sticking moulding: an ovolo stepping down 10 mm into each panel
        for P in (PL, PU):
            ring(m, P, inset(P, 0.004), T, T - 0.002, s)
            ring(m, inset(P, 0.004), inset(P, 0.008), T - 0.002, T - 0.006, s)
            ring(m, inset(P, 0.008), inset(P, 0.011), T - 0.006, T - 0.011, s)
        # lower panel: raised and fielded
        ring(m, inset(PL, 0.011), inset(PL, 0.045), T - 0.011, T - 0.011, s)
        ring(m, inset(PL, 0.045), inset(PL, 0.085), T - 0.011, T - 0.004, s)
        plate(m, inset(PL, 0.085), T - 0.004, s)
        # upper panel: flat floor round the glazing, beads holding the glass
        gb = (GL[0] - 0.02, GL[1] - 0.02, GL[2] + 0.02, GL[3] + 0.02)
        holed(m, inset(PU, 0.011), [gb], T - 0.011, s)
        ring(m, gb, inset(gb, 0.005), T - 0.011, T - 0.003, s)
        ring(m, inset(gb, 0.005), inset(gb, 0.012), T - 0.003, T - 0.002, s)
        ring(m, inset(gb, 0.012), GL, T - 0.002, T - 0.009, s)
        ring(m, GL, GL, T - 0.009, 0.003, s, inward=True)
        m.slot, m.cur = 1, GLASS
        plate(m, GL, 0.003, s)
        m.slot, m.cur = 0, PAINT_LEAF
    # the leaf's four edges
    e = T - c0
    for (a, b), nrm in zip((((X0, Z0), (X1, Z0)), ((X1, Z0), (X1, Z1)), ((X1, Z1), (X0, Z1)), ((X0, Z1), (X0, Z0))),
                           ((0, 0, -1), (1, 0, 0), (0, 0, 1), (-1, 0, 0))):
        m.face([(a[0], -e, a[1]), (b[0], -e, b[1]), (b[0], e, b[1]), (a[0], e, a[1])], normal=nrm)
    # kick plates (both faces), push plate (the -y face), screws
    m.cur = ALU
    for s in (-1, 1):
        r = (0.02, Z0 + 0.012, 0.955, 0.226)
        m.box((r[0], s * T if s > 0 else -T - 0.0016, r[1]), (r[2], T + 0.0016 if s > 0 else -T, r[3]), bevel=0.0007, skip=("-y" if s > 0 else "+y",))
        screws = [(r[0] + 0.02, r[1] + 0.02), (r[2] - 0.02, r[1] + 0.02), (r[0] + 0.02, r[3] - 0.02), (r[2] - 0.02, r[3] - 0.02),
                  ((r[0] + r[2]) / 2, r[1] + 0.02), ((r[0] + r[2]) / 2, r[3] - 0.02)]
        if s < 0:
            pr = (LX - 0.0375, 1.2, LX + 0.0375, 1.5)
            m.box((pr[0], -T - 0.0016, pr[1]), (pr[2], -T, pr[3]), bevel=0.0007, skip=("+y",))
            screws += [(LX, pr[1] + 0.015), (LX, pr[3] - 0.015)]
        m.cur = SCREW
        for (sx, sz) in screws:
            y0 = s * (T + 0.0016)
            fs = m.lathe([(0.0042, 0.0), (0.0038, 0.0009), (0.002, 0.0014), (0.0, 0.0015)], seg=8, centre=(0, 0, 0))
            _place(m, fs, (sx, y0, sz), s)
        m.cur = ALU
    # lever furniture (both faces): backplate, boss, lever with a rounded end; the keyhole is in the texture
    m.cur = LEVER
    for s in (-1, 1):
        y = T
        m.box((LX - 0.0225, s * y if s > 0 else -y - 0.004, 0.925), (LX + 0.0225, y + 0.004 if s > 0 else -y, 1.115), bevel=0.0018, segments=2,
              skip=("-y" if s > 0 else "+y",))
        y1 = y + 0.004
        m.tube([(LX, s * y1, 1.05), (LX, s * (y1 + 0.014), 1.05)], 0.0125, seg=14, cap0=False, cap1=True)
        path = [(LX, s * (y1 + 0.012), 1.05)] + [(LX - 0.012 + 0.012 * math.cos(math.radians(a)), s * (y1 + 0.012 + 0.012 * math.sin(math.radians(a))), 1.05)
                                                 for a in (30, 60, 90)]
        path += [(LX - 0.04, s * (y1 + 0.026), 1.049), (LX - 0.09, s * (y1 + 0.027), 1.046), (LX - 0.118, s * (y1 + 0.025), 1.044)]
        m.tube(path, 0.0075, seg=12, cap0=True, cap1=True)
    # latch faceplate on the lock edge
    m.cur = BRASS
    m.box((X1, -0.011, 0.95), (X1 + 0.0018, 0.011, 1.15), bevel=0.0005)
    # three butt hinges' knuckles on the hinge edge, painted over
    m.cur = HINGE
    for zc in (0.25, 1.1, 1.93):
        m.lathe([(0.0, -0.052), (0.004, -0.051), (0.0066, -0.047), (0.0066, 0.047), (0.004, 0.051), (0.0, 0.052)], seg=12,
                centre=(0.0, 0.018, zc))
    return m.to_object("SM_DoorLeaf_LOD0", smooth_angle=32.0)


def _place(m, faces, at, s):
    """Turns a part built about +Z at the origin to face side s (+Z -> s*Y) and moves it to `at`."""
    import bmesh
    from mathutils import Matrix, Vector
    verts = list({v for f in faces for v in f.verts})
    bmesh.ops.rotate(m.bm, verts=verts, cent=(0, 0, 0), matrix=Matrix.Rotation(math.radians(-90 * s), 3, "X"))
    bmesh.ops.translate(m.bm, verts=verts, vec=Vector(at))


ARCH = [(0.0, 0.0), (0.0, 0.013), (0.0015, 0.0175), (0.005, 0.0205), (0.010, 0.022), (0.03, 0.0218), (0.055, 0.0205),
        (0.075, 0.0185), (0.088, 0.0165), (0.096, 0.0135), (0.101, 0.0095), (0.104, 0.005), (0.106, 0.0)]


def frame():
    m = G.Mesh()
    m.cur = LINING
    hy = 0.1
    # lining faces (the reveal is covered 6 mm proud: never coplanar with the wall's plaster)
    m.face([(-0.494, -hy, 0.0), (-0.494, hy, 0.0), (-0.494, hy, 2.194), (-0.494, -hy, 2.194)], normal=(1, 0, 0))
    m.face([(0.494, hy, 0.0), (0.494, -hy, 0.0), (0.494, -hy, 2.194), (0.494, hy, 2.194)], normal=(-1, 0, 0))
    m.face([(-0.494, -hy, 2.194), (-0.494, hy, 2.194), (0.494, hy, 2.194), (0.494, -hy, 2.194)], normal=(0, 0, -1))
    # planted stop on the latch jamb and the head
    m.cur = PAINT_FRAME
    m.box((0.481, 0.026, 0.0), (0.4945, 0.07, 2.181), bevel=0.0025, segments=2)
    m.box((-0.4945, 0.026, 2.181), (0.4945, 0.07, 2.1945), bevel=0.0025, segments=2)
    # architraves, both faces, mitred at the head; legs stand on the plinth blocks
    W = ARCH[-1][0]
    for s in (-1, 1):
        for side in (-1, 1):
            for (w0, t0), (w1, t1) in zip(ARCH, ARCH[1:]):
                x0, x1 = side * (0.494 + w0), side * (0.494 + w1)
                y0, y1 = s * (hy + t0), s * (hy + t1)
                nw, nt = -(t1 - t0), (w1 - w0)              # outward in the profile plane (left of travel)
                m.face([(x0, y0, 0.17), (x1, y1, 0.17), (x1, y1, 2.194 + w1), (x0, y0, 2.194 + w0)], normal=(side * nw, s * nt, 0))
        for (w0, t0), (w1, t1) in zip(ARCH, ARCH[1:]):
            y0, y1 = s * (hy + t0), s * (hy + t1)
            nw, nt = -(t1 - t0), (w1 - w0)
            m.face([(-(0.494 + w0), y0, 2.194 + w0), (0.494 + w0, y0, 2.194 + w0), (0.494 + w1, y1, 2.194 + w1), (-(0.494 + w1), y1, 2.194 + w1)],
                   normal=(0, s * nt, nw))
        # plinth blocks: thicker than the architrave and the skirting, chamfered on top
        for side in (-1, 1):
            xa, xb = sorted((side * 0.489, side * (0.494 + W + 0.006)))
            ya, yb = sorted((s * hy, s * (hy + 0.038)))
            m.box((xa, ya, 0.0), (xb, yb, 0.19), bevel=0.004, segments=2, skip=("-z",))
    # strike plate on the latch-side lining
    m.cur = STRIKE
    m.box((0.4925, -0.016, 0.97), (0.4942, 0.016, 1.09), bevel=0.0004)
    return m.to_object("SM_DoorFrame_LOD0", smooth_angle=30.0)


# ------------------------------------------------------------------ shading

def shader(s):
    S = s
    srgb = G.srgb
    z = S.z
    leafp, framep, alu, lever, hinge, strike, brass, screw, lining = (S.zm(k) for k in (PAINT_LEAF, PAINT_FRAME, ALU, LEVER, HINGE, STRIKE, BRASS, SCREW, LINING))
    painted = S.add(leafp, framep, hinge, lining)
    edge = S.edge(0.007)
    cav = S.cavity(0.035)
    # ---- wear drivers
    bottom = S.ss(0.38, 0.0, z)                                              # feet, mops and trolleys
    hand = S.mul(S.ss(0.2, 0.03, S.m("ABSOLUTE", S.m("SUBTRACT", S.x, 0.9))), S.ss(0.55, 0.05, S.m("ABSOLUTE", S.m("SUBTRACT", z, 1.15))))
    trolley = S.mul(S.ss(0.55, 0.62, z), S.ss(0.95, 0.88, z))                 # a band where beds and trolleys scrape
    n1 = S.noise(14.0, None, 8.0, 0.68, 0.3)
    n2 = S.noise(31.0, None, 6.0, 0.6)
    n3 = S.noise(70.0, None, 4.0, 0.5)
    nf = S.noise(4.5, None, 7.0, 0.66, 0.5)                                  # big flakes where the top coat let go
    wear = S.add(S.mul(edge, 0.8), S.mul(bottom, 0.4), S.mul(hand, 0.3), S.mul(trolley, edge, 0.3), S.mul(hinge, 0.2))
    flake = S.ss(0.645, 0.665, S.add(S.mul(nf, 0.85), S.mul(n2, 0.15), S.mul(bottom, 0.18), S.mul(hand, 0.1)))
    chip1 = S.clamp(S.add(flake, S.ss(0.6, 0.625, S.add(S.mul(n1, 0.85), S.mul(n3, 0.15), S.mul(wear, 0.5)))))   # top coat gone: the cream shows
    chip2 = S.mul(chip1, S.ss(0.6, 0.63, S.add(S.mul(n2, 0.75), S.mul(wear, 0.45), S.mul(n1, 0.1))))           # cream gone too: bare pine
    lift = S.mul(S.ss(0.62, 0.645, S.add(S.mul(nf, 0.85), S.mul(n2, 0.15), S.mul(bottom, 0.18))), S.inv(flake))   # curled rim round a flake
    # ---- paint layers
    grain = S.noise(3.0, S.scale3(60.0, 60.0, 1.5), 6.0, 0.7, 2.0)
    wood = S.mix(srgb("#6A5741"), srgb("#86705A"), grain)
    wood = S.mix(wood, srgb("#463A2E"), S.mul(S.ss(0.55, 0.75, S.noise(9.0, S.scale3(80.0, 80.0, 2.0), 4.0)), 0.6))
    cream = S.mix(srgb("#A39A80"), srgb("#B4AA8E"), S.noise(25.0))
    top = S.mix(srgb("#535C55"), srgb("#5F675F"), S.noise(6.0, None, 3.0))              # a tired grey hospital green
    top = S.mix(top, srgb("#4F5047"), S.mul(S.ss(0.35, 0.75, S.noise(1.6, None, 4.0)), 0.5))   # yellowed, dirt-filmed patches
    strokes = S.noise(4.0, S.scale3(90.0, 90.0, 3.0), 3.0, 0.5)                          # brush marks along the grain
    top = S.mix(top, srgb("#484F49"), S.mul(S.ss(0.45, 0.7, strokes), 0.35))
    col = S.mix(S.mix(top, cream, chip1), wood, chip2)
    col = S.mix(col, srgb("#7E7867"), S.mul(lift, 0.5))
    # hinges: painted over, chips show rusty steel
    col = S.mix(col, S.mix(srgb("#4A3A2E"), srgb("#6C4A33"), n3), S.mul(hinge, chip1))
    # ---- grime
    dirt = S.mix(srgb("#2E2A23"), srgb("#3B352B"), n2)
    rise = S.mul(S.ss(0.6, 0.0, S.add(z, S.mul(n1, 0.2))), painted)
    col = S.mix(col, dirt, S.mul(rise, 0.85))
    col = S.mix(col, srgb("#26221C"), S.mul(hand, S.ss(0.3, 0.6, n2), 0.7, painted))     # hand grease round the lever
    col = S.mix(col, srgb("#1E1B16"), S.mul(cav, 0.7))
    streak = S.ss(0.62, 0.8, S.noise(3.0, S.scale3(40.0, 40.0, 0.6), 4.0, 0.6))         # old drips down from the head
    col = S.mix(col, srgb("#3A352C"), S.mul(streak, 0.25, painted))
    # ---- metals
    brushed = S.noise(2.0, S.scale3(4.0, 4.0, 600.0), 2.0, 0.4)
    alu_c = S.mix(srgb("#6E6C66"), srgb("#85827B"), brushed)
    scratch = S.ss(0.74, 0.8, S.noise(6.0, S.scale3(3.0, 3.0, 90.0), 3.0, 0.5))
    alu_c = S.mix(alu_c, srgb("#C4C1B8"), S.mul(scratch, 0.6))
    alu_c = S.mix(alu_c, srgb("#4B4A44"), S.mul(S.ss(0.45, 0.75, n2), 0.6))              # dull oxide blooms
    alu_c = S.mix(alu_c, srgb("#2E2A23"), S.mul(S.ss(0.2, 0.02, z), S.ss(0.3, 0.6, n1), 0.8))   # mop water and floor dirt
    alu_c = S.mix(alu_c, srgb("#24221D"), S.mul(S.add(cav, S.mul(edge, 0.4)), 0.7))
    worn = S.ss(0.55, 0.75, S.add(S.mul(n3, 0.6), S.mul(edge, 0.6)))                   # chrome worn through to brass
    lev_c = S.mix(srgb("#B9B7B0"), srgb("#8E7140"), worn)
    lev_c = S.mix(lev_c, srgb("#2B261E"), S.mul(cav, 0.8))
    kx, kz = S.m("SUBTRACT", S.x, LX), S.m("SUBTRACT", z, 0.985)
    key = S.m("MAXIMUM", S.ss(0.0062, 0.0052, S.m("SQRT", S.add(S.mul(kx, kx), S.mul(kz, kz)))),
              S.mul(S.ss(0.0032, 0.0024, S.m("ABSOLUTE", kx)), S.ss(0.0, -0.002, kz), S.ss(-0.02, -0.018, kz)))
    lev_c = S.mix(lev_c, srgb("#0C0B0A"), S.mul(key, lever))
    brass_c = S.mix(srgb("#6E5A33"), srgb("#9C8048"), S.add(S.mul(n3, 0.5), S.mul(edge, 0.5)))
    brass_c = S.mix(brass_c, srgb("#2A2419"), S.mul(cav, 0.7))
    screw_c = S.mix(srgb("#6D6A62"), srgb("#3C3229"), n3)
    col = S.mix(col, alu_c, alu)
    col = S.mix(col, lev_c, lever)
    col = S.mix(col, brass_c, S.add(brass, strike))
    col = S.mix(col, screw_c, screw)
    # ---- roughness / metal
    r_paint = S.add(0.46, S.mul(n3, 0.12), S.mul(chip1, 0.16), S.mul(chip2, 0.12), S.mul(rise, 0.18))
    r_paint = S.m("SUBTRACT", r_paint, S.mul(hand, 0.12))
    r_metal = S.add(0.38, S.mul(brushed, 0.1), S.mul(S.ss(0.5, 0.8, n2), 0.2), S.mul(cav, 0.2))
    r_lever = S.add(0.24, S.mul(worn, 0.14), S.mul(cav, 0.3))
    rough = S.add(S.mul(painted, r_paint), S.mul(alu, r_metal), S.mul(lever, r_lever), S.mul(S.add(brass, strike), 0.45), S.mul(screw, 0.5))
    metal = S.add(alu, S.mul(lever, S.inv(key)), brass, strike, screw, S.mul(hinge, chip1, 0.6))
    metal = S.m("SUBTRACT", metal, S.mul(S.add(alu, lever), S.ss(0.6, 0.9, n2), 0.3))
    # ---- height: chips step down through the layers, brush marks, grain under the paint, dents, scratches
    dents = S.mul(S.ss(0.03, 0.0, S.voronoi(45.0)), S.add(0.2, S.mul(bottom, 1.5), S.mul(trolley, 0.8)))
    h = S.add(S.mul(chip1, -0.5), S.mul(chip2, -0.5), S.mul(lift, 0.35), S.mul(strokes, 0.12), S.mul(grain, 0.1, S.inv(chip1)), S.mul(grain, 0.5, chip2))
    h = S.add(h, S.mul(dents, -0.8, painted), S.mul(scratch, -0.25, S.add(alu, S.mul(trolley, painted))))
    h = S.add(h, S.mul(key, -1.0, lever), S.mul(brushed, 0.04, alu))
    return S.finish(col, rough, metal, h, 0.0006)


def glass_textures(tex_dir, size=1024):
    """Georgian wired glass, 0.5 x 0.6 m: a 12.5 mm square wire mesh in pale green-grey glass, grime at the beads and in
    old hand smears, one crack across a corner (wired glass cracks and stays). Numpy, own work."""
    rng = np.random.default_rng(1953)
    h, w = size, size
    v, u = np.mgrid[0:h, 0:w].astype(np.float32)
    xm, zm = u / w * 0.5, v / h * 0.6
    pitch = 0.0125
    du = np.abs(((xm / pitch) % 1.0) - 0.5) * pitch
    dv = np.abs(((zm / pitch) % 1.0) - 0.5) * pitch
    wire = np.clip(1.0 - (np.minimum(np.abs(pitch / 2 - du), np.abs(pitch / 2 - dv)) - 0.00035) / 0.00045, 0, 1)

    def blur_noise(scale, octaves=4):
        acc = np.zeros((h, w), np.float32)
        amp = 1.0
        for o in range(octaves):
            gh, gw = max(2, int(h / scale * 2 ** o)), max(2, int(w / scale * 2 ** o))
            g = rng.random((gh + 1, gw + 1)).astype(np.float32)
            yi = np.linspace(0, gh, h)
            xi = np.linspace(0, gw, w)
            y0, x0 = np.floor(yi).astype(int).clip(0, gh - 1), np.floor(xi).astype(int).clip(0, gw - 1)
            fy, fx = (yi - y0)[:, None], (xi - x0)[None, :]
            fy, fx = fy * fy * (3 - 2 * fy), fx * fx * (3 - 2 * fx)
            a = g[y0][:, x0] * (1 - fx) + g[y0][:, x0 + 1] * fx
            b = g[y0 + 1][:, x0] * (1 - fx) + g[y0 + 1][:, x0 + 1] * fx
            acc += (a * (1 - fy) + b * fy) * amp
            amp *= 0.5
        return acc / acc.max()

    n = blur_noise(160)
    edge = np.minimum(np.minimum(xm, 0.5 - xm), np.minimum(zm, 0.6 - zm))
    grime = np.clip((0.05 - edge) / 0.05, 0, 1) ** 1.5 * 0.6 + np.clip((n - 0.55) * 2.0, 0, 1) * 0.35
    smear = np.clip((blur_noise(60, 3) - 0.62) * 3.0, 0, 1) * np.exp(-((zm - 0.15) / 0.18) ** 2) * 0.45
    grime = np.clip(grime + smear, 0, 1)
    # one crack from the lower right corner
    crack = np.zeros((h, w), np.float32)
    px, pz = 0.47, 0.06
    for _ in range(26):
        nx, nz = px - 0.012 + rng.normal(0, 0.006), pz + 0.009 + rng.normal(0, 0.006)
        for t in np.linspace(0, 1, 40):
            cx, cz = px + (nx - px) * t, pz + (nz - pz) * t
            iu, iv = int(cx / 0.5 * w), int(cz / 0.6 * h)
            crack[iv:iv + 2, iu:iu + 2] = 1.0
        px, pz = nx, nz
    col = np.zeros((h, w, 4), np.float32)
    glass = np.array(G.srgb("#9FAEA6"))
    dirt = np.array(G.srgb("#3D3A31"))
    wire_c = np.array(G.srgb("#2F2F2B"))
    rgb = glass[None, None, :] * (1 - grime[..., None]) + dirt[None, None, :] * grime[..., None]
    rgb = rgb * (1 - wire[..., None]) + wire_c[None, None, :] * wire[..., None]
    rgb = rgb * (1 - crack[..., None] * 0.35) + crack[..., None] * 0.35 * np.array([0.32, 0.34, 0.32])
    alpha = np.clip(0.16 + grime * 0.55 + wire * 0.85 + crack * 0.25, 0, 1)

    def to_srgb(x):
        x = np.clip(x, 0, 1)
        return np.where(x <= 0.0031308, x * 12.92, 1.055 * np.power(x, 1 / 2.4) - 0.055)

    col[..., :3] = to_srgb(rgb)
    col[..., 3] = alpha
    G.save_png(Path(tex_dir) / "T_WardDoorGlass_A.png", col[::-1], True)
    ms = np.zeros((h, w, 4), np.float32)
    ms[..., 0] = wire * 0.8
    ms[..., 1] = ms[..., 0]
    ms[..., 2] = ms[..., 0]
    ms[..., 3] = np.clip(0.9 - grime * 0.45 - wire * 0.4, 0, 1)
    G.save_png(Path(tex_dir) / "T_WardDoorGlass_MS.png", ms[::-1], False)


# ------------------------------------------------------------------ build

PROVENANCE = {"tool": "Blender 4.2 LTS (procedural, scripted by Claude: blender/scripts/kit/golden/door.py)", "plan": "n/a",
              "licence": "own work", "prompt": "none (no AI generation)",
              "human_edits": "golden asset (Day 44): modelled to real 1950s ward-door dimensions; textures baked from procedural shading"}


def build_pair(size, bake):
    G.reset()
    fr = frame()
    lf = leaf()
    fr.data.materials.append(G.material("WardDoor"))
    lf.data.materials.append(G.material("WardDoor"))
    lf.data.materials.append(G.material("WardDoorGlass"))
    G.unwrap([fr, lf], margin=0.003, angle=36.0)
    # the glass maps its own texture square
    G.planar_uv(lf, GLASS, (1, 0, 0), (0, 0, 1), (GL[0], 0, GL[1]), GL[2] - GL[0], GL[3] - GL[1], (0, 0, 1, 1))
    if bake:
        G.bake([fr, lf], shader, "WardDoor", size)
        glass_textures(G.TEX)
        for mname in ("M_WardDoor", "M_WardDoorGlass"):
            m = bpy.data.materials[mname]
            for n in list(m.node_tree.nodes):
                if n.type == "TEX_IMAGE":
                    m.node_tree.nodes.remove(n)
        for name in ("WardDoor", "WardDoorGlass"):
            G.material(name)
    return fr, lf


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    ap.add_argument("--bake", action="store_true")
    ap.add_argument("--size", type=int, default=2048)
    a = ap.parse_args(argv)
    out = Path(a.out)
    for keep in ("SM_DoorFrame", "SM_DoorLeaf"):
        fr, lf = build_pair(a.size, a.bake and keep == "SM_DoorFrame")
        drop = lf if keep == "SM_DoorFrame" else fr
        bpy.data.objects.remove(drop, do_unlink=True)
        bpy.context.scene["hl_provenance"] = json.dumps(PROVENANCE)
        obj = fr if keep == "SM_DoorFrame" else lf
        print(f"[door] {keep}: {G.tris(obj)} tris")
        bpy.ops.wm.save_as_mainfile(filepath=str(out / f"{keep}.blend"))


if __name__ == "__main__":
    main()
