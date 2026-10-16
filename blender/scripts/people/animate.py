"""A person for the game, step 4: one skinned mesh, LODs, the face's blend shapes and the first FBX.

  SK_<Tag>_LOD0  body + outfit (+ lenses): what the bake produced (~17-19k triangles)
  SK_<Tag>_LOD1  50 %, SK_<Tag>_LOD2  25 % (collapse decimation; 4 influences)
Blend shapes (LOD0 and LOD1; the dialogue UI drives them through PersonView):
  Blink    the upper lids roll down over the eyeballs (about the eye's centre, so they stay on its surface), the lower
           lids rise a little
  Worried  inner brows up and together, the upper lids a touch lower, the mouth corners down, lips pressed
  Afraid   brows up and together, upper lids raised (more white above the iris), the mouth stretched and a little
           open, the jaw dropped a few millimetres
Shapes are analytic displacement fields in male-equivalent base metres (masks.py coordinates), so every LOD gets
the same expression whatever its triangles. Clips come from mocap.py (motion capture).

    blender -b blender/people/<tag>/person_baked.blend -P blender/scripts/people/animate.py -- \
        --out blender/people/<tag>/person_final.blend --fbx blender/people/out/SK_<Tag>.fbx
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

import bpy
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
import pcommon as P  # noqa: E402
import common as C  # noqa: E402
import faceshapes as FS  # noqa: E402

scene = bpy.context.scene
scene.render.fps = 30
T = P.TAG


def select_only(*objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]


def main():
    rig = bpy.data.objects["RIG-Warden"]
    out, fbx = Path(C.arg("--out")), Path(C.arg("--fbx"))
    body, outfit = bpy.data.objects["GEO-Warden_body"], bpy.data.objects["GEO-Warden_outfit"]
    parts = [body, outfit] + ([bpy.data.objects["GEO-Warden_lens"]] if "GEO-Warden_lens" in bpy.data.objects else [])
    select_only(*parts)
    bpy.context.view_layer.objects.active = body
    bpy.ops.object.join()
    mesh = body
    mesh.name = mesh.data.name = f"SK_{T}_LOD0"
    bpy.ops.object.vertex_group_limit_total(limit=4)
    bpy.ops.object.vertex_group_normalize_all(lock_active=False)
    lods = [mesh]
    for lod, ratio in ((1, 0.5), (2, 0.25)):
        c = mesh.copy()
        c.data = mesh.data.copy()
        c.name = c.data.name = f"SK_{T}_LOD{lod}"
        scene.collection.objects.link(c)
        d = c.modifiers.new("dec", "DECIMATE")
        d.ratio = ratio
        d.use_collapse_triangulate = True
        with bpy.context.temp_override(object=c, active_object=c):
            bpy.ops.object.modifier_move_to_index(modifier="dec", index=0)
            bpy.ops.object.modifier_apply(modifier="dec")
        select_only(c)
        bpy.ops.object.vertex_group_limit_total(limit=4)
        bpy.ops.object.vertex_group_normalize_all(lock_active=False)
        lods.append(c)
    faces = {}
    for o in lods[:2]:
        faces[o.name] = FS.add_shapes(o)
    tri = {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in lods}
    for k, v in tri.items():
        P.log("animate", f"{k}: {v} triangles")
    rig.name = rig.data.name = f"SK_{T}"
    scene["hl_provenance"] = json.dumps({
        "tool": "Blender 4.2 (blender/scripts/people: body, garments, game_mesh, materials, game_bake, animate)",
        "plan": "n/a", "licence": f"own work on a CC0 base (Blender Studio Human Base Meshes v1.4.1, {C.BASE})",
        "prompt": "none (no AI generation)", "human_edits": f"procedural by script from {P.SPEC['source']}"})
    bpy.ops.wm.save_as_mainfile(filepath=str(out))
    fbx.parent.mkdir(parents=True, exist_ok=True)
    info = {"character": T, "person": P.LOOK["person"], "look": P.LOOK["id"],
            "height_m": round(max(v.co.z for v in mesh.data.vertices), 3), "triangles": tri,
            "blend_shapes": ["Blink", "Worried", "Afraid"], "blend_shape_vertices": faces,
            "bones": [b.name for b in rig.data.bones]}
    (fbx.parent / f"SK_{T}.json").write_text(json.dumps(info, indent=2) + "\n")
    P.log("animate", f"-> {out}")


if __name__ == "__main__":
    main()
