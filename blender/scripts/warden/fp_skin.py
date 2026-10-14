"""First-person hero arms, stage 3: sleeves, one UV atlas and the baked textures.

  1. The forearm skin under the jacket goes (kept 2 cm under the cuff); a sleeve and cuff go round each forearm.
  2. One mesh (SK_FPArms_LOD0) with one UV atlas: the base mesh's own hand islands re-packed with the sleeves (the
     sleeves at half the hands' texel density: twill needs less than knuckles).
  3. Bakes (Cycles), all procedural, own work, no AI anywhere:
       T_FPArms_A   albedo: the Warden's skin tone, redder knuckles, pink pads, nail beds and lunulae, faint blue
                    veins, darker creases; the jacket's grey-green twill with grime toward the cuff, stitched seams;
                    multiplied by ambient occlusion baked on the posed hands round the torch (contact shadows)
       T_FPArms_N   tangent-space normals from the level-3 sculpt (knuckles, nails, tendons, palm lines) plus pores,
                    knuckle wrinkles, flexion creases, raised veins; twill weave, seams, stitches, cuff hem
       T_FPArms_MS  URP metallic (R, 0) / smoothness (A): skin 0.36, pads and nails glossier, cloth 0.1
     The skin is baked from the A-pose sculpt onto an A-pose copy of the game mesh with the same UVs (the tangent-space
     normals then ride the posed fingers).

    blender -b blender/warden/fp_grip.blend -P blender/scripts/warden/fp_skin.py -- \
        --out blender/warden/fp_skin.blend --tex blender/warden/out/textures [--size 2048]
"""
from __future__ import annotations

import json
import math
import sys
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "kit"))
import common as C  # noqa: E402
import fp_masks  # noqa: E402
import fp_sleeve as SL  # noqa: E402
import hand_torch_dims as TD  # noqa: E402

OUT = Path(C.arg("--out", str(C.ROOT / "blender/warden/fp_skin.blend")))
TEX = Path(C.arg("--tex", str(C.ROOT / "blender/warden/out/textures")))
SIZE = int(C.arg("--size", 2048))
TEX.mkdir(parents=True, exist_ok=True)
scene = bpy.context.scene
rig = bpy.data.objects["SK_FPArms"]
low = bpy.data.objects["FP_low"]
apose = bpy.data.objects["FP_low_apose"]
high = bpy.data.objects["FP_high"]
J = json.loads(scene["fp_joints"])
G = json.loads(scene["fp_grip"])


def co_of(me):
    a = np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get("co", a)
    return a.reshape(-1, 3)


def keep(o, mask):
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not mask[v.index]], context="VERTS")
    bm.to_mesh(o.data)
    bm.free()


def under_sleeve_mask(P):
    keep_m = np.ones(len(P), dtype=bool)
    for s in "LR":
        side = P[:, 0] > 0 if s == "L" else P[:, 0] <= 0
        sv = SL.forearm_s(P, rig, s)
        keep_m &= ~(side & (sv < SL.S_SKIN))
    return keep_m


def select(objs, active):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = active


def join(objs, name):
    select(objs, objs[0])
    with bpy.context.temp_override(active_object=objs[0], selected_editable_objects=objs, object=objs[0]):
        bpy.ops.object.join()
    o = objs[0]
    o.name = o.data.name = name
    return o


# ------------------------------------------------------------------ 1. trim and sleeves

sleeves = {s: SL.build(low, rig, s, seed=(0.0 if s == "L" else 1.7)) for s in "LR"}
m = under_sleeve_mask(co_of(apose.data))
keep(low, m)
keep(apose, m)
keep(high, under_sleeve_mask(co_of(high.data)))
for o in (low, apose, high):
    for a in [a for a in o.data.attributes if a.name.startswith(".sculpt")]:
        o.data.attributes.remove(a)
bake_sleeves = {}
hi_sleeves = {}
for s, o in sleeves.items():
    for store, suffix in ((bake_sleeves, "bake"), (hi_sleeves, "high")):
        c = o.copy()
        c.data = o.data.copy()
        c.name = f"{o.name}_{suffix}"
        scene.collection.objects.link(c)
        store[s] = c
