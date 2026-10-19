"""A person's hair for the game (after animate.py): real hair as cards over the sculpted scalp, the Wardens' hair stage
(warden/hair.py) with the people's styles and their brows and lashes.

Styles (data/people hair.style):
  crop, receding  the Wardens' short cuts (shingled short cards, a fading scalp shell)
  coily           close-cut tight grey coils (very short dense cards, a kinked strand atlas)
  bob70           a 1970s collar-length layered cut with a side parting: locks combed away from the part over the
                  skull, falling past the ears to the collar, the fringe swept back to the side, an under-layer, a
                  few loose strands; kept off the face, the ears and the neck
  curlers         hair set in curlers (people/garments.py makes the curlers): the shell alone, with wisps at the nape
                  and the temples
  tied            the Ward Sister's chignon
Caps (flat cap, porter's cap): nothing above the cap's band (the cap covers it). Facial hair: full beard or a neat
moustache as short cards. Brows as fine short cards along the brow (the skin keeps its painted brow under them) and
upper lashes as small curved cards along each lid margin; both carry the face's blend shapes (people/faceshapes.py)
so they blink and lift with the face. Strand atlas per look (colour, grey share, wave), 2048 drawn, 1024 shipped.

    blender -b blender/people/<tag>/person_final.blend -P blender/scripts/people/hair.py -- \
        --tex blender/people/out/textures --fbx blender/people/out/SK_<Tag>.fbx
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
import pcommon as PC  # noqa: E402
import common as C  # noqa: E402
import masks as K  # noqa: E402
import hair_build as HB  # noqa: E402
import gmasks as G  # noqa: E402
import faceshapes as FS  # noqa: E402
import eyelids as EL  # noqa: E402

TEX = Path(C.arg("--tex"))
FBX = Path(C.arg("--fbx"))
STYLE = PC.HAIR["style"]
BEARD = PC.HAIR.get("facial") == "full"
MOUSTACHE = PC.HAIR.get("facial") == "moustache"
PART = {"left": 1.0, "right": -1.0}.get(PC.HAIR.get("part", "none"), 0.0)     # +X is the person's left
CAP = list(bpy.context.scene.get("hl_cap", [])) or None                     # [cx, cy, band z, flat?] (garments.py)
rng = np.random.default_rng(sum(ord(c) for c in PC.TAG) * 97 + 1979)
scene = bpy.context.scene
O = bpy.data.objects
rig = O[f"SK_{C.TAG}"]
body = O[f"SK_{C.TAG}_LOD0"]
VC = HB.V_CARD
VARIANTS = HB.VARIANTS
SHELL_DENS = {"receding": 0.55, "curlers": 0.8}.get(STYLE, 1.0)     # thin old hair: the shell's strands sparser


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
bun_v = max(small, key=lambda s: co[s, 1].mean()) if STYLE == "tied" else None   # she faces -Y: the bun is furthest back
skin_set = set(skin_v.tolist())
skin_polys = [list(p.vertices) for p in body_faces if p.vertices[0] in skin_set]
print(f"[warden/hair] {STYLE}: skin {len(skin_v)} verts, {len(small)} small parts")

w_hair = np.zeros(len(co))
w_hair[skin_v] = K._hair_np(orig[skin_v])
# round 3: the inside of the mouth (the base mesh's mouth bag) sits behind the face, where the scalp mask's angle
# round the head says "side of the head": it grew a hair shell, the pale striped band seen when Talk opens the jaw
_o = orig
IN_MOUTH = (np.abs(_o[:, 0]) < 0.034) & (_o[:, 2] > 1.452) & (_o[:, 2] < 1.532) & (_o[:, 1] > -0.126) & (_o[:, 1] < 0.0)
w_hair[IN_MOUTH] = 0.0
print(f"[people/hair] mouth: {int((IN_MOUTH & (K._hair_np(orig) > 0.01)).sum())} vertices kept out of the scalp mask")
scalp = skin_v[w_hair[skin_v] > 0.8]
# the skull's centre: a sphere through the scalp (least squares)
A = np.c_[2 * co[scalp], np.ones(len(scalp))]
sol = np.linalg.lstsq(A, (co[scalp] ** 2).sum(1), rcond=None)[0]
HC = sol[:3]
HR = math.sqrt(sol[3] + HC.dot(HC))
if bun_v is not None:
    BUN = co[bun_v].mean(0)
    bun_ext = (co[bun_v].max(0) - co[bun_v].min(0)) / 2
else:                                                         # no chignon: a point far behind the head (unused)
    BUN, bun_ext = HC + np.array([0.0, 0.3, -0.05]), np.full(3, 0.03)
w_beard = np.zeros(len(co))
if BEARD:
    w_beard[skin_v] = K.beard_full(orig[skin_v])
    w_beard[IN_MOUTH] = 0.0
w_must = np.zeros(len(co))
if MOUSTACHE:
    w_must[skin_v] = G.moustache(orig[skin_v])
w_brow = np.zeros(len(co))
w_brow[skin_v] = K.skin_masks(orig[skin_v])["hl_brow"]
thin = np.zeros(len(co))
thin[skin_v] = K.thinning(orig[skin_v])
nrm_v = np.empty(len(me.vertices) * 3)
me.vertices.foreach_get("normal", nrm_v)
nrm_v = nrm_v.reshape(-1, 3) @ M[:3, :3].T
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
def crossings(level):
    out = []
    for e in me.edges:
        i, j = e.vertices
        if i not in skin_set or j not in skin_set:
            continue
        a_, b_ = w_hair[i] - level, w_hair[j] - level
        if a_ * b_ < 0:
            f = a_ / (a_ - b_)
            out.append((co[i] + (co[j] - co[i]) * f, phi[i] + (phi[j] - phi[i]) * f, th[i] + (th[j] - th[i]) * f))
    return out


cross = crossings(0.6)      # the locks start here, a little inside the hairline: the soft edge in front is the
                            # scalp shell's fading band and the fine baby hairs


def hairline_roots(step):
    out = []
    for b0 in np.arange(-math.pi, math.pi, step):
        m = [c for c in cross if b0 <= c[1] < b0 + step and not in_ear(c[0], 0.003)]
        if m:
            out.append(min(m, key=lambda c: c[0][2]))           # the lowest crossing in the bin (not the ear's top rim)
    return out


LINE = hairline_roots(0.045)
cross = crossings(0.3)
FRONT = hairline_roots(0.03)                  # the very edge: baby hairs grow here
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


def walk(p0, flow, length, n_out, off0, off1, steps=16):
    """A short card's line over the skin from p0 along flow(p, normal) (unit, tangent), off0 -> off1 m off the skin."""
    pts = []
    p = np.array(p0, dtype=np.float64)
    for k in range(steps + 1):
        t = k / steps
        hit = bvh.find_nearest(Vector(p), 0.05)
        if hit[0] is None:
            return None
        q, nrm = np.array(hit[0]), unit(np.array(hit[1]))
        pts.append(q + nrm * (off0 + (off1 - off0) * t))
        d = flow(q, nrm)
        p = q + d * (length / steps)
    return HB.resample(np.array(pts), n_out)


