"""First-person hero arms, stage 1: source meshes, hand joints, rig and skin weights.

The game's Warden mesh is far too coarse to fill a phone screen, so the first-person arms are cut afresh from the
full-resolution CC0 base body (Blender Studio Human Base Meshes v1.4.1, GEO-body_male_realistic; provenance line
SRC_HumanBaseMeshes_Male), scaled to the Warden (common.SCALE, boot soles) and moved so his eye midpoint is the origin
(the camera; looking down -Y, +Z up):

  FP_low   the game mesh: forearms and hands at multires level 1 (the sculpt's shape, ~4x the base density)
  FP_high  the bake source: the same region at multires level 3 (knuckles, nails, finger pads)

Hand joints are measured on the mesh itself: a geodesic distance from the wrist splits the hand into five
fingers (persistence of its maxima), cross-section centroids give each finger's centre line, and standard phalanx
proportions place the joints along it. The rig (root, clavicle, upper_arm, forearm, hand, three bones per finger and
three for the thumb, per side) is skinned with Blender's heat weights on the closed level-1 body, then cut.

    blender -b --factory-startup -P blender/scripts/warden/fp_src.py -- --out blender/warden/fp_src.blend
"""
from __future__ import annotations

import heapq
import json
import sys
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import common as C  # noqa: E402
import masks as K  # noqa: E402

OUT = Path(C.arg("--out", str(C.ROOT / "blender/warden/fp_src.blend")))
T_LOW = 0.56          # keep the arm from here (arm_t: elbow 0.5, wrist 1.0) for weighting; trimmed later
FINGERS = ("index", "middle", "ring", "pinky")
# phalanx lengths as fractions of MCP -> tip (proximal, middle, distal incl. the pad); thumb: CMC -> tip
RATIO = {"index": (0.46, 0.28, 0.26), "middle": (0.47, 0.29, 0.24), "ring": (0.46, 0.29, 0.25),
         "pinky": (0.44, 0.28, 0.28), "thumb": (0.40, 0.32, 0.28)}
REGION = np.zeros(0, dtype=np.int32)     # per low vertex: the finger it is on past the web (thumb 1, index 2 .. pinky 5)
EYE = Vector((0.0, C.EYES[0][1] * C.SCALE, C.EYES[0][2] * C.SCALE + C.SOLE))


def to_cam(base):
    """(n, 3) base-mesh metres -> camera space (Warden scale, eye at the origin)."""
    return base * C.SCALE + np.array([0.0, 0.0, C.SOLE]) - np.array(EYE)


def load_body():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with bpy.data.libraries.load(str(C.BUNDLE), link=False) as (src, dst):
        dst.objects = [C.MALE]
    body = dst.objects[0]
    bpy.context.scene.collection.objects.link(body)
    body.location = (0, 0, 0)
    for m in [m for m in body.modifiers if m.type != "MULTIRES"]:
        body.modifiers.remove(m)
    return body


def applied(body, level, name):
    """A copy of the body with its multires sculpt applied at `level`."""
    o = body.copy()
    o.data = body.data.copy()
    o.name = o.data.name = name
    bpy.context.scene.collection.objects.link(o)
    mr = o.modifiers[0]
    mr.levels = mr.render_levels = level
    with bpy.context.temp_override(object=o, active_object=o):
        bpy.ops.object.modifier_apply(modifier=mr.name)
    return o


def co_of(me):
    a = np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get("co", a)
    return a.reshape(-1, 3)


def attr_vec(me, name):
    a = np.empty(len(me.vertices) * 3)
    me.attributes[name].data.foreach_get("vector", a)
    return a.reshape(-1, 3)


def keep_only(o, mask):
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not mask[v.index]], context="VERTS")
    bm.to_mesh(o.data)
    bm.free()


# ------------------------------------------------------------------ hand joints, measured on the mesh

