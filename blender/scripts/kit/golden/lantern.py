"""Golden asset: the hand lantern (SM_HandLantern, dead; SM_HandLanternLit, burning), research/27 Day 45.

A period tubular storm lantern (generic, no maker's design): a pressed-tin fuel fount with a filler cap, the burner and
its wick-raiser, a bulged glass globe in a wire guard, a vented top cap, the two air tubes that carry the draught down to
the burner, and a wire bail. Old red paint worn through to tinplate and rust, dented, soot blackening the globe's top
and the cap. The lit variant adds a flame (emissive, in the atlas) and a cleaner glow band on the globe.

Kit axes: origin at the floor contact, centred; the bail stands up. About 0.27 m to the cap, 0.36 m to the bail.
Two materials: HandLantern (own atlas, 1024, with an emission map for the flame) and HandLanternGlass (transparent).

    blender -b --factory-startup -P blender/scripts/kit/golden/lantern.py -- --out blender/kit [--bake] [--size 1024]
"""
from __future__ import annotations

import argparse
import json
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix

sys.path.insert(0, str(Path(__file__).resolve().parent))
import gold as G  # noqa: E402

PAINT, TIN, BRASS, WIRE, FLAME, WICK, GLASS = range(7)
TUBE_X = 0.069


def lantern(lit):
    m = G.Mesh()
    m.cur = PAINT
    # the fount: a squat pressed-tin tank with a rolled bottom rim and a domed top
    m.lathe([(0.0, 0.0), (0.072, 0.0), (0.0745, 0.002), (0.0755, 0.008), (0.0745, 0.012), (0.0775, 0.022), (0.079, 0.036),
             (0.077, 0.05), (0.07, 0.062), (0.056, 0.072), (0.04, 0.078), (0.03, 0.08)], seg=28)
    # the filler cap (brass) on the dome, off to one side
    m.cur = BRASS
    fs = m.lathe([(0.0, 0.0), (0.011, 0.0), (0.0115, 0.004), (0.011, 0.011), (0.0085, 0.013), (0.0, 0.0135)], seg=12)
    m.move(fs, Matrix.Rotation(math.radians(-24), 3, "Y"), (0.05, 0.0, 0.066))
    # the burner: a collar, the gallery the globe sits in, the wick tube
    m.cur = TIN
    m.lathe([(0.03, 0.08), (0.031, 0.084), (0.025, 0.088), (0.024, 0.094), (0.05, 0.096), (0.053, 0.1), (0.05, 0.106),
             (0.047, 0.106)], seg=24)
    m.lathe([(0.009, 0.094), (0.009, 0.115), (0.011, 0.117), (0.0, 0.118)], seg=10)
    # wick raiser: a little brass knob on a stem out of the burner
    m.cur = BRASS
    m.tube([(0.024, -0.0, 0.098), (0.062, 0.0, 0.098)], 0.0018, seg=6)
    fs = m.lathe([(0.0, -0.002), (0.0075, -0.002), (0.0078, 0.0), (0.0075, 0.002), (0.0, 0.002)], seg=12)
    m.move(fs, Matrix.Rotation(math.radians(90), 3, "Y"), (0.064, 0.0, 0.098))
    # the wick (charred) and, when lit, the flame
    m.cur = WICK
    m.box((-0.008, -0.0012, 0.117), (0.008, 0.0012, 0.122), bevel=0.0006)
    if lit:
        m.cur = FLAME
        prof = [(0.0, 0.121), (0.006, 0.124), (0.0085, 0.13), (0.008, 0.138), (0.0055, 0.147), (0.0025, 0.155), (0.0, 0.162)]
        fs = m.lathe(prof, seg=12)
        m.move(fs, Matrix.Diagonal((1.35, 0.55, 1.0)).to_3x3(), (0, 0, 0))      # a flat wick's flame is wide and thin
    # the globe: bulged glass, both faces (seen from outside and through to the far side)
    m.slot, m.cur = 1, GLASS
    globe = [(0.044, 0.104), (0.05, 0.116), (0.056, 0.135), (0.0575, 0.155), (0.055, 0.177), (0.047, 0.198), (0.037, 0.214), (0.034, 0.222)]
    m.lathe(globe, seg=24)
    inner = [(r - 0.0018, z) for r, z in reversed(globe)]
    fs = m.lathe(inner, seg=24)
    m.slot = 0
    # the guard: four bowed wires and two rings
    m.cur = WIRE
    for k in range(4):
        a = math.radians(45 + 90 * k)
        pts = []
        for i in range(10):
            t = i / 9
            zz = 0.108 + 0.112 * t
            rr = 0.052 + 0.016 * math.sin(math.pi * t) + 0.008 * (1 - t)
            pts.append((rr * math.cos(a), rr * math.sin(a), zz))
        m.tube(pts, 0.0016, seg=6)
    for zz, rr in ((0.152, 0.0745), (0.205, 0.064)):
        # an open loop with a 1 mm gap: a ring closed on itself folds its UV island over itself
        pts = [(rr * math.cos(2 * math.pi * i / 24 * 0.997), rr * math.sin(2 * math.pi * i / 24 * 0.997), zz) for i in range(25)]
        m.tube(pts, 0.0016, seg=6)
    # the top cap: a vented hood over the chimney, a dome above it
    m.cur = PAINT
    m.lathe([(0.032, 0.219), (0.04, 0.224), (0.058, 0.228), (0.06, 0.233), (0.055, 0.236), (0.042, 0.244), (0.036, 0.252),
             (0.036, 0.258), (0.028, 0.262), (0.016, 0.268), (0.0, 0.27)], seg=24)
    # the air tubes: up from the fount, over and into the cap
    m.cur = TIN
    for sx in (-1, 1):
        path = [(sx * TUBE_X, 0.0, 0.05), (sx * TUBE_X, 0.0, 0.22)]
        path += G.arc((sx * (TUBE_X - 0.018), 0.0, 0.22), 0.018, 0 if sx > 0 else 180, 90, 5)[1:]
        path += [(sx * 0.038, 0.0, 0.238)]
        m.tube(path, 0.0072, seg=10)
        # the bail's pivot lug on each tube
        m.box((sx * (TUBE_X + 0.006) - 0.002, -0.005, 0.2), (sx * (TUBE_X + 0.006) + 0.002, 0.005, 0.214), bevel=0.0008)
    # the bail: one wire loop standing up, a rolled tin grip in the middle
    m.cur = WIRE
    pts = []
    for i in range(21):
        a = math.radians(180 * i / 20)
        pts.append((-(TUBE_X + 0.008) * math.cos(a), 0.0, 0.207 + 0.15 * math.sin(a)))
    m.tube(pts, 0.0022, seg=6)
    m.cur = TIN
    m.tube([(-0.03, 0.0, 0.3545), (0.03, 0.0, 0.3545)], 0.0055, seg=10)
    return m.to_object("SM_HandLanternLit_LOD0" if lit else "SM_HandLantern_LOD0", smooth_angle=40.0)


