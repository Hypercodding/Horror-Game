"""A person for the game, step 3: bake the sources into atlases (Cycles, selected-to-active), one part per run.

  --part body   : head, neck, hands (and legs under a skirt), eyes -> T_<Tag>_Body_A / _N / _MS  (2048: the face is met
                  up close; Unity's Low/Mid tiers read it at 1024 through the mip limit)
  --part outfit : garments + accessories                         -> T_<Tag>_Outfit_A / _N / _MS (1024)
_MS is URP's metallic (R) / smoothness (A): smoothness = 1 - the baked roughness (wet eyes, lips, polished shoes,
brass); metal from each material's `hl_metallic` value, baked through the emission. Baked at 2x and downsampled. The
outfit run also removes the *_high sources and wires the game materials (M_<Tag>_Body, M_<Tag>_Outfit, M_<Tag>_Lens).

    blender -b blender/people/<tag>/person_game.blend -P blender/scripts/people/game_bake.py -- --part body \
        --out blender/people/<tag>/person_game.blend --tex blender/people/out/textures --size 2048 --samples 4
"""
import sys
from pathlib import Path

import bpy
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
import pcommon as P  # noqa: E402
import common as C  # noqa: E402

OUT = Path(C.arg("--out"))
TEX = Path(C.arg("--tex"))
SIZE = int(C.arg("--size", 1024))
SAMPLES = int(C.arg("--samples", 4))
PART = C.arg("--part", "body")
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
T = P.TAG


def select(active, sources):
    bpy.ops.object.select_all(action="DESELECT")
    for s in sources:
        s.hide_render = False
        s.hide_set(False)
        s.select_set(True)
    active.select_set(True)
    bpy.context.view_layer.objects.active = active


def target_material(low):
    if not low.data.materials or low.data.materials[0] is None:
        m = bpy.data.materials.new(f"bake_{low.name}")
        m.use_nodes = True
        low.data.materials.clear()
        low.data.materials.append(m)
    return low.data.materials[0]


def bake(low, highs, kind, name, extrusion, colour=True):
    big = SIZE * 2
    img = bpy.data.images.new(name, big, big, alpha=False, float_buffer=kind in ("ROUGHNESS", "EMIT"))
    img.colorspace_settings.name = "sRGB" if colour else "Non-Color"
    if kind == "NORMAL":
        img.generated_color = (0.5, 0.5, 1.0, 1.0)
    nt = target_material(low).node_tree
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
    nt.nodes.remove(n)
    P.log("game_bake", f"{name} {kind} {SIZE}px")
    return img


def save(img, name):
    img.filepath_raw = str(TEX / f"{name}.png")
    img.file_format = "PNG"
    img.save()


def metal_through_emission(highs, on):
    """Route each source material's hl_metallic value into its emission (strength 1) for an EMIT bake."""
    seen = set()
    for h in highs:
        for m in h.data.materials:
            if m is None or m.name in seen:
                continue
            seen.add(m.name)
            nt = m.node_tree
            b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
            src = nt.nodes.get("hl_metallic")
            ec = b.inputs.get("Emission Color") or b.inputs["Emission"]
            es = b.inputs.get("Emission Strength")
            if on:
                if src is not None:
                    nt.links.new(src.outputs[0], ec)
                if es is not None:
                    es.default_value = 1.0
            else:
                for l in list(ec.links):
                    nt.links.remove(l)
                ec.default_value = (0, 0, 0, 1)
                if es is not None:
                    es.default_value = 0.0


def ms_map(low, highs, name, extrusion, metal=True):
    """URP metallic (R) / smoothness (A)."""
    r = bake(low, highs, "ROUGHNESS", name + "_r", extrusion, colour=False)
    rough = np.array(r.pixels[:], dtype=np.float32).reshape(SIZE, SIZE, 4)[..., 0]
    if metal:
        metal_through_emission(highs, True)
        mi = bake(low, highs, "EMIT", name + "_m", extrusion, colour=False)
        metal_through_emission(highs, False)
        met = np.array(mi.pixels[:], dtype=np.float32).reshape(SIZE, SIZE, 4)[..., 0]
        bpy.data.images.remove(mi)
    else:
        met = np.zeros_like(rough)
    bpy.data.images.remove(r)
    out = np.zeros((SIZE, SIZE, 4), dtype=np.float32)
    out[..., 0] = np.clip(met, 0, 1)
    out[..., 3] = np.clip(1.0 - rough, 0, 1)
    img = bpy.data.images.new(name, SIZE, SIZE, alpha=True)
    img.colorspace_settings.name = "Non-Color"
    img.alpha_mode = "CHANNEL_PACKED"
    img.pixels = out.ravel()
    save(img, name)
    return img