def geodesic(n, edges, lengths, seeds, allowed):
    adj = [[] for _ in range(n)]
    for (a, b), L in zip(edges, lengths):
        if allowed[a] and allowed[b]:
            adj[a].append((b, L))
            adj[b].append((a, L))
    g = np.full(n, np.inf)
    h = []
    for s in seeds:
        g[s] = 0.0
        h.append((0.0, s))
    heapq.heapify(h)
    while h:
        d, v = heapq.heappop(h)
        if d > g[v]:
            continue
        for w, L in adj[v]:
            if d + L < g[w]:
                g[w] = d + L
                heapq.heappush(h, (d + L, w))
    return g, adj


def split_fingers(g, adj, allowed, persistence=0.02):
    """Union-find over vertices in decreasing geodesic distance: every branch that lives longer than `persistence`
    before merging into another is a finger. Returns [(tip vertex, region vertex list, merge distance)]."""
    order = [v for v in np.argsort(-g) if allowed[v] and np.isfinite(g[v])]
    parent, top, members, done = {}, {}, {}, []

    def find(v):
        while parent[v] != v:
            parent[v] = parent[parent[v]]
            v = parent[v]
        return v

    for v in order:
        parent[v], top[v], members[v] = v, v, [v]
        roots = {find(w) for w, _ in adj[v] if w in parent and w != v}
        for r in roots:
            a, b = find(v), r
            if a == b:
                continue
            la, lb = g[top[a]] - g[v], g[top[b]] - g[v]
            if la > persistence and lb > persistence:       # two real branches meet: both are complete here
                for x in (a, b):
                    if not any(t == top[x] for t, _, _ in done):
                        done.append((top[x], list(members[x]), g[v]))
            keep, drop = (a, b) if g[top[a]] >= g[top[b]] else (b, a)
            parent[drop] = keep
            members[keep].extend(members[drop])
    return done


def centre_line(co, g, region, g0, step=0.003, window=0.009):
    """Cross-section centroids of a finger from just past its web (g0) to its tip. A geodesic band cuts a finger
    obliquely (the back of the finger is longer than the front), so each centroid takes a band wider than the
    finger's thickness."""
    region = np.array(region)
    gr = g[region]
    pts = []
    lo = g0 + 0.002
    while lo + window < gr.max():
        m = (gr >= lo) & (gr < lo + window)
        if m.sum() >= 6:
            pts.append(co[region[m]].mean(axis=0))
        lo += step
    pts.append(co[region[int(np.argmax(gr))]])
    return [Vector(p) for p in pts]


def along(poly, dist):
    """The point `dist` along a polyline (extrapolating past either end)."""
    if dist <= 0:
        d = (poly[1] - poly[0]).normalized()
        return poly[0] + d * dist
    acc = 0.0
    for a, b in zip(poly, poly[1:]):
        L = (b - a).length
        if acc + L >= dist:
            return a + (b - a) * ((dist - acc) / L)
        acc += L
    d = (poly[-1] - poly[-2]).normalized()
    return poly[-1] + d * (dist - acc)


def polylen(poly):
    return sum((b - a).length for a, b in zip(poly, poly[1:]))