# ------------------------------------------------------------------ shading

def shader(s):
    S = s
    srgb = G.srgb
    z = S.z
    paint, tin, brass, wire, flame, wick = (S.zm(k) for k in (PAINT, TIN, BRASS, WIRE, FLAME, WICK))
    edge = S.edge(0.002)
    cav = S.cavity(0.012)
    n1 = S.noise(60.0, None, 8.0, 0.7, 0.3)
    n2 = S.noise(140.0, None, 5.0, 0.6)
    n3 = S.noise(400.0, None, 4.0, 0.5)
    wear = S.add(S.mul(edge, 0.5), S.mul(S.ss(0.02, 0.0, z), 0.4), S.mul(S.ss(0.33, 0.36, z), 0.4))
    chip = S.ss(0.62, 0.66, S.add(S.mul(n1, 0.9), S.mul(wear, 0.45)))
    rusty = S.ss(0.45, 0.7, n2)
    red = S.mix(srgb("#6E2620"), srgb("#83332A"), S.noise(18.0))
    red = S.mix(red, srgb("#58241E"), S.mul(S.ss(0.5, 0.8, n2), 0.4))
    tinplate = S.mix(srgb("#8D8A82"), srgb("#A8A59C"), n3)
    rust = S.mix(srgb("#5E3420"), srgb("#86512F"), n2)
    bare = S.mix(tinplate, rust, rusty)
    col = S.mix(red, bare, chip)
    # soot: the cap and the top of everything above the flame, streaked up the inside of the hood
    soot = S.mul(S.ss(0.2, 0.26, z), S.ss(0.3, 0.6, S.add(n1, S.mul(S.ss(0.215, 0.24, z), 0.5))))
    col = S.mix(col, srgb("#16130F"), S.mul(soot, 0.85))
    col = S.mix(col, S.mix(tinplate, rust, S.ss(0.3, 0.6, n2)), tin)
    col = S.mix(col, S.mix(srgb("#5F4B2A"), srgb("#9B7F48"), S.add(S.mul(edge, 0.6), S.mul(n3, 0.4))), brass)
    col = S.mix(col, S.mix(srgb("#3A3530"), srgb("#5E3A25"), S.ss(0.35, 0.65, n2)), wire)
    col = S.mix(col, srgb("#0E0C0A"), wick)
    col = S.mix(col, srgb("#1A1612"), S.mul(cav, 0.7))
    # dents (normal only) and grime in the fount's rolled rim
    dents = S.ss(0.05, 0.0, S.voronoi(28.0))
    h = S.add(S.mul(chip, -0.5), S.mul(dents, -0.6, S.ss(0.09, 0.0, z)), S.mul(n3, 0.12), S.mul(S.mul(rusty, S.inv(paint)), 0.2))
    rough = S.add(S.mul(paint, S.add(0.5, S.mul(chip, 0.2), S.mul(soot, 0.3))), S.mul(tin, S.add(0.45, S.mul(rusty, 0.35))),
                  S.mul(brass, 0.42), S.mul(wire, 0.7), S.mul(wick, 0.95), S.mul(flame, 0.9))
    metal = S.add(S.mul(paint, chip, S.inv(rusty)), S.mul(tin, S.inv(rusty), 0.9), S.mul(brass, 0.9), S.mul(wire, 0.3))
    # the flame: a blue root, a white-yellow core, an orange skin
    fr = S.ss(0.124, 0.13, z)
    core = S.mix(srgb("#3A4E8C"), srgb("#FFE2A2"), fr)
    core = S.mix(core, srgb("#F2A13A"), S.ss(0.14, 0.16, z))
    col = S.mix(col, core, flame)
    emit = S.mul(flame, 1.0)
    emit_c = S.mix((0, 0, 0), core, emit)
    out = S.finish(col, rough, metal, h, 0.0003, emit=emit_c)
    return out


