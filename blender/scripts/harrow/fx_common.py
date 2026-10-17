"""Shared zones and patterns for Harrow Court's round-3 fixtures (owner audit 2026-10-17: bathrooms, sinks, the basement
plant, the laundry, the darkroom, 2B's crime scene, 1B's renovation, the lift doors, the outside, the households).

The props are modelled in fx_wet.py, fx_plant.py, fx_rooms.py and fx_home.py and built by fixtures.py through props.py's
pipeline (one baked atlas per prop: T_Hw<Name>_A/_N/_MS[/_E], own procedural shading, no images). This module only adds
the new surface zones to props.py's LOOK table (numbers from 60 up, clear of props.py's 0-50) and the patterns some of
them need (galvanised spangle, terry towelling, paint specks, brick courses...).
"""
from __future__ import annotations

import math
import sys
from pathlib import Path

import props as P

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "kit" / "golden"))
import gold as G  # noqa: E402

# ------------------------------------------------------------------ zones (60+)
(PORCELAIN, TOWEL, BATHMAT, TEAL, IRON, ROLLER, GALV, COPPER, PLANTPAINT, RUST, CONCRETE, PUMPPAINT, TIMBER, MILK, FOIL,
 TRAYW, DEV, CHINA, TEA, NOTEBOOK, DUSTSHEET, TINPAINT, PINE, PAPERROLL, LIFTPAINT, SODIUM, WALNUT, PILLBLUE, LEATHER,
 LACE, NAVY, PATENT, CORK, BRICKP, COKE, CAGEPAINT, ELASTIC, TAG, RUBBERG, CREPE, BELLOWS, SHIRT, SHEETW, TEATOWEL,
 YELLOW, LABEL, PAINTWET, KEYS, BOARDPAINT, SEATW) = range(60, 110)

