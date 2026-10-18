"""A person, stage 2: period clothes and accessories as real geometry over the body (from data/people outfit).

Garments are shells grown off the body exactly as the Warden's uniform (warden/clothes.py: cut a region, inflate it
round the limb axes, drape, push outside the skin, straight hems, hem lips, a collar ring), parameterised per style:

  top   blouse_cardigan | shirt_cardigan | shirt_vest | donkey_jacket | porter_jacket | housecoat | jumper
        one shell (torso + sleeves); the layer under it (blouse, shirt, jumper, tie) shows where the masks say (the V
        of a cardigan, a vest's sleeves); a turned-down collar ring
  legs  trousers | work_trousers | flares (Warden trousers, hem/width per style); skirt | housecoat_skirt: an A-line
        loft from the waist round both legs, hanging straight, with flutes toward the hem
  feet  work_boots | shoes | slippers: lofted from the foot's own slices (Warden boots), height and padding per style
  accessories: flat_cap, peaked_cap (shaped on the skull), glasses (rims round the eyes, bridge, temples to the
        ears; lenses a separate object), camera (35 mm SLR on a strap round the neck), watch, curlers (+ hair net as
        a texture on what it covers)
Each piece is a *_low (game) and a *_high (subdivided, folds) with an `hl_mat` tag (people/materials.py) and a
`hl_piece` tag (people/gmasks.py writes its masks in the game stage).

    HL_CHAR=person.<tag> HL_PERSON_SPEC=... blender -b blender/people/<tag>/person_body.blend \
        -P blender/scripts/people/garments.py -- --out blender/people/<tag>/person_dressed.blend
"""
from __future__ import annotations

import math
import sys
import time
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector, noise

sys.path.insert(0, str(Path(__file__).resolve().parent))
import pcommon as P  # noqa: E402
import common as C  # noqa: E402
import clothes as WC  # noqa: E402  (warden/clothes.py: shell, radial, collar, lip, high, hull helpers)

OUT = Path(C.arg("--out"))
scene = bpy.context.scene
T0 = time.time()


def tick(msg):
    P.log("garments", f"{time.time() - T0:6.1f}s {msg}")


def link(o):
    scene.collection.objects.link(o)
    return o


def tag(o, mat, piece):
    o["hl_mat"] = mat
    o["hl_piece"] = piece
    return o


# ------------------------------------------------------------------ style tables (base-mesh metres, male-equivalent)
TOPS = {
    #                 hem    sleeve end  arm r   ease  torso ease  collar  clearance  neck drop (front)
    "donkey_jacket": dict(hem=0.795, cuff=0.952, arm_r=0.048, out=0.006, ease=0.014, collar=0.036, clear=0.0075, drop=0.045),
    "porter_jacket": dict(hem=0.805, cuff=0.950, arm_r=0.044, out=0.004, ease=0.009, collar=0.032, clear=0.0065, drop=0.045),
    "shirt_vest":    dict(hem=0.905, cuff=0.955, arm_r=0.039, out=0.004, ease=0.006, collar=0.030, clear=0.0055, drop=0.045),
    "blouse_cardigan": dict(hem=0.845, cuff=0.950, arm_r=0.040, out=0.004, ease=0.008, collar=0.026, clear=0.0060, drop=0.045),
    "shirt_cardigan": dict(hem=0.835, cuff=0.950, arm_r=0.042, out=0.005, ease=0.010, collar=0.030, clear=0.0060, drop=0.045),
    "housecoat":     dict(hem=0.905, cuff=0.935, arm_r=0.045, out=0.006, ease=0.012, collar=0.015, clear=0.0070, drop=0.040),
    "jumper":        dict(hem=0.860, cuff=0.950, arm_r=0.041, out=0.005, ease=0.009, collar=0.0, clear=0.0060, drop=0.030),
}
LEGS = {
    #               waist  hem    thigh r  knee r  hem r
    "trousers":      dict(waist=1.0, hem=0.075, thigh=0.084, knee=0.072, hem_r=0.070),
    "work_trousers": dict(waist=1.0, hem=0.155, thigh=0.088, knee=0.076, hem_r=0.076),
    "flares":        dict(waist=0.97, hem=0.05, thigh=0.078, knee=0.066, hem_r=0.105),
    "skirt":         dict(waist=0.985, hem=0.455, flare=0.055),
    "housecoat_skirt": dict(waist=0.975, hem=0.300, flare=0.075),
}
FEET = {
    #               top of the upper (base m)   padding   toe box lift
    "work_boots": dict(levels=[0.004, 0.012, 0.022, 0.034, 0.048, 0.064, 0.082, 0.10, 0.125, 0.15, 0.175, 0.20], pad=0.006, toe=0.006),
    "shoes":      dict(levels=[0.004, 0.012, 0.022, 0.034, 0.048, 0.060, 0.072], pad=0.004, toe=0.004),
    "slippers":   dict(levels=[0.004, 0.012, 0.022, 0.034, 0.046, 0.058], pad=0.009, toe=0.006),
}
# Collars (round 2): a stand up the neck from the neckline, folded over into a leaf that lies ON the garment (3.5 mm
# off it, never flared out into the air), open at the front by `open` (half-angle round the neck axis, radians) with
# the leaf `point` longer at its two front ends (shirt and blouse collar points). Base metres.
COLLARS = {
    #                  stand   fall   open   point  (fall: how far the leaf reaches down the garment below the neckline)
    "blouse_cardigan": dict(stand=0.018, fall=0.020, open=0.56, point=0.030),
    "shirt_cardigan":  dict(stand=0.022, fall=0.024, open=0.55, point=0.032),
    "shirt_vest":      dict(stand=0.024, fall=0.020, open=0.05, point=0.028),     # buttoned for the tie
    "porter_jacket":   dict(stand=0.027, fall=0.034, open=0.66, point=0.016),
    "donkey_jacket":   dict(stand=0.028, fall=0.046, open=0.72, point=0.018),
    "housecoat":       dict(stand=0.009, fall=0.026, open=0.42, point=0.004),
}
# an open neck (no tie at home): the shell is cut in a V below the throat and the skin shows in it (game_mesh keeps the
# body there); depth below the neckline and half-width at the top (base metres)
VNECK = {"blouse_cardigan": (0.046, 0.034), "shirt_cardigan": (0.040, 0.032)}
# round 3: the neckline rises at the sides to where the neck meets the shoulder (a level cut there ran far out along
# the sloping trapezius: a boat neck 30 cm wide, and the collar built on it covered the shoulders)
NECK_SIDE_LIFT = 0.026


