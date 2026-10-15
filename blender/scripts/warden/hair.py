"""The Ward Sister (HL_CHAR=wardenF) for the game, step 5: real hair, as cards, over the sculpted scalp.

A practical 1960s-70s night-shift ward sister: natural dark brown hair with a little grey, combed straight back off the
face, over the tops of the ears, into a low chignon at the back of the head, a few loose strands at the temples and
the nape. Before this the hair was only painted and sculpted into the head (a helmet) with a plain sphere for a bun.

  * paths: every lock starts just inside the hairline (or on the scalp, for the hidden under-layer) and runs over the
    skull to the bun along a great circle from the head's centre, lifted over the ears, kept a few mm off the scalp;
  * cards: an under-layer of wide cards close to the scalp (hides it), a top layer of narrower locks, a coiled chignon of
    curved cards wound round the old bun sphere (now its core), loose strands at the temples and nape and a few strays
    lifted off the crown; roots 2 mm inside the scalp so no card edge floats;
  * strand atlas: the Matron's generator (matron/hair_build.py, own work) with this palette: dark brown, darker roots,
    about 4 % grey strands, combed (little clumping and wander); 2048 drawn, 1024 shipped; normal + smoothness maps;
  * skinning: each card vertex copies the weights of the nearest scalp vertex (it moves exactly as the skin under it);
    the chignon is rigid on the skin where it is pinned; so nothing floats or lags when she turns, crouches or lies down;
  * LODs: LOD0 everything, LOD1 under-layer + half the locks + a lighter chignon, LOD2 a few wide cards + the chignon;
    named SK_WardenF_Hair_LODn so WardenSetup's LOD groups pick them up; material M_WardenF_Hair (alpha-to-coverage);
  * checks over every clip: hair vertices inside the uniform or the scalp, and below the floor when downed.

    HL_CHAR=wardenF blender -b blender/warden/f/warden_final.blend -P blender/scripts/warden/hair.py -- \
        --tex blender/warden/out/textures --fbx blender/warden/out/SK_WardenF.fbx
"""
from __future__ import annotations

import json
import math
import sys
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Vector, kdtree
from mathutils.bvhtree import BVHTree

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE.parent / "matron"))
import common as C  # noqa: E402
import masks as K  # noqa: E402
import hair_build as HB  # noqa: E402

TEX = Path(C.arg("--tex"))
FBX = Path(C.arg("--fbx"))
assert C.CH["hair"] == "tied", "hair.py is the Ward Sister's (HL_CHAR=wardenF)"
rng = np.random.default_rng(1964)
scene = bpy.context.scene
O = bpy.data.objects
rig = O[f"SK_{C.TAG}"]
body = O[f"SK_{C.TAG}_LOD0"]
VC = HB.V_CARD
VARIANTS = HB.VARIANTS


def unit(v):
    v = np.asarray(v, dtype=np.float64)
    return v / (np.linalg.norm(v) + 1e-12)


def slerp(a, b, t):
    d = float(np.clip(np.dot(a, b), -1.0, 1.0))
    w = math.acos(d)
    if w < 1e-5:
        return unit(a * (1 - t) + b * t)
    return unit((math.sin((1 - t) * w) * a + math.sin(t * w) * b) / math.sin(w))


def smoothstep(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3 - 2 * t)


# ---------------------------------------------------------------- the head at rest: skin, bun core, landmarks
for o in [o for o in O if o.name.startswith(f"SK_{C.TAG}_Hair")]:
    bpy.data.objects.remove(o)
rig.data.pose_position = "REST"
bpy.context.view_layer.update()
me = body.data
M = np.array(body.matrix_world)
co = np.empty(len(me.vertices) * 3)
me.vertices.foreach_get("co", co)
co = co.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]
orig = np.empty(len(me.vertices) * 3, dtype=np.float32)
me.attributes["hl_orig"].data.foreach_get("vector", orig)
orig = orig.reshape(-1, 3).astype(np.float64)
mat_body = [i for i, m in enumerate(me.materials) if m and m.name.endswith("_Body")][0]
body_faces = [p for p in me.polygons if p.material_index == mat_body]

