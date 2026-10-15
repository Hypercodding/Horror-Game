"""Headless asset validator (research/27 Day 42, docs/art-bible.md, budgets in blender/config/asset_budgets.json).

    blender -b SM_Crate.blend -P blender/scripts/validate_asset.py -- --class prop [--json out.json] [--allow-missing-lods]

Checks: triangles per LOD, UV map present, no UV overlaps (classes with unique UVs), texel density band,
no n-gons in deforming meshes, applied scale/rotation, pivot on the floor, naming, material count, bone count,
max influences per vertex, and the provenance tag. Prints a short report plus one `HL_RESULT {json}` line,
writes --json if given, and exits 1 when any error is found.
"""
from __future__ import annotations

import json
import math
import re
import sys
import time
from collections import defaultdict
from pathlib import Path

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import hl_common as hl  # noqa: E402


class Result:
    def __init__(self, cls: str):
        self.cls, self.errors, self.warnings, self.stats = cls, [], [], {}

    def error(self, rule: str, msg: str):
        self.errors.append({"rule": rule, "message": msg})

    def warn(self, rule: str, msg: str):
        self.warnings.append({"rule": rule, "message": msg})


# ---------- UV helpers ----------

def uv_triangles(obj):
    """[(uv0, uv1, uv2, world_area, material_index)] for the first UV map, from the evaluated mesh."""
    deps = bpy.context.evaluated_depsgraph_get()
    ev = obj.evaluated_get(deps)
    mesh = ev.to_mesh()
    try:
        if not mesh.uv_layers:
            return None
        uv = mesh.uv_layers[0].data
        mesh.calc_loop_triangles()
        mw = obj.matrix_world
        verts = [mw @ v.co for v in mesh.vertices]
        out = []
        for t in mesh.loop_triangles:
            a, b, c = (tuple(uv[i].uv) for i in t.loops)
            p0, p1, p2 = (verts[i] for i in t.vertices)
            out.append((a, b, c, ((p1 - p0).cross(p2 - p0)).length / 2, mesh.polygons[t.polygon_index].material_index))
        return out
    finally:
        ev.to_mesh_clear()


def tri_area_2d(a, b, c) -> float:
    return abs((b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])) / 2


def _shrink(t, f=0.995):
    cx, cy = (t[0][0] + t[1][0] + t[2][0]) / 3, (t[0][1] + t[1][1] + t[2][1]) / 3
    return [(cx + (p[0] - cx) * f, cy + (p[1] - cy) * f) for p in t]


def _separated(t1, t2) -> bool:
    for tri in (t1, t2):
        for i in range(3):
            p, q = tri[i], tri[(i + 1) % 3]
            nx, ny = q[1] - p[1], p[0] - q[0]
            a = [nx * v[0] + ny * v[1] for v in t1]
            b = [nx * v[0] + ny * v[1] for v in t2]
            if max(a) < min(b) or max(b) < min(a):
                return True
    return False


def uv_overlaps(tris, limit: int = 500) -> int:
    """Triangles whose UVs overlap another triangle (shared edges and corners do not count).
    Stops counting at `limit`: fully stacked UVs would otherwise cost O(n^2)."""
    shapes = [_shrink(t[:3]) for t in tris if tri_area_2d(*t[:3]) > 1e-12]
    if not shapes:
        return 0
    n = max(8, int(math.sqrt(len(shapes))))
    xs = [p[0] for s in shapes for p in s]
    ys = [p[1] for s in shapes for p in s]
    x0, y0 = min(xs), min(ys)
    w, h = max(max(xs) - x0, 1e-9), max(max(ys) - y0, 1e-9)
    cells = defaultdict(list)
    boxes = []
    for i, s in enumerate(shapes):
        bx0, bx1 = min(p[0] for p in s), max(p[0] for p in s)
        by0, by1 = min(p[1] for p in s), max(p[1] for p in s)
        boxes.append((bx0, bx1, by0, by1))
        for cx in range(int((bx0 - x0) / w * (n - 1e-9)), int((bx1 - x0) / w * (n - 1e-9)) + 1):
            for cy in range(int((by0 - y0) / h * (n - 1e-9)), int((by1 - y0) / h * (n - 1e-9)) + 1):
                cells[(cx, cy)].append(i)
    bad, checked = set(), set()
    for members in cells.values():
        for ai in range(len(members)):
            i = members[ai]
            for j in members[ai + 1:]:
                if (i, j) in checked:
                    continue
                checked.add((i, j))
                a, b = boxes[i], boxes[j]
                if a[1] < b[0] or b[1] < a[0] or a[3] < b[2] or b[3] < a[2]:
                    continue
                if not _separated(shapes[i], shapes[j]):
                    bad.update((i, j))
                    if len(bad) >= limit:
                        return len(bad)
    return len(bad)