def side_of_neck(x, y):
    """0 at the front and back of the neck, 1 at its sides (by the angle round the neck axis)."""
    return x * x / (x * x + (y - 0.005) ** 2 + 1e-9)


def neckline(o, drop):
    z = 1.382 + drop * C.smoothstep(-0.07, 0.07, o.y) + NECK_SIDE_LIFT * side_of_neck(o.x, o.y)
    v = VNECK.get(P.TOP)
    if v:
        depth, half = v
        z -= depth * max(0.0, 1.0 - abs(o.x) / half) * (1.0 - C.smoothstep(-0.075, -0.03, o.y))
    return z


# ------------------------------------------------------------------ top
def top(collider):
    S = TOPS[P.TOP]

    def keep(o):
        if C.is_arm(o):
            return C.arm_t(o)[0] < S["cuff"]
        return S["hem"] < o.z < neckline(o, S["drop"])

    def inflate(o, p, n):
        if C.is_arm(o):
            side = "L" if o.x >= 0 else "R"
            r0 = S["arm_r"]
            r_min = lambda u: r0 - 0.003 * u if u < 1 else r0 - 0.003 - 0.006 * (u - 1)
            rad = WC.radial(o, p, WC.arm_axis(side), r_min, lambda u: S["out"] + 0.003 * min(1.0, u) - 0.002 * max(0.0, u - 1.6))
            flat = C.place(C.unplace(p) + Vector(n) * (S["out"] + 0.001))
            return flat.lerp(rad, C.smoothstep(0.12, 0.32, C.arm_t(o)[0]))
        e = S["ease"]
        ease = e - 0.004 * C.smoothstep(1.2, 1.32, o.z) + 0.006 * C.smoothstep(1.15, 0.95, o.z)
        ease -= 0.6 * e * C.smoothstep(S["hem"] + 0.085, S["hem"] + 0.015, o.z)        # a hem band that sits closer
        if P.FEMALE:
            ease += 0.004 * C.smoothstep(1.3, 1.2, o.z) * C.smoothstep(1.05, 1.15, o.z)    # over the bust, not into it
        return C.place(C.unplace(p) + Vector(n) * ease)

    def snap(o):
        if C.is_arm(o):
            side = 1 if o.x >= 0 else -1
            e = Vector((C.J["elbow"][0] * side, C.J["elbow"][1], C.J["elbow"][2]))
            w = Vector((C.J["wrist"][0] * side, C.J["wrist"][1], C.J["wrist"][2]))
            nn = (w - e).normalized()
            c = e + (w - e) * ((S["cuff"] - 0.5) * 2 - 0.045)
            return o - nn * (o - c).dot(nn)
        if o.z < 1.1:
            return Vector((o.x, o.y, S["hem"]))
        return Vector((o.x, o.y, neckline(o, S["drop"])))

    o = WC.shell("GEO-Warden_top", keep, inflate, S["clear"], 30, collider, snap)
    WC.lip(o, 0.006, lambda q: q.z < 1.3)
    col = collar(o, collider) if P.TOP in COLLARS else None
    return tag(o, "cloth", "top"), col