def tangent(v, nrm):
    v = v - nrm * v.dot(nrm)
    return v


def crop_flow(q, nrm):
    """Short back and sides: combed back on top, back and down on the sides and the back."""
    up = max(0.0, nrm[2])
    return unit(tangent(np.array([0.0, 1.0, -0.65 * (1.0 - up) - 0.1]), nrm))


def beard_flow(q, nrm):
    """Down the face; under the jaw, back toward the neck."""
    d = tangent(np.array([0.0, 0.0, -1.0]), nrm)
    if np.linalg.norm(d) < 0.4:
        d = tangent(np.array([0.0, 1.0, -0.3]), nrm)
    return unit(d)


def surface_points(mask, lo, per_m2, seed):
    """Random points on the skin where mask > lo everywhere on the face: (positions, normals, mask, thinning)."""
    r = np.random.default_rng(seed)
    P, N, W, T = [], [], [], []
    for poly in skin_polys:
        if not all(mask[i] > lo for i in poly):
            continue
        for k in range(1, len(poly) - 1):
            tri = [poly[0], poly[k], poly[k + 1]]
            a, b, c = co[tri]
            area = 0.5 * np.linalg.norm(np.cross(b - a, c - a))
            for _ in range(r.poisson(area * per_m2)):
                u, v = r.random(2)
                if u + v > 1:
                    u, v = 1 - u, 1 - v
                wts = np.array([1 - u - v, u, v])
                P.append(wts @ co[tri])
                N.append(unit(wts @ nrm_v[tri]))
                W.append(wts @ mask[tri])
                T.append(wts @ thin[tri])
    return np.array(P), np.array(N), np.array(W), np.array(T)


