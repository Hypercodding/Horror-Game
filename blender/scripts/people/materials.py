"""A person, step 2: procedural materials (own work) on the *_high bake sources; game_bake.py bakes them to atlases.

Skin (the face pass): three-tone base with broad patches, redness, mottling, freckles, age spots, thread veins, the eye
sockets and lids (lash line, lid crease, the pink inner corner), lips with a darker line and vertical furrows,
stubble or a moustache by density, age lines that darken and cut the normal, fine pores and micro-relief, brows as
strands; tights on the visible legs. Every look's colours come from data/people. Eyes: an iris of radial fibres with a
darker limbal ring and a lighter collarette, a sclera warm at the corners with faint veins, wet (smooth).
Clothes: knit (stitches, cables, ribbing, pilling), melton wool, serge, shirting (plain or check), knitted tie,
PVC, quilted nylon with a small floral print, tweed (herringbone with flecks), flannel, twill; leather shoes and
boots, felt slippers; brass, gilt and chrome; plastic curlers under a hair net. Each material also exposes
`hl_metallic` (a value the bake reads through the emission) so the MS map carries metal.

    blender -b blender/people/<tag>/person_game.blend -P blender/scripts/people/materials.py -- --out blender/people/<tag>/person_game.blend
"""
import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
import pcommon as P  # noqa: E402
import common as C  # noqa: E402

OUT = Path(C.arg("--out"))
srgb = P.srgb


class M:
    def __init__(self, name):
        self.m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        self.m.use_nodes = True
        self.nt = self.m.node_tree
        self.nt.nodes.clear()
        self.b = self.nt.nodes.new("ShaderNodeBsdfPrincipled")
        out = self.nt.nodes.new("ShaderNodeOutputMaterial")
        self.L(self.b.outputs[0], out.inputs[0])
        self.co = self.attr("hl_orig", "Vector")
        self.metal = self.value(0.0, "hl_metallic")

    def L(self, a, b):
        self.nt.links.new(a, b)

    def value(self, v, name=None):
        n = self.nt.nodes.new("ShaderNodeValue")
        n.outputs[0].default_value = v
        if name:
            n.name = n.label = name
        return n.outputs[0]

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

    def voronoi(self, scale, coord=None, out="Distance", feature="F1", rand=1.0):
        n = self.nt.nodes.new("ShaderNodeTexVoronoi")
        n.feature = feature
        n.inputs["Scale"].default_value = scale
        n.inputs["Randomness"].default_value = rand
        self.L(coord or self.co, n.inputs["Vector"])
        return n.outputs[out]

    def wave(self, scale, direction="X", kind="BANDS", profile="SIN", coord=None, distortion=0.0, out="Fac"):
        n = self.nt.nodes.new("ShaderNodeTexWave")
        n.wave_type = kind
        if kind == "BANDS":
            n.bands_direction = direction
        else:
            n.rings_direction = direction if direction in ("X", "Y", "Z", "SPHERICAL") else "X"
        n.wave_profile = profile
        n.inputs["Scale"].default_value = scale
        n.inputs["Distortion"].default_value = distortion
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
        if isinstance(f, (int, float)):
            n.inputs["Factor"].default_value = f
        else:
            self.L(f, n.inputs["Factor"])
        for idx, x in ((6, a), (7, b)):
            if isinstance(x, tuple):
                n.inputs[idx].default_value = (*x, 1)
            else:
                self.L(x, n.inputs[idx])
        return n.outputs[2]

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

    def mul(self, a, b):
        return self.math("MULTIPLY", a, b)

    def add(self, a, b):
        return self.math("ADD", a, b)

    def sep(self, v):
        n = self.nt.nodes.new("ShaderNodeSeparateXYZ")
        self.L(v, n.inputs[0])
        return n.outputs["X"], n.outputs["Y"], n.outputs["Z"]

    def vec(self, op, a, b=None, scale=None):
        n = self.nt.nodes.new("ShaderNodeVectorMath")
        n.operation = op
        self.L(a, n.inputs[0])
        if b is not None:
            if isinstance(b, tuple):
                n.inputs[1].default_value = b
            else:
                self.L(b, n.inputs[1])
        if scale is not None:
            n.inputs["Scale"].default_value = scale
        return n.outputs[0]

    def combine(self, x, y, z):
        n = self.nt.nodes.new("ShaderNodeCombineXYZ")
        for i, v in enumerate((x, y, z)):
            if isinstance(v, (int, float)):
                n.inputs[i].default_value = v
            else:
                self.L(v, n.inputs[i])
        return n.outputs[0]

    def bump(self, h, strength, dist, normal=None):
        bp = self.nt.nodes.new("ShaderNodeBump")
        bp.inputs["Strength"].default_value = strength
        bp.inputs["Distance"].default_value = dist
        self.L(h, bp.inputs["Height"])
        if normal is not None:
            self.L(normal, bp.inputs["Normal"])
        return bp.outputs["Normal"]

    def rough(self, v):
        if isinstance(v, (int, float)):
            self.b.inputs["Roughness"].default_value = v
        else:
            self.L(v, self.b.inputs["Roughness"])

    def gray(self, v):
        return (v, v, v)


def tint(key, default):
    t = P.SKIN.get(key)
    return (t[0], float(t[1])) if t else default


