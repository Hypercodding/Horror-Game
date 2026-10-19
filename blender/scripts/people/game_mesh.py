"""A person for the game, step 1: real-time meshes, weights, UVs and the bake sources (the Warden's game_mesh, per look).

  - the relaxed-hand pose becomes the rig's rest pose
  - body: what the clothes leave visible (head and neck above the collar, hands past the cuffs, the legs below a skirt
    or housecoat) plus the eyes; the head from the multires level 1 (a face met in dialogue needs the lids, nostrils,
    lips and ears in the silhouette), decimated with the face kept densest
  - garments decimated to budget; weights from the body by nearest vertex of the same part (sleeves from the arms,
    trouser legs from their own leg, skirts from both legs blended across the middle, footwear from the feet);
    caps, glasses and curlers ride the head, the camera the chest
  - UVs: the body in one tile with the face at 2.2x the texel density; the outfit (garments + accessories) in a second
  - *_high bake sources get per-vertex masks (people/gmasks.py) and an `hl_mat` tag for people/materials.py

    blender -b blender/people/<tag>/person_dressed.blend -P blender/scripts/people/game_mesh.py -- --out blender/people/<tag>/person_game.blend
"""
from __future__ import annotations

import math
import sys
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Vector, kdtree

sys.path.insert(0, str(Path(__file__).resolve().parent))
import pcommon as P  # noqa: E402
import common as C  # noqa: E402
import masks as K  # noqa: E402
import gmasks as G  # noqa: E402
import garments as GA  # noqa: E402
import facedetail as FD  # noqa: E402
import uvpack as UP  # noqa: E402
import eyelids as EL  # noqa: E402

OUT = Path(C.arg("--out"))
TARGET = {"body": 11000, "top": 4150, "collar": 700, "legs": 2300, "skirt": 2200, "feet": 480, "cap": 700, "glasses": 900,
          "camera": 700, "watch": 220, "curlers": 1300, "lens": 140}
# bake groups (game_bake.py bakes each group's low faces only against its own sources: no ray from one garment ever
# lands on another - the collar's leaf over the shell, a skirt's waist under a cardigan, a strap on a vest)
PIECE_ID = {"top": 1, "collar": 2, "legs": 3, "skirt": 3, "feet": 4, "cap": 5, "glasses": 6, "camera": 7, "watch": 8,
            "curlers": 9, "lens": 10}
FACE_UV = 2.2
scene = bpy.context.scene
rig = bpy.data.objects["RIG-Warden"]
body = bpy.data.objects["GEO-Warden_body"]
eyes = [o for o in bpy.data.objects if o.name.startswith("GEO-Warden_eye")]


def link(o):
    scene.collection.objects.link(o)
    return o


def tris(o):
    return sum(len(p.vertices) - 2 for p in o.data.polygons)


def co_np(me):
    a = np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get("co", a)
    return a.reshape(-1, 3)


def normals_np(me):
    a = np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get("normal", a)
    return a.reshape(-1, 3)


def set_attr(me, name, values):
    if name in me.attributes:
        me.attributes.remove(me.attributes[name])
    values = np.asarray(values, dtype=np.float32)
    if values.ndim == 2:
        a = me.attributes.new(name, "FLOAT_VECTOR", "POINT")
        a.data.foreach_set("vector", values.ravel())
    else:
        a = me.attributes.new(name, "FLOAT", "POINT")
        a.data.foreach_set("value", values)


def apply_mods(o, keep=()):
    with bpy.context.temp_override(object=o, active_object=o, selected_objects=[o], selected_editable_objects=[o]):
        for m in list(o.modifiers):
            if m.type not in keep:
                bpy.ops.object.modifier_apply(modifier=m.name)


TOPS, LEGS, FEET = GA.TOPS, GA.LEGS, GA.FEET
SKIRT = P.LEGS in ("skirt", "housecoat_skirt")


def visible_body(o, margin=0.0):
    """Body the clothes leave visible (male-equivalent base space)."""
    S = TOPS[P.TOP]
    neck = 1.36 + S["drop"] * K.ss(-0.07, 0.07, o[:, 1]) + GA.NECK_SIDE_LIFT * GA.side_of_neck(o[:, 0], o[:, 1]) - margin
    v = GA.VNECK.get(P.TOP)
    if v:                                                   # an open neck: the skin in the V (2 cm under the cut)
        depth, half = v
        neck = neck - depth * np.clip(1.0 - np.abs(o[:, 0]) / (half + 0.012), 0, 1) * (1 - K.ss(-0.075, -0.03, o[:, 1]))
    arm = K.is_arm(o)
    t, _ = K.arm_t(o)
    vis = np.where(arm, t > S["cuff"] - 0.022 - margin, o[:, 2] > neck)
    if SKIRT:
        hem = LEGS[P.LEGS]["hem"]
        top_of_foot = FEET[P.FEET]["levels"][-1]
        legs = (~arm) & (o[:, 2] < hem + 0.04 + margin) & (o[:, 2] > top_of_foot - 0.03 - margin)
        vis = vis | legs
    return vis


