"""Harrow Court round 3: the rooms the case visits. Harker's darkroom in 3D's bathroom (enlarger, three developing trays,
a drying line of pegged prints, chemical bottles); 2B's kitchen tomorrow, the scene (numbered evidence markers 1-6, a
cup and saucer, the police pocket book, the tape outline on the floor, black fingerprint powder: tasteful, no blood);
1B mid-renovation (dust sheets draped over the old suite and bed by cloth simulation, paint tins with runs, a pasting
table with a roll of paper). Kit axes as props.py: +Z up, origin on the floor, back on y = 0, front toward -Y.
"""
from __future__ import annotations

import math

import bmesh
import bpy
from mathutils import Matrix, Vector

import props as P
from fx_common import (BELLOWS, CHINA, DEV, DUSTSHEET, ELASTIC, GALV, LABEL, NOTEBOOK, PAINTWET, PAPERROLL, PINE,
                       RUBBERG, SHEETW, TEA, TIMBER, TINPAINT, TRAYW, YELLOW, rbox)
import fx_common as C
import fx_glyphs as T
import gold as G

POWDER = 110
C.LOOK[POWDER] = ("#2E2D2B", "#3A3836", 0.9, 0.0, 0.0, "#2E2D2B")          # black aluminium powder, brushed on
C.CLEAN.add(POWDER)


def _powder_alpha(S):
    """Fingerprint powder on a worktop: a brushed cloud, swirl marks, three smudged prints with ridges."""
    cloud = S.ss(0.45, 0.7, S.noise(9.0, None, 4.0, 0.6))
    falloff = S.ss(0.2, 0.08, S.m("SQRT", S.add(S.mul(S.x, S.x, 1.0), S.mul(S.y, S.y, 1.6))))
    swirl = S.ss(0.55, 0.62, S.noise(60.0, S.scale3(1.0, 4.0, 1.0), 2.0, 0.5))
    a = S.mul(S.add(S.mul(cloud, 0.35), S.mul(swirl, 0.25)), falloff)
    for cx, cy in ((-0.05, 0.02), (0.03, -0.03), (0.07, 0.04)):
        dx, dy = S.m("SUBTRACT", S.x, cx), S.m("SUBTRACT", S.y, cy)
        d = S.m("SQRT", S.add(S.mul(dx, dx, 1.0), S.mul(dy, dy, 0.55)))
        print_mask = S.ss(0.014, 0.009, d)
        ridge = S.add(0.5, S.mul(S.m("SINE", S.mul(d, 2 * math.pi / 0.0011)), 0.5))
        a = S.add(a, S.mul(print_mask, ridge, 0.75))
    return S.clamp(a)


C.ALPHA[POWDER] = _powder_alpha


# ------------------------------------------------------------------ darkroom

