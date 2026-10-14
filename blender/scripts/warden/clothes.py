"""The Warden, stage 2: a hospital porter's work uniform as real geometry over the body.

  - Jacket: long-sleeve zip work jacket, hip length, stand collar; a shell grown off the body (inflated round the
    limbs, smoothed so it drapes instead of showing anatomy, then pushed outside the skin with a clearance)
  - Trousers: straight-leg work trousers from the waist to over the boot tops, built the same way
  - Boots: ankle work boots lofted from convex slices of the foot (no toes), on a 2.5 cm rubber sole
Each garment is a *_low (game) and a *_high (subdivided, with fold displacement, for the normal bake).
Region tests use the base-mesh coordinates (common.unplace), so they are independent of the scale.

    blender -b blender/warden/warden_body.blend -P blender/scripts/warden/clothes.py -- --out blender/warden/warden_dressed.blend
"""
from __future__ import annotations

import math
import sys
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Vector, noise

sys.path.insert(0, str(Path(__file__).resolve().parent))
import common as C  # noqa: E402

OUT = Path(C.arg("--out"))
scene = bpy.context.scene
body = bpy.data.objects["GEO-Warden_body"]

LEG = {s: [Vector(C.J[n]) * 1 for n in ("hip", "knee", "ankle")] for s in "LR"}
for p in LEG["R"]:
    p.x = -p.x


def link(o):
    scene.collection.objects.link(o)
    return o


def posed_copy(name, level):
    mr = body.modifiers["Multires"]
    keep = mr.levels
    mr.levels = level
    deps = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(body.evaluated_get(deps))
    mr.levels = keep
    me.transform(body.matrix_world)
    return link(bpy.data.objects.new(name, me))


def apply_all(o):
    deps = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(deps))
    old = o.data
    o.modifiers.clear()
    o.data = me
    bpy.data.meshes.remove(old)


def seg_axis(o: Vector, pts):
    """Closest point on a polyline (base space) and the parameter along it (0..len(pts)-1)."""
    best = None
    for i in range(len(pts) - 1):
        a, b = pts[i], pts[i + 1]
        ab = b - a
        u = max(0.0, min(1.0, (o - a).dot(ab) / ab.length_squared))
        c = a + ab * u
        d = (o - c).length
        if best is None or d < best[0]:
            best = (d, c, i + u)
    return best


def arm_axis(side):
    k = 1 if side == "L" else -1
    return [Vector((C.J[n][0] * k, C.J[n][1], C.J[n][2])) for n in ("shoulder", "elbow", "wrist")]


# ------------------------------------------------------------------ shells

def shell(name, keep, inflate, clearance, smooth_iters, collider, snap):
    """Cut a region off the body, inflate it round the limb axes, smooth it and push it outside the skin."""
    o = posed_copy(name, level=1)
    bm = bmesh.new()
    bm.from_mesh(o.data)
    drop = [v for v in bm.verts if not keep(C.unplace(v.co))]
    bmesh.ops.delete(bm, geom=drop, context="VERTS")
    # drop little islands (stray toe or finger fragments)
    bm.verts.ensure_lookup_table()
    seen, islands = set(), []
    for v in bm.verts:
        if v in seen:
            continue
        stack, isl = [v], []
        seen.add(v)
        while stack:
            x = stack.pop()
            isl.append(x)
            for e in x.link_edges:
                y = e.other_vert(x)
                if y not in seen:
                    seen.add(y)
                    stack.append(y)
        islands.append(isl)
    big = max(len(i) for i in islands)
    bmesh.ops.delete(bm, geom=[v for i in islands if len(i) < big * 0.05 for v in i], context="VERTS")
    # clean, straight hems: open-edge vertices are projected onto the garment's cut surfaces
    bnd = [v for v in bm.verts if v.is_boundary]
    nbr = {v: [e.other_vert(v) for e in v.link_edges if e.is_boundary] for v in bnd}
    for _ in range(12):        # relax along each hem loop (no zigzag), then back onto the cut surface
        new = {v: (v.co * 0.5 + sum((u.co for u in nbr[v]), Vector()) * (0.5 / len(nbr[v]))) if nbr[v] else v.co for v in bnd}
        for v in bnd:
            v.co = C.place(snap(C.unplace(new[v])))
    bm.normal_update()
    for v in bm.verts:
        o_ = C.unplace(v.co)
        v.co = inflate(o_, v.co, v.normal)
    print(f"[warden/clothes] {name}: {len(bm.verts)} verts inflated", flush=True)
    bm.to_mesh(o.data)
    bm.free()
    pin = o.vertex_groups.new(name="smooth")
    pin.add(list(range(len(o.data.vertices))), 1.0, "REPLACE")
    for it in range(4):        # drape and clear alternately: the cloth bridges hollows and never kinks over the skin
        sm = o.modifiers.new("drape", "LAPLACIANSMOOTH")
        sm.iterations = smooth_iters if it == 0 else 6
        sm.lambda_factor = 1.2
        sm.lambda_border = 0.0
        sm.use_volume_preserve = True
        sw = o.modifiers.new("clear", "SHRINKWRAP")
        sw.target = collider
        sw.wrap_method = "NEAREST_SURFACEPOINT"
        sw.wrap_mode = "OUTSIDE"
        sw.offset = clearance
        apply_all(o)
    for p in o.data.polygons:
        p.use_smooth = True
    return o