def poisson(pts, spacing, seed):
    """Indices into pts at least `spacing` apart, in random order."""
    r = np.random.default_rng(seed)
    kd_ = kdtree.KDTree(len(pts))
    for i, p in enumerate(pts):
        kd_.insert(Vector(p), i)
    kd_.balance()
    taken = np.zeros(len(pts), bool)
    picked = []
    for i in r.permutation(len(pts)):
        if any(taken[j] for _, j, _ in kd_.find_range(Vector(pts[i]), spacing)):
            continue
        taken[i] = True
        picked.append(i)
    return picked


if STYLE == "tied":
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
    # baby hairs: short, fine, sparse cards right at the hairline (front and temples), emerging from the skin and
    # lying back into the locks; two staggered rows so the edge fades instead of stopping
    for row, (step, back) in enumerate(((1, 0.0), (2, 0.0025))):
        for (p, ph, t_) in FRONT[::step]:
            if t_ > 1.75:
                continue                                      # the nape keeps its own loose strands
            full = path(p, 0.0007, 40)
            seg = np.linalg.norm(np.diff(full, axis=0), axis=1)
            cum = np.concatenate([[0], np.cumsum(seg)])
            a0 = int(np.searchsorted(cum, back))
            a1 = int(np.searchsorted(cum, back + rng.uniform(0.010, 0.017)))
            if a1 - a0 < 2:
                continue
            line = HB.resample(full[a0:a1 + 1], 4)
            add(line, rng.uniform(0.005, 0.008), 0.004, "baby", 7, (rng.uniform(0.5, 0.62), VC), rng.uniform(-0.25, 0.25))