def collar(shell, collider):
    """The collar as its own piece (`hl_piece` collar: baked on its own, so no ray from the shell under it ever hits it):
    a stand from the shell's neckline up the neck (it hugs the neck: 5 mm off it at the top), folded over into a leaf
    that comes back down over the stand and then lies on the garment (each row projected onto the shell, 3.5 mm off),
    open at the front, the leaf longer at its two front ends (the points). One surface, faces turned so the leaf -
    what is seen - faces out (URP lights a two-sided face by its own normal)."""
    from mathutils.bvhtree import BVHTree
    S = COLLARS[P.TOP]
    k = C.SCALE
    neck = C.joint("neck")
    me = shell.data
    bm = bmesh.new()
    bm.from_mesh(me)
    zf = C.place((0.0, -0.08, neckline(Vector((0.04, -0.08, 1.38)), TOPS[P.TOP]["drop"]))).z     # front neckline beside the V
    ring = [v.co.copy() for v in bm.verts if v.is_boundary and C.unplace(v.co).z > 1.3 and v.co.z > zf - 0.012]
    bm.free()
    bvh = BVHTree.FromPolygons([v.co for v in me.vertices], [list(p.vertices) for p in me.polygons])
    front = -math.pi / 2
    a0, a1 = front + S["open"], front - S["open"] + 2 * math.pi
    N = 38
    angs = [a0 + (a1 - a0) * i / (N - 1) for i in range(N)]
    rang = [math.atan2(p.y - neck.y, p.x - neck.x) for p in ring]
    rad_, zs = [], []
    for a in angs:
        near = sorted(range(len(ring)), key=lambda j: abs(math.remainder(rang[j] - a, 2 * math.pi)))[:3]
        rad_.append(sum(Vector((ring[j].x - neck.x, ring[j].y - neck.y, 0)).length for j in near) / 3)
        zs.append(sum(ring[j].z for j in near) / 3)
    for _ in range(3):
        rad_ = [rad_[0]] + [(rad_[i - 1] + 2 * rad_[i] + rad_[i + 1]) / 4 for i in range(1, N - 1)] + [rad_[-1]]
        zs = [zs[0]] + [(zs[i - 1] + 2 * zs[i] + zs[i + 1]) / 4 for i in range(1, N - 1)] + [zs[-1]]
    stand = S["stand"] * k
    # the neck's radius at the top of the stand, by angle (the stand leans in to 5 mm off it)
    cpts = [v.co for v in collider.data.vertices if Vector((v.co.x - neck.x, v.co.y - neck.y, 0)).length < 0.12]
    rneck = []
    for a, z0 in zip(angs, zs):
        near = [Vector((p.x - neck.x, p.y - neck.y, 0)).length for p in cpts
                if abs(p.z - (z0 + stand)) < 0.007 and abs(math.remainder(math.atan2(p.y - neck.y, p.x - neck.x) - a, 2 * math.pi)) < 0.2]
        rneck.append(min(near) if near else None)          # the neck itself (the innermost skin at that height),
        # not the trapezius further out at the same height (round 2 took the max: the stand stood off the neck)
    fill = [r for r in rneck if r is not None]
    rneck = [r if r is not None else (sum(fill) / len(fill) if fill else rad_[i] * 0.75) for i, r in enumerate(rneck)]
    for _ in range(3):
        rneck = [rneck[0]] + [(rneck[i - 1] + 2 * rneck[i] + rneck[i + 1]) / 4 for i in range(1, N - 1)] + [rneck[-1]]

    def stand_pt(i, t, out):
        a = angs[i]
        r = rad_[i] - 0.001 + (min(rneck[i] + 0.005, rad_[i]) - rad_[i] + 0.001) * t + out
        z = zs[i] - 0.006 + (stand + 0.006) * t
        return Vector((neck.x + r * math.cos(a), neck.y + r * math.sin(a), z))

    K = 5
    rows = []
    for t, out in ((0.0, 0.0), (0.5, 0.0), (1.0, 0.0)):                        # the stand
        rows.append([stand_pt(i, t, out) for i in range(N)])
    rows.append([stand_pt(i, 1.0, 0.0025) + Vector((0, 0, 0.0025)) for i in range(N)])   # the fold
    for t in (0.72, 0.36):                                                    # the leaf back down over the stand
        rows.append([stand_pt(i, t, 0.0038) for i in range(N)])
    # then down the garment: march from the neckline, projected onto the shell, 3.5 mm off it
    leaf = [[] for _ in range(K + 1)]
    for i in range(N):
        e = min(i, N - 1 - i) / (N - 1)                       # 0 at the two front ends, 0.5 at the back
        fall = (S["fall"] + S["point"] * (1.0 - C.smoothstep(0.0, 0.16, e))) * k
        a = angs[i]
        radial = Vector((math.cos(a), math.sin(a), 0.0))
        p = stand_pt(i, 0.0, 0.0) + radial * 0.002
        step = fall / K
        for j in range(K + 1):
            hit = bvh.find_nearest(p, 0.05)
            if hit[0] is not None:
                q, n = hit[0], hit[1].normalized()
                if n.dot(radial) < 0 and n.z < 0.95:
                    n = -n
                p = q + n * 0.005                 # round 3: 5 mm (the low shell poked through at 3.5)
            leaf[j].append(p.copy())
            if hit[0] is not None:
                down = Vector((0, 0, -1)) + radial * (0.35 + 0.25 * (1.0 - C.smoothstep(0.0, 0.16, e)))
                d = down - n * down.dot(n)
                p = p + d.normalized() * step
    rows += leaf
    bm = bmesh.new()
    vr = [[bm.verts.new(p) for p in row] for row in rows]
    # round 3: the stand is its own strip (its top row duplicated), so both it and the leaf can face OUT: on one
    # surface folded over, the stand faced the neck and URP (two-sided, lit by the face's own normal) drew its outside
    # - seen at the open front and between the leaf points - as dark holes
    STAND = 2
    stand_top = [bm.verts.new(v.co) for v in vr[STAND]]
    stand_faces, leaf_faces = [], []
    for j in range(len(vr) - 1):
        for i in range(N - 1):
            if j < STAND:
                a, b = vr[j], (stand_top if j + 1 == STAND else vr[j + 1])
                stand_faces.append(bm.faces.new((a[i], a[i + 1], b[i + 1], b[i])))
            else:
                leaf_faces.append(bm.faces.new((vr[j][i], vr[j][i + 1], vr[j + 1][i + 1], vr[j + 1][i])))
    bm.normal_update()

    def outward(f):
        c_ = f.calc_center_median()
        return f.normal.dot(Vector((c_.x - neck.x, c_.y - neck.y, 0)).normalized())
    if sum(outward(f) for f in stand_faces) < 0:
        bmesh.ops.reverse_faces(bm, faces=stand_faces)
    if sum(outward(f) for f in leaf_faces if any(v in vr[-2] for v in f.verts)) < 0:
        bmesh.ops.reverse_faces(bm, faces=leaf_faces)
    bm.normal_update()
    # leaf faces turned under (a fold in the march): facing against the garment they lie on
    flipped = 0
    for f in leaf_faces[(6 - STAND) * (N - 1):]:                # the rows lying on the garment
        hit = bvh.find_nearest(f.calc_center_median(), 0.03)
        if hit[0] is not None and f.normal.dot(f.calc_center_median() - hit[0]) < 0:
            flipped += 1
    cm = bpy.data.meshes.new("GEO-Warden_collar")
    bm.to_mesh(cm)
    bm.free()
    o = link(bpy.data.objects.new("GEO-Warden_collar", cm))
    for p in cm.polygons:
        p.use_smooth = True
    lc = np.array([v.co[:] for v in cm.vertices])
    rr = np.hypot(lc[:, 0] - neck.x, lc[:, 1] - neck.y)
    tick(f"collar: stand {S['stand'] * 1000:.0f} mm, open {math.degrees(S['open']):.0f} deg, {len(cm.polygons)} faces, "
         f"radius {rr.min() * 100:.1f}-{rr.max() * 100:.1f} cm round the neck, {np.ptp(lc[:, 0]) * 100:.1f} cm wide, "
         f"{np.ptp(lc[:, 2]) * 100:.1f} cm tall, {flipped} leaf faces turned under")
    return tag(o, "cloth", "collar")


# ------------------------------------------------------------------ trousers (the Warden's, per style)
def trousers(collider):
    S = LEGS[P.LEGS]
    leg = WC.LEG

    def keep(o):
        if C.is_arm(o):
            return False
        waist = S["waist"] + 0.012 * C.smoothstep(-0.05, 0.08, o.y)
        return S["hem"] < o.z < waist

    def inflate(o, p, n):
        if o.z < 0.86 and abs(o.x) > 0.01:
            side = "L" if o.x >= 0 else "R"
            r_min = lambda u: S["thigh"] - (S["thigh"] - S["knee"]) * u if u < 1 else S["knee"] + (S["hem_r"] - S["knee"]) * min(1.0, (u - 1) * 1.2)
            q = WC.radial(o, p, leg[side], r_min, lambda u: 0.010 + 0.004 * u)
            qo = C.unplace(q)
            if o.z < 0.8 and o.x * qo.x < 0.0005 and abs(o.x) < 0.06:
                qo.x = 0.0025 * (1 if o.x >= 0 else -1)
                q = C.place(qo)
            return q
        return C.place(C.unplace(p) + Vector(n) * 0.011)

    def snap(o):
        if o.z > 0.6:
            return Vector((o.x, o.y, S["waist"] + 0.012 * C.smoothstep(-0.05, 0.08, o.y)))
        return Vector((o.x, o.y, S["hem"]))

    o = WC.shell("GEO-Warden_legs", keep, inflate, 0.008, 10, collider, snap)
    WC.lip(o, 0.006, lambda q: True)
    return tag(o, "cloth", "legs")