def wire(m, albedo, normal, ms, rough):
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
    nimg.image.colorspace_settings.name = "Non-Color"
    nm = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(nimg.outputs["Color"], nm.inputs["Color"])
    nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    if ms is not None:
        mimg = nt.nodes.new("ShaderNodeTexImage")
        mimg.image = ms
        mimg.image.colorspace_settings.name = "Non-Color"
        sep = nt.nodes.new("ShaderNodeSeparateColor")
        nt.links.new(mimg.outputs["Color"], sep.inputs[0])
        inv = nt.nodes.new("ShaderNodeMath")
        inv.operation = "SUBTRACT"
        inv.inputs[0].default_value = 1.0
        nt.links.new(mimg.outputs["Alpha"], inv.inputs[1])
        nt.links.new(inv.outputs[0], b.inputs["Roughness"])
        nt.links.new(sep.outputs[0], b.inputs["Metallic"])
    else:
        b.inputs["Roughness"].default_value = rough


def reload(img, name):
    img.filepath = str(TEX / f"{name}.png")
    img.source = "FILE"
    img.reload()
    return img


def armature_render(objs, on):
    for o in objs:
        for m in o.modifiers:
            if m.type == "ARMATURE":
                m.show_render = on


if PART == "body":
    body = O["GEO-Warden_body"]
    m = target_material(body)
    m.name = f"M_{T}_Body"
    highs = [o for o in O if o.name.endswith("_high") and o.get("hl_mat") in ("skin", "eye")]
    armature_render([body], False)
    a = bake(body, highs, "DIFFUSE", f"T_{T}_Body_A", 0.012)
    save(a, f"T_{T}_Body_A")
    n = bake(body, highs, "NORMAL", f"T_{T}_Body_N", 0.012, colour=False)
    save(n, f"T_{T}_Body_N")
    ms_map(body, highs, f"T_{T}_Body_MS", 0.012, metal=False)
    armature_render([body], True)
    for o in highs:
        bpy.data.objects.remove(o)
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
else:
    outfit = O["GEO-Warden_outfit"]
    body = O["GEO-Warden_body"]
    mo = target_material(outfit)
    mo.name = f"M_{T}_Outfit"
    highs = [o for o in O if o.name.endswith("_high") and o.get("hl_mat") not in ("skin", "eye")]
    armature_render([outfit], False)
    a = bake(outfit, highs, "DIFFUSE", f"T_{T}_Outfit_A", 0.02)
    save(a, f"T_{T}_Outfit_A")
    n = bake(outfit, highs, "NORMAL", f"T_{T}_Outfit_N", 0.02, colour=False)
    save(n, f"T_{T}_Outfit_N")
    ms_map(outfit, highs, f"T_{T}_Outfit_MS", 0.02, metal=True)
    armature_render([outfit], True)
    for o in [o for o in O if o.name.endswith("_high")]:
        bpy.data.objects.remove(o)
    # game materials from the images on disk
    imgs = {}
    for part in ("Body", "Outfit"):
        for k in ("A", "N", "MS"):
            name = f"T_{T}_{part}_{k}"
            img = bpy.data.images.get(name) or bpy.data.images.load(str(TEX / f"{name}.png"), check_existing=True)
            imgs[(part, k)] = reload(img, name)
    wire(target_material(body), imgs[("Body", "A")], imgs[("Body", "N")], imgs[("Body", "MS")], 0.5)
    wire(mo, imgs[("Outfit", "A")], imgs[("Outfit", "N")], imgs[("Outfit", "MS")], 0.8)
    lens = O.get("GEO-Warden_lens")
    if lens is not None:
        ml = target_material(lens)
        ml.name = f"M_{T}_Lens"
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
P.log("game_bake", f"{PART} -> {OUT}")