# zone -> (colour, second colour, roughness, metallic, chip amount, under colour) as props.LOOK
LOOK = {
    PORCELAIN: ("#E9E7DF", "#E2DFD5", 0.12, 0.0, 0.0, "#E9E7DF"),     # vitreous china / bath enamel, kept clean
    TOWEL: ("#7D8650", "#8A9259", 0.95, 0.0, 0.0, "#7D8650"),         # avocado terry towel, washed soft
    BATHMAT: ("#B79A54", "#C4A660", 0.97, 0.0, 0.0, "#B79A54"),       # harvest-gold pile bath mat
    TEAL: ("#6C8F96", "#76999F", 0.32, 0.0, 0.0, "#6C8F96"),          # twin-tub lid, 1970s blue-grey plastic
    IRON: ("#38463A", "#3F4E40", 0.5, 0.0, 0.35, "#5A3A24"),          # cast iron in old green paint, rust in the chips
    ROLLER: ("#CDBB97", "#BFAC86", 0.7, 0.0, 0.0, "#CDBB97"),         # sycamore mangle rollers, scrubbed pale
    GALV: ("#9EA09B", "#B2B3AE", 0.42, 1.0, 0.0, "#9EA09B"),          # galvanised steel (spangle in EXTRA)
    COPPER: ("#9A6440", "#7E5236", 0.38, 1.0, 0.0, "#5E6A52"),        # copper pipe, dulled, a green bloom at joints
    PLANTPAINT: ("#5E6A5A", "#66725F", 0.55, 0.0, 0.4, "#6B4026"),    # boiler-house green-grey, chipped to rust
    RUST: ("#6E4128", "#7E4C2C", 0.85, 0.3, 0.0, "#6E4128"),
    CONCRETE: ("#8C887E", "#99958A", 0.92, 0.0, 0.0, "#8C887E"),
    PUMPPAINT: ("#4F6273", "#58697A", 0.45, 0.0, 0.3, "#6A4A30"),     # pump sets in blue-grey enamel
    TIMBER: ("#9C7C56", "#A98A62", 0.85, 0.0, 0.0, "#9C7C56"),        # sawn softwood, dusty
    MILK: ("#EDEBE3", "#E6E4DA", 0.08, 0.0, 0.0, "#EDEBE3"),          # milk behind glass: white, wet gloss
    FOIL: ("#C2C2BE", "#B4B4B0", 0.3, 1.0, 0.0, "#C2C2BE"),           # silver foil cap
    TRAYW: ("#DCD8CC", "#D2CEC2", 0.25, 0.0, 0.15, "#3A3632"),        # white enamel developing tray, chipped black
    DEV: ("#6B5636", "#5E4A2E", 0.03, 0.0, 0.0, "#6B5636"),           # developer / fixer in a tray: brown, mirror-still
    CHINA: ("#EEEBE2", "#E8E4DA", 0.08, 0.0, 0.0, "#EEEBE2"),         # bone china, a gold rim (BRASS)
    TEA: ("#5A3A1C", "#4A2E16", 0.04, 0.0, 0.0, "#5A3A1C"),           # milky tea dregs
    NOTEBOOK: ("#2E2C2A", "#383532", 0.6, 0.0, 0.0, "#2E2C2A"),       # police pocket book, black oilcloth
    DUSTSHEET: ("#CFC6B1", "#C6BCA5", 0.95, 0.0, 0.0, "#CFC6B1"),     # cotton dust sheet (paint specks in EXTRA)
    TINPAINT: ("#8E8C84", "#9C9A92", 0.4, 1.0, 0.0, "#8E8C84"),       # paint-tin steel
    PINE: ("#C9AA7C", "#BB9A6C", 0.75, 0.0, 0.0, "#C9AA7C"),          # pasting table deal
    PAPERROLL: ("#D9CCA8", "#CDBF98", 0.8, 0.0, 0.0, "#D9CCA8"),      # a roll of 1970s wallpaper (pattern in EXTRA)
    LIFTPAINT: ("#6E7768", "#78806F", 0.4, 0.0, 0.3, "#9A8E70"),      # lift doors: green-grey eggshell over steel
    SODIUM: ("#E0B070", "#D8A868", 0.2, 0.0, 0.0, "#E0B070"),         # low-pressure sodium lantern bowl
    WALNUT: ("#5C3A24", "#6E4630", 0.22, 0.0, 0.0, "#5C3A24"),        # French-polished walnut (the piano)
    PILLBLUE: ("#3F5E8C", "#4A6A96", 0.2, 0.0, 0.0, "#3F5E8C"),       # enamelled pill box lid
    LEATHER: ("#5C3D27", "#6B4930", 0.55, 0.0, 0.3, "#8A6A4E"),       # work-boot leather, scuffed pale at the toes
    LACE: ("#ECE6D6", "#E4DDCA", 0.9, 0.0, 0.0, "#ECE6D6"),           # cotton crochet (cut-out holes in ALPHA)
    NAVY: ("#2E3850", "#35405A", 0.85, 0.0, 0.0, "#2E3850"),          # porter's cap, navy barathea
    PATENT: ("#1E1D1C", "#262524", 0.08, 0.0, 0.0, "#1E1D1C"),        # patent peak
    CORK: ("#A57B4E", "#B48A5A", 0.95, 0.0, 0.0, "#A57B4E"),
    BRICKP: ("#8C4E38", "#7E4430", 0.9, 0.0, 0.0, "#8C4E38"),         # common brick piers (courses in EXTRA)
    COKE: ("#3A3836", "#4A4744", 0.7, 0.2, 0.0, "#3A3836"),           # coke: grey, lumpy, a metallic glint
    CAGEPAINT: ("#4C514A", "#555A52", 0.55, 0.0, 0.25, "#6A4A30"),    # bulkhead cage, painted steel
    ELASTIC: ("#2A2624", "#2A2624", 0.7, 0.0, 0.0, "#2A2624"),
    TAG: ("#E2D6B6", "#D8CBA8", 0.8, 0.0, 0.0, "#E2D6B6"),            # key tags: card in a metal rim
    RUBBERG: ("#4A4A46", "#55554F", 0.85, 0.0, 0.0, "#4A4A46"),       # grey rubber (hoses, mats)
    CREPE: ("#3A3028", "#43382E", 0.9, 0.0, 0.0, "#3A3028"),          # boot soles
    BELLOWS: ("#2C2A28", "#34322F", 0.75, 0.0, 0.0, "#2C2A28"),
    SHIRT: ("#B8C4CC", "#AEBBC4", 0.9, 0.0, 0.0, "#B8C4CC"),          # a pale blue work shirt on the line
    SHEETW: ("#E4DFD2", "#DAD4C5", 0.9, 0.0, 0.0, "#E4DFD2"),         # a bed sheet
    TEATOWEL: ("#D9D2BE", "#CFC6AE", 0.9, 0.0, 0.0, "#D9D2BE"),       # tea towels (red stripes in EXTRA)
    YELLOW: ("#E3B521", "#D8AA1A", 0.35, 0.0, 0.0, "#E3B521"),        # evidence-marker yellow
    LABEL: ("#DCD2B8", "#D0C5A8", 0.6, 0.0, 0.0, "#DCD2B8"),          # paper labels
    PAINTWET: ("#E7E0C9", "#DED6BC", 0.15, 0.0, 0.0, "#E7E0C9"),      # magnolia emulsion, wet
    KEYS: ("#B08A44", "#C49A50", 0.3, 1.0, 0.0, "#7A6234"),           # brass keys, bright from use
    BOARDPAINT: ("#6E4E34", "#7A583C", 0.5, 0.0, 0.0, "#6E4E34"),     # varnished deal key board
    SEATW: ("#5A3A26", "#684430", 0.25, 0.0, 0.0, "#5A3A26"),         # moulded mahogany-effect WC seat
}
GLOW = {SODIUM: ("#FF9A3A", 1.0)}
CLEAN = {PORCELAIN, TOWEL, BATHMAT, TEAL, MILK, FOIL, CHINA, TEA, NOTEBOOK, WALNUT, PILLBLUE, LACE, NAVY, PATENT, YELLOW,
         SHIRT, SHEETW, TEATOWEL, LABEL, PAINTWET, KEYS, SEATW, TAG, CORK}


