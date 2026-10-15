"""Golden asset: the wall trim kit (research/27 Day 44) so the walls stop reading as flat boxes.

  skirting     a glazed sanitary cove-base tile course, 152 mm: the cove sweeps the floor up into the wall (nothing
               for dirt to lodge in, as hospitals were tiled), a bullnose top; dark bottle-green glaze, 150 mm tiles
  cap rail     the dado cap where the wall tiles stop at 1.5 m: a dark liner course under a quadrant cap that covers
               the joint between the tiles and the paint above
  corner guard a painted steel angle on outside corners (openings, the rotunda's piers), 0.16-1.44 m, trolley-scarred

One profile per piece, written to blender/kit/trim_profiles.json: SaltmarshTrim.cs (the scene builder) sweeps exactly
these profiles along every wall run (mitred at corners, returned round opening jambs, stopped at door plinths), and
this script makes the same pieces as kit modules on the 0.5 m grid (SM_TrimSkirting2m / 05m, SM_TrimCapRail2m / 05m,
SM_TrimCornerGuard) for anything hand-assembled. One trim sheet for all three (T_WallTrim_*, 1024): U runs along the
piece (1.2 m per repeat, eight 150 mm tiles), V across the profile in one strip per piece; baked from procedural
shading in the sheet's own UV space (own work, no external images).

    blender -b --factory-startup -P blender/scripts/kit/golden/trim.py -- --out blender/kit [--bake] [--size 1024]
"""
from __future__ import annotations

import argparse
import json
import math
import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
import gold as G  # noqa: E402

U_LEN = 1.2                                    # metres of run per texture repeat
TILE = 0.15
STRIPS = {"skirting": (0.02, 0.32), "caprail": (0.36, 0.52), "guard": (0.56, 0.72)}
CAP_RECT = (0.0, 0.76, 1.0, 0.98)              # end caps: plain glaze body
GUARD_Z = (0.16, 1.44)


def _arc(cx, cy, r, a0, a1, n):
    return [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * k / n)), cy + r * math.sin(math.radians(a0 + (a1 - a0) * k / n))) for k in range(n + 1)]


def skirting_profile():
    """(d from the wall face, h above the floor), from the floor contact up to the wall contact."""
    cove = _arc(0.030, 0.0205, 0.0205, 270, 180, 6)
    nose = _arc(0.0, 0.1427, 0.0095, 0, 90, 6)
    return cove + [(0.0095, 0.13)] + nose


def caprail_profile():
    cap = _arc(0.0, 1.483, 0.019, -10, 90, 8)
    return [(0.0, 1.446), (0.0055, 1.4465), (0.007, 1.4485), (0.007, 1.479)] + cap


def guard_profile():
    """Closed, counter-clockwise in (a, b): the wall block is the a <= 0, b <= 0 quadrant, flanges 40 mm, 2 mm steel."""
    nose = _arc(0.0, 0.0, 0.0022, 0, 90, 4)
    return [(-0.04, 0.0), (0.0, 0.0), (0.0, -0.04), (0.0022, -0.04)] + nose + [(-0.04, 0.0022)]


def arclen(p):
    acc = [0.0]
    for a, b in zip(p, p[1:]):
        acc.append(acc[-1] + math.dist(a, b))
    return acc


def lod_indices(p, keep):
    """Indices kept at a coarser LOD (the ends always stay)."""
    return sorted({0, len(p) - 1, *keep})


def profiles():
    sk, cr = skirting_profile(), caprail_profile()
    return {
        "_doc": "Written by blender/scripts/kit/golden/trim.py; read by unity/Assets/Editor/Saltmarsh/SaltmarshTrim.cs. "
                "Points are (d from the wall face, h above the floor) in metres, from the lower wall/floor contact up to the "
                "upper wall contact. v0/v1: the piece's strip in T_WallTrim (V across the profile, by arc length); "
                "U = metres along the run / u_len. lod1/lod2: profile indices kept at LOD1 and LOD2.",
        "u_len": U_LEN,
        "cap_rect": list(CAP_RECT),
        "skirting": {"d": [round(q[0], 5) for q in sk], "h": [round(q[1], 5) for q in sk], "v0": STRIPS["skirting"][0], "v1": STRIPS["skirting"][1],
                     "lod1": lod_indices(sk, [3, 6, 7, 10]), "lod2": lod_indices(sk, [6, 7]), "cap_fan": [0.0, 0.0]},
        "caprail": {"d": [round(q[0], 5) for q in cr], "h": [round(q[1], 5) for q in cr], "v0": STRIPS["caprail"][0], "v1": STRIPS["caprail"][1],
                    "lod1": lod_indices(cr, [2, 3, 4, 7, 10]), "lod2": lod_indices(cr, [3, 4, 8]), "cap_fan": [0.0, 1.483]},
        "guard": {"z0": GUARD_Z[0], "z1": GUARD_Z[1], "flange": 0.04},
    }