for o in (low, apose):
    o.data.attributes.new("hl_sleeve", "FLOAT", "POINT")
low.modifiers.clear()
game = join([low, sleeves["L"], sleeves["R"]], "SK_FPArms_LOD0")
bake_low = join([apose, bake_sleeves["L"], bake_sleeves["R"]], "FP_bake_low")
assert len(game.data.loops) == len(bake_low.data.loops)

# ------------------------------------------------------------------ 2. one atlas
for uvl in list(game.data.uv_layers)[1:]:
    game.data.uv_layers.remove(uvl)
uvl = game.data.uv_layers[0]
uvl.name = "UVMap"
sl = np.zeros(len(game.data.vertices), dtype=np.float32)
game.data.attributes["hl_sleeve"].data.foreach_get("value", sl)
select([game], game)
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.select_all(action="SELECT")
bpy.ops.uv.average_islands_scale()
bpy.ops.object.mode_set(mode="OBJECT")
uvl = game.data.uv_layers["UVMap"]
uv = np.empty(len(game.data.loops) * 2)
uvl.data.foreach_get("uv", uv)
uv = uv.reshape(-1, 2)
lv = np.empty(len(game.data.loops), dtype=np.int64)
game.data.loops.foreach_get("vertex_index", lv)
uv[sl[lv] > 0.5] *= 0.5                          # sleeves: half the hands' texel density
uvl.data.foreach_set("uv", uv.ravel())
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.select_all(action="SELECT")
bpy.ops.uv.pack_islands(rotate=True, margin=0.004)
bpy.ops.object.mode_set(mode="OBJECT")
uvl = game.data.uv_layers["UVMap"]
uv = np.empty(len(game.data.loops) * 2)
uvl.data.foreach_get("uv", uv)
for u2 in list(bake_low.data.uv_layers):
    bake_low.data.uv_layers.remove(u2)
bake_low.data.uv_layers.new(name="UVMap").data.foreach_set("uv", uv)
print(f"[fp_skin] atlas packed: {len(game.data.polygons)} faces")


# ------------------------------------------------------------------ 3. materials

