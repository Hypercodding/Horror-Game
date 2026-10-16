"""Shared helpers for the Harrow Court reference renders (docs/tomorrow/refs/). Blender 4.2+, Cycles.

Each scene script does:
    import lib; lib.setup(...); ...build...; lib.finish("lobby")
and is run as   blender -b --factory-startup -P blender/scripts/tomorrow_refs/<scene>.py -- [--preview]

Conventions: metres, Z up, objects keep unit scale (dimensions are baked into the mesh) so the Object-space box
projection of the tiling CC0 textures stays at real-world scale. Sources: vendor_downloads/tomorrow_refs/ (fetch.py)
and vendor_downloads/tomorrow_refs/gen/ (own-work printed matter, textures_gen.py).
"""
from __future__ import annotations

import math
import os
import random
import subprocess
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

ROOT = Path(__file__).resolve().parents[3]
VD = ROOT / "vendor_downloads/tomorrow_refs"
GEN = VD / "gen"
OUT_DIR = ROOT / "docs/tomorrow/refs"
SCRATCH = Path(os.environ.get("HL_SCRATCH", str(VD / "renders")))
VENV_PY = ROOT / "tools/.venv/bin/python"
GAME_TEX = ROOT / "unity/Assets/Art/Environment/Textures"

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
PREVIEW = "--preview" in ARGS
RNG = random.Random(1964)


def arg(name: str, default=None):
    if name in ARGS:
        i = ARGS.index(name)
        return ARGS[i + 1] if i + 1 < len(ARGS) else default
    return default


# ---------------------------------------------------------------- scene / render

def setup(samples: int = 256, exposure: float = 0.0, look: str = "AgX - Medium High Contrast",
          world_rgb=(0.0, 0.0, 0.0), world_strength: float = 1.0):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    prefs = bpy.context.preferences.addons["cycles"].preferences
    try:
        prefs.compute_device_type = "METAL"
        prefs.get_devices()
        for d in prefs.devices:
            d.use = True
        sc.cycles.device = "GPU"
    except Exception as e:  # noqa: BLE001
        print("tomorrow_refs: GPU unavailable, CPU render:", e)
    c = sc.cycles
    c.samples = int(arg("--samples", 48 if PREVIEW else samples))
    c.use_adaptive_sampling = True
    c.adaptive_threshold = 0.02 if PREVIEW else 0.01
    c.use_denoising = True
    c.denoiser = "OPENIMAGEDENOISE"
    c.denoising_input_passes = "RGB_ALBEDO_NORMAL"
    c.max_bounces, c.diffuse_bounces, c.glossy_bounces = 10, 5, 4
    c.transmission_bounces, c.volume_bounces, c.transparent_max_bounces = 8, 1, 16
    c.caustics_reflective = c.caustics_refractive = False
    c.sample_clamp_indirect = 6.0
    c.blur_glossy = 1.0
    c.light_sampling_threshold = 0.01
    sc.render.resolution_x, sc.render.resolution_y = (960, 540) if PREVIEW else (1920, 1080)
    sc.render.resolution_percentage = 100
    sc.render.film_transparent = False
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_depth = "16"
    sc.render.image_settings.color_mode = "RGB"
    vs = sc.view_settings
    vs.view_transform = "AgX"
    try:
        vs.look = look
    except TypeError:
        vs.look = "None"
    vs.exposure = exposure
    sc.unit_settings.system = "METRIC"
    w = bpy.data.worlds.new("World")
    sc.world = w
    w.use_nodes = True
    bg = w.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (*world_rgb, 1)
    bg.inputs[1].default_value = world_strength
    return sc


def hdri_world(name: str, strength: float = 1.0, rot_z: float = 0.0, tint=(1, 1, 1)):
    w = bpy.context.scene.world
    nt = w.node_tree
    env = nt.nodes.new("ShaderNodeTexEnvironment")
    env.image = bpy.data.images.load(str(VD / "hdri" / f"{name}.hdr"))
    tc = nt.nodes.new("ShaderNodeTexCoord")
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Rotation"].default_value[2] = math.radians(rot_z)
    mix = nt.nodes.new("ShaderNodeMixRGB")
    mix.blend_type = "MULTIPLY"
    mix.inputs[0].default_value = 1
    mix.inputs[2].default_value = (*tint, 1)
    nt.links.new(tc.outputs["Generated"], mp.inputs[0])
    nt.links.new(mp.outputs[0], env.inputs[0])
    nt.links.new(env.outputs[0], mix.inputs[1])
    bg = nt.nodes["Background"]
    nt.links.new(mix.outputs[0], bg.inputs[0])
    bg.inputs[1].default_value = strength