def glass_textures(tex_dir, size=512):
    """The globe's glass (lathe UVs: u round, v up): clear at the bottom, smoked toward the top, a soot crown, drips."""
    rng = np.random.default_rng(1949)
    v, u = np.mgrid[0:size, 0:size].astype(np.float32) / size
    noise = np.zeros_like(u)
    for _ in range(10):
        fx, fy = rng.integers(1, 9), rng.integers(1, 6)
        noise += np.sin(2 * np.pi * (fx * u) + rng.random() * 6.28) * np.sin(np.pi * fy * v + rng.random() * 6.28) / 10
    noise = (noise - noise.min()) / (noise.max() - noise.min())
    soot = np.clip((v - 0.55) / 0.35, 0, 1) ** 1.3 + np.clip((noise - 0.6) * 1.5, 0, 1) * v
    soot = np.clip(soot, 0, 1)
    streak = np.clip(np.sin(2 * np.pi * 37 * u) * 0.5 + 0.5, 0, 1) ** 6 * np.clip(v - 0.3, 0, 1)
    soot = np.clip(soot + streak * 0.3, 0, 1)
    glass = np.array(G.srgb("#B9BDB2"))
    sootc = np.array(G.srgb("#17140F"))
    rgb = glass * (1 - soot[..., None]) + sootc * soot[..., None]

    def to_srgb(x):
        x = np.clip(x, 0, 1)
        return np.where(x <= 0.0031308, x * 12.92, 1.055 * np.power(x, 1 / 2.4) - 0.055)

    alpha = np.clip(0.12 + soot * 0.8, 0, 1)
    G.save_png(Path(tex_dir) / "T_HandLanternGlass_A.png", np.dstack([to_srgb(rgb), alpha]).astype(np.float32), True)
    ms = np.dstack([np.zeros_like(u)] * 3 + [np.clip(0.92 - soot * 0.6, 0, 1)])
    G.save_png(Path(tex_dir) / "T_HandLanternGlass_MS.png", ms.astype(np.float32), False)