elif STYLE == "bob70":
    # a 1970s collar-length layered cut, parted on one side: each lock is combed from its root over the skull, away
    # from the part (the fringe swept back to the side above the ear), then falls to the collar with a little flick
    # out; kept off the face, the ears and the neck by the skin's surface
    part_x = HC[0] + PART * 0.022 * C.SCALE
    z_jaw, z_nape = C.place((0.0, -0.05, 1.462)).z, C.place((0.0, 0.05, 1.438)).z

    def polar(p):
        r = p - HC
        return math.atan2(r[0], -r[1]), math.asin(np.clip(r[2] / np.linalg.norm(r), -1, 1))

    def dir_of(phi, el):
        return unit(np.array([math.sin(phi) * math.cos(el), -math.cos(phi) * math.cos(el), math.sin(el)]))

    def fall_path(root, phiT, elT, z_end, off, n_out, flick=0.010):
        d0, dT = unit(root - HC), dir_of(phiT, elT)
        pts = []
        for t in np.linspace(0, 1, 26):
            d = slerp(d0, dT, t)
            pts.append(HC + d * (surface(d) + off * min(1.0, 0.25 + t * 3.0)))
        E = pts[-1]
        out_h = unit(np.array([E[0] - HC[0], E[1] - HC[1], 0.0]))
        L = E[2] - z_end
        if L > 0.004:
            k = max(4, int(L / 0.007))
            for i in range(1, k + 1):
                u = i / k
                p = E + np.array([0.0, 0.0, -L * u]) + out_h * (off * 0.35 * math.sin(math.pi * u) + flick * u ** 3)
                hit = bvh.find_nearest(Vector(p), 0.08)
                if hit[0] is not None:
                    q, nrm = np.array(hit[0]), unit(np.array(hit[1]))
                    gap = 0.004 + off * 0.6
                    if (p - q).dot(nrm) < gap:
                        p = q + nrm * gap
                pts.append(p)
        return resample_root(np.array(pts), n_out, 1.2)

    def part_at(p):
        """Round 5: the part's x where p is: a comb parting wanders 1-3 mm (round 4: a ruler-straight line)."""
        t = p[1] - HC[1]
        return part_x + 0.0022 * math.sin(t * 260.0 + 0.7) + 0.0011 * math.sin(t * 610.0 + 2.1)

    CROSS = {}

    def target(p):
        phi, el = polar(p)
        s_ = 1.0 if (PART == 0.0 and p[0] >= HC[0]) or (PART != 0.0 and p[0] > part_at(p)) else -1.0
        # round 5: a few locks rooted next to the part are combed over it (the part is not a seam between two shells)
        key = tuple(np.round(p, 5))
        if PART != 0.0 and abs(p[0] - part_at(p)) < 0.012 and (p - HC)[2] > 0.02:
            if key not in CROSS:
                CROSS[key] = rng.uniform() < 0.30
            if CROSS[key]:
                s_ = -s_
        if abs(phi) < 0.95 and el > 0.05:                       # front: swept back to the side, above the ear
            return s_ * rng.uniform(1.45, 1.85), rng.uniform(-0.09, 0.05), z_jaw + rng.uniform(-0.004, 0.012)   # (round 2: higher, off the brow)
        if abs(phi) < 2.25:                                     # sides: down, a little back
            return phi + s_ * rng.uniform(0.05, 0.22), min(el, 0.0) - rng.uniform(0.12, 0.25), z_jaw + rng.uniform(-0.008, 0.008)
        return phi * rng.uniform(0.97, 1.0), min(el, -0.2) - rng.uniform(0.1, 0.2), z_nape + rng.uniform(-0.004, 0.01)

    roots = [r[0] for r in ROOTS] + list(MID)
    for el in np.linspace(0.15, 1.5, 16):                       # along the part line, both sides, from the hairline
        for side_off in (-0.0018, 0.0018):
            wob = 0.0022 * math.sin(el * 7.0 + 0.7) + 0.0011 * math.sin(el * 17.0 + 2.1)
            d = unit(np.array([part_x + side_off + wob - HC[0], -math.cos(el), math.sin(el)]))
            roots.append(HC + d * surface(d))

    def near_part(p):
        """0 on the part line, 1 from 2.5 cm away: locks there lie flat on the scalp, so the part is a fine line of
        scalp (round 2: it was a bare wedge where the locks lifted off both sides)."""
        return float(smoothstep(0.0, 0.025, abs(p[0] - part_at(p)))) if PART != 0.0 and (p - HC)[2] > 0.02 else 1.0
    for p in roots:
        phiT, elT, zE = target(p)
        npart = near_part(p)
        lift = 0.0022 + (rng.uniform(0.0055, 0.010) - 0.0022) * npart
        # round 5: next to the part the locks are narrow (the edge along the part is strands, not one card's side)
        wk = 0.45 + 0.55 * npart
        add(fall_path(p, phiT, elT, zE, lift, 9), rng.uniform(0.022, 0.028) * wk, 0.012 * wk, "lock",
            int(rng.choice((2, 3, 4, 5, 6))))
    for j_, p in enumerate(roots[::2]):                        # the under-layer, close to the scalp, wide
        if j_ % 12 == 11:
            continue                                            # round 5: ~8 % fewer (budget for the edge below)
        phiT, elT, zE = target(p)
        add(fall_path(p, phiT, elT, zE + 0.006, 0.0022, 7, 0.004), 0.032, 0.02, "under", int(rng.choice((0, 1))))
    for j in rng.choice(len(roots), 14, replace=False):         # loose strands (round 5: 14, some well off the
        phiT, elT, zE = target(roots[j])                        # shape: the outline is hair, not a helmet's shell)
        add(fall_path(roots[j], phiT, elT, zE - rng.uniform(0.0, 0.015), rng.uniform(0.010, 0.022), 9, 0.016), 0.006, 0.004,
            "stray", 7)
    # round 5: baby hairs and short fine wisps along the front hairline (forehead and temples), lying back into the
    # locks' direction: the edge of the hair fades instead of starting at a cut line
    nb = 0
    for k_, (p, ph, t_) in enumerate(FRONT):
        phi_, el_ = polar(p)
        if abs(phi_) > 1.3 or el_ < -0.25 or k_ % 3:
            continue
        phiT, elT, zE = target(p)
        full = fall_path(p, phiT, elT, zE, 0.0008, 40)
        seg = np.linalg.norm(np.diff(full, axis=0), axis=1)
        cum = np.concatenate([[0], np.cumsum(seg)])
        a1 = int(np.searchsorted(cum, rng.uniform(0.009, 0.016)))
        if a1 < 2:
            continue
        add(HB.resample(full[:a1 + 1], 4), rng.uniform(0.004, 0.0065), 0.003, "baby", 7, (rng.uniform(0.5, 0.62), VC),
            rng.uniform(-0.25, 0.25))
        nb += 1
    # round 5: short wisps lying across the part line (no ruled edge where the two sides meet)
    if PART != 0.0:
        for el in np.linspace(0.25, 1.2, 8):
            d = unit(np.array([part_x - HC[0] + rng.uniform(-0.004, 0.004), -math.cos(el), math.sin(el)]))
            p = HC + d * surface(d)
            phiT, elT, zE = target(p)
            full = fall_path(p, phiT, elT, zE, 0.0012, 40)
            seg = np.linalg.norm(np.diff(full, axis=0), axis=1)
            cum = np.concatenate([[0], np.cumsum(seg)])
            a1 = int(np.searchsorted(cum, rng.uniform(0.018, 0.03)))
            if a1 >= 2:
                add(HB.resample(full[:a1 + 1], 4), rng.uniform(0.004, 0.006), 0.003, "baby", 7, (rng.uniform(0.5, 0.62), VC),
                    rng.uniform(-0.25, 0.25))
                nb += 1
    print(f"[people/hair] bob70: {nb} baby hairs at the front hairline, {sum(CROSS.values())} locks across the part")