# ------------------------------------------------------------------ kit modules

def sweep_module(name, prof, strip, length, lift=0.0):
    """A straight piece of `length` along X centred on the origin; the wall face is the XZ plane at y = 0, the piece
    stands on +Y. lift: the profile's lowest h moves to z = 0 (the kit's floor-contact origin rule)."""
    m = G.Mesh()
    v0, v1 = strip
    acc = arclen(prof)
    x0, x1 = -length / 2, length / 2
    h0 = prof[0][1] if lift else 0.0
    vs = []
    for (d, h), s in zip(prof, acc):
        vs.append(((x0, d, h - h0), (x1, d, h - h0), v0 + (v1 - v0) * s / acc[-1]))
    for i in range(len(prof) - 1):
        (a0, a1, va), (b0, b1, vb) = vs[i], vs[i + 1]
        dd, dh = prof[i + 1][0] - prof[i][0], prof[i + 1][1] - prof[i][1]
        m.face([a0, a1, b1, b0], normal=(0, dh, -dd))
    # end caps (the profile closed against the wall)
    for x, nx in ((x0, -1), (x1, 1)):
        pts = [(x, d, h - h0) for d, h in prof]
        if prof[-1][0] > 1e-6:
            pts.append((x, 0.0, prof[-1][1] - h0))
        if prof[0][0] > 1e-6:
            pts.append((x, 0.0, prof[0][1] - h0))
        m.face(pts, normal=(nx, 0, 0))
    obj = m.to_object(name + "_LOD0", smooth_angle=38.0)
    _module_uvs(obj, prof, strip, h0)
    return obj


def _module_uvs(obj, prof, strip, h0):
    """U along X (metres / U_LEN), V by arc length across the profile, caps into CAP_RECT."""
    me = obj.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active.data
    acc = arclen(prof)
    pts = [(d, h - h0) for d, h in prof]
    v0, v1 = strip
    for p in me.polygons:
        cap = abs(p.normal.x) > 0.9
        for li in p.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            if cap:
                uv[li].uv = (CAP_RECT[0] + co.y / U_LEN, CAP_RECT[1] + (CAP_RECT[3] - CAP_RECT[1]) * min(1.0, max(0.0, co.z) / 0.16))
                continue
            k = min(range(len(pts)), key=lambda i: (pts[i][0] - co.y) ** 2 + (pts[i][1] - co.z) ** 2)
            uv[li].uv = (co.x / U_LEN, v0 + (v1 - v0) * acc[k] / acc[-1])


def guard_module():
    m = G.Mesh()
    m.extrude(guard_profile(), (0, 0, 0), (1, 0, 0), (0, 1, 0), 0.0, GUARD_Z[1] - GUARD_Z[0])
    obj = m.to_object("SM_TrimCornerGuard_LOD0", smooth_angle=38.0)
    me = obj.data
    me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active.data
    prof = guard_profile()
    # V by position round the outside of the angle (one flange to the nose to the other), U up the guard
    outer = prof[3:]
    acc = arclen(outer)
    v0, v1 = STRIPS["guard"]
    for p in me.polygons:
        for li in p.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            k = min(range(len(outer)), key=lambda i: (outer[i][0] - co.x) ** 2 + (outer[i][1] - co.y) ** 2)
            if abs(p.normal.z) > 0.9:
                uv[li].uv = (CAP_RECT[0] + 0.5 + co.x / U_LEN, CAP_RECT[1] + 0.05 + co.y / U_LEN)
            else:
                uv[li].uv = ((co.z + GUARD_Z[0]) / U_LEN, v0 + (v1 - v0) * acc[k] / acc[-1])
    return obj


# ------------------------------------------------------------------ the trim sheet