def hair_offset(me):
    p = co_np(me)
    o = np.array([a.vector for a in me.attributes["hl_orig"].data]) if "hl_orig" in me.attributes else C.unplace_np(p)
    w = K._hair_np(o)
    t = w * K.hair_thickness(o)
    if "flat_cap" in P.ACC or "peaked_cap" in P.ACC:
        t = t * 0.6                                        # flattened by a cap all day
    d = (t * C.SCALE)[:, None] * normals_np(me)
    me.vertices.foreach_set("co", (p + d).ravel())
    me.update()
    return w


def cut(o, keep_mask):
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[v for v, k in zip(bm.verts, keep_mask) if not k], context="VERTS")
    bm.to_mesh(o.data)
    bm.free()


def decimate(o, target, group=None, factor=1.0):
    t = tris(o)
    if t > target:
        d = o.modifiers.new("dec", "DECIMATE")
        d.ratio = target / t
        d.use_collapse_triangulate = True
        if group:
            d.vertex_group = group                 # weight 1 = decimated freely; the face is weighted low (kept)
            d.vertex_group_factor = factor
        apply_mods(o)


EYE_BACK = 0.0007          # round 3: the eyeballs sit this much deeper in their sockets (they bulged in profile)
CORNEA_KEEP = 0.45         # and the cornea's bulge past the eyeball's sphere is cut to this share (a glassy dome)


def seat_eye(me):
    """Sit an eyeball deeper and flatten its cornea toward the sphere of the eyeball (its median radius)."""
    p = co_np(me)
    c = p.mean(axis=0)
    d = p - c
    dist = np.linalg.norm(d, axis=1)
    rs = float(np.median(dist))
    new = np.where(dist > rs, rs + (dist - rs) * CORNEA_KEEP, dist)
    p = c + d / np.maximum(dist, 1e-9)[:, None] * new[:, None] + np.array([0.0, EYE_BACK, 0.0])
    me.vertices.foreach_set("co", p.ravel())
    me.update()
    return rs, float(dist.max() - rs)


def socket_cup(src, name, scale=1.07):
    """A cup behind an eyeball (all but its front cap, 4 % larger, facing inward): closes the eye socket so no corner of the
    opening shows the inside of the head; the eye material paints it a dark wet red (hl_eyeuv r >= 1)."""
    o = link(bpy.data.objects.new(name, src.data.copy()))
    o.matrix_world = src.matrix_world.copy()
    me = o.data
    p = co_np(me)
    c = p.mean(axis=0)
    r = np.linalg.norm(p - c, axis=1).max()
    me.vertices.foreach_set("co", (c + (p - c) * scale).ravel())
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    # it reaches behind the lid corners; round 3: at the two corners (the sides of the eye) further forward, so the
    # gap between the lid corner and the eyeball shows pink, not the dark inside of the head (the profile wedges).
    # Its faces point inward: from the front, outside the lids, Unity's back-face culling never draws them
    side = np.abs(np.array([v.co.x for v in bm.verts]) - c[0]) / r
    bmesh.ops.delete(bm, geom=[v for v, sd in zip(bm.verts, side)
                               if v.co.y < c[1] - (0.35 + 0.4 * min(1.0, max(0.0, (sd - 0.6) / 0.3))) * r], context="VERTS")
    bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    me.update()
    if "hl_eyeuv" in me.attributes:
        set_attr(me, "hl_eyeuv", np.tile([1.0, 1.0, 0.0], (len(me.vertices), 1)))
    return o