# ---------------------------------------------------------------- skin
def skin():
    """Round 2: skin that is never one flat colour - three tones at three scales, the colour zones of a real face
    (sallow forehead, red cheeks/nose/ears, a grey ring round the mouth, a blue-grey shaved beard area, a paler
    jaw underside), melanin blotches and fine capillary speckle; roughness 0.5-0.75 (no plastic sheen: URP reads it
    as smoothness 0.25-0.5), oilier only on the T-zone; pores, crosshatch micro-lines and age lines in the normal."""
    s = M(f"M_{P.TAG}_Skin")
    tone = P.SKIN["tone"]
    col = s.ramp(s.noise(5.0, 6), [(0.30, srgb(tone[0])), (0.5, srgb(tone[1])), (0.72, srgb(tone[2]))])
    patch = s.ramp(s.noise(11.0, 5, 0.65), [(0.32, srgb("#C29C8C")), (0.5, (1, 1, 1)), (0.70, srgb("#F6E8E0"))])
    col = s.mix("MULTIPLY", col, patch, 0.45)
    blot = s.ramp(s.noise(70.0, 4, 0.6), [(0.42, (1, 1, 1)), (0.68, srgb("#D8B8A4"))])          # melanin, 1-2 cm
    col = s.mix("MULTIPLY", col, blot, 0.4)
    # zones
    col = s.mix("MIX", col, s.mix("MULTIPLY", col, srgb("#F2E2B8"), 1.0), s.mul(s.attr("hl_fore"), 0.35))
    col = s.mix("MULTIPLY", col, srgb("#C8B4AA"), s.mul(s.attr("hl_perioral"), 0.45))
    col = s.mix("MIX", col, s.mix("SCREEN", col, srgb("#3A3030"), 1.0), s.mul(s.attr("hl_under"), 0.35))
    col = s.mix("MULTIPLY", col, srgb("#B8BCC4"), s.mul(s.attr("hl_shave"), 0.55))
    red_c, red_k = tint("redness", ("#B4705E", 0.5))
    red = s.attr("hl_red")
    redn = s.mul(red, s.math("ADD", 0.55, s.mul(s.noise(18.0, 4), 0.9)))
    col = s.mix("MIX", col, srgb(red_c), s.math("MINIMUM", s.mul(redn, red_k * 1.25), 0.85))
    mott = s.ramp(s.noise(30.0, 4), [(0.38, (1, 1, 1)), (0.72, srgb("#E4C4B4"))])
    col = s.mix("MULTIPLY", col, mott, 0.45)
    speck = s.ramp(s.noise(420.0, 2, 0.5), [(0.62, (1, 1, 1)), (0.74, srgb("#E2A898"))])   # capillary speckle
    col = s.mix("MULTIPLY", col, speck, 0.35)
    ue_c, ue_k = tint("under_eye", ("#8E6E66", 0.4))
    col = s.mix("MULTIPLY", col, srgb(ue_c), s.mul(s.attr("hl_socket"), ue_k * 1.2))
    # freckles, age spots (irregular brown blotches), thread veins (fine red lines over the cheeks and nose)
    f = float(P.SKIN.get("freckles", 0.0))
    if f > 0:
        freck = s.ramp(s.noise(160.0, 2, 0.5), [(0.64, (1, 1, 1)), (0.75, srgb("#A87A62"))])
        col = s.mix("MULTIPLY", col, freck, min(1.0, f * 1.3))
    spots = s.attr("hl_spots")
    blot = s.ramp(s.add(s.voronoi(55.0), s.mul(s.noise(90.0, 3), 0.25)), [(0.16, (0, 0, 0)), (0.24, (1, 1, 1))])
    blot = s.mul(s.math("SUBTRACT", 1.0, s.sep(blot)[0]), spots)
    col = s.mix("MIX", col, s.mix("MULTIPLY", col, srgb("#9C7458"), 1.0), s.mul(blot, 0.6))
    veins = s.attr("hl_veins")
    vline = s.ramp(s.voronoi(140.0, feature="DISTANCE_TO_EDGE"), [(0.0, (1, 1, 1)), (0.035, (0, 0, 0))])
    col = s.mix("MIX", col, srgb("#B4564E"), s.mul(s.mul(s.math("SUBTRACT", 1.0, vline), veins), 0.5))
    # lips: colour, a darker line where they meet, vertical furrows, a paler vermilion border
    lip_c, lip_k = tint("lips", ("#9E5F55", 0.6))
    lips = s.attr("hl_lips")
    lipcol = s.mix("MULTIPLY", srgb(lip_c), s.ramp(s.wave(1100.0, "X", distortion=0.6), [(0.3, (0.86, 0.84, 0.84)), (0.7, (1, 1, 1))]), 1.0)
    col = s.mix("MIX", col, lipcol, s.mul(lips, min(1.0, lip_k * 1.15)))
    col = s.mix("MULTIPLY", col, srgb("#5A3430"), s.mul(s.attr("hl_lipline"), 0.85))
    # eyes: lid crease, lash line, the pink wet inner corner. Round 5: the lash line is a soft shadowed band on the
    # measured margin (game_mesh's lid masks), darker skin with a hint of the lashes' roots - round 4 mixed the brow's
    # near-black over a 1.4 mm band: a drawn line (the "mannequin rim"). The lower lid's inner edge is wet and pinker
    col = s.mix("MULTIPLY", col, srgb("#94705F"), s.mul(s.attr("hl_crease"), 0.55))
    brows = P.HAIR.get("brows", ["#3B2B22", "#1E1612"])
    lash = s.attr("hl_lash")
    col = s.mix("MULTIPLY", col, srgb("#7A5A50"), s.mul(lash, 0.6))
    col = s.mix("MIX", col, srgb(brows[1]), s.mul(lash, 0.16))
    wet = s.attr("hl_wet")
    col = s.mix("MIX", col, s.mix("MULTIPLY", srgb("#E0A8A0"), col, 0.35), s.mul(wet, 0.65))
    col = s.mix("MIX", col, srgb("#C47A72"), s.mul(s.attr("hl_caruncle"), 0.85))
    # round 5: tiredness under the eyes (skin.tired: a darker, cooler crescent over the tear trough), moles
    col = s.mix("MULTIPLY", col, srgb("#A08890"), s.mul(s.attr("hl_tired"), 0.55))
    col = s.mix("MIX", col, srgb("#5E3E30"), s.math("MINIMUM", s.mul(s.attr("hl_mole"), 1.0), 0.9))
    # stubble: dark dots by density; a moustache as fine strands
    beard = s.attr("hl_beard")
    sc = P.SKIN.get("stubble_colour", ["#3A2E28", "#9D8A80"])
    dots = s.ramp(s.noise(900.0, 1, 0.5), [(0.45, (1, 1, 1)), (0.6, srgb(sc[0]))])
    col = s.mix("MULTIPLY", col, s.mix("MIX", srgb(sc[1]), dots, 0.6), s.mul(beard, 0.45))
    mou = s.attr("hl_moustache")
    hc = P.HAIR["colour"]
    # round 3: grey-black under the cards with grey flecks (not the grey block of round 2)
    strands = s.ramp(s.noise(700.0, 2, 0.6), [(0.45, srgb(hc[0])), (0.68, srgb(hc[1])), (0.8, srgb(hc[2]))])
    dens = s.math("SUBTRACT", s.mul(mou, 1.1), s.mul(s.noise(900.0, 1, 0.5), 0.35))
    col = s.mix("MIX", col, strands, s.ramp(dens, [(0.0, (0, 0, 0)), (0.4, (0.85, 0.85, 0.85)), (0.8, (0.95, 0.95, 0.95))]))
    # age lines darken in their creases
    wr = s.attr("hl_wrinkle")
    col = s.mix("MULTIPLY", col, srgb("#86644F"), s.mul(wr, 0.15))      # round 4: the AO of the sculpted folds does the rest
    # brows: strands that lie outward, broken up (skin shows between hairs)
    bro = s.ramp(s.noise(600.0, 2, 0.6), [(0.3, srgb(brows[0])), (0.7, srgb(brows[1]))])
    bmask = s.mul(s.mul(s.attr("hl_brow"), s.add(0.35, s.mul(s.noise(240.0, 2, 0.5), 0.9))), 1.1)
    col = s.mix("MIX", col, bro, s.math("MINIMUM", bmask, 0.85))
    col = s.mix("MULTIPLY", col, srgb("#8A6458"), s.mul(s.attr("hl_socket"), 0.3))
    # the scalp under the hair shell: hair colour, feathered at the hairline
    hw = s.attr("hl_hair")
    hcol = s.ramp(s.noise(380.0, 3, 0.7), [(0.3, srgb(hc[0])), (0.55, srgb(hc[1])), (0.75, srgb(hc[2]))])
    hcol = s.mix("MIX", hcol, col, {"receding": 0.5, "curlers": 0.25}.get(P.HAIR["style"], 0.0))   # thin old hair: the scalp shows
    feather = s.mul(hw, s.add(0.55, s.mul(s.noise(260.0, 2, 0.5), 0.9)))
    col = s.mix("MIX", col, hcol, s.ramp(feather, [(0.1, (0, 0, 0)), (0.5, (0.55, 0.55, 0.55)), (0.9, (0.9, 0.9, 0.9))]))
    # tights / stockings on the legs: the colour over the skin, a faint knit, sheen
    lw = P.OUTFIT.get("legwear")
    if lw:
        knit = s.ramp(s.wave(900.0, "Z"), [(0.3, (0.92, 0.92, 0.92)), (0.7, (1, 1, 1))])
        col = s.mix("MIX", col, s.mix("MULTIPLY", srgb(lw["colour"]), knit, 1.0), s.attr("hl_legwear"))
    s.L(col, s.b.inputs["Base Color"])
    # roughness: 0.62 +- 0.08 (broken up at 1-3 cm), the T-zone oilier (0.5), lips 0.45, scalp/brows dull
    x, y, z = s.sep(s.co)
    tz = s.math("MULTIPLY", s.ramp(s.math("ABSOLUTE", x), [(0.0, (1, 1, 1)), (0.02, (0.35, 0.35, 0.35))]), s.ramp(z, [(1.49, (0, 0, 0)), (1.53, (1, 1, 1))]))
    tz = s.math("MAXIMUM", s.sep(tz)[0], s.mul(s.attr("hl_fore"), 0.8))
    r = s.math("SUBTRACT", s.add(0.62, s.mul(s.math("SUBTRACT", s.noise(40.0, 3, 0.6), 0.5), 0.16)), s.mul(tz, 0.12))
    r = s.math("SUBTRACT", r, s.mul(lips, 0.17))
    r = s.math("SUBTRACT", r, s.mul(s.attr("hl_wet"), 0.4))                 # round 5: the wet line and the caruncle
    r = s.math("SUBTRACT", r, s.mul(s.attr("hl_caruncle"), 0.3))
    r = s.add(r, s.mul(hw, 0.2))
    r = s.add(r, s.mul(beard, 0.08))
    r = s.add(r, s.mul(s.math("SUBTRACT", s.noise(500.0, 2, 0.5), 0.5), 0.12))           # pore-scale break-up
    if lw:
        r = s.math("SUBTRACT", r, s.mul(s.attr("hl_legwear"), 0.1))
    s.rough(r)
    (s.b.inputs.get("Subsurface Weight") or s.b.inputs["Subsurface"]).default_value = 0.2
    if "Specular IOR Level" in s.b.inputs:
        s.b.inputs["Specular IOR Level"].default_value = 0.4
    # relief: pores (deeper on the nose and cheeks), micro-wrinkle crosshatch, lip furrows, stubble, age lines
    pk = 0.25 + 0.35 * float(P.SKIN.get("pores", 0.5))
    pores = s.voronoi(950.0)
    pores2 = s.voronoi(520.0)
    cross = s.mul(s.add(s.wave(420.0, "DIAGONAL", distortion=2.0), s.wave(380.0, "X", distortion=3.0)), 0.06)
    furrow = s.mul(s.wave(1100.0, "X", distortion=0.6), s.mul(lips, 0.3))
    h = s.add(s.add(s.mul(pores, 0.3), s.mul(pores2, 0.12)), cross)
    h = s.add(h, furrow)
    h = s.add(h, s.mul(s.noise(700.0, 2, 0.5), hw))
    h = s.add(h, s.mul(s.noise(1200.0, 1, 0.5), s.mul(beard, 0.5)))
    h = s.math("SUBTRACT", h, s.mul(wr, 0.35))          # round 4: the folds are sculpted (facedetail.py)
    s.L(s.bump(h, pk, 0.0008), s.b.inputs["Normal"])
    return s.m