# ------------------------------------------------------------------ skirts: an A-line loft round both legs
def skirt(collider):
    S = LEGS[P.LEGS]
    import masks as K
    pts = np.array([v.co[:] for v in collider.data.vertices])
    low = pts[:, 2] < C.place((0.1, 0.0, S["waist"] + 0.05)).z
    pts = pts[low]
    pts = pts[~K.is_arm(C.unplace_np(pts))]
    N = 56
    zs = list(np.linspace(S["waist"], S["hem"], 16))
    rings = []
    for k, zb in enumerate(zs):
        z = C.place((0.1, 0.0, zb)).z
        sl = [(p[0], p[1]) for p in pts[np.abs(pts[:, 2] - z) < 0.008]]
        h = WC.hull2d(sl)
        cx = sum(p[0] for p in h) / len(h)
        cy = sum(p[1] for p in h) / len(h)
        f = (S["waist"] - zb) / (S["waist"] - S["hem"])             # 0 at the waist, 1 at the hem
        ease = 0.006 + S["flare"] * C.smoothstep(0.08, 1.0, f) * C.SCALE
        ring = []
        for i in range(N):
            a = -math.pi / 2 + 2 * math.pi * i / N
            r = WC.ray_hull(h, (cx, cy), a) + ease
            ring.append(Vector((cx + r * math.cos(a), cy + r * math.sin(a) + 0.006 * f, z)))
        rings.append(ring)
    # hang: below the hips the cloth falls straight (no ring narrower than the one above it, within 4 mm)
    for k in range(1, len(rings)):
        if zs[k] < 0.86:
            for i in range(N):
                a, b = rings[k - 1][i], rings[k][i]
                cx, cy = sum(p.x for p in rings[k]) / N, sum(p.y for p in rings[k]) / N
                ra = Vector((a.x - cx, a.y - cy, 0)).length
                rb = Vector((b.x - cx, b.y - cy, 0)).length
                if rb < ra - 0.004:
                    d = Vector((b.x - cx, b.y - cy, 0)).normalized()
                    rings[k][i] = Vector((cx, cy, b.z)) + d * (ra - 0.004)
    bm = bmesh.new()
    vr = [[bm.verts.new(p) for p in ring] for ring in rings]
    for j in range(len(vr) - 1):
        for i in range(N):
            bm.faces.new((vr[j][i], vr[j][(i + 1) % N], vr[j + 1][(i + 1) % N], vr[j + 1][i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    # an open tube: make sure the faces look outward (away from the legs), not in
    bm.normal_update()
    out_ = sum((f.normal.x * (f.calc_center_median().x) + f.normal.y * (f.calc_center_median().y - cy)) for f in bm.faces)
    if out_ < 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
    me = bpy.data.meshes.new("GEO-Warden_legs")
    bm.to_mesh(me)
    bm.free()
    o = link(bpy.data.objects.new(me.name, me))
    for p in me.polygons:
        p.use_smooth = True
    WC.lip(o, 0.008, lambda q: q.z < 0.8)
    return tag(o, "cloth", "skirt")


# ------------------------------------------------------------------ footwear (the Warden's boot loft, per style)
def foot(side, src):
    S = FEET[P.FEET]
    k = 1 if side == "L" else -1
    verts = [v.co.copy() for v in src.data.vertices if v.co.x * k > 0.04 and C.unplace(v.co).z < 0.24]
    N = 28
    an, ball = Vector(C.joint("ankle", side)), Vector(C.joint("ball", side))
    fwd = ball - an
    fwd.z = 0
    fwd.normalize()
    base_ang = math.atan2(fwd.y, fwd.x)
    rings, centre0 = [], None
    for zb in S["levels"]:
        z = C.SOLE + zb * C.SCALE
        h = WC.hull2d([(p.x, p.y) for p in verts if abs(p.z - z) < 0.006])
        cx = sum(p[0] for p in h) / len(h)
        cy = sum(p[1] for p in h) / len(h)
        if centre0 is None:
            centre0 = (cx, cy)
        ring = []
        for i in range(N):
            a = base_ang + 2 * math.pi * i / N
            r = WC.ray_hull(h, (cx, cy), a)
            front = max(0.0, math.cos(2 * math.pi * i / N))
            r += S["pad"] + S["pad"] * front * (1 - C.smoothstep(0.05, 0.09, zb))
            ring.append(Vector((cx + r * math.cos(a), cy + r * math.sin(a), z)))
        rings.append(ring)
    for j, ring in enumerate(rings[:6]):
        for i, p in enumerate(ring):
            p.z += S["toe"] * max(0.0, math.cos(2 * math.pi * i / N)) * j / 5
    sole_top, sole_bot = [], []
    for p in rings[0]:
        dv = Vector((p.x - centre0[0], p.y - centre0[1], 0)).normalized()
        sole_top.append(Vector((p.x, p.y, 0)) + dv * 0.005 + Vector((0, 0, C.SOLE)))
        sole_bot.append(Vector((p.x, p.y, 0)) + dv * 0.004)
    all_rings = [sole_bot, sole_top] + rings
    bm = bmesh.new()
    vr = [[bm.verts.new(p) for p in ring] for ring in all_rings]
    for j in range(len(vr) - 1):
        for i in range(N):
            bm.faces.new((vr[j][i], vr[j][(i + 1) % N], vr[j + 1][(i + 1) % N], vr[j + 1][i]))
    bottom = bm.faces.new(list(reversed(vr[0])))
    bmesh.ops.triangulate(bm, faces=[bottom])
    if P.FEET != "work_boots":
        # a low shoe or slipper: the opening turns in (a collar lining), so nothing looks hollow from above
        top_edges = [e for e in bm.edges if e.is_boundary]
        ret = bmesh.ops.extrude_edge_only(bm, edges=top_edges)
        cx = sum(p.x for p in rings[-1]) / N
        cy = sum(p.y for p in rings[-1]) / N
        for v in [x for x in ret["geom"] if isinstance(x, bmesh.types.BMVert)]:
            d = Vector((v.co.x - cx, v.co.y - cy, 0))
            v.co -= d.normalized() * 0.004
            v.co.z -= 0.012
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(f"GEO-Warden_foot.{side}")
    bm.to_mesh(me)
    bm.free()
    o = link(bpy.data.objects.new(me.name, me))
    for p in me.polygons:
        p.use_smooth = True
    return tag(o, "boot", "feet")


# ------------------------------------------------------------------ the head: skull fit for caps, eyes for glasses
def head_frame(collider):
    """Skull centre and radius (least-squares sphere through the upper skull) in character space."""
    pts = np.array([v.co[:] for v in collider.data.vertices])
    o = C.unplace_np(pts) if False else None
    zc = C.place((0, 0, 1.62)).z
    m = pts[:, 2] > zc
    q = pts[m]
    A = np.c_[2 * q, np.ones(len(q))]
    sol = np.linalg.lstsq(A, (q ** 2).sum(1), rcond=None)[0]
    c = sol[:3]
    r = math.sqrt(sol[3] + c.dot(c))
    return Vector(c), r


def tube(path, radius, n=8, name="tube", closed=False):
    """A tube along a polyline (Vectors)."""
    bm = bmesh.new()
    rows = []
    for i, p in enumerate(path):
        t = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        a = t.orthogonal().normalized()
        b = t.cross(a)
        rows.append([bm.verts.new(p + (a * math.cos(2 * math.pi * k / n) + b * math.sin(2 * math.pi * k / n)) * radius) for k in range(n)])
    rng_ = range(len(rows)) if closed else range(len(rows) - 1)
    for i in rng_:
        r0, r1 = rows[i], rows[(i + 1) % len(rows)]
        for k in range(n):
            bm.faces.new((r0[k], r0[(k + 1) % n], r1[(k + 1) % n], r1[k]))
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = link(bpy.data.objects.new(name, me))
    for p in me.polygons:
        p.use_smooth = True
    return o


def join(objs, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    o = objs[0]
    o.name = o.data.name = name
    return o


def cap(collider, kind):
    """A flat cap (eight-panel tweed, a short stiff peak) or a porter's peaked cap (a round crown over a band, a
    black glossy peak, a badge at the front), shaped on the fitted skull and sitting level, a little forward."""
    c, r = head_frame(collider)
    brow_z = C.place((0, 0, 1.612)).z                       # the band sits just above the brows / over the ears' tops
    pts = np.array([v.co[:] for v in collider.data.vertices])
    # the head's outline at the band height (hull), so the band fits this head, not a circle
    band = [(p[0], p[1]) for p in pts if abs(p[2] - brow_z) < 0.006]
    h = WC.hull2d(band)
    cx = sum(p[0] for p in h) / len(h)
    cy = sum(p[1] for p in h) / len(h)
    N = 40
    bm = bmesh.new()
    rows = []
    from mathutils.bvhtree import BVHTree
    bvh = BVHTree.FromPolygons([v.co for v in collider.data.vertices], [list(p.vertices) for p in collider.data.polygons])
    top_z = float(pts[:, 2].max())

    def skull(d):
        hit = bvh.ray_cast(c + d * 0.3, -d, 0.4)
        return hit[0] if hit[0] is not None else c + d * r

    # the band runs round the head lower at the back (over the occiput) than at the front (mid-forehead)
    for j, t in enumerate(np.linspace(0.0, 1.0, 12)):
        row = []
        for i in range(N):
            a = 2 * math.pi * i / N
            front = max(0.0, -math.sin(a))
            back = max(0.0, math.sin(a))
            zb = brow_z + 0.006 * front - 0.030 * back
            e0 = math.asin(max(-0.99, min(0.99, (zb - c.z) / r)))
            el = e0 + (math.pi / 2 - e0) * t
            d = Vector((math.cos(a) * math.cos(el), math.sin(a) * math.cos(el), math.sin(el)))
            q = skull(d)
            if kind == "flat_cap":
                # round 3: a 1970s flat cap is soft and LOW. It hugs the skull (6 mm over the hair) with a little
                # fullness at the sides; at the front the top panel does not follow the forehead down: it runs in a
                # straight slope from the crown forward and down onto the peak, attached 2 cm out over it (round 2:
                # a tall flat-topped crown bulging 3 cm sideways over a peak hanging below it - a military cap)
                horiz = Vector((math.cos(a), math.sin(a), 0.0))
                bulge = C.smoothstep(0.1, 0.5, t) * (1 - 0.7 * C.smoothstep(0.7, 1.0, t))
                q = q + d * 0.006 + horiz * (0.010 * (1 - front)) * bulge
                f = front ** 1.5
                if f > 0.0:
                    hr_ = WC.ray_hull(h, (cx, cy), a)
                    att = Vector((cx + (hr_ + 0.026) * math.cos(a), cy + (hr_ + 0.026) * math.sin(a), brow_z + 0.010))
                    tip = Vector((c.x, c.y - 0.01, top_z + 0.007))
                    line = att.lerp(tip, t ** 0.9)
                    if (line - c).dot(d) > (q - c).dot(d):
                        q = q.lerp(line, f * (1 - C.smoothstep(0.75, 1.0, t)))
            else:
                # a porter's cap: a 40 mm band upright round the head, the crown flaring out to a wide flat top
                # (higher at the front), then the flat top in to the middle
                hr = WC.ray_hull(h, (cx, cy), a)
                prof = [(0.0, 0.005), (0.40, 0.005), (0.55, 0.018), (0.68, 0.030), (0.78, 0.033), (0.86, 0.022),
                        (0.93, 0.0), (1.0, -0.5)]
                ts_ = [pp[0] for pp in prof]
                out_ = float(np.interp(t, ts_, [pp[1] for pp in prof]))
                rise = float(np.interp(t, (0.0, 0.40, 0.55, 0.68, 0.78, 0.86, 1.0), (0.0, 0.040, 0.052, 0.064, 0.074, 0.080, 0.082)))
                rad = max(0.0, hr + out_ + 0.012 * front * C.smoothstep(0.5, 0.8, t))
                topz = brow_z + (rise + 0.012 * front * C.smoothstep(0.55, 0.85, t)) * C.SCALE
                if t > 0.75:
                    topz = max(topz, top_z + 0.012 + 0.012 * front)          # the flat top clears the skull
                q = Vector((cx + rad * math.cos(a), cy + rad * math.sin(a), topz))
            row.append(bm.verts.new(q))
        rows.append(row)
    for j in range(len(rows) - 1):
        for i in range(N):
            bm.faces.new((rows[j][i], rows[j][(i + 1) % N], rows[j + 1][(i + 1) % N], rows[j + 1][i]))
    last = rows[-1]
    centre = bm.verts.new((sum(v.co.x for v in last) / N, sum(v.co.y for v in last) / N, max(v.co.z for v in last)))
    for i in range(N):
        bm.faces.new((last[i], last[(i + 1) % N], centre))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("GEO-Warden_cap")
    bm.to_mesh(me)
    bm.free()
    crown = link(bpy.data.objects.new("GEO-Warden_cap", me))
    # the peak: a curved shell in front, from the band forward and down
    bm = bmesh.new()
    rows = []
    span = (math.radians(222), math.radians(318)) if kind == "flat_cap" else (math.radians(210), math.radians(330))
    depth = 0.036 if kind == "flat_cap" else 0.062                    # a flat cap's peak is short
    brow_z = brow_z + 0.006
    for j, t in enumerate(np.linspace(0, 1, 6)):
        row = []
        for i, a in enumerate(np.linspace(span[0], span[1], 13)):
            rr = WC.ray_hull(h, (cx, cy), a) + 0.006
            mid = math.sin(math.pi * i / 12)
            out = rr + depth * t * (0.55 + 0.45 * mid)
            z = brow_z + 0.001 - (0.010 if kind == "flat_cap" else 0.016) * t * t * mid - (0.006 if kind == "flat_cap" else 0.022) * t
            row.append(bm.verts.new((cx + out * math.cos(a), cy + out * math.sin(a), z)))
        rows.append(row)
    for j in range(len(rows) - 1):
        for i in range(12):
            bm.faces.new((rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i]))
    me = bpy.data.meshes.new("GEO-Warden_peak")
    bm.to_mesh(me)
    bm.free()
    peak = link(bpy.data.objects.new("GEO-Warden_peak", me))
    sol = peak.modifiers.new("t", "SOLIDIFY")
    sol.thickness = 0.004
    WC.apply_all(peak)
    o = join([crown, peak], "GEO-Warden_cap")
    for p in o.data.polygons:
        p.use_smooth = True
    scene["hl_cap"] = [float(cx), float(cy), float(brow_z), 1.0 if kind == "flat_cap" else 0.0]
    tick(f"{kind}: band at z {brow_z:.3f}")
    return tag(o, "cap", "cap")


def glasses(collider, thick):
    """Rims round each eye (a rounded rectangle 50 x 38 mm, 14 mm in front of the cornea), a bridge, temples back over
    the ears; lenses separately (M_<tag>_Lens). Character space."""
    eyes = [Vector(C.place(e)) for e in C.EYES]
    pts = np.array([v.co[:] for v in collider.data.vertices])
    parts = []
    lenses = []
    rim_r = 0.0011 if not thick else 0.0019
    for e in eyes:
        side = 1 if e.x > 0 else -1
        # the cornea's front: the most forward skin point near the eye (the lids), plus the gap
        near = pts[(np.abs(pts[:, 0] - e.x) < 0.015) & (np.abs(pts[:, 2] - e.z) < 0.012)]
        yf = float(near[:, 1].min()) - 0.012
        cxx = e.x + side * 0.003
        w, hh = 0.0225 * C.SCALE, 0.0170 * C.SCALE
        ring = []
        for i in range(32):
            a = 2 * math.pi * i / 32
            # a soft rectangle (superellipse), a little deeper at the outer-bottom corner
            ca, sa = math.cos(a), math.sin(a)
            x_ = w * np.sign(ca) * abs(ca) ** 0.75
            z_ = hh * np.sign(sa) * abs(sa) ** 0.75 - (0.002 if sa < 0 and ca * side > 0 else 0.0)
            ring.append(Vector((cxx + x_, yf + 0.004 * (x_ * side / w) ** 2, e.z + z_ - 0.0035)))
        parts.append(tube(ring, rim_r, 6, "rim", closed=True))
        # lens: a disc filling the rim
        bm = bmesh.new()
        c = bm.verts.new(Vector((cxx, yf - (0.002 if thick else 0.0007), e.z - 0.0035)))
        rv = [bm.verts.new(p) for p in ring]
        for i in range(32):
            bm.faces.new((c, rv[i], rv[(i + 1) % 32]))
        me = bpy.data.meshes.new("lens")
        bm.to_mesh(me)
        bm.free()
        lo = link(bpy.data.objects.new("lens", me))
        if thick:
            s = lo.modifiers.new("t", "SOLIDIFY")
            s.thickness = 0.0016
            WC.apply_all(lo)
        lenses.append(lo)
        # temple: from the rim's outer edge back to above the ear, then down behind it
        ear_ref = C.place((side * 0.068, -0.035, 1.588))
        ear_top = pts[np.linalg.norm(pts - np.array(ear_ref), axis=1) < 0.02]
        xs = float(np.abs(ear_top[:, 0]).max()) + 0.003 if len(ear_top) else abs(ear_ref.x) + 0.004
        hinge = Vector((cxx + side * (w + 0.002), yf + 0.004, e.z + hh * 0.5))
        q1, q2, q3 = C.place((side * 0.07, -0.03, 1.590)), C.place((side * 0.07, -0.005, 1.584)), C.place((side * 0.068, 0.008, 1.562))
        p1 = Vector((side * xs, q1.y, q1.z))
        p2 = Vector((side * (xs - 0.003), q2.y, q2.z))
        p3 = Vector((side * (xs - 0.007), q3.y, q3.z))
        path = [hinge.lerp(p1, t) for t in np.linspace(0, 1, 7)] + [p2, p3]
        parts.append(tube(path, 0.0010, 6, "temple"))
    # bridge
    l, r_ = eyes if eyes[0].x > 0 else eyes[::-1]
    yb = min(l.y, r_.y) - 0.018
    path = [Vector((l.x - 0.022 * C.SCALE, yb + 0.002, l.z + 0.002)), Vector((0, yb - 0.003, l.z + 0.006)),
            Vector((r_.x + 0.022 * C.SCALE, yb + 0.002, l.z + 0.002))]
    path = [path[0].lerp(path[1], t) for t in np.linspace(0, 1, 5)] + [path[1].lerp(path[2], t) for t in np.linspace(0, 1, 5)[1:]]
    parts.append(tube(path, 0.0014, 6, "bridge"))
    frame = join(parts, "GEO-Warden_glasses")
    lens = join(lenses, "GEO-Warden_lens")
    tick(f"glasses ({'thick' if thick else 'thin'} lenses)")
    return tag(frame, "metal", "glasses"), tag(lens, "lens", "lens")


def camera(collider):
    """A 35 mm SLR (body 140 x 90 x 50 mm, a 50 mm lens) hanging at the belly from a strap round the back of the neck."""
    chest = Vector(C.place((0.0, 0.0, 1.07)))
    pts = np.array([v.co[:] for v in collider.data.vertices])
    near = pts[(np.abs(pts[:, 2] - chest.z) < 0.02) & (np.abs(pts[:, 0]) < 0.03)]
    yf = float(near[:, 1].min()) - 0.045            # in front of the vest
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, yf - 0.005, chest.z))
    body = bpy.context.active_object
    body.scale = (0.14, 0.05, 0.09)
    bpy.ops.object.transform_apply(scale=True)
    bev = body.modifiers.new("b", "BEVEL")
    bev.width = 0.006
    bev.segments = 2
    WC.apply_all(body)
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=0.031, depth=0.055, location=(0.0, yf - 0.055, chest.z - 0.005),
                                        rotation=(math.pi / 2, 0, 0))
    lens = bpy.context.active_object
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, yf - 0.005, chest.z + 0.055))
    prism = bpy.context.active_object
    prism.scale = (0.05, 0.045, 0.03)
    bpy.ops.object.transform_apply(scale=True)
    # strap: from the lugs up over the chest, round the back of the neck
    neck = Vector(C.joint("neck"))
    path = []
    for side in (1, -1):
        lug = Vector((0.068 * side, yf + 0.004, chest.z + 0.03))
        up = []
        for t in np.linspace(0, 1, 9):
            zz = lug.z + (neck.z - 0.01 - lug.z) * t
            near = pts[(np.abs(pts[:, 2] - zz) < 0.01) & (np.abs(pts[:, 0] - side * (0.068 - 0.02 * t)) < 0.015)]
            yy = float(near[:, 1].min()) - 0.012 if len(near) else lug.y
            up.append(Vector((side * (0.068 - 0.018 * t), min(yy, lug.y + 0.02 * t), zz)))
        path.append(up)
    ring = []
    for i in range(13):
        a = math.pi * i / 12
        rr = 0.074
        ring.append(Vector((math.cos(a) * rr, neck.y + 0.012 + math.sin(a) * rr * 0.9, neck.z - 0.03 + 0.016 * math.sin(a))))
    strap_path = path[0] + ring[1:-1] + list(reversed(path[1]))
    strap = tube(strap_path, 0.004, 6, "strap")
    o = join([body, lens, prism, strap], "GEO-Warden_camera")
    tick("camera")
    return tag(o, "camera", "camera")


