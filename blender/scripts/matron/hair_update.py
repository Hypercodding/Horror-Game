"""Swap new hair cards (hair_build.py) into the finished game Matron and re-export SK_Matron.fbx, without re-running
the whole pipeline (scripts/matron_game.sh re-bakes every texture; this only touches the hair). The hero strands come
from matron_final.blend; they are in the game asset's rest space.

    blender -b blender/matron/matron_game.blend -P blender/scripts/matron/hair_update.py -- \
        --final blender/matron/matron_final.blend --tex unity/Assets/Art/Monsters/Textures --fbx unity/Assets/Art/Monsters/SK_Matron.fbx
"""
import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
import hair_build as HB  # noqa: E402

argv = sys.argv[sys.argv.index("--") + 1:]
FINAL = Path(argv[argv.index("--final") + 1])
TEX = Path(argv[argv.index("--tex") + 1])
FBX = Path(argv[argv.index("--fbx") + 1])
scene = bpy.context.scene
rig = bpy.data.objects["SK_Matron"]
with bpy.data.libraries.load(str(FINAL), link=False) as (src, dst):
    dst.objects = ["HAIR-Matron"]
hair = dst.objects[0]
scene.collection.objects.link(hair)
mat = bpy.data.materials["M_MatronHair"]
rig.data.pose_position = "REST"
bpy.context.view_layer.update()
for o in scene.objects:                       # the rig is at rest: the body evaluates to its rest shape for the cap
    for m in o.modifiers:
        if m.type == "ARMATURE":
            m.show_viewport = m.show_render = True
built = HB.build_all(hair, rig, "head", body=bpy.data.objects["SK_Matron_Body_LOD0"])
rig.data.pose_position = "POSE"
for lod, (obj, tris) in enumerate(built):
    name = f"SK_Matron_Hair_LOD{lod}"
    old = bpy.data.objects.get(name)
    if old is not None:
        bpy.data.objects.remove(old)
    obj.name = obj.data.name = name
    obj.data.materials.clear()
    obj.data.materials.append(mat)
bpy.data.objects.remove(hair)
HB.save_textures(TEX)
for o in scene.objects:
    if o.type == "MESH":
        print(f"[matron/hair_update] {o.name}: {sum(len(p.vertices) - 2 for p in o.data.polygons)} triangles")
bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(
    filepath=str(FBX), use_selection=True, object_types={"ARMATURE", "MESH"},
    apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
    add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X", use_armature_deform_only=True,
    bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
    bake_anim_simplify_factor=0.0, mesh_smooth_type="FACE", use_tspace=True, path_mode="STRIP")
print(f"[matron/hair_update] {len([a for a in bpy.data.actions if a.name.startswith('Matron_')])} clips -> {FBX}")
