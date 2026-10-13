"""Normal and AO baking from a high-poly (or AI-source) mesh onto the low-poly LOD0 (research/27 Day 43).

    blender -b SM_Crate.blend -P blender/scripts/bake.py -- --class prop --out unity/Assets/Art/Props [--samples 32]

Pairs every <Base>_high mesh with <Base>_LOD0 and bakes, with Cycles on the CPU (works headless, no GPU needed):
  <Base>_N.png    tangent-space normal map (OpenGL / Y+, which is what Unity expects)
  <Base>_AO.png   ambient occlusion (goes into the R channel of the _ORM mask when the material is authored)
Image size is the class atlas size from blender/config/asset_budgets.json. The cage extrusion is 2 % of the
asset's size so thin parts do not bake through.
"""
from __future__ import annotations

import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
import hl_common as hl  # noqa: E402


def bake_target(low, image):
    """Every material on the low-poly needs an active image node for Cycles to bake into."""
    if not low.material_slots or low.material_slots[0].material is None:
        low.data.materials.append(bpy.data.materials.new(low.name + "_bake"))
    for slot in low.material_slots:
        mat = slot.material
        mat.use_nodes = True
        node = mat.node_tree.nodes.get("hl_bake") or mat.node_tree.nodes.new("ShaderNodeTexImage")
        node.name = "hl_bake"
        node.image = image
        mat.node_tree.nodes.active = node


def bake(low, high, kind: str, size: int, out: Path, extrusion: float) -> Path:
    base = hl.lod_of(low.name)[0]
    suffix = {"NORMAL": "N", "AO": "AO"}[kind]
    img = bpy.data.images.new(f"{base}_{suffix}", size, size, alpha=False, float_buffer=False)
    if kind == "NORMAL":
        img.colorspace_settings.name = "Non-Color"
    bake_target(low, img)
    bpy.ops.object.select_all(action="DESELECT")
    high.select_set(True)
    low.select_set(True)
    bpy.context.view_layer.objects.active = low
    bpy.ops.object.bake(type=kind, use_selected_to_active=True, cage_extrusion=extrusion, margin=8,
                        normal_space="TANGENT", normal_r="POS_X", normal_g="POS_Y", normal_b="POS_Z")
    path = out / f"{base}_{suffix}.png"
    img.filepath_raw = str(path)
    img.file_format = "PNG"
    img.save()
    # leave the low-poly's materials as they were
    for slot in low.material_slots:
        node = slot.material.node_tree.nodes.get("hl_bake")
        if node:
            slot.material.node_tree.nodes.remove(node)
    return path


def main():
    import argparse
    ap = argparse.ArgumentParser(prog="bake.py")
    ap.add_argument("--class", dest="cls", required=True)
    ap.add_argument("--out", required=True)
    ap.add_argument("--samples", type=int, default=32)
    a = ap.parse_args(hl.script_args())
    out = Path(a.out)
    out.mkdir(parents=True, exist_ok=True)
    size = hl.load_config()["classes"][a.cls]["atlas_px"]

    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = a.samples
    pairs = []
    for high in [o for o in scene.objects if o.type == "MESH" and o.name.lower().endswith("_high")]:
        base = high.name[: -len("_high")]
        low = bpy.data.objects.get(base + "_LOD0") or bpy.data.objects.get(base)
        if low is None:
            print(f"[bake] {high.name}: no {base}_LOD0 to bake onto")
            continue
        pairs.append((low, high))
    if not pairs:
        print("[bake] nothing to bake (no *_high meshes)")
        return
    for low, high in pairs:
        dims = max(low.dimensions)
        for kind in ("NORMAL", "AO"):
            path = bake(low, high, kind, size, out, extrusion=0.02 * dims)
            print(f"[bake] {low.name} <- {high.name}: {kind} {size}px -> {path}")


if __name__ == "__main__":
    main()