elif STYLE == "curlers":
    # set in curlers: the shell carries the set hair; a few wisps escape at the nape and the temples
    nape = [r for r in ROOTS if r[2] > 2.5]
    for r in [nape[j] for j in rng.choice(len(nape), min(6, len(nape)), replace=False)]:
        add(curl_path(r[0], np.array([rng.uniform(-0.3, 0.3), 0.15, -1.0]), rng.uniform(0.018, 0.03), 5, 0.002, 0.004), 0.007, 0.004, "fly", 7)
    for side in (1.0, -1.0):
        tem = [r for r in ROOTS if 1.05 < r[2] < 1.42 and np.sign(r[1]) == side]
        for r in [tem[j] for j in rng.choice(len(tem), min(2, len(tem)), replace=False)] if tem else []:
            add(curl_path(r[0], np.array([0.25 * side, 0.12, -1.0]), rng.uniform(0.02, 0.035), 6, curl=0.5), 0.006, 0.004, "fly", 7)
else:
    # a real short crop (coily: close tight coils, shorter and denser): overlapping short cards lying close to the scalp, each root tucked under the one before
    # (shingled, like the hair itself), longer on top; the crown thins where the Senior Warden's hair is going
    P, N, W, T = surface_points(w_hair, 0.82, 60000, 7)
    coily = STYLE == "coily"
    thin_old = STYLE == "receding"          # round 2: an old man's thin hair, combed straight back, scalp showing
    for k in poisson(P, 0.0062 if coily else (0.0082 if STYLE == "crop" else 0.0105), 7):
        p, n = P[k], N[k]
        if in_ear(p, 0.004) or (T[k] > 0.25 and rng.random() < T[k] * 1.3):
            continue
        top = n[2] > 0.55
        if thin_old and rng.random() < (0.45 if top else 0.2):
            continue
        L = rng.uniform(0.020, 0.028) if top else rng.uniform(0.012, 0.017)
        if coily:
            L = rng.uniform(0.006, 0.010)
        if thin_old:
            L = rng.uniform(0.030, 0.042) if top else rng.uniform(0.016, 0.022)
        start = p - crop_flow(p, n) * L * 0.3
        lift = 0.0026 if (STYLE == "crop" and top) else (0.0011 if coily else (0.0012 if thin_old else 0.0018))
        line = walk(start, crop_flow, L, 4, 0.0005, lift)
        if line is None or any(in_ear(q, 0.002) for q in line):
            continue
        add(line, rng.uniform(0.013, 0.019) * (0.75 if coily else 1.0), rng.uniform(0.010, 0.014) * (0.75 if coily else 1.0), "crop", int(rng.integers(0, 7)),
            (rng.uniform(0.6, 0.7), VC), rng.uniform(-0.08, 0.08))