# ------------------------------------------------------------------ patterns

def _galv(S, base, r):
    """Galvanising: big crystal spangle, a dull white bloom where it wet."""
    sp = S.voronoi(70.0, None, "F1", "Distance")
    base = S.mix(base, G.srgb("#B9BBB6"), S.mul(S.ss(0.1, 0.5, sp), 0.35))
    bloom = S.ss(0.55, 0.75, S.noise(8.0, None, 3.0, 0.6))
    base = S.mix(base, G.srgb("#C9CBC4"), S.mul(bloom, 0.35))
    return base, S.add(r, S.mul(bloom, 0.3), S.mul(S.ss(0.2, 0.6, sp), 0.1))


def _towel(S, base, r):
    loops = S.noise(2500.0, None, 2.0, 0.6)
    base = S.mix(base, G.srgb("#5E6638"), S.mul(loops, 0.25))
    band = S.ss(0.92, 0.97, S.m("ABSOLUTE", S.m("SINE", S.mul(S.z, 22.0))))       # a woven border band
    return S.mix(base, G.srgb("#A8AE7A"), S.mul(band, 0.3)), r


def _specks(S, base, r):
    """Dust sheet: emulsion specks and a dried drip or two, folds greyer with dust."""
    sp = S.ss(0.72, 0.74, S.noise(500.0, None, 2.0, 0.4))
    base = S.mix(base, G.srgb("#ECE6D2"), S.mul(sp, 0.8))
    blot = S.ss(0.66, 0.7, S.noise(30.0, None, 3.0, 0.5))
    base = S.mix(base, G.srgb("#A9B5A8"), S.mul(blot, 0.35))                        # a dab of the old eau-de-nil
    weave = S.noise(1500.0, None, 2.0, 0.5)
    return S.mix(base, G.srgb("#B8AE96"), S.mul(weave, 0.15)), r


def _paperroll(S, base, r):
    """1970s wallpaper on the roll: brown and orange interlocking circles (as the period's geometric papers)."""
    u, v = S.mul(S.m("ARCTAN2", S.y, S.x), 1.6), S.mul(S.z, 10.0)
    du, dv = S.m("SUBTRACT", S.m("FRACT", u), 0.5), S.m("SUBTRACT", S.m("FRACT", v), 0.5)
    rr = S.m("SQRT", S.add(S.mul(du, du), S.mul(dv, dv)))
    ring = S.mul(S.ss(0.3, 0.33, rr), S.ss(0.42, 0.39, rr))
    base = S.mix(base, G.srgb("#A8562A"), S.mul(ring, 0.85))
    return S.mix(base, G.srgb("#6A4426"), S.mul(S.ss(0.1, 0.07, rr), 0.8)), r