def radial(o_, p, axis_pts, r_min, out_k):
    """Push a vertex away from a limb axis to at least r_min (base metres); returns a world-space position."""
    d, c, u = seg_axis(o_, axis_pts)
    r = r_min(u)
    if d < 1e-6:
        return p
    rad = (o_ - c) / d
    target = max(d + out_k(u), r)
    return C.place(c + rad * target)


def jacket(collider):
    def keep(o):
        if C.is_arm(o):
            return C.arm_t(o)[0] < 0.955
        neck = 1.382 + 0.045 * C.smoothstep(-0.07, 0.07, o.y)
        return 0.815 < o.z < neck

    def inflate(o, p, n):
        if C.is_arm(o):
            side = "L" if o.x >= 0 else "R"
            r_min = lambda u: 0.044 - 0.003 * u if u < 1 else 0.041 - 0.006 * (u - 1)   # canvas sleeve, not a puffer
            rad = radial(o, p, arm_axis(side), r_min, lambda u: 0.005 + 0.003 * min(1.0, u) - 0.002 * max(0.0, u - 1.6))
            flat = C.place(C.unplace(p) + Vector(n) * 0.006)
            return flat.lerp(rad, C.smoothstep(0.12, 0.32, C.arm_t(o)[0]))     # no step at the armhole
        # torso: loose, hangs straight from the chest; more ease at the belly and back
        ease = 0.010 - 0.004 * C.smoothstep(1.2, 1.32, o.z) + 0.006 * C.smoothstep(1.15, 0.95, o.z) - 0.007 * C.smoothstep(0.9, 0.83, o.z)   # snug hem band
        return C.place(C.unplace(p) + Vector(n) * ease)

    def snap(o):
        if C.is_arm(o):
            side = 1 if o.x >= 0 else -1
            e = Vector((C.J["elbow"][0] * side, C.J["elbow"][1], C.J["elbow"][2]))
            w = Vector((C.J["wrist"][0] * side, C.J["wrist"][1], C.J["wrist"][2]))
            n = (w - e).normalized()
            c = e + (w - e) * 0.91
            return o - n * (o - c).dot(n)
        if o.z < 1.0:
            return Vector((o.x, o.y, 0.815))
        return Vector((o.x, o.y, 1.382 + 0.045 * C.smoothstep(-0.07, 0.07, o.y)))

    return shell("GEO-Warden_jacket", keep, inflate, 0.0065, 30, collider, snap)


