"""LOD generation (research/27 Day 43): LOD1, LOD2... at about 50 % of the previous LOD's triangles.

    blender -b SM_Crate.blend -P blender/scripts/make_lods.py -- --class prop [--save]

For every LOD0 mesh, makes the missing LODs the class allows (blender/config/asset_budgets.json), each a copy of the
previous LOD with a Collapse decimation applied. UV-island borders and seams are kept: decimation runs with
symmetry off and triangulation off, and seam edges are protected through a vertex group so collapses happen inside
islands. Existing LODs are left alone. Renames an unsuffixed mesh to *_LOD0 and parents all LODs under an empty
named after the asset, which is how Unity's FBX importer builds a LOD Group.
"""
from __future__ import annotations

import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
import hl_common as hl  # noqa: E402


def seam_group(obj, uv_borders: bool = True) -> str:
    """Vertex group weighting seam / UV-border vertices 0 (protected) and everything else 1."""
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    uv = bm.loops.layers.uv.active
    protect = set()
    for e in bm.edges:
        if e.seam or e.is_boundary:
            protect.update(v.index for v in e.verts)
        elif uv_borders and uv is not None and len(e.link_loops) == 2:
            l1, l2 = e.link_loops
            # the two faces map this edge to different UV positions: an island border
            a1, b1 = l1[uv].uv, l1.link_loop_next[uv].uv
            a2, b2 = l2.link_loop_next[uv].uv, l2[uv].uv
            if (a1 - a2).length > 1e-5 or (b1 - b2).length > 1e-5:
                protect.update(v.index for v in e.verts)
    bm.free()
    g = obj.vertex_groups.get("hl_lod_keep") or obj.vertex_groups.new(name="hl_lod_keep")
    g.add([v.index for v in obj.data.vertices], 1.0, "REPLACE")
    if protect:
        g.add(list(protect), 0.0, "REPLACE")
    return g.name


def make_lod(src, name: str, ratio: float, uv_borders: bool = True):
    dup = src.copy()
    dup.data = src.data.copy()
    dup.name = name
    dup.data.name = name
    for c in src.users_collection:
        c.objects.link(dup)
    group = seam_group(dup, uv_borders)
    mod = dup.modifiers.new("hl_decimate", "DECIMATE")
    mod.decimate_type = "COLLAPSE"
    mod.ratio = ratio
    mod.use_collapse_triangulate = False
    mod.vertex_group = group
    mod.vertex_group_factor = 1.0
    # decimate first, so it works on the rest pose; armature modifiers stay live
    with bpy.context.temp_override(object=dup, active_object=dup):
        bpy.ops.object.modifier_move_to_index(modifier=mod.name, index=0)
        bpy.ops.object.modifier_apply(modifier=mod.name)
    dup.vertex_groups.remove(dup.vertex_groups[group])
    return dup


def lod_root(base: str, members):
    root = bpy.data.objects.get(base)
    if root is None:
        root = bpy.data.objects.new(base, None)
        bpy.context.scene.collection.objects.link(root)
    for o in members:
        if o.parent is None or o.parent.type != "ARMATURE":
            mw = o.matrix_world.copy()
            o.parent = root
            o.matrix_world = mw
        elif o.parent.parent is None:
            o.parent.parent = root
    return root


def main():
    import argparse
    ap = argparse.ArgumentParser(prog="make_lods.py")
    ap.add_argument("--class", dest="cls", required=True)
    ap.add_argument("--save", action="store_true", help="save the .blend in place")
    a = ap.parse_args(hl.script_args())
    cfg = hl.load_config()
    cls = cfg["classes"][a.cls]
    ratio = cfg["lod_ratio"]
    meshes = hl.asset_meshes()
    for o in meshes:
        base, lod = hl.lod_of(o.name)
        if lod == 0 and not o.name.endswith("_LOD0"):
            o.name = base + "_LOD0"
    by_base = {}
    for o in hl.asset_meshes():
        base, lod = hl.lod_of(o.name)
        by_base.setdefault(base, {})[lod] = o
    for base, lods in sorted(by_base.items()):
        if 0 in lods and hl.triangles(lods[0]) < cfg.get("lod_min_tris", 0):
            print(f"[make_lods] {base}: {hl.triangles(lods[0])} triangles, below lod_min_tris: LOD0 only")
            lod_root(base, lods.values())
            continue
        for n in range(1, len(cls["lod"])):
            if n in lods:
                continue
            prev = lods[n - 1]
            # tiling-material classes (box-projected UVs) need no UV-border protection
            lods[n] = make_lod(prev, f"{base}_LOD{n}", ratio, uv_borders=cls.get("unique_uvs", True))
            print(f"[make_lods] {lods[n].name}: {hl.triangles(prev)} -> {hl.triangles(lods[n])} triangles")
        lod_root(base, lods.values())
    if a.save:
        bpy.ops.wm.save_mainfile()
        print(f"[make_lods] saved {bpy.data.filepath}")


if __name__ == "__main__":
    main()
