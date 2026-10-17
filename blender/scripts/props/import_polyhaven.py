"""Poly Haven CC0 model -> clean prop .blend for scripts/asset_pipeline.sh (owner 2026-10-13: "every object real").

    blender -b --factory-startup -P blender/scripts/props/import_polyhaven.py -- \
        --id metal_office_desk --name SM_OfficeDesk --class hero_prop [--target-tris 8000] [--select REGEX] \
        [--max-tex 1024] [--desc "one line"]

Input: vendor_downloads/polyhaven/<id>/<id>_2k.gltf (+ _info.json / _files.json from the API), fetched beforehand.
Steps:
  1. import the glTF (vertices merged), keep the mesh objects whose name matches --select (variant sets);
  2. clear parents, apply transforms, join into one mesh, origin at the floor contact, centred in X/Y, metres;
  3. Decimate (Collapse, UV-island borders protected first) down to --target-tris (default: the class's LOD0 limit);
     custom normals are dropped and replaced by smooth shading with 30 deg sharp edges (decimation breaks them);
  4. materials with identical texture sets are merged; each is renamed M_<Short>[_<Suffix>] for Unity;
  5. textures are converted the way tools/hl/scans.py does for the kit:
       T_<Set>_A.png  albedo with the ORM AO (R) multiplied in   (0.35 + 0.65 * AO)
       T_<Set>_N.png  OpenGL normal (Poly Haven's nor_gl, as is)
       T_<Set>_MS.png URP metallic (R = ORM B) / smoothness (A = 1 - ORM G)
       T_<Set>_E.png  emission, only when the source has one
     The size is the largest power of two <= --max-tex whose texel density stays under the class ceiling;
  6. writes the hl_provenance tag, one provenance line per texture, the props.json manifest entry,
     and saves blender/props/<Name>.blend. Validation, LODs and FBX export are scripts/asset_pipeline.sh's job.
"""
from __future__ import annotations

import datetime
import hashlib
import json
import math
import re
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import hl_common as hl  # noqa: E402
import validate_asset as va  # noqa: E402
from make_lods import seam_group  # noqa: E402

ROOT = hl.ROOT
SRC = ROOT / "vendor_downloads/polyhaven"
TEX_OUT = ROOT / "unity/Assets/Art/Props/Textures"
MANIFEST = ROOT / "unity/Assets/Art/Props/props.json"
PROV = ROOT / "provenance/assets.jsonl"
BLEND_OUT = ROOT / "blender/props"
LICENCE = "CC0 1.0, Poly Haven (https://polyhaven.com/license; provenance/terms/PolyHaven_CC0.txt)"
TOOL = f"blender/scripts/props/import_polyhaven.py (Blender {bpy.app.version_string} headless)"


# ---------- glTF material table ----------

def gltf_materials(gltf: Path) -> dict:
    """material name -> {base, arm, nor, emission (relative paths or None), alpha, transmission, base_factor}."""
    g = json.loads(gltf.read_text())
    imgs = [i.get("uri") for i in g.get("images", [])]

    def tex(t):
        return imgs[g["textures"][t["index"]]["source"]] if t else None
    out = {}
    for m in g.get("materials", []):
        pbr = m.get("pbrMetallicRoughness", {})
        out[m["name"]] = {
            "base": tex(pbr.get("baseColorTexture")), "arm": tex(pbr.get("metallicRoughnessTexture")),
            "nor": tex(m.get("normalTexture")), "emission": tex(m.get("emissiveTexture")),
            "occlusion": tex(m.get("occlusionTexture")),
            "base_factor": pbr.get("baseColorFactor", [1, 1, 1, 1]),
            "base_factor_given": "baseColorFactor" in pbr,
            "metallic_factor": pbr.get("metallicFactor", 1.0), "roughness_factor": pbr.get("roughnessFactor", 1.0),
            "alpha": m.get("alphaMode", "OPAQUE"),
            "transmission": m.get("extensions", {}).get("KHR_materials_transmission", {}).get("transmissionFactor", 0.0),
        }
    return out


def source_material(mat, table: dict) -> dict:
    """Blender appends .001 to duplicate names; map back to the glTF entry."""
    name = mat.name
    while name not in table and re.search(r"\.\d{3}$", name):
        name = name[:-4]
    return table.get(name, {})


# ---------- geometry ----------