def eye():
    """Round 5: an eye that sits IN the head. hl_eyeuv: the eyeball's front projected (x, z) / its radius; hl_eyelid
    (game_mesh): this eye's measured lid margins in the same units and its side. The upper lid's shadow (soft, from
    the margin 3-4 mm down), a lighter shadow along the lower lid and into the corners: the white is never a glowing
    ball. Sclera slightly off-white, warmer and pinker toward the corners, the nose side pink (the caruncle's fold).
    The iris has depth cues: radial fibres and darker crypts, a lighter collarette, a broad dark limbal ring, the side
    away from the light brighter (light gathered by the cornea), a soft pupil edge. Roughness: cornea 0.07 (one small
    catch-light), sclera 0.24 (wet, but no glassy sheen over the whole white; round 4 had 0.05 everywhere)."""
    s = M(f"M_{P.TAG}_Eye")
    x, y, _ = s.sep(s.attr("hl_eyeuv", "Vector"))
    up, lo, side = s.sep(s.attr("hl_eyelid", "Vector"))
    r = s.math("SQRT", s.add(s.math("POWER", x, 2.0), s.math("POWER", y, 2.0)))
    ang = s.math("ARCTAN2", y, x)
    iris = P.LOOK["eyes"]["iris"]
    sclera = P.LOOK["eyes"].get("sclera", "#D2C6BA")
    # iris: radial fibres (noise stretched along the radius), crypts, collarette, limbal ring
    fib_co = s.combine(s.mul(ang, 7.0), s.mul(r, 0.8), 0.0)
    fib = s.noise(11.0, 5, 0.72, coord=fib_co)
    ir = s.ramp(fib, [(0.32, srgb(iris[2])), (0.5, srgb(iris[0])), (0.7, srgb(iris[1]))])
    crypt = s.ramp(s.voronoi(18.0, coord=s.combine(s.mul(ang, 3.0), s.mul(r, 9.0), 0.0)), [(0.05, (0.55, 0.55, 0.55)), (0.22, (1, 1, 1))])
    ir = s.mix("MULTIPLY", ir, crypt, s.mul(s.sep(s.ramp(r, [(0.2, (0, 0, 0)), (0.27, (1, 1, 1)), (0.38, (1, 1, 1)), (0.43, (0, 0, 0))]))[0], 0.6))
    coll = s.ramp(r, [(0.19, (0, 0, 0)), (0.235, (1, 1, 1)), (0.285, (0, 0, 0))])                # lighter collarette
    ir = s.mix("SCREEN", ir, srgb(iris[1]), s.mul(s.sep(coll)[0], 0.30))
    limb = s.ramp(r, [(0.33, (0, 0, 0)), (0.42, (1, 1, 1)), (0.46, (1, 1, 1))])                  # broad limbal ring
    ir = s.mix("MULTIPLY", ir, srgb("#2A221E"), s.mul(s.sep(limb)[0], 0.8))
    # the side away from the light is brighter (the cornea gathers light onto the far side of the iris)
    caus = s.sep(s.ramp(y, [(-0.42, (1, 1, 1)), (-0.05, (0, 0, 0))]))[0]
    ir = s.mix("SCREEN", ir, srgb(iris[1]), s.mul(caus, 0.22))
    # sclera: off-white, warmer and pinker toward the corners, faint veins there, the nose side pinker still
    scl = tuple(v * 0.88 for v in srgb(sclera))
    ax_ = s.math("ABSOLUTE", x)
    sc = s.mix("MIX", scl, srgb("#C8A090"), s.mul(s.sep(s.ramp(ax_, [(0.5, (0, 0, 0)), (0.95, (1, 1, 1))]))[0], 0.55))
    vein = s.ramp(s.voronoi(14.0, feature="DISTANCE_TO_EDGE"), [(0.0, (1, 1, 1)), (0.03, (0, 0, 0))])
    sc = s.mix("MIX", sc, srgb("#B86A62"), s.mul(s.mul(s.math("SUBTRACT", 1.0, s.sep(vein)[0]), s.sep(s.ramp(ax_, [(0.55, (0, 0, 0)), (0.95, (1, 1, 1))]))[0]), 0.28))
    nose = s.sep(s.ramp(s.mul(x, s.mul(side, -1.0)), [(0.62, (0, 0, 0)), (0.9, (1, 1, 1))]))[0]   # + toward the nose
    sc = s.mix("MIX", sc, srgb("#C47A72"), s.mul(nose, 0.6))
    col = s.mix("MIX", sc, ir, s.sep(s.ramp(r, [(0.44, (1, 1, 1)), (0.47, (0, 0, 0))]))[0])
    col = s.mix("MIX", col, srgb("#060505"), s.sep(s.ramp(r, [(0.14, (1, 1, 1)), (0.175, (0, 0, 0))]))[0])   # pupil
    # shadows: under the upper lid (from the margin ~0.3 of the radius down), along the lower lid, into the corners
    du = s.math("SUBTRACT", up, y)                    # 0 at the upper margin, + below it
    sh_up = s.sep(s.ramp(du, [(-0.02, (1, 1, 1)), (0.06, (0.72, 0.72, 0.72)), (0.30, (0, 0, 0))]))[0]
    dl = s.math("SUBTRACT", y, lo)                    # 0 at the lower margin, + above it
    sh_lo = s.sep(s.ramp(dl, [(-0.02, (1, 1, 1)), (0.12, (0, 0, 0))]))[0]
    sh_c = s.sep(s.ramp(ax_, [(0.45, (0, 0, 0)), (0.9, (1, 1, 1))]))[0]
    shade = s.math("MAXIMUM", s.math("MAXIMUM", s.mul(sh_up, 0.68), s.mul(sh_lo, 0.32)), s.mul(sh_c, 0.38))
    col = s.mix("MULTIPLY", col, srgb("#6E5A52"), shade)
    s.L(col, s.b.inputs["Base Color"])
    s.rough(s.sep(s.ramp(r, [(0.45, (0.07, 0.07, 0.07)), (0.5, (0.24, 0.24, 0.24))]))[0])
    if "Specular IOR Level" in s.b.inputs:
        s.b.inputs["Specular IOR Level"].default_value = 0.5
    return s.m