# ---------------------------------------------------------------- 1. bake source for the body (posed, full detail)
mr = body.modifiers["Multires"]
mr.levels = mr.render_levels
arm_mod = body.modifiers["Armature"]
arm_mod.show_viewport = False
deps = bpy.context.evaluated_depsgraph_get()
rest_me = bpy.data.meshes.new_from_object(body.evaluated_get(deps))
arm_mod.show_viewport = True
deps = bpy.context.evaluated_depsgraph_get()
high_me = bpy.data.meshes.new_from_object(body.evaluated_get(deps))
high = link(bpy.data.objects.new("GEO-Warden_body_high", high_me))
orig_high = C.unplace_np(co_np(rest_me))
bpy.data.meshes.remove(rest_me)
set_attr(high_me, "hl_orig", orig_high)
cut(high, visible_body(orig_high, margin=0.02))
hair_offset(high.data)
# round 4: the face of the bake source one level finer (multires level 3 is 0.65 mm; crow's feet and lip lines are
# 0.5 mm wide), then sculpted by people/facedetail.py along the normals: the folds and lines live in the normal map
o_h = np.array([a.vector for a in high.data.attributes["hl_orig"].data])
reg = (o_h[:, 2] > 1.43) & (o_h[:, 1] < -0.06) & (np.abs(o_h[:, 0]) < 0.068)     # the face only (memory: the neck
# bands are 2 mm wide, multires level 3 resolves them)
bm = bmesh.new()
bm.from_mesh(high.data)
bm.edges.ensure_lookup_table()
sub = [e for e in bm.edges if reg[e.verts[0].index] and reg[e.verts[1].index]]
bmesh.ops.subdivide_edges(bm, edges=sub, cuts=1, use_grid_fill=True, smooth=1.0)
bm.to_mesh(high.data)
bm.free()
high.data.update()
o_h = np.array([a.vector for a in high.data.attributes["hl_orig"].data])
assert not (np.abs(o_h).sum(1) < 1e-6).any(), "subdivision lost hl_orig"
hd = FD.height(o_h) * C.SCALE
p_h = co_np(high.data)
high.data.vertices.foreach_set("co", (p_h + hd[:, None] * normals_np(high.data)).ravel())
high.data.update()
P.log("game_mesh", f"face detail: {len(sub)} edges subdivided; relief {hd.min() * 1000:.2f}..{hd.max() * 1000:.2f} mm "
                   f"({int((np.abs(hd) > 0.0001).sum())} vertices moved > 0.1 mm)")
high["hl_mat"] = "skin"          # (its masks are set after the lids are measured: section 3b)
P.log("game_mesh", f"body high: {len(high.data.vertices)} verts")

EYE_HIGH = []
for e in eyes:
    deps = bpy.context.evaluated_depsgraph_get()
    hm = bpy.data.meshes.new_from_object(e.evaluated_get(deps))
    eh = link(bpy.data.objects.new(e.name + "_high", hm))
    EYE_HIGH.append(eh)
    rs_, bulge = seat_eye(hm)
    P.log("game_mesh", f"{e.name}: eyeball r {rs_ * 1000:.1f} mm, cornea bulge {bulge * 1000:.1f} -> {bulge * CORNEA_KEEP * 1000:.1f} mm, {EYE_BACK * 1000:.1f} mm deeper")
    p = co_np(hm)
    c = p.mean(axis=0)
    r = np.linalg.norm(p - c, axis=1).max()
    uv = np.stack([(p[:, 0] - c[0]) / r, (p[:, 2] - c[2]) / r, np.zeros(len(p))], axis=1)
    uv[p[:, 1] > c[1]] = (1.0, 1.0, 0.0)
    set_attr(hm, "hl_eyeuv", uv)
    set_attr(hm, "hl_orig", C.unplace_np(p))
    eh["hl_mat"] = "eye"
    socket_cup(eh, e.name + "_cup_high")["hl_mat"] = "eye"

# ---------------------------------------------------------------- 2. the relaxed pose becomes the rest pose
# the game body comes from multires level 1 (the head keeps its shape up close), posed with the relaxed hands; its
# vertex groups and hl_orig are interpolated by the subdivision
mr.levels = 1
deps = bpy.context.evaluated_depsgraph_get()
lvl1 = bpy.data.meshes.new_from_object(body.evaluated_get(deps), preserve_all_data_layers=True, depsgraph=deps)
mr.levels = 0
for o in [body, *eyes]:
    with bpy.context.temp_override(object=o, active_object=o):
        if o is body:
            bpy.ops.object.modifier_remove(modifier="Multires")
        bpy.ops.object.modifier_apply(modifier="Armature")
bpy.ops.object.select_all(action="DESELECT")
rig.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="POSE")
bpy.ops.pose.select_all(action="SELECT")
bpy.ops.pose.armature_apply(selected=False)
bpy.ops.object.mode_set(mode="OBJECT")

src = link(bpy.data.objects.new("tmp_weightsrc", body.data.copy()))       # level 0, all weights: for the clothes
src_o = np.array([a.vector for a in src.data.attributes["hl_orig"].data])