def camera(loc, target, lens=30.0, fstop: float | None = None, focus: float | None = None, roll=0.0,
           shift=(0.0, 0.0)):
    cam = bpy.data.cameras.new("Camera")
    cam.lens = lens
    cam.sensor_width = 36
    cam.shift_x, cam.shift_y = shift
    cam.clip_start = 0.02
    cam.clip_end = 600
    ob = bpy.data.objects.new("Camera", cam)
    bpy.context.collection.objects.link(ob)
    ob.location = Vector(loc)
    d = Vector(target) - Vector(loc)
    ob.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
    ob.rotation_euler.rotate_axis("Z", math.radians(roll))
    if fstop:
        cam.dof.use_dof = True
        cam.dof.aperture_fstop = fstop
        cam.dof.focus_distance = focus if focus else d.length
    bpy.context.scene.camera = ob
    return ob


def finish(name: str, grade: bool = True):
    SCRATCH.mkdir(parents=True, exist_ok=True)
    tag = "_preview" if PREVIEW else ""
    png = SCRATCH / f"{name}{tag}.png"
    bpy.context.scene.render.filepath = str(png)
    bpy.ops.render.render(write_still=True)
    if arg("--save-blend"):
        bpy.ops.wm.save_as_mainfile(filepath=str(SCRATCH / f"{name}.blend"))
    out = (SCRATCH / f"{name}_preview.jpg") if PREVIEW else (OUT_DIR / f"{name}.jpg")
    out.parent.mkdir(parents=True, exist_ok=True)
    if grade:
        subprocess.run([str(VENV_PY), str(Path(__file__).with_name("grade.py")), str(png), str(out)], check=True)
    print("tomorrow_refs: wrote", out)


# ---------------------------------------------------------------- colour

def kelvin(k: float):
    """Approximate blackbody RGB (linear) for 1000-12000 K (Tanner Helland fit, linearised)."""
    t = k / 100.0
    if t <= 66:
        r = 255
        g = 99.4708025861 * math.log(t) - 161.1195681661
        b = 0 if t <= 19 else 138.5177312231 * math.log(t - 10) - 305.0447927307
    else:
        r = 329.698727446 * ((t - 60) ** -0.1332047592)
        g = 288.1221695283 * ((t - 60) ** -0.0755148492)
        b = 255
    c = [min(max(v, 0), 255) / 255 for v in (r, g, b)]
    return tuple(srgb_to_lin(v) for v in c)


def srgb_to_lin(v: float) -> float:
    return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4


def hexc(h: str):
    h = h.lstrip("#")
    return tuple(srgb_to_lin(int(h[i:i + 2], 16) / 255) for i in (0, 2, 4))


SODIUM = (1.0, 0.36, 0.05)        # low-pressure sodium, monochromatic 589 nm
FLUO = kelvin(4300)               # cool-white halophosphate tube
TUNGSTEN = kelvin(2700)
SAFE_RED = (1.0, 0.04, 0.01)


# ---------------------------------------------------------------- materials

def _nodes(mat):
    mat.use_nodes = True
    nt = mat.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(bsdf.outputs[0], out.inputs[0])
    return nt, bsdf, out


def _img(path: Path, non_color=False):
    im = bpy.data.images.load(str(path), check_existing=True)
    if non_color:
        im.colorspace_settings.name = "Non-Color"
    return im


def basic(name, color=(0.5, 0.5, 0.5), rough=0.5, metal=0.0, spec=0.5, coat=0.0, noise_bump=0.0,
          noise_scale=40.0, grime=0.0, sss=0.0, transmission=0.0, ior=1.45, alpha=1.0, sheen=0.0,
          rough_var=0.0):
    """Untextured but not flat: optional fine bump, roughness variation and AO grime."""
    mat = bpy.data.materials.new(name)
    nt, b, _ = _nodes(mat)
    if isinstance(color, str):
        color = hexc(color)
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    b.inputs["Specular IOR Level"].default_value = spec
    b.inputs["Coat Weight"].default_value = coat
    b.inputs["Transmission Weight"].default_value = transmission
    b.inputs["IOR"].default_value = ior
    b.inputs["Alpha"].default_value = alpha
    b.inputs["Sheen Weight"].default_value = sheen
    if sss:
        b.inputs["Subsurface Weight"].default_value = sss
    if noise_bump or rough_var:
        tc = nt.nodes.new("ShaderNodeTexCoord")
        nz = nt.nodes.new("ShaderNodeTexNoise")
        nz.inputs["Scale"].default_value = noise_scale
        nz.inputs["Detail"].default_value = 8
        nt.links.new(tc.outputs["Object"], nz.inputs[0])
        if noise_bump:
            bump = nt.nodes.new("ShaderNodeBump")
            bump.inputs["Strength"].default_value = noise_bump
            bump.inputs["Distance"].default_value = 0.002
            nt.links.new(nz.outputs[0], bump.inputs["Height"])
            nt.links.new(bump.outputs[0], b.inputs["Normal"])
        if rough_var:
            nz2 = nt.nodes.new("ShaderNodeTexNoise")
            nz2.inputs["Scale"].default_value = 3.0
            nt.links.new(tc.outputs["Object"], nz2.inputs[0])
            mr = nt.nodes.new("ShaderNodeMapRange")
            mr.inputs[3].default_value = max(0.0, rough - rough_var)
            mr.inputs[4].default_value = min(1.0, rough + rough_var)
            nt.links.new(nz2.outputs[0], mr.inputs[0])
            nt.links.new(mr.outputs[0], b.inputs["Roughness"])
    if grime:
        _grime(nt, b, grime)
    return mat