def import_and_join(gltf: Path, select: str | None):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(gltf), merge_vertices=True)
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    keep = [o for o in meshes if not select or re.search(select, o.name)]
    if not keep:
        raise SystemExit(f"--select {select!r} matched none of {[o.name for o in meshes]}")
    # bake every transform (incl. parents) into the mesh data, then drop everything else
    for o in keep:
        mw = o.matrix_world.copy()
        o.parent = None
        o.data = o.data.copy()          # instanced meshes: make single-user before transforming
        o.data.transform(mw)
        o.matrix_world.identity()
    for o in list(bpy.context.scene.objects):
        if o not in keep:
            bpy.data.objects.remove(o, do_unlink=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in keep:
        o.select_set(True)
    bpy.context.view_layer.objects.active = keep[0]
    if len(keep) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    return obj, [o for o in meshes], len(keep)


def floor_centre(obj):
    vs = [v.co for v in obj.data.vertices]
    mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    shift = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
    for v in obj.data.vertices:
        v.co -= shift
    obj.location = (0, 0, 0)
    return mx - mn


def unit_fix(size, info: dict) -> float:
    """Power-of-ten correction when the glTF's size disagrees with _info.json's dimensions (mm) by >= 5x."""
    dims = info.get("dimensions")
    if not dims or max(size) <= 0:
        return 1.0
    ratio = max(dims) / 1000.0 / max(size)
    k = round(math.log10(ratio))
    return 10.0 ** k if k and abs(math.log10(ratio) - k) < 0.1 else 1.0


def tri_count(obj) -> int:
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


def decimate(obj, target: int) -> tuple[int, int, bool]:
    """Returns (before, after, crossed): crossed = collapses ran across UV borders, so the low mesh's source UVs are
    smeared and its textures must be baked from the full-res mesh."""
    before = tri_count(obj)
    protect, crossed = True, False
    for _ in range(8):
        now = tri_count(obj)
        if now <= target:
            break
        mod = obj.modifiers.new("hl_decimate", "DECIMATE")
        mod.decimate_type = "COLLAPSE"
        mod.ratio = max(0.01, target / now * 0.97)
        mod.use_collapse_triangulate = False
        if protect:
            mod.vertex_group = seam_group(obj)
            mod.vertex_group_factor = 1.0
        else:
            crossed = True
        with bpy.context.temp_override(object=obj, active_object=obj):
            bpy.ops.object.modifier_apply(modifier=mod.name)
        g = obj.vertex_groups.get("hl_lod_keep")
        if g:
            obj.vertex_groups.remove(g)
        if tri_count(obj) > now * 0.95:      # UV borders hold it: let the collapse cross them
            protect = False
    return before, tri_count(obj), crossed


def smooth_normals(obj):
    mesh = obj.data
    if mesh.has_custom_normals:
        with bpy.context.temp_override(object=obj, active_object=obj):
            bpy.ops.mesh.customdata_custom_splitnormals_clear()
    for p in mesh.polygons:
        p.use_smooth = True
    mesh.set_sharp_from_angle(angle=math.radians(30))


def uv_world_area(obj, layer: int = 0) -> tuple[float, float]:
    mesh = obj.data
    mesh.calc_loop_triangles()
    uv = mesh.uv_layers[layer].data
    uva = wa = 0.0
    for t in mesh.loop_triangles:
        a, b, c = (uv[i].uv for i in t.loops)
        uva += abs((b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y)) / 2
        wa += t.area
    return uva, wa


# ---------- textures ----------

def read_image(path: Path, px: int, colour: bool) -> np.ndarray:
    img = bpy.data.images.load(str(path), check_existing=False)
    img.colorspace_settings.name = "sRGB" if colour else "Non-Color"
    if img.size[0] != px or img.size[1] != px:
        img.scale(px, px)
    arr = np.empty(px * px * 4, np.float32)
    img.pixels.foreach_get(arr)
    bpy.data.images.remove(img)
    return arr.reshape(px, px, 4)


def write_image(arr: np.ndarray, path: Path, colour: bool, alpha: bool):
    px = arr.shape[0]
    img = bpy.data.images.new(path.stem, px, px, alpha=alpha)
    img.colorspace_settings.name = "sRGB" if colour else "Non-Color"
    if not alpha:
        arr = arr.copy()
        arr[..., 3] = 1.0
    img.pixels.foreach_set(np.clip(arr, 0, 1).ravel())
    img.filepath_raw = str(path)
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)
    return path


