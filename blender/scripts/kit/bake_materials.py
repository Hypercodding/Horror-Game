"""Bakes the sanatorium kit's procedural materials into seamless tiling texture sets for Unity (URP Lit).

    blender -b --factory-startup -P blender/scripts/kit/bake_materials.py -- --out unity/Assets/Art/Environment/Textures [--size 1024]

Per material, three PNGs:
  T_<Name>_A.png    albedo (sRGB)
  T_<Name>_N.png    tangent-space normal, OpenGL / Y+ (Unity's convention)
  T_<Name>_MS.png   URP metallic map: R = metallic, A = smoothness (1 - roughness)
Noise is sampled on a torus (4D noise), so every texture tiles with no seam. TILE_WALL tiles in U only:
its V axis is height above the floor (0 to 1.6 m), which carries the grime that rises from the floor.
Palette and roughness ranges: docs/art-bible.md sections 2-3. Own work: no external images.
"""
from __future__ import annotations

import argparse
import math
import sys
from pathlib import Path

import bpy
import numpy as np

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ap = argparse.ArgumentParser()
ap.add_argument("--out", required=True)
ap.add_argument("--size", type=int, default=1024)
ap.add_argument("--only", nargs="*")
a = ap.parse_args(argv)
OUT = Path(a.out)
OUT.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.samples = 4
scene.cycles.device = "CPU"
scene.render.bake.margin = 0  # tiling: no padding bleed across the edge