def _grime(nt, b, amount, dist=0.25, color=(0.05, 0.04, 0.03)):
    """Darken crevices and corners (AO) the way dirt collects; breaks up the CG-clean look."""
    src = b.inputs["Base Color"].links[0].from_socket if b.inputs["Base Color"].links else None
    ao = nt.nodes.new("ShaderNodeAmbientOcclusion")
    ao.inputs["Distance"].default_value = dist
    ao.samples = 8
    nz = nt.nodes.new("ShaderNodeTexNoise")
    nz.inputs["Scale"].default_value = 6
    nz.inputs["Detail"].default_value = 6
    tc = nt.nodes.new("ShaderNodeTexCoord")
    nt.links.new(tc.outputs["Object"], nz.inputs[0])
    m1 = nt.nodes.new("ShaderNodeMath")
    m1.operation = "MULTIPLY"
    nt.links.new(ao.outputs["AO"], m1.inputs[0])
    m1.inputs[1].default_value = 1.0
    cr = nt.nodes.new("ShaderNodeMapRange")
    cr.inputs[1].default_value = 0.35
    cr.inputs[2].default_value = 1.0
    nt.links.new(ao.outputs["AO"], cr.inputs[0])
    fac = nt.nodes.new("ShaderNodeMath")
    fac.operation = "MULTIPLY"
    inv = nt.nodes.new("ShaderNodeMath")
    inv.operation = "SUBTRACT"
    inv.inputs[0].default_value = 1.0
    nt.links.new(cr.outputs[0], inv.inputs[1])
    nt.links.new(inv.outputs[0], fac.inputs[0])
    nm = nt.nodes.new("ShaderNodeMapRange")
    nm.inputs[3].default_value = 0.4
    nm.inputs[4].default_value = 1.0
    nt.links.new(nz.outputs[0], nm.inputs[0])
    nt.links.new(nm.outputs[0], fac.inputs[1])
    f2 = nt.nodes.new("ShaderNodeMath")
    f2.operation = "MULTIPLY"
    f2.use_clamp = True
    f2.inputs[1].default_value = amount
    nt.links.new(fac.outputs[0], f2.inputs[0])
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.blend_type = "MULTIPLY"
    nt.links.new(f2.outputs[0], mix.inputs[0])
    if src:
        nt.links.new(src, mix.inputs[6])
    else:
        mix.inputs[6].default_value = b.inputs["Base Color"].default_value
    mix.inputs[7].default_value = (*color, 1)
    nt.links.new(mix.outputs[2], b.inputs["Base Color"])
    # dirt is also rougher
    if not b.inputs["Roughness"].links:
        r0 = b.inputs["Roughness"].default_value
        rr = nt.nodes.new("ShaderNodeMapRange")
        rr.inputs[3].default_value = r0
        rr.inputs[4].default_value = min(1.0, r0 + 0.35)
        nt.links.new(f2.outputs[0], rr.inputs[0])
        nt.links.new(rr.outputs[0], b.inputs["Roughness"])


