"""The Warden, stage 3: procedural materials (own work) on the *_high meshes; game_bake.py bakes them to atlases.

  M_WardenSkin   : a lived-in skin tone with redness at the nose, ears, cheeks and knuckles, a five o'clock shadow,
                   brows, lips, cropped dark hair (masks come from per-vertex attributes written by game_mesh.py)
  M_WardenEye    : sclera, brown iris, pupil
  M_WardenCloth  : dark grey-green poly-cotton twill, faded on the edges, grime at the knees, hems and cuffs;
                   seams, a zip placket, chest pockets, a clip-on ID card, a thigh pocket (masks from attributes)
  M_WardenBoot   : scuffed black leather with a rubber sole, laces across the instep

    blender -b blender/warden/warden_game.blend -P blender/scripts/warden/materials.py -- --out blender/warden/warden_game.blend
"""
import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
import common as C  # noqa: E402

OUT = Path(C.arg("--out"))


def srgb(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return tuple((x / 12.92) if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


class M:
    def __init__(self, name):
        self.m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        self.m.use_nodes = True
        self.nt = self.m.node_tree
        self.nt.nodes.clear()
        self.b = self.nt.nodes.new("ShaderNodeBsdfPrincipled")
        out = self.nt.nodes.new("ShaderNodeOutputMaterial")
        self.L(self.b.outputs[0], out.inputs[0])
        self.co = self.attr("hl_orig", "Vector")        # base-mesh coordinates: textures stay put under any pose

    def L(self, a, b):
        self.nt.links.new(a, b)

    def attr(self, name, out="Fac"):
        n = self.nt.nodes.new("ShaderNodeAttribute")
        n.attribute_name = name
        return n.outputs[out]

    def noise(self, scale, detail=6, rough=0.6, coord=None, out="Fac"):
        n = self.nt.nodes.new("ShaderNodeTexNoise")
        n.inputs["Scale"].default_value = scale
        n.inputs["Detail"].default_value = detail
        n.inputs["Roughness"].default_value = rough
        self.L(coord or self.co, n.inputs["Vector"])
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

    def mix(self, mode, a, b, f=1.0):
        n = self.nt.nodes.new("ShaderNodeMix")
        n.data_type = "RGBA"
        n.blend_type = mode
        if isinstance(f, float):
            n.inputs["Factor"].default_value = f
        else:
            self.L(f, n.inputs["Factor"])
        if isinstance(a, tuple):
            n.inputs[6].default_value = (*a, 1)
        else:
            self.L(a, n.inputs[6])
        if isinstance(b, tuple):
            n.inputs[7].default_value = (*b, 1)
        else:
            self.L(b, n.inputs[7])
        return n.outputs[2]

    def math(self, op, a, b=None):
        n = self.nt.nodes.new("ShaderNodeMath")
        n.operation = op
        for i, x in enumerate((a, b)):
            if x is None:
                continue
            if isinstance(x, (int, float)):
                n.inputs[i].default_value = x
            else:
                self.L(x, n.inputs[i])
        return n.outputs[0]

    def bump(self, h, strength, dist, normal=None):
        bp = self.nt.nodes.new("ShaderNodeBump")
        bp.inputs["Strength"].default_value = strength
        bp.inputs["Distance"].default_value = dist
        self.L(h, bp.inputs["Height"])
        if normal is not None:
            self.L(normal, bp.inputs["Normal"])
        return bp.outputs["Normal"]


PAL = {   # per character (common.CHAR): skin, redness, lips, hair, brows, beard, iris, cloth
    "warden": dict(skin=("#B98A70", "#C29479", "#AD7F66"), red=("#B4705E", 0.55), lips=("#9E5F55", 0.7),
                   hair=("#1B1410", "#2E2219", "#4A3A2E"), brow=("#3B2B22", "#1E1612"), beard=("#3A2E28", "#9D8A80"),
                   iris=("#3E2A1C", "#5B4330", "#2A1E16"), cloth=("#2B302A", "#323830", "#2C312A"), cloth_fade="#475044",
                   freck=0.25),
    "wardenF": dict(skin=("#8A5A41", "#966349", "#7C5039"), red=("#9A4A3A", 0.6), patch=0.45, under_eye="#6A4A3E",
                    under_eye_k=0.6, lips=("#6B3A33", 0.8),
                    hair=("#0E0A08", "#18110D", "#2A1F18"), brow=("#1A120E", "#0E0A08"), beard=("#3A2E28", "#9D8A80"),
                    iris=("#2A1A10", "#3D2818", "#1C130C"), cloth=("#1D2230", "#232A3A", "#1C212D"), cloth_fade="#39415A",
                    freck=0.2, pore_k=0.4),
    "wardenB": dict(skin=("#C9A18A", "#D2AA93", "#BB937C"), red=("#C0705F", 0.75), lips=("#A3655B", 0.55),
                    hair=("#5E5A57", "#8E8984", "#C4BFB8"), brow=("#6A645F", "#3E3A37"), beard=("#4E4A47", "#9C968F"),
                    iris=("#4C6270", "#6A8090", "#33424C"), cloth=("#35312C", "#3C3732", "#322E2A"), cloth_fade="#56504A",
                    freck=0.45),
}[C.CHAR]


def skin():
    s = M("M_WardenSkin")
    tone = s.ramp(s.noise(5.0, 6), [(0.35, srgb(PAL["skin"][0])), (0.5, srgb(PAL["skin"][1])), (0.68, srgb(PAL["skin"][2]))])
    # blotchy redness: cheeks, nose, ears, knuckles (attribute) plus fine mottling
    red = s.attr("hl_red")
    col = s.mix("MIX", tone, srgb(PAL["red"][0]), s.math("MULTIPLY", red, PAL["red"][1]))
    mott = s.ramp(s.noise(28.0, 4), [(0.4, (1, 1, 1)), (0.7, srgb("#E7C9BB"))])
    col = s.mix("MULTIPLY", col, mott, 0.35)
    # broad unevenness (no skin is one flat tone): darker and warmer patches a few cm across
    patch = s.ramp(s.noise(11.0, 5, 0.65), [(0.35, srgb("#C9A898")), (0.5, (1, 1, 1)), (0.68, srgb("#F2E2DA"))])
    col = s.mix("MULTIPLY", col, patch, PAL.get("patch", 0.25))
    # under the eyes and the eyelids a little darker/cooler
    col = s.mix("MULTIPLY", col, srgb(PAL.get("under_eye", "#9A7A70")), s.math("MULTIPLY", s.attr("hl_socket"),
                                                                              PAL.get("under_eye_k", 0.35)))
    freck = s.ramp(s.noise(160.0, 2, 0.5), [(0.68, (1, 1, 1)), (0.76, srgb("#A87A62"))])
    col = s.mix("MULTIPLY", col, freck, PAL["freck"])
    # lips
    col = s.mix("MIX", col, srgb(PAL["lips"][0]), s.math("MULTIPLY", s.attr("hl_lips"), PAL["lips"][1]))
    beard = s.attr("hl_beard")
    if C.CH["beard"] == "full":
        # a short grey beard: strands (fine stretched noise), dark roots showing at the thin edges
        strands = s.ramp(s.noise(600.0, 2, 0.6), [(0.42, srgb(PAL["beard"][0])), (0.58, srgb(PAL["beard"][1]))])
        strands = s.mix("MIX", strands, srgb("#77716B"), 0.35)                 # salt-and-pepper reads grey at 1 m
        # density, not opacity: where the mask thins, fewer hairs (a gradient of stubble), skin shows through
        dots = s.noise(900.0, 1, 0.5)
        dens = s.math("SUBTRACT", s.math("MULTIPLY", beard, 1.2), s.math("MULTIPLY", dots, 0.45))
        edge = s.ramp(dens, [(0.0, (0, 0, 0)), (0.45, (0.72, 0.72, 0.72)), (0.8, (0.82, 0.82, 0.82))])
        col = s.mix("MIX", col, strands, edge)
    else:
        # stubble: dark dots in the beard area
        dots = s.ramp(s.noise(900.0, 1, 0.5), [(0.45, (1, 1, 1)), (0.6, srgb(PAL["beard"][0]))])
        col = s.mix("MULTIPLY", col, s.mix("MIX", srgb(PAL["beard"][1]), dots, 0.6), s.math("MULTIPLY", beard, 0.4))
    # age lines darken a touch in their creases
    col = s.mix("MULTIPLY", col, srgb("#8C6A5C"), s.math("MULTIPLY", s.attr("hl_wrinkle"), 0.18))
    # brows
    bro = s.ramp(s.noise(600.0, 2, 0.6), [(0.3, srgb(PAL["brow"][0])), (0.7, srgb(PAL["brow"][1]))])
    col = s.mix("MIX", col, bro, s.math("MULTIPLY", s.math("MULTIPLY", s.attr("hl_brow"), s.noise(60.0, 3, 0.5)), 1.3))
    # eye sockets a touch darker, the lash line dark
    col = s.mix("MULTIPLY", col, srgb("#8A6458"), s.math("MULTIPLY", s.attr("hl_socket"), 0.6))
    # hair: cropped dark brown; strands run back over the skull; the edge thins into stubble
    hw = s.attr("hl_hair")
    hcol = s.ramp(s.noise(380.0, 3, 0.7), [(0.3, srgb(PAL["hair"][0])), (0.55, srgb(PAL["hair"][1])), (0.75, srgb(PAL["hair"][2]))])
    # a feathered hairline: the coverage breaks up into short hairs and stubble before it reaches the skin
    feather = s.math("MULTIPLY", hw, s.math("ADD", 0.55, s.math("MULTIPLY", s.noise(260.0, 2, 0.5), 0.9)))
    feather = s.math("MULTIPLY", feather, s.math("SUBTRACT", 1.0, s.math("MULTIPLY", s.attr("hl_thin"), 0.55)))
    edge = s.ramp(feather, [(0.1, (0, 0, 0)), (0.5, (0.55, 0.55, 0.55)), (0.9, (0.9, 0.9, 0.9))])   # a little scalp shows
    col = s.mix("MIX", col, hcol, edge)
    s.L(col, s.b.inputs["Base Color"])
    rough = s.mix("MIX", (0.42, 0.42, 0.42), (0.58, 0.58, 0.58), s.noise(40.0, 3, 0.6))      # oilier T-zone, drier patches
    s.L(s.mix("MIX", rough, (0.75, 0.75, 0.75), hw), s.b.inputs["Roughness"])
    (s.b.inputs.get("Subsurface Weight") or s.b.inputs["Subsurface"]).default_value = 0.15
    pores = s.nt.nodes.new("ShaderNodeTexVoronoi")
    pores.inputs["Scale"].default_value = 900
    s.L(s.co, pores.inputs["Vector"])
    hair_h = s.math("MULTIPLY", s.noise(700.0, 2, 0.5, out="Fac"), hw)
    h = s.math("ADD", s.math("MULTIPLY", pores.outputs["Distance"], 0.3), hair_h)
    h = s.math("SUBTRACT", h, s.math("MULTIPLY", s.attr("hl_wrinkle"), 0.8))
    if C.CH["beard"] == "full":
        h = s.math("ADD", h, s.math("MULTIPLY", s.noise(700.0, 2, 0.8), s.math("MULTIPLY", beard, 1.4)))
    s.L(s.bump(h, PAL.get("pore_k", 0.25), 0.0008), s.b.inputs["Normal"])
    return s.m


def eye():
    s = M("M_WardenEye")
    # the eye mesh faces -Y; iris/pupil from the distance to the eye's own front axis
    sep = s.nt.nodes.new("ShaderNodeSeparateXYZ")
    s.L(s.attr("hl_eyeuv", "Vector"), sep.inputs[0])
    r = s.math("SQRT", s.math("ADD", s.math("POWER", sep.outputs["X"], 2.0), s.math("POWER", sep.outputs["Y"], 2.0)))
    col = s.ramp(r, [(0.0, srgb("#080605")), (0.16, srgb("#0B0806")), (0.19, srgb(PAL["iris"][0])), (0.36, srgb(PAL["iris"][1])),
                     (0.42, srgb(PAL["iris"][2])), (0.47, srgb("#C9BBAE")), (1.0, srgb("#B59C92"))])
    s.L(col, s.b.inputs["Base Color"])
    s.b.inputs["Roughness"].default_value = 0.08
    return s.m


def cloth():
    s = M("M_WardenCloth")
    base = s.ramp(s.noise(4.0, 6), [(0.3, srgb(PAL["cloth"][0])), (0.55, srgb(PAL["cloth"][1])), (0.75, srgb(PAL["cloth"][2]))])
    trouser = s.attr("hl_trouser")
    col = s.mix("MULTIPLY", base, srgb("#E6E8E2"), s.math("MULTIPLY", trouser, 1.0))   # trousers a shade darker
    # fade: washed lighter on raised folds and edges (pointiness), and at the knees/elbows
    pt = s.nt.nodes.new("ShaderNodeNewGeometry").outputs["Pointiness"]
    fade = s.ramp(pt, [(0.5, (0, 0, 0)), (0.56, (1, 1, 1))])
    col = s.mix("MIX", col, srgb(PAL["cloth_fade"]), s.math("MULTIPLY", fade, 0.15))
    wear = s.attr("hl_wear")
    col = s.mix("MIX", col, srgb(PAL["cloth_fade"]), s.math("MULTIPLY", wear, 0.3))
    # grime: rising from the trouser hems, at the cuffs and the collar (attribute), blotchy
    grime = s.math("MULTIPLY", s.attr("hl_grime"), s.noise(6.0, 6, 0.65))
    col = s.mix("MIX", col, srgb("#3B3027"), s.math("MULTIPLY", grime, 0.9))
    stains = s.ramp(s.noise(1.6, 4), [(0.62, (1, 1, 1)), (0.72, srgb("#C9BFA9"))])
    col = s.mix("MULTIPLY", col, stains, 0.5)
    # seams and stitching
    seam = s.attr("hl_seam")
    col = s.mix("MULTIPLY", col, srgb("#7C8476"), seam)
    stitch = s.attr("hl_stitch")
    col = s.mix("MIX", col, srgb("#565E50"), s.math("MULTIPLY", stitch, 0.8))
    # zip: dark plastic teeth down the front placket
    zipm = s.attr("hl_zip")
    teeth = s.nt.nodes.new("ShaderNodeTexWave")
    teeth.wave_type = "BANDS"
    teeth.bands_direction = "Z"
    teeth.inputs["Scale"].default_value = 70
    s.L(s.co, teeth.inputs["Vector"])
    col = s.mix("MIX", col, s.ramp(teeth.outputs["Fac"], [(0.4, srgb("#151515")), (0.6, srgb("#2B2B2A"))]), zipm)
    # ID card: white laminate with a photo block and a coloured band
    card = s.attr("hl_card")
    cu = s.nt.nodes.new("ShaderNodeSeparateXYZ")
    s.L(s.attr("hl_carduv", "Vector"), cu.inputs[0])
    band = s.ramp(cu.outputs["Y"], [(0.0, srgb("#D9D6CF")), (0.78, srgb("#D9D6CF")), (0.8, srgb("#2D5C7A")), (1.0, srgb("#2D5C7A"))])
    photo = s.math("MULTIPLY", s.math("LESS_THAN", cu.outputs["X"], 0.42), s.math("MULTIPLY", s.math("GREATER_THAN", cu.outputs["Y"], 0.3), s.math("LESS_THAN", cu.outputs["Y"], 0.72)))
    cardcol = s.mix("MIX", band, srgb("#6F625A"), photo)
    lines = s.math("MULTIPLY", s.math("GREATER_THAN", cu.outputs["X"], 0.5), s.math("MULTIPLY", s.math("GREATER_THAN", cu.outputs["Y"], 0.35), s.math("LESS_THAN", cu.outputs["Y"], 0.65)))
    stripes = s.nt.nodes.new("ShaderNodeTexWave")
    stripes.wave_type = "BANDS"
    stripes.bands_direction = "Y"
    stripes.inputs["Scale"].default_value = 6
    s.L(s.attr("hl_carduv", "Vector"), stripes.inputs["Vector"])
    txt = s.math("MULTIPLY", lines, s.math("GREATER_THAN", stripes.outputs["Fac"], 0.75))
    cardcol = s.mix("MIX", cardcol, srgb("#3A3A3A"), txt)
    col = s.mix("MIX", col, cardcol, card)
    s.L(col, s.b.inputs["Base Color"])
    s.L(s.mix("MIX", (0.88, 0.88, 0.88), (0.3, 0.3, 0.3), card), s.b.inputs["Roughness"])
    (s.b.inputs.get("Sheen Weight") or s.b.inputs["Sheen"]).default_value = 0.1
    # twill weave + seam ridges + pocket edges for the normal bake
    weave = s.nt.nodes.new("ShaderNodeTexWave")
    weave.inputs["Scale"].default_value = 350
    weave.bands_direction = "DIAGONAL"
    s.L(s.co, weave.inputs["Vector"])
    h = s.math("ADD", s.math("MULTIPLY", weave.outputs["Fac"], 0.15), s.math("MULTIPLY", s.attr("hl_ridge"), 1.0))
    s.L(s.bump(h, 0.6, 0.002), s.b.inputs["Normal"])
    return s.m


def boot():
    s = M("M_WardenBoot")
    leather = s.ramp(s.noise(12.0, 6), [(0.35, srgb("#151311")), (0.6, srgb("#1E1B18"))])
    pt = s.nt.nodes.new("ShaderNodeNewGeometry").outputs["Pointiness"]
    scuff = s.math("MULTIPLY", s.ramp(pt, [(0.5, (0, 0, 0)), (0.58, (1, 1, 1))]), s.noise(30.0, 4))
    col = s.mix("MIX", leather, srgb("#4A4038"), s.math("MULTIPLY", scuff, 1.2))
    sole = s.attr("hl_sole")
    col = s.mix("MIX", col, srgb("#0E0E0E"), sole)
    laces = s.attr("hl_laces")
    col = s.mix("MIX", col, srgb("#0A0A0A"), laces)
    dust = s.math("MULTIPLY", s.attr("hl_grime"), s.noise(8.0, 5))
    col = s.mix("MIX", col, srgb("#5A5048"), s.math("MULTIPLY", dust, 0.8))
    s.L(col, s.b.inputs["Base Color"])
    s.L(s.mix("MIX", (0.42, 0.42, 0.42), (0.85, 0.85, 0.85), sole), s.b.inputs["Roughness"])
    grain = s.nt.nodes.new("ShaderNodeTexVoronoi")
    grain.inputs["Scale"].default_value = 600
    s.L(s.co, grain.inputs["Vector"])
    h = s.math("ADD", s.math("MULTIPLY", grain.outputs["Distance"], 0.2), s.attr("hl_ridge"))
    s.L(s.bump(h, 0.5, 0.002), s.b.inputs["Normal"])
    return s.m


def assign(obj, mat):
    obj.data.materials.clear()
    obj.data.materials.append(mat)


def main():
    mats = {"skin": skin(), "eye": eye(), "cloth": cloth(), "boot": boot()}
    for o in bpy.data.objects:
        kind = o.get("hl_mat")
        if o.type == "MESH" and kind in mats:
            assign(o, mats[kind])
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
    print(f"[warden/materials] -> {OUT}")


if __name__ == "__main__":
    main()