def _brick(S, base, r):
    """Stretcher bond, 225 x 75 mm with 10 mm joints, on the X and Y faces."""
    row = S.m("FLOOR", S.mul(S.z, 1 / 0.075))
    off = S.mul(S.m("MODULO", row, 2.0), 0.5)
    u = S.add(S.mul(S.add(S.x, S.y), 1 / 0.225), off)
    jv = S.ss(0.42, 0.38, S.m("ABSOLUTE", S.m("SUBTRACT", S.m("FRACT", S.mul(S.z, 1 / 0.075)), 0.5)))
    joint = S.m("MAXIMUM", S.inv(S.ss(0.44, 0.47, S.m("ABSOLUTE", S.m("SUBTRACT", S.m("FRACT", u), 0.5)))), S.inv(jv))
    tone = S.noise(4.0, S.vec(S.m("FLOOR", u), row, 0.0), 1.0, 0.5)
    base = S.mix(base, G.srgb("#6E3A28"), S.mul(tone, 0.5))
    base = S.mix(base, G.srgb("#A39E90"), S.mul(joint, 0.85))
    return base, S.add(r, S.mul(joint, 0.05))


def _coke(S, base, r):
    lumps = S.voronoi(28.0, None, "F1", "Distance")
    base = S.mix(G.srgb("#2E2D2B"), G.srgb("#5A5652"), S.ss(0.0, 0.5, lumps))
    return base, S.add(r, S.mul(S.ss(0.3, 0.0, lumps), -0.3))


def _timber(S, base, r):
    grain = S.noise(30.0, S.scale3(0.1, 4.0, 4.0), 6.0, 0.6, 1.5)
    base = S.mix(base, G.srgb("#7A5E40"), S.mul(grain, 0.45))
    knot = S.ss(0.78, 0.82, S.noise(3.0, S.scale3(0.3, 1.0, 1.0), 2.0, 0.5))
    return S.mix(base, G.srgb("#5A402A"), S.mul(knot, 0.6)), r


def _teatowel(S, base, r):
    st = S.ss(0.85, 0.9, S.m("ABSOLUTE", S.m("SINE", S.mul(S.x, 40.0))))
    return S.mix(base, G.srgb("#9E3A2E"), S.mul(st, 0.8)), r


def _walnut(S, base, r):
    grain = S.noise(18.0, S.scale3(0.2, 3.0, 1.0), 6.0, 0.6, 2.5)
    base = S.mix(base, G.srgb("#3E2416"), S.mul(S.ss(0.45, 0.7, grain), 0.55))
    return base, r


def _cork(S, base, r):
    gr = S.voronoi(900.0, None, "F1", "Distance")
    base = S.mix(base, G.srgb("#6E4A2C"), S.mul(S.ss(0.25, 0.05, gr), 0.6))
    return base, r


def _lace_alpha(S):
    """Crochet: rings of open holes round the centre (radius in x/y), a solid rim."""
    rr = S.m("SQRT", S.add(S.mul(S.x, S.x), S.mul(S.y, S.y)))
    th = S.m("ARCTAN2", S.y, S.x)
    ring_u = S.mul(rr, 1 / 0.012)
    k = S.m("FLOOR", ring_u)
    seg = S.m("FRACT", S.mul(th, S.add(1.0, S.mul(k, 1.0))))
    fr = S.m("FRACT", ring_u)
    hole = S.mul(S.ss(0.15, 0.25, fr), S.ss(0.85, 0.75, fr), S.ss(0.12, 0.25, seg), S.ss(0.88, 0.75, seg))
    centre = S.ss(0.03, 0.035, rr)
    return S.clamp(S.inv(S.mul(hole, centre)))


def _leather(S, base, r):
    crease = S.ss(0.6, 0.7, S.noise(60.0, S.scale3(1.0, 0.3, 1.0), 4.0, 0.6))
    base = S.mix(base, G.srgb("#3A2618"), S.mul(crease, 0.35))
    return base, S.add(r, S.mul(crease, -0.1))


EXTRA = {GALV: _galv, TOWEL: _towel, BATHMAT: _towel, DUSTSHEET: _specks, PAPERROLL: _paperroll, BRICKP: _brick,
         COKE: _coke, TIMBER: _timber, TEATOWEL: _teatowel, WALNUT: _walnut, CORK: _cork, LEATHER: _leather, PINE: _timber}
ALPHA = {LACE: _lace_alpha}