def pbr(name, tid, size=2.0, tint=(1, 1, 1), tint_mix=1.0, rough_add=0.0, rough_mul=1.0, normal=1.0,
        metal=0.0, grime=0.0, uv=False, rot=0.0, blend=0.25, wet=0.0, wet_scale=0.6, coat=0.0,
        sat=1.0, val=1.0, hue=0.5, offset=(0, 0, 0)):
    """CC0 photoscan material, box-projected in object space at `size` metres per texture tile.

    wet: 0..1 puddle mask (noise) that drops roughness and darkens albedo, as rain does on stone and asphalt.
    """
    mat = bpy.data.materials.new(name)
    nt, b, _ = _nodes(mat)
    d = VD / "tex" / tid
    tc = nt.nodes.new("ShaderNodeTexCoord")
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (1 / size, 1 / size, 1 / size)
    mp.inputs["Rotation"].default_value[2] = math.radians(rot)
    mp.inputs["Location"].default_value = offset
    nt.links.new(tc.outputs["UV" if uv else "Object"], mp.inputs[0])

    def tex(fname, nc):
        t = nt.nodes.new("ShaderNodeTexImage")
        t.image = _img(d / fname, nc)
        if not uv:
            t.projection = "BOX"
            t.projection_blend = blend
        nt.links.new(mp.outputs[0], t.inputs[0])
        return t

    game = tid.startswith("T_")   # the game's own kit textures (unity/Assets/Art/Environment/Textures)
    if game:
        d = GAME_TEX
        col = tex(f"{tid}_A.png", False)
    else:
        col = tex(f"{tid}_diff.jpg", False)
    hsv = nt.nodes.new("ShaderNodeHueSaturation")
    hsv.inputs["Hue"].default_value = hue
    hsv.inputs["Saturation"].default_value = sat
    hsv.inputs["Value"].default_value = val
    nt.links.new(col.outputs[0], hsv.inputs["Color"])
    mt = nt.nodes.new("ShaderNodeMix")
    mt.data_type = "RGBA"
    mt.blend_type = "MULTIPLY"
    mt.inputs[0].default_value = tint_mix
    nt.links.new(hsv.outputs[0], mt.inputs[6])
    if isinstance(tint, str):
        tint = hexc(tint)
    mt.inputs[7].default_value = (*tint, 1)
    base = mt.outputs[2]
    rough_src = None
    rfile = f"{tid}_MS.png" if game else f"{tid}_rough.jpg"
    if (d / rfile).exists():
        r = tex(rfile, True)
        rm = nt.nodes.new("ShaderNodeMath")
        rm.operation = "MULTIPLY_ADD"
        rm.use_clamp = True
        rm.inputs[1].default_value = rough_mul
        rm.inputs[2].default_value = rough_add
        if game:   # URP metallic/smoothness: roughness = 1 - alpha
            inv = nt.nodes.new("ShaderNodeMath")
            inv.operation = "SUBTRACT"
            inv.inputs[0].default_value = 1.0
            nt.links.new(r.outputs["Alpha"], inv.inputs[1])
            nt.links.new(inv.outputs[0], rm.inputs[0])
        else:
            nt.links.new(r.outputs[0], rm.inputs[0])
        rough_src = rm.outputs[0]
    nfile = f"{tid}_N.png" if game else f"{tid}_nor_gl.jpg"
    if (d / nfile).exists() and normal > 0:
        n = tex(nfile, True)
        nm = nt.nodes.new("ShaderNodeNormalMap")
        nm.inputs["Strength"].default_value = normal
        nt.links.new(n.outputs[0], nm.inputs["Color"])
        nt.links.new(nm.outputs[0], b.inputs["Normal"])
    if wet > 0:
        nz = nt.nodes.new("ShaderNodeTexNoise")
        nz.inputs["Scale"].default_value = wet_scale
        nz.inputs["Detail"].default_value = 4
        nz.inputs["Roughness"].default_value = 0.6
        nt.links.new(tc.outputs["Object"], nz.inputs[0])
        # puddles where the noise is high, but the whole surface is damp
        cr = nt.nodes.new("ShaderNodeMapRange")
        cr.inputs[1].default_value = 0.52 - 0.12 * wet
        cr.inputs[2].default_value = 0.56 - 0.12 * wet
        nt.links.new(nz.outputs[0], cr.inputs[0])
        if rough_src is None:
            v = nt.nodes.new("ShaderNodeValue")
            v.outputs[0].default_value = 0.6
            rough_src = v.outputs[0]
        damp = nt.nodes.new("ShaderNodeMath")
        damp.operation = "MULTIPLY"
        damp.inputs[1].default_value = 1.0 - 0.45 * wet
        nt.links.new(rough_src, damp.inputs[0])
        mr = nt.nodes.new("ShaderNodeMix")
        mr.data_type = "FLOAT"
        nt.links.new(cr.outputs[0], mr.inputs[0])
        nt.links.new(damp.outputs[0], mr.inputs[2])
        mr.inputs[3].default_value = 0.03
        rough_src = mr.outputs[0]
        dk = nt.nodes.new("ShaderNodeMix")
        dk.data_type = "RGBA"
        dk.blend_type = "MULTIPLY"
        dk.inputs[0].default_value = 0.55 * wet
        nt.links.new(base, dk.inputs[6])
        dk.inputs[7].default_value = (0.45, 0.45, 0.45, 1)
        base = dk.outputs[2]
        # flatten the normal inside puddles (standing water is a mirror)
        if b.inputs["Normal"].links:
            src = b.inputs["Normal"].links[0].from_socket
            geo = nt.nodes.new("ShaderNodeNewGeometry")
            mn = nt.nodes.new("ShaderNodeMix")
            mn.data_type = "VECTOR"
            nt.links.new(cr.outputs[0], mn.inputs[0])
            nt.links.new(src, mn.inputs[4])
            nt.links.new(geo.outputs["Normal"], mn.inputs[5])
            nt.links.new(mn.outputs[1], b.inputs["Normal"])
    nt.links.new(base, b.inputs["Base Color"])
    if rough_src is not None:
        nt.links.new(rough_src, b.inputs["Roughness"])
    b.inputs["Metallic"].default_value = metal
    b.inputs["Coat Weight"].default_value = coat
    if coat:
        b.inputs["Coat Roughness"].default_value = 0.08
    if grime:
        _grime(nt, b, grime)
    return mat


