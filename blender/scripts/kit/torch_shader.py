"""Procedural shading for SM_HandTorch's bake (hand_torch.py): bottle-green enamel worn to steel, chrome with
pitting, a diamond knurl, a bakelite switch, the lens over a faceted reflector with the bulb glowing. Own work."""
from __future__ import annotations

import math

import hand_torch_dims as TD


class NT:
    def __init__(self, mat):
        mat.use_nodes = True
        self.nt = mat.node_tree
        self.nt.nodes.clear()
        self.out = self.nt.nodes.new("ShaderNodeOutputMaterial")
        self.bsdf = self.nt.nodes.new("ShaderNodeBsdfPrincipled")
        self.emit = self.nt.nodes.new("ShaderNodeEmission")
        self.img = self.nt.nodes.new("ShaderNodeTexImage")
        self.geo = self.nt.nodes.new("ShaderNodeNewGeometry")

    def L(self, a, b):
        self.nt.links.new(a, b)

    def m(self, op, a, b=None, clamp=False):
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

    def mix(self, a, b, f):
        n = self.nt.nodes.new("ShaderNodeMix")
        n.data_type = "RGBA"
        for sock, x in ((n.inputs["Factor"], f), (n.inputs[6], a), (n.inputs[7], b)):
            if isinstance(x, (int, float)):
                sock.default_value = x
            elif isinstance(x, tuple):
                sock.default_value = (*x, 1)
            else:
                self.L(x, sock)
        return n.outputs[2]

    def noise(self, scale, coord, detail=4.0, rough=0.55):
        n = self.nt.nodes.new("ShaderNodeTexNoise")
        n.inputs["Scale"].default_value = scale
        n.inputs["Detail"].default_value = detail
        n.inputs["Roughness"].default_value = rough
        self.L(coord, n.inputs["Vector"])
        return n.outputs["Fac"]

    def xyz(self, v):
        n = self.nt.nodes.new("ShaderNodeSeparateXYZ")
        self.L(v, n.inputs[0])
        return n.outputs[0], n.outputs[1], n.outputs[2]

    def vec(self, x, y, z):
        n = self.nt.nodes.new("ShaderNodeCombineXYZ")
        for sock, v in zip(n.inputs, (x, y, z)):
            if isinstance(v, (int, float)):
                sock.default_value = v
            else:
                self.L(v, sock)
        return n.outputs[0]

    def ss(self, e0, e1, x):
        n = self.nt.nodes.new("ShaderNodeMapRange")
        n.interpolation_type = "SMOOTHSTEP"
        n.inputs["From Min"].default_value = e0
        n.inputs["From Max"].default_value = e1
        self.L(x, n.inputs["Value"])
        return n.outputs["Result"]

    def route(self, kind, out):
        for l in list(self.out.inputs[0].links):
            self.nt.links.remove(l)
        if kind in ("N", "AO"):
            self.L(self.bsdf.outputs[0], self.out.inputs[0])
            return
        src = {"A": out["color"], "MS": out["ms"], "E": out["emit"]}[kind]
        self.L(src, self.emit.inputs["Color"])
        self.L(self.emit.outputs[0], self.out.inputs[0])


