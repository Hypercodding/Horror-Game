"""Review contact sheet (research/27 Day 43, docs/art-bible.md section 9).

    blender -b SM_Crate.blend -P blender/scripts/contact_sheet.py -- --out reports/assets/SM_Crate_sheet.png

One PNG with six tiles of LOD0: front, side, three-quarter, wireframe, the 120 px black-on-grey silhouette
(the monster rule: readable as a black shape at phone size), and a single flashlight cone in the dark (the
game's lighting; Cycles on the CPU so it works headless anywhere).
"""
from __future__ import annotations

import math
import sys
import tempfile
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import hl_common as hl  # noqa: E402

TILE = 512
GREY = (0.42, 0.42, 0.42)


def frame(objs):
    pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return (lo + hi) / 2, max((hi - lo).length, 1e-3)


def camera(centre, size, direction, ortho=True):
    cam_data = bpy.data.cameras.new("hl_cam")
    cam = bpy.data.objects.new("hl_cam", cam_data)
    bpy.context.scene.collection.objects.link(cam)
    d = Vector(direction).normalized()
    cam.location = centre + d * size * 2.5
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    if ortho:
        cam_data.type = "ORTHO"
        cam_data.ortho_scale = size * 1.1
    else:
        cam_data.lens = 35
    cam_data.clip_end = size * 20
    bpy.context.scene.camera = cam
    return cam


def render(path: Path, w: int, h: int):
    s = bpy.context.scene
    s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = w, h, 100
    s.render.filepath = str(path)
    s.render.image_settings.file_format = "PNG"
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(str(path))
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    bpy.data.images.remove(img)
    return px


def workbench(color_type="MATERIAL", single=(0.8, 0.8, 0.8), light="STUDIO"):
    s = bpy.context.scene
    s.render.engine = "BLENDER_WORKBENCH"
    s.view_settings.view_transform = "Standard"
    sh = s.display.shading
    sh.light = light
    sh.color_type = color_type
    sh.single_color = single
    if s.world is None:
        s.world = bpy.data.worlds.new("hl_world")
    s.world.color = GREY


def main():
    import argparse
    ap = argparse.ArgumentParser(prog="contact_sheet.py")
    ap.add_argument("--out", required=True)
    a = ap.parse_args(hl.script_args())
    out = Path(a.out)
    out.parent.mkdir(parents=True, exist_ok=True)

    lod0 = [o for o in hl.asset_meshes() if hl.lod_of(o.name)[1] == 0]
    if not lod0:
        raise SystemExit("[contact_sheet] no LOD0 meshes")
    for o in bpy.context.scene.objects:
        if o.type == "MESH" and o not in lod0:
            o.hide_render = True
    centre, size = frame(lod0)
    tmp = Path(tempfile.mkdtemp())
    tiles = []

    workbench()
    for name, d in [("front", (0, -1, 0)), ("side", (1, 0, 0)), ("three_quarter", (1, -1, 0.6))]:
        camera(centre, size, d)
        tiles.append((name, render(tmp / f"{name}.png", TILE, TILE)))

    # wireframe: a wire copy over a light-grey surface
    wires = []
    for o in lod0:
        w = o.copy()
        w.data = o.data.copy()
        bpy.context.scene.collection.objects.link(w)
        m = w.modifiers.new("hl_wire", "WIREFRAME")
        m.thickness = size * 0.002
        w.color = (0.05, 0.05, 0.05, 1)
        o.color = (0.85, 0.85, 0.85, 1)
        wires.append(w)
    workbench(color_type="OBJECT")
    camera(centre, size, (1, -1, 0.6))
    tiles.append(("wireframe", render(tmp / "wire.png", TILE, TILE)))
    for w in wires:
        bpy.data.objects.remove(w)

    # 120 px silhouette, black on grey, shown at its real size in the tile
    workbench(color_type="SINGLE", single=(0, 0, 0), light="FLAT")
    camera(centre, size, (0, -1, 0))
    sil = render(tmp / "sil.png", 120, 120)
    tile = np.ones((TILE, TILE, 4), dtype=np.float32)
    tile[...] = sil[0, 0]  # the render's own background, so the 120 px square blends in
    o = (TILE - 120) // 2
    tile[o:o + 120, o:o + 120] = sil
    tiles.append(("silhouette_120px", tile))

    # one flashlight cone in the dark
    s = bpy.context.scene
    s.render.engine = "CYCLES"
    s.cycles.device = "CPU"
    s.cycles.samples = 24
    s.view_settings.view_transform = "AgX" if bpy.app.version >= (4, 0) else "Filmic"
    s.world.color = (0.002, 0.002, 0.003)
    if s.world.use_nodes:
        bg = s.world.node_tree.nodes.get("Background")
        if bg:
            bg.inputs[0].default_value = (0.002, 0.002, 0.003, 1)
    cam = camera(centre, size, (0.6, -1, 0.15), ortho=False)
    spot_data = bpy.data.lights.new("hl_flashlight", "SPOT")
    spot_data.energy = 60 * size * size
    spot_data.spot_size = math.radians(35)
    spot_data.spot_blend = 0.4
    spot_data.color = (1.0, 0.86, 0.66)
    spot = bpy.data.objects.new("hl_flashlight", spot_data)
    s.collection.objects.link(spot)
    spot.location = cam.location + Vector((0.15, 0, -0.1)) * size
    spot.rotation_euler = (centre - spot.location).to_track_quat("-Z", "Y").to_euler()
    tiles.append(("flashlight", render(tmp / "torch.png", TILE, TILE)))

    sheet = np.concatenate([t for _, t in tiles], axis=1)
    h, w = sheet.shape[:2]
    img = bpy.data.images.new("hl_sheet", w, h, alpha=True)
    img.pixels = sheet.ravel()
    img.filepath_raw = str(out)
    img.file_format = "PNG"
    img.save()
    print(f"[contact_sheet] {out} ({w}x{h}: {', '.join(n for n, _ in tiles)})")


if __name__ == "__main__":
    main()