def image_mat(name, path, rough=0.6, emission=0.0, emission_color=None, alpha=False, metal=0.0, coat=0.0,
              bump=0.0, tint=None, extension="CLIP", interpolation="Linear"):
    """UV-mapped printed/photographic image (labels, notices, photos, screens)."""
    mat = bpy.data.materials.new(name)
    nt, b, _ = _nodes(mat)
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = _img(Path(path))
    t.extension = extension
    t.interpolation = interpolation
    col = t.outputs[0]
    if tint:
        mt = nt.nodes.new("ShaderNodeMix")
        mt.data_type = "RGBA"
        mt.blend_type = "MULTIPLY"
        mt.inputs[0].default_value = 1
        nt.links.new(col, mt.inputs[6])
        mt.inputs[7].default_value = (*tint, 1)
        col = mt.outputs[2]
    nt.links.new(col, b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    b.inputs["Coat Weight"].default_value = coat
    if emission:
        nt.links.new(col, b.inputs["Emission Color"])
        b.inputs["Emission Strength"].default_value = emission
    if alpha:
        nt.links.new(t.outputs[1], b.inputs["Alpha"])
    if bump:
        bp = nt.nodes.new("ShaderNodeBump")
        bp.inputs["Strength"].default_value = bump
        bp.inputs["Distance"].default_value = 0.0005
        nz = nt.nodes.new("ShaderNodeTexNoise")
        nz.inputs["Scale"].default_value = 300
        nt.links.new(nz.outputs[0], bp.inputs["Height"])
        nt.links.new(bp.outputs[0], b.inputs["Normal"])
    return mat


def emit(name, color=(1, 1, 1), strength=5.0):
    mat = bpy.data.materials.new(name)
    nt = mat.node_tree if mat.use_nodes else None
    mat.use_nodes = True
    nt = mat.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    e = nt.nodes.new("ShaderNodeEmission")
    e.inputs[0].default_value = (*color, 1)
    e.inputs[1].default_value = strength
    nt.links.new(e.outputs[0], out.inputs[0])
    return mat


def glass(name, color=(0.9, 0.95, 0.93), rough=0.02, dirt=0.0):
    mat = basic(name, color=color, rough=rough, transmission=1.0, ior=1.52)
    if dirt:
        nt = mat.node_tree
        b = nt.nodes["Principled BSDF"]
        nz = nt.nodes.new("ShaderNodeTexNoise")
        nz.inputs["Scale"].default_value = 8
        nz.inputs["Detail"].default_value = 10
        mr = nt.nodes.new("ShaderNodeMapRange")
        mr.inputs[3].default_value = rough
        mr.inputs[4].default_value = rough + dirt
        nt.links.new(nz.outputs[0], mr.inputs[0])
        nt.links.new(mr.outputs[0], b.inputs["Roughness"])
    return mat


def volume_mat(name, density=0.02, color=(0.8, 0.85, 0.9), anisotropy=0.3):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    v = nt.nodes.new("ShaderNodeVolumePrincipled")
    v.inputs["Density"].default_value = density
    v.inputs["Color"].default_value = (*color, 1)
    v.inputs["Anisotropy"].default_value = anisotropy
    nt.links.new(v.outputs[0], out.inputs["Volume"])
    return mat


def fog(dims, loc, density=0.02, color=(0.8, 0.85, 0.9), anisotropy=0.3):
    # inset 1 cm so no face of the volume is coplanar with a floor/wall (coplanar boundaries render as dark patches)
    dims = tuple(d - 0.02 for d in dims)
    o = box("Fog", dims, loc, mat=volume_mat("M_Fog", density, color, anisotropy), bevel=0)
    o.visible_shadow = False
    return o


# ---------------------------------------------------------------- geometry

def _link(ob, coll=None):
    (coll or bpy.context.collection).objects.link(ob)
    return ob


def mesh_from_bm(name, bm, mat=None):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = _link(bpy.data.objects.new(name, me))
    if mat:
        if isinstance(mat, (list, tuple)):
            for m in mat:
                me.materials.append(m)
        else:
            me.materials.append(mat)
    return ob


def bevel(ob, width=0.004, segs=2, angle=40):
    if width <= 0:
        return ob
    m = ob.modifiers.new("Bevel", "BEVEL")
    m.width = width
    m.segments = segs
    m.limit_method = "ANGLE"
    m.angle_limit = math.radians(angle)
    m.harden_normals = False
    m.use_clamp_overlap = True
    return ob


def place(ob, loc=(0, 0, 0), rot=(0, 0, 0)):
    ob.location = Vector(loc)
    ob.rotation_euler = Euler([math.radians(a) for a in rot])
    return ob


def box(name, dims, loc=(0, 0, 0), rot=(0, 0, 0), mat=None, bevel_w=None, bevel=0.004, segs=2, origin="center"):
    """Box of size dims (x, y, z). origin: 'center' or 'bottom' (loc is the centre of the base)."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    off = Vector((0, 0, 0.5)) if origin == "bottom" else Vector((0, 0, 0))
    for v in bm.verts:
        v.co = Vector((v.co.x * dims[0], v.co.y * dims[1], (v.co.z + off.z) * dims[2]))
    ob = mesh_from_bm(name, bm, mat)
    _smooth_uv(ob)
    w = bevel if bevel_w is None else bevel_w
    if w:
        _bevel(ob, w, segs)
    return place(ob, loc, rot)


_bevel = bevel


def _smooth_uv(ob):
    """Cube-project UVs in metres (for image textures on boxes)."""
    me = ob.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active.data
    for p in me.polygons:
        n = p.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for li in p.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            if ax == 0:
                uv[li].uv = (co.y * (1 if n[0] > 0 else -1), co.z)
            elif ax == 1:
                uv[li].uv = (co.x * (-1 if n[1] > 0 else 1), co.z)
            else:
                uv[li].uv = (co.x, co.y)


def plane(name, w, h, loc=(0, 0, 0), rot=(0, 0, 0), mat=None):
    """Plane in the XZ plane facing -Y (a picture on a wall faces the camera at -Y), UV 0..1."""
    bm = bmesh.new()
    vs = [bm.verts.new((x * w / 2, 0, z * h / 2)) for x, z in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    f = bm.faces.new(vs)
    uvl = bm.loops.layers.uv.new("UVMap")
    for loop, uvc in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))):
        loop[uvl].uv = uvc
    f.normal_update()
    ob = mesh_from_bm(name, bm, mat)
    if ob.data.polygons[0].normal.y > 0:
        ob.data.flip_normals()
    return place(ob, loc, rot)


def cyl(name, r, h, loc=(0, 0, 0), rot=(0, 0, 0), mat=None, verts=32, bevel_w=0.002, r2=None, cap=True,
        origin="bottom"):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=cap, cap_tris=False, segments=verts, radius1=r,
                          radius2=r if r2 is None else r2, depth=h)
    if origin == "bottom":
        for v in bm.verts:
            v.co.z += h / 2
    ob = mesh_from_bm(name, bm, mat)
    for p in ob.data.polygons:
        p.use_smooth = True
    _smooth_uv(ob)
    if bevel_w:
        _bevel(ob, bevel_w, 2, 50)
    return place(ob, loc, rot)


def tube_path(name, pts, r, mat=None, verts=12):
    """A round bar/pipe/rail through points (poly curve with bevel, converted to mesh)."""
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = r
    cu.bevel_resolution = max(1, verts // 4)
    cu.use_fill_caps = True
    sp = cu.splines.new("POLY")
    sp.points.add(len(pts) - 1)
    for p, c in zip(sp.points, pts):
        p.co = (*c, 1)
    ob = _link(bpy.data.objects.new(name, cu))
    if mat:
        cu.materials.append(mat)
    return ob


def text(name, body, size=0.05, loc=(0, 0, 0), rot=(90, 0, 0), mat=None, font=None, extrude=0.0,
         align="CENTER", bevel_d=0.0):
    cu = bpy.data.curves.new(name, "FONT")
    cu.body = body
    cu.size = size
    cu.extrude = extrude
    cu.bevel_depth = bevel_d
    cu.align_x = align
    cu.align_y = "CENTER"
    if font:
        cu.font = bpy.data.fonts.load(str(font), check_existing=True)
    ob = _link(bpy.data.objects.new(name, cu))
    if mat:
        cu.materials.append(mat)
    return place(ob, loc, rot)


FONT_TYPE = ROOT / "unity/Assets/Art/UI/Fonts/SpecialElite-Regular.ttf"      # Apache 2.0
FONT_HAND = ROOT / "unity/Assets/Art/UI/Fonts/Caveat.ttf"                   # OFL
FONT_SANS = ROOT / "unity/Assets/Art/UI/Fonts/BarlowSemiCondensed-SemiBold.ttf"   # OFL


def collect(name, objs):
    """Parent objects to an empty (for moving groups)."""
    e = bpy.data.objects.new(name, None)
    _link(e)
    for o in objs:
        o.parent = e
    return e


# ---------------------------------------------------------------- imported CC0 models

def gltf(mid, loc=(0, 0, 0), rot_z=0.0, scale=1.0, select=None, floor=True, name=None, rot=None):
    """Import a Poly Haven glTF; group under an empty at loc (base on loc.z if floor)."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(VD / "models" / mid / f"{mid}.gltf"), merge_vertices=True)
    new = [o for o in bpy.data.objects if o not in before]
    meshes = [o for o in new if o.type == "MESH"]
    if select:
        import re
        keep = [o for o in meshes if re.search(select, o.name)]
        drop = [o for o in meshes if o not in keep]
        new = [o for o in new if o not in drop]
        for o in drop:
            bpy.data.objects.remove(o, do_unlink=True)
        meshes = keep
    # world-space bounds
    bpy.context.view_layer.update()
    lo = Vector((1e9, 1e9, 1e9))
    hi = -lo
    for o in meshes:
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c)
            lo = Vector(map(min, lo, w))
            hi = Vector(map(max, hi, w))
    pivot = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z if floor else (lo.z + hi.z) / 2))
    root = bpy.data.objects.new(name or mid, None)
    _link(root)
    for o in new:
        if o.parent is None:
            o.parent = root
            o.matrix_parent_inverse = Matrix.Translation(-pivot)
    root.scale = (scale, scale, scale)
    root.location = Vector(loc)
    root.rotation_euler = Euler([math.radians(a) for a in rot]) if rot else Euler((0, 0, math.radians(rot_z)))
    root["size"] = tuple(hi - lo)
    return root