# ---------------------------------------------------------------- fabrics (colour socket, height socket, roughness)
def knit(s, c, cable=False, wear=0.3, rib=None):
    x, y, z = s.sep(s.co)
    stitch = s.wave(110.0, "X", profile="SIN")                             # knit columns (coarse: a 1024 atlas
    vrow = s.wave(160.0, "Z", profile="SIN")                               # cannot hold the real gauge without moire)
    h = s.add(s.mul(stitch, 0.12), s.mul(vrow, 0.05))
    if cable:
        # cable panels: ropes twisting up the front and sleeves (bands in x, a twist by z)
        tw = s.wave(30.0, "X", profile="SIN", coord=s.combine(s.add(x, s.mul(s.math("SINE", s.mul(z, 160.0)), 0.004)), y, z))
        h = s.add(h, s.mul(tw, 0.6))
    if rib is not None:
        ribs = s.wave(120.0, "X", profile="SIN")
        h = s.add(s.mul(h, s.math("SUBTRACT", 1.0, rib)), s.mul(s.mul(ribs, 0.9), rib))
    pill = s.mul(s.ramp(s.noise(250.0, 2), [(0.6, (0, 0, 0)), (0.75, (1, 1, 1))]), wear)
    base = s.ramp(s.noise(6.0, 5), [(0.3, tuple(v * 0.88 for v in srgb(c))), (0.6, srgb(c)), (0.85, tuple(min(1, v * 1.08) for v in srgb(c)))])
    col = s.mix("MULTIPLY", base, s.ramp(h, [(0.0, (0.9, 0.9, 0.9)), (0.4, (1, 1, 1))]), 1.0)
    col = s.mix("MIX", col, tuple(min(1, v * 1.25 + 0.03) for v in srgb(c)), s.mul(s.sep(pill)[0], 0.4))
    return col, s.add(h, s.sep(pill)[0]), 0.95


