"""Golden asset: the iron ward bed (SM_BedFrame), research/27 Day 45. Supersedes the Poly Haven scan (old_bed_frame).

A 1950s hospital ward bed: head and foot frames of bent 32 mm steel tube with 16 mm infill rods, angle-iron side rails,
a woven wire link spring on tension springs (sagging in the middle: forty years of patients), and four swivel castors
with worn rubber tyres. Cream enamel, chipped to black iron, rust bleeding down from every chip, heavier toward the
floor; grime in the joints, dust on the top rails, the head rail worn by hands.

Kit axes: length along Y with the head at +Y (as the scan was, so the dressing's yaws still hold), origin at the floor,
centred. Footprint 0.92 x 2.0 m; the spring top sits under SM_Mattress at 0.43 m (the dressing raises it 0.43).
Two materials: WardBed (own 2048 atlas) and WardBedSpring (a tiling cut-out of the link mesh, seen from under the bed
when you hide there).

    blender -b --factory-startup -P blender/scripts/kit/golden/bed.py -- --out blender/kit [--bake] [--size 2048]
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

ENAMEL, ANGLE, TYRE, CASTOR, SPRING, MESH = range(6)
PX, PY = 0.445, 0.975            # post centres
R_POST, R_ROD = 0.016, 0.0075


def u_frame(m, y, top, rods):
    """A head or foot frame: one bent tube (post, top rail, post), a lower rail, vertical infill rods."""
    bend = 0.085
    path = [(-PX, y, 0.118), (-PX, y, 0.5), (-PX, y, top - bend)]
    path += G.arc((-PX + bend, y, top - bend), bend, 180, 90, 7)[1:]
    path += [(-PX + bend + 0.2, y, top), (PX - bend - 0.2, y, top)]
    path += G.arc((PX - bend, y, top - bend), bend, 90, 0, 7)
    path += [(PX, y, 0.5), (PX, y, 0.118)]
    m.tube(path, R_POST, seg=16)
    m.tube([(-PX + R_POST * 0.6, y, 0.5), (PX - R_POST * 0.6, y, 0.5)], 0.0125, seg=12, cap0=False, cap1=False)
    m.tube([(-PX + R_POST * 0.6, y, top - 0.16), (PX - R_POST * 0.6, y, top - 0.16)], 0.0105, seg=12, cap0=False, cap1=False)
    for k in range(rods):
        x = -PX + bend + (2 * (PX - bend)) * (k + 0.5) / rods
        m.tube([(x, y, 0.5 + 0.008), (x, y, top - 0.006)], R_ROD, seg=8, cap0=False, cap1=False)


def castor(m, x, y):
    m.cur = CASTOR
    m.lathe([(0.0, 0.121), (0.019, 0.121), (0.019, 0.098), (0.026, 0.096), (0.026, 0.089), (0.0, 0.089)], seg=14,
            centre=(x, y, 0.0))
    # fork: two cheeks either side of the wheel, trailing toward the bed's centre line
    tr = -0.018 if y > 0 else 0.018
    for sx in (-1, 1):
        m.box((x + sx * 0.0145 - 0.0015, y - 0.012 + tr * 0.5, 0.034), (x + sx * 0.0145 + 0.0015, y + 0.012 + tr * 0.5, 0.09), bevel=0.001)
    # the wheel: tyre and hub, axle along X
    m.cur = TYRE
    fs = m.lathe([(0.012, -0.0125), (0.03, -0.0125), (0.0355, -0.0095), (0.0375, -0.004), (0.0375, 0.004), (0.0355, 0.0095),
                  (0.03, 0.0125), (0.012, 0.0125)], seg=18, cap0=True, cap1=True)
    m.move(fs, Matrix.Rotation(math.radians(90), 3, "Y"), (x, y + tr, 0.0375))
    m.cur = CASTOR
    fs = m.tube([(-0.0155, 0, 0), (0.0155, 0, 0)], 0.0045, seg=8)
    m.move(fs, None, (x, y + tr, 0.0375))


def bed():
    m = G.Mesh()
    m.cur = ENAMEL
    u_frame(m, PY, 1.18, 9)
    u_frame(m, -PY, 0.84, 9)
    # angle-iron side rails and end rails (L 40 x 40 x 4): vertical flange outside, the ledge inward
    m.cur = ANGLE
    L = [(0.0, 0.0), (0.04, 0.0), (0.04, 0.004), (0.004, 0.004), (0.004, 0.04), (0.0, 0.04)]
    for sx in (-1, 1):
        # u: inward (toward the centre), v: up; the length runs along Y
        prof = L if sx > 0 else [(q[0], q[1]) for q in L]
        m.extrude(prof, (sx * (PX + 0.006), 0, 0.362), (-sx, 0, 0), (0, 0, 1), -PY + R_POST, PY - R_POST)
    for sy in (-1, 1):
        m.extrude(L, (0, sy * (PY - R_POST - 0.004), 0.362), (0, -sy, 0), (0, 0, 1), -PX + 0.01, PX - 0.01)
    # tension springs from the end rails to the link mesh
    m.cur = SPRING
    for sy in (-1, 1):
        for k in range(10):
            x = -0.38 + 0.76 * k / 9
            y0, y1 = sy * (PY - R_POST - 0.03), sy * 0.875
            m.tube([(x, y0, 0.392), (x, (y0 + y1) / 2, 0.392), (x, y1, 0.386)], 0.0055, seg=6)
    for sx in (-1, 1):
        for k in range(14):
            y = -0.8 + 1.6 * k / 13
            m.tube([(sx * (PX - 0.03), y, 0.392), (sx * 0.395, y, 0.388 - 0.006 * (1 - (y / 0.88) ** 2))], 0.0045, seg=6)
    # the woven link mesh: a sagging sheet (cut-out material, both faces drawn)
    m.slot, m.cur = 1, MESH
    nx, ny = 6, 14
    def sag(x, y):
        return 0.388 - 0.028 * (1 - (x / 0.4) ** 2) * (1 - (y / 0.875) ** 2)
    for i in range(nx):
        for j in range(ny):
            xa, xb = -0.395 + 0.79 * i / nx, -0.395 + 0.79 * (i + 1) / nx
            ya, yb = -0.875 + 1.75 * j / ny, -0.875 + 1.75 * (j + 1) / ny
            m.face([(xa, ya, sag(xa, ya)), (xb, ya, sag(xb, ya)), (xb, yb, sag(xb, yb)), (xa, yb, sag(xa, yb))], normal=(0, 0, 1))
    m.slot = 0
    for x in (-PX, PX):
        for y in (-PY, PY):
            castor(m, x, y)
    return m.to_object("SM_BedFrame_LOD0", smooth_angle=40.0)


# ------------------------------------------------------------------ shading

def shader(s):
    S = s
    srgb = G.srgb
    z = S.z
    enamel, angle, tyre, castor, spring = (S.zm(k) for k in (ENAMEL, ANGLE, TYRE, CASTOR, SPRING))
    painted = S.add(enamel, angle)
    edge = S.edge(0.003)
    cav = S.cavity(0.03)
    low = S.ss(0.45, 0.05, z)
    top_rail = S.add(S.mul(S.ss(1.1, 1.16, z)), S.mul(S.ss(0.78, 0.82, z), S.ss(0.9, 0.86, z), S.ss(-0.5, -0.6, S.y)))
    n1 = S.noise(22.0, None, 8.0, 0.7, 0.4)
    n2 = S.noise(55.0, None, 5.0, 0.6)
    n3 = S.noise(140.0, None, 4.0, 0.5)

    def chips_at(dz):
        p = S.vec(S.x, S.y, S.m("ADD", z, dz))
        n = S.noise(22.0, p, 8.0, 0.7, 0.4)
        nf = S.noise(6.0, p, 6.0, 0.65, 0.4)
        flake = S.ss(0.66, 0.68, S.add(S.mul(nf, 0.9), S.mul(low, 0.2), S.mul(angle, 0.08)))
        return S.clamp(S.add(flake, S.ss(0.6, 0.63, S.add(S.mul(n, 0.9), S.mul(edge, 0.35), S.mul(low, 0.4), S.mul(top_rail, 0.15), S.mul(angle, 0.12)))))

    chip = chips_at(0.0)
    # rust runs down from the chips above (sampled a little higher), a vertical bleed under each one
    bleed = S.clamp(S.add(S.mul(chips_at(0.012), 0.7), S.mul(chips_at(0.03), 0.5), S.mul(chips_at(0.06), 0.3)))
    bleed = S.mul(bleed, S.ss(0.3, 0.6, S.noise(8.0, S.scale3(40.0, 40.0, 4.0), 3.0)))
    cream = S.mix(srgb("#BDB298"), srgb("#CBC1A8"), S.noise(9.0, None, 3.0))
    cream = S.mix(cream, srgb("#A99C7C"), S.mul(S.ss(0.5, 0.8, n2), 0.35))           # yellowed, uneven
    cream = S.mix(cream, srgb("#8F8572"), S.mul(S.ss(0.4, 0.75, S.noise(2.0, None, 4.0)), 0.45))   # grime film
    iron = S.mix(srgb("#2B241F"), srgb("#4A3326"), n3)
    rust = S.mix(srgb("#6B3F25"), srgb("#8A5534"), n2)
    col = S.mix(cream, rust, S.mul(bleed, S.inv(chip), 0.65))
    rim = S.ss(0.5, 0.6, S.add(S.mul(n1, 0.9), S.mul(edge, 0.35), S.mul(low, 0.4)))          # a rust halo round each chip
    col = S.mix(col, rust, S.mul(rim, S.inv(chip), 0.6))
    col = S.mix(col, iron, chip)
    col = S.mix(col, rust, S.mul(chip, S.ss(0.4, 0.7, n2)))
    col = S.mix(col, rust, S.mul(low, S.ss(0.4, 0.7, n1), 0.8))                       # the bottom of the posts
    # dust on the tops, grime in the joints
    up = S.ss(0.5, 0.9, S.xyz(S.geo.outputs["Normal"])[2])
    col = S.mix(col, srgb("#7D776A"), S.mul(up, S.ss(0.4, 0.7, n2), 0.35, painted))
    col = S.mix(col, srgb("#1C1813"), S.mul(cav, 0.75))
    # castors: rusty steel, rubber tyres worn grey on the tread
    steel = S.mix(srgb("#3E352D"), srgb("#6E4A30"), S.ss(0.35, 0.7, n2))
    tread = S.ss(0.0, 1.0, S.edge(0.006))
    rubber = S.mix(srgb("#1D1C1A"), srgb("#3D3B37"), S.add(S.mul(n3, 0.4), S.mul(tread, 0.5)))
    spring_c = S.mix(srgb("#5A544B"), srgb("#6C4229"), S.ss(0.4, 0.65, n2))
    col = S.mix(col, steel, castor)
    col = S.mix(col, rubber, tyre)
    col = S.mix(col, spring_c, spring)
    r_enamel = S.add(0.5, S.mul(n3, 0.12), S.mul(up, 0.25), S.mul(chip, 0.3), S.mul(bleed, 0.25))
    r_enamel = S.m("SUBTRACT", r_enamel, S.mul(top_rail, 0.08))
    rough = S.add(S.mul(painted, r_enamel), S.mul(castor, 0.72), S.mul(tyre, S.add(0.82, S.mul(tread, -0.12))), S.mul(spring, 0.7))
    metal = S.add(S.mul(painted, chip, S.inv(S.ss(0.4, 0.7, n2)), 0.5), S.mul(castor, S.inv(S.ss(0.35, 0.7, n2)), 0.6),
                  S.mul(spring, 0.4))
    h = S.add(S.mul(chip, -0.6), S.mul(rim, -0.1), S.mul(n3, 0.08), S.mul(S.ss(0.55, 0.8, n2), 0.15, S.add(castor, spring)))
    h = S.add(h, S.mul(S.ss(0.03, 0.0, S.voronoi(90.0)), -0.3, painted, low))       # pitting near the floor
    return S.finish(col, rough, metal, h, 0.0005)


def spring_textures(tex_dir, size=512):
    """The woven link mesh, tiling (0.25 m per tile): diamond links of 2.5 mm wire, galvanising gone to rust in
    patches; alpha is the wire (cut-out). Numpy, own work."""
    rng = np.random.default_rng(1957)
    v, u = np.mgrid[0:size, 0:size].astype(np.float32) / size
    links = 6                                               # 6 x 6 diamonds per tile
    a = (u + v) * links
    b = (u - v) * links
    da = np.abs((a % 1.0) - 0.5)
    db = np.abs((b % 1.0) - 0.5)
    wire_w = 0.06
    wa = np.clip(1 - (0.5 - da - 0.0) / wire_w, 0, 1)
    wb = np.clip(1 - (0.5 - db - 0.0) / wire_w, 0, 1)
    wire = np.maximum(wa, wb)
    # periodic blotches: sum of a few sines with integer frequencies keeps the tile seamless
    blot = np.zeros_like(u)
    for _ in range(6):
        fx, fy = rng.integers(1, 5), rng.integers(1, 5)
        ph = rng.random() * 6.28
        blot += np.sin(2 * np.pi * (fx * u + fy * v) + ph)
    blot = (blot - blot.min()) / (blot.max() - blot.min())
    zinc, rustc = np.array(G.srgb("#6E6A62")), np.array(G.srgb("#6A3E24"))
    rr = np.clip((blot - 0.45) * 3.0, 0, 1)[..., None]
    rgb = zinc * (1 - rr) + rustc * rr
    shade = (0.55 + 0.45 * (1 - np.minimum(da, db) * 2))[..., None]       # rounder wire: darker at the crossings
    rgb = rgb * shade

    def to_srgb(x):
        x = np.clip(x, 0, 1)
        return np.where(x <= 0.0031308, x * 12.92, 1.055 * np.power(x, 1 / 2.4) - 0.055)

    col = np.dstack([to_srgb(rgb), wire])
    G.save_png(Path(tex_dir) / "T_WardBedSpringCutout_A.png", col.astype(np.float32), True)
    ms = np.dstack([0.35 * (1 - rr[..., 0]), 0.35 * (1 - rr[..., 0]), 0.35 * (1 - rr[..., 0]), 0.42 - 0.2 * rr[..., 0]])
    G.save_png(Path(tex_dir) / "T_WardBedSpringCutout_MS.png", ms.astype(np.float32), False)


PROVENANCE = {"tool": "Blender 4.2 LTS (procedural, scripted by Claude: blender/scripts/kit/golden/bed.py)", "plan": "n/a",
              "licence": "own work", "prompt": "none (no AI generation)",
              "human_edits": "golden asset (Day 45): 1950s iron ward bed modelled to real dimensions (supersedes the Poly Haven "
                             "old_bed_frame scan); textures baked from procedural shading"}


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    ap.add_argument("--bake", action="store_true")
    ap.add_argument("--size", type=int, default=2048)
    a = ap.parse_args(argv)
    G.reset()
    obj = bed()
    obj.data.materials.append(G.material("WardBed"))
    obj.data.materials.append(G.material("WardBedSpringCutout"))
    G.unwrap([obj], margin=0.003, angle=40.0)
    # the link mesh tiles: 0.25 m per repeat, planar from above
    G.planar_uv(obj, MESH, (1, 0, 0), (0, 1, 0), (-0.395, -0.875, 0), 0.25, 0.25, (0, 0, 1, 1))
    if a.bake:
        G.bake([obj], shader, "WardBed", a.size)
        spring_textures(G.TEX)
        for mname in ("M_WardBed", "M_WardBedSpringCutout"):
            mm = bpy.data.materials[mname]
            for n in list(mm.node_tree.nodes):
                if n.type == "TEX_IMAGE":
                    mm.node_tree.nodes.remove(n)
            G.material(mname[2:])
    bpy.context.scene["hl_provenance"] = json.dumps(PROVENANCE)
    print(f"[bed] SM_BedFrame: {G.tris(obj)} tris")
    bpy.ops.wm.save_as_mainfile(filepath=str(Path(a.out) / "SM_BedFrame.blend"))


if __name__ == "__main__":
    main()
