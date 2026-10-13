"""The Matron for the game, step 3: bake the hero detail into textures (Cycles, selected-to-active).

  body : T_MatronSkin_A (albedo incl. veins, livor, black voids), T_MatronSkin_N (multires sculpt detail)
  gown : bodice + skirt joined, one UV layout: T_MatronGown_A, T_MatronGown_N (the simulated folds)
  veil : T_MatronVeil_A (dirty gauze) + a generated weave/tear alpha T_MatronVeil_Mask
Then the *_high objects are removed. Textures land where TextureImportRules gives them the monster preset.

    blender -b blender/matron/matron_game.blend -P blender/scripts/matron/game_bake.py -- --out blender/matron/matron_game.blend --tex unity/Assets/Art/Monsters/Textures [--size 2048] [--samples 16]
"""
import sys
from pathlib import Path

import bpy
import numpy as np

argv = sys.argv[sys.argv.index("--") + 1:]
OUT = Path(argv[argv.index("--out") + 1])
TEX = Path(argv[argv.index("--tex") + 1])
SIZE = int(argv[argv.index("--size") + 1]) if "--size" in argv else 2048
SAMPLES = int(argv[argv.index("--samples") + 1]) if "--samples" in argv else 16
TEX.mkdir(parents=True, exist_ok=True)

scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.device = "CPU"
scene.cycles.samples = SAMPLES
scene.render.bake.margin = 8
O = bpy.data.objects


def select(active, sources):
    bpy.ops.object.select_all(action="DESELECT")
    for s in sources:
        s.hide_render = False
        s.hide_set(False)
        s.select_set(True)
    active.select_set(True)
    bpy.context.view_layer.objects.active = active


def target_image(obj, name, size, non_color):
    img = bpy.data.images.new(name, size, size, alpha=False)
    img.colorspace_settings.name = "Non-Color" if non_color else "sRGB"
    for slot in obj.material_slots:
        nt = slot.material.node_tree
        n = nt.nodes.get("hl_target") or nt.nodes.new("ShaderNodeTexImage")
        n.name = "hl_target"
        n.image = img
        nt.nodes.active = n
    return img


def bake(low, highs, kind, name, size, extrusion):
    img = target_image(low, name, size, kind == "NORMAL")
    select(low, highs)
    kw = dict(type=kind, use_selected_to_active=True, cage_extrusion=extrusion, max_ray_distance=extrusion * 3)
    if kind == "DIFFUSE":
        kw["pass_filter"] = {"COLOR"}
    if kind == "NORMAL":
        kw.update(normal_space="TANGENT", normal_r="POS_X", normal_g="POS_Y", normal_b="POS_Z")
    bpy.ops.object.bake(**kw)
    img.filepath_raw = str(TEX / f"{name}.png")
    img.file_format = "PNG"
    img.save()
    print(f"[matron/game_bake] {name} {size}px")


def plain_material(obj, name):
    """The low mesh only needs a material to hold the bake target image."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    obj.data.materials.clear()
    obj.data.materials.append(m)


# ---- gown: join bodice + skirt, unwrap once
bod, sk = O["GEO-Matron_bodice"], O["GEO-Matron_skirt"]
bpy.ops.object.select_all(action="DESELECT")
bod.select_set(True)
sk.select_set(True)
bpy.context.view_layer.objects.active = bod
bpy.ops.object.join()
gown = bod
gown.name = "GEO-Matron_gown"
gown.data.name = "GEO-Matron_gown"
while len(gown.data.uv_layers) > 0:
    gown.data.uv_layers.remove(gown.data.uv_layers[0])
gown.data.uv_layers.new(name="UVMap")
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=0.004)
bpy.ops.object.mode_set(mode="OBJECT")
plain_material(gown, "M_MatronGown_game")

body = O["GEO-Matron_body"]
plain_material(body, "M_MatronSkin_game")
# the base mesh spreads its UVs over several UDIM tiles: pack every island into the single 0-1 tile we bake to
bpy.ops.object.select_all(action="DESELECT")
body.select_set(True)
bpy.context.view_layer.objects.active = body
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.select_all(action="SELECT")
bpy.ops.uv.pack_islands(udim_source="CLOSEST_UDIM", rotate=True, margin=0.004) if bpy.app.version < (4, 0) else bpy.ops.uv.pack_islands(rotate=True, margin=0.004)
bpy.ops.object.mode_set(mode="OBJECT")
veil = O["GEO-Matron_veil"]
plain_material(veil, "M_MatronVeil_game")

# smooth shading on the low meshes, or the normal bake records their facets as grid stripes
for o in (gown, body, veil):
    for p in o.data.polygons:
        p.use_smooth = True

# armature modifiers must not move the low meshes during the bake (rest pose == the pose the highs are in)
for o in (gown, body, veil):
    for m in o.modifiers:
        if m.type == "ARMATURE":
            m.show_render = False

bake(body, [O["GEO-Matron_body_high"]], "DIFFUSE", "T_MatronSkin_A", SIZE, 0.012)
bake(body, [O["GEO-Matron_body_high"]], "NORMAL", "T_MatronSkin_N", SIZE, 0.012)
gown_highs = [O["GEO-Matron_bodice_high"], O["GEO-Matron_skirt_high"]]
bake(gown, gown_highs, "DIFFUSE", "T_MatronGown_A", SIZE, 0.03)
bake(gown, gown_highs, "NORMAL", "T_MatronGown_N", SIZE, 0.03)
bake(veil, [O["GEO-Matron_veil_high"]], "DIFFUSE", "T_MatronVeil_A", 512, 0.02)

# ---- veil mask: gauze weave plus torn holes (alpha), generated
S = 512
rng = np.random.default_rng(1979)
yy, xx = np.mgrid[0:S, 0:S] / S
weave = 0.5 + 0.5 * np.sin(xx * 2 * np.pi * 90) * np.sin(yy * 2 * np.pi * 90)
mask = 0.62 - 0.22 * weave
noise = np.zeros((S, S))
for f in (4, 8, 16, 32):
    g = rng.random((f + 1, f + 1))
    xi, yi = (xx * f).astype(int), (yy * f).astype(int)
    noise += g[yi, xi] / f
mask = np.where(noise / noise.max() > 0.82, 0.0, mask)          # rips
img = bpy.data.images.new("T_MatronVeil_Mask", S, S, alpha=False)
img.colorspace_settings.name = "Non-Color"
rgba = np.ones((S, S, 4), dtype=np.float32)
rgba[..., 0] = rgba[..., 1] = rgba[..., 2] = mask
img.pixels = rgba.ravel()
img.filepath_raw = str(TEX / "T_MatronVeil_Mask.png")
img.file_format = "PNG"
img.save()

for o in (gown, body, veil):
    for m in o.modifiers:
        if m.type == "ARMATURE":
            m.show_render = True
    for slot in o.material_slots:
        n = slot.material.node_tree.nodes.get("hl_target")
        if n:
            slot.material.node_tree.nodes.remove(n)
for name in [o.name for o in O if o.name.endswith("_high")]:
    bpy.data.objects.remove(O[name])
bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
print(f"[matron/game_bake] -> {OUT}")