if BEARD:
    # a short full beard: little cards lying down the face (back under the jaw), the same shingling
    P, N, W, T = surface_points(w_beard, 0.6, 60000, 11)
    for k in poisson(P, 0.0075, 11):
        L = rng.uniform(0.008, 0.012)
        line = walk(P[k], beard_flow, L, 3, 0.0004, 0.0016)
        if line is None:
            continue
        add(line, rng.uniform(0.010, 0.014), rng.uniform(0.008, 0.011), "beard", int(rng.integers(0, 7)),
            (rng.uniform(0.55, 0.65), VC), rng.uniform(-0.1, 0.1))


if MOUSTACHE:
    # a neat moustache: short fine cards lying flat, down and out from the middle of the upper lip. Round 3: thinner
    # and sparser (round 2's 4 mm cards every 2.2 mm stood up as a grey brush), the strands' darker root half of the
    # atlas (grey-black with the atlas's own grey strands as flecks), and no tip below the top of the upper lip
    P, N, W, T = surface_points(w_must, 0.5, 300000, 13)
    near_must = np.nonzero(w_must > 0.01)[0]
    kd_m = kdtree.KDTree(len(near_must))
    for j, vi in enumerate(near_must):
        kd_m.insert(Vector(co[vi]), j)
    kd_m.balance()

    def on_moustache(q):
        _, j, _ = kd_m.find(Vector(q))
        return w_must[near_must[j]] > 0.3

    def must_flow(q, nrm):
        side = 1.0 if q[0] > HC[0] else -1.0
        return unit(tangent(np.array([0.45 * side, -0.05, -1.0]), nrm))
    n_must = 0
    for k in poisson(P, 0.0024, 13):
        line = walk(P[k], must_flow, rng.uniform(0.0035, 0.0055), 3, 0.00012, 0.0004)
        if line is None:
            continue
        if not on_moustache(line[-1]):
            continue                                            # it would hang over the lip
        add(line, rng.uniform(0.0022, 0.0029), 0.0016, "beard", int(rng.integers(2, 6)), (rng.uniform(0.95, 1.0), 0.5),
            rng.uniform(-0.08, 0.08))
        n_must += 1
    print(f"[people/hair] moustache: {n_must} cards")

# brows: fine short cards along the brow, inner hairs upward, the rest outward along the arch
P, N, W, T = surface_points(w_brow, 0.45, 160000, 17)
c_eyes = [np.array(C.place(e)) for e in C.EYES]


def brow_flow(q, nrm):
    side = 1.0 if q[0] > HC[0] else -1.0
    e = min(c_eyes, key=lambda c: abs(c[0] - q[0]))
    inner = smoothstep(0.012, 0.004, abs(q[0] - e[0] + side * 0.013))       # near the nose end of the brow
    return unit(tangent(np.array([side * (1.0 - 0.7 * inner), -0.05, 0.25 * inner - 0.08]), nrm))


for k in poisson(P, 0.0026, 17):
    line = walk(P[k], brow_flow, rng.uniform(0.006, 0.0085), 3, 0.0003, 0.0010)
    if line is not None:
        add(line, rng.uniform(0.0035, 0.0045), 0.0028, "brow", int(rng.choice((4, 5, 6))), (rng.uniform(0.62, 0.72), VC),
            rng.uniform(-0.15, 0.15))