def enlarger():
    """A 1960s condenser enlarger on its baseboard: a chrome column at the back, the black crinkle lamphouse with its
    vents, the bellows, the lens on its panel, a focusing knob, a white masking easel; the timer beside it. 0.55 x 0.5 x
    1.05 m. Back on y = 0."""
    m = G.Mesh()
    m.cur = P.LAMINATE
    rbox(m, (-0.27, -0.48, 0.0), (0.27, -0.02, 0.025), 0.006)
    m.cur = P.CHROME
    m.tube([(0.0, -0.06, 0.025), (0.0, -0.06, 1.0)], 0.022, seg=12)
    m.cur = P.BLACK
    rbox(m, (-0.05, -0.08, 0.025), (0.05, -0.03, 0.06), 0.004)
    # the carriage on the column and the head
    rbox(m, (-0.04, -0.11, 0.62), (0.04, -0.03, 0.72), 0.006)
    m.box((-0.02, -0.2, 0.66), (0.02, -0.1, 0.69))
    rbox(m, (-0.09, -0.32, 0.7), (0.09, -0.16, 0.8), 0.01)                      # condenser housing
    m.lathe([(0.0, 0.8), (0.07, 0.8), (0.075, 0.85), (0.075, 0.95), (0.06, 0.98), (0.0, 0.99)], seg=16, centre=(0, -0.24, 0))
    for k in range(4):
        m.lathe([(0.076, 0.86 + k * 0.025), (0.079, 0.865 + k * 0.025), (0.076, 0.87 + k * 0.025)], seg=16, centre=(0, -0.24, 0))
    m.cur = BELLOWS
    for k in range(7):
        z = 0.69 - k * 0.022
        s = 0.07 if k % 2 == 0 else 0.062
        m.box((-s, -0.24 - s, z - 0.022), (s, -0.24 + s, z), skip=("+z", "-z"))
    m.cur = P.BLACK
    rbox(m, (-0.075, -0.315, 0.52), (0.075, -0.165, 0.536), 0.004)              # lens panel
    m.lathe([(0.0, 0.47), (0.025, 0.47), (0.026, 0.5), (0.03, 0.52), (0.0, 0.52)], seg=14, centre=(0, -0.24, 0))
    m.cur = P.CHROMEC
    m.lathe([(0.026, 0.47), (0.027, 0.48), (0.026, 0.49)], seg=14, centre=(0, -0.24, 0))
    m.cur = P.SCREEN
    m.lathe([(0.018, 0.469), (0.0, 0.468)], seg=12, centre=(0, -0.24, 0))
    m.cur = P.BAKELITE
    m.tube([(0.04, -0.07, 0.67), (0.09, -0.07, 0.67)], 0.006, seg=6)
    fs = m.lathe([(0.0, 0.0), (0.02, 0.0), (0.02, 0.018), (0.0, 0.02)], seg=12)
    m.move(fs, Matrix.Rotation(math.radians(-90), 3, "Y"), (0.11, -0.07, 0.67))
    # the masking easel: a white base, two aluminium blades
    m.cur = P.GLOSSW
    rbox(m, (-0.17, -0.42, 0.025), (0.17, -0.12, 0.04), 0.004)
    m.cur = P.ALU
    m.box((-0.15, -0.4, 0.04), (0.15, -0.38, 0.046))
    m.box((-0.15, -0.4, 0.04), (-0.13, -0.15, 0.046))
    m.cur = P.PHOTO                                                              # a sheet of paper under the blades
    m.box((-0.13, -0.38, 0.0402), (0.14, -0.14, 0.0412))
    # the timer
    m.cur = P.BLACK
    rbox(m, (0.16, -0.12, 0.025), (0.26, -0.03, 0.11), 0.006)
    m.cur = P.DIAL
    m.box((0.18, -0.122, 0.04), (0.24, -0.12, 0.1))
    return m, [P.LAMINATE, P.CHROME, P.BLACK, BELLOWS, P.CHROMEC, P.SCREEN, P.BAKELITE, P.GLOSSW, P.ALU, P.PHOTO, P.DIAL]


def trays():
    """Three enamelled developing trays in a row (developer, stop, fixer: 0.3 x 0.25 m), the liquid in each, a print in
    the fixer, bamboo print tongs. 1.0 x 0.3 m. Centred on the origin."""
    m = G.Mesh()
    import fx_wet as W
    for i, x in enumerate((-0.33, 0.0, 0.33)):
        m.cur = TRAYW
        rings = [W.ring_at(0.14, 0.115, 0.02, 0.0, x, 0), W.ring_at(0.15, 0.125, 0.022, 0.05, x, 0),
                 W.ring_at(0.155, 0.13, 0.024, 0.056, x, 0), W.ring_at(0.145, 0.12, 0.02, 0.054, x, 0),
                 W.ring_at(0.136, 0.111, 0.018, 0.008, x, 0)]
        m.quad_strip(rings, closed=True)
        m.face(rings[-1], normal=(0, 0, 1))
        m.face(list(reversed(rings[0])), normal=(0, 0, -1))
        m.cur = DEV
        m.face(W.ring_at(0.142, 0.117, 0.019, 0.034, x, 0), normal=(0, 0, 1))
        if i == 2:
            m.cur = P.PHOTO
            fs = m.box((-0.1, -0.08, 0.0), (0.1, 0.08, 0.001))
            m.move(fs, Matrix.Rotation(math.radians(8), 3, "Z"), (x, 0.0, 0.0345))
    m.cur = TIMBER
    for s in (-1, 1):
        m.tube([(0.12, -0.05 + s * 0.006, 0.06), (0.3, -0.03 + s * 0.012, 0.045)], 0.004, seg=5)
    m.cur = RUBBERG
    for s in (-1, 1):
        m.tube([(0.3, -0.03 + s * 0.012, 0.045), (0.33, -0.03 + s * 0.014, 0.038)], 0.005, seg=5)
    return m, [TRAYW, DEV, P.PHOTO, TIMBER, RUBBERG]


