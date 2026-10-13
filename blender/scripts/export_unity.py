"""FBX export for Unity (research/27 Day 43).

    blender -b SM_Crate.blend -P blender/scripts/export_unity.py -- --out unity/Assets/Art/Props/SM_Crate.fbx

Exports the asset's LOD root (an empty named after the asset, made by make_lods.py) with every *_LODn child,
collision meshes (COL_*) and the armature. Axes and scale are converted so the asset arrives in Unity with
scale 1, no rotation on the root, and Y up: Unity then creates a LOD Group from the _LOD0/_LOD1/_LOD2 names.
Bake sources (*_high) are never exported.
"""
from __future__ import annotations

import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
import hl_common as hl  # noqa: E402


def main():
    import argparse
    ap = argparse.ArgumentParser(prog="export_unity.py")
    ap.add_argument("--out", required=True)
    a = ap.parse_args(hl.script_args())
    out = Path(a.out)
    out.parent.mkdir(parents=True, exist_ok=True)

    keep = [o for o in bpy.context.scene.objects if not o.name.lower().endswith("_high")]
    bpy.ops.object.select_all(action="DESELECT")
    for o in keep:
        if o.type in {"MESH", "ARMATURE", "EMPTY"}:
            o.hide_set(False)
            o.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=str(out),
        use_selection=True,
        object_types={"MESH", "ARMATURE", "EMPTY"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",   # 1 Blender metre = 1 Unity unit, root scale 1
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,             # Y-up baked into the meshes: no -90 deg X rotation on import
        use_mesh_modifiers=True,               # but skinning stays a live armature (exported separately)
        mesh_smooth_type="FACE",
        use_tspace=True,
        add_leaf_bones=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        bake_anim=False,
        path_mode="STRIP",                     # materials are authored in Unity; never copy textures
        embed_textures=False,
    )
    lods = sorted(o.name for o in keep if o.type == "MESH" and hl.lod_of(o.name)[1] >= 0 and "_LOD" in o.name)
    print(f"[export_unity] {out} ({', '.join(lods) or 'no LOD meshes'})")


if __name__ == "__main__":
    main()