# ---------------------------------------------------------------- 3. the body game mesh (level 1)
old = body.data
body.data = lvl1
bpy.data.meshes.remove(old)
body.data.materials.clear()
P.log("game_mesh", f"level 1 body: {len(lvl1.vertices)} verts, groups {len(body.vertex_groups)}")
cut(body, visible_body(np.array([a.vector for a in body.data.attributes["hl_orig"].data])))
hair_offset(body.data)
# keep the face densest when decimating: a vertex group of weights (1 on the face, 0.15 elsewhere)
ob = np.array([a.vector for a in body.data.attributes["hl_orig"].data])
facew = np.where((ob[:, 2] > 1.42) & (ob[:, 1] < -0.02), 0.0, np.where(ob[:, 2] > 1.38, 0.4, 1.0))
gk = body.vertex_groups.new(name="keep_face")
for i, wv in enumerate(facew):
    gk.add([i], float(wv), "REPLACE")
EYE_SPHERES = []
for e in eyes:
    seat_eye(e.data)
    pe = co_np(e.data)
    # the lids lie on the eyeball's sphere; round 2 used the cornea's peak, so at the corners the lid margins stood a
    # millimetre off the white: the dark wedges in profile. Round 5: a least-squares sphere through the eyeball minus
    # its cornea (the vertex mean sat ~0.4 mm toward the denser cornea)
    ce0 = pe.mean(0)
    dd = np.linalg.norm(pe - ce0, axis=1)
    ce, rr = EL.fit_sphere(pe[dd <= np.median(dd) * 1.002])
    EYE_SPHERES.append((ce, rr))


def snap_lids(me, gap=0.0004, reach=0.0065):
    """The lid margins hug the eyeball (a real lid lies on it): skin vertices in front of an eye and within `reach`
    of its surface are put `gap` off it, so no corner of the opening shows the dark behind the eye."""
    p = co_np(me)
    moved = 0
    for ce, r in EYE_SPHERES:
        d = p - ce
        dist = np.linalg.norm(d, axis=1)
        sel = (dist < r + reach) & (d[:, 1] < 0.004)
        if sel.any():
            k = np.clip((r + reach - dist[sel]) / reach, 0, 1)            # nearest: fully on, farther: blended
            target = ce + d[sel] / dist[sel, None] * (r + gap)
            p[sel] = p[sel] + (target - p[sel]) * k[:, None]
            moved += int(sel.sum())
    me.vertices.foreach_set("co", p.ravel())
    me.update()
    return moved


P.log("game_mesh", f"lids on the eyes: {snap_lids(body.data)} vertices")
P.log("game_mesh", f"bake source lids on the eyes: {snap_lids(high.data)} vertices")   # round 5: the source's lids
# lie where the game lids lie (round 4 baked an unsnapped lid onto a snapped one: eyeball white on the lid margin)

# ---------------------------------------------------------------- 3b. round 5: the lids, measured and set (eyelids.py)
from mathutils.bvhtree import BVHTree  # noqa: E402


def skin_bvh(me):
    return BVHTree.FromPolygons([Vector(v) for v in co_np(me)], [list(p.vertices) for p in me.polygons])


ES = EL.scale()
EYE_D = []
DXS = [k * 0.001 for k in range(-12, 13)]
bvh = skin_bvh(body.data)
for (ce, rr), eh in zip(EYE_SPHERES, EYE_HIGH):
    ed = {"c": [float(v) for v in ce], "R": rr}
    prof = EL.margins(bvh, ed, DXS)
    up0, lo0 = prof[12]
    ed["up"], ed["lo"] = up0, lo0
    ed["profile"] = [[dx, u, l] for dx, (u, l) in zip(DXS, prof) if u is not None]
    ph = co_np(eh.data)
    ed["uv_c"] = [float(v) for v in ph.mean(axis=0)]
    ed["rmax"] = float(np.linalg.norm(ph - ph.mean(axis=0), axis=1).max())
    a_up, a_lo = EL.rest_angles(ed, ed["rmax"], ES)
    ed["rest_deg"] = [round(math.degrees(a_up), 2), round(math.degrees(a_lo), 2)]
    ed["before_mm"] = [round(up0 * 1000, 2), round(lo0 * 1000, 2)]
    EYE_D.append(ed)
for ed in EYE_D:
    a_up, a_lo = (math.radians(v) for v in ed["rest_deg"])
    for me_ in (body.data, high.data):
        p_ = EL.roll(co_np(me_), ed, ES, a_up, a_lo)
        me_.vertices.foreach_set("co", p_.ravel())
        me_.update()
