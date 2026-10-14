"""The Warden for the game, step 3: bake the bake sources into two atlases (Cycles, selected-to-active).

  body   (head, neck, hands, eyes, sculpted hair) : T_Warden_Body_A (albedo), T_Warden_Body_N (tangent normal)
  outfit (jacket, trousers, boots)                : T_Warden_Outfit_A, T_Warden_Outfit_N
Baked at 2x and downsampled (cleaner edges), saved as PNG. The game materials M_Warden_Body / M_Warden_Outfit
then use the images (for the renders; Unity builds its own URP materials from the textures). *_high are removed.

    blender -b blender/warden/warden_game.blend -P blender/scripts/warden/game_bake.py -- --out blender/warden/warden_game.blend --tex blender/warden/out/textures [--size 1024] [--samples 4]
"""
import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
import common as C  # noqa: E402

OUT = Path(C.arg("--out"))
TEX = Path(C.arg("--tex"))
SIZE = int(C.arg("--size", 1024))
SAMPLES = int(C.arg("--samples", 4))
TEX.mkdir(parents=True, exist_ok=True)

scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.device = "GPU"
try:
    prefs = bpy.context.preferences.addons["cycles"].preferences
    prefs.compute_device_type = "METAL"
    prefs.get_devices()
    for d in prefs.devices:
        d.use = True
except Exception:
    scene.cycles.device = "CPU"
scene.cycles.samples = SAMPLES
scene.render.bake.margin = 16
O = bpy.data.objects


def select(active, sources):
    bpy.ops.object.select_all(action="DESELECT")
    for s in sources:
        s.hide_render = False
        s.hide_set(False)
        s.select_set(True)
    active.select_set(True)
    bpy.context.view_layer.objects.active = active


def bake(low, highs, kind, name, extrusion):
    big = SIZE * 2
    img = bpy.data.images.new(name, big, big, alpha=False)
    img.colorspace_settings.name = "Non-Color" if kind == "NORMAL" else "sRGB"
    if kind == "NORMAL":
        img.generated_color = (0.5, 0.5, 1.0, 1.0)
    nt = low.data.materials[0].node_tree
    n = nt.nodes.get("hl_target") or nt.nodes.new("ShaderNodeTexImage")
    n.name = "hl_target"
    n.image = img
    nt.nodes.active = n
    select(low, highs)
    kw = dict(type=kind, use_selected_to_active=True, cage_extrusion=extrusion, max_ray_distance=extrusion * 2.5, margin=16)
    if kind == "DIFFUSE":
        kw["pass_filter"] = {"COLOR"}
    if kind == "NORMAL":
        kw.update(normal_space="TANGENT", normal_r="POS_X", normal_g="POS_Y", normal_b="POS_Z")
    bpy.ops.object.bake(**kw)
    img.scale(SIZE, SIZE)
    img.filepath_raw = str(TEX / f"{name}.png")
    img.file_format = "PNG"
    img.save()
    nt.nodes.remove(n)
    print(f"[warden/game_bake] {name} {SIZE}px", flush=True)
    return img


def game_material(obj, name):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    obj.data.materials.clear()
    obj.data.materials.append(m)
    return m


def wire(m, albedo, normal, rough):
    nt = m.node_tree
    nt.nodes.clear()
    b = nt.nodes.new("ShaderNodeBsdfPrincipled")
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    nt.links.new(b.outputs[0], out.inputs[0])
    a = nt.nodes.new("ShaderNodeTexImage")
    a.image = albedo
    nt.links.new(a.outputs["Color"], b.inputs["Base Color"])
    nimg = nt.nodes.new("ShaderNodeTexImage")
    nimg.image = normal
    nm = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(nimg.outputs["Color"], nm.inputs["Color"])
    nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    b.inputs["Roughness"].default_value = rough


body, outfit = O["GEO-Warden_body"], O["GEO-Warden_outfit"]
mb = game_material(body, f"M_{C.TAG}_Body")
mo = game_material(outfit, f"M_{C.TAG}_Outfit")
for o in (body, outfit):
    for m in o.modifiers:
        if m.type == "ARMATURE":
            m.show_render = False         # rest pose == the pose the bake sources are in
body_highs = [o for o in O if o.name.endswith("_high") and o.get("hl_mat") in ("skin", "eye")]
outfit_highs = [o for o in O if o.name.endswith("_high") and o.get("hl_mat") in ("cloth", "boot")]
ba = bake(body, body_highs, "DIFFUSE", f"T_{C.TAG}_Body_A", 0.012)
bn = bake(body, body_highs, "NORMAL", f"T_{C.TAG}_Body_N", 0.012)
oa = bake(outfit, outfit_highs, "DIFFUSE", f"T_{C.TAG}_Outfit_A", 0.02)
on = bake(outfit, outfit_highs, "NORMAL", f"T_{C.TAG}_Outfit_N", 0.02)
wire(mb, ba, bn, 0.55)
wire(mo, oa, on, 0.85)
for o in (body, outfit):
    for m in o.modifiers:
        if m.type == "ARMATURE":
            m.show_render = True
for name in [o.name for o in O if o.name.endswith("_high")]:
    bpy.data.objects.remove(O[name])
for img in (ba, bn, oa, on):
    img.filepath = str(TEX / f"{img.name}.png")
    img.source = "FILE"
    img.reload()
bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
print(f"[warden/game_bake] -> {OUT}")