def watch(collider):
    """A watch on the left wrist: a band and a round face, 2 mm off the skin."""
    w = Vector(C.joint("wrist", "L"))
    el = Vector(C.joint("elbow", "L"))
    ax_ = (w - el).normalized()
    c = w - ax_ * 0.025
    pts = np.array([v.co[:] for v in collider.data.vertices])
    d = pts - np.array(c)
    along = d @ np.array(ax_)
    ring_pts = pts[np.abs(along) < 0.006]
    ring_pts = ring_pts[np.linalg.norm(ring_pts - np.array(c), axis=1) < 0.05]
    a_ = ax_.orthogonal().normalized()
    b_ = ax_.cross(a_)
    path = []
    for i in range(20):
        ang = 2 * math.pi * i / 20
        dirv = a_ * math.cos(ang) + b_ * math.sin(ang)
        proj = (ring_pts - np.array(c)) @ np.array(dirv)
        r = float(proj.max()) + 0.0025 if len(proj) else 0.028
        path.append(c + dirv * r)
    band = tube(path, 0.0035, 6, "band", closed=True)
    sc = band.scale
    # the face on the back of the wrist (the hand's back faces out: the side away from the body)
    out = Vector((1, 0, 0))
    best = max(path, key=lambda p: (p - c).dot(out))
    bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=0.015, depth=0.008, location=best + (best - c).normalized() * 0.002)
    face = bpy.context.active_object
    face.rotation_euler = (best - c).to_track_quat("Z", "Y").to_euler()
    bpy.ops.object.transform_apply(rotation=True)
    o = join([band, face], "GEO-Warden_watch")
    return tag(o, "metal", "watch")