def hand_joints(low, side):
    """Joint positions (camera space) for one hand: wrist, and per finger the joint chain from MCP (thumb: CMC)
    to the tip. side +1 = his left (+X), -1 = his right."""
    me = low.data
    co = co_of(me)
    base = attr_vec(me, "hl_orig")
    t, _ = K.arm_t(base)
    mine = np.sign(base[:, 0]) == side
    allowed = mine & (t > 0.975) & K.is_arm(base)
    edges = np.empty(len(me.edges) * 2, dtype=np.int64)
    me.edges.foreach_get("vertices", edges)
    edges = edges.reshape(-1, 2)
    lengths = np.linalg.norm(co[edges[:, 0]] - co[edges[:, 1]], axis=1)
    seeds = np.where(allowed & (t < 0.99))[0]
    wrist = Vector(co[seeds].mean(axis=0))
    tips_mean = Vector(co[allowed].mean(axis=0))
    wrist += (tips_mean - wrist).normalized() * 0.006       # the pivot sits at the distal wrist crease
    g, adj = geodesic(len(co), edges, lengths, seeds, allowed)
    branches = split_fingers(g, adj, allowed)
    for b in branches:
        print(f"[fp_src]   branch tip {tuple(round(x, 3) for x in co[b[0]])} g {g[b[0]]:.3f} merge {b[2]:.3f} n {len(b[1])}")
    if len(branches) != 5:
        raise SystemExit(f"[fp_src] side {side}: found {len(branches)} finger branches, expected 5")
    tips = [Vector(co[b[0]]) for b in branches]
    thumb_guess = Vector(to_cam(np.array([[C.J["thumb_tip"][0] * side, C.J["thumb_tip"][1], C.J["thumb_tip"][2]]]))[0])
    ti = min(range(5), key=lambda i: (tips[i] - thumb_guess).length)
    rest = [i for i in range(5) if i != ti]
    rest.sort(key=lambda i: tips[i].y)                    # index is the most forward (-Y) with the palm to the thigh
    out = {"wrist": wrist}
    polys = {}
    for name, i in zip(("thumb",) + FINGERS, [ti] + rest):
        tipv, region, g0 = branches[i]
        REGION[np.array(region)] = (("thumb",) + FINGERS).index(name) + 1
        poly = centre_line(co, g, region, g0)
        polys[name] = poly
        vis = polylen(poly)
        p1, p2, p3 = RATIO[name]
        if name == "thumb":
            # the thumb's web is no landmark for its joints: its CMC and MCP come from the base mesh's measured
            # landmarks (common.J thumb0/thumb1), the IP from the centre line
            cmc = Vector(to_cam(np.array([[C.J["thumb0"][0] * side, C.J["thumb0"][1], C.J["thumb0"][2]]]))[0])
            mcp = Vector(to_cam(np.array([[C.J["thumb1"][0] * side, C.J["thumb1"][1], C.J["thumb1"][2]]]))[0])
            k = min(range(len(poly)), key=lambda i: (poly[i] - mcp).length)
            rest = poly[k:]
            ip = along(rest, 0.5 * polylen(rest))
            total = (mcp - cmc).length + polylen(rest)
            out[name] = [cmc, mcp, ip, poly[-1]]
        else:
            # the web lies about half way along the proximal phalanx (the knuckle is ~2 cm into the palm)
            total = vis / (1.0 - 0.5 * p1)
            back = total - vis
            out[name] = [along(poly, -back), along(poly, -back + p1 * total),
                         along(poly, -back + (p1 + p2) * total), poly[-1]]
        print(f"[fp_src] side {side:+.0f} {name}: length {total * 1000:.0f} mm, tip {tuple(round(x, 3) for x in poly[-1])}")
    # the knuckles form an arc: the middle finger's most distal, index and ring a little behind, the little finger
    # well behind. Index and pinky MCPs are re-placed on their centre lines where they cross the middle-ring knuckle
    # line, then set back (their own web heights are too uneven a landmark)
    m0, r0 = out["middle"][0], out["ring"][0]
    kl = (r0 - m0).normalized()
    for f, setback in (("index", 0.003), ("pinky", 0.007)):
        poly = polys[f]
        best = None
        for k in range(-60, 40):
            p = along(poly, k * 0.001)
            q = m0 + kl * (p - m0).dot(kl)
            if best is None or (p - q).length < best[0]:
                best = ((p - q).length, k * 0.001)
        start = best[1] - setback
        total = polylen(poly) - start
        p1, p2, _ = RATIO[f]
        out[f] = [along(poly, start), along(poly, start + p1 * total), along(poly, start + (p1 + p2) * total), poly[-1]]
        print(f"[fp_src] side {side:+.0f} {f}: re-placed on the knuckle arc, length {total * 1000:.0f} mm")
    # the hand's dorsal direction: fingers curl toward the palm, so the tips lie on the palm side of the knuckle plane
    across = out["pinky"][0] - out["index"][0]
    fwd = out["middle"][0] - wrist
    n = across.cross(fwd).normalized()
    tipside = sum(((out[f][3] - out[f][0]).dot(n) for f in FINGERS), 0.0)
    n = -n if tipside > 0 else n
    # the knuckles' depth: a metacarpal head sits ~40 % of the hand's thickness below the back of the hand (the
    # back-extrapolated centre lines wander toward the palm skin)
    from mathutils.bvhtree import BVHTree
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not allowed[v.index]], context="VERTS")
    tree = BVHTree.FromBMesh(bm)
    for f in FINGERS:
        p = out[f][0]
        top = tree.ray_cast(p + n * 0.04, -n, 0.06)[0]
        bot = tree.ray_cast(p - n * 0.04, n, 0.06)[0]
        if top is None or bot is None:
            print(f"[fp_src] side {side:+.0f} {f}: knuckle depth not measured")
            continue
        q = top + (bot - top) * 0.42
        print(f"[fp_src] side {side:+.0f} {f}: knuckle moved {(q - p).dot(n) * 1000:+.1f} mm toward the back "
              f"(hand {(top - bot).length * 1000:.0f} mm thick there)")
        out[f][0] = q
    bm.free()
    # the hand bone ends at the middle knuckle: re-derive the dorsal normal from the corrected knuckles
    across = out["pinky"][0] - out["index"][0]
    fwd = out["middle"][0] - wrist
    n2 = across.cross(fwd).normalized()
    out["dorsal"] = n2 if n2.dot(n) > 0 else -n2
    return out