def weave(s, c, scale=520.0, rough=0.85, diag=False, pattern=None, c2=None, c3=None):
    x, y, z = s.sep(s.co)
    w = s.wave(scale, "DIAGONAL" if diag else "X", profile="SIN")
    w2 = s.wave(scale * 0.9, "Z", profile="SIN")
    h = s.add(s.mul(w, 0.03), s.mul(w2, 0.02))                            # a hint only: finer than a texel
    base = s.ramp(s.noise(5.0, 5), [(0.3, tuple(v * 0.92 for v in srgb(c))), (0.7, srgb(c))])
    if pattern == "check" and c2:
        a = s.wave(22.0, "X", profile="SIN")
        b = s.wave(22.0, "Z", profile="SIN")
        la = s.ramp(a, [(0.82, (0, 0, 0)), (0.86, (1, 1, 1))])
        lb = s.ramp(b, [(0.82, (0, 0, 0)), (0.86, (1, 1, 1))])
        fa = s.ramp(s.wave(66.0, "X"), [(0.75, (0, 0, 0)), (0.8, (1, 1, 1))])
        lines = s.sep(s.mix("SCREEN", la, lb, 1.0))[0]
        base = s.mix("MIX", base, srgb(c2), s.mul(lines, 0.8))
        base = s.mix("MIX", base, srgb(c3 or "#7A3A30"), s.mul(s.sep(fa)[0], 0.5))
    elif pattern == "stripe" and c2:
        st = s.ramp(s.wave(40.0, "X"), [(0.8, (0, 0, 0)), (0.85, (1, 1, 1))])
        base = s.mix("MIX", base, srgb(c2), s.sep(st)[0])
    return base, h, rough


def tweed(s, c, rough=0.95):
    x, y, z = s.sep(s.co)
    # herringbone: diagonal bands that flip every 8 mm
    flip = s.math("GREATER_THAN", s.math("SINE", s.mul(x, 390.0)), 0.0)
    d = s.add(z, s.mul(x, s.math("SUBTRACT", s.mul(flip, 2.0), 1.0)))
    hb = s.math("SINE", s.mul(d, 900.0))
    base = s.ramp(s.noise(7.0, 5), [(0.3, tuple(v * 0.85 for v in srgb(c))), (0.7, srgb(c))])
    base = s.mix("MULTIPLY", base, s.ramp(hb, [(-1.0, (0.86, 0.86, 0.86)), (1.0, (1, 1, 1))]), 1.0)
    fleck = s.ramp(s.noise(300.0, 1), [(0.72, (0, 0, 0)), (0.78, (1, 1, 1))])
    base = s.mix("MIX", base, srgb("#8A6A4A"), s.mul(s.sep(fleck)[0], 0.45))
    fleck2 = s.ramp(s.noise(260.0, 1, coord=s.vec("ADD", s.co, (3.3, 1.1, 0.7))), [(0.75, (0, 0, 0)), (0.8, (1, 1, 1))])
    base = s.mix("MIX", base, srgb("#3A4A3A"), s.mul(s.sep(fleck2)[0], 0.35))
    return base, s.add(s.mul(hb, 0.04), s.mul(s.noise(150.0, 2), 0.08)), rough