def srgb(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return tuple((x / 12.92) if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


class G:
    """Tiny node-graph helper."""

    def __init__(self, name):
        self.m = bpy.data.materials.new(name)
        self.m.use_nodes = True
        self.nt = self.m.node_tree
        self.bsdf = self.nt.nodes["Principled BSDF"]
        self.uv = self.nt.nodes.new("ShaderNodeTexCoord").outputs["UV"]
        sep = self.nt.nodes.new("ShaderNodeSeparateXYZ")
        self.link(self.uv, sep.inputs[0])
        self.u, self.v = sep.outputs[0], sep.outputs[1]

    def link(self, a_, b_):
        self.nt.links.new(a_, b_)

    def math(self, op, x, y=None):
        n = self.nt.nodes.new("ShaderNodeMath")
        n.operation = op
        for i, val in enumerate((x, y)):
            if val is None:
                continue
            if isinstance(val, (int, float)):
                n.inputs[i].default_value = val
            else:
                self.link(val, n.inputs[i])
        return n.outputs[0]

    def torus(self, periods_u: float, periods_v: float | None, scale: float):
        """4D coordinates that wrap at the texture edges: (x, y, z) vector + w.
        periods_v None: V is not wrapped (used linearly, for the wall's height axis)."""
        r = scale / (2 * math.pi)
        tu = self.math("MULTIPLY", self.u, 2 * math.pi)
        x = self.math("MULTIPLY", self.math("COSINE", tu), r * periods_u)
        y = self.math("MULTIPLY", self.math("SINE", tu), r * periods_u)
        if periods_v is None:
            z = self.math("MULTIPLY", self.v, scale)
            w = self.math("MULTIPLY", self.v, 0.0)   # constant 0
        else:
            tv = self.math("MULTIPLY", self.v, 2 * math.pi)
            z = self.math("MULTIPLY", self.math("COSINE", tv), r * periods_v)
            w = self.math("MULTIPLY", self.math("SINE", tv), r * periods_v)
        comb = self.nt.nodes.new("ShaderNodeCombineXYZ")
        self.link(x, comb.inputs[0])
        self.link(y, comb.inputs[1])
        self.link(z, comb.inputs[2])
        return comb.outputs[0], w

    def noise(self, coords, scale, detail=6.0, rough=0.6):
        vec, w = coords
        n = self.nt.nodes.new("ShaderNodeTexNoise")
        n.noise_dimensions = "4D"
        n.inputs["Scale"].default_value = scale
        n.inputs["Detail"].default_value = detail
        n.inputs["Roughness"].default_value = rough
        self.link(vec, n.inputs["Vector"])
        self.link(w, n.inputs["W"])
        return n.outputs["Fac"]

    def voronoi_edges(self, coords, scale):
        vec, w = coords
        n = self.nt.nodes.new("ShaderNodeTexVoronoi")
        n.voronoi_dimensions = "4D"
        n.feature = "DISTANCE_TO_EDGE"
        n.inputs["Scale"].default_value = scale
        self.link(vec, n.inputs["Vector"])
        self.link(w, n.inputs["W"])
        return n.outputs["Distance"]

    def ramp(self, src, stops):
        r = self.nt.nodes.new("ShaderNodeValToRGB")
        els = r.color_ramp.elements
        els[0].position, els[0].color = stops[0][0], (*stops[0][1], 1)
        els[1].position, els[1].color = stops[-1][0], (*stops[-1][1], 1)
        for pos, col in stops[1:-1]:
            e = els.new(pos)
            e.color = (*col, 1)
        self.link(src, r.inputs["Fac"])
        return r.outputs["Color"]

    def mix(self, blend, a_, b_, fac=1.0):
        n = self.nt.nodes.new("ShaderNodeMix")
        n.data_type = "RGBA"
        n.blend_type = blend
        n.inputs["Factor"].default_value = fac
        self.link(a_, n.inputs[6]) if not isinstance(a_, tuple) else setattr(n.inputs[6], "default_value", (*a_, 1))
        self.link(b_, n.inputs[7]) if not isinstance(b_, tuple) else setattr(n.inputs[7], "default_value", (*b_, 1))
        return n.outputs[2]

    def bump(self, height, strength, distance):
        b = self.nt.nodes.new("ShaderNodeBump")
        b.inputs["Strength"].default_value = strength
        b.inputs["Distance"].default_value = distance
        self.link(height, b.inputs["Height"])
        self.link(b.outputs["Normal"], self.bsdf.inputs["Normal"])

    def bricks(self, cols, rows, mortar, c1, c2, cm):
        """Periodic grid of tiles: cols x rows tiles across the texture."""
        mp = self.nt.nodes.new("ShaderNodeMapping")
        mp.inputs["Scale"].default_value = (cols, rows, 1)
        self.link(self.uv, mp.inputs["Vector"])
        b = self.nt.nodes.new("ShaderNodeTexBrick")
        b.offset = 0.0
        b.inputs["Scale"].default_value = 1.0
        b.inputs["Brick Width"].default_value = 1.0
        b.inputs["Row Height"].default_value = 1.0
        b.inputs["Mortar Size"].default_value = mortar
        b.inputs["Mortar Smooth"].default_value = 0.2
        b.inputs["Color1"].default_value = (*c1, 1)
        b.inputs["Color2"].default_value = (*c2, 1)
        b.inputs["Mortar"].default_value = (*cm, 1)
        self.link(mp.outputs["Vector"], b.inputs["Vector"])
        return b.outputs["Color"], b.outputs["Fac"]


# ------------------------------------------------------------------ materials
# Texture world sizes (metres covered by one tile of the texture), used by the kit's UVs: see kit/modules.py.

def tile_wall():
    """Glazed sea-green tiles, 15 cm, texture covers 2.4 m wide x 1.6 m high (16 x ~10.7 tiles)."""
    g = G("TileWall")
    col, fac = g.bricks(16, 1.6 / 0.15, 0.035, srgb("#9FB3A5"), srgb("#8DA294"), srgb("#4A4A42"))
    co = g.torus(1, None, 2.4)
    vary = g.noise(co, 9, 3, 0.5)
    col = g.mix("MULTIPLY", col, g.ramp(vary, [(0.3, (0.8, 0.8, 0.8)), (0.7, (1.05, 1.05, 1.05))]))
    grime_n = g.noise(co, 2.2, 8, 0.65)
    height = g.math("ADD", g.math("MULTIPLY", g.v, 1.1), grime_n)
    grime = g.ramp(height, [(0.35, (0.16, 0.13, 0.09)), (0.95, (1, 1, 1))])
    col = g.mix("MULTIPLY", col, grime, 0.9)
    g.link(col, g.bsdf.inputs["Base Color"])
    rough = g.ramp(fac, [(0.0, (0.2, 0.2, 0.2)), (0.85, (0.22, 0.22, 0.22)), (1.0, (0.85, 0.85, 0.85))])
    rough = g.mix("LIGHTEN", rough, g.ramp(height, [(0.35, (0.75, 0.75, 0.75)), (0.8, (0, 0, 0))]))
    g.link(rough, g.bsdf.inputs["Roughness"])
    crazing = g.voronoi_edges(co, 30)
    h = g.math("ADD", fac, g.math("MULTIPLY", g.math("LESS_THAN", crazing, 0.02), -0.15))
    g.bump(h, 0.6, 0.004)
    return g.m


def plaster():
    """Peeling bone plaster with water stains; texture covers 2 m x 2 m."""
    g = G("Plaster")
    co = g.torus(1, 1, 2.0)
    n = g.noise(co, 1.6, 10, 0.68)
    col = g.ramp(n, [(0.32, srgb("#6E6656")), (0.48, srgb("#B3A991")), (0.6, srgb("#C9C0AA")), (0.74, srgb("#857659"))])
    stain = g.noise(co, 0.8, 4, 0.5)
    col = g.mix("MULTIPLY", col, g.ramp(stain, [(0.55, (1, 1, 1)), (0.7, (0.62, 0.55, 0.42))]))
    g.link(col, g.bsdf.inputs["Base Color"])
    g.link(g.ramp(n, [(0.3, (0.82, 0.82, 0.82)), (0.7, (0.95, 0.95, 0.95))]), g.bsdf.inputs["Roughness"])
    peel = g.noise(co, 7, 4, 0.5)
    g.bump(g.ramp(peel, [(0.56, (0, 0, 0)), (0.6, (1, 1, 1))]), 0.6, 0.01)
    return g.m


def floor():
    """Worn checkerboard terrazzo, 30 cm tiles, with standing water; texture covers 2.4 m x 2.4 m."""
    g = G("FloorTerrazzo")
    col, fac = g.bricks(8, 8, 0.012, srgb("#4B4F4A"), srgb("#8C8676"), srgb("#3A3833"))
    # checker instead of random brick colours: alternate by tile parity
    chk = g.nt.nodes.new("ShaderNodeTexChecker")
    chk.inputs["Scale"].default_value = 8
    chk.inputs["Color1"].default_value = (*srgb("#4B4F4A"), 1)
    chk.inputs["Color2"].default_value = (*srgb("#8C8676"), 1)
    g.link(g.uv, chk.inputs["Vector"])
    co = g.torus(1, 1, 2.4)
    speck = g.noise(co, 60, 2, 0.5)
    base = g.mix("MULTIPLY", chk.outputs["Color"], g.ramp(speck, [(0.4, (0.85, 0.85, 0.85)), (0.6, (1.1, 1.1, 1.1))]))
    base = g.mix("MULTIPLY", base, g.ramp(fac, [(0.9, (1, 1, 1)), (1.0, (0.45, 0.43, 0.4))]))
    dirt = g.noise(co, 2.5, 8, 0.6)
    base = g.mix("MULTIPLY", base, g.ramp(dirt, [(0.35, (0.35, 0.31, 0.26)), (0.7, (1, 1, 1))]))
    g.link(base, g.bsdf.inputs["Base Color"])
    puddle = g.noise(co, 1.1, 3, 0.5)
    g.link(g.ramp(puddle, [(0.5, (0.04, 0.04, 0.04)), (0.58, (0.6, 0.6, 0.6))]), g.bsdf.inputs["Roughness"])
    g.bump(fac, 0.3, 0.003)
    return g.m


def rust():
    """Rusted iron for pipes, brackets and bed frames; texture covers 1 m x 1 m."""
    g = G("Rust")
    co = g.torus(1, 1, 1.0)
    n = g.noise(co, 14, 10, 0.7)
    g.link(g.ramp(n, [(0.42, srgb("#262321")), (0.55, srgb("#5E3B27")), (0.7, srgb("#7A4A2E"))]), g.bsdf.inputs["Base Color"])
    g.link(g.ramp(n, [(0.44, (0.75, 0.75, 0.75)), (0.5, (0, 0, 0))]), g.bsdf.inputs["Metallic"])
    g.link(g.ramp(n, [(0.38, (0.45, 0.45, 0.45)), (0.5, (0.8, 0.8, 0.8))]), g.bsdf.inputs["Roughness"])
    g.bump(n, 0.6, 0.003)
    return g.m


def wood():
    """Chipped green paint over wood, for doors and frames; texture covers 1 m x 2 m (a door leaf)."""
    g = G("PaintedWood")
    co = g.torus(1, 1, 1.5)
    wave = g.nt.nodes.new("ShaderNodeTexWave")
    wave.inputs["Scale"].default_value = 6
    wave.inputs["Distortion"].default_value = 4
    wave.bands_direction = "Y"
    g.link(g.uv, wave.inputs["Vector"])
    chip = g.noise(co, 9, 6, 0.6)
    col = g.ramp(chip, [(0.58, srgb("#4E5A52")), (0.62, srgb("#5B4632"))])
    col = g.mix("MULTIPLY", col, g.ramp(wave.outputs["Fac"], [(0.0, (0.85, 0.85, 0.85)), (1.0, (1, 1, 1))]), 0.6)
    g.link(col, g.bsdf.inputs["Base Color"])
    g.link(g.ramp(chip, [(0.58, (0.55, 0.55, 0.55)), (0.62, (0.82, 0.82, 0.82))]), g.bsdf.inputs["Roughness"])
    g.bump(g.math("ADD", wave.outputs["Fac"], g.math("MULTIPLY", g.math("GREATER_THAN", chip, 0.6), -1.0)), 0.25, 0.005)
    return g.m


MATERIALS = {"TileWall": tile_wall, "Plaster": plaster, "FloorTerrazzo": floor, "Rust": rust, "PaintedWood": wood}

# ------------------------------------------------------------------ bake


def bake_plane(mat):
    bpy.ops.mesh.primitive_plane_add(size=1)
    p = bpy.context.active_object
    p.data.materials.append(mat)
    return p


def bake(obj, mat, kind, size, colorspace, emit_from=None):
    img = bpy.data.images.new(f"{mat.name}_{kind}", size, size, alpha=True, float_buffer=False)
    img.colorspace_settings.name = colorspace
    nt = mat.node_tree
    node = nt.nodes.new("ShaderNodeTexImage")
    node.image = img
    nt.nodes.active = node
    kwargs = {}
    out = nt.nodes["Material Output"]
    saved = None
    if kind == "DIFFUSE":
        scene.render.bake.use_pass_direct = False
        scene.render.bake.use_pass_indirect = False
        scene.render.bake.use_pass_color = True
        kwargs = dict(pass_filter={"COLOR"})
    if emit_from is not None:     # bake an arbitrary socket by routing it to an emission shader
        saved = [l.from_socket for l in out.inputs["Surface"].links]
        em = nt.nodes.new("ShaderNodeEmission")
        src = emit_from()                     # a Principled input socket
        if src.is_linked:
            nt.links.new(src.links[0].from_socket, em.inputs["Color"])
        else:
            v = src.default_value
            em.inputs["Color"].default_value = (v, v, v, 1)
        nt.links.new(em.outputs[0], out.inputs["Surface"])
        kind = "EMIT"
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.bake(type=kind, normal_space="TANGENT", **kwargs)
    if saved:
        nt.links.new(saved[0], out.inputs["Surface"])
    nt.nodes.remove(node)
    return np.array(img.pixels[:], dtype=np.float32).reshape(size, size, 4)


def save(arr, path, colorspace="sRGB"):
    h, w = arr.shape[:2]
    img = bpy.data.images.new(path.stem, w, h, alpha=True)
    img.colorspace_settings.name = colorspace
    img.pixels = arr.ravel()
    img.filepath_raw = str(path)
    img.file_format = "PNG"
    img.save()


for name, make in MATERIALS.items():
    if a.only and name not in a.only:
        continue
    mat = make()
    plane = bake_plane(mat)
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    albedo = bake(plane, mat, "DIFFUSE", a.size, "sRGB")
    normal = bake(plane, mat, "NORMAL", a.size, "Non-Color")
    rough = bake(plane, mat, "ROUGHNESS", a.size, "Non-Color")
    metal = bake(plane, mat, "METAL", a.size, "Non-Color", emit_from=lambda: bsdf.inputs["Metallic"])
    albedo[..., 3] = 1
    normal[..., 3] = 1
    ms = np.zeros_like(albedo)
    ms[..., 0] = metal[..., 0]
    ms[..., 1] = metal[..., 0]
    ms[..., 2] = metal[..., 0]
    ms[..., 3] = 1.0 - rough[..., 0]
    save(albedo, OUT / f"T_{name}_A.png")
    save(normal, OUT / f"T_{name}_N.png", "Non-Color")
    save(ms, OUT / f"T_{name}_MS.png", "Non-Color")
    bpy.data.objects.remove(plane)
    print(f"[bake_materials] {name}: albedo, normal, metallic/smoothness {a.size}px -> {OUT}")