# ------------------------------------------------------------------ rig

def build_rig(J):
    arm = bpy.data.armatures.new("SK_FPArms")
    rig = bpy.data.objects.new("SK_FPArms", arm)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    eb = arm.edit_bones
    root = eb.new("root")
    root.head, root.tail = Vector((0, 0, 0)), Vector((0, -0.1, 0))
    for s, side in (("L", 1.0), ("R", -1.0)):
        j = J[s]
        P = lambda n: Vector(to_cam(np.array([[C.J[n][0] * side, C.J[n][1], C.J[n][2]]]))[0])
        dorsal = j["dorsal"]

        def bone(name, head, tail, parent, roll_to=None, connect=False):
            b = eb.new(f"{name}.{s}")
            b.head, b.tail = head, tail
            b.parent = parent
            b.use_connect = connect
            if roll_to is not None:
                b.align_roll(roll_to)
            return b

        cl = bone("clavicle", P("clavicle"), P("shoulder"), root, Vector((0, -1, 0)))
        ua = bone("upper_arm", P("shoulder"), P("elbow"), cl, Vector((0, -1, 0)), True)
        fa = bone("forearm", P("elbow"), j["wrist"], ua, dorsal, True)
        hd = bone("hand", j["wrist"], j["middle"][0], fa, dorsal, True)
        for f in FINGERS + ("thumb",):
            pts = j[f]
            parent = hd
            for k in range(3):
                parent = bone(f"{f}_0{k + 1}", pts[k], pts[k + 1], parent, dorsal if f != "thumb" else None, k > 0)
        # the thumb flexes toward the little finger: its bones' Z (the nail side) points away from the palm centre
        palm_c = (j["index"][0] + j["pinky"][0]) * 0.5
        for k in range(3):
            b = eb[f"thumb_0{k + 1}.{s}"]
            d = (b.tail - b.head).normalized()
            toward = palm_c - (b.head + b.tail) * 0.5
            toward = (toward - d * toward.dot(d)).normalized()
            z = (dorsal - d * dorsal.dot(d)).normalized()
            b.align_roll((-toward * 0.6 + z * 0.4).normalized())
    bpy.ops.object.mode_set(mode="OBJECT")
    return rig


def _seg_param(P, a, b):
    """Distance from points P to segment a-b, and the (unclamped) parameter along it in metres."""
    ab = b - a
    L = np.linalg.norm(ab)
    u = (P - a) @ (ab / L)
    c = a + np.clip(u, 0, L)[:, None] * (ab / L)
    return np.linalg.norm(P - c, axis=1), u


def ss(e0, e1, x):
    return K.ss(e0, e1, x)