def drying_line():
    """The darkroom's drying line: a 2.0 m cord between two screw eyes, eight 10 x 8 prints pegged along it, curling a
    little. Origin at the lowest print's bottom (the cord is 0.27 m above it)."""
    m = G.Mesh()
    L = 1.0
    zl = 0.27
    sag = lambda t: -0.03 * math.sin(math.pi * t)                    # noqa: E731
    m.cur = P.LINEN
    m.tube([(x, 0.0, zl + sag((x + L) / (2 * L))) for x in [-L + k * (2 * L) / 16 for k in range(17)]], 0.002, seg=4)
    m.cur = P.CHROME
    for x in (-L, L):
        m.tube([(x + 0.012 * math.cos(2 * math.pi * k / 8), 0.0, zl + 0.012 + 0.012 * math.sin(2 * math.pi * k / 8)) for k in range(9)], 0.002, seg=4)
        m.tube([(x, 0.0, zl + 0.024), (x, 0.0, zl + 0.06)], 0.003, seg=4)
    for k in range(8):
        x = -0.82 + k * 0.235
        t = (x + L) / (2 * L)
        z = zl + sag(t) - 0.003
        m.cur = P.PHOTO
        rows = []
        for j in range(5):
            v = j / 4
            curl = 0.008 * (v - 0.5) ** 2 * 4 * (1 if k % 2 else -1)
            rows.append([(x - 0.1 + 0.2 * i / 3, curl + 0.0006 * (i % 2), z - 0.25 * (1 - v)) for i in range(4)])
        m.quad_strip(rows)
        back = [[(px, py + 0.0008, pz) for (px, py, pz) in r] for r in rows]
        for f in m.quad_strip(back):
            f.normal_flip()
        m.cur = TIMBER
        for dx in (-0.07, 0.07):
            m.box((x + dx - 0.005, -0.008, z - 0.05), (x + dx + 0.005, 0.008, z + 0.02), bevel=0.002)
    zmin = min(v.co.z for v in m.bm.verts)
    bmesh.ops.translate(m.bm, verts=list(m.bm.verts), vec=(0, 0, -zmin))
    return m, [P.LINEN, P.CHROME, P.PHOTO, TIMBER]


def chem_bottles():
    """Darkroom chemicals on the shelf: three brown one-litre bottles (developer, stop, fixer) with paper labels and black
    caps, a white measuring jug, a funnel, a dial thermometer. 0.4 x 0.15 m. Centred on the origin."""
    m = G.Mesh()
    for k, (x, h) in enumerate(((-0.15, 0.22), (-0.07, 0.2), (0.01, 0.22))):
        y = -0.01 * k
        m.cur = P.SMOKED
        m.lathe([(0.0, 0.0), (0.042, 0.0), (0.045, 0.01), (0.045, h * 0.7), (0.03, h * 0.85), (0.016, h * 0.9), (0.016, h), (0.0, h)], seg=16, centre=(x, y, 0))
        m.cur = P.BLACK
        m.lathe([(0.018, h - 0.005), (0.019, h + 0.02), (0.0, h + 0.021)], seg=12, centre=(x, y, 0))
        m.cur = LABEL
        m.lathe([(0.0455, h * 0.25), (0.0455, h * 0.55)], seg=16, centre=(x, y, 0))
    m.cur = P.GLOSSW
    m.lathe([(0.0, 0.0), (0.05, 0.0), (0.056, 0.13), (0.052, 0.13), (0.046, 0.006), (0.0, 0.006)], seg=16, centre=(0.12, -0.02, 0))
    m.tube([(0.168, -0.02, 0.11), (0.2, -0.02, 0.1), (0.2, -0.02, 0.04), (0.165, -0.02, 0.03)], 0.006, seg=6)
    m.cur = P.HANDS
    for z in (0.04, 0.07, 0.1):
        m.box((0.07, -0.03, z), (0.073, -0.01, z + 0.002))
    m.cur = RUBBERG
    m.lathe([(0.008, 0.0), (0.009, 0.05), (0.06, 0.1), (0.056, 0.1), (0.005, 0.052), (0.004, 0.0)], seg=14, centre=(0.2, 0.04, 0))
    m.cur = P.CHROMEC
    m.tube([(-0.2, 0.05, 0.0), (-0.2, 0.05, 0.16)], 0.003, seg=5)
    disc = m.lathe([(0.0, 0.0), (0.022, 0.0), (0.022, 0.01), (0.0, 0.01)], seg=12)
    m.move(disc, Matrix.Rotation(math.radians(90), 3, "X"), (-0.2, 0.05, 0.17))
    return m, [P.SMOKED, P.BLACK, LABEL, P.GLOSSW, P.HANDS, RUBBERG, P.CHROMEC]