# upper lashes: small curved cards along each lid margin: the margin is found by rays from the front (the lowest
# point still on the lid, above the opening), the lashes run forward and a little down, then curl up. Round 5: along the
# MEASURED opening, corner to corner (round 4 spread them +-11 mm round C.EYES, 3 mm toward the temple: none at the inner
# third, some past the outer corner), longer and denser toward the outer corner as real lashes are
EYES_D = EL.load(scene)
ES = EL.scale()
for ed in (EYES_D or []):
    c = np.array(ed["c"])
    x0, x1 = ed["corners"]
    side = 1.0 if c[0] > 0 else -1.0
    for t_ in np.linspace(0.06, 0.96, 10):
        dx = x0 + (x1 - x0) * t_
        outer = (dx * side - min(x0 * side, x1 * side)) / max(1e-6, abs(x1 - x0))   # 0 inner .. 1 outer corner
        prev, margin = None, None
        for z in np.linspace(c[2] + 0.012 * ES, c[2] - 0.003 * ES, 60):
            hit = bvh.ray_cast(Vector((c[0] + dx, c[1] - 0.06, z)), Vector((0, 1, 0)), 0.12)
            y = hit[0].y if hit[0] is not None else None
            if prev is not None and (y is None or y > prev[1] + 0.004):
                margin = prev
                break
            prev = (z, y) if y is not None else prev
        if margin is None:
            continue
        root = np.array([c[0] + dx, margin[1] - 0.0003, margin[0] + 0.0002])
        L = (0.0060 + 0.0045 * outer ** 0.8) * ES
        fwd = unit(np.array([0.35 * side * (outer - 0.4), -1.0, -0.18]))
        pts = [root + fwd * L * v + np.array([0, 0, 1.0]) * L * (0.55 * v * v) for v in np.linspace(0, 1, 5)]
        add(np.array(pts), 0.0030 + 0.0010 * outer, 0.0026, "lash", 5, (rng.uniform(0.55, 0.65), VC), 0.0)

if CAP:
    band_z = CAP[2]
    before = len(SPECS)
    SPECS = [sp for sp in SPECS if sp[3] in ("brow", "lash", "beard") or float(np.max(sp[0][:, 2])) < band_z - 0.004]
    print(f"[people/hair] under the cap: {before - len(SPECS)} cards dropped")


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
            out = unit(p - (BUN if bun else HC)) if layer != "lash" else np.array([0.0, 0.0, 1.0])   # lashes: a flat fan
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
        # the scalp (and beard) shell: the skin under the hair, ~1 mm out, textured as fine hair (between the cards
        # you see more hair and shadow, never a flat patch). Toward the hairline it thins out: the strands' sparse,
        # tapered tips as the mask falls, so the edge fades into the skin instead of stopping (the old painted line).
        for mask, lo_w, off, kind in ((w_hair, 0.22, 0.001, "scalp"), (w_beard, 0.15, 0.0008, "beard")):
            # every face the hair mask touches, the outermost ones with zero density at their outer corners
            polys = [poly for poly in skin_polys if any(mask[i] > lo_w + 0.1 for i in poly)
                     and not (CAP and all(co[i][2] > CAP[2] + 0.004 for i in poly))]
            if not polys:
                continue
            vmap = {}

            def face_uvs(poly):
                # each face gets its own little patch of strands, laid along the combing flow at true scale (no
                # stretching anywhere, however the head curves); its density follows the mask: full inside, thinning
                # to the strands' sparse tips toward the edge
                c = co[poly].mean(0)
                n = unit(nrm_v[poly].mean(0))
                fl = (crop_flow if kind == "scalp" else beard_flow)(c, n) if STYLE not in ("tied", "bob70") or kind == "beard" else \
                    unit(tangent(unit(BUN - c), n))
                sd = np.cross(n, fl)
                variant = int(rng.integers(0, 2))                          # the dense, evenly spread variants
                u_mid = (variant + 0.5) / VARIANTS + rng.uniform(-0.12, 0.12) / VARIANTS
                out = []
                for i in poly:
                    dens = float(smoothstep(lo_w, 0.95, mask[i])) * SHELL_DENS
                    r = co[i] - c
                    u = u_mid + r.dot(sd) * (0.3 / VARIANTS) / 0.012          # 12 mm across = 0.3 of a variant column
                    v = VC + dens * (0.82 - VC - r.dot(fl) * 0.1 / 0.012)            # 0 density: empty tips
                    # never past the column's empty border (a face there would be a hole) nor into the root rows
                    out.append((min((variant + 0.86) / VARIANTS, max((variant + 0.14) / VARIANTS, u)), min(0.9, max(VC, v))))
                return out
            for poly in polys:
                vs = []
                for i in poly:
                    if i not in vmap:
                        vmap[i] = bm.verts.new(Vector(co[i] + nrm_v[i] * off))
                        meta.append((0.0, False, "shell"))
                    vs.append(vmap[i])
                try:
                    f = bm.faces.new(vs)
                except ValueError:
                    continue
                f.smooth = True
                f.material_index = 1                    # M_<Tag>_HairShell: alpha-blended, so the fading edge is soft
                for loop, uv in zip(f.loops, face_uvs(poly)):
                    loop[uvl].uv = uv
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
    pin = kd_skin.find(Vector(BUN - BACK * SY * 0.9))[1] if STYLE == "tied" else None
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