bvh = skin_bvh(body.data)
for ed in EYE_D:
    prof = EL.margins(bvh, ed, DXS)
    ed["up"], ed["lo"] = prof[12]
    ed["profile"] = [[dx, u, l] for dx, (u, l) in zip(DXS, prof) if u is not None]
    ed["corners"] = list(EL.corners(bvh, ed, 0.5 * (ed["up"] + ed["lo"])))
    P.log("game_mesh", f"eye at x {ed['c'][0] * 1000:+.1f} mm: R {ed['R'] * 1000:.2f} mm, iris r {EL.IRIS * ed['rmax'] * 1000:.2f} mm; "
                       f"lids over its centre {ed['before_mm'][0]:+.2f} / {ed['before_mm'][1]:+.2f} mm -> rolled "
                       f"{ed['rest_deg'][0]:.1f} / {ed['rest_deg'][1]:.1f} deg -> {ed['up'] * 1000:+.2f} / {ed['lo'] * 1000:+.2f} mm; "
                       f"opening {ed['corners'][0] * 1000:+.1f}..{ed['corners'][1] * 1000:+.1f} mm")
EL.save(scene, EYE_D)


def lid_masks(p):
    """Masks from the measured lids (character coords p): a soft lash line on the upper margin (the margin's own
    edge and 1 mm above, fading by 2 mm: no hard drawn line), the wet line along the lower lid's inner edge, the faint
    lower lash line under it, and the caruncle (the pink, wet inner corner)."""
    lash = np.zeros(len(p))
    wet = np.zeros(len(p))
    car = np.zeros(len(p))
    for ed in EYE_D:
        c = np.array(ed["c"])
        d = p - c
        pr = np.array(ed["profile"])
        if len(pr) < 3:
            continue
        x0, x1 = ed["corners"]
        dx = np.clip(d[:, 0], pr[0, 0], pr[-1, 0])
        up = np.interp(dx, pr[:, 0], pr[:, 1])
        lo = np.interp(dx, pr[:, 0], pr[:, 2])
        near = (d[:, 1] < -0.3 * ed["R"]) & (np.linalg.norm(d, axis=1) < ed["R"] + 0.004)
        span = ss_(x0 - 0.001, x0 + 0.0015, d[:, 0]) * (1 - ss_(x1 - 0.0015, x1 + 0.001, d[:, 0]))
        h = d[:, 2] - up
        outer = np.clip((d[:, 0] * np.sign(c[0]) - 0.0) / max(1e-6, abs(x1 if c[0] > 0 else x0)), 0, 1)   # 0 centre .. 1 outer corner
        lash = np.maximum(lash, near * span * (1 - ss_(0.0008 * ES, 0.0020 * ES, np.abs(h + 0.0001))) * (0.75 + 0.25 * outer))
        hl = lo - d[:, 2]
        wet = np.maximum(wet, near * span * (1 - ss_(0.0003 * ES, 0.0008 * ES, np.abs(hl))))
        lash = np.maximum(lash, 0.3 * near * span * np.exp(-((hl - 0.0011 * ES) / (0.0006 * ES)) ** 2))
        xin = x0 if c[0] > 0 else x1                              # the nose side of this eye
        zin = 0.5 * (ed["up"] + ed["lo"]) - 0.0004 * ES
        car = np.maximum(car, (d[:, 1] < 0) * np.exp(-(((d[:, 0] - xin + np.sign(c[0]) * 0.0006) / (0.0021 * ES)) ** 2
                                                       + ((d[:, 2] - zin) / (0.0016 * ES)) ** 2)))
    return np.clip(lash, 0, 1), np.clip(wet, 0, 1), np.clip(car, 0, 1)


ss_ = K.ss
p_h = co_np(high.data)
m_h = G.skin_masks(o_h)
m_h["hl_lash"], m_h["hl_wet"], m_h["hl_caruncle"] = lid_masks(p_h)
for k, v in m_h.items():
    set_attr(high.data, k, v)
# the eye texture's lids: per eyeball vertex (upper margin, lower margin in hl_eyeuv units, +1 left / -1 right eye)
for ed, eh in zip(EYE_D, EYE_HIGH):
    cu = np.array(ed["uv_c"])
    off = (np.array(ed["c"])[2] - cu[2])
    set_attr(eh.data, "hl_eyelid", np.tile([(ed["up"] + off) / ed["rmax"], (ed["lo"] + off) / ed["rmax"], float(np.sign(ed["c"][0]))],
                                           (len(eh.data.vertices), 1)))
for e in eyes:
    decimate(e, 480)