def texture_size(obj, default: int, slot_index: int | None = None) -> tuple[int, int, str]:
    """The texture the material uses (the slot's own when slot_index is given: glass and cut-outs map their own)."""
    slots = obj.material_slots if slot_index is None else obj.material_slots[slot_index:slot_index + 1]
    for slot in slots:
        mat = slot.material
        if mat and mat.use_nodes:
            for node in mat.node_tree.nodes:
                if node.type == "TEX_IMAGE" and node.image and node.image.size[0] > 0:
                    return node.image.size[0], node.image.size[1], node.image.name
    return default, default, f"class default {default}px"


# ---------- checks ----------

def check(cls_name: str, allow_missing_lods: bool) -> Result:
    cfg = hl.load_config()
    if cls_name not in cfg["classes"]:
        raise SystemExit(f"unknown class {cls_name!r}; one of {sorted(cfg['classes'])}")
    cls = cfg["classes"][cls_name]
    r = Result(cls_name)
    meshes = hl.asset_meshes()
    if not meshes:
        r.error("meshes", "no render meshes in the file")
        return r

    # naming
    pattern = re.compile(cfg["naming"]["pattern"])
    for o in meshes:
        if not pattern.match(o.name):
            r.error("naming", f"{o.name}: does not match {cfg['naming']['pattern']} (e.g. SM_Crate_LOD0)")
        elif cls["skinned"] and not o.name.startswith("SK_"):
            r.error("naming", f"{o.name}: skinned classes use the SK_ prefix")
        elif not cls["skinned"] and not o.name.startswith("SM_"):
            r.error("naming", f"{o.name}: static classes use the SM_ prefix")

    # triangles per LOD
    by_lod = defaultdict(int)
    for o in meshes:
        by_lod[hl.lod_of(o.name)[1]] += hl.triangles(o)
    r.stats["triangles"] = {f"LOD{k}": v for k, v in sorted(by_lod.items())}
    budgets = cls["lod"]
    for lod, tris in sorted(by_lod.items()):
        if lod >= len(budgets):
            r.error("lods", f"LOD{lod} present but class {cls_name} has only {len(budgets)} LOD(s)")
        elif tris > budgets[lod]:
            r.error("triangles", f"LOD{lod}: {tris} triangles > budget {budgets[lod]}")
    small = by_lod.get(0, 0) < cfg.get("lod_min_tris", 0)
    for lod in range(len(budgets)):
        if lod not in by_lod and not small:
            (r.warn if allow_missing_lods else r.error)("lods", f"LOD{lod} missing (run make_lods.py)")
    for lod in range(1, len(budgets)):
        if lod in by_lod and lod - 1 in by_lod and by_lod[lod] > by_lod[lod - 1] * (cfg["lod_ratio"] + 0.15):
            r.warn("lods", f"LOD{lod} keeps {by_lod[lod] / max(1, by_lod[lod - 1]):.0%} of LOD{lod - 1} (target ~{cfg['lod_ratio']:.0%})")

    lod0 = [o for o in meshes if hl.lod_of(o.name)[1] == 0]

    # UVs, overlaps, texel density (LOD0)
    uv_px, world = 0.0, 0.0
    for o in meshes:
        tris = uv_triangles(o)
        if tris is None:
            r.error("uv", f"{o.name}: no UV map")
            continue
        if o in lod0:
            # per material slot: each maps its own texture (an atlas, a tiling cut-out, a glass pane)
            for mi in sorted({t[4] for t in tris}):
                part = [t for t in tris if t[4] == mi]
                if cls.get("unique_uvs", cls_name != "env_module"):
                    overl = uv_overlaps(part)
                    if overl:
                        r.error("uv_overlap", f"{o.name}: {'at least ' if overl >= 500 else ''}{overl} of {len(part)} triangles overlap in UV space (unique-UV class, slot {mi})")
                w, h, src = texture_size(o, cls["atlas_px"], mi if mi < len(o.material_slots) else None)
                r.stats.setdefault("texture", {})[f"{o.name}[{mi}]"] = src
                uv_px += sum(tri_area_2d(*t[:3]) for t in part) * w * h
                world += sum(t[3] for t in part)
    if world > 0:
        density = math.sqrt(uv_px / world)
        r.stats["texel_density_px_per_m"] = round(density, 1)
        lo, hi = cls["texel_density"]
        if not lo <= density <= hi:
            r.error("texel_density", f"{density:.0f} px/m outside {lo}-{hi} px/m for {cls_name}")

    # n-gons, transforms, pivot, materials
    tol = cfg["scale_tolerance"]
    for o in meshes:
        if hl.is_skinned(o):
            ngons = sum(1 for p in o.data.polygons if len(p.vertices) > cfg["max_ngon_sides_deforming"])
            if ngons:
                r.error("ngons", f"{o.name}: {ngons} n-gons in a deforming mesh")
        loc, rot, scale = o.matrix_world.decompose()
        if any(abs(s - 1) > tol for s in scale):
            r.error("scale", f"{o.name}: scale {tuple(round(s, 4) for s in scale)} not applied (Ctrl+A > Scale)")
        if rot.angle > 1e-4:
            r.error("rotation", f"{o.name}: rotation {math.degrees(rot.angle):.1f} deg not applied")
        mats = [s.material for s in o.material_slots if s.material]
        if len(mats) > cls["materials"]:
            r.error("materials", f"{o.name}: {len(mats)} materials > {cls['materials']}")
        if not mats:
            r.warn("materials", f"{o.name}: no material")
    for o in (lod0 if cls.get("pivot") != "camera" else []):     # first-person arms: the origin is the eye
        corners = [o.matrix_world @ Vector(c) for c in o.bound_box]
        zmin = min(c.z for c in corners)
        origin = o.matrix_world.translation
        if abs(zmin - origin.z) > 0.01:
            r.error("pivot", f"{o.name}: origin {origin.z - zmin:+.3f} m from the floor contact (put it at the bottom)")
        cx = (min(c.x for c in corners) + max(c.x for c in corners)) / 2
        cy = (min(c.y for c in corners) + max(c.y for c in corners)) / 2
        sx = max(c.x for c in corners) - min(c.x for c in corners)
        sy = max(c.y for c in corners) - min(c.y for c in corners)
        if abs(origin.x - cx) > 0.25 * max(sx, 1e-6) or abs(origin.y - cy) > 0.25 * max(sy, 1e-6):
            r.warn("pivot", f"{o.name}: origin is off-centre in X/Y")

    # bones and influences
    if cls["skinned"]:
        for o in meshes:
            arm = hl.armature_of(o)
            if arm is None:
                r.error("rig", f"{o.name}: skinned class but no armature")
                continue
            bones = {b.name for b in arm.data.bones}
            r.stats["bones"] = len(bones)
            if len(bones) > cls["max_bones"]:
                r.error("bones", f"{arm.name}: {len(bones)} bones > {cls['max_bones']}")
            names = {g.index: g.name in bones for g in o.vertex_groups}
            worst = max((sum(1 for g in v.groups if names.get(g.group) and g.weight > 1e-4) for v in o.data.vertices), default=0)
            r.stats.setdefault("max_influences", {})[o.name] = worst
            if worst > cls["max_influences"]:
                r.error("influences", f"{o.name}: up to {worst} bone influences per vertex > {cls['max_influences']}")

    # provenance
    prop = cfg["provenance_property"]
    tags = [bpy.context.scene.get(prop)] + [o.get(prop) for o in lod0]
    tag = next((t for t in tags if t), None)
    if not tag:
        r.error("provenance", f"no '{prop}' custom property on the scene or the LOD0 objects")
    else:
        text = str(tag)
        r.stats["provenance"] = text
        lowered = text.lower()
        if "hunyuan" in lowered:
            r.error("provenance", "Hunyuan3D output cannot ship (CLAUDE.md rule 6)")
        if "free tier" in lowered or "free-tier" in lowered or '"plan": "free"' in lowered:
            r.error("provenance", "free-tier AI output cannot ship (CLAUDE.md rule 6)")
    return r