# connected parts of the body material: the skin (largest), the eyes, the old bun sphere (furthest back)
parent = list(range(len(me.vertices)))


def find(i):
    while parent[i] != i:
        parent[i] = parent[parent[i]]
        i = parent[i]
    return i


for p in body_faces:
    vs = p.vertices
    for a in vs[1:]:
        ra, rb = find(vs[0]), find(a)
        if ra != rb:
            parent[ra] = rb
parts = {}
for p in body_faces:
    parts.setdefault(find(p.vertices[0]), set()).update(p.vertices)
parts = sorted(parts.values(), key=len, reverse=True)
skin_v = np.array(sorted(parts[0]))
small = [np.array(sorted(s)) for s in parts[1:]]
bun_v = max(small, key=lambda s: co[s, 1].mean())               # she faces -Y: the bun is the part furthest back
skin_set = set(skin_v.tolist())
skin_polys = [list(p.vertices) for p in body_faces if p.vertices[0] in skin_set]
print(f"[warden/hair] skin {len(skin_v)} verts, {len(small)} small parts, bun core {len(bun_v)} verts")

w_hair = np.zeros(len(co))
w_hair[skin_v] = K._hair_np(orig[skin_v])
scalp = skin_v[w_hair[skin_v] > 0.8]
# the skull's centre: a sphere through the scalp (least squares)
A = np.c_[2 * co[scalp], np.ones(len(scalp))]
sol = np.linalg.lstsq(A, (co[scalp] ** 2).sum(1), rcond=None)[0]
HC = sol[:3]
HR = math.sqrt(sol[3] + HC.dot(HC))
BUN = co[bun_v].mean(0)
bun_ext = (co[bun_v].max(0) - co[bun_v].min(0)) / 2
print(f"[warden/hair] skull centre {np.round(HC, 3)} r {HR:.3f}; bun {np.round(BUN, 3)} half-extents {np.round(bun_ext, 3)}")

bvh = BVHTree.FromPolygons([Vector(p) for p in co], skin_polys)
kd_skin = kdtree.KDTree(len(skin_v))
for i, vi in enumerate(skin_v):
    kd_skin.insert(Vector(co[vi]), int(vi))
kd_skin.balance()


def surface(d):
    """Distance from the skull centre to the skin along direction d."""
    hit = bvh.ray_cast(Vector(HC), Vector(d), 0.3)
    if hit[0] is None:
        return HR
    return (np.array(hit[0]) - HC).dot(d)


# the ears (male-equivalent base box, as masks.py cuts them), per side, in character space
EARS = {}
for side in (1.0, -1.0):
    m = (orig[skin_v, 0] * side > 0.064) & (orig[skin_v, 2] > 1.515) & (orig[skin_v, 2] < 1.597) & \
        (orig[skin_v, 1] > -0.078) & (orig[skin_v, 1] < 0.006)
    pts = co[skin_v[m]]
    EARS[side] = (pts.min(0), pts.max(0))
    print(f"[warden/hair] ear {side:+.0f}: {len(pts)} verts, top z {pts[:, 2].max():.3f}")


def in_ear(p, pad=0.006):
    side = 1.0 if p[0] >= 0 else -1.0
    lo, hi = EARS[side]
    inner = lo[0] if side > 0 else -hi[0]
    return (p[0] * side > inner - 0.012) and (lo[1] - pad < p[1] < hi[1] + pad) and (p[2] < hi[2] + pad) and (p[2] > lo[2] - 0.02)


# ---------------------------------------------------------------- roots
th = np.arctan2(np.abs(orig[:, 0]), -(orig[:, 1] + 0.045))
phi = np.arctan2(orig[:, 0], -(orig[:, 1] + 0.045))
table = K._table()
s_line = orig[:, 2] - np.interp(th, table[:, 0], table[:, 1])
# the hairline: where the hair mask crosses 0.45 along the skin's edges (sub-edge precise on the low mesh)
cross = []
for e in me.edges:
    i, j = e.vertices
    if i not in skin_set or j not in skin_set:
        continue
    a_, b_ = w_hair[i] - 0.45, w_hair[j] - 0.45
    if a_ * b_ < 0:
        f = a_ / (a_ - b_)
        cross.append((co[i] + (co[j] - co[i]) * f, phi[i] + (phi[j] - phi[i]) * f, th[i] + (th[j] - th[i]) * f))