cups = []
for e in eyes:
    cup = socket_cup(e, e.name + "_cup")
    for m in list(cup.modifiers):
        cup.modifiers.remove(m)
    ca = cup.data.attributes.new("hl_cup", "INT", "FACE")           # round 3: game_bake paints the cups itself
    ca.data.foreach_set("value", [1] * len(cup.data.polygons))
    cups.append(cup)
eyes = eyes + cups
bpy.ops.object.select_all(action="DESELECT")
for e in eyes:
    e.select_set(True)
body.select_set(True)
bpy.context.view_layer.objects.active = body
bpy.ops.object.join()
decimate(body, TARGET["body"])                 # uniform: a decimate vertex group collapses whole regions
body.vertex_groups.remove(body.vertex_groups["keep_face"])


def eye_weights(o):
    """Round 5: each eyeball and its socket cup take the mean weights of the lids round it. They were 100 % head while
    the face is ~90 % head / 10 % neck, so every turn of the head slid the eyes out of their openings (the bulging,
    glassy eyes with dark gaps over them in Unity)."""
    me_ = o.data
    p = co_np(me_)
    n = len(p)
    par = list(range(n))

    def fnd(i):
        while par[i] != i:
            par[i] = par[par[i]]
            i = par[i]
        return i
    for e_ in me_.edges:
        a_, b_ = fnd(e_.vertices[0]), fnd(e_.vertices[1])
        if a_ != b_:
            par[a_] = b_
    roots = np.array([fnd(i) for i in range(n)])
    gn = {g_.index: g_.name for g_ in o.vertex_groups}
    done = 0
    for ce, rr in EYE_SPHERES:
        dist = np.linalg.norm(p - ce, axis=1)
        near = dist < rr * 1.6
        eye_v = np.zeros(n, bool)
        for r_ in np.unique(roots[near]):
            part = roots == r_
            if near[part].all():
                eye_v |= part
        lid = (~eye_v) & (dist < rr + 0.007) & (p[:, 1] < ce[1])
        acc = {}
        for i in np.nonzero(lid)[0]:
            for g_ in me_.vertices[i].groups:
                acc[gn[g_.group]] = acc.get(gn[g_.group], 0.0) + g_.weight
        tot = sum(acc.values())
        if not tot:
            continue
        idx = [int(i) for i in np.nonzero(eye_v)[0]]
        for g_ in o.vertex_groups:
            g_.remove(idx)
        for name, w_ in acc.items():
            if w_ / tot > 0.005:
                o.vertex_groups[name].add(idx, w_ / tot, "REPLACE")
        done += len(idx)
        P.log("game_mesh", f"eye weights from {int(lid.sum())} lid vertices: " + ", ".join(f"{k} {v / tot:.3f}" for k, v in sorted(acc.items(), key=lambda kv: -kv[1])[:3]))
    return done


P.log("game_mesh", f"eyeballs and cups weighted as their lids: {eye_weights(body)} vertices")
body.data.materials.clear()

# ---------------------------------------------------------------- 4. clothes: decimate, weights by part
src_p = co_np(src.data)
src_arm = K.is_arm(src_o)
groups = [g_.name for g_ in src.vertex_groups]
W = np.zeros((len(src.data.vertices), len(groups)))
for v in src.data.vertices:
    for g_ in v.groups:
        W[v.index, g_.group] = g_.weight


def part_of(o, kind):
    if kind == "top":
        return np.where(K.is_arm(o), np.where(o[:, 0] > 0, 1, 2), 0)
    if kind == "watch":
        return np.where(o[:, 0] > 0, 1, 2)
    side = np.where(o[:, 0] > 0, 1, 2)
    return np.where((o[:, 2] < 0.8) | (kind == "feet"), side, 0)