def melton(s, c, rough=0.9):
    base = s.ramp(s.noise(4.0, 6), [(0.3, tuple(v * 0.85 for v in srgb(c))), (0.55, srgb(c)), (0.8, tuple(min(1, v * 1.1) for v in srgb(c)))])
    felt = s.noise(150.0, 3, 0.7)
    return base, s.mul(felt, 0.08), rough


def floral(s, base_c, c2, c3):
    """A small all-over floral print: blooms (third colour) with pale centres, sprigs of leaves (second)."""
    cells = s.voronoi(32.0, out="Distance")
    bloom = s.ramp(s.add(cells, s.mul(s.noise(160.0, 2), 0.18)), [(0.24, (1, 1, 1)), (0.30, (0, 0, 0))])
    leaf = s.ramp(s.voronoi(32.0, coord=s.vec("ADD", s.co, (0.011, 0.0, 0.009))), [(0.12, (1, 1, 1)), (0.17, (0, 0, 0))])
    col = s.ramp(s.noise(5.0, 4), [(0.3, tuple(v * 0.9 for v in srgb(base_c))), (0.7, srgb(base_c))])
    col = s.mix("MIX", col, srgb(c2), s.mul(s.sep(leaf)[0], 0.7))
    col = s.mix("MIX", col, srgb(c3), s.sep(bloom)[0])
    centre = s.ramp(cells, [(0.05, (1, 1, 1)), (0.08, (0, 0, 0))])
    col = s.mix("MIX", col, srgb("#E8D8B0"), s.mul(s.sep(centre)[0], 0.8))
    return col


def garment(name, main, l2=None, l3=None, buttons=None, button_metal=False, extra=None):
    """A garment material: main fabric, the second/third where hl_l2/hl_l3 say, buttons, seams, wear and grime."""
    s = M(name)
    col, h, r = main(s)
    rv = s.value(r)
    if l2 is not None:
        c2, h2, r2 = l2(s)
        f = s.attr("hl_l2")
        col = s.mix("MIX", col, c2, f)
        h = s.math("ADD", s.mul(h, s.math("SUBTRACT", 1.0, f)), s.mul(h2, f))
        rv = s.math("ADD", s.mul(rv, s.math("SUBTRACT", 1.0, f)), s.mul(s.value(r2), f))
    if l3 is not None:
        c3, h3, r3 = l3(s)
        f = s.attr("hl_l3")
        col = s.mix("MIX", col, c3, f)
        h = s.math("ADD", s.mul(h, s.math("SUBTRACT", 1.0, f)), s.mul(h3, f))
        rv = s.math("ADD", s.mul(rv, s.math("SUBTRACT", 1.0, f)), s.mul(s.value(r3), f))
    if extra is not None:
        col, h, rv = extra(s, col, h, rv)
    wear = P.OUTFIT["top"].get("wear", 0.3)
    pt = s.nt.nodes.new("ShaderNodeNewGeometry").outputs["Pointiness"]
    fade = s.ramp(pt, [(0.5, (0, 0, 0)), (0.56, (1, 1, 1))])
    col = s.mix("SCREEN", col, (0.18, 0.18, 0.17), s.mul(s.add(s.mul(s.sep(fade)[0], 0.3), s.attr("hl_wear")), 0.25 * wear))
    grime = s.mul(s.attr("hl_grime"), s.noise(6.0, 6, 0.65))
    col = s.mix("MIX", col, srgb("#3B3027"), s.mul(grime, 0.8 * wear))
    col = s.mix("MULTIPLY", col, srgb("#8A867E"), s.mul(s.attr("hl_seam"), 0.6))
    col = s.mix("MULTIPLY", col, srgb("#B0AAA0"), s.mul(s.attr("hl_stitch"), 0.5))
    btn = s.attr("hl_btn")
    if buttons:
        bcol = s.ramp(s.noise(80.0, 3), [(0.3, tuple(v * 0.8 for v in srgb(buttons))), (0.7, srgb(buttons))])
        bon = s.math("GREATER_THAN", btn, 0.02)
        col = s.mix("MIX", col, bcol, bon)
        rv = s.math("ADD", s.mul(rv, s.math("SUBTRACT", 1.0, bon)), s.mul(s.value(0.32 if button_metal else 0.45), bon))
    metal = s.attr("hl_metal")
    s.nt.nodes.remove(s.nt.nodes["hl_metallic"])
    mnode = s.nt.nodes.new("ShaderNodeMath")
    mnode.operation = "MULTIPLY"
    mnode.inputs[1].default_value = 1.0
    mnode.name = mnode.label = "hl_metallic"
    s.L(metal, mnode.inputs[0])
    s.L(mnode.outputs[0], s.b.inputs["Metallic"])
    s.L(col, s.b.inputs["Base Color"])
    s.rough(s.math("SUBTRACT", rv, s.mul(metal, 0.5)))
    h = s.add(h, s.mul(btn, 3.0))
    h = s.add(h, s.attr("hl_ridge"))
    h = s.math("SUBTRACT", h, s.mul(s.attr("hl_seam"), 0.5))
    h = s.add(h, s.mul(s.attr("hl_quilt"), -1.2))
    s.L(s.bump(h, 0.5, 0.002), s.b.inputs["Normal"])
    (s.b.inputs.get("Sheen Weight") or s.b.inputs["Sheen"]).default_value = 0.15
    return s.m