NO_AO: list[str] = []
GLASS_RGBA = [0.8, 0.8, 0.8, 0.25]     # glass with no baseColorFactor in the glTF (alpha lives in a texture we drop)


def convert_set(src_dir: Path, m: dict, set_name: str, out_dir: Path, px: int = 2048) -> dict[str, Path]:
    """Same maths as tools/hl/scans.py (Poly Haven ARM: AO=R, roughness=G, metallic=B), at source resolution."""
    out_dir.mkdir(parents=True, exist_ok=True)
    out = {}
    arm = read_image(src_dir / m["arm"], px, False) if m.get("arm") else None
    if m.get("base"):
        a = read_image(src_dir / m["base"], px, True)
        if arm is not None and arm[..., 0].mean() > 0.1:
            a[..., :3] *= (0.35 + 0.65 * arm[..., 0:1])
        elif arm is not None:       # some Poly Haven ARMs leave R empty: multiplying would black the albedo out
            NO_AO.append(set_name)
        out["A"] = write_image(a, out_dir / f"T_{set_name}_A.png", True, False)
    if m.get("nor"):
        out["N"] = write_image(read_image(src_dir / m["nor"], px, False), out_dir / f"T_{set_name}_N.png", False, False)
    if arm is not None:
        ms = np.zeros_like(arm)
        ms[..., 0] = arm[..., 2] * m.get("metallic_factor", 1.0)
        ms[..., 3] = 1.0 - arm[..., 1] * m.get("roughness_factor", 1.0)
        out["MS"] = write_image(ms, out_dir / f"T_{set_name}_MS.png", False, True)
    if m.get("emission"):
        out["E"] = write_image(read_image(src_dir / m["emission"], px, True), out_dir / f"T_{set_name}_E.png", True, False)
    return out


def resize_set(maps: dict[str, Path], px: int) -> dict[str, Path]:
    out = {}
    for k, p in maps.items():
        colour, alpha = k in ("A", "E"), k == "MS"
        out[k] = write_image(read_image(p, px, colour), TEX_OUT / p.name, colour, alpha)
    return out


def build_material(name: str, maps: dict[str, Path], m: dict):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    if "A" in maps:     # first image node: validate_asset.py reads its size for texel density
        n = nt.nodes.new("ShaderNodeTexImage")
        n.image = bpy.data.images.load(str(maps["A"]))
        nt.links.new(n.outputs["Color"], bsdf.inputs["Base Color"])
    else:
        bsdf.inputs["Base Color"].default_value = m.get("base_factor", [1, 1, 1, 1])
    if "N" in maps:
        n = nt.nodes.new("ShaderNodeTexImage")
        n.image = bpy.data.images.load(str(maps["N"]))
        n.image.colorspace_settings.name = "Non-Color"
        nm = nt.nodes.new("ShaderNodeNormalMap")
        nt.links.new(n.outputs["Color"], nm.inputs["Color"])
        nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    if m.get("transmission"):
        bsdf.inputs["Transmission Weight"].default_value = m["transmission"]
        bsdf.inputs["Roughness"].default_value = 0.05
    return mat


# ---------- unique UVs + re-bake (the source shares UV space between parts) ----------

def overlapping_faces(obj, layer: int) -> set[int]:
    """Polygons whose UV triangles overlap another (validate_asset.py's test, returning the culprits)."""
    mesh = obj.data
    mesh.calc_loop_triangles()
    uv = mesh.uv_layers[layer].data
    tris = [(t.polygon_index, va._shrink([tuple(uv[l].uv) for l in t.loops])) for t in mesh.loop_triangles]
    tris = [(pi, s) for pi, s in tris if va.tri_area_2d(*s) > 1e-12]
    cells = {}
    n = max(8, int(math.sqrt(max(1, len(tris)))))
    for i, (_, s) in enumerate(tris):
        xs, ys = [p[0] for p in s], [p[1] for p in s]
        for cx in range(int(min(xs) * n), int(max(xs) * n) + 1):
            for cy in range(int(min(ys) * n), int(max(ys) * n) + 1):
                cells.setdefault((cx, cy), []).append(i)
    bad, seen = set(), set()
    for members in cells.values():
        for ai, i in enumerate(members):
            for j in members[ai + 1:]:
                if (i, j) in seen:
                    continue
                seen.add((i, j))
                if not va._separated(tris[i][1], tris[j][1]):
                    bad.update((tris[i][0], tris[j][0]))
    return bad


