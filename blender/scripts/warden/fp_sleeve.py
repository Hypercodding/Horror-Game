"""First-person hero arms: the jacket's sleeve and cuff around each forearm (used by fp_skin.py).

A tube built ring by ring around the forearm bone: each ring follows the skin's own cross-section (ray-cast from the
bone, smoothed) plus the fabric's ease, so the sleeve sits round the real arm instead of a cylinder. Above the cuff
the twill bunches into a few soft folds; the cuff band (4.5 cm) is smoother and a little tighter; its edge rolls
inward into a 3 mm hem and a short lining, so the opening has thickness when you look into it.

Coordinates: s = metres along the forearm from the wrist pivot (negative toward the elbow), theta = angle round the
bone from its palm side (the seam runs along the underside of the forearm, out of the player's sight).
"""
from __future__ import annotations

import math

import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

SEG = 28
S_CUT = -0.210          # the sleeve's open end, toward the elbow (off screen, checked by fp_arms.py)
S_EDGE = 0.004          # the cuff's edge: just past the wrist pivot, so the cuff meets the hand (no bare wrist)
S_BAND = -0.040         # the cuff band's upper seam
S_SKIN = -0.022         # skin is kept from here down (hidden under the cuff, so the wrist never shows a gap)
HEM = 0.003             # hem thickness


def _rings():
    """(s, kind) for every ring from the open end to the hem's lining."""
    out = []
    s = S_CUT
    while s < S_BAND - 0.012:
        out.append((s, "sleeve"))
        s += 0.009
    s = S_BAND - 0.012
    while s < S_BAND + 0.004:
        out.append((s, "gather"))
        s += 0.004
    s = S_BAND + 0.004
    while s < S_EDGE - 0.003:
        out.append((s, "band"))
        s += 0.007
    out += [(S_EDGE - 0.003, "band"), (S_EDGE, "edge"), (S_EDGE + 0.0012, "lip"), (S_EDGE, "inner"),
            (S_EDGE - 0.012, "lining")]
    return out


def skin_radius(tree, origin, X, Z, Y, s, theta):
    p = origin + Y * s
    d = X * math.cos(theta) + Z * math.sin(theta)
    hit = tree.ray_cast(p, d, 0.09)
    return (hit[0] - p).length if hit[0] is not None else None