def trousers(collider):
    def keep(o):
        if C.is_arm(o):
            return False
        waist = 1.0 + 0.012 * C.smoothstep(-0.05, 0.08, o.y)
        return 0.155 < o.z < waist

    def inflate(o, p, n):
        if o.z < 0.86 and abs(o.x) > 0.01:
            side = "L" if o.x >= 0 else "R"
            # straight leg: 9 cm round the thigh, 7.5 cm at the knee, 7.6 cm hem (a 48 cm work-trouser hem)
            r_min = lambda u: 0.088 - 0.012 * u if u < 1 else 0.076
            q = radial(o, p, LEG[side], r_min, lambda u: 0.012 + 0.004 * u)
            qo = C.unplace(q)
            if o.z < 0.8 and o.x * qo.x < 0.0005 and abs(o.x) < 0.06:     # the inner legs never cross the midline
                qo.x = 0.0025 * (1 if o.x >= 0 else -1)
                q = C.place(qo)
            return q
        return C.place(C.unplace(p) + Vector(n) * 0.012)

    def snap(o):
        if o.z > 0.6:
            return Vector((o.x, o.y, 1.0 + 0.012 * C.smoothstep(-0.05, 0.08, o.y)))
        return Vector((o.x, o.y, 0.155))

    return shell("GEO-Warden_trousers", keep, inflate, 0.008, 10, collider, snap)


# ------------------------------------------------------------------ boots

def hull2d(pts):
    pts = sorted(set((round(p[0], 5), round(p[1], 5)) for p in pts))
    if len(pts) < 3:
        return pts

    def cross(o, a, b):
        return (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0])
    lo, up = [], []
    for p in pts:
        while len(lo) >= 2 and cross(lo[-2], lo[-1], p) <= 0:
            lo.pop()
        lo.append(p)
    for p in reversed(pts):
        while len(up) >= 2 and cross(up[-2], up[-1], p) <= 0:
            up.pop()
        up.append(p)
    return lo[:-1] + up[:-1]


def ray_hull(hull, c, ang):
    """Distance from c to the convex polygon along direction ang."""
    d = (math.cos(ang), math.sin(ang))
    best = 0.0
    for i in range(len(hull)):
        a, b = hull[i], hull[(i + 1) % len(hull)]
        ex, ey = b[0] - a[0], b[1] - a[1]
        den = d[0] * ey - d[1] * ex
        if abs(den) < 1e-12:
            continue
        t = ((a[0] - c[0]) * ey - (a[1] - c[1]) * ex) / den
        s = ((a[0] - c[0]) * d[1] - (a[1] - c[1]) * d[0]) / den
        if t > 0 and -1e-6 <= s <= 1 + 1e-6:
            best = max(best, t)
    return best


def boot(side, src):
    """Rings of a lofted boot (world space). The foot's slices are hulled (toes vanish into a toe box)."""
    k = 1 if side == "L" else -1
    verts = [v.co.copy() for v in src.data.vertices if v.co.x * k > 0.04 and C.unplace(v.co).z < 0.24]
    N = 28
    an = Vector(C.joint("ankle", side))
    ball = Vector(C.joint("ball", side))
    # along the foot axis: angles measured in the foot's own frame so rings line up
    fwd = (ball - an)
    fwd.z = 0
    fwd.normalize()
    base_ang = math.atan2(fwd.y, fwd.x)
    rings = []
    levels = [0.004, 0.012, 0.022, 0.034, 0.048, 0.064, 0.082, 0.10, 0.125, 0.15, 0.175, 0.20]
    centre0 = None
    for zb in levels:
        z = C.SOLE + zb * C.SCALE
        sl = [(p.x, p.y) for p in verts if abs(p.z - z) < 0.006]
        h = hull2d(sl)
        if len(h) < 3:
            raise RuntimeError(f"boot {side}: empty slice at {zb}")
        cx = sum(p[0] for p in h) / len(h)
        cy = sum(p[1] for p in h) / len(h)
        if centre0 is None:
            centre0 = (cx, cy)
        # leather: thicker over the toes, snug at the ankle; a little heel counter
        ring = []
        for i in range(N):
            a = base_ang + 2 * math.pi * i / N
            r = ray_hull(h, (cx, cy), a)
            front = max(0.0, math.cos(2 * math.pi * i / N))
            r += 0.006 + 0.006 * front * (1 - C.smoothstep(0.05, 0.09, zb))
            ring.append(Vector((cx + r * math.cos(a), cy + r * math.sin(a), z)))
        rings.append(ring)
    # toe box: the top of the toes is too flat on a bare foot; lift the front of the low rings
    for j, ring in enumerate(rings[:6]):
        for i, p in enumerate(ring):
            front = max(0.0, math.cos(2 * math.pi * i / N))
            p.z += 0.006 * front * j / 5
    # sole: a welt ring and a flat rubber sole, a little wider than the upper
    sole_top, sole_bot = [], []
    for i, p in enumerate(rings[0]):
        cx, cy = centre0
        dv = Vector((p.x - cx, p.y - cy, 0))
        dvn = dv.normalized()
        sole_top.append(Vector((p.x, p.y, 0)) + dvn * 0.005 + Vector((0, 0, C.SOLE)))
        sole_bot.append(Vector((p.x, p.y, 0)) + dvn * 0.004 + Vector((0, 0, 0.0)))
    all_rings = [sole_bot, sole_top] + rings
    bm = bmesh.new()
    vr = [[bm.verts.new(p) for p in ring] for ring in all_rings]
    for j in range(len(vr) - 1):
        for i in range(N):
            bm.faces.new((vr[j][i], vr[j][(i + 1) % N], vr[j + 1][(i + 1) % N], vr[j + 1][i]))
    bottom = bm.faces.new(list(reversed(vr[0])))
    bmesh.ops.triangulate(bm, faces=[bottom])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(f"GEO-Warden_boot.{side}")
    bm.to_mesh(me)
    bm.free()
    o = link(bpy.data.objects.new(me.name, me))
    for p in me.polygons:
        p.use_smooth = True
    return o


