"""Stand-in for the entity (the Matron) for look tests: a static silhouette, replaced by the real rigged body
(research/27 Days 50-54). Human-but-wrong (docs/art-bible.md section 6): too tall, a 0.45 m neck, the head tilted
70 degrees, arms hanging to the knees, the face hidden by hair.

    blender -b --factory-startup -P blender/scripts/kit/entity_standin.py -- --out blender/kit
"""
import json
import math
import sys
from pathlib import Path

import bpy

out = Path(sys.argv[sys.argv.index("--") + 1:][1] if "--out" in sys.argv else "blender/kit")
out.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name, color, rough, sheen=0.0, sss=0.0):
    m = bpy.data.materials.new("M_" + name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Roughness"].default_value = rough
    (b.inputs.get("Sheen Weight") or b.inputs["Sheen"]).default_value = sheen
    (b.inputs.get("Subsurface Weight") or b.inputs["Subsurface"]).default_value = sss
    return m


SKIN = mat("Skin", (0.26, 0.28, 0.26), 0.45, sss=0.15)
SHROUD = mat("Shroud", (0.022, 0.024, 0.023), 0.95, sheen=0.4)
parts = []


def cyl(r, depth, loc, m, rot=(0, 0, 0), verts=12):
    bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=depth, location=loc, rotation=rot, vertices=verts)
    o = bpy.context.active_object
    o.data.materials.append(m)
    parts.append(o)
    return o


for dx in (-0.12, 0.12):
    cyl(0.07, 1.1, (dx, 0, 0.55), SKIN)
bpy.ops.mesh.primitive_cone_add(radius1=0.42, radius2=0.2, depth=1.5, vertices=40, location=(0, 0, 1.15))
gown = bpy.context.active_object
gown.data.materials.append(SHROUD)
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.subdivide(number_cuts=6)
bpy.ops.object.mode_set(mode="OBJECT")
tex = bpy.data.textures.new("rag", "CLOUDS")
tex.noise_scale = 0.12
d = gown.modifiers.new("rag", "DISPLACE")
d.texture = tex
d.strength = 0.06
with bpy.context.temp_override(object=gown, active_object=gown):
    bpy.ops.object.modifier_apply(modifier="rag")
parts.append(gown)
cyl(0.17, 0.5, (0, 0, 2.05), SHROUD, verts=16)
cyl(0.045, 0.45, (0.03, 0, 2.5), SKIN, rot=(0, math.radians(8), 0), verts=10)
bpy.ops.mesh.primitive_uv_sphere_add(radius=0.11, location=(0.14, 0, 2.72), segments=16, ring_count=10)
head = bpy.context.active_object
head.scale = (1.0, 0.85, 1.25)
head.rotation_euler = (0, math.radians(70), 0)
head.data.materials.append(SKIN)
parts.append(head)
for i in range(9):
    cyl(0.012, 0.75, (0.2 + (i - 4) * 0.02, ((i % 3) - 1) * 0.03, 2.35), SHROUD, rot=(0, math.radians(4 * (i - 4)), 0), verts=5)
for side in (-1, 1):
    cyl(0.035, 1.25, (side * 0.22, 0, 1.55), SKIN, rot=(0, math.radians(side * 4), 0), verts=8)
    for f in range(4):
        cyl(0.008, 0.22, (side * 0.27 + f * 0.012 * side, (f - 1.5) * 0.015, 0.83), SKIN, verts=5)

bpy.ops.object.select_all(action="DESELECT")
for p in parts:
    p.select_set(True)
bpy.context.view_layer.objects.active = gown
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
bpy.ops.object.join()
ent = bpy.context.active_object
ent.name = "SM_EntityStandIn_LOD0"
ent.data.name = ent.name
bpy.context.scene.cursor.location = (0, 0, 0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
bpy.ops.object.shade_smooth()
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.smart_project(island_margin=0.01)
bpy.ops.object.mode_set(mode="OBJECT")
bpy.context.scene["hl_provenance"] = json.dumps({"tool": f"Blender {bpy.app.version_string} (procedural, scripted by Claude)",
                                                 "plan": "n/a", "licence": "own work", "prompt": "none (no AI generation)",
                                                 "human_edits": "none yet", "note": "look-test stand-in, not for release"})
bpy.ops.wm.save_as_mainfile(filepath=str(out / "SM_EntityStandIn.blend"))
print(f"[entity_standin] {len(ent.data.polygons)} faces -> {out / 'SM_EntityStandIn.blend'}")
