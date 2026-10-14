"""The Warden for the game, step 1: real-time meshes, weights, UVs and the bake sources.

From blender/warden/warden_dressed.blend:
  - the relaxed-hand pose becomes the rig's rest pose
  - body: only what the uniform leaves visible (head, neck, hands) at the multires base level, plus the eyes;
    the cropped hair is sculpted into the scalp (both in the game mesh and in the bake source)
  - jacket, trousers and boots decimated to budget; weights from the body by nearest vertex *of the same part*
    (sleeves only from arm vertices, trouser legs only from their own leg) so cloth never sticks to the wrong bone
  - UVs: body islands packed into one tile (the face scaled up for detail); the outfit unwrapped into a second tile
  - *_high bake sources get per-vertex mask attributes (masks.py) and an `hl_mat` tag for materials.py

    blender -b blender/warden/warden_dressed.blend -P blender/scripts/warden/game_mesh.py -- --out blender/warden/warden_game.blend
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
import common as C  # noqa: E402
import masks as K  # noqa: E402

OUT = Path(C.arg("--out"))
TARGET = {"body": 4600, "jacket": 3300, "trousers": 2300, "boot": 560}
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


def unplace_np(p):
    return C.unplace_np(p)


def apply_mods(o, keep=()):
    with bpy.context.temp_override(object=o, active_object=o, selected_objects=[o], selected_editable_objects=[o]):
        for m in list(o.modifiers):
            if m.type not in keep:
                bpy.ops.object.modifier_apply(modifier=m.name)


def visible_body(o, margin=0.0):
    """Body parts the uniform leaves visible (base space): head and neck above the collar, hands past the cuffs."""
    neck = 1.36 + 0.045 * K.ss(-0.07, 0.07, o[:, 1]) - margin
    arm = K.is_arm(o)
    t, _ = K.arm_t(o)
    return np.where(arm, t > 0.93 - margin, o[:, 2] > neck)      # less skin hidden in the cuff (it swings out when the wrist bends)


def hair_offset(me):
    """Sculpt the cropped hair into the scalp: push hair vertices out along their normals."""
    p = co_np(me)
    o = np.array([a.vector for a in me.attributes["hl_orig"].data]) if "hl_orig" in me.attributes else unplace_np(p)
    w = K._hair_np(o)
    t = w * K.hair_thickness(o)
    if C.CH["beard"] == "full":
        t = t + K.beard_full(o) * 0.0032            # a short full beard has volume too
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


def decimate(o, target):
    t = tris(o)
    if t > target:
        d = o.modifiers.new("dec", "DECIMATE")
        d.ratio = target / t
        d.use_collapse_triangulate = True
        apply_mods(o)


def make_bun(head_pts):
    """wardenF: the hair is pulled back into a low bun at the back of the head (low and high versions)."""
    zc = C.place((0.0, 0.0, 1.548)).z
    near = head_pts[(np.abs(head_pts[:, 0]) < 0.012) & (np.abs(head_pts[:, 2] - zc) < 0.012)]
    yb = float(near[:, 1].max())
    c = Vector((0.0, yb + 0.010, zc))
    bpy.ops.mesh.primitive_uv_sphere_add(segments=14, ring_count=9, radius=1.0, location=c)
    low = bpy.context.active_object
    low.name = low.data.name = "GEO-Warden_bun"
    low.scale = (0.041 * C.SCALE, 0.030 * C.SCALE, 0.035 * C.SCALE)
    low.rotation_euler = (math.radians(-18), 0, 0)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    hi = link(bpy.data.objects.new("GEO-Warden_bun_high", low.data.copy()))
    sub = hi.modifiers.new("sub", "SUBSURF")
    sub.levels = 3
    apply_mods(hi)
    p = co_np(hi.data)
    n = normals_np(hi.data)
    rel = p - np.array(c)
    ang = np.arctan2(rel[:, 2], rel[:, 0])
    d = 0.0011 * np.sin(ang * 3 + rel[:, 1] / 0.006) + 0.0005 * np.sin(ang * 23 + rel[:, 1] * 300)   # wound strands
    hi.data.vertices.foreach_set("co", (p + n * d[:, None]).ravel())
    hi.data.update()
    o = unplace_np(co_np(hi.data))
    set_attr(hi.data, "hl_orig", o)
    for k, v in K.skin_masks(o).items():
        set_attr(hi.data, k, v)
    set_attr(hi.data, "hl_hair", np.ones(len(o)))
    for k in ("hl_brow", "hl_lips", "hl_red", "hl_socket", "hl_beard", "hl_wrinkle"):
        set_attr(hi.data, k, np.zeros(len(o)))
    hi["hl_mat"] = "skin"
    for poly in hi.data.polygons:
        poly.use_smooth = True
    g = low.vertex_groups.new(name="head")
    g.add(list(range(len(low.data.vertices))), 1.0, "REPLACE")
    set_attr(low.data, "hl_orig", unplace_np(co_np(low.data)))
    return low


# ---------------------------------------------------------------- 1. bake source for the body (posed, full detail)
mr = body.modifiers["Multires"]
deps = bpy.context.evaluated_depsgraph_get()
mr.levels = mr.render_levels
arm_mod = body.modifiers["Armature"]
arm_mod.show_viewport = False
deps = bpy.context.evaluated_depsgraph_get()
rest_me = bpy.data.meshes.new_from_object(body.evaluated_get(deps))      # unposed: base coordinates for the masks
arm_mod.show_viewport = True
deps = bpy.context.evaluated_depsgraph_get()
high_me = bpy.data.meshes.new_from_object(body.evaluated_get(deps))
high = link(bpy.data.objects.new("GEO-Warden_body_high", high_me))
orig_high = unplace_np(co_np(rest_me))
bpy.data.meshes.remove(rest_me)
set_attr(high_me, "hl_orig", orig_high)
cut(high, visible_body(orig_high, margin=0.02))
hair_offset(high.data)
o_h = np.array([a.vector for a in high.data.attributes["hl_orig"].data])
for k, v in K.skin_masks(o_h).items():
    set_attr(high.data, k, v)
high["hl_mat"] = "skin"
print(f"[warden/game_mesh] body high: {len(high.data.vertices)} verts")

for e in eyes:
    deps = bpy.context.evaluated_depsgraph_get()
    hm = bpy.data.meshes.new_from_object(e.evaluated_get(deps))
    eh = link(bpy.data.objects.new(e.name + "_high", hm))
    p = co_np(hm)
    c = p.mean(axis=0)
    r = np.linalg.norm(p - c, axis=1).max()
    uv = np.stack([(p[:, 0] - c[0]) / r, (p[:, 2] - c[2]) / r, np.zeros(len(p))], axis=1)
    uv[p[:, 1] > c[1]] = (1.0, 1.0, 0.0)
    set_attr(hm, "hl_eyeuv", uv)
    set_attr(hm, "hl_orig", unplace_np(p))
    eh["hl_mat"] = "eye"

# ---------------------------------------------------------------- 2. the relaxed pose becomes the rest pose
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

# full body (rest, all weights) kept as the weight source for the clothes
src = link(bpy.data.objects.new("tmp_weightsrc", body.data.copy()))
src_o = np.array([a.vector for a in src.data.attributes["hl_orig"].data])

# ---------------------------------------------------------------- 3. the body game mesh
orig_low = np.array([a.vector for a in body.data.attributes["hl_orig"].data])
cut(body, visible_body(orig_low))
hair_offset(body.data)
for e in eyes:
    decimate(e, 220)
extra = []
if C.CH["hair"] == "tied":
    extra.append(make_bun(co_np(high.data)))
    uvn = body.data.uv_layers.active.name
    extra[0].data.uv_layers.active.name = uvn
bpy.ops.object.select_all(action="DESELECT")
for e in eyes + extra:
    e.select_set(True)
body.select_set(True)
bpy.context.view_layer.objects.active = body
bpy.ops.object.join()
decimate(body, TARGET["body"])
body.data.materials.clear()

# ---------------------------------------------------------------- 4. clothes: decimate, weights by part
groups = [g.name for g in src.vertex_groups]
gidx = {g.index: g.name for g in src.vertex_groups}
W = np.zeros((len(src.data.vertices), len(groups)))
for v in src.data.vertices:
    for g in v.groups:
        W[v.index, g.group] = g.weight
src_p = co_np(src.data)
src_arm = K.is_arm(src_o)


def part_of(o, kind):
    """A label per vertex: which body part may lend it weights."""
    if kind == "jacket":
        return np.where(K.is_arm(o), np.where(o[:, 0] > 0, 1, 2), 0)
    side = np.where(o[:, 0] > 0, 1, 2)
    return np.where((o[:, 2] < 0.8) | (kind == "boot"), side, 0)


def transfer(o, kind):
    p = co_np(o.data)
    lab = part_of(unplace_np(p), kind)
    src_lab = part_of(src_o, kind)
    if kind != "jacket":
        src_lab = np.where(src_arm, -1, src_lab)
    out = np.zeros((len(p), len(groups)))
    for L in np.unique(lab):
        idx = np.nonzero(src_lab == L)[0]
        if L == 0 and kind != "jacket":
            idx = np.nonzero((~src_arm) & (src_o[:, 2] > 0.6))[0]
        tree = kdtree.KDTree(len(idx))
        for i, j in enumerate(idx):
            tree.insert(src_p[j], i)
        tree.balance()
        for vi in np.nonzero(lab == L)[0]:
            near = tree.find_n(Vector(p[vi]), 6)
            wsum = 0.0
            for _, i, d in near:
                w = 1.0 / (d + 0.01) ** 2
                out[vi] += W[idx[i]] * w
                wsum += w
            out[vi] /= wsum
    for g in groups:
        if g not in o.vertex_groups:
            o.vertex_groups.new(name=g)
    for vi in range(len(p)):
        row = out[vi]
        top = np.argsort(row)[::-1][:4]
        tot = row[top].sum()
        for gi in top:
            if row[gi] > 0.01 * tot:
                o.vertex_groups[groups[gi]].add([vi], float(row[gi] / tot), "REPLACE")


clothes = {"GEO-Warden_jacket": "jacket", "GEO-Warden_trousers": "trousers", "GEO-Warden_boot.L": "boot", "GEO-Warden_boot.R": "boot"}
for name, kind in clothes.items():
    o = bpy.data.objects[name]
    decimate(o, TARGET[kind])
    transfer(o, kind)
    h = bpy.data.objects[name + "_high"]
    p = co_np(h.data)
    ob = unplace_np(p)
    set_attr(h.data, "hl_orig", ob)
    n = normals_np(h.data)
    if kind == "jacket":
        m, carduv = K.jacket_masks(ob, n)
        set_attr(h.data, "hl_carduv", carduv)
    elif kind == "trousers":
        m = K.trouser_masks(ob, n)
    else:
        m = K.boot_masks(ob, n, 1.0 if p[:, 0].mean() > 0 else -1.0)
    for k, v in m.items():
        set_attr(h.data, k, v)
    h["hl_mat"] = "boot" if kind == "boot" else "cloth"
# the body's own weights: limit to 4 influences
bpy.ops.object.select_all(action="DESELECT")
body.select_set(True)
bpy.context.view_layer.objects.active = body
bpy.ops.object.vertex_group_limit_total(limit=4)
bpy.ops.object.vertex_group_normalize_all(lock_active=False)
bpy.data.objects.remove(src)

# outfit = jacket + trousers + boots
bpy.ops.object.select_all(action="DESELECT")
for name in clothes:
    bpy.data.objects[name].select_set(True)
jk = bpy.data.objects["GEO-Warden_jacket"]
bpy.context.view_layer.objects.active = jk
bpy.ops.object.join()
outfit = jk
outfit.name = outfit.data.name = "GEO-Warden_outfit"
outfit.data.materials.clear()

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


uv_unwrap(outfit, smart=True)
uv_unwrap(body, smart=False)
# body: the eyes' own UVs collide with the skin; give them a tiny island each, and the face twice the texel density
me = body.data
uv = me.uv_layers.active.data
o_low = np.array([a.vector for a in me.attributes["hl_orig"].data]) if "hl_orig" in me.attributes else None
bm = bmesh.new()
bm.from_mesh(me)
lay = bm.loops.layers.uv.active
bm.faces.ensure_lookup_table()
# islands by UV connectivity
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
for faces in islands.values():
    cz = sum(f.calc_center_median().z for f in faces) / len(faces)
    k = 1.45 if cz > 1.4 else 1.0
    if k != 1.0:
        c = sum((lp[lay].uv for f in faces for lp in f.loops), Vector((0, 0))) / sum(len(f.loops) for f in faces)
        for f in faces:
            for lp in f.loops:
                lp[lay].uv = c + (lp[lay].uv - c) * k
bm.to_mesh(me)
bm.free()
for o in (body, outfit):
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(rotate=True, margin=0.004)
    bpy.ops.object.mode_set(mode="OBJECT")
    for p in o.data.polygons:
        p.use_smooth = True
    for m in list(o.modifiers):
        o.modifiers.remove(m)
    a = o.modifiers.new("Armature", "ARMATURE")
    a.object = rig
    o.parent = rig
    o.matrix_parent_inverse.identity()

for o in (body, outfit):
    print(f"[warden/game_mesh] {o.name}: {tris(o)} triangles")
bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
print(f"[warden/game_mesh] -> {OUT}")