def sheet_shader(s):
    """Procedural shading in the sheet's UV space: u periodic (1.2 m), v across each strip."""
    S = s
    srgb = G.srgb
    u, v, _ = S.xyz(S.uv)
    tu = S.m("MULTIPLY", u, 2 * math.pi)
    R = U_LEN / (2 * math.pi)

    def coord(sv, su=1.0):
        """A 3D point on a cylinder: periodic in u, linear in v (metres-ish)."""
        return S.vec(S.mul(S.m("COSINE", tu), R * su), S.mul(S.m("SINE", tu), R * su), S.mul(v, sv))

    def strip(a, b):
        return S.mul(S.ss(a - 0.002, a + 0.002, v), S.ss(b + 0.002, b - 0.002, v))

    sk, cr, gd = strip(*STRIPS["skirting"]), strip(*STRIPS["caprail"]), strip(*STRIPS["guard"])
    cap = S.ss(CAP_RECT[1] - 0.01, CAP_RECT[1], v)
    tile_zone = S.clamp(S.add(sk, cr, cap))
    # local v inside each strip (0 bottom of the profile, 1 top)
    lv_sk = S.clamp(S.m("DIVIDE", S.m("SUBTRACT", v, STRIPS["skirting"][0]), STRIPS["skirting"][1] - STRIPS["skirting"][0]))
    lv_cr = S.clamp(S.m("DIVIDE", S.m("SUBTRACT", v, STRIPS["caprail"][0]), STRIPS["caprail"][1] - STRIPS["caprail"][0]))
    lv_gd = S.clamp(S.m("DIVIDE", S.m("SUBTRACT", v, STRIPS["guard"][0]), STRIPS["guard"][1] - STRIPS["guard"][0]))
    # tile joints every 150 mm along the run (the cap rail's offset by half a tile)
    um = S.mul(u, U_LEN)
    j_sk = S.m("ABSOLUTE", S.m("SUBTRACT", S.m("FRACT", S.m("DIVIDE", um, TILE)), 0.5))
    j_cr = S.m("ABSOLUTE", S.m("SUBTRACT", S.m("FRACT", S.m("DIVIDE", S.m("ADD", um, TILE / 2), TILE)), 0.5))
    joint_sk = S.ss(0.485, 0.495, j_sk)
    joint_cr = S.ss(0.485, 0.495, j_cr)
    joint = S.add(S.mul(sk, joint_sk), S.mul(cr, joint_cr))
    # per-tile tone (tile index along the run, hashed through a noise lookup)
    tid = S.m("FLOOR", S.m("DIVIDE", um, TILE))
    tone = S.noise(3.0, S.vec(tid, S.mul(sk, 7.0), 0.0), 1.0, 0.5)
    n1 = S.noise(6.0, coord(6.0), 8.0, 0.65)
    n2 = S.noise(18.0, coord(18.0), 5.0, 0.6)
    n3 = S.noise(60.0, coord(60.0), 3.0, 0.5)
    # glaze: deep bottle green, nearly black, uneven; the liner of the cap rail a shade greener
    glaze = S.mix(srgb("#1F2A24"), srgb("#2C3A31"), S.add(S.mul(tone, 0.6), S.mul(n1, 0.4)))
    glaze = S.mix(glaze, srgb("#2F4236"), S.mul(cr, S.ss(0.55, 0.45, lv_cr), 0.5))
    craze = S.ss(0.015, 0.0, S.voronoi(90.0, coord(90.0), "DISTANCE_TO_EDGE"))
    # chips on the bullnose (the skirting's top, the cap's nose): the pale biscuit shows
    nose_sk = S.ss(0.8, 0.95, lv_sk)
    nose_cr = S.mul(S.ss(0.6, 0.75, lv_cr), S.ss(1.0, 0.9, lv_cr))
    chip = S.ss(0.7, 0.73, S.add(S.mul(n2, 0.85), S.mul(S.add(S.mul(sk, nose_sk), S.mul(cr, nose_cr)), 0.12), S.mul(joint, 0.08)))
    chip = S.mul(chip, tile_zone)
    biscuit = S.mix(srgb("#A89B86"), srgb("#C3B7A3"), n3)
    grout = S.mix(srgb("#2F2B25"), srgb("#3B362E"), n3)
    col = S.mix(glaze, biscuit, chip)
    col = S.mix(col, grout, joint)
    # dirt in the cove and along the floor, mop tide-marks, dust on the cap's top
    cove = S.mul(sk, S.ss(0.3, 0.0, lv_sk))
    tide = S.mul(sk, S.ss(0.42, 0.3, S.add(lv_sk, S.mul(n1, 0.18))))
    col = S.mix(col, srgb("#2B261F"), S.mul(S.add(cove, S.mul(tide, 0.5)), S.ss(0.3, 0.7, n2), 0.85))
    col = S.mix(col, srgb("#6F6A5F"), S.mul(cr, S.ss(0.65, 0.85, lv_cr), S.ss(0.4, 0.7, n2), 0.45))
    col = S.mix(col, srgb("#4A4235"), S.mul(S.ss(0.6, 0.8, S.noise(2.0, coord(30.0, 1.0), 4.0)), 0.25, tile_zone))   # old water runs
    # steel corner guard: grey paint, scratched and chipped by trolleys, screws every 300 mm on both flanges
    paint = S.mix(srgb("#4F5551"), srgb("#5D635E"), n1)
    scratches = S.ss(0.72, 0.78, S.noise(5.0, S.vec(S.mul(S.m("COSINE", tu), R * 3), S.mul(S.m("SINE", tu), R * 3), S.mul(v, 260.0)), 3.0, 0.5))
    trolley = S.mul(S.ss(0.25, 0.35, S.mul(um, 1.0)), S.ss(1.05, 0.9, S.mul(um, 1.0)))
    gchip = S.ss(0.6, 0.65, S.add(S.mul(n2, 0.8), S.mul(trolley, 0.25), S.mul(S.ss(0.42, 0.5, lv_gd), S.ss(0.58, 0.5, lv_gd), 0.3)))
    steel = S.mix(srgb("#6D6A64"), srgb("#5C3B27"), S.ss(0.45, 0.7, n3))
    gcol = S.mix(paint, steel, S.clamp(S.add(gchip, S.mul(scratches, trolley))))
    sp = S.m("ABSOLUTE", S.m("SUBTRACT", S.m("FRACT", S.m("DIVIDE", um, 0.3)), 0.5))
    screw_u = S.ss(0.03, 0.015, S.mul(sp, 0.3))
    screw_v = S.add(S.ss(0.05, 0.02, S.m("ABSOLUTE", S.m("SUBTRACT", lv_gd, 0.2))), S.ss(0.05, 0.02, S.m("ABSOLUTE", S.m("SUBTRACT", lv_gd, 0.8))))
    screw = S.mul(screw_u, screw_v, gd)
    gcol = S.mix(gcol, srgb("#2E2A25"), screw)
    col = S.mix(col, gcol, gd)
    # outside the strips (gutters): neutral dark glaze so mip bleed never shows a bright seam
    rough = S.add(S.mul(tile_zone, S.add(0.2, S.mul(n3, 0.08), S.mul(chip, 0.55), S.mul(joint, 0.6), S.mul(cove, 0.5), S.mul(craze, 0.05))),
                  S.mul(gd, S.add(0.55, S.mul(S.add(gchip, scratches), -0.15), S.mul(n2, 0.15))))
    rough = S.add(rough, S.mul(S.inv(S.clamp(S.add(tile_zone, gd))), 0.5))
    metal = S.mul(gd, S.clamp(S.add(gchip, S.mul(scratches, trolley))), S.inv(S.ss(0.45, 0.7, n3)), 0.8)
    h = S.add(S.mul(joint, -1.0), S.mul(chip, -0.6), S.mul(craze, -0.08, tile_zone), S.mul(n3, 0.05))
    h = S.add(h, S.mul(gd, S.add(S.mul(gchip, -0.4), S.mul(scratches, trolley, -0.3), S.mul(screw, 0.8))))
    return S.finish(col, rough, metal, h, 0.0012)


