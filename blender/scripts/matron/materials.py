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
    s = M("M_MatronSkin")
    base = s.ramp(s.noise(3.0, 6), [(0.3, srgb("#6F776F")), (0.55, srgb("#848B82")), (0.75, srgb("#616860"))])
    # veins: thin dark lines from a distorted voronoi edge pattern
    vor = s.nt.nodes.new("ShaderNodeTexVoronoi")
    vor.feature = "DISTANCE_TO_EDGE"
    vor.inputs["Scale"].default_value = 9
    warp = s.nt.nodes.new("ShaderNodeVectorMath")
    warp.operation = "ADD"
    s.L(s.co, warp.inputs[0])
    nz = s.nt.nodes.new("ShaderNodeTexNoise")
    nz.inputs["Scale"].default_value = 4
    s.L(s.co, nz.inputs["Vector"])
    sc = s.nt.nodes.new("ShaderNodeVectorMath")
    sc.operation = "SCALE"
    sc.inputs["Scale"].default_value = 0.15
    s.L(nz.outputs["Color"], sc.inputs[0])
    s.L(sc.outputs[0], warp.inputs[1])
    s.L(warp.outputs[0], vor.inputs["Vector"])
    veins = s.ramp(vor.outputs["Distance"], [(0.0, srgb("#3E4A55")), (0.03, (1, 1, 1))])
    col = s.mix("MULTIPLY", base, veins, 0.55)
    # mottled bruising, darker low on the body (blood pooled where she stood for decades)
    sep = s.nt.nodes.new("ShaderNodeSeparateXYZ")
    s.L(s.co, sep.inputs[0])
    low = s.ramp(sep.outputs["Z"], [(0.2, srgb("#5E4E55")), (1.0, (1, 1, 1))])
    col = s.mix("MULTIPLY", col, low, 0.7)
    attr = s.nt.nodes.new("ShaderNodeAttribute")
    attr.attribute_name = "hl_void"
    void = s.ramp(attr.outputs["Fac"], [(0.0, (1, 1, 1)), (0.6, (0.01, 0.01, 0.01))])
    col = s.mix("MULTIPLY", col, void, 1.0)
    s.L(col, s.b.inputs["Base Color"])
    rough = s.ramp(s.noise(20, 4), [(0.3, (0.32,) * 3), (0.7, (0.5,) * 3)])
    wet = s.ramp(attr.outputs["Fac"], [(0.0, (1, 1, 1)), (0.5, (0.25, 0.25, 0.25))])
    s.L(s.mix("MULTIPLY", rough, wet, 1.0), s.b.inputs["Roughness"])
    (s.b.inputs.get("Subsurface Weight") or s.b.inputs["Subsurface"]).default_value = 0.25
    if "Subsurface Radius" in s.b.inputs:
        s.b.inputs["Subsurface Radius"].default_value = (0.6, 0.3, 0.25)
    if "Subsurface Scale" in s.b.inputs:
        s.b.inputs["Subsurface Scale"].default_value = 0.02
    s.bump(s.noise(60, 4), 0.15, 0.002)
    return s.m


def gown():
    s = M("M_MatronGown")
    base = s.ramp(s.noise(2.5, 6), [(0.35, srgb("#4C483F")), (0.65, srgb("#5E594E"))])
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
    (s.b.inputs.get("Sheen Weight") or s.b.inputs["Sheen"]).default_value = 0.35
    weave = s.nt.nodes.new("ShaderNodeTexWave")
    weave.inputs["Scale"].default_value = 400
    s.L(s.co, weave.inputs["Vector"])
    s.bump(weave.outputs["Fac"], 0.08, 0.001)
    return s.m


def veil():
    s = M("M_MatronVeil")
    s.L(s.ramp(s.noise(3, 4), [(0.4, srgb("#7C786C")), (0.7, srgb("#5A564D"))]), s.b.inputs["Base Color"])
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
