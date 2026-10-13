"""The Matron, stage 3: materials (procedural, own work) for the hero render.

Skin: pale grey-green, too smooth (the material lie), subsurface, veins and mottling, darkened fingertips.
Gown: aged starched cotton, grime rising from the hem, water stains. Veil: translucent gauze with a weave.

    blender -b blender/matron/matron_dressed.blend -P blender/scripts/matron/materials.py -- --out blender/matron/matron_final.blend
"""
import sys
from pathlib import Path

import bpy

argv = sys.argv[sys.argv.index("--") + 1:]
OUT = Path(argv[argv.index("--out") + 1])


def srgb(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return tuple((x / 12.92) if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


class M:
    def __init__(self, name):
        self.m = bpy.data.materials.new(name)
        self.m.use_nodes = True
        self.nt = self.m.node_tree
        self.b = self.nt.nodes["Principled BSDF"]
        self.co = self.nt.nodes.new("ShaderNodeTexCoord").outputs["Object"]

    def L(self, a, b):
        self.nt.links.new(a, b)

    def noise(self, scale, detail=8, rough=0.6, coord=None):
        n = self.nt.nodes.new("ShaderNodeTexNoise")
        n.inputs["Scale"].default_value = scale
        n.inputs["Detail"].default_value = detail
        n.inputs["Roughness"].default_value = rough
        self.L(coord or self.co, n.inputs["Vector"])
        return n.outputs["Fac"]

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
        n.inputs["Factor"].default_value = f
        self.L(a, n.inputs[6])
        self.L(b, n.inputs[7])
        return n.outputs[2]

    def bump(self, h, strength, dist):
        bp = self.nt.nodes.new("ShaderNodeBump")
        bp.inputs["Strength"].default_value = strength
        bp.inputs["Distance"].default_value = dist
        self.L(h, bp.inputs["Height"])
        self.L(bp.outputs["Normal"], self.b.inputs["Normal"])


def skin():
    """Dead skin: blue-grey, purple livor pooled low, thin branching veins, wet patches, black fingertips."""
    s = M("M_MatronSkin")
    base = s.ramp(s.noise(3.0, 6), [(0.3, srgb("#535A5C")), (0.55, srgb("#687072")), (0.75, srgb("#4C5254"))])
    # livor mortis: purple blotches
    livor = s.ramp(s.noise(1.6, 5, 0.55), [(0.45, (1, 1, 1)), (0.62, srgb("#6B4E62"))])
    col = s.mix("MULTIPLY", base, livor, 0.85)
    # veins: thin filaments where a distorted noise crosses 0.5 (branching, not a web)
    vn = s.nt.nodes.new("ShaderNodeTexNoise")
    vn.inputs["Scale"].default_value = 7
    vn.inputs["Detail"].default_value = 10
    vn.inputs["Distortion"].default_value = 1.2
    s.L(s.co, vn.inputs["Vector"])
    centred = s.nt.nodes.new("ShaderNodeMath")
    centred.operation = "SUBTRACT"
    s.L(vn.outputs["Fac"], centred.inputs[0])
    centred.inputs[1].default_value = 0.5
    absn = s.nt.nodes.new("ShaderNodeMath")
    absn.operation = "ABSOLUTE"
    s.L(centred.outputs[0], absn.inputs[0])
    veins = s.ramp(absn.outputs[0], [(0.0, srgb("#26303E")), (0.018, srgb("#3A4656")), (0.035, (1, 1, 1))])
    col = s.mix("MULTIPLY", col, veins, 0.8)
    # pooled darkness low on the body and in the fingertips
    sep = s.nt.nodes.new("ShaderNodeSeparateXYZ")
    s.L(s.co, sep.inputs[0])
    low = s.ramp(sep.outputs["Z"], [(0.3, srgb("#3D2F38")), (1.1, (1, 1, 1))])
    col = s.mix("MULTIPLY", col, low, 0.8)
    tips = s.nt.nodes.new("ShaderNodeAttribute")
    tips.attribute_name = "hl_tips"
    col = s.mix("MULTIPLY", col, s.ramp(tips.outputs["Fac"], [(0.0, (1, 1, 1)), (1.0, srgb("#120E10"))]), 1.0)
    attr = s.nt.nodes.new("ShaderNodeAttribute")
    attr.attribute_name = "hl_void"
    # the voids fade from a raw red-brown rim into black
    col = s.mix("MULTIPLY", col, s.ramp(attr.outputs["Fac"], [(0.0, (1, 1, 1)), (0.25, srgb("#5A2E2A")), (0.6, (0.004, 0.003, 0.003))]), 1.0)
    s.L(col, s.b.inputs["Base Color"])
    # wet patches: tight highlights where the skin is damp (and always in the voids)
    wet = s.ramp(s.noise(2.2, 4), [(0.45, (0.62,) * 3), (0.6, (0.32,) * 3)])
    # the voids: deep and damp, not glossy plastic
    s.L(s.mix("LIGHTEN", wet, s.ramp(attr.outputs["Fac"], [(0.0, (0, 0, 0)), (0.5, (0.55,) * 3)]), 1.0), s.b.inputs["Roughness"])
    (s.b.inputs.get("Subsurface Weight") or s.b.inputs["Subsurface"]).default_value = 0.1
    if "Subsurface Radius" in s.b.inputs:
        s.b.inputs["Subsurface Radius"].default_value = (0.3, 0.35, 0.4)
    if "Subsurface Scale" in s.b.inputs:
        s.b.inputs["Subsurface Scale"].default_value = 0.01
    # dry, cracked skin texture
    cr = s.nt.nodes.new("ShaderNodeTexVoronoi")
    cr.feature = "DISTANCE_TO_EDGE"
    cr.inputs["Scale"].default_value = 140
    s.L(s.co, cr.inputs["Vector"])
    s.bump(cr.outputs["Distance"], 0.12, 0.0015)
    return s.m


def gown():
    s = M("M_MatronGown")
    base = s.ramp(s.noise(2.5, 6), [(0.35, srgb("#45423A")), (0.65, srgb("#57534A"))])
    sep = s.nt.nodes.new("ShaderNodeSeparateXYZ")
    s.L(s.co, sep.inputs[0])
    add = s.nt.nodes.new("ShaderNodeMath")
    add.operation = "ADD"
    s.L(sep.outputs["Z"], add.inputs[0])
    s.L(s.noise(4, 8, 0.65), add.inputs[1])
    grime = s.ramp(add.outputs[0], [(0.35, srgb("#2E2620")), (0.75, srgb("#7A6A55")), (1.3, (1, 1, 1))])
    col = s.mix("MULTIPLY", base, grime, 0.95)
    stains = s.ramp(s.noise(1.2, 3), [(0.6, (1, 1, 1)), (0.7, srgb("#8A7A60"))])
    col = s.mix("MULTIPLY", col, stains, 0.8)
    s.L(col, s.b.inputs["Base Color"])
    s.b.inputs["Roughness"].default_value = 0.85
    (s.b.inputs.get("Sheen Weight") or s.b.inputs["Sheen"]).default_value = 0.12
    weave = s.nt.nodes.new("ShaderNodeTexWave")
    weave.inputs["Scale"].default_value = 400
    s.L(s.co, weave.inputs["Vector"])
    s.bump(weave.outputs["Fac"], 0.08, 0.001)
    return s.m


def veil():
    s = M("M_MatronVeil")
    s.L(s.ramp(s.noise(3, 4), [(0.4, srgb("#4E4B44")), (0.7, srgb("#38362F"))]), s.b.inputs["Base Color"])
    s.b.inputs["Roughness"].default_value = 0.9
    # gauze: light passes through; a fine weave of holes lets the face show faintly
    grid = s.nt.nodes.new("ShaderNodeTexBrick")
    grid.inputs["Scale"].default_value = 260
    grid.inputs["Mortar Size"].default_value = 0.25
    s.L(s.co, grid.inputs["Vector"])
    alpha = s.ramp(grid.outputs["Fac"], [(0.0, (0.55,) * 3), (1.0, (0.18,) * 3)])
    s.L(alpha, s.b.inputs["Alpha"])
    if "Transmission Weight" in s.b.inputs:
        s.b.inputs["Transmission Weight"].default_value = 0.2
    s.m.blend_method = "HASHED" if hasattr(s.m, "blend_method") else s.m.blend_method
    return s.m


def assign(obj_name, mat):
    o = bpy.data.objects.get(obj_name)
    if o is None:
        return
    o.data.materials.clear()
    o.data.materials.append(mat)


assign("GEO-Matron_body", skin())
g = gown()
assign("GEO-Matron_bodice", g)
assign("GEO-Matron_skirt", g)
assign("GEO-Matron_veil", veil())
bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
print(f"[matron/materials] -> {OUT}")
