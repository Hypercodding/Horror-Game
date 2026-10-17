"""Harrow Court round 3 fixtures (owner audit 2026-10-17): builds the models of fx_wet.py, fx_plant.py, fx_rooms.py and
fx_home.py through props.py's pipeline (geometry -> unique UVs -> one baked atlas per prop, T_Hw<Name>_A/_N/_MS[/_E],
own procedural shading, no images) and saves blender/harrow/<Name>.blend.

    blender -b --factory-startup -P blender/scripts/harrow/fixtures.py -- --out blender/harrow --bake [--only SM_HwBath ...]
then per prop: scripts/asset_pipeline.sh blender/harrow/<Name>.blend --class harrow_prop --no-unity
(scripts/harrow_fixtures.sh does both, one Blender at a time, and logs the textures' provenance).
"""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
import props as P  # noqa: E402
import fx_common as C  # noqa: E402
import fx_wet as W  # noqa: E402

FIXTURES = {
    # bathroom
    "SM_HwBath": W.bath, "SM_HwWC": W.wc, "SM_HwBasin": W.basin, "SM_HwMirrorCabinet": W.mirror_cabinet,
    "SM_HwTowelRail": W.towel_rail, "SM_HwBathMat": W.bath_mat,
    # kitchen
    "SM_HwWaterHeater": W.water_heater,
    # laundry
    "SM_HwTwinTub": W.twin_tub, "SM_HwMangle": W.mangle, "SM_HwBelfastSink": W.belfast_sink,
    "SM_HwClothesLine": W.clothes_line, "SM_HwMilkCrate": W.milk_crate, "SM_HwMilkBottle": W.milk_bottle,
}
SIZES = {"SM_HwBathMat": 512, "SM_HwMilkBottle": 512, "SM_HwWaterHeater": 512, "SM_HwMirrorCabinet": 512, "SM_HwTowelRail": 512}

for _mod in ("fx_plant", "fx_rooms", "fx_home"):
    try:
        _m = __import__(_mod)
        FIXTURES.update(_m.FIXTURES)
        SIZES.update(getattr(_m, "SIZES", {}))
    except ModuleNotFoundError as e:
        if e.name != _mod:
            raise


sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import validate_asset as VA  # noqa: E402

_unwrap = P.G.unwrap


def robust_unwrap(objs, margin=0.004, angle=40.0, **kw):
    """props.py's unwrap, retried with a smaller smart-project angle while any islands fold over themselves (thin rings,
    arched bars): the validator refuses overlapping UVs in a unique-UV class."""
    for a in (angle, 28.0):
        _unwrap(objs, margin=margin, angle=a, **kw)
        bad = overlapping_faces(objs[0])
        if not bad:
            return
        print(f"[fixtures] {objs[0].name}: {len(bad)} faces overlap in UV at {a:.0f} deg")
    # the rest fold over themselves (caps meeting in a hub, a tube's tight bend): each becomes its own island, then
    # every island is packed again
    import bpy
    o = objs[0]
    for p in o.data.polygons:
        p.select = p.index in bad
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.uv.lightmap_pack(PREF_CONTEXT="SEL_FACES", PREF_MARGIN_DIV=0.2)
    bpy.ops.object.mode_set(mode="OBJECT")
    for p in o.data.polygons:
        p.select = p.material_index == 0
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(rotate=True, margin=margin)
    bpy.ops.object.mode_set(mode="OBJECT")
    print(f"[fixtures] {o.name}: split {len(bad)} folded faces into islands; now {len(overlapping_faces(o))} overlap")


def overlapping_faces(o):
    """Polygon indices (material slot 0) whose UV triangles overlap another's (the validator's test)."""
    me = o.data
    me.calc_loop_triangles()
    uv = me.uv_layers.active.data
    tris, owner = [], []
    for t in me.loop_triangles:
        if me.polygons[t.polygon_index].material_index:
            continue
        tri = tuple(tuple(uv[i].uv) for i in t.loops)
        if VA.tri_area_2d(*tri) > 1e-12:
            tris.append(VA._shrink(tri))
            owner.append(t.polygon_index)
    if VA.uv_overlaps([(a, b, c, 0, 0) for a, b, c in tris]) == 0:
        return set()
    bad = set()
    from collections import defaultdict
    cells = defaultdict(list)
    for i, t in enumerate(tris):
        xs, ys = [q[0] for q in t], [q[1] for q in t]
        for cx in range(int(min(xs) * 64), int(max(xs) * 64) + 1):
            for cy in range(int(min(ys) * 64), int(max(ys) * 64) + 1):
                cells[(cx, cy)].append(i)
    for mem in cells.values():
        for ai in range(len(mem)):
            for j in mem[ai + 1:]:
                i = mem[ai]
                if owner[i] != owner[j] and not VA._separated(tris[i], tris[j]):
                    bad.update((owner[i], owner[j]))
    return bad


def clean(builder):
    """Drops degenerate faces and doubled vertices a builder may leave (zero-area quads at a tube's seam)."""
    def run():
        import bmesh
        m, zones = builder()
        bmesh.ops.remove_doubles(m.bm, verts=m.bm.verts, dist=1e-6)
        bmesh.ops.dissolve_degenerate(m.bm, dist=1e-6, edges=m.bm.edges[:])
        zmin = min(v.co.z for v in m.bm.verts)          # the pivot rule: origin on the lowest point
        if abs(zmin) > 1e-5:
            bmesh.ops.translate(m.bm, verts=list(m.bm.verts), vec=(0, 0, -zmin))
        return m, zones
    run.__doc__ = builder.__doc__
    return run


def provenance(name):
    return {"tool": "Blender 4.2 LTS (procedural, scripted by Claude: blender/scripts/harrow/fixtures.py, fx_*.py)", "plan": "n/a",
            "licence": "own work", "prompt": "none (no AI generation)",
            "human_edits": f"Harrow Court round-3 fixture ({name}, owner audit 2026-10-17): modelled to real 1960s-70s "
                           f"dimensions; textures baked from procedural shading (own work)"}


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    ap.add_argument("--bake", action="store_true")
    ap.add_argument("--only", nargs="*")
    ap.add_argument("--list", action="store_true")
    a = ap.parse_args(argv)
    if a.list:
        print("[fixtures] " + " ".join(FIXTURES))
        return
    C.register()
    P.PROPS.update({k: clean(v) for k, v in FIXTURES.items()})
    P.G.unwrap = robust_unwrap
    P.SIZES.update(SIZES)
    P.provenance = provenance
    Path(a.out).mkdir(parents=True, exist_ok=True)
    P.TEX.mkdir(parents=True, exist_ok=True)
    for name in a.only or FIXTURES:
        P.build(name, a.bake, a.out)
        bpy.context.scene["hl_provenance"] = json.dumps(provenance(name))
        bpy.ops.wm.save_as_mainfile(filepath=str(Path(a.out) / f"{name}.blend"))


if __name__ == "__main__":
    main()