# ------------------------------------------------------------------ hem lips and collar

def lip(o, depth, select):
    """Turn the open edges in by `depth` (a hem allowance): the edge reads as cloth with thickness."""
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bm.normal_update()
    edges = [e for e in bm.edges if e.is_boundary and select(C.unplace((e.verts[0].co + e.verts[1].co) / 2))]
    if edges:
        normal = {v: v.normal.copy() for e in edges for v in e.verts}
        ret = bmesh.ops.extrude_edge_only(bm, edges=edges)
        for v in [x for x in ret["geom"] if isinstance(x, bmesh.types.BMVert)]:
            src = next((e.other_vert(v) for e in v.link_edges if e.other_vert(v) in normal), None)
            if src is not None:
                v.co -= normal[src] * depth
    bm.to_mesh(o.data)
    bm.free()


def collar(o, height, collider):
    """A turned-down shirt collar as its own clean ring: a 2.5 cm stand up the neck from the (resampled, smoothed)
    neckline, folded over into a 4 cm outer leaf that lies on the shoulders; 4 mm thick at the fold."""
    me = o.data
    bm = bmesh.new()
    bm.from_mesh(me)
    ring = [v.co.copy() for v in bm.verts if v.is_boundary and C.unplace(v.co).z > 1.3]
    bm.free()
    neck = C.joint("neck")
    N = 48
    # radius of the neckline by angle round the neck axis, smoothed
    ang = [math.atan2(p.y - neck.y, p.x - neck.x) for p in ring]
    rad_, zs = [], []
    for i in range(N):
        a = -math.pi + 2 * math.pi * i / N
        near = sorted(range(len(ring)), key=lambda j: abs(math.remainder(ang[j] - a, 2 * math.pi)))[:3]
        rad_.append(sum(Vector((ring[j].x - neck.x, ring[j].y - neck.y, 0)).length for j in near) / 3)
        zs.append(sum(ring[j].z for j in near) / 3)
    for _ in range(4):
        rad_ = [(rad_[i - 1] + 2 * rad_[i] + rad_[(i + 1) % N]) / 4 for i in range(N)]
        zs = [(zs[i - 1] + 2 * zs[i] + zs[(i + 1) % N]) / 4 for i in range(N)]
    # the neck's own radius (by angle) at the top of the stand, so the stand leans in and hugs the neck
    top_z = sum(zs) / N + height
    neck_pts = [v.co for v in collider.data.vertices if abs(v.co.z - top_z) < 0.008
                and Vector((v.co.x - neck.x, v.co.y - neck.y, 0)).length < 0.12]
    rneck = []
    for i in range(N):
        a = -math.pi + 2 * math.pi * i / N
        near = [Vector((p.x - neck.x, p.y - neck.y, 0)).length for p in neck_pts
                if abs(math.remainder(math.atan2(p.y - neck.y, p.x - neck.x) - a, 2 * math.pi)) < 0.2]
        rneck.append(max(near) if near else rad_[i] * 0.7)
    for _ in range(3):
        rneck = [(rneck[i - 1] + 2 * rneck[i] + rneck[(i + 1) % N]) / 4 for i in range(N)]

    def at(i, t, out):
        """A point on the stand line (t=0 neckline, 1 top), pushed `out` metres away from the neck."""
        r = rad_[i] + (rneck[i] + 0.009 - rad_[i]) * t + out
        return r, zs[i] - 0.006 + (height + 0.006) * t

    profile = [(0.0, 0.0), (0.5, 0.0), (1.0, 0.0), (1.06, 0.003), (1.04, 0.008),     # stand, then over the fold
               (0.72, 0.010), (0.45, 0.012), (0.2, 0.014), (0.06, 0.017)]              # the leaf lies down outside
    bm = bmesh.new()
    rows = []
    for t, out in profile:
        row = []
        for i in range(N):
            a = -math.pi + 2 * math.pi * i / N
            r, z = at(i, t, out)
            row.append(bm.verts.new((neck.x + r * math.cos(a), neck.y + r * math.sin(a), z)))
        rows.append(row)
    for j in range(len(rows) - 1):
        for i in range(N):
            bm.faces.new((rows[j][i], rows[j][(i + 1) % N], rows[j + 1][(i + 1) % N], rows[j + 1][i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    cm = bpy.data.meshes.new("collar")
    bm.to_mesh(cm)
    bm.free()
    col = link(bpy.data.objects.new("collar", cm))
    bpy.ops.object.select_all(action="DESELECT")
    col.select_set(True)
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.join()


# ------------------------------------------------------------------ high versions: subdivided, with folds

def fold_field(kind, o, n):
    """Displacement (metres, along the normal) for cloth folds at a base-space point o."""
    nz = noise.noise(o * 9.0)
    br = max(0.0, min(1.0, 0.5 + 1.4 * noise.noise(o * 7.0 + Vector((3.1, 1.7, 0.4)))))   # folds come and go
    d = 0.0018 * noise.noise(o * 3.0) + 0.0008 * noise.noise(o * 22.0)
    if kind == "trousers":
        if o.z < 0.36:                              # bunching over the boots
            m = 1 - C.smoothstep(0.25, 0.36, o.z)
            d += 0.003 * br * m * math.sin(o.z / 0.045 * 2 * math.pi + 2.5 * nz + 1.5 * o.x / 0.05)
        if 0.40 < o.z < 0.58:                       # behind the knee
            side = 1 if o.x >= 0 else -1
            ky = C.J["knee"][1]
            back = C.smoothstep(ky, ky + 0.05, o.y)
            m = C.smoothstep(0.40, 0.45, o.z) * (1 - C.smoothstep(0.53, 0.58, o.z))
            d += 0.003 * br * back * m * math.sin(o.z / 0.022 * 2 * math.pi + 2 * nz)
            front = 1 - C.smoothstep(ky - 0.06, ky - 0.02, o.y)
            d += 0.0018 * br * front * m * math.sin(o.z / 0.03 * 2 * math.pi + 1.7 * nz + side)
        if 0.64 < o.z < 0.86 and abs(o.x) < 0.13:   # crotch: diagonal pulls toward the thighs
            m = C.smoothstep(0.64, 0.7, o.z) * (1 - C.smoothstep(0.8, 0.86, o.z)) * (1 - C.smoothstep(0.06, 0.13, abs(o.x)))
            d += 0.003 * br * m * math.sin((o.z - 1.2 * abs(o.x)) / 0.025 * 2 * math.pi + nz)
    else:
        if C.is_arm(o):
            t, _ = C.arm_t(o)
            m = C.smoothstep(0.42, 0.5, t) * (1 - C.smoothstep(0.58, 0.66, t))           # elbow
            d += 0.003 * br * m * math.sin(t / 0.035 * 2 * math.pi + 2 * nz)
            m = C.smoothstep(0.8, 0.88, t)                                                 # sleeve bunching at the cuff
            d += 0.003 * br * m * math.sin(t / 0.05 * 2 * math.pi + 2.5 * nz + 4 * o.y)
            m = 1 - C.smoothstep(0.12, 0.25, t)                                            # armpit
            d += 0.0025 * br * m * math.sin(math.atan2(o.y, o.z - 1.3) * 7 + 2 * nz)
        else:
            m = C.smoothstep(0.82, 0.86, o.z) * (1 - C.smoothstep(0.92, 1.0, o.z))         # gathered above the hem
            d += 0.0025 * br * m * math.sin(o.z / 0.04 * 2 * math.pi + 3 * nz)
            back = C.smoothstep(0.02, 0.07, o.y) * C.smoothstep(1.0, 1.1, o.z) * (1 - C.smoothstep(1.25, 1.32, o.z))
            d += 0.0025 * br * back * math.sin(o.x / 0.045 * 2 * math.pi + 2 * nz)                  # back: vertical drape
            side = C.smoothstep(0.1, 0.16, abs(o.x)) * C.smoothstep(1.05, 1.12, o.z) * (1 - C.smoothstep(1.2, 1.28, o.z))
            d += 0.0025 * br * side * math.sin((o.z + 0.6 * o.y) / 0.03 * 2 * math.pi + nz)        # under the arms
    return d


def high(o, kind, levels=2):
    h = bpy.data.objects.new(o.name + "_high", o.data.copy())
    link(h)
    h.modifiers.new("sub", "SUBSURF").levels = levels
    apply_all(h)
    me = h.data
    me.update()
    if kind:
        n = len(me.vertices)
        co = np.empty(n * 3)
        nr = np.empty(n * 3)
        me.vertices.foreach_get("co", co)
        me.vertices.foreach_get("normal", nr)        # read once: touching v.co dirties the normals (O(n^2))
        co, nr = co.reshape(-1, 3), nr.reshape(-1, 3)
        d = np.array([fold_field(kind, C.unplace(Vector(p)), None) for p in co]) * C.SCALE
        me.vertices.foreach_set("co", (co + nr * d[:, None]).ravel())
        me.update()
    sol = h.modifiers.new("thick", "SOLIDIFY")
    sol.thickness = 0.0025
    sol.offset = -1.0
    apply_all(h)
    for p in h.data.polygons:
        p.use_smooth = True
    return h


import time
T0 = time.time()


def tick(msg):
    print(f"[warden/clothes] {time.time() - T0:6.1f}s {msg}", flush=True)


def main():
    collider = posed_copy("COL-Warden_body", level=1)
    collider.hide_render = True
    tick("collider")
    jk = jacket(collider)
    tick("jacket")
    tr = trousers(collider)
    tick("trousers")
    collar(jk, 0.03, collider)
    lip(jk, 0.006, lambda o: o.z < 1.3)
    lip(tr, 0.006, lambda o: True)
    boots = [boot("L", collider), boot("R", collider)]
    tick("boots")
    # the jacket hangs over the trousers: keep the trousers inside it at the waist
    sw = tr.modifiers.new("under", "SHRINKWRAP")
    sw.target = jk
    sw.wrap_method = "NEAREST_SURFACEPOINT"
    sw.wrap_mode = "INSIDE"
    sw.offset = 0.004
    sw.vertex_group = tr.vertex_groups.new(name="under").name
    g = tr.vertex_groups["under"]
    for v in tr.data.vertices:
        o = C.unplace(v.co)
        if o.z > 0.8:
            g.add([v.index], C.smoothstep(0.8, 0.86, o.z), "REPLACE")
    apply_all(tr)
    for o, kind in ((jk, "jacket"), (tr, "trousers")):
        high(o, kind)
        tick("high " + kind)
    for b in boots:
        high(b, None, levels=2)
    bpy.data.objects.remove(collider)
    for o in (jk, tr, *boots):
        print(f"[warden/clothes] {o.name}: {len(o.data.vertices)} verts, {sum(len(p.vertices) - 2 for p in o.data.polygons)} tris")
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
    print(f"[warden/clothes] -> {OUT}")


if __name__ == "__main__":
    main()