def overlap_count(obj, layer: int) -> int:
    mesh = obj.data
    mesh.calc_loop_triangles()
    uv = mesh.uv_layers[layer].data
    tris = [(tuple(uv[t.loops[0]].uv), tuple(uv[t.loops[1]].uv), tuple(uv[t.loops[2]].uv), t.area)
            for t in mesh.loop_triangles]
    return va.uv_overlaps(tris, limit=100000)


def _pack():
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(rotate=True, scale=True, merge_overlap=False, margin_method="FRACTION", margin=0.004)
    bpy.ops.object.mode_set(mode="OBJECT")


def split_faces(obj, layer: int, faces: set[int]):
    """Give each face its own UV island: a planar projection at the mesh's average texel scale, parked outside
    0-1 (Pack Islands then places it). Fixes islands folded onto themselves."""
    mesh = obj.data
    uva, wa = uv_world_area(obj, layer)
    k = math.sqrt(uva / wa)
    uv = mesh.uv_layers[layer].data
    x = 2.0
    for i in sorted(faces):
        p = mesh.polygons[i]
        pts = [mesh.vertices[v].co for v in p.vertices]
        u = (pts[1] - pts[0]).normalized()
        w = p.normal.cross(u).normalized()
        coords = [((q - pts[0]).dot(u) * k, (q - pts[0]).dot(w) * k) for q in pts]
        mx, my = min(c[0] for c in coords), min(c[1] for c in coords)
        for li, c in zip(p.loop_indices, coords):
            uv[li].uv = (x + c[0] - mx, 2.0 + c[1] - my)
        x += max(c[0] for c in coords) - mx + 0.01


def make_unique_uvs(obj) -> tuple[str, str]:
    """New UV map: the source islands, unstacked and repacked (Pack Islands keeps overlapping islands apart).
    Faces that still overlap (islands folded onto themselves, decimation folds) become their own islands and
    everything is packed again. Returns (method, source uv name)."""
    mesh = obj.data
    src = mesh.uv_layers[0].name
    new = mesh.uv_layers.new(name="UVUnique")
    mesh.uv_layers.active = new
    idx = mesh.uv_layers.find("UVUnique")
    bpy.context.view_layer.objects.active = obj
    bpy.context.scene.tool_settings.use_uv_select_sync = True
    _pack()
    method, split = "source islands repacked", 0
    for _ in range(4):
        bad = overlapping_faces(obj, idx)
        if not bad:
            break
        split += len(bad)
        split_faces(obj, idx, bad)
        _pack()
    if split:
        method += f", {split} self-overlapping faces split into own islands"
    left = overlap_count(obj, idx)
    if left:
        print(f"[import_polyhaven] warning: {left} triangles still overlap after {method}")
    return method, src