PROVENANCE = {"tool": "Blender 4.2 LTS (procedural, scripted by Claude: blender/scripts/kit/golden/lantern.py)", "plan": "n/a",
              "licence": "own work", "prompt": "none (no AI generation)",
              "human_edits": "golden asset (Day 45): generic tubular storm lantern modelled to real dimensions; textures baked "
                             "from procedural shading"}


def globe_uv(obj):
    """The globe's faces map u round, v up into the glass texture."""
    me = obj.data
    zones = np.zeros(len(me.polygons), dtype=np.int32)
    me.attributes["hl_zone"].data.foreach_get("value", zones)
    uv = me.uv_layers.active.data
    for p in me.polygons:
        if zones[p.index] != GLASS:
            continue
        cx = sum(me.vertices[v].co.x for v in p.vertices) / len(p.vertices)
        cy = sum(me.vertices[v].co.y for v in p.vertices) / len(p.vertices)
        ac = math.atan2(cy, cx)
        inner = p.normal.x * cx + p.normal.y * cy < 0          # the inside shell: one whole tile over (same texels, no overlap)
        for li in p.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            a = math.atan2(co.y, co.x)
            if a - ac > math.pi:
                a -= 2 * math.pi
            elif ac - a > math.pi:
                a += 2 * math.pi
            uv[li].uv = (a / (2 * math.pi) + 0.5 + (1.0 if inner else 0.0), (co.z - 0.104) / 0.118)


def build(lit, size, bake):
    G.reset()
    obj = lantern(lit)
    obj.data.materials.append(G.material("HandLantern"))
    obj.data.materials.append(G.material("HandLanternGlass"))
    G.unwrap([obj], margin=0.004, angle=30.0)
    globe_uv(obj)
    if bake:
        G.bake([obj], shader, "HandLantern", size, kinds=("A", "N", "MS", "E", "AO"))
        glass_textures(G.TEX)
        for mname in ("M_HandLantern", "M_HandLanternGlass"):
            mm = bpy.data.materials[mname]
            for n in list(mm.node_tree.nodes):
                if n.type == "TEX_IMAGE":
                    mm.node_tree.nodes.remove(n)
            G.material(mname[2:])
    return obj


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    ap.add_argument("--bake", action="store_true")
    ap.add_argument("--size", type=int, default=1024)
    a = ap.parse_args(argv)
    # one build (lit: it holds every part) unwrapped and baked once; the dead lantern is the same mesh without the
    # flame, so both share the atlas exactly
    obj = build(True, a.size, a.bake)
    bpy.context.scene["hl_provenance"] = json.dumps(PROVENANCE)
    print(f"[lantern] SM_HandLanternLit: {G.tris(obj)} tris")
    bpy.ops.wm.save_as_mainfile(filepath=str(Path(a.out) / "SM_HandLanternLit.blend"))
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    zl = bm.faces.layers.int["hl_zone"]
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f[zl] == FLAME], context="FACES")
    bm.to_mesh(obj.data)
    bm.free()
    obj.name = obj.data.name = "SM_HandLantern_LOD0"
    print(f"[lantern] SM_HandLantern: {G.tris(obj)} tris")
    bpy.ops.wm.save_as_mainfile(filepath=str(Path(a.out) / "SM_HandLantern.blend"))

if __name__ == "__main__":
    main()