# ------------------------------------------------------------------ 2B tomorrow: the scene

def evidence_marker(n):
    def build():
        """A police evidence marker: a yellow folded tent card (0.1 x 0.12 m faces) with its number on both faces."""
        m = G.Mesh()
        W, Hs, a = 0.1, 0.12, math.radians(22)
        top = Hs * math.cos(a)
        off = Hs * math.sin(a)
        m.cur = YELLOW
        for s in (-1, 1):
            q = [(-W / 2, s * off, 0.0), (W / 2, s * off, 0.0), (W / 2, 0.0, top), (-W / 2, 0.0, top)]
            m.face(q, normal=(0, s * math.cos(a), math.sin(a)))
            m.face([(x, y - s * 0.0015 * math.cos(a), z) for (x, y, z) in q], normal=(0, -s * math.cos(a), -math.sin(a)))
        m.cur = P.HANDS
        for s in (-1, 1):
            N = Vector((0, s * math.cos(a), math.sin(a)))
            V = Vector((0, -s * off, top)).normalized()
            U = V.cross(N).normalized()
            base = Vector((0, s * off, 0.0)) + V * (Hs * 0.2)
            T.text(m, str(n), tuple(base), tuple(U), tuple(V), tuple(N), Hs * 0.6, stroke=Hs * 0.6 * 0.15)
        return m, [YELLOW, P.HANDS]
    return build


def cup_saucer():
    """A bone-china cup and saucer with a gold line, the last of a milky tea dried in the cup, a teaspoon on the saucer.
    Centred on the origin."""
    m = G.Mesh()
    m.cur = CHINA
    m.lathe([(0.0, 0.0), (0.045, 0.0), (0.05, 0.004), (0.07, 0.013), (0.072, 0.017), (0.068, 0.017), (0.05, 0.011), (0.0, 0.009)], seg=28)
    m.lathe([(0.0, 0.009), (0.026, 0.009), (0.03, 0.013), (0.044, 0.035), (0.05, 0.068), (0.047, 0.068), (0.041, 0.037), (0.028, 0.017), (0.0, 0.015)], seg=28)
    m.tube([(0.047, 0.0, 0.058), (0.068, 0.0, 0.06), (0.074, 0.0, 0.043), (0.062, 0.0, 0.028), (0.043, 0.0, 0.025)], 0.0045, seg=6)
    m.cur = P.BRASS
    m.lathe([(0.0505, 0.0655), (0.0505, 0.0685)], seg=28)
    m.lathe([(0.0722, 0.0155), (0.0722, 0.0172)], seg=28)
    m.cur = TEA
    m.lathe([(0.033, 0.022), (0.0, 0.022)], seg=16)
    m.cur = P.CHROME
    m.tube([(-0.065, -0.02, 0.016), (-0.02, -0.035, 0.013), (0.01, -0.045, 0.012)], 0.0025, seg=5)
    bowl = m.lathe([(0.0, 0.0), (0.008, 0.0), (0.011, 0.003), (0.0, 0.0035)], seg=10)
    m.move(bowl, None, (0.02, -0.048, 0.011))
    return m, [CHINA, P.BRASS, TEA, P.CHROME]