def hairline_roots(step):
    out = []
    for b0 in np.arange(-math.pi, math.pi, step):
        m = [c for c in cross if b0 <= c[1] < b0 + step and not in_ear(c[0], 0.003)]
        if m:
            out.append(min(m, key=lambda c: c[0][2]))           # the lowest crossing in the bin (not the ear's top rim)
    return out


LINE = hairline_roots(0.045)
ROOTS = []                                   # densified along the hairline: a lock every ~7 mm
for (a, pa, ta), (b, pb, tb) in zip(LINE, LINE[1:] + LINE[:1]):
    gap = np.linalg.norm(b - a)
    k = max(1, int(round(gap / 0.007))) if gap < 0.035 else 1
    for j in range(k):
        f = j / k
        p_ = a + (b - a) * f
        d = unit(p_ - HC)
        p_ = HC + d * surface(d)                  # back onto the skin
        ROOTS.append((p_, pa + (pb - pa) * f if abs(pb - pa) < 1 else pa, ta + (tb - ta) * f))
mid = skin_v[(w_hair[skin_v] > 0.95) & (s_line[skin_v] > 0.03)]
MID = []
for i in rng.permutation(len(mid)):
    p = co[mid[i]]
    if np.linalg.norm(p - BUN) < 0.05:
        continue
    if all(np.linalg.norm(p - q) > 0.017 for q in MID):
        MID.append(p)
print(f"[warden/hair] {len(ROOTS)} hairline roots, {len(MID)} scalp roots")


def resample_root(line, n, k=1.7):
    """n points along a polyline, short segments at the root (where the scalp curves under the card), longer later."""
    seg = np.linalg.norm(np.diff(line, axis=0), axis=1)
    sc = np.concatenate([[0], np.cumsum(seg)])
    t = np.linspace(0, 1, n) ** k * sc[-1]
    return np.stack([np.interp(t, sc, line[:, i]) for i in range(3)], axis=1)


# ---------------------------------------------------------------- paths to the bun
def path(root, offset, n_out, lift_mid=0.0, upto=1.0):
    """A lock from `root` over the skull to the chignon: (n_out, 3) points, offset mm off the skin."""
    end = BUN + unit(root - BUN) * min(bun_ext[0], bun_ext[2]) * 0.55
    d0, dE = unit(root - HC), unit(end - HC)
    n = 48
    ts = np.linspace(0, upto, n)
    dirs = np.array([slerp(d0, dE, t) for t in ts])
    for _ in range(40):                                       # over the tops of the ears, never through them
        pts = np.array([HC + d * (surface(d) + offset + 0.004) for d in dirs])
        bad = np.array([in_ear(p) for p in pts])
        if not bad.any():
            break
        push = np.convolve(bad.astype(float), np.ones(9) / 9, mode="same")
        dirs = np.array([unit(d + np.array([0, 0, 0.03]) * k) for d, k in zip(dirs, push * 3)])
    r_end = np.linalg.norm(end - HC)
    pts = []
    for t, d in zip(ts, dirs):
        rs = surface(d)
        off = offset * min(1.0, 0.35 + t * 25) + lift_mid * math.sin(math.pi * min(1.0, t / max(upto, 1e-3))) - 0.0025 * (t == 0)
        r = rs + off
        bl = float(smoothstep(0.78, 1.0, t))
        pts.append(HC + d * ((1 - bl) * r + bl * max(r_end, r)))
    return resample_root(np.array(pts), n_out)


def curl_path(root, down, length, n_out, out0=0.003, out1=0.009, curl=0.0):
    """A loose strand: from the root down over the skin (kept off it), drifting outward, a soft curl at the end."""
    pts = [root]
    p = np.array(root, dtype=np.float64)
    step = length / 24
    for k in range(24):
        t = (k + 1) / 24
        d = unit(down + np.array([0, -curl, 0]) * t ** 2)
        p = p + d * step
        hit = bvh.find_nearest(Vector(p), 0.05)
        if hit[0] is not None:
            q, nrm = np.array(hit[0]), np.array(hit[1])
            gap = out0 + (out1 - out0) * t
            if (p - q).dot(nrm) < gap:
                p = q + nrm * gap
        pts.append(p.copy())
    return HB.resample(np.array(pts), n_out)