def build(low_obj, rig, side, seed=0.0):
    """A sleeve mesh object for side 'L' or 'R' around the forearm, weighted 100 % to forearm.<side>."""
    bm0 = bmesh.new()
    bm0.from_mesh(low_obj.data)
    tree = BVHTree.FromBMesh(bm0)
    bone = rig.data.bones[f"forearm.{side}"]
    M = rig.matrix_world @ bone.matrix_local
    X, Y, Z = (M.to_3x3() @ Vector(v) for v in ((1, 0, 0), (0, 1, 0), (0, 0, 1)))
    X, Y, Z = X.normalized(), Y.normalized(), Z.normalized()
    wrist = rig.matrix_world @ bone.tail_local
    rings = _rings()
    thetas = [-math.pi / 2 + 2 * math.pi * i / SEG for i in range(SEG)]    # start at the palm side (-Z): the seam
    # the skin's cross-section at each body ring, smoothed round and along
    body = [s for s, k in rings if k in ("sleeve", "gather", "band", "edge")]
    R = np.zeros((len(body), SEG))
    for i, s in enumerate(body):
        for j, th in enumerate(thetas):
            r = skin_radius(tree, wrist, X, Z, Y, min(s, S_EDGE - 0.004), th)
            R[i, j] = r if r is not None else np.nan
    for i in range(len(body)):
        row = R[i]
        if np.isnan(row).any():
            good = ~np.isnan(row)
            row[~good] = np.interp(np.where(~good)[0], np.where(good)[0], row[good], period=SEG)
    k = np.exp(-0.5 * (np.arange(-3, 4) / 1.6) ** 2)
    k /= k.sum()
    for _ in range(2):
        R = np.stack([np.convolve(np.r_[row[-3:], row, row[:3]], k, mode="valid") for row in R])
        R[1:-1] = 0.25 * R[:-2] + 0.5 * R[1:-1] + 0.25 * R[2:]
    bm0.free()

    def ease(s, th):
        if s < S_BAND - 0.012:                               # loose forearm sleeve with a few diagonal folds
            u = (s - S_CUT) / (S_BAND - 0.012 - S_CUT)
            e = 0.0068 - 0.0008 * u
            w = math.sin(math.pi * min(1.0, u * 1.4)) ** 2
            e += w * (0.0016 * math.sin(2 * math.pi * s / 0.031 + 2 * th + 0.7 + seed)
                      + 0.0011 * math.sin(2 * math.pi * s / 0.019 - 3 * th + 2.1 + seed)
                      + 0.0007 * math.sin(2 * math.pi * s / 0.013 + th + 4.0 + seed))
            return e
        if s < S_BAND + 0.004:                               # gathered into the cuff: a soft roll
            u = (s - (S_BAND - 0.012)) / 0.016
            return 0.0085 + 0.0022 * math.sin(math.pi * u) + 0.0006 * math.sin(4 * th + seed)
        return 0.0058 + 0.0004 * math.sin(2 * th + 1.3 + seed)      # the band: smooth and snug

    verts, kinds = [], []
    bi = 0
    edge_r = None
    for s, kind in rings:
        ring = []
        for j, th in enumerate(thetas):
            d = X * math.cos(th) + Z * math.sin(th)
            if kind in ("sleeve", "gather", "band", "edge"):
                r = R[bi, j] + ease(s, th)
            elif kind == "lip":
                r = edge_r[j] - HEM * 0.5
            else:
                r = edge_r[j] - HEM
            ring.append(wrist + Y * s + d * r)
        if kind in ("sleeve", "gather", "band", "edge"):
            if kind == "edge":
                edge_r = [R[bi, j] + ease(s, thetas[j]) for j in range(SEG)]
            bi += 1
        verts.append(ring)
        kinds.append((s, kind))
    me = bpy.data.meshes.new(f"FP_sleeve_{side}")
    bm = bmesh.new()
    V = [[bm.verts.new(p) for p in ring] for ring in verts]
    uv = bm.loops.layers.uv.new("UVMap")
    # UVs: u round the arm (metres of circumference), v along the profile (metres), from the open end inward
    circ = [sum(((verts[i][(j + 1) % SEG] - verts[i][j]).length for j in range(SEG))) for i in range(len(verts))]
    vpos = [0.0]
    for i in range(1, len(verts)):
        vpos.append(vpos[-1] + sum((verts[i][j] - verts[i - 1][j]).length for j in range(SEG)) / SEG)
    flip = side == "L"
    for i in range(len(V) - 1):
        for j in range(SEG):
            jn = (j + 1) % SEG
            q = [V[i][j], V[i][jn], V[i + 1][jn], V[i + 1][j]]
            t = [(j / SEG * circ[i], vpos[i]), ((j + 1) / SEG * circ[i], vpos[i]),
                 ((j + 1) / SEG * circ[i + 1], vpos[i + 1]), (j / SEG * circ[i + 1], vpos[i + 1])]
            if flip:
                q, t = q[::-1], t[::-1]
            f = bm.faces.new(q)
            for loop, tt in zip(f.loops, t):
                loop[uv].uv = tt
    bm.normal_update()
    bm.faces.ensure_lookup_table()
    # outward normals for the body, inward for the lining: check one face on the body
    f0 = bm.faces[0]
    c0 = f0.calc_center_median()
    axis_pt = wrist + Y * ((c0 - wrist).dot(Y))
    if f0.normal.dot(c0 - axis_pt) < 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(f"FP_sleeve_{side}", me)
    bpy.context.scene.collection.objects.link(o)
    for p in me.polygons:
        p.use_smooth = True
    g = o.vertex_groups.new(name=f"forearm.{side}")
    g.add(list(range(len(me.vertices))), 1.0, "REPLACE")
    # per-vertex s (for the material: seams, stitching, grime toward the edge) and a sleeve flag
    a = me.attributes.new("hl_s", "FLOAT", "POINT")
    a.data.foreach_set("value", np.repeat([s for s, _ in kinds], SEG).astype(np.float32))
    a = me.attributes.new("hl_theta", "FLOAT", "POINT")
    a.data.foreach_set("value", np.tile(thetas, len(kinds)).astype(np.float32))
    a = me.attributes.new("hl_sleeve", "FLOAT", "POINT")
    a.data.foreach_set("value", np.ones(len(me.vertices), dtype=np.float32))
    return o


def forearm_s(points, rig, side):
    """s (metres along the forearm from the wrist pivot) for (n, 3) points."""
    bone = rig.data.bones[f"forearm.{side}"]
    M = rig.matrix_world @ bone.matrix_local
    Y = np.array((M.to_3x3() @ Vector((0, 1, 0))).normalized())
    wrist = np.array(rig.matrix_world @ bone.tail_local)
    return (points - wrist) @ Y