def srgb(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return tuple((x / 12.92) if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


class NT:
    def __init__(self, mat):
        mat.use_nodes = True
        self.nt = mat.node_tree
        self.nt.nodes.clear()
        self.out = self.nt.nodes.new("ShaderNodeOutputMaterial")
        self.bsdf = self.nt.nodes.new("ShaderNodeBsdfPrincipled")
        self.emit = self.nt.nodes.new("ShaderNodeEmission")
        self.L(self.bsdf.outputs[0], self.out.inputs[0])

    def L(self, a, b):
        self.nt.links.new(a, b)

    def attr(self, name, kind="Fac"):
        n = self.nt.nodes.new("ShaderNodeAttribute")
        n.attribute_name = name
        return n.outputs[kind]

    def value(self, v):
        n = self.nt.nodes.new("ShaderNodeValue")
        n.outputs[0].default_value = v
        return n.outputs[0]

    def math(self, op, a, b=None, clamp=False):
        n = self.nt.nodes.new("ShaderNodeMath")
        n.operation = op
        n.use_clamp = clamp
        for i, x in enumerate((a, b)):
            if x is None:
                continue
            if isinstance(x, (int, float)):
                n.inputs[i].default_value = x
            else:
                self.L(x, n.inputs[i])
        return n.outputs[0]

    def mix(self, mode, a, b, f):
        n = self.nt.nodes.new("ShaderNodeMix")
        n.data_type = "RGBA"
        n.blend_type = mode
        for sock, x in ((n.inputs["Factor"], f), (n.inputs[6], a), (n.inputs[7], b)):
            if isinstance(x, (int, float)):
                sock.default_value = x
            elif isinstance(x, tuple):
                sock.default_value = (*x, 1)
            else:
                self.L(x, sock)
        return n.outputs[2]

    def noise(self, scale, detail=4.0, rough=0.55, coord=None, out="Fac"):
        n = self.nt.nodes.new("ShaderNodeTexNoise")
        n.inputs["Scale"].default_value = scale
        n.inputs["Detail"].default_value = detail
        n.inputs["Roughness"].default_value = rough
        if coord is not None:
            self.L(coord, n.inputs["Vector"])
        return n.outputs[out]

    def voronoi(self, scale, coord=None, feature="F1", out="Distance"):
        n = self.nt.nodes.new("ShaderNodeTexVoronoi")
        n.feature = feature
        n.inputs["Scale"].default_value = scale
        if coord is not None:
            self.L(coord, n.inputs["Vector"])
        return n.outputs[out]

    def ramp(self, src, stops):
        r = self.nt.nodes.new("ShaderNodeValToRGB")
        e = r.color_ramp.elements
        e[0].position, e[0].color = stops[0][0], (*stops[0][1], 1)
        e[1].position, e[1].color = stops[-1][0], (*stops[-1][1], 1)
        for pos, col in stops[1:-1]:
            x = e.new(pos)
            x.color = (*col, 1)
        self.L(src, r.inputs["Fac"])
        return r.outputs["Color"]

    def bump(self, h, strength, dist):
        b = self.nt.nodes.new("ShaderNodeBump")
        b.inputs["Strength"].default_value = strength
        b.inputs["Distance"].default_value = dist
        self.L(h, b.inputs["Height"])
        return b.outputs["Normal"]

    def finish(self, color, height, smooth, dist):
        self.L(color, self.bsdf.inputs["Base Color"])
        self.L(self.bump(height, 1.0, dist), self.bsdf.inputs["Normal"])
        self.color, self.smooth = color, smooth

    def mode(self, kind):
        """Route the output for one bake: albedo or smoothness through an emission shader, normals through the BSDF."""
        for l in list(self.out.inputs[0].links):
            self.nt.links.remove(l)
        if kind == "NORMAL":
            self.L(self.bsdf.outputs[0], self.out.inputs[0])
        else:
            self.L(self.color if kind == "A" else self.smooth, self.emit.inputs["Color"])
            self.L(self.emit.outputs[0], self.out.inputs[0])


PAL = dict(skin=("#B48469", "#BE8F74", "#A97A60"), red="#B2685A", palm="#CF9E88", tip="#C27C6C", dors="#E3CCBD",
           vein="#7D8A98", crease="#7E5C4E", nail="#C9A091", lunula="#E6D3CB", free="#E9DED3", cuticle="#A06F60",
           cloth=("#2A2F29", "#31372F", "#2B3029"), cloth_fade="#454E42", grime="#3A3128")


def skin_material():
    mat = bpy.data.materials.new("M_FPSkinHigh")
    s = NT(mat)
    pos = s.nt.nodes.new("ShaderNodeNewGeometry").outputs["Position"]
    A = {k: s.attr(k) for k in ("fp_knuckle", "fp_kcrease", "fp_pcrease", "fp_nail", "fp_lunula", "fp_free",
                                "fp_cuticle", "fp_tip", "fp_palm", "fp_dorsal", "fp_vein")}
    tone = s.ramp(s.noise(60.0, 5, 0.6, pos), [(0.35, srgb(PAL["skin"][0])), (0.5, srgb(PAL["skin"][1])),
                                               (0.66, srgb(PAL["skin"][2]))])
    col = s.mix("MULTIPLY", tone, srgb(PAL["dors"]), s.math("MULTIPLY", A["fp_dorsal"], 0.35))
    col = s.mix("MIX", col, srgb(PAL["palm"]), s.math("MULTIPLY", A["fp_palm"], 0.45))
    col = s.mix("MIX", col, srgb(PAL["tip"]), s.math("MULTIPLY", A["fp_tip"], 0.5))
    col = s.mix("MIX", col, srgb(PAL["red"]), s.math("MULTIPLY", A["fp_knuckle"], 0.55))
    # blotches a few cm across, then fine mottling, then sparse freckles on the back of the hand
    patch = s.ramp(s.noise(35.0, 5, 0.65, pos), [(0.36, srgb("#CDAE9E")), (0.5, (1, 1, 1)), (0.66, srgb("#F2E3DA"))])
    col = s.mix("MULTIPLY", col, patch, 0.35)
    mott = s.ramp(s.noise(260.0, 3, 0.5, pos), [(0.42, (1, 1, 1)), (0.72, srgb("#E9CDBF"))])
    col = s.mix("MULTIPLY", col, mott, 0.4)
    freck = s.ramp(s.noise(700.0, 2, 0.5, pos), [(0.68, (1, 1, 1)), (0.75, srgb("#A47660"))])
    col = s.mix("MULTIPLY", col, freck, s.math("MULTIPLY", A["fp_dorsal"], 0.35))
    col = s.mix("MULTIPLY", col, srgb(PAL["vein"]), s.math("MULTIPLY", A["fp_vein"], 0.22))
    col = s.mix("MULTIPLY", col, srgb(PAL["crease"]), s.math("MINIMUM", s.math("ADD", s.math("MULTIPLY", A["fp_pcrease"], 0.55),
                                                                                 s.math("MULTIPLY", A["fp_kcrease"], 0.35)), 0.7))
    # nails: the pink bed through the plate, the pale lunula, the white free edge, the cuticle
    nailc = s.mix("MIX", srgb(PAL["nail"]), srgb(PAL["lunula"]), A["fp_lunula"])
    nailc = s.mix("MIX", nailc, srgb(PAL["free"]), A["fp_free"])
    nailc = s.mix("MULTIPLY", nailc, s.ramp(s.noise(900.0, 2, 0.5, pos), [(0.3, srgb("#EFE6E0")), (0.7, (1, 1, 1))]), 1.0)
    col = s.mix("MIX", col, nailc, s.math("MULTIPLY", A["fp_nail"], 0.92))
    col = s.mix("MIX", col, srgb(PAL["cuticle"]), s.math("MULTIPLY", A["fp_cuticle"], 0.5))
    # height: pores (fine cells), skin texture, wrinkles and creases cut in, veins raised, nails smooth
    pores = s.math("MULTIPLY", s.voronoi(2600.0, pos), 1.0)
    pores = s.math("POWER", pores, 0.5)
    tex = s.noise(1400.0, 3, 0.6, pos)
    h = s.math("ADD", s.math("MULTIPLY", pores, 0.35), s.math("MULTIPLY", tex, 0.25))
    h = s.math("MULTIPLY", h, s.math("SUBTRACT", 1.0, s.math("MULTIPLY", A["fp_nail"], 0.9)))
    h = s.math("SUBTRACT", h, s.math("MULTIPLY", A["fp_kcrease"], 0.9))
    h = s.math("SUBTRACT", h, s.math("MULTIPLY", A["fp_pcrease"], 1.4))
    h = s.math("ADD", h, s.math("MULTIPLY", A["fp_vein"], 2.2))
    h = s.math("SUBTRACT", h, s.math("MULTIPLY", A["fp_cuticle"], 0.6))
    smooth = s.math("ADD", 0.36, s.math("MULTIPLY", A["fp_nail"], 0.28))
    smooth = s.math("ADD", smooth, s.math("MULTIPLY", A["fp_tip"], 0.08))
    smooth = s.math("SUBTRACT", smooth, s.math("MULTIPLY", A["fp_pcrease"], 0.1))
    s.finish(col, h, smooth, 0.00015)
    return mat, s


def cloth_material():
    mat = bpy.data.materials.new("M_FPClothHigh")
    s = NT(mat)
    pos = s.nt.nodes.new("ShaderNodeNewGeometry").outputs["Position"]
    sv = s.attr("hl_s")
    th = s.attr("hl_theta")
    base = s.ramp(s.noise(30.0, 6, 0.6, pos), [(0.3, srgb(PAL["cloth"][0])), (0.55, srgb(PAL["cloth"][1])),
                                               (0.75, srgb(PAL["cloth"][2]))])
    pt = s.nt.nodes.new("ShaderNodeNewGeometry").outputs["Pointiness"]
    fade = s.ramp(pt, [(0.5, (0, 0, 0)), (0.54, (1, 1, 1))])
    col = s.mix("MIX", base, srgb(PAL["cloth_fade"]), s.math("MULTIPLY", fade, 0.3))
    # grime and wear toward the cuff's edge (hands rub there), blotchy
    edge = s.math("SUBTRACT", 1.0, s.math("MINIMUM", 1.0, s.math("DIVIDE", s.math("SUBTRACT", SL.S_EDGE + 0.002, sv), 0.03)))
    edge = s.math("MAXIMUM", edge, 0.0)
    col = s.mix("MIX", col, srgb(PAL["cloth_fade"]), s.math("MULTIPLY", edge, 0.35))
    grime = s.math("MULTIPLY", edge, s.noise(80.0, 5, 0.65, pos))
    col = s.mix("MIX", col, srgb(PAL["grime"]), s.math("MULTIPLY", grime, 0.6))
    stains = s.ramp(s.noise(14.0, 4, 0.5, pos), [(0.6, (1, 1, 1)), (0.72, srgb("#C9BFA9"))])
    col = s.mix("MULTIPLY", col, stains, 0.4)
    # seams: the cuff band's upper seam with a double stitch, a stitch near the edge, the underside seam
    def line(center, width):
        return s.math("MAXIMUM", s.math("SUBTRACT", 1.0, s.math("DIVIDE", s.math("ABSOLUTE", s.math("SUBTRACT", sv, center)),
                                                                      width)), 0.0)
    seam = line(SL.S_BAND, 0.0012)
    stitch_mask = s.math("ADD", line(SL.S_BAND + 0.0035, 0.0005), line(SL.S_BAND - 0.003, 0.0005))
    stitch_mask = s.math("ADD", stitch_mask, line(SL.S_EDGE - 0.005, 0.0005))
    dashes = s.nt.nodes.new("ShaderNodeTexWave")
    dashes.wave_type = "BANDS"
    dashes.inputs["Scale"].default_value = 1.0
    s.L(s.nt.nodes.new("ShaderNodeCombineXYZ").outputs[0], dashes.inputs["Vector"])
    comb = dashes.inputs["Vector"].links[0].from_node
    s.L(s.math("MULTIPLY", th, 26.0), comb.inputs["X"])
    stitches = s.math("MULTIPLY", stitch_mask, s.math("GREATER_THAN", dashes.outputs["Fac"], 0.45))
    under = s.math("MAXIMUM", s.math("SUBTRACT", 1.0, s.math("DIVIDE", s.math("ABSOLUTE", s.math("ADD", th, math.pi / 2)), 0.05)), 0.0)
    col = s.mix("MULTIPLY", col, srgb("#7C8476"), s.math("MINIMUM", s.math("ADD", seam, under), 1.0))
    col = s.mix("MIX", col, srgb("#59614F"), s.math("MULTIPLY", stitches, 0.8))
    weave = s.nt.nodes.new("ShaderNodeTexWave")
    weave.inputs["Scale"].default_value = 1100.0
    weave.bands_direction = "DIAGONAL"
    s.L(pos, weave.inputs["Vector"])
    fine = s.noise(3000.0, 2, 0.5, pos)
    h = s.math("ADD", s.math("MULTIPLY", weave.outputs["Fac"], 0.25), s.math("MULTIPLY", fine, 0.2))
    h = s.math("SUBTRACT", h, s.math("MULTIPLY", seam, 1.5))
    h = s.math("ADD", h, s.math("MULTIPLY", stitches, 0.8))
    h = s.math("SUBTRACT", h, s.math("MULTIPLY", under, 1.0))
    s.finish(col, h, s.value(0.10), 0.0003)
    return mat, s


skin_mat, skin_nt = skin_material()
cloth_mat, cloth_nt = cloth_material()
# masks on the level-3 skin
me = high.data
P = co_of(me)
N = np.empty(len(me.vertices) * 3)
me.vertices.foreach_get("normal", N)
N = N.reshape(-1, 3)
for k, v in fp_masks.compute(P, N, J).items():
    a = me.attributes.new(k, "FLOAT", "POINT")
    a.data.foreach_set("value", v)
high.data.materials.clear()
high.data.materials.append(skin_mat)
for o in hi_sleeves.values():
    o.data.materials.clear()
    o.data.materials.append(cloth_mat)
    sub = o.modifiers.new("sub", "SUBSURF")
    sub.levels = sub.render_levels = 2
for o in (high,):
    o.parent = None
    o.matrix_world = Matrix.Identity(4)


# ------------------------------------------------------------------ 4. bake

def cycles():
    scene.render.engine = "CYCLES"
    scene.cycles.device = "GPU"
    try:
        pr = bpy.context.preferences.addons["cycles"].preferences
        pr.compute_device_type = "METAL"
        pr.get_devices()
        for dv in pr.devices:
            dv.use = True
    except Exception:
        scene.cycles.device = "CPU"
    scene.cycles.samples = 16
    scene.render.bake.margin = 12


def new_image(name, colour):
    img = bpy.data.images.new(name, SIZE, SIZE, alpha=False, float_buffer=True)
    img.colorspace_settings.name = "Non-Color"
    return img


cycles()
bake_mat = bpy.data.materials.new("FP_bake_target")
bake_mat.use_nodes = True
bake_low.data.materials.clear()
bake_low.data.materials.append(bake_mat)
img_node = bake_mat.node_tree.nodes.new("ShaderNodeTexImage")
bake_mat.node_tree.nodes.active = img_node
results = {}
# which atlas pixels belong to the sleeves: skin and cloth are baked separately (the cuff's lining sits a few mm
# over the wrist skin, too close for one selected-to-active bake to keep them apart)
nt0 = bake_mat.node_tree
em = nt0.nodes.new("ShaderNodeEmission")
at = nt0.nodes.new("ShaderNodeAttribute")
at.attribute_name = "hl_sleeve"
nt0.links.new(at.outputs["Fac"], em.inputs["Color"])
nt0.links.new(em.outputs[0], nt0.nodes["Material Output"].inputs[0])
img = new_image("bake_mask", "M")
img_node.image = img
select([bake_low], bake_low)
bpy.ops.object.bake(type="EMIT", margin=12)
SLEEVE = np.array(img.pixels[:], dtype=np.float32).reshape(SIZE, SIZE, 4)[..., :1] > 0.5
nt0.nodes.remove(em)
nt0.nodes.remove(at)
for kind in ("A", "NORMAL", "S"):
    for nt in (skin_nt, cloth_nt):
        nt.mode(kind)
    parts = []
    for srcs in ([high], [hi_sleeves["L"], hi_sleeves["R"]]):
        img = new_image(f"bake_{kind}", kind)
        img_node.image = img
        select(srcs + [bake_low], bake_low)
        kw = dict(use_selected_to_active=True, cage_extrusion=0.0025, max_ray_distance=0.008, margin=12)
        if kind == "NORMAL":
            bpy.ops.object.bake(type="NORMAL", normal_space="TANGENT", **kw)
        else:
            bpy.ops.object.bake(type="EMIT", **kw)
        parts.append(np.array(img.pixels[:], dtype=np.float32).reshape(SIZE, SIZE, 4))
    results[kind] = np.where(SLEEVE, parts[1], parts[0])
    print(f"[fp_skin] baked {kind}")

# ambient occlusion on the posed game mesh, round the torch it always holds (the barrel shadows the palm and the
# fingers' insides; fingers shadow each other)
torch_bm = bmesh.new()
prof = sorted(TD.PROFILE)
rings = []
for y, r in prof:
    rings.append([torch_bm.verts.new((r * math.cos(2 * math.pi * i / 32), y, r * math.sin(2 * math.pi * i / 32)))
                  for i in range(32)])
for r0, r1 in zip(rings, rings[1:]):
    for i in range(32):
        torch_bm.faces.new((r0[i], r0[(i + 1) % 32], r1[(i + 1) % 32], r1[i]))
tme = bpy.data.meshes.new("ao_torch")
torch_bm.to_mesh(tme)
torch = bpy.data.objects.new("ao_torch", tme)
scene.collection.objects.link(torch)
a, c, up = Vector(G["axis"]), Vector(G["centre"]), Vector(G["up"])
x = (-a).cross(up)
M = Matrix(((x[0], -a[0], up[0]), (x[1], -a[1], up[1]), (x[2], -a[2], up[2]))).to_4x4()
M.translation = c
torch.matrix_world = M
for o in [high, hi_sleeves["L"], hi_sleeves["R"], bake_low]:
    o.hide_render = True
ao_mat = bpy.data.materials.new("FP_ao_target")
ao_mat.use_nodes = True
ao_node = ao_mat.node_tree.nodes.new("ShaderNodeTexImage")
ao_mat.node_tree.nodes.active = ao_node
game.data.materials.clear()
game.data.materials.append(ao_mat)
ao_img = new_image("bake_AO", "AO")
ao_node.image = ao_img
scene.world = scene.world or bpy.data.worlds.new("w")
scene.world.light_settings.distance = 0.025
scene.cycles.samples = 64
select([game], game)
bpy.ops.object.bake(type="AO", margin=12)
AO = np.array(ao_img.pixels[:], dtype=np.float32).reshape(SIZE, SIZE, 4)[..., 0]
bpy.data.objects.remove(torch)
print("[fp_skin] baked AO")

# ------------------------------------------------------------------ 5. compose and save
# soften the AO a little (it was baked on a 15k mesh) and keep it from crushing the palm to black
k = np.array([1, 4, 6, 4, 1], dtype=np.float32) / 16
for ax in (0, 1):
    AO = np.apply_along_axis(lambda r: np.convolve(r, k, mode="same"), ax, AO)
alb = results["A"][..., :3] * (0.5 + 0.5 * np.clip(AO, 0, 1)[..., None])


def to_srgb(x):
    x = np.clip(x, 0, 1)
    return np.where(x <= 0.0031308, x * 12.92, 1.055 * np.power(x, 1 / 2.4) - 0.055)


def save(name, rgba, srgb_out):
    img = bpy.data.images.new(name, SIZE, SIZE, alpha=True)
    img.colorspace_settings.name = "sRGB" if srgb_out else "Non-Color"
    img.pixels = rgba.astype(np.float32).ravel()
    img.filepath_raw = str(TEX / f"{name}.png")
    img.file_format = "PNG"
    img.save()
    return img


A_img = save("T_FPArms_A", np.dstack([to_srgb(alb), np.ones((SIZE, SIZE))]), True)
N_img = save("T_FPArms_N", np.dstack([results["NORMAL"][..., :3], np.ones((SIZE, SIZE))]), False)
sm = np.clip(results["S"][..., 0], 0, 1)
MS_img = save("T_FPArms_MS", np.dstack([np.zeros((SIZE, SIZE)), np.zeros((SIZE, SIZE)), np.zeros((SIZE, SIZE)), sm]),
              False)
print(f"[fp_skin] textures -> {TEX}")

# the game material: what Unity's M_FPArms gets (albedo, normal, metallic/smoothness)
mat = bpy.data.materials.new("M_FPArms")
mat.use_nodes = True
nt = mat.node_tree
b = nt.nodes["Principled BSDF"]
for img, hook in ((A_img, "A"), (N_img, "N"), (MS_img, "MS")):
    img.filepath = str(TEX / f"{img.name}.png")
    img.source = "FILE"
    img.reload()
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = img
    if hook == "A":
        nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
    elif hook == "N":
        img.colorspace_settings.name = "Non-Color"
        nm = nt.nodes.new("ShaderNodeNormalMap")
        nt.links.new(t.outputs["Color"], nm.inputs["Color"])
        nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    else:
        img.colorspace_settings.name = "Non-Color"
        img.alpha_mode = "CHANNEL_PACKED"
        inv = nt.nodes.new("ShaderNodeMath")
        inv.operation = "SUBTRACT"
        inv.inputs[0].default_value = 1.0
        nt.links.new(t.outputs["Alpha"], inv.inputs[1])
        nt.links.new(inv.outputs[0], b.inputs["Roughness"])
b.inputs["Subsurface Weight"].default_value = 0.0
game.data.materials.clear()
game.data.materials.append(mat)
mod = game.modifiers.new("Armature", "ARMATURE")
mod.object = rig
game.parent = rig
for o in [bake_low, high] + list(hi_sleeves.values()):
    bpy.data.objects.remove(o)
for img in [i for i in bpy.data.images if i.name.startswith("bake_")]:
    bpy.data.images.remove(img)
tris = sum(len(p.vertices) - 2 for p in game.data.polygons)
print(f"[fp_skin] SK_FPArms_LOD0: {tris} triangles, {len(game.data.vertices)} vertices")
bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
print(f"[fp_skin] -> {OUT}")