def transfer(o, kind):
    p = co_np(o.data)
    ob_ = C.unplace_np(p)
    out = np.zeros((len(p), len(groups)))
    if kind in ("cap", "glasses", "curlers", "lens", "camera"):
        bone = "chest" if kind == "camera" else "head"
        out[:, groups.index(bone)] = 1.0
    else:
        lab = part_of(ob_, kind)
        src_lab = part_of(src_o, "top" if kind in ("top", "watch") else kind)
        if kind not in ("top", "watch"):
            src_lab = np.where(src_arm, -1, src_lab)
        k_near = 12 if kind == "skirt" else 6
        for L in np.unique(lab):
            idx = np.nonzero(src_lab == L)[0]
            if L == 0 and kind not in ("top", "watch"):
                idx = np.nonzero((~src_arm) & (src_o[:, 2] > 0.6))[0]
            tr = kdtree.KDTree(len(idx))
            for i, j in enumerate(idx):
                tr.insert(src_p[j], i)
            tr.balance()
            for vi in np.nonzero(lab == L)[0]:
                wsum = 0.0
                for _, i, dd in tr.find_n(Vector(p[vi]), k_near):
                    f = 1.0 / (dd + 0.01) ** 2
                    out[vi] += W[idx[i]] * f
                    wsum += f
                out[vi] /= wsum
        if kind == "skirt":
            # a skirt hangs from the hips and is pushed by the thighs: blend toward the hips at the waist, and
            # across the middle share both legs (no seam where the two legs' weights meet)
            hips = groups.index("hips")
            f_ = np.clip((ob_[:, 2] - 0.80) / 0.15, 0, 1)
            mid = np.clip(1 - np.abs(ob_[:, 0]) / 0.05, 0, 1)
            tl, tr_ = groups.index("thigh.L"), groups.index("thigh.R")
            sl, sr = groups.index("shin.L"), groups.index("shin.R")
            legsum = out[:, tl] + out[:, tr_] + out[:, sl] + out[:, sr]
            share = 0.5 * (out[:, tl] + out[:, tr_]) * mid
            out[:, tl] = out[:, tl] * (1 - mid) + share
            out[:, tr_] = out[:, tr_] * (1 - mid) + share
            # thighs only half: the skirt swings less than the legs inside it
            for gi in (tl, tr_, sl, sr):
                out[:, gi] *= 0.6
            out[:, hips] += 0.4 * legsum
            out = out * (1 - f_[:, None])
            out[:, hips] += f_
            out /= out.sum(1, keepdims=True)
    for g_ in groups:
        if g_ not in o.vertex_groups:
            o.vertex_groups.new(name=g_)
    for vi in range(len(p)):
        row = out[vi]
        top4 = np.argsort(row)[::-1][:4]
        tot = row[top4].sum()
        for gi in top4:
            if row[gi] > 0.01 * tot:
                o.vertex_groups[groups[gi]].add([vi], float(row[gi] / tot), "REPLACE")


def masks_for(h, piece):
    p = co_np(h.data)
    ob_ = C.unplace_np(p)
    set_attr(h.data, "hl_orig", ob_)
    n = normals_np(h.data)
    if piece in ("top", "collar"):
        col = np.ones(len(p)) if piece == "collar" else None          # the collar is painted as what it belongs to
        m = G.top_masks(ob_, n, P.TOP, TOPS[P.TOP]["hem"], col)
    elif piece in ("legs", "skirt"):
        m = G.legs_masks(ob_, n, P.LEGS, LEGS[P.LEGS]["hem"])
    elif piece == "feet":
        m = G.feet_masks(ob_, n, 1.0 if p[:, 0].mean() > 0 else -1.0, P.FEET)
    else:
        m = G.acc_masks(ob_, n, piece)
        if piece == "camera":
            c = p.mean(0)
            chrome = (p[:, 2] > c[2] + 0.028) | ((p[:, 1] < p[:, 1].min() + 0.006))
            m["hl_metal"] = chrome.astype(float) * (np.linalg.norm(p[:, [0, 2]] - c[[0, 2]], axis=1) < 0.09)
    for k, v in m.items():
        set_attr(h.data, k, v)


pieces = [o for o in bpy.data.objects if o.type == "MESH" and "hl_piece" in o and not o.name.endswith("_high")]
lens = None
for o in pieces:
    piece = o["hl_piece"]
    if piece == "lens":
        lens = o
    decimate(o, TARGET.get(piece, 800))
    transfer(o, "top" if piece == "collar" else piece)
    pid = o.data.attributes.new("hl_pid", "INT", "FACE")
    pid.data.foreach_set("value", [PIECE_ID.get(piece, 11)] * len(o.data.polygons))
    h = bpy.data.objects.get(o.name + "_high")
    if h is not None:
        masks_for(h, piece)
P.log("game_mesh", "weights: " + ", ".join(f"{o.name} ({o['hl_piece']})" for o in pieces))
bpy.ops.object.select_all(action="DESELECT")
body.select_set(True)
bpy.context.view_layer.objects.active = body
bpy.ops.object.vertex_group_limit_total(limit=4)
bpy.ops.object.vertex_group_normalize_all(lock_active=False)
bpy.data.objects.remove(src)

# outfit = every piece but the lenses (their own transparent material)
outfit_parts = [o for o in pieces if o["hl_piece"] != "lens"]
bpy.ops.object.select_all(action="DESELECT")
for o in outfit_parts:
    o.select_set(True)