def bake_sheet(size):
    G.reset()
    bpy.ops.mesh.primitive_plane_add(size=1, location=(0.5, 0.5, 0))
    plane = bpy.context.active_object
    plane.name = "sheet"
    me = plane.data
    uv = me.uv_layers.active.data
    for p in me.polygons:
        for li in p.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            uv[li].uv = (co.x + 0.5, co.y + 0.5)
    me.attributes.new("hl_zone", "INT", "FACE")
    plane.data.materials.append(bpy.data.materials.new("sheet"))
    bpy.context.scene.render.bake.margin = 0
    G.bake([plane], sheet_shader, "WallTrim", size, kinds=("A", "N", "MS"), ao_mix=0.0, samples=8)


PROVENANCE = {"tool": "Blender 4.2 LTS (procedural, scripted by Claude: blender/scripts/kit/golden/trim.py)", "plan": "n/a",
              "licence": "own work", "prompt": "none (no AI generation)",
              "human_edits": "golden asset (Day 44): sanitary cove skirting, dado cap rail and steel corner guard profiles to "
                             "real 1950s hospital sizes; trim sheet baked from procedural shading"}


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    ap.add_argument("--bake", action="store_true")
    ap.add_argument("--size", type=int, default=1024)
    a = ap.parse_args(argv)
    out = Path(a.out)
    (out / "trim_profiles.json").write_text(json.dumps(profiles(), indent=1) + "\n")
    if a.bake:
        bake_sheet(a.size)
    pieces = [("SM_TrimSkirting2m", skirting_profile(), STRIPS["skirting"], 2.0, False),
              ("SM_TrimSkirting05m", skirting_profile(), STRIPS["skirting"], 0.5, False),
              ("SM_TrimCapRail2m", caprail_profile(), STRIPS["caprail"], 2.0, True),
              ("SM_TrimCapRail05m", caprail_profile(), STRIPS["caprail"], 0.5, True)]
    for name, prof, strip, length, lift in pieces + [("SM_TrimCornerGuard", None, None, None, None)]:
        G.reset()
        obj = guard_module() if prof is None else sweep_module(name, prof, strip, length, lift)
        obj.data.materials.append(G.material("WallTrim"))
        bpy.context.scene["hl_provenance"] = json.dumps(PROVENANCE)
        print(f"[trim] {name}: {G.tris(obj)} tris")
        bpy.ops.wm.save_as_mainfile(filepath=str(out / f"{name}.blend"))


if __name__ == "__main__":
    main()