def append_blend(path, obj_name, loc=(0, 0, 0), rot=(0, 0, 0), scale=1.0):
    path = Path(path)
    with bpy.data.libraries.load(str(path), link=False) as (src, dst):
        dst.objects = [n for n in src.objects if n == obj_name]
    ob = dst.objects[0]
    _link(ob)
    for slot in ob.material_slots:
        if slot.material and slot.material.node_tree:
            for n in slot.material.node_tree.nodes:
                if n.type == "TEX_IMAGE" and n.image and not n.image.packed_file:
                    fp = n.image.filepath
                    if fp.startswith("//"):
                        n.image.filepath = str((path.parent / fp[2:]).resolve())
                        n.image.reload()
    ob.location = Vector(loc)
    ob.rotation_euler = Euler([math.radians(a) for a in rot])
    ob.scale = (scale, scale, scale)
    return ob


def set_material(root, mat):
    objs = [root] + list(root.children_recursive)
    for o in objs:
        if o.type in {"MESH", "CURVE", "FONT"}:
            o.data.materials.clear()
            o.data.materials.append(mat)


# ---------------------------------------------------------------- lights

def _aim(ob, target):
    d = Vector(target) - ob.location
    ob.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()


def area(name, loc, target=None, size=(1, 1), energy=50.0, color=(1, 1, 1), shape="RECTANGLE", rot=None,
         spread=180, visible=False):
    lt = bpy.data.lights.new(name, "AREA")
    lt.shape = shape
    lt.size, lt.size_y = size
    lt.energy = energy
    lt.color = color
    lt.spread = math.radians(spread)
    ob = _link(bpy.data.objects.new(name, lt))
    ob.location = Vector(loc)
    if target is not None:
        _aim(ob, target)
    elif rot is not None:
        ob.rotation_euler = Euler([math.radians(a) for a in rot])
    ob.visible_camera = visible
    return ob