def top_material():
    T = P.OUTFIT["top"]
    c, c2, c3 = T["colour"], T.get("second", "#D8D2C4"), T.get("third", "#3A2A20")
    wear = T.get("wear", 0.3)
    st = P.TOP
    rib = lambda s: s.attr("hl_rib")
    if st in ("blouse_cardigan", "shirt_cardigan", "jumper"):
        main = lambda s: knit(s, c, cable=T.get("pattern") == "cable", wear=wear, rib=rib(s))
        l2 = lambda s: weave(s, c2, 700.0, 0.75, pattern="check" if T.get("pattern") == "check" else None, c2="#5A4A3E", c3="#7A3A30")
        if st == "shirt_cardigan":
            l2 = lambda s: weave(s, c2, 700.0, 0.8, pattern="check", c2="#4A5A6A", c3="#8A4A3A")
        return garment(f"M_{P.TAG}_Top", main, l2, None, buttons=c3)
    if st == "shirt_vest":
        main = lambda s: knit(s, c, wear=wear, rib=rib(s))
        l2 = lambda s: weave(s, c2, 760.0, 0.7)
        l3 = lambda s: knit(s, c3, wear=0.1)
        return garment(f"M_{P.TAG}_Top", main, l2, l3)
    if st == "donkey_jacket":
        main = lambda s: melton(s, c)
        l2 = lambda s: knit(s, c2, wear=0.6)
        l3 = lambda s: (s.ramp(s.noise(20.0, 4), [(0.3, srgb("#0B0B0C")), (0.7, srgb("#1A1A1B"))]), s.mul(s.noise(60.0, 3), 0.1), 0.38)
        return garment(f"M_{P.TAG}_Top", main, l2, l3, buttons="#141414")
    if st == "porter_jacket":
        main = lambda s: weave(s, c, 600.0, 0.72, diag=True)
        l2 = lambda s: weave(s, c2, 760.0, 0.7)
        l3 = lambda s: weave(s, "#0E0E10", 900.0, 0.6)
        return garment(f"M_{P.TAG}_Top", main, l2, l3, buttons=c3, button_metal=True)
    if st == "housecoat":
        def main(s):
            col = floral(s, c, "#6E7A5A", c3)
            return col, s.mul(s.noise(300.0, 2), 0.1), 0.55
        l2 = lambda s: weave(s, c2, 600.0, 0.6)
        return garment(f"M_{P.TAG}_Top", main, l2, None)
    raise KeyError(st)


def legs_material():
    L = P.OUTFIT["legs"]
    c = L["colour"]
    pat = L.get("pattern", "plain")
    if P.LEGS == "housecoat_skirt":
        T = P.OUTFIT["top"]

        def main(s):
            return floral(s, c, "#6E7A5A", T.get("third", "#8C5E62")), s.mul(s.noise(300.0, 2), 0.1), 0.55
    elif pat == "tweed":
        main = lambda s: tweed(s, c)
    elif P.LEGS == "work_trousers":
        main = lambda s: weave(s, c, 350.0, 0.88, diag=True)
    else:
        main = lambda s: weave(s, c, 520.0, 0.82) if pat != "denim" else weave(s, c, 300.0, 0.85, diag=True)
    return garment(f"M_{P.TAG}_Legs", main)


def feet_material():
    F = P.OUTFIT["feet"]
    s = M(f"M_{P.TAG}_Feet")
    c = F["colour"]
    wear = F.get("wear", 0.3)
    pt = s.nt.nodes.new("ShaderNodeNewGeometry").outputs["Pointiness"]
    if P.FEET == "slippers":
        felt = s.ramp(s.noise(9.0, 5), [(0.3, tuple(v * 0.8 for v in srgb(c))), (0.7, srgb(c))])
        col = s.mix("MIX", felt, srgb("#3A2E26"), s.mul(s.attr("hl_grime"), wear))
        sole = s.attr("hl_sole")
        col = s.mix("MIX", col, srgb("#2A2420"), sole)
        r = 0.95
        h = s.mul(s.noise(400.0, 3, 0.8), 0.4)
    else:
        leather = s.ramp(s.noise(12.0, 6), [(0.35, tuple(v * 0.75 for v in srgb(c))), (0.6, srgb(c))])
        scuff = s.mul(s.ramp(pt, [(0.5, (0, 0, 0)), (0.58, (1, 1, 1))]), s.noise(30.0, 4))
        col = s.mix("MIX", leather, srgb("#5A4A40"), s.mul(scuff, 1.2 * wear))
        col = s.mix("MIX", col, srgb("#0E0E0E"), s.attr("hl_sole"))
        col = s.mix("MIX", col, srgb("#0A0A0A"), s.attr("hl_laces"))
        dust = s.mul(s.attr("hl_grime"), s.noise(8.0, 5))
        col = s.mix("MIX", col, srgb("#5A5048"), s.mul(dust, 0.8 * wear))
        r = 0.32 if P.FEET == "shoes" else 0.5
        h = s.add(s.mul(s.voronoi(600.0), 0.2), s.attr("hl_ridge"))
    s.L(col, s.b.inputs["Base Color"])
    s.rough(s.math("ADD", r, s.mul(s.attr("hl_sole"), 0.5)))
    s.L(s.bump(h, 0.5, 0.002), s.b.inputs["Normal"])
    return s.m