def bake_sets(obj, src_uv: str, sets: list[tuple[list[int], dict[str, Path]]], px: int, high=None) -> list[dict[str, Path]]:
    """Cycles bakes each map from the source UV layout onto the active (unique) UV map.
    A, MS, E: emission bakes of the converted maps (raw values, no colour transform); N: a tangent-space
    normal bake of the source normal map, so it matches the new UVs' tangents (OpenGL, Y+)."""
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 4
    scene.render.bake.margin = 8
    scene.render.bake.use_clear = True
    mesh = obj.data
    mesh.uv_layers.active = mesh.uv_layers["UVUnique"]
    mesh.uv_layers["UVUnique"].active_render = True
    tmp = [bpy.data.materials.new(f"hl_bake_{i}") for i in range(len(obj.material_slots))]
    originals = [s.material for s in obj.material_slots]
    for slot, mat in zip(obj.material_slots, tmp):
        slot.material = mat
        mat.use_nodes = True
    if high is not None:        # same slot order as the low mesh: it is a pre-decimation copy
        for slot, mat in zip(high.material_slots, tmp):
            slot.material = mat
        dims = high.dimensions
        scene.render.bake.use_selected_to_active = True
        # small pieces decimate proportionally further off their source: a relatively deeper cage (clutter, 2026-10-17)
        scene.render.bake.cage_extrusion = min(0.03, max(0.003, (0.015 if max(dims) > 0.5 else 0.04) * max(dims)))
        scene.render.bake.max_ray_distance = 8 * scene.render.bake.cage_extrusion
    dummy = bpy.data.images.new("hl_bake_dummy", 8, 8)
    results: dict[tuple[Path, str], np.ndarray] = {}     # (source file, pass) -> pixels; shared files bake once
    passes = {"A": "EMIT", "MS_RG": "EMIT", "MS_A": "EMIT", "E": "EMIT", "N": "NORMAL"}
    for kind, bake_type in passes.items():
        need = "MS" if kind.startswith("MS") else kind
        targets = {}
        for slots, maps in sets:
            if need in maps and maps[need] not in targets:
                img = bpy.data.images.new(f"hl_{maps[need].stem}_{kind}", px, px, alpha=False)
                img.colorspace_settings.name = "Non-Color"
                targets[maps[need]] = img
        if not targets:
            continue
        for slots, maps in sets:
            for i in slots:
                nt = tmp[i].node_tree
                nt.nodes.clear()
                outn = nt.nodes.new("ShaderNodeOutputMaterial")
                tgt = nt.nodes.new("ShaderNodeTexImage")
                tgt.image = targets[maps[need]] if need in maps else dummy
                nt.nodes.active = tgt
                if need not in maps:
                    continue
                uvn = nt.nodes.new("ShaderNodeUVMap")
                uvn.uv_map = src_uv
                src = nt.nodes.new("ShaderNodeTexImage")
                src.image = bpy.data.images.load(str(maps[need]), check_existing=True)
                src.image.colorspace_settings.name = "Non-Color"
                src.image.alpha_mode = "STRAIGHT" if kind == "MS_A" else "NONE"   # no premultiply on R/G
                src.interpolation = "Cubic"
                nt.links.new(uvn.outputs["UV"], src.inputs["Vector"])
                if kind == "N":
                    nm = nt.nodes.new("ShaderNodeNormalMap")
                    nm.space = "TANGENT"
                    nm.uv_map = src_uv
                    bsdf = nt.nodes.new("ShaderNodeBsdfDiffuse")
                    nt.links.new(src.outputs["Color"], nm.inputs["Color"])
                    nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
                    nt.links.new(bsdf.outputs[0], outn.inputs["Surface"])
                else:
                    em = nt.nodes.new("ShaderNodeEmission")
                    nt.links.new((src.outputs["Alpha"] if kind == "MS_A" else src.outputs["Color"]), em.inputs["Color"])
                    nt.links.new(em.outputs[0], outn.inputs["Surface"])
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        if high is not None:
            high.select_set(True)
        bpy.context.view_layer.objects.active = obj
        kw = dict(normal_space="TANGENT", normal_r="POS_X", normal_g="POS_Y", normal_b="POS_Z") if bake_type == "NORMAL" else {}
        bpy.ops.object.bake(type=bake_type, **kw)
        for path, img in targets.items():
            arr = np.empty(px * px * 4, np.float32)
            img.pixels.foreach_get(arr)
            results[(path, kind)] = arr.reshape(px, px, 4)
            bpy.data.images.remove(img)
    out = []
    for slots, maps in sets:
        written = {}
        for k in ("A", "N", "E"):
            if k in maps:
                written[k] = write_image(results[(maps[k], k)], TEX_OUT / maps[k].name, k != "N", False)
        if "MS" in maps:
            rg, al = results[(maps["MS"], "MS_RG")], results[(maps["MS"], "MS_A")]
            ms = np.zeros_like(rg)
            ms[..., 0] = rg[..., 0]
            ms[..., 3] = al[..., 0]
            written["MS"] = write_image(ms, TEX_OUT / maps["MS"].name, False, True)
        out.append(written)
    for slot, mat in zip(obj.material_slots, originals):
        slot.material = mat
    for mat in tmp:
        bpy.data.materials.remove(mat)
    mesh.uv_layers.remove(mesh.uv_layers[src_uv])
    if high is not None:
        scene.render.bake.use_selected_to_active = False
        hm = high.data
        bpy.data.objects.remove(high, do_unlink=True)
        bpy.data.meshes.remove(hm)
    return out


# ---------- provenance + manifest ----------

