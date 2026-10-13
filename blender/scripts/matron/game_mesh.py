"""The Matron for the game, step 1: real-time meshes bound to the rig (owner approved 2026-10-13).

From blender/matron/matron_final.blend (the approved hero):
  - her pose becomes the rig's rest pose (the clothes were simulated in it), rig scale applied
  - body at the multires base level, with the parts hidden under the gown cut away (head, neck, forearms, hands, feet stay)
  - bodice, skirt and veil at real-time density, skinned by copying the body's weights
  - the hero meshes are kept as *_high for baking (detail -> normal map, procedural materials -> textures)

    blender -b blender/matron/matron_final.blend -P blender/scripts/matron/game_mesh.py -- --out blender/matron/matron_game.blend
"""
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import body as B  # noqa: E402

argv = sys.argv[sys.argv.index("--") + 1:]
OUT = Path(argv[argv.index("--out") + 1])
scene = bpy.context.scene
rig = bpy.data.objects["RIG-Matron"]
body = bpy.data.objects["GEO-Matron_body"]


def select_only(*objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]


def apply_mods(o, keep=()):
    with bpy.context.temp_override(object=o, active_object=o, selected_objects=[o], selected_editable_objects=[o]):
        for m in list(o.modifiers):
            if m.type in keep:
                continue
            try:
                bpy.ops.object.modifier_apply(modifier=m.name)
            except RuntimeError as e:
                raise RuntimeError(f"{o.name}: cannot apply {m.name} ({m.type}): {e}")


def tris(o):
    return sum(len(p.vertices) - 2 for p in o.data.polygons)


# 1. hero copy of the body for baking: posed, full multires detail, in world space
deps = bpy.context.evaluated_depsgraph_get()
mr = body.modifiers["Multires"]
mr.levels = mr.render_levels
high_me = bpy.data.meshes.new_from_object(body.evaluated_get(deps))
high_me.transform(body.matrix_world)
high = bpy.data.objects.new("GEO-Matron_body_high", high_me)
scene.collection.objects.link(high)
for name in ("GEO-Matron_bodice", "GEO-Matron_skirt", "GEO-Matron_veil"):
    o = bpy.data.objects[name]
    hme = bpy.data.meshes.new_from_object(o.evaluated_get(deps))
    hme.transform(o.matrix_world)
    h = bpy.data.objects.new(name + "_high", hme)
    scene.collection.objects.link(h)
    for m in o.data.materials:
        h.data.materials.append(m)

# 2. bake the pose into the body (multires level 0) and make the pose the rest pose
mr.levels = 0
orig = [Vector(a.vector) for a in body.data.attributes["hl_orig"].data]
with bpy.context.temp_override(object=body, active_object=body):
    bpy.ops.object.modifier_remove(modifier="Multires")
    bpy.ops.object.modifier_apply(modifier="Armature")
select_only(rig)
bpy.ops.object.mode_set(mode="POSE")
bpy.ops.pose.select_all(action="SELECT")
bpy.ops.pose.armature_apply(selected=False)          # also bakes the long hand bones' scale into the rest pose
bpy.ops.object.mode_set(mode="OBJECT")
# apply the rig's 1.18 scale: detach the body (keeping where it is), apply scale on both, reattach
select_only(body)
bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
select_only(rig, body)
bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
body.parent = rig
body.matrix_parent_inverse.identity()

# 3. cut the body parts the gown hides (they cost triangles and poke through cloth)
bm = bmesh.new()
bm.from_mesh(body.data)
bm.verts.ensure_lookup_table()
hidden = []
for v in bm.verts:
    o = orig[v.index]
    if B.arm_weight(o) > 0.5:
        side = 1 if o.x >= 0 else -1
        s = Vector((B.SHOULDER.x * side, B.SHOULDER.y, B.SHOULDER.z))
        h = Vector((B.HAND.x * side, B.HAND.y, B.HAND.z))
        if (o - s).dot((h - s).normalized()) / (h - s).length < 0.42:     # upper arm, inside the sleeve
            hidden.append(v)
        continue
    if 0.14 < o.z < 1.37:                                                  # torso and legs under bodice and skirt
        hidden.append(v)
bmesh.ops.delete(bm, geom=hidden, context="VERTS")
bm.to_mesh(body.data)
bm.free()
arm = body.modifiers.new("Armature", "ARMATURE")
arm.object = rig

# 4. clothes at real-time density, weights copied from the body (before the cut, from the full posed body)
full = bpy.data.meshes.new_from_object(high)   # posed, full body: a weight source for cloth everywhere
src = bpy.data.objects.new("tmp_weightsrc", full)
scene.collection.objects.link(src)
# the high copy has no vertex groups: give the source the base body's groups by nearest-vertex transfer first
for g in body.vertex_groups:
    src.vertex_groups.new(name=g.name)
dt0 = src.modifiers.new("dt", "DATA_TRANSFER")
dt0.object = body
dt0.use_vert_data = True
dt0.data_types_verts = {"VGROUP_WEIGHTS"}
dt0.vert_mapping = "POLYINTERP_NEAREST"
dt0.layers_vgroup_select_src = "ALL"
dt0.layers_vgroup_select_dst = "NAME"
apply_mods(src)

LOW = {"GEO-Matron_bodice": 1, "GEO-Matron_skirt": 0, "GEO-Matron_veil": 0}
for name, sub in LOW.items():
    o = bpy.data.objects[name]
    for m in list(o.modifiers):
        # no thickness in the game (cloth is drawn double-sided); keep subdivision only where asked
        if m.type == "SOLIDIFY" or (m.type == "SUBSURF" and sub == 0):
            o.modifiers.remove(m)
        elif m.type == "SUBSURF":
            m.levels = sub
    apply_mods(o)
    ratio = {"GEO-Matron_bodice": 0.55, "GEO-Matron_skirt": 0.6, "GEO-Matron_veil": 1.0}[name]
    if ratio < 1.0:
        dec = o.modifiers.new("dec", "DECIMATE")
        dec.ratio = ratio
        dec.use_collapse_triangulate = True
        apply_mods(o)
    for g in body.vertex_groups:
        o.vertex_groups.new(name=g.name)
    dt = o.modifiers.new("dt", "DATA_TRANSFER")
    dt.object = src
    dt.use_vert_data = True
    dt.data_types_verts = {"VGROUP_WEIGHTS"}
    dt.vert_mapping = "POLYINTERP_NEAREST"
    dt.layers_vgroup_select_src = "ALL"
    dt.layers_vgroup_select_dst = "NAME"
    apply_mods(o)
    a = o.modifiers.new("Armature", "ARMATURE")
    a.object = rig
    o.parent = rig
bpy.data.objects.remove(src)

for o in (body, *(bpy.data.objects[n] for n in LOW)):
    print(f"[matron/game_mesh] {o.name}: {tris(o)} triangles")
bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
print(f"[matron/game_mesh] -> {OUT}")