def register():
    """Adds the zones to props.py's tables (call before building)."""
    P.LOOK.update(LOOK)
    P.GLOW.update(GLOW)
    P.CLEAN.update(CLEAN)
    P.EXTRA.update(EXTRA)
    P.ALPHA.update(ALPHA)


# ------------------------------------------------------------------ shared geometry helpers

def rbox(m, lo, hi, r=0.004, seg=2):
    """A box with rounded edges (bevel r)."""
    return m.box(lo, hi, bevel=r, segments=seg)


def cyl(m, x, y, z0, z1, r, seg=16, caps=True):
    """A vertical cylinder at (x, y)."""
    return m.lathe([(0.0, z0), (r, z0), (r, z1), (0.0, z1)] if caps else [(r, z0), (r, z1)], seg=seg, centre=(x, y, 0))


def pipe(m, pts, r=0.011, seg=8):
    return m.tube(pts, r, seg=seg)


def elbow_path(pts, rad=0.04, n=3):
    """A polyline with its corners rounded (pipe bends): each interior corner replaced by an arc of n segments."""
    from mathutils import Vector
    P0 = [Vector(p) for p in pts]
    out = [tuple(P0[0])]
    for i in range(1, len(P0) - 1):
        a, b, c = P0[i - 1], P0[i], P0[i + 1]
        d1, d2 = (b - a).normalized(), (c - b).normalized()
        rr = min(rad, (b - a).length / 2, (c - b).length / 2)
        p0, p1 = b - d1 * rr, b + d2 * rr
        for k in range(n + 1):
            t = k / n
            q = p0 * (1 - t) ** 2 + b * 2 * t * (1 - t) + p1 * t * t
            out.append(tuple(q))
    out.append(tuple(P0[-1]))
    return out


def flange(m, centre, axis, r, t=0.012, seg=12):
    """A pipe flange: a short fat disc on an axis ('x', 'y' or 'z')."""
    from mathutils import Matrix
    fs = m.lathe([(0.0, -t / 2), (r, -t / 2), (r, t / 2), (0.0, t / 2)], seg=seg)
    rot = {"z": None, "x": Matrix.Rotation(math.radians(90), 3, "Y"), "y": Matrix.Rotation(math.radians(90), 3, "X")}[axis]
    m.move(fs, rot, centre)
    return fs


def disc_y(m, x, y, z, r, depth, seg=16, facing=-1):
    """A short cylinder along Y (a gauge, a knob): its face toward `facing` (-1: -Y)."""
    from mathutils import Matrix
    fs = m.lathe([(0.0, 0.0), (r, 0.0), (r, depth), (0.0, depth)], seg=seg)
    m.move(fs, Matrix.Rotation(math.radians(90 if facing < 0 else -90), 3, "X"), (x, y, z))
    return fs


def gauge(m, x, y, z, r=0.05, facing=-1):
    """A pressure gauge: a brass-rimmed black-bezelled dial on a stem, face toward facing (-Y)."""
    from mathutils import Matrix
    m.cur = P.BRASS
    disc_y(m, x, y, z, r, 0.03, seg=20, facing=facing)
    m.cur = P.DIAL
    fs = m.lathe([(r * 0.86, 0.0), (0.0, 0.0)], seg=20)
    m.move(fs, Matrix.Rotation(math.radians(90 if facing < 0 else -90), 3, "X"), (x, y + facing * 0.0305, z))
    m.cur = P.HANDS
    fs = m.box((-0.002, -0.0006, -0.002), (0.002, 0.0, r * 0.7))
    m.move(fs, Matrix.Rotation(math.radians(-35), 3, "Y"), (x, y + facing * 0.031, z))
    m.slot, m.cur = 1, P.GLASS
    fs = m.lathe([(r * 0.88, 0.0), (r * 0.4, 0.004), (0.0, 0.005)], seg=20)
    m.move(fs, Matrix.Rotation(math.radians(90 if facing < 0 else -90), 3, "X"), (x, y + facing * 0.032, z))
    m.slot = 0


def mark(m):
    """The faces the mesh has now (props.mark counts faces, which breaks after a bevel reuses freed slots)."""
    return set(m.bm.faces)


def since(m, before):
    """The faces made after mark(m) returned `before`."""
    return [f for f in m.bm.faces if f not in before]