def sha(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def write_provenance(entries: list[dict]):
    lines = [json.loads(l) for l in PROV.read_text().splitlines() if l.strip()] if PROV.exists() else []
    names = {e["asset"] for e in entries}
    lines = [l for l in lines if l.get("asset") not in names] + entries
    PROV.write_text("".join(json.dumps(l) + "\n" for l in lines))


def write_manifest(entry: dict):
    data = json.loads(MANIFEST.read_text()) if MANIFEST.exists() else {
        "_doc": "Poly Haven CC0 props (blender/scripts/props/import_polyhaven.py). Units metres, Unity axes "
                "(bbox x = width, y = height, z = depth); origin at floor contact, centred; front faces -Z in Unity "
                "(Blender -Y). Materials: URP Lit, _A = Base Map (sRGB), _N = Normal Map, _MS = Metallic Map "
                "(metallic R, smoothness A; Source = Metallic Alpha), _E = Emission Map.",
        "props": []}
    data["props"] = sorted([p for p in data["props"] if p["name"] != entry["name"]] + [entry], key=lambda p: p["name"])
    MANIFEST.parent.mkdir(parents=True, exist_ok=True)
    MANIFEST.write_text(json.dumps(data, indent=2) + "\n")


# ---------- main ----------

def main():
    import argparse
    ap = argparse.ArgumentParser(prog="import_polyhaven.py")
    ap.add_argument("--id", required=True)
    ap.add_argument("--name", required=True, help="SM_PascalCase")
    ap.add_argument("--class", dest="cls", required=True)
    ap.add_argument("--target-tris", type=int, default=0, help="default: the class's LOD0 limit")
    ap.add_argument("--select", help="regex on source object names (pick one variant of a set)")
    ap.add_argument("--max-tex", type=int, default=1024)
    ap.add_argument("--desc", default="")
    ap.add_argument("--placement", default="floor", help="floor | wall | ceiling | surface (manifest hint)")
    ap.add_argument("--scale", default="", help="'s' or 'sx sy sz' (Blender axes): resize the source to fit a footprint")
    ap.add_argument("--turn", type=float, default=0.0, help="degrees about the vertical: bring the source's front to -Y")
    ap.add_argument("--drop-mat", default="", help="regex on source material names: delete those faces (e.g. frame glass)")
    ap.add_argument("--tex-out", default="", help="texture folder (repo-relative); default unity/Assets/Art/Props/Textures")
    ap.add_argument("--manifest", default="", help="manifest json (repo-relative); default unity/Assets/Art/Props/props.json")
    a = ap.parse_args(hl.script_args())
    global TEX_OUT, MANIFEST
    if a.tex_out:
        TEX_OUT = ROOT / a.tex_out
    if a.manifest:
        MANIFEST = ROOT / a.manifest
    TEX_OUT.mkdir(parents=True, exist_ok=True)
    tex_asset = TEX_OUT.relative_to(ROOT / "unity").as_posix()      # Assets/Art/...
    if not re.match(r"^SM_[A-Z][A-Za-z0-9]*$", a.name):
        raise SystemExit("--name must look like SM_PascalCase")
    cfg = hl.load_config()
    cls = cfg["classes"][a.cls]
    short = a.name[3:]
    target = a.target_tris or cls["lod"][0]
    src_dir = SRC / a.id
    gltf = src_dir / f"{a.id}_2k.gltf"
    info = json.loads((src_dir / "_info.json").read_text())
    files = json.loads((src_dir / "_files.json").read_text())["gltf"]["2k"]["gltf"]
    table = gltf_materials(gltf)

    obj, _, joined = import_and_join(gltf, a.select)
    obj.name = obj.data.name = a.name
    dropped = 0
    if a.drop_mat:
        import bmesh
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        kill = [f for f in bm.faces if f.material_index < len(obj.material_slots) and obj.material_slots[f.material_index].material
                and re.search(a.drop_mat, obj.material_slots[f.material_index].material.name)]
        dropped = len(kill)
        bmesh.ops.delete(bm, geom=kill, context="FACES")
        bm.to_mesh(obj.data)
        bm.free()
        for i in reversed(range(len(obj.material_slots))):
            if obj.material_slots[i].material and re.search(a.drop_mat, obj.material_slots[i].material.name):
                obj.active_material_index = i
                with bpy.context.temp_override(object=obj, active_object=obj):
                    bpy.ops.object.material_slot_remove()
    user_scale = None
    if a.scale:
        k = [float(v) for v in a.scale.split()]
        user_scale = Vector(k * 3 if len(k) == 1 else k)
        for v in obj.data.vertices:
            v.co = Vector((v.co.x * user_scale.x, v.co.y * user_scale.y, v.co.z * user_scale.z))
    if a.turn:
        from mathutils import Matrix
        obj.data.transform(Matrix.Rotation(math.radians(a.turn), 4, "Z"))
    size = floor_centre(obj)
    fix = unit_fix(size, info)
    if fix != 1.0:       # a few sources are authored in the wrong unit (steel_frame_shelves_01: decimetres)
        for v in obj.data.vertices:
            v.co *= fix
        size = size * fix
        print(f"[import_polyhaven:scale] x{fix:g}: glTF size disagrees with Poly Haven's listed dimensions")
    high = obj.copy()
    high.data = obj.data.copy()
    high.name = "hl_bake_source"
    bpy.context.scene.collection.objects.link(high)
    high.select_set(False)      # keep it out of edit-mode UV operations on the low mesh
    before, after, crossed = decimate(obj, target)
    smooth_normals(obj)
    if not crossed:
        hm = high.data
        bpy.data.objects.remove(high, do_unlink=True)
        bpy.data.meshes.remove(hm)
        high = None

    # merge slots that share one texture set; name the materials for Unity
    groups: dict[tuple, list[int]] = {}
    for i, slot in enumerate(obj.material_slots):
        m = source_material(slot.material, table)
        key = (m.get("base"), m.get("arm"), m.get("nor"), m.get("emission"), m.get("transmission", 0))
        groups.setdefault(key, []).append(i)
    def is_glass(k):
        m = source_material(obj.material_slots[groups[k][0]].material, table)
        return bool(m.get("transmission") or m.get("alpha") == "BLEND")
    keys = sorted(groups, key=lambda k: (is_glass(k), k[3] is not None, min(groups[k])))   # opaque body first
    work = ROOT / "builds/assets" / f"{a.name}_src_tex"
    plan = []        # (material name, source material, slot indices, full-res maps, is glass)
    for n, key in enumerate(keys):
        m = source_material(obj.material_slots[groups[key][0]].material, table)
        glass = bool(m.get("transmission") or m.get("alpha") == "BLEND")
        suffix = "" if n == 0 else ("Glass" if glass else ("Emissive" if m.get("emission") else str(n)))
        maps = {}
        if glass:                                     # glass: a flat transparent URP colour, no maps
            pass
        elif n > 0 and key[:3] == keys[0][:3]:        # e.g. a lamp's tube: body textures + an emission map
            maps = {k: v for k, v in plan[0][3].items()}
            if m.get("emission"):
                maps.update(convert_set(src_dir, {"emission": m["emission"]}, short + suffix, work))
        else:
            maps = convert_set(src_dir, m, short + suffix, work)
        plan.append((f"M_{short}" + (f"_{suffix}" if suffix else ""), m, groups[key], maps, glass))

    # UVs: the class wants unique UVs; scans often stack identical parts, so repack and re-bake when they overlap
    lo, hi = cls["texel_density"]
    overlaps = overlap_count(obj, 0) if cls.get("unique_uvs", a.cls != "env_module") else 0
    if crossed:
        overlaps = max(overlaps, 1)      # smeared source UVs: always new UVs + a bake from the full-res mesh
    uv_method, src_uv = (make_unique_uvs(obj) if overlaps else ("source UVs kept", None))
    layer = obj.data.uv_layers.find("UVUnique") if overlaps else 0
    obj.data.uv_layers.active_index = layer
    uva, wa = uv_world_area(obj, layer)
    px = a.max_tex          # largest power of two <= max-tex within the class's texel-density ceiling
    while px > 64 and px * math.sqrt(uva / wa) > hi:
        px //= 2
    density = px * math.sqrt(uva / wa)

    # final textures: re-baked onto the new UVs, or the converted source maps resized
    unique_sets = []          # (slot indices, maps) per distinct full-res map set
    for _, _, slots, maps, _ in plan:
        for us in unique_sets:
            if us[1] == maps:
                us[0].extend(slots)
                break
        else:
            unique_sets.append((list(slots), maps))
    if overlaps:
        finals = bake_sets(obj, src_uv, unique_sets, px, high)
    else:
        finals = [resize_set(maps, px) for _, maps in unique_sets]

    new_mats, remap, slots_out, tex_paths = [], {}, [], []
    for n, (mat_name, m, slots, maps, glass) in enumerate(plan):
        fmaps = next(f for us, f in zip(unique_sets, finals) if us[1] == maps) if maps else {}
        new_mats.append(build_material(mat_name, fmaps, m))
        for i in slots:
            remap[i] = n
        tex_paths += [p for p in fmaps.values() if p not in tex_paths]
        slots_out.append({
            "material": mat_name,
            "textures": {k: f"{tex_asset}/{p.name}" for k, p in sorted(fmaps.items())},
            "surface": "transparent" if glass else "opaque",
            **({"base_color_rgba": [round(c, 3) for c in (m.get("base_factor", [1, 1, 1, 1]) if m.get("base_factor_given") or not glass
                                                         else GLASS_RGBA)]} if "A" not in fmaps else {}),
            **({"emission": True} if "E" in fmaps else {}),
        })
    old_index = [p.material_index for p in obj.data.polygons]
    obj.data.materials.clear()
    for mat in new_mats:
        obj.data.materials.append(mat)
    for p, i in zip(obj.data.polygons, old_index):
        p.material_index = remap.get(i, 0)
    for mat in list(bpy.data.materials):
        if mat.users == 0:
            bpy.data.materials.remove(mat)

    # provenance
    today = datetime.date.today().isoformat()
    page = f"https://polyhaven.com/a/{a.id}"
    sources = sorted([files["url"]] + [v["url"] for v in files["include"].values()])
    edits = (f"from {a.id}" + (f" (objects matching '{a.select}')" if a.select else "") +
             f": joined {joined} meshes, " + (f"scaled x{fix:g} to Poly Haven's listed size, " if fix != 1.0 else "") +
             (f"faces of materials matching '{a.drop_mat}' removed ({dropped}), " if a.drop_mat else "") +
             (f"turned {a.turn:g} deg about the vertical (front to -Y), " if a.turn else "") +
             (f"resized x({user_scale.x:g}, {user_scale.y:g}, {user_scale.z:g}) to fit its footprint, " if user_scale else "") +
             "origin at floor centre, " +
             (f"Decimate Collapse {before} -> {after} triangles" if after < before else f"{before} triangles kept") +
             ", custom normals replaced by smooth + 30 deg sharp edges, materials renamed for Unity"
             + (f"; new unique UVs ({uv_method}), textures re-baked in Cycles from the "
                + ("full-res source mesh (decimation crossed UV borders)" if crossed else f"source UVs ({overlaps} overlapping triangles)")
                if overlaps else ""))
    tag = {"tool": TOOL, "plan": "n/a", "licence": LICENCE, "prompt": "none (no AI generation; Poly Haven CC0 model)",
           "human_edits": edits, "source_asset": page, "source_authors": info.get("authors", {}), "sources": sources}
    bpy.context.scene[cfg["provenance_property"]] = json.dumps(tag)
    tex_note = (f"from {a.id}: " + ("ORM AO channel empty in the source, not multiplied," if NO_AO else "ORM AO multiplied into albedo,") + f" roughness -> smoothness (MS), metallic from ORM B, 2k -> {px} px"
                + (f"; re-baked (Cycles) onto new unique UVs ({uv_method})" if overlaps else ""))
    write_provenance([{"asset": p.stem, "path": f"{tex_asset}/{p.name}", "date": today, **tag,
                       "tool": TOOL + " (resize, AO multiply, roughness->smoothness)", "human_edits": tex_note,
                       "sources": [u for u in sources if not u.endswith(".bin") and not u.endswith(".gltf")],
                       "sha256": sha(p)} for p in tex_paths])

    BLEND_OUT.mkdir(parents=True, exist_ok=True)
    out = BLEND_OUT / f"{a.name}.blend"
    bpy.ops.wm.save_as_mainfile(filepath=str(out))
    write_manifest({
        "name": a.name, "class": a.cls, "fbx": f"Assets/Art/{cls['unity_folder']}/{a.name}.fbx", "source": page,
        "placement": a.placement,
        "bbox_m": {"x": round(size.x, 3), "y": round(size.z, 3), "z": round(size.y, 3)},
        "materials": slots_out, "texture_px": px, "uvs": uv_method, "texel_density_px_per_m": round(density, 1),
        "description": a.desc,
    })
    print(f"[import_polyhaven] {a.name} <- {a.id}: {joined} meshes, {before} -> {after} tris, "
          f"size {size.x:.2f} x {size.y:.2f} x {size.z:.2f} m, uv: {uv_method} ({overlaps} overlapping), tex {px}px ({density:.0f} px/m, band {lo}-{hi}), "
          f"materials {[m.name for m in new_mats]} -> {out.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