def curlers(collider):
    """Plastic curlers set in tidy rows (Dorothy's wet set, round 2): a centre panel of rollers rolled back from the
    forehead to the crown (axes left-right), and on each side two columns rolled down (axes front-back), each
    roller 19 mm across and 46 mm long sitting ON the set hair (its axis 11 mm off the scalp), none overlapping
    another (centres at least 21 mm apart). Every vertex carries `hl_axial` (0 at the roller's middle, 1 at its ends):
    the material winds the hair round the middle and leaves the pink plastic showing at the ends, under a fine net."""
    c, r = head_frame(collider)
    from mathutils.bvhtree import BVHTree
    pts = [v.co for v in collider.data.vertices]
    polys = [list(p.vertices) for p in collider.data.polygons]
    bvh = BVHTree.FromPolygons(pts, polys)
    objs, axial, centres = [], [], []
    import masks as K
    R, L = 0.0095, 0.046

    def put(d, axis_kind):
        d = d.normalized()
        hit = bvh.ray_cast(c + d * 0.25, -d, 0.3)
        if hit[0] is None:
            return
        p, n = hit[0], hit[1]
        if float(K._hair_np(np.array([C.unplace(p)[:]]))[0]) < 0.75:
            return
        q = p + n * (R + 0.0015)
        if any((q - o_).length < 0.021 for o_ in centres):
            return
        axis = Vector((1, 0, 0)) if axis_kind == "across" else n.cross(Vector((0, 0, 1)))
        axis = (axis - n * axis.dot(n)).normalized()
        bpy.ops.mesh.primitive_cylinder_add(vertices=14, radius=R, depth=L, location=q)
        cyl = bpy.context.active_object
        cyl.rotation_euler = axis.to_track_quat("Z", "Y").to_euler()
        bpy.ops.object.transform_apply(rotation=True)
        me = cyl.data
        ax_ = np.array([abs(v.co.dot(axis)) / (L / 2) for v in me.vertices])      # local: the object sits at q
        a = me.attributes.new("hl_axial", "FLOAT", "POINT")
        a.data.foreach_set("value", np.clip(ax_, 0, 1).astype(np.float32))
        objs.append(cyl)
        centres.append(q)

    def dir_of(yaw, pitch):
        """yaw round the head from the front (+ = the person's left), pitch up from the horizontal."""
        return Vector((math.sin(yaw) * math.cos(pitch), -math.cos(yaw) * math.cos(pitch), math.sin(pitch)))
    for pitch in np.radians([34, 50, 66, 82, 98, 114, 130]):            # the centre panel, forehead to nape
        put(dir_of(0.0, pitch), "across")
    for side in (1, -1):                                               # each side: columns rolled down
        for yaw0, pitches in ((0.70, (22, 44)), (1.20, (10, 32, 54)), (1.80, (14, 36, 58)), (2.35, (24, 48))):
            for pitch in np.radians(pitches):
                put(dir_of(side * yaw0, pitch), "down")
    o = join(objs, "GEO-Warden_curlers")
    for p in o.data.polygons:
        p.use_smooth = True
    tick(f"curlers: {len(objs)}")
    return tag(o, "plastic", "curlers")