def pocket_book():
    """A police officer's pocket book (black oilcloth, 0.09 x 0.15 m, elastic band) and an HB pencil. Centred."""
    m = G.Mesh()
    m.cur = NOTEBOOK
    rbox(m, (-0.045, -0.075, 0.0), (0.045, 0.075, 0.013), 0.0025)
    m.cur = P.PAGES
    m.box((-0.0445, -0.073, 0.0015), (0.0425, 0.073, 0.0115))
    m.cur = ELASTIC
    m.box((0.03, -0.0755, -0.0005), (0.036, 0.0755, 0.0135))
    m.cur = YELLOW
    fs = m.lathe([(0.0, 0.0), (0.0035, 0.0), (0.0035, 0.16), (0.0, 0.175)], seg=6)
    m.move(fs, Matrix.Rotation(math.radians(90), 3, "Y") @ Matrix.Rotation(math.radians(30), 3, "X"), (0.06, 0.0, 0.0035))
    import bmesh as _b
    zmin = min(v.co.z for v in m.bm.verts)
    _b.ops.translate(m.bm, verts=list(m.bm.verts), vec=(0, 0, -zmin))
    return m, [NOTEBOOK, P.PAGES, ELASTIC, YELLOW]


# an outline of a woman fallen on her side, one arm up by her head (x along the body, metres; head at -x)
_OUTLINE = [(-0.86, 0.02), (-0.84, 0.1), (-0.78, 0.15), (-0.7, 0.15), (-0.64, 0.12), (-0.6, 0.18), (-0.66, 0.3), (-0.7, 0.42),
            (-0.64, 0.46), (-0.56, 0.36), (-0.5, 0.2), (-0.36, 0.2), (-0.2, 0.19), (-0.06, 0.2), (0.06, 0.22), (0.18, 0.18),
            (0.36, 0.2), (0.52, 0.24), (0.66, 0.2), (0.78, 0.22), (0.86, 0.18), (0.88, 0.08), (0.8, 0.05), (0.62, 0.06),
            (0.5, 0.0), (0.42, -0.08), (0.56, -0.12), (0.72, -0.12), (0.8, -0.16), (0.74, -0.22), (0.5, -0.2), (0.3, -0.18),
            (0.12, -0.17), (-0.02, -0.18), (-0.14, -0.16), (-0.26, -0.22), (-0.36, -0.3), (-0.44, -0.28), (-0.4, -0.18),
            (-0.5, -0.12), (-0.62, -0.1), (-0.72, -0.14), (-0.82, -0.1), (-0.86, 0.02)]


def body_outline():
    """The tape outline on 2B's kitchen floor (Tomorrow): white adhesive tape, 25 mm, laid round where she lay, the ends
    overlapping. 1.75 x 0.9 m, flat on the floor. Centred."""
    m = G.Mesh()
    m.cur = SHEETW
    pts = [(x, y) for (x, y) in _OUTLINE]
    # smooth the polygon once (Chaikin) so it reads as hand-laid tape, not a polyline
    sm = []
    for a, b in zip(pts, pts[1:]):
        sm += [(0.75 * a[0] + 0.25 * b[0], 0.75 * a[1] + 0.25 * b[1]), (0.25 * a[0] + 0.75 * b[0], 0.25 * a[1] + 0.75 * b[1])]
    sm.append(sm[0])
    T.ribbon(m, sm, (0, 0, 0.0008), (1, 0, 0), (0, 1, 0), (0, 0, 1), 0.025, lift=0.0)
    m.cur = TAPEEND
    m.box((-0.87, -0.012, 0.0), (-0.83, 0.025, 0.0012))
    return m, [SHEETW, TAPEEND]


TAPEEND = P.LINEN


def powder_decal():
    """Black fingerprint powder brushed over a worktop or table (a transparent decal, 0.4 x 0.3 m): a cloud, swirl marks
    and three lifted-looking prints. One quad, 1.5 mm up. Centred."""
    m = G.Mesh()
    m.cur = POWDER
    m.face([(-0.2, -0.15, 0.0), (0.2, -0.15, 0.0), (0.2, 0.15, 0.0), (-0.2, 0.15, 0.0)], normal=(0, 0, 1))
    return m, [POWDER]


# ------------------------------------------------------------------ 1B: the renovation

