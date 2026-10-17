"""Review renders of Harrow props, one picture each (props round 3 contact sheet; tools/hl/round3_sheet.py lays them out).

    blender -b --factory-startup -P blender/scripts/harrow/round3_shots.py -- --dir blender/harrow --out <dir> [--only SM_HwBath ...]

Each prop's LOD0 alone, front three-quarter (front is -Y), in a grey room with a soft key and fill (Eevee). Materials are
rebuilt from the shipped textures (T_<Set>_A/_N/_MS/_E in Assets/Art/Environment/Harrow/Props: albedo, OpenGL normal,
metallic R / smoothness A, emission) as Unity's URP Lit reads them; a prop with no textures yet renders in clay.
"""
from __future__ import annotations

import argparse
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[3]
TEX = ROOT / "unity/Assets/Art/Environment/Harrow/Props"


def pbr(set_name, glass=False):
    m = bpy.data.materials.new("R_" + set_name)
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    if glass:
        b.inputs["Base Color"].default_value = (0.6, 0.62, 0.6, 1)
        b.inputs["Roughness"].default_value = 0.05
        b.inputs["Alpha"].default_value = 0.25
        m.blend_method = "BLEND"
        return m

    def img(kind, colour):
        p = TEX / f"T_{set_name}_{kind}.png"
        if not p.exists():
            return None
        t = nt.nodes.new("ShaderNodeTexImage")
        t.image = bpy.data.images.load(str(p), check_existing=True)
        t.image.colorspace_settings.name = "sRGB" if colour else "Non-Color"
        return t
    a = img("A", True)
    if a is None:
        b.inputs["Base Color"].default_value = (0.55, 0.55, 0.55, 1)
        b.inputs["Roughness"].default_value = 0.6
        return m
    nt.links.new(a.outputs["Color"], b.inputs["Base Color"])
    nt.links.new(a.outputs["Alpha"], b.inputs["Alpha"])
    m.blend_method = "HASHED"
    n = img("N", False)
    if n:
        nm = nt.nodes.new("ShaderNodeNormalMap")
        nt.links.new(n.outputs["Color"], nm.inputs["Color"])
        nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    ms = img("MS", False)
    if ms:
        sep = nt.nodes.new("ShaderNodeSeparateColor")
        nt.links.new(ms.outputs["Color"], sep.inputs["Color"])
        nt.links.new(sep.outputs["Red"], b.inputs["Metallic"])
        inv = nt.nodes.new("ShaderNodeMath")
        inv.operation = "SUBTRACT"
        inv.inputs[0].default_value = 1.0
        nt.links.new(ms.outputs["Alpha"], inv.inputs[1])
        nt.links.new(inv.outputs[0], b.inputs["Roughness"])
    e = img("E", True)
    if e:
        nt.links.new(e.outputs["Color"], b.inputs["Emission Color"])
        b.inputs["Emission Strength"].default_value = 2.0
    return m


def shoot(blend, out, size=512):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with bpy.data.libraries.load(str(blend)) as (src, dst):
        dst.objects = [n for n in src.objects if n.endswith("_LOD0") or "_LOD" not in n]
    scene = bpy.context.scene
    objs = [o for o in dst.objects if o is not None and o.type == "MESH"]
    if not objs:
        return False
    for o in objs:
        scene.collection.objects.link(o)
        for i, slot in enumerate(o.material_slots):
            nm = slot.material.name if slot.material else ""
            slot.material = pbr(nm[2:] if nm.startswith("M_") else nm, glass="Glass" in nm)
    pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    c, size_m = (lo + hi) / 2, max((hi - lo).length, 0.05)
    # a floor and a back wall, mid grey
    bpy.ops.mesh.primitive_plane_add(size=size_m * 12, location=(c.x, c.y, lo.z))
    floor = bpy.context.active_object
    bpy.ops.mesh.primitive_plane_add(size=size_m * 12, location=(c.x, hi.y + 0.002, c.z), rotation=(math.radians(90), 0, 0))
    wall = bpy.context.active_object
    for o, col in ((floor, (0.32, 0.31, 0.29, 1)), (wall, (0.45, 0.44, 0.41, 1))):
        mm = bpy.data.materials.new("grey")
        mm.use_nodes = True
        mm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = col
        mm.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.8
        o.data.materials.append(mm)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    scene.collection.objects.link(cam)
    d = Vector((0.55, -1.0, 0.42)).normalized()
    cam.data.lens = 50
    cam.location = c + d * size_m * 1.9
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam
    for loc, energy, sz in (((c.x - size_m, c.y - size_m * 1.5, c.z + size_m * 1.6), 160, 2.0), ((c.x + size_m * 1.5, c.y - size_m, c.z + size_m * 0.5), 45, 3.0)):
        L = bpy.data.objects.new("key", bpy.data.lights.new("key", "AREA"))
        L.data.energy = energy * size_m * size_m
        L.data.size = sz * size_m
        L.location = loc
        L.rotation_euler = (Vector(c) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        scene.collection.objects.link(L)
    w = bpy.data.worlds.new("w")
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs["Color"].default_value = (0.25, 0.25, 0.26, 1)
    w.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.6
    scene.world = w
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.eevee.taa_render_samples = 32
    scene.view_settings.view_transform = "AgX"
    scene.render.resolution_x = scene.render.resolution_y = size
    scene.render.filepath = str(out)
    bpy.ops.render.render(write_still=True)
    return True


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--dir", required=True)
    ap.add_argument("--out", required=True)
    ap.add_argument("--only", nargs="*")
    ap.add_argument("--size", type=int, default=512)
    a = ap.parse_args(argv)
    out = Path(a.out)
    out.mkdir(parents=True, exist_ok=True)
    names = a.only or sorted(p.stem for p in Path(a.dir).glob("SM_*.blend"))
    for n in names:
        f = Path(a.dir) / f"{n}.blend"
        if f.exists() and shoot(f, out / f"{n}.png", a.size):
            print(f"[round3_shots] {n}")


if __name__ == "__main__":
    main()