def report(r: Result, path: str) -> str:
    lines = [f"{Path(path).name} [{r.cls}]: {'PASS' if not r.errors else 'FAIL'} "
             f"({len(r.errors)} errors, {len(r.warnings)} warnings)"]
    for e in r.errors:
        lines.append(f"  ERROR {e['rule']}: {e['message']}")
    for w in r.warnings:
        lines.append(f"  warn  {w['rule']}: {w['message']}")
    tri = r.stats.get("triangles", {})
    if tri:
        lines.append("  triangles " + ", ".join(f"{k} {v}" for k, v in tri.items())
                     + (f"; texel density {r.stats['texel_density_px_per_m']} px/m" if "texel_density_px_per_m" in r.stats else ""))
    return "\n".join(lines)


def main():
    import argparse
    ap = argparse.ArgumentParser(prog="validate_asset.py")
    ap.add_argument("--class", dest="cls", required=True)
    ap.add_argument("--json")
    ap.add_argument("--allow-missing-lods", action="store_true")
    a = ap.parse_args(hl.script_args())
    started = time.perf_counter()
    r = check(a.cls, a.allow_missing_lods)
    out = {"file": bpy.data.filepath, "class": r.cls, "passed": not r.errors, "errors": r.errors, "warnings": r.warnings,
           "stats": r.stats, "seconds": round(time.perf_counter() - started, 2), "blender": bpy.app.version_string}
    print(report(r, bpy.data.filepath))
    print("HL_RESULT " + json.dumps(out))
    if a.json:
        Path(a.json).write_text(json.dumps(out, indent=2) + "\n")
    sys.exit(0 if out["passed"] else 1)


if __name__ == "__main__":
    main()