def acc_material(piece):
    a = P.ACC
    s = M(f"M_{P.TAG}_{piece.title()}")
    metal = 0.0
    if piece == "cap":
        k = "flat_cap" if "flat_cap" in a else "peaked_cap"
        c, c2 = a[k].get("colour", "#3A3028"), a[k].get("second", "#2A2420")
        if k == "flat_cap":
            col, h, r = tweed(s, c)
        else:
            col, h, r = weave(s, c, 600.0, 0.75, diag=True)
            peak = s.attr("hl_l2")
            col = s.mix("MIX", col, srgb("#0A0A0B"), peak)
            r = s.math("SUBTRACT", r, s.mul(peak, 0.55))
            band_ = s.attr("hl_l3")
            col = s.mix("MULTIPLY", col, srgb("#5A5A5A"), s.mul(band_, 0.6))
            col = s.mix("MIX", col, srgb(c2), s.attr("hl_metal"))
            metal = s.attr("hl_metal")
    elif piece in ("glasses", "watch"):
        k = piece
        c = a[k].get("colour", "#B39A5E")
        col = s.ramp(s.noise(60.0, 3), [(0.3, tuple(v * 0.8 for v in srgb(c))), (0.7, srgb(c))])
        r = 0.28
        h = s.mul(s.noise(200.0, 2), 0.05)
        lum = sum(srgb(c)) / 3
        # gilt or steel rims (half metal: the game has no sky to reflect, a full metal reads black); dark ones acetate
        metal = 0.55 if (piece == "watch" or lum > 0.12) else 0.0
        if metal == 0.0:
            r = 0.22
    elif piece == "camera":
        body = s.ramp(s.voronoi(400.0), [(0.0, srgb("#0C0C0C")), (1.0, srgb("#1C1C1C"))])
        chrome = s.attr("hl_metal")
        col = s.mix("MIX", body, srgb("#B8B8B4"), chrome)
        r = s.math("SUBTRACT", 0.6, s.mul(chrome, 0.4))
        metal = chrome
        h = s.mul(s.voronoi(400.0), 0.3)
    elif piece == "curlers":
        # round 2: the hair wound round each roller's middle (fine strands across it, the look's own colours), the
        # dusty pink plastic showing at the ends with its ridges, a fine brown net over everything
        c = a["curlers"].get("colour", "#D89AA6")
        ridges = s.wave(300.0, "SPHERICAL", kind="RINGS")
        plastic = s.ramp(ridges, [(0.3, tuple(v * 0.8 for v in srgb(c))), (0.7, tuple(v * 0.95 for v in srgb(c)))])
        hc = P.HAIR["colour"]
        wound = s.ramp(s.noise(900.0, 2, 0.6, coord=s.vec("MULTIPLY", s.co, (1.0, 1.0, 0.2))),
                       [(0.3, srgb(hc[0])), (0.5, srgb(hc[1])), (0.72, srgb(hc[2]))])
        ax_ = s.attr("hl_axial")
        ends = s.sep(s.ramp(ax_, [(0.62, (0, 0, 0)), (0.78, (1, 1, 1))]))[0]
        col = s.mix("MIX", wound, plastic, ends)
        net = a.get("hair_net", {}).get("colour")
        if net:
            x, y, z = s.sep(s.co)
            d1 = s.math("SINE", s.mul(s.add(x, z), 1250.0))
            d2 = s.math("SINE", s.mul(s.math("SUBTRACT", x, z), 1250.0))
            lines = s.math("MAXIMUM", s.math("GREATER_THAN", d1, 0.96), s.math("GREATER_THAN", d2, 0.96))
            col = s.mix("MIX", col, srgb(net), s.mul(lines, 0.7))
        r = s.math("ADD", 0.55, s.mul(ends, -0.2))
        h = s.add(s.mul(ridges, s.mul(ends, 0.3)), s.mul(s.noise(900.0, 2), s.math("SUBTRACT", 1.0, ends)))
    else:
        col, h, r = (0.1, 0.1, 0.1), s.value(0.0), 0.5
    if isinstance(col, tuple):
        s.b.inputs["Base Color"].default_value = (*col, 1)
    else:
        s.L(col, s.b.inputs["Base Color"])
    s.rough(r)
    s.nt.nodes.remove(s.nt.nodes["hl_metallic"])
    mnode = s.nt.nodes.new("ShaderNodeMath")
    mnode.operation = "MULTIPLY"
    mnode.name = mnode.label = "hl_metallic"
    mnode.inputs[1].default_value = 1.0
    if isinstance(metal, float):
        mnode.inputs[0].default_value = metal
    else:
        s.L(metal, mnode.inputs[0])
    s.L(mnode.outputs[0], s.b.inputs["Metallic"])
    s.L(s.bump(h, 0.4, 0.001), s.b.inputs["Normal"])
    return s.m


def lens_material():
    s = M(f"M_{P.TAG}_Lens")
    # round 3: nearly invisible clear glass (Unity: transparent Lit, alpha 0.06, smoothness 0.55, no reflections)
    s.b.inputs["Base Color"].default_value = (0.9, 0.92, 0.9, 1)
    s.rough(0.35)
    s.b.inputs["Alpha"].default_value = 0.06
    s.m.blend_method = "BLEND"
    return s.m


def assign(obj, mat):
    obj.data.materials.clear()
    obj.data.materials.append(mat)


def main():
    mats = {"skin": skin(), "eye": eye()}
    tm = top_material()
    by_piece = {"top": tm, "collar": tm, "legs": legs_material(), "skirt": legs_material(), "feet": feet_material()}
    for o in bpy.data.objects:
        if o.type != "MESH" or not o.name.endswith("_high"):
            continue
        kind = o.get("hl_mat")
        if kind in mats:
            assign(o, mats[kind])
            continue
        piece = o.get("hl_piece")
        if piece in by_piece:
            assign(o, by_piece[piece])
        elif piece:
            assign(o, acc_material(piece))
    lens = bpy.data.objects.get("GEO-Warden_lens")
    if lens is not None:
        assign(lens, lens_material())
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
    P.log("materials", f"-> {OUT}")


if __name__ == "__main__":
    main()
