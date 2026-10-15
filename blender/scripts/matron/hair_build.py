"""The Matron's hair as cards a phone can draw, built from the hero hair curves (shared by hair_cards.py in the
Matron pipeline and hair_update.py, which swaps new cards into the finished game asset).

Up close (the binding at 1.3 m, the capture scare at 0.6 m) long hair reads real only if no card edge and no repeat
shows. So:
  * three layers of cards from the 6,000 hero strands: an inner layer of wide, dense clumps just over the scalp and
    shoulders (it hides the head and gives the mass), an outer layer of narrower clumps (the wet, matted locks), and
    single flyaway strands that break the silhouette;
  * every card is a curved ribbon along its clump's mean strand, rooted 5 mm inside the scalp, turned a little about
    its own length (no two cards face the same way, so no flat sheets) and narrowing to the tip;
  * one 2048 atlas of eight strand-clump variants (own work, drawn here): strands 1-2 px wide with anti-aliased
    edges and tapered tips, clumping toward wet points, a few flyaways; nothing within 12 % of a variant's border, so a
    card's edge is never visible; cards pick a variant and a mirror at random;
  * colour darkens toward the roots; a strand-cylinder normal map gives highlights that run along the hair, and a
    smoothness map makes the wet clumps shine and the dry ends dull.
"""
from __future__ import annotations

import math

import bmesh
import bpy
import numpy as np
from mathutils import Vector

VARIANTS = 8
SEG = 9
V_CARD = 0.06       # cards use v in [V_CARD, 1]; v < 0.02 is a solid under-colour strip for the scalp shell
V_SHELL = (0.004, 0.016)


def kmeans(feat, k, iters=10, seed=1979):
    rng = np.random.default_rng(seed)
    cent = feat[rng.choice(len(feat), k, replace=False)].copy()
    lab = np.zeros(len(feat), dtype=np.int64)
    for _ in range(iters):
        for a in range(0, len(feat), 1000):
            d = ((feat[a:a + 1000, None, :] - cent[None, :, :]) ** 2).sum(-1)
            lab[a:a + 1000] = np.argmin(d, axis=1)
        for j in range(k):
            m = lab == j
            if m.any():
                cent[j] = feat[m].mean(0)
    return lab


def resample(line, n):
    seg = np.linalg.norm(np.diff(line, axis=0), axis=1)
    s = np.concatenate([[0], np.cumsum(seg)])
    t = np.linspace(0, s[-1], n)
    return np.stack([np.interp(t, s, line[:, i]) for i in range(3)], axis=1)


def strands_of(hair_obj):
    pts = np.array([hair_obj.matrix_world @ p.position for p in hair_obj.data.points])
    n = len(hair_obj.data.curves[0].points)
    return pts.reshape(-1, n, 3)


def over_face(line, head_c):
    """Does a card's line pass in front of her face (she faces -Y)?"""
    rel = line - head_c
    return bool(((rel[:, 1] < -0.07) & (np.abs(rel[:, 0]) < 0.05) & (rel[:, 2] > -0.13) & (rel[:, 2] < 0.04)).any())