def torch_shader(s, srgb):
    pos = s.geo.outputs["Position"]
    x, y, z = s.xyz(pos)
    zc = s.m("SUBTRACT", z, TD.R_HEAD)                       # the axis is R_HEAD above the origin
    theta = s.nt.nodes.new("ShaderNodeMath")
    theta.operation = "ARCTAN2"
    s.L(zc, theta.inputs[0])
    s.L(x, theta.inputs[1])
    th = theta.outputs[0]
    rad = s.m("SQRT", s.m("ADD", s.m("MULTIPLY", x, x), s.m("MULTIPLY", zc, zc)))
    att = s.nt.nodes.new("ShaderNodeAttribute")
    att.attribute_name = "hl_z"
    zone = att.outputs["Fac"]

    def zm(k):
        return s.m("SUBTRACT", 1.0, s.m("MINIMUM", 1.0, s.m("MULTIPLY", s.m("ABSOLUTE", s.m("SUBTRACT", zone, k)), 2.0)))

    paint, chrome, knurl, glass, bake_, slider = (zm(k) for k in range(6))
    bakelite = s.m("ADD", bake_, slider)
    edge = s.ss(0.5, 0.56, s.geo.outputs["Pointiness"])      # convex edges
    groove = s.ss(0.47, 0.42, s.geo.outputs["Pointiness"])   # concave
    # enamel: bottle green, uneven, chipped to steel on edges and where the hand rubs, scratched round the barrel
    # old enamel: an uneven, slightly faded green, darker where hands never rub, mottled with dirt
    green = s.mix(srgb("#33463A"), srgb("#45594A"), s.noise(60.0, pos, 5, 0.6))
    mottle = s.ss(0.45, 0.75, s.noise(140.0, pos, 6, 0.7))
    green = s.mix(green, srgb("#2B3229"), s.m("MULTIPLY", mottle, 0.45))
    chips = s.m("MULTIPLY", s.ss(0.56, 0.62, s.noise(260.0, pos, 6, 0.7)), s.m("ADD", s.m("MULTIPLY", edge, 1.6), 0.08),
                clamp=True)
    rub = s.m("MULTIPLY", s.ss(0.0, 0.03, s.m("ABSOLUTE", s.m("SUBTRACT", y, -0.055))), 1.0)
    scratch_coord = s.vec(s.m("MULTIPLY", th, 0.4), s.m("MULTIPLY", y, 60.0), 0.0)
    scratches = s.ss(0.72, 0.8, s.noise(9.0, scratch_coord, 3, 0.4))
    steel = srgb("#8E8B85")
    col = s.mix(green, steel, s.m("MINIMUM", 1.0, s.m("ADD", chips, s.m("MULTIPLY", scratches, 0.6))))
    col = s.mix(col, srgb("#4A5048"), s.m("MULTIPLY", s.m("SUBTRACT", 1.0, rub), 0.35))   # worn paler under the thumb
    col = s.mix(col, srgb("#17140F"), s.m("MULTIPLY", groove, 0.85))     # grime packed into the recesses
    dust = s.ss(0.55, 0.8, s.noise(35.0, pos, 4, 0.5))
    col = s.mix(col, srgb("#5B574C"), s.m("MULTIPLY", s.m("MULTIPLY", dust, paint), 0.25))
    # chrome: bright, a little yellowed, pitted with rust spots
    pits = s.ss(0.66, 0.74, s.noise(400.0, pos, 4, 0.6))
    chromec = s.mix(srgb("#CBC9C2"), srgb("#6E5642"), s.m("MULTIPLY", pits, 0.8))
    chromec = s.mix(chromec, srgb("#2A241D"), s.m("MULTIPLY", groove, 0.8))
    # knurl: bare steel darkened with handling, the diamond pattern catching light
    pitch = 0.0011
    arc = s.m("MULTIPLY", th, TD.R_KNURL)
    d1 = s.m("FRACT", s.m("DIVIDE", s.m("ADD", arc, y), pitch))
    d2 = s.m("FRACT", s.m("DIVIDE", s.m("SUBTRACT", arc, y), pitch))
    k1 = s.m("ABSOLUTE", s.m("SUBTRACT", d1, 0.5))
    k2 = s.m("ABSOLUTE", s.m("SUBTRACT", d2, 0.5))
    knurl_h = s.m("SUBTRACT", 0.5, s.m("MAXIMUM", k1, k2))
    knurlc = s.mix(srgb("#5E5C57"), srgb("#8B8880"), s.m("MULTIPLY", knurl_h, 2.0))
    knurlc = s.mix(knurlc, srgb("#22201B"), s.m("MULTIPLY", s.noise(120.0, pos, 4), 0.35))
    # lens: the faceted reflector seen through the glass, the bulb in the middle
    rings = s.m("SINE", s.m("MULTIPLY", rad, 1300.0))
    lensc = s.mix(srgb("#C9C3B6"), srgb("#F2EEE4"), s.m("MULTIPLY", s.m("ADD", rings, 1.0), 0.5))
    bulb = s.ss(0.007, 0.003, rad)
    lensc = s.mix(lensc, srgb("#FFF6DD"), bulb)
    # bakelite switch, ridged slider
    ridges = s.m("ABSOLUTE", s.m("SINE", s.m("MULTIPLY", y, 2 * math.pi / 0.0009)))
    bakec = s.mix(srgb("#141210"), srgb("#1E1B18"), s.noise(300.0, pos, 3))
    col = s.mix(col, chromec, chrome)
    col = s.mix(col, knurlc, knurl)
    col = s.mix(col, lensc, glass)
    col = s.mix(col, bakec, bakelite)
    # height for the normal bake
    h = s.m("MULTIPLY", knurl, s.m("MULTIPLY", knurl_h, 2.0))
    h = s.m("SUBTRACT", h, s.m("MULTIPLY", s.m("MULTIPLY", chips, paint), 0.5))
    h = s.m("SUBTRACT", h, s.m("MULTIPLY", s.m("MULTIPLY", scratches, paint), 0.25))
    h = s.m("ADD", h, s.m("MULTIPLY", slider, s.m("MULTIPLY", ridges, 0.8)))
    h = s.m("ADD", h, s.m("MULTIPLY", s.m("ADD", paint, bakelite), s.m("MULTIPLY", s.noise(900.0, pos, 2), 0.08)))
    h = s.m("SUBTRACT", h, s.m("MULTIPLY", chrome, s.m("MULTIPLY", pits, 0.3)))
    bump = s.nt.nodes.new("ShaderNodeBump")
    bump.inputs["Distance"].default_value = 0.0004
    s.L(h, bump.inputs["Height"])
    s.L(bump.outputs["Normal"], s.bsdf.inputs["Normal"])
    # metallic / smoothness
    metal = s.m("ADD", s.m("ADD", chrome, knurl), s.m("MULTIPLY", paint, s.m("MINIMUM", 1.0, s.m("ADD", chips, scratches))))
    # enamel 0.42 and dielectric (only the chips are steel), chrome 0.75, knurl rough steel 0.3
    # enamel: satin, never glossy plastic; micro-roughness varies (handled patches smoother, dirt rougher)
    enamel = s.m("ADD", 0.22, s.m("MULTIPLY", s.noise(90.0, pos, 4, 0.6), 0.14))
    enamel = s.m("SUBTRACT", enamel, s.m("MULTIPLY", mottle, 0.08))
    smooth = s.m("ADD", s.m("MULTIPLY", paint, enamel), s.m("MULTIPLY", chrome, s.m("SUBTRACT", 0.75, s.m("MULTIPLY", pits, 0.4))))
    smooth = s.m("ADD", smooth, s.m("MULTIPLY", knurl, 0.30))
    smooth = s.m("ADD", smooth, s.m("MULTIPLY", glass, 0.95))
    smooth = s.m("ADD", smooth, s.m("MULTIPLY", bakelite, 0.5))
    smooth = s.m("SUBTRACT", smooth, s.m("MULTIPLY", groove, 0.25))
    ms = s.vec(s.m("MINIMUM", metal, 1.0), s.m("MAXIMUM", smooth, 0.0), 0.0)
    emit = s.mix((0, 0, 0), (1.0, 0.80, 0.52), s.m("MULTIPLY", glass, s.m("ADD", 0.55, s.m("MULTIPLY", bulb, 0.45))))
    s.L(col, s.bsdf.inputs["Base Color"])
    return {"color": col, "ms": ms, "emit": emit}