def point(name, loc, energy=20.0, color=(1, 1, 1), radius=0.05, shadow_soft=True):
    lt = bpy.data.lights.new(name, "POINT")
    lt.energy = energy
    lt.color = color
    lt.shadow_soft_size = radius
    ob = _link(bpy.data.objects.new(name, lt))
    ob.location = Vector(loc)
    return ob


def spot(name, loc, target, energy=100.0, color=(1, 1, 1), angle=40, blend=0.3, radius=0.02):
    lt = bpy.data.lights.new(name, "SPOT")
    lt.energy = energy
    lt.color = color
    lt.spot_size = math.radians(angle)
    lt.spot_blend = blend
    lt.shadow_soft_size = radius
    ob = _link(bpy.data.objects.new(name, lt))
    ob.location = Vector(loc)
    _aim(ob, target)
    return ob


def torch(loc, target, energy=60.0, angle=34):
    """A hand torch beam: warm-white spot with a hot centre (two nested spots)."""
    c = kelvin(4200)
    a = spot("TorchWide", loc, target, energy * 0.35, c, angle, 0.6, 0.012)
    b = spot("TorchHot", loc, target, energy, c, angle * 0.45, 0.45, 0.012)
    return a, b


# ---------------------------------------------------------------- scatter helpers

def jitter(v, amt):
    return v + RNG.uniform(-amt, amt)