# ------------------------------------------------------------------ main
def high_of(o, kind, levels=2):
    h = WC.high(o, kind, levels)
    for g in o.vertex_groups:                       # the weights travel with the mesh; the names with the object
        if g.name not in h.vertex_groups:
            h.vertex_groups.new(name=g.name)
    h["hl_mat"] = o["hl_mat"]
    h["hl_piece"] = o["hl_piece"]
    return h


def plain_high(o, levels=1, solid=0.0):
    h = bpy.data.objects.new(o.name + "_high", o.data.copy())
    link(h)
    if levels:
        h.modifiers.new("sub", "SUBSURF").levels = levels
        WC.apply_all(h)
    if solid:
        s = h.modifiers.new("t", "SOLIDIFY")
        s.thickness = solid
        WC.apply_all(h)
    for p in h.data.polygons:
        p.use_smooth = True
    h["hl_mat"] = o["hl_mat"]
    h["hl_piece"] = o["hl_piece"]
    return h


def skirt_folds(h, hem_z):
    """Flutes hanging from the hips to the hem, deeper toward the hem; a few soft diagonal pulls at the hips."""
    me = h.data
    n = len(me.vertices)
    co = np.empty(n * 3)
    nr = np.empty(n * 3)
    me.vertices.foreach_get("co", co)
    me.vertices.foreach_get("normal", nr)
    co, nr = co.reshape(-1, 3), nr.reshape(-1, 3)
    o = C.unplace_np(co)
    ang = np.arctan2(o[:, 0], -(o[:, 1] - 0.0))
    f = np.clip((0.9 - o[:, 2]) / (0.9 - hem_z), 0, 1)
    nz = np.array([noise.noise(Vector(p * 6.0)) for p in o])
    d = 0.0035 * f ** 1.3 * np.sin(ang * 9 + 1.5 * nz) + 0.001 * np.sin(ang * 23 + 3 * nz) * f
    me.vertices.foreach_set("co", (co + nr * (d * C.SCALE)[:, None]).ravel())
    me.update()