def card_specs(strands, rng, head_c):
    """[(line (SEG+1, 3), width, layer, variant, offset)] for the three layers. Locks that fall in front of her face
    use the sparse variants and stay narrow: the face shows through strands, it is never behind a curtain."""
    n = strands.shape[1]
    specs = []
    root, mid, tip = strands[:, 0], strands[:, n // 2], strands[:, -1]
    for layer, k, feat, wclip, offset, variants in (
            ("inner", 260, np.concatenate([root, mid * 1.5], 1), (0.014, 0.030), -0.002, (0, 1)),
            ("outer", 420, np.concatenate([root, mid * 1.5, tip * 0.6], 1), (0.007, 0.016), 0.0015, (2, 3, 4, 5, 6))):
        lab = kmeans(feat, k, seed=1979 + len(specs))
        for j in range(k):
            members = strands[lab == j]
            if len(members) == 0:
                continue
            line = resample(members.mean(0), SEG + 1)
            spread = np.linalg.norm(members[:, n // 2] - members.mean(0)[n // 2], axis=1)
            width = float(np.clip(2.0 * np.percentile(spread, 70), *wclip))
            variant = int(rng.choice(variants))
            if over_face(line, head_c):
                if rng.random() > 0.3:
                    continue                    # her face stays visible through a parting (the glimpse needs it)
                variant, width, offset = 7, min(width, 0.006), 0.0
            specs.append((line, width, layer, variant, offset))
    # the crown: cards lying on the top of the scalp from the parting and whorl, following the strands' first stretch
    # before they fall (the bowed binding shows her from above); wide at the root, layered over the shell
    rel_root = root - head_c
    top = rel_root[:, 2] > -0.01
    tops = strands[top]
    if len(tops) > 300:
        lab = kmeans(np.concatenate([tops[:, 0] * 2.0, tops[:, n // 5]], 1), 320, seed=4242)
        for j in range(320):
            members = tops[lab == j]
            if len(members) == 0:
                continue
            mean = members.mean(0)
            seglen = np.linalg.norm(np.diff(mean, axis=0), axis=1)
            cum = np.concatenate([[0], np.cumsum(seglen)])
            cut = int(np.searchsorted(cum, min(cum[-1], rng.uniform(0.12, 0.2))))
            line = resample(mean[:max(cut, 3) + 1], SEG + 1)
            spread = np.linalg.norm(members[:, n // 8] - mean[n // 8], axis=1)
            width = float(np.clip(2.6 * np.percentile(spread, 75), 0.016, 0.03))
            rel_end = line[-1] - head_c
            if over_face(line, head_c) or (rel_end[1] < -0.09 and rel_end[2] < 0.12):
                continue                                  # the crown lies back from the face; the fringe is the locks'
            specs.append((line, width, "crown", int(rng.choice((0, 1, 2))), 0.007))   # over the 4 mm shell
    for i in rng.choice(len(strands), 110, replace=False):            # flyaways: single strands, lifted off the mass
        line = resample(strands[i], SEG + 1)
        specs.append((line, float(rng.uniform(0.0035, 0.006)), "fly", 7, 0.004))
    return specs


def build_cards(specs, head_c, name, keep=lambda spec, i: True, seed=1979):
    """One mesh of ribbons; returns (object, tip fraction per vertex)."""
    rng = np.random.default_rng(seed)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    tips = []
    for ci, spec in enumerate(specs):
        if not keep(spec, ci):
            continue
        line, width, layer, variant, offset = spec
        twist0 = rng.uniform(-0.45, 0.45) * (0.3 if layer == "crown" else 1.0)     # crown cards lie on the scalp
        curl = rng.uniform(-0.3, 0.3) * (0.3 if layer == "crown" else 1.0)
        flip = rng.random() < 0.5
        u0, u1 = variant / VARIANTS, (variant + 1) / VARIANTS
        if flip:
            u0, u1 = u1, u0
        # bury the root: one point 5 mm back into the scalp
        out0 = line[0] - head_c
        out0 /= np.linalg.norm(out0) + 1e-9
        pts = np.vstack([line[0] - out0 * (0.002 if layer == "crown" else 0.005), line])
        npt = len(pts)
        rows = []
        for i, p in enumerate(pts):
            t = i / (npt - 1)
            tang = pts[min(i + 1, npt - 1)] - pts[max(i - 1, 0)]
            tang /= np.linalg.norm(tang) + 1e-9
            out = p - head_c
            out -= tang * out.dot(tang)
            out /= np.linalg.norm(out) + 1e-9
            side = np.cross(tang, out)
            a = twist0 + curl * t
            side = side * math.cos(a) + out * math.sin(a)
            if layer == "crown":
                w = width * (1.0 - 0.9 * t ** 1.5)                             # wide from the root, tapering out
            else:
                w = width * (0.75 + 0.25 * min(1.0, t * 4)) * (1.0 - 0.55 * t)    # narrow at the scalp and the tip
            c = p + out * (offset if layer == "crown" else offset * min(1.0, t * 3))
            rows.append((bm.verts.new(c - side * w / 2), bm.verts.new(c + side * w / 2)))
            tips += [t, t]
        for i in range(npt - 1):
            (a0, b0), (a1, b1) = rows[i], rows[i + 1]
            f = bm.faces.new((a0, b0, b1, a1))
            v0 = 1.0 - (1.0 - V_CARD) * i / (npt - 1)
            v1 = 1.0 - (1.0 - V_CARD) * (i + 1) / (npt - 1)
            for loop, (uu, vv) in zip(f.loops, ((u0, v0), (u1, v0), (u1, v1), (u0, v1))):
                loop[uv].uv = (uu, vv)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = True
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    return obj, tips


def skin_cards(obj, tips, rig, names=("head", "neck_upper", "chest")):
    """Roots ride the head; the ends lag toward the neck and chest so long hair swings with the body."""
    for n in names:
        obj.vertex_groups.new(name=n)
    for v, t in zip(obj.data.vertices, tips):
        obj.vertex_groups[names[0]].add([v.index], 1.0 - 0.85 * t, "REPLACE")
        obj.vertex_groups[names[1]].add([v.index], 0.25 * t, "REPLACE")
        obj.vertex_groups[names[2]].add([v.index], 0.6 * t, "REPLACE")
    m = obj.modifiers.new("Armature", "ARMATURE")
    m.object = rig
    obj.parent = rig


# ------------------------------------------------------------------ the strand atlas

def _srgb_to_lin(c):
    c = np.asarray(c, dtype=np.float64)
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


MATRON_PALETTE = ([0.055, 0.045, 0.038], [0.11, 0.085, 0.066], [0.16, 0.15, 0.14])
MATRON_PLAN = {0: (150, 0.35, 1.6), 1: (150, 0.35, 1.6), 2: (90, 0.7, 1.3), 3: (90, 0.75, 1.3), 4: (75, 0.8, 1.2),
               5: (75, 0.75, 1.2), 6: (40, 0.6, 1.0), 7: (4, 0.0, 0.9)}


def strand_textures(size=2048, seed=1979, palette=MATRON_PALETTE, plan=None, grey_strands=0.0, wave=1.0,
                    tip_grey=0.25, gloss=(0.32, 0.55), root_stagger=0.0):
    """RGBA albedo, tangent normal and metallic/smoothness, eight variants side by side; row 0 = tips (v = 0).
    palette: sRGB (dark, brown, grey); plan: variant -> (strands, clumping, max half-width px); grey_strands: the
    share of whole strands drawn grey (a little grey in dark hair); wave: scale of the strands' sideways wander;
    root_stagger: strands start up to this far (v) below the card's root, so a card's root edge is ragged, not cut.
    The defaults are the Matron's (her atlas is unchanged)."""
    rng = np.random.default_rng(seed)
    H, Wt = size, size
    cw = Wt // VARIANTS
    alpha = np.zeros((H, Wt))
    col = np.zeros((H, Wt, 3))
    nx = np.zeros((H, Wt))
    smooth = np.zeros((H, Wt))
    rows_v = np.linspace(0.0, 1.0, H)
    ys = np.clip((rows_v - V_CARD) / (1.0 - V_CARD), 0.0, 1.0)     # 0 = tip, 1 = root (cards use v >= V_CARD)
    off = np.arange(-4, 5)
    dark = _srgb_to_lin(palette[0])
    brown = _srgb_to_lin(palette[1])
    grey = _srgb_to_lin(palette[2])
    plan = plan or MATRON_PLAN
    for v in range(VARIANTS):
        count, clump, wmax = plan[v]
        x0 = v * cw
        lo, hi = x0 + 0.16 * cw, x0 + 0.84 * cw
        centres = rng.uniform(lo + 0.08 * cw, hi - 0.08 * cw, size=max(1, int(rng.integers(2, 5))))
        for _ in range(count):
            xr = lo + (hi - lo) * rng.beta(2.2, 2.2)       # thinner toward the card's sides
            length = rng.uniform(0.55, 1.0) if v != 7 else rng.uniform(0.7, 1.0)
            end = 1.0 - length                                       # the strand runs from the root down to here
            cc = centres[int(rng.integers(len(centres)))]
            k = clump * rng.uniform(0.6, 1.0)
            w_amp = (rng.uniform(1.0, 4.0) if v != 7 else rng.uniform(6.0, 14.0)) * wave
            w_freq = rng.uniform(2.0, 7.0)
            ph = rng.uniform(0, 6.28)
            to_tip = np.clip((1.0 - ys) / max(length, 1e-3), 0, 1)  # 0 at the root, 1 at this strand's end
            xc = xr + (cc - xr) * k * to_tip ** 1.5 + w_amp * np.sin(ys * w_freq * 6.28 + ph) * to_tip
            xc = np.clip(xc, x0 + 6, x0 + cw - 7)          # only a guard: strands start inside and clump inward
            half = rng.uniform(0.5, 1.0) * wmax * (1.0 - 0.85 * np.clip((to_tip - 0.8) / 0.2, 0, 1))   # tapered tip
            live = (ys >= end) & (rows_v >= V_CARD)
            if root_stagger > 0:
                live &= ys <= 1.0 - rng.uniform(0.0, root_stagger) * rng.random() ** 0.5
            tone = rng.uniform(0.0, 1.0)
            base = dark * (1 - tone) + brown * tone
            if grey_strands > 0 and rng.random() < grey_strands:
                base = grey * rng.uniform(0.8, 1.05)                  # a grey hair among the brown
            gl = rng.uniform(*gloss)
            xi = np.floor(xc).astype(int)
            for o in off:
                px = np.clip(xi + o, x0, x0 + cw - 1)
                d = np.abs(px + 0.5 - xc)
                a = np.clip(half + 0.5 - d, 0.0, 1.0) * live
                rows = np.arange(H)
                cur = alpha[rows, px]
                take = a > cur
                alpha[rows, px] = np.maximum(cur, a)
                rootdark = 0.55 + 0.45 * to_tip                       # roots darker, ends a touch lighter/greyer
                c = base[None, :] * rootdark[:, None] + grey[None, :] * (tip_grey * to_tip ** 2)[:, None]
                col[rows[take], px[take]] = c[take]
                u = np.clip((px + 0.5 - xc) / np.maximum(half, 0.3), -1, 1)
                nx[rows[take], px[take]] = u[take]
                smooth[rows[take], px[take]] = (gl * (1.0 - 0.35 * to_tip))[take]
    alpha = np.clip(alpha, 0, 1)
    # the scalp shell's strip: plain dark under-colour, no strands drawn (seen only between roots)
    strip = rows_v < 0.02
    alpha[strip] = 1.0
    col[strip] = dark * 0.35                       # reads as the shadow between strands, not as a surface
    nx[strip] = 0.0
    smooth[strip] = 0.02
    nz = np.sqrt(np.clip(1 - nx ** 2, 0, 1))
    normal = np.dstack([nx * 0.5 + 0.5, np.full_like(nx, 0.5), nz * 0.5 + 0.5])
    normal[alpha < 0.01] = (0.5, 0.5, 1.0)
    normal[strip] = (0.5, 0.5, 1.0)
    # under the strands, keep the colour of the nearest strand (no dark halo where alpha is partial)
    for _ in range(3):
        empty = alpha < 0.01
        for sh in (1, -1):
            nb = np.roll(col, sh, axis=1)
            col = np.where(empty[..., None] & (col.sum(-1, keepdims=True) == 0), nb, col)
    col[col.sum(-1) == 0] = dark
    return alpha, col, normal, smooth


def save_textures(tex_dir, size=2048, prefix="T_MatronHair", out_size=None, **atlas):
    alpha, col, normal, smooth = strand_textures(size, **atlas)

    def lin_to_srgb(x):
        x = np.clip(x, 0, 1)
        return np.where(x <= 0.0031308, x * 12.92, 1.055 * np.power(x, 1 / 2.4) - 0.055)

    def save(name, rgba, srgb):
        img = bpy.data.images.new(name, size, size, alpha=True)
        img.colorspace_settings.name = "sRGB" if srgb else "Non-Color"
        img.pixels = rgba.astype(np.float32).ravel()
        if out_size and out_size != size:
            img.scale(out_size, out_size)
        img.filepath_raw = str(tex_dir / f"{name}.png")
        img.file_format = "PNG"
        img.save()

    save(f"{prefix}_A", np.dstack([lin_to_srgb(col), alpha]), True)
    save(f"{prefix}_N", np.dstack([normal, np.ones_like(alpha)]), False)
    z = np.zeros_like(alpha)
    save(f"{prefix}_MS", np.dstack([z, z, z, smooth]), False)
    print(f"[matron/hair] strand atlas {size}: {prefix}_A/_N/_MS -> {tex_dir}")


def scalp_cap(body, roots, rig, head_c, lift=0.004, reach=0.02):
    """A shell over the scalp, 3 mm off the skin, textured from the dense root area of the atlas: up close the scalp
    never shows between the cards' roots."""
    from mathutils.kdtree import KDTree
    kd = KDTree(len(roots))
    for i, p in enumerate(roots):
        kd.insert(Vector(p), i)
    kd.balance()
    deps = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(body.evaluated_get(deps))
    me.transform(body.matrix_world)
    bm = bmesh.new()
    bm.from_mesh(me)
    near = {v.index for v in bm.verts if kd.find(v.co)[2] < reach}
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if not all(v.index in near for v in f.verts)], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.normal_update()
    # the shell rides the scalp exactly as the skin does (its own weights): skinned to the head alone, the skin of a
    # bowed head pushed through it and showed pale
    gnames = {g.index: g.name for g in body.vertex_groups}
    dl = bm.verts.layers.deform.active
    weights = [({gnames[i]: wt for i, wt in v[dl].items() if i in gnames} if dl is not None else {}) for v in bm.verts]
    if dl is not None:
        bm.verts.layers.deform.remove(dl)               # the body's group indices mean nothing on the hair object
    for v in bm.verts:
        v.co += v.normal * lift
    for layer in list(bm.loops.layers.uv.values()):          # the skin's own UVs must not ride along: they put the
        bm.loops.layers.uv.remove(layer)                     # shell onto random strands (the painted-helmet look)
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for loop in f.loops:
            rel = np.array(loop.vert.co) - head_c
            ang = math.atan2(rel[0], -rel[1])                      # round the head
            loop[uv].uv = (0.1 + 0.8 * (0.5 + 0.5 * math.sin(ang)), V_SHELL[0] + (V_SHELL[1] - V_SHELL[0]) * float(np.clip(rel[2] / 0.12, 0, 1)))
    cme = bpy.data.meshes.new("scalp_cap")
    bm.to_mesh(cme)
    bm.free()
    bpy.data.meshes.remove(me)
    for p in cme.polygons:
        p.use_smooth = True
    return cme, weights


def fill_bald(strands, body, rig, head_bone, gap=0.012, spacing=0.008, seed=7):
    """The hero groom leaves the top-front of her skull bare (it lived under the veil). Bowed in the binding, that is
    exactly what the player looks down on, so strands grow there: from a centre parting they sweep to either side and
    back over the skull, then fall under gravity (same point count as the groom, so they join its clumps)."""
    from mathutils.bvhtree import BVHTree
    from mathutils.kdtree import KDTree
    rng = np.random.default_rng(seed)
    hb = rig.data.bones[head_bone]
    hc = np.array(rig.matrix_world @ hb.head_local)
    ht = np.array(rig.matrix_world @ hb.tail_local)
    up = (ht - hc) / np.linalg.norm(ht - hc)
    deps = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(body.evaluated_get(deps))
    me.transform(body.matrix_world)
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.normal_update()
    bvh = BVHTree.FromBMesh(bm)
    roots = strands[:, 0]
    kd = KDTree(len(roots))
    for i, p in enumerate(roots):
        kd.insert(Vector(p), i)
    kd.balance()
    mid_x = float(np.median(roots[:, 0]))
    cand = []
    for v in bm.verts:
        p = np.array(v.co)
        r = p - hc
        if r.dot(up) < 0.11 or np.linalg.norm(r) > 0.26:
            continue                                      # only the top of the skull, above the forehead
        if kd.find(v.co)[2] < gap:
            continue
        cand.append((p, np.array(v.normal)))
    picked = []
    for i in rng.permutation(len(cand)):
        p, nrm = cand[i]
        if all(np.linalg.norm(p - q) >= spacing for q, _ in picked):
            picked.append((p, nrm))
    n = strands.shape[1]
    out = []
    for p, nrm in picked:
        side = 1.0 if p[0] >= mid_x else -1.0
        sweep = np.array([side, 0.35, 0.0])                # to the side, a little back (+Y is behind her)
        cur = p + nrm * 0.002
        pts = [cur.copy()]
        step = rng.uniform(0.28, 0.42) / (n - 1)
        for k in range(n - 1):
            hit = bvh.find_nearest(Vector(cur), 0.06)
            nn = np.array(hit[1]) if hit[0] is not None else nrm
            on_skull = (cur - hc).dot(up) > 0.05
            d = sweep - nn * sweep.dot(nn) if on_skull else np.array([0.0, 0.1, -1.0])
            d = d / (np.linalg.norm(d) + 1e-9) + rng.normal(0, 0.06, 3)
            d /= np.linalg.norm(d) + 1e-9
            cur = cur + d * step
            if on_skull and hit[0] is not None:
                h2 = bvh.find_nearest(Vector(cur), 0.06)
                if h2[0] is not None:
                    cur = np.array(h2[0]) + np.array(h2[1]) * 0.004
            pts.append(cur.copy())
        out.append(np.array(pts))
    bm.free()
    bpy.data.meshes.remove(me)
    print(f"[matron/hair] {len(out)} strands grown on the bare top of the skull")
    return np.concatenate([strands, np.array(out)]) if out else strands


def build_all(hair_obj, rig, head_bone, name="GEO-Matron_hair", names=("head", "neck_upper", "chest"), body=None):
    """LOD0 (all three layers), LOD1 (inner + half the outer locks), LOD2 (inner layer): [(obj, tris)]."""
    rng = np.random.default_rng(1979)
    strands = strands_of(hair_obj)
    if body is not None:
        strands = fill_bald(strands, body, rig, head_bone)
    head_c = np.array(rig.matrix_world @ rig.pose.bones[head_bone].head)
    specs = card_specs(strands, rng, head_c)
    out = []
    for lod, keep in ((0, lambda s, i: True),
                      (1, lambda s, i: s[2] in ("inner", "crown") or (s[2] == "outer" and i % 2 == 0)),
                      (2, lambda s, i: s[2] == "inner" or (s[2] == "crown" and i % 2 == 0))):
        obj, tips = build_cards(specs, head_c, name if lod == 0 else f"{name}_LOD{lod}", keep)
        if body is not None:
            cap, cap_w = scalp_cap(body, strands[:, 0], rig, head_c)
            nverts = len(obj.data.vertices)
            bm = bmesh.new()
            bm.from_mesh(obj.data)
            uvl = bm.loops.layers.uv.active
            cuv = cap.uv_layers[0].data                     # copied face by face onto the cards' own UV layer
            vmap = [bm.verts.new(v.co) for v in cap.vertices]
            for poly in cap.polygons:
                f = bm.faces.new([vmap[i] for i in poly.vertices])
                f.smooth = True
                for loop, li in zip(f.loops, poly.loop_indices):
                    loop[uvl].uv = cuv[li].uv
            bm.to_mesh(obj.data)
            bm.free()
            tips += [0.0] * (len(obj.data.vertices) - nverts)
            bpy.data.meshes.remove(cap)
        skin_cards(obj, tips, rig, names)
        if body is not None:
            for k, w in enumerate(cap_w):
                vi = nverts + k
                if not w:
                    continue                                      # keeps the head weight from skin_cards
                for g in obj.vertex_groups:
                    g.remove([vi])
                for gname, wt in w.items():
                    g = obj.vertex_groups.get(gname) or obj.vertex_groups.new(name=gname)
                    g.add([vi], wt, "REPLACE")
        out.append((obj, sum(len(p.vertices) - 2 for p in obj.data.polygons)))
    print(f"[matron/hair] {len(specs)} cards: " + ", ".join(f"LOD{i} {t} tris" for i, (_, t) in enumerate(out)))
    return out