# ---------------------------------------------------------------- the chignon
RIGHT = np.array([1.0, 0, 0])
BACK = unit(BUN - HC)
BACK = unit(BACK - RIGHT * BACK.dot(RIGHT))
UP = np.cross(RIGHT, BACK)
SX, SZ, SY = bun_ext[0] * 1.08, bun_ext[2] * 1.08, bun_ext[1] * 1.05


def bun_point(pol, ang, lift):
    """On the chignon's surface: polar angle `pol` from its back (0) round to where it meets the head (~2)."""
    q = RIGHT * SX * math.sin(pol) * math.cos(ang) + UP * SZ * math.sin(pol) * math.sin(ang) + BACK * SY * math.cos(pol)
    return BUN + q * (1.0 + lift)


def coil(pol0, ang0, span, lift, n_out):
    """A turn of the twisted rope: round the chignon, spiralling a little toward its centre."""
    pts = [bun_point(max(0.12, pol0 - 0.18 * (a - ang0) / math.pi), a, lift) for a in np.linspace(ang0, ang0 + span, 40)]
    return HB.resample(np.array(pts), n_out)


# ---------------------------------------------------------------- cards
SPECS = []    # (line (n, 3), width at root, width at end, layer, variant, v range, twist)


def add(line, w0, w1, layer, variant, vr=(1.0, VC), twist=None):
    SPECS.append((line, w0, w1, layer, variant, vr, rng.uniform(-0.12, 0.12) if twist is None else twist))


for i, (p, ph, t_) in enumerate(ROOTS):                         # the top layer: one lock per hairline root
    add(path(p, rng.uniform(0.0034, 0.0048), 8), rng.uniform(0.020, 0.026), 0.011, "lock", int(rng.choice((2, 3, 4, 5, 6))))
for i, (p, ph, t_) in enumerate(ROOTS[::2]):                    # the under-layer: wide, close to the scalp
    add(path(p, 0.0021, 8), 0.030, 0.016, "under", int(rng.choice((0, 1))))
for p in MID:
    add(path(p, 0.0019, 8), 0.034, 0.018, "under", int(rng.choice((0, 1))))
# the chignon: rope coiled from the rim inward, three courses
for course, (pols, lift, n) in enumerate((((1.75, 1.95), 0.06, 10), ((1.15, 1.4), 0.10, 10), ((0.6, 0.85), 0.13, 8),
                                          ((0.25, 0.4), 0.16, 5), ((2.05, 2.3), 0.08, 8))):
    for k in range(n):
        rho = rng.uniform(*pols)
        ang = 2 * math.pi * k / n + rng.uniform(-0.3, 0.3)
        span = rng.uniform(1.1, 1.5) * math.pi * (0.7 if course == 3 else 1.0)
        w = (rng.uniform(0.022, 0.028), rng.uniform(0.022, 0.028), rng.uniform(0.018, 0.022), rng.uniform(0.012, 0.015),
             rng.uniform(0.020, 0.026))[course]
        v0 = rng.uniform(0.85, 0.95)
        add(coil(rho, ang, span, lift, 12), w, w * 0.9, f"bun{course}", int(rng.choice((0, 1, 2, 3))), (v0, v0 - 0.55), 0.0)
# loose strands: at the temples, in front of the ears; at the nape; strays lifted off the crown
for side in (1.0, -1.0):
    tem = [r for r in ROOTS if 1.05 < r[2] < 1.42 and np.sign(r[1]) == side]
    for r in [tem[j] for j in rng.choice(len(tem), min(2, len(tem)), replace=False)] if tem else []:
        add(curl_path(r[0], np.array([0.25 * side, 0.12, -1.0]), rng.uniform(0.05, 0.075), 7, curl=0.35), 0.006, 0.004, "fly", 7)