first = next(o for o in outfit_parts if o["hl_piece"] == "top")
bpy.context.view_layer.objects.active = first
bpy.ops.object.join()
outfit = first
outfit.name = outfit.data.name = "GEO-Warden_outfit"
outfit.data.materials.clear()
if lens is not None:
    lens.name = lens.data.name = "GEO-Warden_lens"
    lens.data.materials.clear()
    lens["hl_mat"] = "lens"


# ---------------------------------------------------------------- 5. UVs
def uv_unwrap(o, smart):
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    if smart:
        while len(o.data.uv_layers):
            o.data.uv_layers.remove(o.data.uv_layers[0])
        o.data.uv_layers.new(name="UVMap")
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    if smart:
        bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=0.003, scale_to_bounds=False)
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.average_islands_scale()
    bpy.ops.object.mode_set(mode="OBJECT")


# round 4: fewer, larger outfit islands (people/uvpack.py): coverage of the 1024 atlas back up without narrowing the
# >= 7 px padding each island owns (the round-3 collar fix); the top/collar a little denser than legs and shoes
OPID = np.zeros(len(outfit.data.polygons), np.int64)
outfit.data.attributes["hl_pid"].data.foreach_get("value", OPID)
UV_WEIGHTS = {PIECE_ID["legs"]: 0.85, PIECE_ID["feet"]: 0.75, PIECE_ID["camera"]: 0.8, PIECE_ID["watch"]: 0.8}
_n0, _n1, _rev, _cov, _dens = UP.unwrap_outfit(outfit, OPID, 0.012, UV_WEIGHTS)
P.log("game_mesh", f"outfit UVs: {_n0} Smart UV islands -> {_n1} after merging small ones ({_rev} faces kept their "
                   f"Smart UV pieces: folded), coverage {_cov:.3f}, texel density 5/50/95 % {_dens[0]:.2f}/{_dens[1]:.2f}/{_dens[2]:.2f}; "
                   f"{'; '.join(UP.UNWRAP_LOG)}")
uv_unwrap(body, smart=False)         # the bundle's own UVs (multires level 1 interpolates them): one clean face island
me = body.data
bm = bmesh.new()
bm.from_mesh(me)
lay = bm.loops.layers.uv.active
bm.faces.ensure_lookup_table()
parent = list(range(len(bm.faces)))


def find(i):
    while parent[i] != i:
        parent[i] = parent[parent[i]]
        i = parent[i]
    return i


for e in bm.edges:
    if len(e.link_faces) == 2:
        f0, f1 = e.link_faces
        same = True
        for v in e.verts:
            a = next(lp[lay].uv for lp in f0.loops if lp.vert == v)
            b = next(lp[lay].uv for lp in f1.loops if lp.vert == v)
            same &= (a - b).length < 1e-5
        if same:
            parent[find(f0.index)] = find(f1.index)
islands = {}
for f in bm.faces:
    islands.setdefault(find(f.index), []).append(f)
z_face = C.place((0.0, -0.1, 1.42)).z
for faces in islands.values():
    cz = sum(f.calc_center_median().z for f in faces) / len(faces)
    cy = sum(f.calc_center_median().y for f in faces) / len(faces)
    k = FACE_UV if (cz > z_face and cy < 0.02) else (1.3 if cz > z_face else 1.0)
    if k != 1.0:
        c = sum((lp[lay].uv for f in faces for lp in f.loops), Vector((0, 0))) / sum(len(f.loops) for f in faces)
        for f in faces:
            for lp in f.loops:
                lp[lay].uv = c + (lp[lay].uv - c) * k
bm.to_mesh(me)
bm.free()
objs = [body, outfit] + ([lens] if lens else [])
if lens is not None:
    uv_unwrap(lens, smart=True)
for o in objs:
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.select_all(action="SELECT")
    if o is not outfit:
        # (the outfit is packed by uvpack.unwrap_outfit: SCALED margin 0.012 (0.010 in round 3) - at 1024 at least 7 px,
        # 95 % of each island's border 9+ px of its own colour, clean through bilinear filtering and three mips)
        bpy.ops.uv.pack_islands(rotate=True, margin=0.003)
    bpy.ops.object.mode_set(mode="OBJECT")
    for p in o.data.polygons:
        p.use_smooth = True
    for m in list(o.modifiers):
        o.modifiers.remove(m)
    a = o.modifiers.new("Armature", "ARMATURE")
    a.object = rig
    o.parent = rig
    o.matrix_parent_inverse.identity()

for o in objs:
    P.log("game_mesh", f"{o.name}: {tris(o)} triangles")
bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
P.log("game_mesh", f"-> {OUT}")