def skin_weights(low, J, tau=0.0015):
    """Weights from the joints, not from heat diffusion (which fails on this scan-dense mesh and smears the knuckles):
    each vertex belongs softly to its nearest 'owner' (a finger chain, the thumb chain, or the palm's four metacarpal
    lines), then blends between neighbouring bones of that owner across a narrow band at each joint (MCP +-8 mm,
    PIP +-4.5 mm, DIP +-3.5 mm; thumb CMC +-12 mm), and into the forearm across the wrist (-15..+10 mm)."""
    P = co_of(low.data)
    REG_LOW = np.zeros(len(P), dtype=np.int32)
    low.data.attributes["hl_finger"].data.foreach_get("value", REG_LOW)
    W = {}

    def add(name, w):
        W[name] = W.get(name, 0) + w

    for s, side in (("L", 1.0), ("R", -1.0)):
        j = {k: (np.array([np.array(p) for p in v]) if isinstance(v, list) else np.array(v)) for k, v in J[s].items()}
        mine = np.sign(P[:, 0]) == side
        wrist = j["wrist"]
        hand_dir = (j["middle"][0] - wrist) / np.linalg.norm(j["middle"][0] - wrist)
        sw = (P - wrist) @ hand_dir                                     # signed distance past the wrist
        w_fore = 1.0 - ss(-0.015, 0.010, sw)
        owners = {}
        for f in FINGERS:
            ch = j[f]
            ds, us = [], []
            for k in range(3):
                d, u = _seg_param(P, ch[k], ch[k + 1])
                ds.append(d)
            d0, u0 = _seg_param(P, ch[0] - (ch[1] - ch[0]) * 0.35, ch[0])   # a little into the palm too
            dmin = np.minimum.reduce(ds + [d0 + 0.004])
            owners[f] = dmin
        ch = j["thumb"]
        owners["thumb"] = np.minimum.reduce([_seg_param(P, ch[k], ch[k + 1])[0] for k in range(3)])
        owners["palm"] = np.minimum.reduce([_seg_param(P, wrist, j[f][0])[0] for f in FINGERS]) + 0.002
        names = list(owners)
        D = np.stack([owners[n] for n in names], axis=1)
        A = np.exp(-(D - D.min(axis=1, keepdims=True)) / tau)
        A /= A.sum(axis=1, keepdims=True)
        # past the webs a vertex belongs to its own finger only (fingers touch at rest: distance alone leaks)
        reg = REG_LOW
        for k, n in enumerate(("thumb",) + FINGERS):
            on = reg == k + 1
            A[on] = 0.0
            A[on, names.index(n)] = 1.0
        rest = 1.0 - w_fore
        add(f"forearm.{s}", np.where(mine, w_fore, 0.0))
        for i, n in enumerate(names):
            a = A[:, i] * rest * mine
            if n == "palm":
                add(f"hand.{s}", a)
                continue
            ch = j[n]
            # arc length along the chain from its first joint
            seglen = [np.linalg.norm(ch[k + 1] - ch[k]) for k in range(3)]
            best_d, arc = None, None
            for k in range(3):
                d, u = _seg_param(P, ch[k], ch[k + 1])
                uu = np.clip(u, -0.03 if k == 0 else 0.0, seglen[k] + (0.03 if k == 2 else 0.0)) + sum(seglen[:k])
                if best_d is None:
                    best_d, arc = d, uu
                else:
                    better = d < best_d
                    best_d, arc = np.where(better, d, best_d), np.where(better, uu, arc)
            s1, s2 = seglen[0], seglen[0] + seglen[1]
            b0 = 0.012 if n == "thumb" else 0.008
            ta = ss(-b0, b0, arc)
            tb = ss(s1 - 0.0045, s1 + 0.0045, arc)
            tc = ss(s2 - 0.0035, s2 + 0.0035, arc)
            add(f"hand.{s}", a * (1 - ta))
            add(f"{n}_01.{s}", a * ta * (1 - tb))
            add(f"{n}_02.{s}", a * ta * tb * (1 - tc))
            add(f"{n}_03.{s}", a * ta * tb * tc)
    names = list(W)
    M = np.stack([W[n] for n in names], axis=1)
    # two passes of neighbour smoothing (removes kinks where ownership switches), then the 4 largest, normalised
    me = low.data
    e = np.empty(len(me.edges) * 2, dtype=np.int64)
    me.edges.foreach_get("vertices", e)
    e = e.reshape(-1, 2)
    for _ in range(2):
        acc = M.copy()
        cnt = np.ones(len(M))
        np.add.at(acc, e[:, 0], M[e[:, 1]])
        np.add.at(acc, e[:, 1], M[e[:, 0]])
        np.add.at(cnt, e[:, 0], 1)
        np.add.at(cnt, e[:, 1], 1)
        M = 0.5 * M + 0.5 * acc / cnt[:, None]
    idx = np.argsort(-M, axis=1)[:, 4:]
    np.put_along_axis(M, idx, 0.0, axis=1)
    M[M < 0.01] = 0.0
    M /= np.maximum(M.sum(axis=1, keepdims=True), 1e-9)
    for i, n in enumerate(names):
        g = low.vertex_groups.new(name=n)
        nz = np.nonzero(M[:, i])[0]
        for v in nz:
            g.add([int(v)], float(M[v, i]), "REPLACE")
    print(f"[fp_src] weights: {len(names)} groups, max influences 4")