nape = [r for r in ROOTS if r[2] > 2.6]
for r in [nape[j] for j in rng.choice(len(nape), min(5, len(nape)), replace=False)]:
    add(curl_path(r[0], np.array([rng.uniform(-0.3, 0.3), 0.15, -1.0]), rng.uniform(0.022, 0.034), 5, 0.002, 0.004), 0.007, 0.004, "fly", 7)
for j in rng.choice(len(ROOTS), 8, replace=False):
    add(path(ROOTS[j][0], 0.004, 8, lift_mid=rng.uniform(0.004, 0.008), upto=rng.uniform(0.45, 0.8)), 0.005, 0.0035, "stray", 7)


def build(keep, name, seg_scale=1.0, shell=True):
    bm = bmesh.new()
    uvl = bm.loops.layers.uv.new("UVMap")
    meta = []                                                       # per vertex: (tip fraction, bun?)
    ncards = 0
    for ci, (line, w0, w1, layer, variant, (va, vb), twist) in enumerate(SPECS):
        if not keep(layer, ci):
            continue
        ncards += 1
        if seg_scale != 1.0:
            m_ = max(3, int(round((len(line) - 1) * seg_scale)) + 1)
            line = resample_root(line, m_, 1.0) if layer.startswith("bun") else line[np.unique(np.round(np.linspace(0, len(line) - 1, m_)).astype(int))]
        n = len(line)
        u0, u1 = variant / VARIANTS, (variant + 1) / VARIANTS
        if rng.random() < 0.5:
            u0, u1 = u1, u0
        bun = layer.startswith("bun")
        rows = []
        for i, p in enumerate(line):
            t = i / (n - 1)
            tang = unit(line[min(i + 1, n - 1)] - line[max(i - 1, 0)])
            out = unit(p - (BUN if bun else HC))
            out = unit(out - tang * out.dot(tang))
            side = np.cross(tang, out)
            a = twist * (0.3 + t)
            side = side * math.cos(a) + out * math.sin(a)
            w = w0 + (w1 - w0) * t
            rows.append((bm.verts.new(Vector(p - side * w / 2)), bm.verts.new(Vector(p + side * w / 2))))
            meta += [(t, bun, layer), (t, bun, layer)]
        for i in range(n - 1):
            (a0, b0), (a1, b1) = rows[i], rows[i + 1]
            f = bm.faces.new((a0, b0, b1, a1))
            f.smooth = True
            v0 = va + (vb - va) * i / (n - 1)
            v1 = va + (vb - va) * (i + 1) / (n - 1)
            for loop, uv in zip(f.loops, ((u0, v0), (u1, v0), (u1, v1), (u0, v1))):
                loop[uvl].uv = uv
    if shell:
        # the scalp shell: the skin under the hair, 1 mm out, textured as fine combed hair (between the cards you
        # see more hair and shadow, never a flat patch or skin)
        vmap = {}
        nrm = np.empty(len(me.vertices) * 3)
        me.vertices.foreach_get("normal", nrm)
        nrm = nrm.reshape(-1, 3)
        shell_polys = [poly for poly in skin_polys if all(w_hair[i] > 0.8 for i in poly)]
        sv = np.array(sorted({i for poly in shell_polys for i in poly}))
        rel = co[sv] - HC
        zref = rel[:, 2].min() - 0.02
        ymin, ymax = rel[:, 1].min(), rel[:, 1].max()

        def shell_uv(i):
            # combed strands of the densest variant, running front to back round the skull (lines of equal angle
            # about the front-back axis); its gaps show the dark painted scalp, like depth between hairs
            r = co[i] - HC
            ang = math.atan2(r[0], r[2] - zref) / math.pi + 0.5
            return ((0.16 + 0.68 * ang) / VARIANTS, 0.3 + 0.6 * (r[1] - ymin) / (ymax - ymin))
        for poly in shell_polys:
            vs = []
            for i in poly:
                if i not in vmap:
                    vmap[i] = bm.verts.new(Vector(co[i] + nrm[i] * 0.001))
                    meta.append((0.0, False, "shell"))
                vs.append(vmap[i])
            try:
                f = bm.faces.new(vs)
            except ValueError:
                continue
            f.smooth = True
            for loop, i in zip(f.loops, poly):
                loop[uvl].uv = shell_uv(i)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(obj)
    # weights: each vertex rides the scalp vertex under it; the chignon rides the skin where it is pinned
    gnames = [g.name for g in body.vertex_groups]
    for g in gnames:
        obj.vertex_groups.new(name=g)
    wcache = {}

    def weights_of(vi):
        if vi not in wcache:
            wcache[vi] = [(body.vertex_groups[g.group].name, g.weight) for g in me.vertices[vi].groups if g.weight > 0.0]
        return wcache[vi]
    pin = kd_skin.find(Vector(BUN - BACK * SY * 0.9))[1]
    for v, (t, bun, _) in zip(mesh.vertices, meta):
        vi = pin if bun else kd_skin.find(v.co)[1]
        for g, wt in weights_of(vi):
            obj.vertex_groups[g].add([v.index], wt, "REPLACE")
    for g in list(obj.vertex_groups):
        if not any(True for v in mesh.vertices for x in v.groups if x.group == g.index):
            obj.vertex_groups.remove(g)
    mod = obj.modifiers.new("Armature", "ARMATURE")
    mod.object = rig
    obj.parent = rig
    obj.matrix_parent_inverse.identity()
    tris = sum(len(p.vertices) - 2 for p in mesh.polygons)
    print(f"[warden/hair] {name}: {ncards} cards, {tris} triangles")
    return obj, tris, np.array([m[0] for m in meta]), [m[2] for m in meta]