def main():
    collider = WC.posed_copy("COL-Warden_body", level=1)
    collider.hide_render = True
    tick("collider")
    pieces = []
    t, col = top(collider)
    pieces.append(t)
    if col is not None:
        pieces.append(col)
    tick(f"top {P.TOP}")
    skirt_like = P.LEGS in ("skirt", "housecoat_skirt")
    lg = skirt(collider) if skirt_like else trousers(collider)
    tick(f"legs {P.LEGS}")
    # the top hangs over the legs' waist: keep the waistband inside it
    hem_top = TOPS[P.TOP]["hem"]
    sw = lg.modifiers.new("under", "SHRINKWRAP")
    sw.target = t
    sw.wrap_method = "NEAREST_SURFACEPOINT"
    sw.wrap_mode = "INSIDE"
    sw.offset = 0.004
    g = lg.vertex_groups.new(name="under")
    sw.vertex_group = g.name
    for v in lg.data.vertices:
        o = C.unplace(v.co)
        if o.z > hem_top - 0.02:
            g.add([v.index], C.smoothstep(hem_top - 0.02, hem_top + 0.04, o.z), "REPLACE")
    WC.apply_all(lg)
    pieces.append(lg)
    feet = [foot("L", collider), foot("R", collider)]
    pieces += feet
    tick(f"feet {P.FEET}")
    acc = []
    if "flat_cap" in P.ACC:
        acc.append(cap(collider, "flat_cap"))
    if "peaked_cap" in P.ACC:
        acc.append(cap(collider, "peaked_cap"))
    lens = None
    if "glasses" in P.ACC:
        fr, lens = glasses(collider, bool(P.ACC["glasses"].get("thick_lenses")))
        acc.append(fr)
    if "camera" in P.ACC:
        acc.append(camera(collider))
    if "watch" in P.ACC:
        acc.append(watch(collider))
    if "curlers" in P.ACC:
        acc.append(curlers(collider))
    # highs
    high_of(t, "jacket")
    if col is not None:
        plain_high(col, 2, 0.0)             # the bake source is the collar's own smooth surface (no folds, no thickness)
    if skirt_like:
        h = plain_high(lg, 2, 0.0)          # one surface: a shell's inner side turned the bake's flutes inside out
        skirt_folds(h, LEGS[P.LEGS]["hem"])
    else:
        high_of(lg, "trousers")
    for f in feet:
        high_of(f, None)
    for a in acc:
        plain_high(a, 0)                    # the bake source is the shape itself (a subdivided cap shrinks under its low)
    if lens is not None:
        lens["hl_piece"] = "lens"
    bpy.data.objects.remove(collider)
    for o in pieces + acc + ([lens] if lens else []):
        P.log("garments", f"{o.name}: {len(o.data.vertices)} verts, {sum(len(p.vertices) - 2 for p in o.data.polygons)} tris")
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
    P.log("garments", f"-> {OUT}")


if __name__ == "__main__":
    main()
