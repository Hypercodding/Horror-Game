"""Round 4: the outfit's UV islands - fewer, larger islands so the 1024 atlas holds more cloth texels.

Round 3 packed Smart UV Project's islands with a wide margin (>= 7 px each island owns at 1024, the fix for the collar
holes). The decimated garments unwrap into ~450 islands, ~280 of them slivers of <= 4 triangles, and every one of them
pays the margin on all four sides: coverage fell from 0.56-0.63 to 0.36-0.54 (the cloth ~20 % blurrier).

Here: Smart UV Project as before, its islands become seams, then every small island is merged into the neighbour it
shares the longest border with (its seam edges with that neighbour are cleared), repeatedly, until no island is under
MIN_FACES faces or MIN_AREA of the piece's 3D area; the seams are then unwrapped angle-based (an island the unwrap
folds over itself goes back to its Smart UV pieces), islands averaged to one texel density, weighted per piece (the
top and collar, seen in dialogue, a little denser than legs and shoes) and packed with the same SCALED margin. Each island stays on one
piece (hl_pid): a merge never crosses from one bake group to another. Logs islands, coverage and stretch.
"""
from __future__ import annotations

import bmesh
import bpy
import numpy as np

MIN_FACES = 24
MIN_AREA = 0.004          # of the piece's 3D surface


def _islands_by_seams(bm):
    parent = list(range(len(bm.faces)))

    def find(i):
        while parent[i] != i:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i
    for e in bm.edges:
        if not e.seam and len(e.link_faces) == 2:
            a, b = find(e.link_faces[0].index), find(e.link_faces[1].index)
            if a != b:
                parent[a] = b
    return np.array([find(i) for i in range(len(bm.faces))])


def merge_small_islands(o, pid):
    """Clear seams so that small islands join their longest-bordering neighbour (same piece only). Returns counts."""
    me = o.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    bm.edges.ensure_lookup_table()
    area = np.array([f.calc_area() for f in bm.faces])
    piece_area = {p: area[pid == p].sum() for p in np.unique(pid)}
    n0 = len(np.unique(_islands_by_seams(bm)))
    for _ in range(12):
        lab = _islands_by_seams(bm)
        ids, inv = np.unique(lab, return_inverse=True)
        nf = np.bincount(inv)
        ar = np.bincount(inv, weights=area)
        small = set(np.where((nf < MIN_FACES) | (ar < MIN_AREA * np.array([piece_area[pid[np.where(inv == k)[0][0]]] for k in range(len(ids))])))[0])
        if not small:
            break
        border = {}                                   # (small island, neighbour) -> [length, edges]
        for e in bm.edges:
            if not e.seam or len(e.link_faces) != 2:
                continue
            f0, f1 = e.link_faces
            if pid[f0.index] != pid[f1.index]:
                continue
            a, b = inv[f0.index], inv[f1.index]
            if a == b:
                continue
            for s_, t_ in ((a, b), (b, a)):
                if s_ in small:
                    rec = border.setdefault((s_, t_), [0.0, []])
                    rec[0] += e.calc_length()
                    rec[1].append(e)
        best = {}
        for (s_, t_), (ln, edges) in border.items():
            if s_ not in best or ln > best[s_][0]:
                best[s_] = (ln, edges)
        if not best:
            break
        for s_, (ln, edges) in best.items():
            for e in edges:
                e.seam = False
    n1 = len(np.unique(_islands_by_seams(bm)))
    bm.to_mesh(me)
    bm.free()
    me.update()
    return n0, n1


def stats(o):
    """(coverage of the 0-1 square, 5/50/95th percentile of per-face texel-density ratio to the median)."""
    me = o.data
    uv = np.zeros(len(me.loops) * 2)
    me.uv_layers.active.data.foreach_get("uv", uv)
    uv = uv.reshape(-1, 2)
    uva, a3 = [], []
    for p in me.polygons:
        li = list(p.loop_indices)
        s = 0.0
        for k in range(1, len(li) - 1):
            (x0, y0), (x1, y1), (x2, y2) = uv[li[0]], uv[li[k]], uv[li[k + 1]]
            s += abs((x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0)) * 0.5
        uva.append(s)
        a3.append(p.area)
    uva, a3 = np.array(uva), np.array(a3)
    ok = a3 > 1e-9
    dens = np.sqrt(uva[ok] / a3[ok])
    dens = dens / np.median(dens)
    return float(uva.sum()), tuple(float(v) for v in np.percentile(dens, [5, 50, 95]))


UNWRAP_LOG = []
METHOD = "ANGLE_BASED"           # Blender 4.2 has no MINIMUM_STRETCH
ANGLE = 1.15


def folded_islands(o, size=1024, tol=8):
    """Faces of islands (by seams) whose UV triangles overlap each other on more than `tol` texels at `size`."""
    import bakeutil as BU
    me = o.data
    bm = bmesh.new()
    bm.from_mesh(me)
    lab = _islands_by_seams(bm)
    bm.free()
    uv = np.zeros(len(me.loops) * 2)
    me.uv_layers.active.data.foreach_get("uv", uv)
    uv = uv.reshape(-1, 2)
    per = {}
    for p in me.polygons:
        li = list(p.loop_indices)
        for k in range(1, len(li) - 1):
            per.setdefault(lab[p.index], []).append((uv[li[0]], uv[li[k]], uv[li[k + 1]]))
    bad = np.zeros(len(me.polygons), bool)
    for isl, tl in per.items():
        if len(tl) < 2:
            continue
        t = np.array(tl)
        lo = np.floor(t.reshape(-1, 2).min(0) * size).astype(int)
        hi = np.ceil(t.reshape(-1, 2).max(0) * size).astype(int) + 1
        w, h = hi - lo
        if w <= 0 or h <= 0 or w * h > 4_000_000:
            continue
        cnt = np.zeros((h, w), np.int32)
        local = t - lo / size
        for tri in local:
            cnt += BU.raster(tri[None] * size / max(w, h), max(w, h))[:h, :w]
        if int((cnt > 1).sum()) > tol:
            bad |= lab == isl
    return bad