def _sim_sheet(proxies, size, z0, cy, frames=90, res=64, keep=0.5):
    """Drops a cotton sheet (size x, y metres, res x res quads) from height z0 over proxy boxes (lists of (lo, hi)) and
    returns its draped surface (verts, faces). Cloth simulation (Blender), collision with the proxies and the floor."""
    scene = bpy.context.scene
    objs = []
    for lo, hi in proxies + [((-5, -5, -0.2), (5, 5, 0.0))]:
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, (lo[2] + hi[2]) / 2))
        o = bpy.context.active_object
        o.scale = (hi[0] - lo[0], hi[1] - lo[1], hi[2] - lo[2])
        bpy.ops.object.transform_apply(scale=True)
        mod = o.modifiers.new("bevel", "BEVEL")
        mod.width, mod.segments = 0.07, 4
        o.modifiers.new("col", "COLLISION")
        o.collision.thickness_outer = 0.008
        o.collision.cloth_friction = 8.0
        objs.append(o)
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=res, y_subdivisions=int(res * size[1] / size[0]), size=1.0, location=(0, cy, z0))
    sheet = bpy.context.active_object
    sheet.scale = (size[0], size[1], 1.0)
    bpy.ops.object.transform_apply(scale=True)
    # a little crumple so it does not land like a board
    for v in sheet.data.vertices:
        v.co.z += 0.03 * math.sin(v.co.x * 7.0 + 1.3) * math.sin((v.co.y - cy) * 5.0) + 0.015 * math.sin(v.co.x * 17.0 + v.co.y * 11.0)
    cl = sheet.modifiers.new("cloth", "CLOTH")
    s = cl.settings
    s.quality = 8
    s.mass = 0.15
    s.air_damping = 1.0
    s.tension_stiffness = s.compression_stiffness = 8.0
    s.shear_stiffness = 4.0
    s.bending_stiffness = 0.02
    cl.collision_settings.distance_min = 0.005
    cl.collision_settings.collision_quality = 4
    scene.frame_start, scene.frame_end = 1, frames
    cl.point_cache.frame_start, cl.point_cache.frame_end = 1, frames
    for f in range(1, frames + 1):
        scene.frame_set(f)
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(sheet.evaluated_get(dg))
    # the sim's resolution, then halved by a quality-preserving collapse (the folds keep their vertices)
    flat = bpy.data.objects.new("draped", me)
    bpy.context.scene.collection.objects.link(flat)
    dec = flat.modifiers.new("dec", "DECIMATE")
    dec.ratio = keep
    dg = bpy.context.evaluated_depsgraph_get()
    me2 = bpy.data.meshes.new_from_object(flat.evaluated_get(dg))
    verts = [tuple(v.co) for v in me2.vertices]
    faces = [tuple(p.vertices) for p in me2.polygons]
    for o in objs + [sheet, flat]:
        bpy.data.objects.remove(o, do_unlink=True)
    return verts, faces


def _sheet_mesh(m, verts, faces):
    """A draped sheet, one surface (its material renders both faces: HarrowArt's TwoSided sets), so its texels go to
    one side only."""
    bm = bmesh.new()
    vs = [bm.verts.new(v) for v in verts]
    for f in faces:
        bm.faces.new([vs[i] for i in f])
    bm.normal_update()
    nrm = [v.normal.copy() for v in bm.verts]
    bm.free()
    for f in faces:
        m.face([verts[i] for i in f], normal=tuple(sum((nrm[i] for i in f), Vector()) / len(f)))


def dust_sheet(kind):
    def build():
        """A cotton dust sheet thrown over the renovation's furniture, draped by cloth simulation over the piece's real
        shape (sofa 2.0 x 0.86, armchair 0.86 x 0.86, single bed 1.9 x 0.9): folds, a hem pooling on the floor, paint
        specks. Back on y = 0."""
        if kind == "sofa":
            W, D = 2.0, 0.86
            proxies = [((-W / 2, -D, 0.0), (W / 2, -0.05, 0.43)), ((-W / 2 + 0.16, -0.25, 0.43), (W / 2 - 0.16, -0.03, 0.8)),
                       ((-W / 2, -D, 0.43), (-W / 2 + 0.17, -0.03, 0.62)), ((W / 2 - 0.17, -D, 0.43), (W / 2, -0.03, 0.62)),
                       ((-0.33, -D + 0.05, 0.43), (0.33, -0.3, 0.5))]
            size, res = (2.9, 2.2), 64
        elif kind == "chair":
            W, D = 0.86, 0.86
            proxies = [((-W / 2, -D, 0.0), (W / 2, -0.05, 0.43)), ((-W / 2 + 0.15, -0.25, 0.43), (W / 2 - 0.15, -0.03, 0.82)),
                       ((-W / 2, -D, 0.43), (-W / 2 + 0.16, -0.03, 0.62)), ((W / 2 - 0.16, -D, 0.43), (W / 2, -0.03, 0.62))]
            size, res = (1.9, 1.9), 52
        else:
            W, D = 0.92, 1.95
            proxies = [((-W / 2, -D, 0.0), (W / 2, 0.0, 0.5)), ((-W / 2, -0.06, 0.0), (W / 2, 0.0, 1.0)),
                       ((-0.3, -0.4, 0.5), (0.3, -0.1, 0.62))]
            size, res = (1.9, 2.6), 48
        quads = res * res * size[1] / size[0]
        verts, faces = _sim_sheet(proxies, size, 1.0 if kind != "bed" else 0.8, -D / 2, res=res, keep=min(1.0, 2900.0 / quads))
        m = G.Mesh()
        m.cur = DUSTSHEET
        _sheet_mesh(m, verts, faces)
        return m, [DUSTSHEET]
    return build