def material():
    m = bpy.data.materials.get(f"M_{C.TAG}_Hair") or bpy.data.materials.new(f"M_{C.TAG}_Hair")
    m.use_nodes = True
    m.blend_method = "HASHED" if hasattr(m, "blend_method") else m.blend_method
    nt = m.node_tree
    nt.nodes.clear()
    b = nt.nodes.new("ShaderNodeBsdfPrincipled")
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    nt.links.new(b.outputs[0], out.inputs[0])

    def img(name, non_color):
        n = nt.nodes.new("ShaderNodeTexImage")
        n.image = bpy.data.images.load(str(TEX / f"{name}.png"), check_existing=True)
        n.image.reload()
        if non_color:
            n.image.colorspace_settings.name = "Non-Color"
        return n
    a = img(f"T_{C.TAG}_Hair_A", False)
    nt.links.new(a.outputs["Color"], b.inputs["Base Color"])
    nt.links.new(a.outputs["Alpha"], b.inputs["Alpha"])
    nimg = img(f"T_{C.TAG}_Hair_N", True)
    nm = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(nimg.outputs["Color"], nm.inputs["Color"])
    nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    b.inputs["Roughness"].default_value = 0.5
    return m


# ---------------------------------------------------------------- atlas, meshes, LODs
TEX.mkdir(parents=True, exist_ok=True)
HB.save_textures(TEX, size=2048, prefix=f"T_{C.TAG}_Hair", out_size=1024,
                 palette=([0.090, 0.062, 0.043], [0.22, 0.145, 0.092], [0.40, 0.37, 0.34]),
                 plan={0: (170, 0.2, 1.6), 1: (170, 0.25, 1.6), 2: (110, 0.35, 1.3), 3: (110, 0.4, 1.3),
                       4: (95, 0.45, 1.2), 5: (95, 0.4, 1.2), 6: (60, 0.35, 1.0), 7: (4, 0.0, 0.9)},
                 grey_strands=0.04, wave=0.45, tip_grey=0.05, gloss=(0.18, 0.30), root_stagger=0.14, seed=1964)
mat = material()
lods = (
    (0, lambda layer, i: True, 1.0),
    (1, lambda layer, i: layer in ("under", "bun0", "bun1", "bun2", "bun4") or (layer == "lock" and i % 2 == 0), 0.75),
    (2, lambda layer, i: (layer == "under" and i % 2 == 0) or layer in ("bun0", "bun1") and i % 2 == 0, 0.5),
)
built = []
for lod, keep, seg in lods:
    obj, tris, tips, layers = build(keep, f"SK_{C.TAG}_Hair_LOD{lod}", seg)
    obj.data.materials.append(mat)
    built.append((obj, tris, tips, layers))
rig.data.pose_position = "POSE"
bpy.context.view_layer.update()