def wall(name, a, b, ht, paint, openings=(), dado=None, dado_h=1.2, cap=None, skirt=None, thick=0.2, rail=None,
         rail_h=None, inside=(0.0, 0.0)):
    """Wall from a to b (x, y), its room face on the a-b line, its body on the side away from `inside` (a point in the
    room). openings = [(t0, t1, z0, z1)] measured from a. dado: lower band (tiles or gloss paint) on the room side."""
    ax, ay = a
    bx, by = b
    L = math.hypot(bx - ax, by - ay)
    ang = math.degrees(math.atan2(by - ay, bx - ax))
    ux, uy = (bx - ax) / L, (by - ay) / L
    nx, ny = uy, -ux
    if nx * (inside[0] - ax) + ny * (inside[1] - ay) > 0:   # n must point out of the room
        nx, ny = -nx, -ny
    spans, t = [], 0.0
    for (t0, t1, z0, z1) in sorted(openings):
        spans.append((t, t0, 0, ht))
        spans.append((t0, t1, z1, ht))
        if z0 > 0:
            spans.append((t0, t1, 0, z0))
        t = t1
    spans.append((t, L, 0, ht))
    objs = []
    for i, (s0, s1, z0, z1) in enumerate(spans):
        if s1 - s0 < 1e-3 or z1 - z0 < 1e-3:
            continue
        cx = ax + ux * (s0 + s1) / 2 + nx * thick / 2
        cy = ay + uy * (s0 + s1) / 2 + ny * thick / 2
        objs.append(box(f"{name}_{i}", (s1 - s0, thick, z1 - z0), (cx, cy, (z0 + z1) / 2), rot=(0, 0, ang), mat=paint,
                        bevel=0))
        rx, ry = cx - nx * (thick / 2 + 0.006), cy - ny * (thick / 2 + 0.006)
        if dado and z0 < dado_h:
            zt = min(z1, dado_h)
            objs.append(box(f"{name}_Dado_{i}", (s1 - s0, 0.012, zt - z0), (rx, ry, (z0 + zt) / 2), rot=(0, 0, ang),
                            mat=dado, bevel=0))
        if cap and z0 < dado_h <= z1:
            objs.append(box(f"{name}_Cap_{i}", (s1 - s0, 0.03, 0.035), (cx - nx * (thick / 2 + 0.01),
                            cy - ny * (thick / 2 + 0.01), dado_h), rot=(0, 0, ang), mat=cap, bevel=0.008))
        if rail and rail_h and z0 < rail_h <= z1:
            objs.append(box(f"{name}_Rail_{i}", (s1 - s0, 0.025, 0.06), (cx - nx * (thick / 2 + 0.012),
                            cy - ny * (thick / 2 + 0.012), rail_h), rot=(0, 0, ang), mat=rail, bevel=0.008))
        if skirt and z0 < 0.01:
            objs.append(box(f"{name}_Skirt_{i}", (s1 - s0, 0.022, 0.11), (cx - nx * (thick / 2 + 0.011),
                            cy - ny * (thick / 2 + 0.011), 0.055), rot=(0, 0, ang), mat=skirt, bevel=0.004))
    return objs