def paint_tins():
    """A decorator's tins on the floor: a 2.5 litre tin of magnolia open, runs down its side and its lid face-up beside
    it, a brush across the top; a closed one-litre tin with its label; a small tin of gloss. 0.45 x 0.3 m. Centred."""
    m = G.Mesh()
    x0 = -0.08
    m.cur = TINPAINT
    m.lathe([(0.0, 0.0), (0.085, 0.0), (0.087, 0.006), (0.087, 0.18), (0.083, 0.186), (0.075, 0.186), (0.075, 0.18)], seg=24, centre=(x0, 0, 0))
    m.cur = PAINTWET
    m.lathe([(0.075, 0.17), (0.0, 0.172)], seg=20, centre=(x0, 0, 0))
    for k, a in enumerate((20, 70, 140, 230, 300)):
        r = 0.0875
        ang = math.radians(a)
        L = 0.05 + 0.03 * (k % 3)
        m.tube([(x0 + r * math.cos(ang), r * math.sin(ang), 0.186), (x0 + (r + 0.002) * math.cos(ang), (r + 0.002) * math.sin(ang), 0.186 - L)],
               0.004 + 0.001 * (k % 2), seg=5)
    m.cur = LABEL
    m.lathe([(0.0875, 0.04), (0.0875, 0.14)], seg=24, centre=(x0, 0, 0))
    # the brush across the open tin
    m.cur = TIMBER
    m.box((x0 - 0.12, -0.012, 0.19), (x0 + 0.02, 0.012, 0.205), bevel=0.004)
    m.cur = P.ALU
    m.box((x0 + 0.02, -0.025, 0.188), (x0 + 0.045, 0.025, 0.207), bevel=0.002)
    m.cur = PAINTWET
    m.box((x0 + 0.045, -0.026, 0.19), (x0 + 0.09, 0.026, 0.204), bevel=0.003)
    # the lid, face up, on the floor
    m.cur = TINPAINT
    m.lathe([(0.0, 0.0), (0.09, 0.0), (0.09, 0.008), (0.0, 0.009)], seg=24, centre=(0.12, 0.08, 0))
    m.cur = PAINTWET
    m.lathe([(0.07, 0.0092), (0.0, 0.0094)], seg=16, centre=(0.12, 0.08, 0))
    # the closed litre tin, the small gloss tin
    m.cur = TINPAINT
    m.lathe([(0.0, 0.0), (0.055, 0.0), (0.055, 0.12), (0.05, 0.124), (0.0, 0.124)], seg=20, centre=(0.12, -0.08, 0))
    m.cur = TEALTIN
    m.lathe([(0.0556, 0.02), (0.0556, 0.1)], seg=20, centre=(0.12, -0.08, 0))
    m.cur = TINPAINT
    m.lathe([(0.0, 0.0), (0.038, 0.0), (0.038, 0.08), (0.034, 0.083), (0.0, 0.083)], seg=16, centre=(-0.2, 0.1, 0))
    m.cur = P.RED
    m.lathe([(0.0386, 0.015), (0.0386, 0.06)], seg=16, centre=(-0.2, 0.1, 0))
    return m, [TINPAINT, PAINTWET, LABEL, TIMBER, P.ALU, TEALTIN, P.RED]


TEALTIN = C.TEAL


