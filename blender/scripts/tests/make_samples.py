"""Builds the validator's test assets (Day 42): one good prop and two broken ones.

    blender -b --factory-startup -P blender/scripts/tests/make_samples.py -- <out_dir>
Writes good_barrel.blend (class prop), broken_crate.blend (class prop), broken_figure.blend (class npc).
"""
import json
import sys
from pathlib import Path

import bpy

out = Path(sys.argv[sys.argv.index("--") + 1])
out.mkdir(parents=True, exist_ok=True)
PROVENANCE = json.dumps({"tool": "Blender (hand-modelled test sample)", "plan": "n/a", "licence": "own work", "human_edits": "all"})


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def material(name):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    return m


def smart_uv(obj):
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(island_margin=0.02)
    bpy.ops.object.mode_set(mode="OBJECT")


def stacked_uv(obj):
    """Every face mapped onto the whole 0-1 square: overlapping UVs."""
    me = obj.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers[0].data
    corners = [(0, 0), (1, 0), (1, 1), (0, 1)]
    for p in me.polygons:
        for k, li in enumerate(p.loop_indices):
            uv[li].uv = corners[k % 4]


def barrel(name, radius=0.22, height=0.5, cuts=3, verts=32, cap="TRIFAN"):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=height, end_fill_type=cap, location=(0, 0, height / 2))
    o = bpy.context.active_object
    o.name = name
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="DESELECT")
    bpy.ops.object.mode_set(mode="OBJECT")
    # horizontal loop cuts: select side edges and subdivide
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.subdivide(number_cuts=cuts)
    bpy.ops.object.mode_set(mode="OBJECT")
    # origin at the floor contact
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    return o


# 1. good: SM_Barrel_LOD0, prop, UVs unwrapped, scale applied, origin on the floor, one material, provenance
reset()
o = barrel("SM_Barrel_LOD0")
smart_uv(o)
o.data.materials.append(material("M_Barrel"))
# a high-poly bake source: the same barrel, smoothed, with hoops pressed in
hi = o.copy()
hi.data = o.data.copy()
hi.name = "SM_Barrel_high"
bpy.context.scene.collection.objects.link(hi)
sub = hi.modifiers.new("sub", "SUBSURF")
sub.levels = sub.render_levels = 2
tex = bpy.data.textures.new("hoops", "STUCCI")
tex.noise_scale = 0.05
disp = hi.modifiers.new("disp", "DISPLACE")
disp.texture = tex
disp.strength = 0.004
with bpy.context.temp_override(object=hi, active_object=hi):
    bpy.ops.object.modifier_apply(modifier="sub")
    bpy.ops.object.modifier_apply(modifier="disp")
bpy.context.scene["hl_provenance"] = PROVENANCE
bpy.ops.wm.save_as_mainfile(filepath=str(out / "good_barrel.blend"))

# 2. broken prop: bad name, unapplied scale, no UVs, origin in the middle, no provenance
reset()
bpy.ops.mesh.primitive_cube_add(size=0.4, location=(0, 0, 0.4))
o = bpy.context.active_object
o.name = "Crate"
o.scale = (2, 2, 2)
o.data.uv_layers.remove(o.data.uv_layers[0])
o.data.materials.append(material("M_Crate"))
bpy.ops.wm.save_as_mainfile(filepath=str(out / "broken_crate.blend"))

# 3. broken npc: n-gon caps on a deforming mesh, 5 influences per vertex, stacked UVs, Hunyuan provenance
reset()
o = barrel("SK_Figure_LOD0", radius=0.25, height=1.7, cuts=4, cap="NGON")
stacked_uv(o)
o.data.materials.append(material("M_Figure"))
bpy.ops.object.armature_add(location=(0, 0, 0))
arm = bpy.context.active_object
arm.name = "ARM_Figure"
bpy.ops.object.mode_set(mode="EDIT")
root = arm.data.edit_bones[0]
root.name = "Root"
for i in range(5):
    b = arm.data.edit_bones.new(f"Bone{i}")
    b.head, b.tail = (0, 0, 0.3 * i), (0, 0, 0.3 * i + 0.3)
    b.parent = root
bpy.ops.object.mode_set(mode="OBJECT")
mod = o.modifiers.new("Armature", "ARMATURE")
mod.object = arm
for i in range(5):
    g = o.vertex_groups.new(name=f"Bone{i}")
    g.add([v.index for v in o.data.vertices], 0.2, "REPLACE")
bpy.context.scene["hl_provenance"] = json.dumps({"tool": "Hunyuan3D", "plan": "free tier", "licence": "?"})
bpy.ops.wm.save_as_mainfile(filepath=str(out / "broken_figure.blend"))
print("samples ->", out)