# ---------------------------------------------------------------- checks over every clip
def mesh_np(o):
    deps = bpy.context.evaluated_depsgraph_get()
    ev = o.evaluated_get(deps)
    m = ev.to_mesh()
    a = np.empty(len(m.vertices) * 3)
    m.vertices.foreach_get("co", a)
    a = a.reshape(-1, 3) @ np.array(o.matrix_world)[:3, :3].T + np.array(o.matrix_world)[:3, 3]
    polys = [(list(p.vertices), p.material_index) for p in m.polygons]
    ev.to_mesh_clear()
    return a, polys


hair0, _, tips0, layers0 = built[0]
report = {}
for act in [a for a in bpy.data.actions if a.name.startswith("Warden_")]:
    rig.animation_data.action = act
    f0, f1 = (int(x) for x in act.frame_range)
    worst_cloth = worst_skin = 0.0
    n_cloth = n_skin = 0
    by_layer = {}
    floor = 9.0
    for f in range(f0, f1 + 1, 3):
        scene.frame_set(f)
        bp, polys = mesh_np(body)
        hp, _ = mesh_np(hair0)
        cloth = BVHTree.FromPolygons([Vector(p) for p in bp], [v for v, mi in polys if mi != mat_body])
        skin = BVHTree.FromPolygons([Vector(p) for p in bp], [v for v, mi in polys if mi == mat_body and v[0] in skin_set])
        for p, t, lay in zip(hp, tips0, layers0):
            for tree, kind in ((cloth, "cloth"), (skin, "skin")):
                hit = tree.find_nearest(Vector(p), 0.03)
                if hit[0] is None:
                    continue
                depth = -(np.array(p) - np.array(hit[0])).dot(np.array(hit[1]))
                if kind == "skin" and t < 0.15:
                    continue                                   # roots are buried in the scalp on purpose
                if depth > 0.0015:
                    if kind == "cloth":
                        n_cloth += 1
                        by_layer[lay] = max(by_layer.get(lay, 0.0), round(depth * 1000, 1))
                        worst_cloth = max(worst_cloth, depth)
                    else:
                        n_skin += 1
                        worst_skin = max(worst_skin, depth)
        floor = min(floor, float(hp[:, 2].min()))
    report[act.name] = {"inside_uniform": n_cloth, "uniform_depth_mm": round(worst_cloth * 1000, 1),
                        "inside_skin": n_skin, "skin_depth_mm": round(worst_skin * 1000, 1),
                        "lowest_hair_m": round(floor, 4), "uniform_depth_mm_by_layer": by_layer}
    print(f"[warden/hair] {act.name}: {report[act.name]}")

# ---------------------------------------------------------------- export (as animate.py does)
rig.animation_data.action = bpy.data.actions["Warden_Idle"]
scene.frame_set(1)
prov = json.loads(scene.get("hl_provenance", "{}") or "{}")
prov["tool"] = (prov.get("tool", "") + " + hair.py (cards, strand atlas)").strip(" +")
scene["hl_provenance"] = json.dumps(prov)
bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath)
bpy.ops.object.select_all(action="DESELECT")
rig.select_set(True)
for o in scene.objects:
    if o.type == "MESH" and o.name.startswith(f"SK_{C.TAG}_"):
        o.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(
    filepath=str(FBX), use_selection=True, object_types={"ARMATURE", "MESH"},
    apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
    add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X", use_armature_deform_only=False,
    bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
    bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, mesh_smooth_type="FACE", use_tspace=True,
    path_mode="STRIP")
info_path = FBX.parent / f"SK_{C.TAG}.json"
info = json.loads(info_path.read_text()) if info_path.exists() else {}
info.setdefault("triangles", {})
for o, tris, _, _ in built:
    info["triangles"][o.name] = tris
info["hair"] = {"cards": {layer: sum(1 for s in SPECS if s[3] == layer) for layer in sorted({s[3] for s in SPECS})},
                "atlas": f"T_{C.TAG}_Hair_A/_N/_MS 1024 (drawn at 2048)", "clip_checks": report}
info_path.write_text(json.dumps(info, indent=2) + "\n")
print(f"[warden/hair] -> {FBX}")