def pasting_table():
    """A decorator's folding pasting table (1.8 x 0.56 m, 0.8 high): two deal leaves on folding legs, a roll of 1970s
    paper unrolled along it with the cut length hanging over the end, a pasting brush and a galvanised bucket of paste
    on the floor beside it. Centred on the origin, long along X."""
    m = G.Mesh()
    L, Wd, H = 1.8, 0.56, 0.8
    m.cur = PINE
    for x0, x1 in ((-L / 2, -0.003), (0.003, L / 2)):
        m.box((x0, -Wd / 2, H - 0.012), (x1, Wd / 2, H), bevel=0.002)
        m.box((x0 + 0.02, -Wd / 2 + 0.01, H - 0.05), (x0 + 0.04, Wd / 2 - 0.01, H - 0.012))
        m.box((x1 - 0.04, -Wd / 2 + 0.01, H - 0.05), (x1 - 0.02, Wd / 2 - 0.01, H - 0.012))
    for sx in (-1, 1):
        for sy in (-1, 1):
            m.tube([(sx * 0.6, sy * 0.24, H - 0.05), (sx * 0.72, sy * 0.24, 0.0)], 0.014, seg=6)
        m.tube([(sx * 0.62, -0.24, 0.4), (sx * 0.62, 0.24, 0.4)], 0.01, seg=6)
    # the paper: a roll at the left, the unrolled length along the table and over the right end
    m.cur = PAPERROLL
    fs = m.lathe([(0.0, -0.27), (0.04, -0.27), (0.04, 0.27), (0.0, 0.27)], seg=16)
    m.move(fs, Matrix.Rotation(math.radians(90), 3, "X"), (-0.7, 0.0, H + 0.04))
    rows = []
    for i in range(14):
        t = i / 13
        x = -0.66 + t * 1.6
        z = H + 0.0015 if x < L / 2 else H - (x - L / 2) * 1.6
        xx = min(x, L / 2 + 0.005)
        rows.append([(xx, -0.265 + 0.53 * j / 3, z + 0.002 * math.sin(j + i)) for j in range(4)])
    m.quad_strip(rows)
    m.cur = TIMBER
    rbox(m, (0.1, -0.18, H + 0.003), (0.27, -0.06, H + 0.03), 0.006)
    m.cur = P.BAKELITE
    m.box((0.12, -0.17, H + 0.03), (0.25, -0.07, H + 0.055))
    m.cur = GALV
    m.lathe([(0.0, 0.0), (0.11, 0.0), (0.135, 0.26), (0.13, 0.265), (0.105, 0.012), (0.0, 0.012)], seg=20, centre=(0.55, 0.45, 0))
    m.tube([(0.55 - 0.13 * math.cos(math.radians(a)), 0.45, 0.25 + 0.12 * math.sin(math.radians(a))) for a in range(0, 181, 20)], 0.003, seg=5)
    m.cur = SHEETW
    m.lathe([(0.11, 0.2), (0.0, 0.2)], seg=16, centre=(0.55, 0.45, 0))
    return m, [PINE, PAPERROLL, TIMBER, P.BAKELITE, GALV, SHEETW]


FIXTURES = {
    "SM_HwEnlarger": enlarger, "SM_HwDevTrays": trays, "SM_HwDryingLine": drying_line, "SM_HwChemBottles": chem_bottles,
    "SM_HwCupSaucer": cup_saucer, "SM_HwPocketBook": pocket_book, "SM_HwBodyOutline": body_outline,
    "SM_HwPowderDecal": powder_decal,
    "SM_HwDustSheetSofa": dust_sheet("sofa"), "SM_HwDustSheetChair": dust_sheet("chair"), "SM_HwDustSheetBed": dust_sheet("bed"),
    "SM_HwPaintTins": paint_tins, "SM_HwPastingTable": pasting_table,
    **{f"SM_HwEvidence{n}": evidence_marker(n) for n in range(1, 7)},
}
SIZES = {"SM_HwDustSheetSofa": 2048, "SM_HwDustSheetChair": 2048, "SM_HwDustSheetBed": 2048, "SM_HwCupSaucer": 512, "SM_HwPocketBook": 512, "SM_HwBodyOutline": 512, "SM_HwPowderDecal": 1024,
         "SM_HwChemBottles": 512, "SM_HwPaintTins": 512, "SM_HwDevTrays": 1024, "SM_HwDryingLine": 1024,
         **{f"SM_HwEvidence{n}": 256 for n in range(1, 7)}}
