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


def make_lod(src, name: str, ratio: float, uv_borders: bool = True, budget: int = 0):
    """With `budget`, a LOD whose protected decimation stays over it (scanned meshes: nearly every vertex sits on a
    UV border or an open edge) is redone without the protection, collapsing across borders, until it fits."""
    dup = _decimated_copy(src, name, ratio, protect=True, uv_borders=uv_borders)
    if budget and hl.triangles(dup) > budget:
        bpy.data.objects.remove(dup, do_unlink=True)
        r = ratio
        for attempt in range(6):
            dup = _decimated_copy(src, name, r, protect=False, uv_borders=uv_borders)
            if hl.triangles(dup) <= budget or attempt == 5:
                break
            r *= budget / hl.triangles(dup) * 0.97
            bpy.data.objects.remove(dup, do_unlink=True)
        print(f"[make_lods] {name}: UV borders not protected (protected decimation stayed over the {budget} budget)")
        # still over: many tiny loose parts (wires, springs) that collapse cannot reduce; drop the smallest at distance
        for frac in (0.25, 0.5, 0.75):
            if hl.triangles(dup) <= budget:
                break
            bpy.data.objects.remove(dup, do_unlink=True)
            dup = _decimated_copy(src, name, 1.0, protect=False, uv_borders=uv_borders)
            dropped = _drop_small_parts(dup, frac)
            r = min(1.0, budget / max(1, hl.triangles(dup)) * 0.97)
            for _ in range(4):
                if hl.triangles(dup) <= budget:
                    break
                _decimate_in_place(dup, r)
                r = min(1.0, budget / max(1, hl.triangles(dup)) * 0.97)
            print(f"[make_lods] {name}: dropped the smallest {dropped} loose parts ({frac:.0%}) to reach the budget")
    return dup


def _loose_parts(obj):
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.faces.ensure_lookup_table()
    seen, parts = set(), []
    for f in bm.faces:
        if f.index in seen:
            continue
        stack, faces = [f], []
        seen.add(f.index)
        while stack:
            g = stack.pop()
            faces.append(g.index)
            for e in g.edges:
                for h in e.link_faces:
                    if h.index not in seen:
                        seen.add(h.index)
                        stack.append(h)
        co = [v.co for i in faces for v in bm.faces[i].verts]
        diag = (max(c.x for c in co) - min(c.x for c in co)) ** 2 + (max(c.y for c in co) - min(c.y for c in co)) ** 2 \
            + (max(c.z for c in co) - min(c.z for c in co)) ** 2
        parts.append((diag, faces))
    bm.free()
    return parts


def _drop_small_parts(obj, frac: float) -> int:
    import bmesh
    parts = sorted(_loose_parts(obj), key=lambda p: p[0])
    drop = {i for _, faces in parts[: int(len(parts) * frac)] for i in faces}
    if not drop:
        return 0
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.faces.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[bm.faces[i] for i in drop], context="FACES")
    bm.to_mesh(obj.data)
    bm.free()
    return int(len(parts) * frac)


def _decimate_in_place(obj, ratio: float):
    mod = obj.modifiers.new("hl_decimate", "DECIMATE")
    mod.decimate_type = "COLLAPSE"
    mod.ratio = ratio
    mod.use_collapse_triangulate = False
    with bpy.context.temp_override(object=obj, active_object=obj):
        bpy.ops.object.modifier_move_to_index(modifier=mod.name, index=0)
        bpy.ops.object.modifier_apply(modifier=mod.name)


def _decimated_copy(src, name: str, ratio: float, protect: bool, uv_borders: bool):
    dup = src.copy()
    dup.data = src.data.copy()
    dup.name = name
    dup.data.name = name
    for c in src.users_collection:
        c.objects.link(dup)
    group = seam_group(dup, uv_borders) if protect else None
    mod = dup.modifiers.new("hl_decimate", "DECIMATE")
    mod.decimate_type = "COLLAPSE"
    mod.ratio = ratio
    mod.use_collapse_triangulate = False
    if group:
        mod.vertex_group = group
        mod.vertex_group_factor = 1.0
    # decimate first, so it works on the rest pose; armature modifiers stay live
    with bpy.context.temp_override(object=dup, active_object=dup):
        bpy.ops.object.modifier_move_to_index(modifier=mod.name, index=0)
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if group:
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
            lods[n] = make_lod(prev, f"{base}_LOD{n}", ratio, uv_borders=cls.get("unique_uvs", True), budget=cls["lod"][n])
            print(f"[make_lods] {lods[n].name}: {hl.triangles(prev)} -> {hl.triangles(lods[n])} triangles")
        lod_root(base, lods.values())
    if a.save:
        bpy.ops.wm.save_mainfile()
        print(f"[make_lods] saved {bpy.data.filepath}")


if __name__ == "__main__":
    main()