def material(name=None):
    name = name or f"M_{C.TAG}_Hair"
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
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
HC_SRGB = [[int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)] for h in PC.HAIR["colour"]]
grey = float(PC.HAIR.get("grey", 0.05))
ATLAS = dict(gloss=(0.10, 0.20) if STYLE not in ("bob70", "tied") else (0.13, 0.24), palette=tuple(HC_SRGB),
             grey_strands=min(0.6, grey * 0.6), tip_grey=0.02 + 0.1 * grey, seed=sum(ord(c) for c in PC.TAG) + 7)
WAVE = {"coily": 2.6, "curlers": 1.4, "bob70": 0.7}.get(STYLE, 0.45)
HB.save_textures(TEX, size=2048, prefix=f"T_{C.TAG}_Hair", out_size=1024,
                 plan={0: (140, 0.2, 1.1), 1: (140, 0.25, 1.1), 2: (115, 0.35, 0.9), 3: (115, 0.4, 0.9),
                       4: (100, 0.45, 0.85), 5: (100, 0.4, 0.85), 6: (75, 0.3, 0.8), 7: (5, 0.0, 0.7)},
                 wave=WAVE, root_stagger=0.14, **ATLAS)
mat = material()
shell_mat = material(f"M_{C.TAG}_HairShell")    # the same atlas, blended (WardenSetup makes it transparent in Unity)
FACE_LAYERS = ("brow", "lash", "beard")
if STYLE in ("tied", "bob70"):
    lods = (
        (0, lambda layer, i: True, 1.0),
        (1, lambda layer, i: layer in ("under", "bun0", "bun1", "bun2", "bun4", "beard") or (layer in ("lock", "brow") and i % 2 == 0), 0.75),
        (2, lambda layer, i: (layer == "under" and i % 2 == 0) or layer in ("bun0", "bun1") and i % 2 == 0, 0.5),
    )
else:
    lods = (
        (0, lambda layer, i: True, 1.0),
        (1, lambda layer, i: layer != "lash" and i % 2 == 0, 1.0),
        (2, lambda layer, i: False, 1.0),                       # the shell alone (with its fading edge)
    )
built = []
for lod, keep, seg in lods:
    obj, tris, tips, layers = build(keep, f"SK_{C.TAG}_Hair_LOD{lod}", seg)
    obj.data.materials.append(mat)
    obj.data.materials.append(shell_mat)
    built.append((obj, tris, tips, layers))
    if lod < 2:
        FS.add_shapes(obj, everything=True, lid_mask=[1.0 if lay == "lash" else 0.0 for lay in layers])
        # brows and lashes follow the face; only the lashes ride the lids (round 5: a low brow's cards were dragged
        # down onto a closed lid)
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
for act in [a for a in bpy.data.actions if a.name.startswith("Person_")]:
    rig.animation_data.action = act
    f0, f1 = (int(x) for x in act.frame_range)
    worst_cloth = worst_skin = 0.0
    n_cloth = n_skin = 0
    by_layer = {}
    floor = 9.0
    for f in range(f0, f1 + 1, 6):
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
if rig.animation_data and "Person_Idle" in bpy.data.actions:
    rig.animation_data.action = bpy.data.actions["Person_Idle"]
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
    path_mode="STRIP", use_mesh_modifiers=False)
info_path = FBX.parent / f"SK_{C.TAG}.json"
info = json.loads(info_path.read_text()) if info_path.exists() else {}
info.setdefault("triangles", {})
for o, tris, _, _ in built:
    info["triangles"][o.name] = tris
info["hair"] = {"cards": {layer: sum(1 for s in SPECS if s[3] == layer) for layer in sorted({s[3] for s in SPECS})},
                "atlas": f"T_{C.TAG}_Hair_A/_N/_MS 1024 (drawn at 2048)", "clip_checks": report}
info_path.write_text(json.dumps(info, indent=2) + "\n")
print(f"[people/hair] -> {FBX}")
