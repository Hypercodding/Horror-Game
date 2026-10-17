"""Contact sheet of Harrow Court's Poly Haven pieces (SM_Ph*, scripts/harrow_ph_props.sh) with their game textures:
albedo, OpenGL normal and the URP metallic/smoothness map (R metallic, A smoothness -> roughness = 1 - A), each piece a
3/4 front view under a warm key light, scaled to fill its tile (the label gives its real size and LOD0 triangles).

    blender -b --factory-startup -P blender/scripts/harrow/ph_contact.py -- --out reports/screens/harrow_golden/props_scanned.jpg
"""
from __future__ import annotations

import argparse
import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[3]
MANIFEST = ROOT / "unity/Assets/Art/Environment/Harrow/Props/ph_props.json"
TILE = 420


def args():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default="reports/screens/harrow_golden/props_scanned.jpg")
    ap.add_argument("--only", nargs="*")
    return ap.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])


def material(slot: dict):
    mat = bpy.data.materials.new(slot["material"])
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    tex = slot.get("textures", {})

    def img(key, colour):
        n = nt.nodes.new("ShaderNodeTexImage")
        n.image = bpy.data.images.load(str(ROOT / "unity" / tex[key]))
        n.image.colorspace_settings.name = "sRGB" if colour else "Non-Color"
        return n
    if "A" in tex:
        nt.links.new(img("A", True).outputs["Color"], bsdf.inputs["Base Color"])
    elif slot.get("base_color_rgba"):
        bsdf.inputs["Base Color"].default_value = slot["base_color_rgba"]
    if "N" in tex:
        nm = nt.nodes.new("ShaderNodeNormalMap")
        nt.links.new(img("N", False).outputs["Color"], nm.inputs["Color"])
        nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    if "MS" in tex:
        ms = img("MS", False)
        ms.image.alpha_mode = "CHANNEL_PACKED"
        sep = nt.nodes.new("ShaderNodeSeparateColor")
        nt.links.new(ms.outputs["Color"], sep.inputs["Color"])
        nt.links.new(sep.outputs["Red"], bsdf.inputs["Metallic"])
        inv = nt.nodes.new("ShaderNodeMath")
        inv.operation = "SUBTRACT"
        inv.inputs[0].default_value = 1.0
        nt.links.new(ms.outputs["Alpha"], inv.inputs[1])
        nt.links.new(inv.outputs[0], bsdf.inputs["Roughness"])
    if slot.get("surface") == "transparent":
        bsdf.inputs["Alpha"].default_value = (slot.get("base_color_rgba") or [1, 1, 1, 0.25])[3]
        bsdf.inputs["Roughness"].default_value = 0.05
        mat.blend_method = "BLEND"
    return mat


def render_one(prop: dict, out: Path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    fbx = ROOT / "unity" / prop["fbx"]
    bpy.ops.import_scene.fbx(filepath=str(fbx))
    objs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    keep = [o for o in objs if o.name.endswith("_LOD0")] or objs
    for o in objs:
        if o not in keep:
            bpy.data.objects.remove(o, do_unlink=True)
    mats = {s["material"]: material(s) for s in prop["materials"]}
    tris = 0
    for o in keep:
        for i, s in enumerate(o.material_slots):
            name = s.material.name.split(".")[0] if s.material else ""
            if name in mats:
                o.material_slots[i].material = mats[name]
        o.data.calc_loop_triangles()
        tris += len(o.data.loop_triangles)
    pts = [o.matrix_world @ Vector(c) for o in keep for c in o.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    centre, size = (mn + mx) / 2, mx - mn
    radius = max(size.length / 2, 0.02)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.render.resolution_x = scene.render.resolution_y = TILE
    scene.render.film_transparent = False
    scene.view_settings.view_transform = "AgX"
    world = bpy.data.worlds.new("w")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.32, 0.31, 0.3, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.6
    scene.world = world
    # the front faces Blender -Y: camera in front, to the left, a little above
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    scene.collection.objects.link(cam)
    cam.data.lens = 50
    d = radius / math.sin(math.radians(17)) * 1.05
    direction = Vector((-0.55, -1.0, 0.42)).normalized()
    cam.location = centre + direction * d
    cam.rotation_euler = (centre - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam
    for loc, energy, colour in (((-2.5, -3, 3.5), 900, (1, 0.86, 0.7)), ((3, -1.5, 1.5), 250, (0.8, 0.88, 1)), ((0.5, 3, 3), 400, (1, 1, 1))):
        light = bpy.data.objects.new("l", bpy.data.lights.new("l", "AREA"))
        light.data.energy = energy * max(radius, 0.15) ** 2
        light.data.size = 2 * max(radius, 0.15)
        light.data.color = colour
        light.location = centre + Vector(loc) * max(radius, 0.15) * 1.6
        light.rotation_euler = (centre - light.location).to_track_quat("-Z", "Y").to_euler()
        scene.collection.objects.link(light)
    floor = bpy.data.meshes.new("floor")
    floor.from_pydata([(-50, -50, 0), (50, -50, 0), (50, 50, 0), (-50, 50, 0)], [], [(0, 1, 2, 3)])
    fo = bpy.data.objects.new("floor", floor)
    fm = bpy.data.materials.new("floor")
    fm.use_nodes = True
    fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.22, 0.2, 0.18, 1)
    fo.data.materials.append(fm)
    fo.location.z = mn.z
    scene.collection.objects.link(fo)
    scene.render.filepath = str(out)
    scene.render.image_settings.file_format = "PNG"
    bpy.ops.render.render(write_still=True)
    px = max(prop.get("texture_px", 0), 0)
    return f"{prop['name']}  {size.x:.2f}x{size.z:.2f}x{size.y:.2f} m  {tris} tris  {px}px"


def main():
    a = args()
    props = json.loads(MANIFEST.read_text())["props"]
    if a.only:
        props = [p for p in props if p["name"] in a.only]
    tmp = ROOT / "builds/assets/ph_contact"
    tmp.mkdir(parents=True, exist_ok=True)
    labels = []
    for p in props:
        labels.append((tmp / f"{p['name']}.png", render_one(p, tmp / f"{p['name']}.png")))
    (tmp / "labels.json").write_text(json.dumps([[str(f), l] for f, l in labels]))
    print(f"[ph_contact] {len(labels)} tiles in {tmp}")


if __name__ == "__main__":
    main()