def clean_low(low):
    """Level 1 of the multires carries aliased fragments of the fine sculpt (feathered scratches on the back of the
    hand, faces up to 30 degrees apart). Taubin smoothing (lambda/mu, no shrinkage) takes out that noise and keeps
    the sculpt's forms; the bake carries the real detail."""
    me = low.data
    co = co_of(me)
    e = np.empty(len(me.edges) * 2, dtype=np.int64)
    me.edges.foreach_get("vertices", e)
    e = e.reshape(-1, 2)
    cnt = np.zeros(len(co))
    np.add.at(cnt, e[:, 0], 1)
    np.add.at(cnt, e[:, 1], 1)
    boundary = np.zeros(len(co), dtype=bool)
    bm = bmesh.new()
    bm.from_mesh(me)
    for v in bm.verts:
        boundary[v.index] = v.is_boundary
    bm.free()

    def lap(c):
        acc = np.zeros_like(c)
        np.add.at(acc, e[:, 0], c[e[:, 1]])
        np.add.at(acc, e[:, 1], c[e[:, 0]])
        return acc / np.maximum(cnt, 1)[:, None] - c

    for _ in range(25):
        for f in (0.5, -0.53):
            d = lap(co) * f
            d[boundary] = 0
            co = co + d
    me.vertices.foreach_set("co", co.ravel())
    me.update()


def main():
    body = load_body()
    low = applied(body, 1, "FP_low")
    high = applied(body, 3, "FP_high")
    bpy.data.objects.remove(body)
    for o in (low, high):
        base = co_of(o.data)
        a = o.data.attributes.new("hl_orig", "FLOAT_VECTOR", "POINT")
        a.data.foreach_set("vector", base.ravel())
        o.data.vertices.foreach_set("co", to_cam(base).ravel())
        o.data.update()
    REGION.resize(len(low.data.vertices), refcheck=False)
    REGION[:] = 0
    J = {"L": hand_joints(low, 1.0), "R": hand_joints(low, -1.0)}
    a = low.data.attributes.new("hl_finger", "INT", "POINT")
    a.data.foreach_set("value", REGION.astype(np.int32))
    rig = build_rig(J)
    for o in (low, high):
        base = attr_vec(o.data, "hl_orig")
        t, _ = K.arm_t(base)
        keep_only(o, K.is_arm(base) & (t > T_LOW))
    clean_low(low)
    skin_weights(low, J)
    low.parent = rig
    mod = low.modifiers.new("Armature", "ARMATURE")
    mod.object = rig
    high.parent = rig
    for p in list(low.data.polygons) + list(high.data.polygons):
        p.use_smooth = True
    joints = {s: {k: ([list(p) for p in v] if isinstance(v, list) else list(v)) for k, v in J[s].items()} for s in J}
    bpy.context.scene["fp_joints"] = json.dumps(joints)
    print(f"[fp_src] low {len(low.data.vertices)} verts / {sum(len(p.vertices) - 2 for p in low.data.polygons)} tris, "
          f"high {len(high.data.vertices)} verts")
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
    print(f"[fp_src] -> {OUT}")


main()