def min_half_gap(o, size=1024, reach=7):
    """Conservative padding check at `size`: grow every island's texels `reach` px (8-neighbour, a square) and count
    the texels two islands both reach. 0 means every island owns >= `reach` px all round (Euclidean >= square)."""
    import bakeutil as BU
    me = o.data
    bm = bmesh.new()
    bm.from_mesh(me)
    lab = _islands_by_seams(bm)
    bm.free()
    uv = np.zeros(len(me.loops) * 2)
    me.uv_layers.active.data.foreach_get("uv", uv)
    uv = uv.reshape(-1, 2)
    tris, tl = [], []
    for p in me.polygons:
        li = list(p.loop_indices)
        for k in range(1, len(li) - 1):
            tris.append((uv[li[0]], uv[li[k]], uv[li[k + 1]]))
            tl.append(lab[p.index] + 1)
    tris = np.array(tris)
    buf = np.zeros((size, size, 1))
    BU.raster(tris, size, np.repeat(np.array(tl, float)[:, None, None], 3, axis=1), buf)
    cur = np.rint(buf[..., 0]).astype(np.int64)
    clash = np.zeros((size, size), bool)
    for _ in range(reach):
        nxt = cur.copy()
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                if dy == 0 and dx == 0:
                    continue
                sh = np.roll(np.roll(cur, dy, 0), dx, 1)
                clash |= (sh > 0) & (nxt > 0) & (sh != nxt)
                nxt = np.where(nxt == 0, sh, nxt)
        cur = nxt
    return int(clash.sum())


def unwrap_outfit(o, pid, margin, weights=None):
    """Smart project -> seams -> merge small islands -> angle-based unwrap (folded islands back to their Smart UV
    pieces) -> average scale -> per-piece texel weights (hl_pid -> linear scale) -> pack. Returns (islands before,
    after the merge, faces reverted, coverage, texel-density percentiles)."""
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    while len(o.data.uv_layers):
        o.data.uv_layers.remove(o.data.uv_layers[0])
    o.data.uv_layers.new(name="UVMap")
    for e in o.data.edges:
        e.use_seam = False
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=ANGLE, island_margin=0.003, scale_to_bounds=False)
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.seams_from_islands(mark_seams=True)
    bpy.ops.object.mode_set(mode="OBJECT")
    me = o.data
    smart = np.zeros(len(me.loops) * 2)
    me.uv_layers.active.data.foreach_get("uv", smart)
    n0, n1 = merge_small_islands(o, pid)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.unwrap(method=METHOD, margin=0.003)
    bpy.ops.object.mode_set(mode="OBJECT")
    # a merged island the unwrap folded over itself goes back to its Smart UV pieces (they never overlap)
    bad = folded_islands(o)
    if bad.any():
        uv = np.zeros(len(me.loops) * 2)
        me.uv_layers.active.data.foreach_get("uv", uv)
        uv, smart = uv.reshape(-1, 2), smart.reshape(-1, 2)
        for p in me.polygons:
            if bad[p.index]:
                li = list(p.loop_indices)
                uv[li] = smart[li]
        me.uv_layers.active.data.foreach_set("uv", uv.ravel())
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.average_islands_scale()
    bpy.ops.object.mode_set(mode="OBJECT")
    # texels where they are looked at: the top and collar are met in dialogue at 40 cm, the legs and shoes at 2 m
    uv = np.zeros(len(me.loops) * 2)
    me.uv_layers.active.data.foreach_get("uv", uv)
    uv = uv.reshape(-1, 2)
    lp = np.zeros(len(me.loops), np.int64)
    for p in me.polygons:
        lp[list(p.loop_indices)] = pid[p.index]
    for piece, k in (weights or {}).items():
        m = lp == piece
        if m.any() and k != 1.0:
            c = uv[m].mean(0)
            uv[m] = c + (uv[m] - c) * k
    me.uv_layers.active.data.foreach_set("uv", uv.ravel())
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.select_all(action="SELECT")
    # pack; widen the margin until every island owns >= 7 px at 1024 (round 3's guarantee: the SCALED margin's pixel
    # size depends on the islands, so fewer, larger islands need a little more of it)
    for _ in range(16):
        bpy.ops.uv.pack_islands(rotate=True, margin_method="SCALED", margin=margin)
        bpy.ops.object.mode_set(mode="OBJECT")
        clash = min_half_gap(o)
        if clash == 0:
            break
        margin += 0.001
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.uv.select_all(action="SELECT")
    if bpy.context.object.mode != "OBJECT":
        bpy.ops.object.mode_set(mode="OBJECT")       # the last try ends in EDIT: the UV data reads empty there
    UNWRAP_LOG.append(f"margin {margin:.3f}, {clash} texels closer than 2 x 7 px")
    cov, dens = stats(o)
    return n0, n1, int(bad.sum()), cov, dens
