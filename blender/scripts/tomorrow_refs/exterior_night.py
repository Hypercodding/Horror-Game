"""Harrow Court from the wet street at night: a 1964 five-storey brick municipal block with exposed concrete floor
bands, the central stair core with its two tall slit windows, a few lit flats, low-pressure sodium street lights,
rain on the setts and flags, the harbour faint beyond the end of the block, down the hill.

    blender -b --factory-startup -P blender/scripts/tomorrow_refs/exterior_night.py -- [--preview]

Seen from the side street opposite, about 26 m away (a 28 mm lens at eye height).
"""
import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import lib  # noqa: E402
from lib import box, cyl, plane, text  # noqa: E402

sc = lib.setup(samples=256, exposure=0.3, world_rgb=(0, 0, 0))
lib.hdri_world("kloppenheim_07_puresky", strength=0.25, rot_z=140, tint=(1.0, 0.72, 0.5))
SLOPE = 3.4      # degrees, the main street falls toward +x (down to the harbour)
R = lib.RNG

M = {}
M["brick"] = lib.pbr("M_Brick", "red_brick_03", size=1.0, tint=(0.62, 0.5, 0.45), grime=0.6, sat=0.8)
M["brickcore"] = lib.pbr("M_BrickCore", "red_brick_03", size=1.0, tint=(0.42, 0.34, 0.31), grime=0.6, sat=0.7)
M["band"] = lib.pbr("M_ConcreteBand", "concrete_wall_008", size=2.0, tint=(0.7, 0.68, 0.64), grime=0.8)
M["frame"] = lib.basic("M_WinFrame", lib.hexc("#d6d2c6"), rough=0.4, grime=0.7)
M["glass"] = lib.glass("M_WinGlass", (0.85, 0.88, 0.86), rough=0.02, dirt=0.08)
M["setts"] = lib.pbr("M_Setts", "cobblestone_01", size=2.4, tint=(0.65, 0.62, 0.6), wet=0.9, wet_scale=0.35)
M["flags"] = lib.pbr("M_Flags", "concrete_pavement", size=1.8, tint=(0.7, 0.7, 0.68), wet=0.7, wet_scale=0.5)
M["kerb"] = lib.pbr("M_Kerb", "concrete_wall_008", size=1.0, tint=(0.5, 0.5, 0.5), wet=0.6)
M["terrace"] = lib.pbr("M_Terrace", "red_brick_03", size=1.0, tint=(0.38, 0.33, 0.3), grime=0.8, sat=0.6)
M["iron"] = lib.basic("M_Iron", (0.02, 0.02, 0.02), rough=0.5, grime=0.3)
M["lampconc"] = lib.pbr("M_LampColumn", "concrete_wall_008", size=1.0, tint=(0.55, 0.55, 0.52), grime=0.5)

# ---------------------------------------------------------------- ground: one tilted frame for the street level
ground = bpy.data.objects.new("GroundFrame", None)
bpy.context.collection.objects.link(ground)
ground.rotation_euler = (0, math.radians(SLOPE), 0)


def g(o):
    o.parent = ground
    return o


g(box("MainRoad", (140, 7.0, 0.2), (0, -6.5, -0.1), mat=M["setts"], bevel=0))
g(box("PavementNear", (140, 3.0, 0.32), (0, -1.5, -0.04), mat=M["flags"], bevel=0))
g(box("PavementFar", (60, 2.6, 0.32), (-34, -11.3, -0.04), mat=M["flags"], bevel=0))
g(box("PavementFarR", (60, 2.6, 0.32), (34, -11.3, -0.04), mat=M["flags"], bevel=0))
g(box("SideRoad", (8.0, 40, 0.2), (-1.0, -32.5, -0.1), mat=M["setts"], bevel=0))
g(box("SidePaveL", (2.2, 40, 0.32), (-6.1, -32.5, -0.04), mat=M["flags"], bevel=0))
g(box("SidePaveR", (2.2, 40, 0.32), (4.1, -32.5, -0.04), mat=M["flags"], bevel=0))
for nm_, dims, loc in (("KerbN", (140, 0.15, 0.3), (0, -3.0, -0.0)), ("KerbF1", (60, 0.15, 0.3), (-34, -10.0, 0)),
                       ("KerbF2", (60, 0.15, 0.3), (34, -10.0, 0)), ("KerbSL", (0.15, 40, 0.3), (-5.0, -32.5, 0)),
                       ("KerbSR", (0.15, 40, 0.3), (3.0, -32.5, 0))):
    g(box(nm_, dims, loc, mat=M["kerb"], bevel=0.02))
# gutter puddles along the kerbs (standing water, mirror-flat)
water = lib.basic("M_Puddle", (0.01, 0.01, 0.012), rough=0.06, spec=0.5)
for i in range(14):
    x = R.uniform(-22, 22)
    y = R.choice((-3.35, -9.6, -14.0, -22.0))
    if y < -12:
        x = R.choice((-4.6, 2.6)) + R.uniform(-0.2, 0.2)
        dims = (R.uniform(0.4, 0.9), R.uniform(1.0, 3.0), 0.003)
    else:
        dims = (R.uniform(1.0, 3.5), R.uniform(0.3, 0.7), 0.003)
    o = g(box(f"Puddle{i}", dims, (x, y, 0.0015), rot=(0, 0, R.uniform(-5, 5)), mat=water, bevel=0))
for i in range(10):   # puddles in the dips of the setts
    o = g(cyl(f"Pool{i}", R.uniform(0.5, 1.6), 0.002, (R.uniform(-8, 8), R.uniform(-9, -4), 0.0), mat=water,
              verts=24, bevel_w=0))
    o.scale = (R.uniform(1.0, 2.2), 1, 1)
# drain grates
for x in (-6.0, 7.5):
    g(box(f"Grate{x}", (0.6, 0.35, 0.01), (x, -3.3, 0.005), mat=M["iron"], bevel=0.003))

# ---------------------------------------------------------------- Harrow Court
GF, UF, NF = 3.2, 2.9, 5
ROOF = GF + UF * (NF - 1)
PARA = ROOF + 0.9
XW = 13.0
DEPTH = 15.0
floors = [0.0] + [GF + UF * i for i in range(NF - 1)]
WIN_X = [3.6, 6.3, 9.0, 11.6]
WW, WH = 1.6, 1.45


def wing(sign):
    x0, x1 = (2.2, XW) if sign > 0 else (-XW, -2.2)
    xc, w = (x0 + x1) / 2, x1 - x0
    body = box(f"Wing{sign}", (w, DEPTH, PARA + 1.5), (xc, DEPTH / 2, (PARA - 1.5) / 2), mat=M["brick"], bevel=0)
    # one joined cutter for every window opening, a single boolean
    bm = bmesh.new()
    for fz in floors:
        for wx in WIN_X:
            cx = sign * wx
            sill = fz + (1.0 if fz == 0 else 0.85)
            v = bmesh.ops.create_cube(bm, size=1.0)["verts"]
            for vv in v:
                vv.co = Vector((cx + vv.co.x * WW, 2.8 + vv.co.y * 6.0, sill + WH / 2 + vv.co.z * WH))
    cut = lib.mesh_from_bm(f"Cut{sign}", bm)
    cut.hide_render = True
    cut.display_type = "WIRE"
    m = body.modifiers.new("Windows", "BOOLEAN")
    m.object = cut
    m.solver = "FAST"
    m.operation = "DIFFERENCE"
    # exposed concrete floor-slab bands and the parapet coping
    for fz in floors[1:] + [ROOF]:
        box(f"Band{sign}_{fz:.1f}", (w + 0.04, 0.06, 0.3), (xc, -0.03, fz + 0.05), mat=M["band"], bevel=0.008)
    box(f"Coping{sign}", (w + 0.08, 0.4, 0.12), (xc, 0.12, PARA + 0.06), mat=M["band"], bevel=0.01)
    box(f"Plinth{sign}", (w + 0.02, 0.05, 1.6), (xc, -0.025, -0.65), mat=M["band"], bevel=0.008)
    # downpipe at the wing end
    lib.tube_path(f"Downpipe{sign}", [(sign * (XW - 0.25), -0.09, PARA - 0.2), (sign * (XW - 0.25), -0.09, -1.0)],
                  0.045, M["iron"])
    box(f"Hopper{sign}", (0.2, 0.18, 0.22), (sign * (XW - 0.25), -0.1, PARA - 0.25), mat=M["iron"], bevel=0.01)


for s in (-1, 1):
    wing(s)
# gable returns visible down the hill
box("GableR", (0.3, DEPTH, PARA + 1.5), (XW + 0.15, DEPTH / 2, (PARA - 1.5) / 2), mat=M["brick"], bevel=0)

# windows: steel casements (frame, mullion, transom, opening light), concrete sills; some lit with curtains
lit = {(1, 3, 1): "curtain_warm", (-1, 2, 2): "curtain_warm", (1, 6, 0): "tv", (-1, 1, 3): "lamp",
       (1, 1, 2): "curtain_warm", (-1, 3, 4): "curtain_dim", (-1, 4, 1): "net", (1, 4, 3): "net"}
curtains = {
    "curtain_warm": lib.pbr("M_CurtWarm", "rough_linen", size=0.6, tint=(1.0, 0.62, 0.32), sat=0.0),
    "curtain_dim": lib.pbr("M_CurtDim", "rough_linen", size=0.6, tint=(0.8, 0.4, 0.25), sat=0.0),
}
for k, m in curtains.items():   # back-lit curtain: emission through the cloth
    b = m.node_tree.nodes["Principled BSDF"]
    src = b.inputs["Base Color"].links[0].from_socket
    m.node_tree.links.new(src, b.inputs["Emission Color"])
    b.inputs["Emission Strength"].default_value = 1.3 if k == "curtain_warm" else 0.6
dark_room = lib.basic("M_DarkRoom", (0.015, 0.014, 0.013), rough=0.9)
for s in (-1, 1):
    for fi, fz in enumerate(floors):
        for wi, wx in enumerate(WIN_X):
            cx = s * wx
            sill = fz + (1.0 if fz == 0 else 0.85)
            zc = sill + WH / 2
            yb = 0.11                       # glazing line, set back in the reveal
            for nm_, dims, loc in (("T", (WW, 0.06, 0.05), (cx, yb, sill + WH - 0.025)),
                                   ("B", (WW, 0.06, 0.05), (cx, yb, sill + 0.025)),
                                   ("L", (0.05, 0.06, WH), (cx - WW / 2 + 0.025, yb, zc)),
                                   ("R", (0.05, 0.06, WH), (cx + WW / 2 - 0.025, yb, zc)),
                                   ("M", (0.035, 0.05, WH), (cx - WW * 0.18, yb, zc)),
                                   ("X", (WW, 0.05, 0.035), (cx, yb, sill + WH * 0.72))):
                box(f"W{s}{fi}{wi}{nm_}", dims, loc, mat=M["frame"], bevel=0.004)
            box(f"Glass{s}{fi}{wi}", (WW - 0.06, 0.006, WH - 0.06), (cx, yb + 0.02, zc), mat=M["glass"], bevel=0)
            box(f"Sill{s}{fi}{wi}", (WW + 0.16, 0.22, 0.07), (cx, -0.02, sill - 0.035), rot=(-6, 0, 0),
                mat=M["band"], bevel=0.008)
            state = lit.get((s, wi + 1, fi))
            if state in ("curtain_warm", "curtain_dim"):
                cp = plane(f"Curt{s}{fi}{wi}", WW - 0.1, WH - 0.1, (cx, yb + 0.12, zc), (0, 0, 0), curtains[state])
                lib.point(f"CurtSpill{s}{fi}{wi}", (cx, yb - 0.4, zc), energy=6 if state == "curtain_warm" else 2,
                          color=lib.kelvin(2600), radius=0.5)
            elif state == "tv":
                plane(f"Room{s}{fi}{wi}", WW + 1, WH + 1, (cx, yb + 2.5, zc), (0, 0, 0),
                      lib.emit(f"M_TVRoom{s}{fi}{wi}", (0.45, 0.6, 1.0), 2.5))
            elif state == "lamp":
                plane(f"Room{s}{fi}{wi}", WW + 1, WH + 1, (cx, yb + 3.0, zc), (0, 0, 0),
                      lib.emit(f"M_LampRoom{s}{fi}{wi}", lib.kelvin(2400), 1.2))
                lib.point(f"RoomLamp{s}{fi}{wi}", (cx + 0.4, yb + 1.5, zc - 0.2), energy=25, color=lib.kelvin(2400),
                          radius=0.15)
            elif state == "net":
                net = lib.basic(f"M_Net{s}{fi}{wi}", (0.9, 0.88, 0.82), rough=0.9, alpha=0.7)
                plane(f"Net{s}{fi}{wi}", WW - 0.1, WH - 0.1, (cx, yb + 0.1, zc), (0, 0, 0), net)
                plane(f"Room{s}{fi}{wi}", WW + 1, WH + 1, (cx, yb + 2.5, zc), (0, 0, 0),
                      lib.emit(f"M_NetRoom{s}{fi}{wi}", lib.kelvin(2800), 0.9))
            else:
                plane(f"Room{s}{fi}{wi}", WW + 1, WH + 1, (cx, yb + 1.5, zc), (0, 0, 0), dark_room)
                if R.random() < 0.5:   # drawn curtains, unlit
                    plane(f"CurtOff{s}{fi}{wi}", WW - 0.1, WH - 0.1, (cx, yb + 0.12, zc), (0, 0, 0),
                          lib.basic(f"M_CurtOff{s}{fi}{wi}", [lib.hexc("#4a3a30"), lib.hexc("#2e3a3a"),
                                                             lib.hexc("#5a4a3a")][R.randrange(3)], 0.9))

# the stair core: projecting, darker brick, two continuous slit windows, lift motor room on top
CW, CP = 4.4, 0.7
core = box("Core", (CW, DEPTH + CP, PARA + 2.6 + 1.5), (0, (DEPTH - CP) / 2, (PARA + 2.6 - 1.5) / 2),
           mat=M["brickcore"], bevel=0)
bm = bmesh.new()
for sx in (-0.85, 0.85):
    v = bmesh.ops.create_cube(bm, size=1.0)["verts"]
    for vv in v:
        vv.co = Vector((sx + vv.co.x * 0.36, vv.co.y * 2.0, (GF + 0.6 + ROOF - 0.3) / 2 + vv.co.z * (ROOF - 0.3 - GF - 0.6)))
cut = lib.mesh_from_bm("CoreCut", bm)
cut.hide_render = True
mo = core.modifiers.new("Slits", "BOOLEAN")
mo.object = cut
mo.operation = "DIFFERENCE"
mo.solver = "FAST"
stair_lit = {0: True, 1: True, 2: False, 3: True}
for sx in (-0.85, 0.85):
    for fi in range(NF - 1):
        z0 = GF + 0.6 + fi * UF - (0.0 if fi == 0 else 0.0)
        z0 = max(GF + 0.6, GF + fi * UF + UF / 2 - 1.4)
        z1 = min(ROOF - 0.3, GF + fi * UF + UF / 2 + 1.45)
        box(f"SlitGlass{sx}{fi}", (0.34, 0.006, z1 - z0), (sx, -CP + 0.12, (z0 + z1) / 2), mat=M["glass"], bevel=0)
        box(f"SlitBar{sx}{fi}", (0.36, 0.05, 0.05), (sx, -CP + 0.1, z1), mat=M["frame"], bevel=0.003)
        on = stair_lit.get(fi, False)
        plane(f"StairIn{sx}{fi}", 0.6, z1 - z0, (sx, 0.6, (z0 + z1) / 2), (0, 0, 0),
              lib.emit(f"M_StairIn{sx}{fi}", lib.kelvin(3400) if on else (0.1, 0.1, 0.1), 0.45 if on else 0.02))
    box(f"SlitSillTop{sx}", (0.4, 0.2, 0.08), (sx, -CP - 0.02, GF + 0.56), mat=M["band"], bevel=0.008)
# concrete floor bands across the core too
for fz in floors[1:] + [ROOF]:
    box(f"CoreBand{fz:.1f}", (CW + 0.04, 0.06, 0.3), (0, -CP - 0.03, fz + 0.05), mat=M["band"], bevel=0.008)
box("CoreCoping", (CW + 0.1, 0.4, 0.12), (0, -CP + 0.15, PARA + 2.6 + 0.06), mat=M["band"], bevel=0.01)
box("CorePlinth", (CW + 0.02, 0.05, 1.6), (0, -CP - 0.025, -0.65), mat=M["band"], bevel=0.008)
# entrance: canopy, lit glazed doors, steps, name in metal letters, date stone
box("Canopy", (3.4, 1.6, 0.16), (0, -CP - 0.8, 2.85), mat=M["band"], bevel=0.01)
box("CanopyFascia", (3.4, 0.04, 0.22), (0, -CP - 1.6, 2.83), mat=lib.basic("M_Fascia", (0.12, 0.12, 0.12), 0.4),
    bevel=0.004)
cyl("CanopyLamp", 0.12, 0.08, (0, -CP - 0.9, 2.69), mat=lib.emit("M_CanopyLamp", lib.kelvin(3000), 6.0),
    bevel_w=0.02, origin="center")
lib.point("CanopyLight", (0, -CP - 0.9, 2.6), energy=40, color=lib.kelvin(3000), radius=0.12)
door_cut = box("DoorRecess", (1.8, 0.02, 2.45), (0, -CP - 0.005, 1.225), mat=lib.emit("M_LobbyGlow",
               (0.78, 0.86, 0.92), 0.8), bevel=0)
for x in (-0.9, -0.05, 0.05, 0.9):
    box(f"DoorStile{x}", (0.08, 0.05, 2.45), (x, -CP - 0.03, 1.225), mat=lib.basic("M_DoorTimber", (0.12, 0.07, 0.04),
        0.4), bevel=0.004)
for z in (0.35, 1.0, 2.4):
    box(f"DoorRail{z}", (1.8, 0.05, 0.08), (0, -CP - 0.03, z), mat=lib.basic("M_DoorTimber2", (0.12, 0.07, 0.04), 0.4),
        bevel=0.004)
lib.area("LobbySpill", (0, -CP + 0.4, 1.4), (0, -6, 0), size=(1.6, 2.0), energy=60, color=(0.78, 0.86, 0.92))
for i in range(3):
    box(f"Step{i}", (2.6 - i * 0.2, 0.35 - 0.0, 0.15), (0, -CP - 0.4 - (2 - i) * 0.3, -0.38 + i * 0.15),
        mat=M["kerb"], bevel=0.01)
letters = lib.basic("M_Letters", lib.hexc("#b8b4a8"), rough=0.35, metal=1.0, grime=0.5)
text("Name", "HARROW  COURT", 0.42, (0, -CP - 0.03, 3.35), (90, 0, 0), letters, lib.FONT_SANS, extrude=0.02)
box("DateStone", (0.6, 0.04, 0.35), (1.55, -CP - 0.02, 1.75), mat=M["band"], bevel=0.006)
text("Date", "1964", 0.11, (1.55, -CP - 0.042, 1.75), (90, 0, 0), lib.basic("M_Incised", (0.15, 0.15, 0.14), 0.8),
     lib.FONT_SANS, extrude=0.003)
# rooftop: motor-room louvre, water tank housing, TV aerials
box("Louvre", (1.2, 0.05, 0.6), (0, -CP - 0.03, PARA + 1.3), mat=lib.basic("M_Louvre", (0.06, 0.06, 0.06), 0.5),
    bevel=0.004)
box("TankHouse", (5.0, 4.0, 2.2), (-7.5, 7.0, PARA + 1.1), mat=M["brick"], bevel=0)
for ax in (-10.0, -4.0, 5.5, 9.5):
    lib.tube_path(f"Mast{ax}", [(ax, 3.0, PARA), (ax, 3.0, PARA + 3.2)], 0.025, M["iron"])
    for k in range(4):
        z = PARA + 2.4 + k * 0.22
        lib.tube_path(f"El{ax}{k}", [(ax - 0.8 + k * 0.1, 3.0, z), (ax + 0.8 - k * 0.1, 3.0, z)], 0.008, M["iron"])

# ---------------------------------------------------------------- neighbours
# uphill: a three-storey Victorian terrace continuing the street (left)
box("TerraceL", (30, 10, 13), (-XW - 0.2 - 15, 5.0, 4.5), mat=M["terrace"], bevel=0)
for i in range(9):
    for j in range(3):
        x = -XW - 1.8 - i * 3.2
        z = 1.2 + j * 3.4
        box(f"TW{i}{j}", (1.0, 0.1, 1.9), (x, -0.02, z + 0.95), mat=M["glass"], bevel=0)
        box(f"TWs{i}{j}", (1.2, 0.18, 0.1), (x, -0.06, z), mat=M["band"], bevel=0.006)
        if (i, j) in ((2, 1), (6, 0)):
            plane(f"TWl{i}{j}", 1.0, 1.9, (x, 0.2, z + 0.95), (0, 0, 0), lib.emit(f"M_TWl{i}{j}", lib.kelvin(2500), 1.5))
# the side street's terraces framing the view (dark, one lit window)
box("SideL", (4, 26, 9), (-9.2, -27.5, 3.5), mat=M["terrace"], bevel=0)
box("SideR", (4, 22, 9), (7.4, -36.0, 3.5), mat=M["terrace"], bevel=0)
# the corner shop (one storey, flat roof, shuttered) on the right of the junction
box("Shop", (8.0, 10.5, 4.0), (9.6, -19.0, 1.0), mat=M["terrace"], bevel=0)
box("ShopFascia", (0.1, 9.0, 0.7), (5.55, -19.0, 3.0), mat=lib.basic("M_Fascia2", lib.hexc("#2a3a30"), 0.5, grime=0.5),
    bevel=0.01)
box("ShopShutter", (0.08, 6.0, 2.4), (5.58, -19.5, 1.35), mat=lib.pbr("M_Shutter", "rusty_painted_metal", size=1.2,
    tint=(0.4, 0.4, 0.42), grime=0.6), bevel=0.005)
g(box("BaseGround", (220, 80, 0.2), (0, -40, -0.25), mat=M["flags"], bevel=0))
for y in (-18, -22.5, -27, -31.5, -36):
    for z in (1.2, 4.5):
        box(f"SLW{y}{z}", (0.1, 1.0, 1.7), (-7.18, y, z + 0.85), mat=M["glass"], bevel=0)
        box(f"SLWs{y}{z}", (0.2, 1.2, 0.1), (-7.15, y, z), mat=M["band"], bevel=0.006)
plane("SLWlit", 1.0, 1.7, (-7.3, -22.5, 5.35), (0, 0, 90), lib.emit("M_SLWlit", lib.kelvin(2500), 1.2))
# downhill beyond the block: railings at the drop, the harbour far below and away
for i in range(40):
    x = XW + 2.5 + i * 0.12
    g(box(f"Rail{i}", (0.02, 0.02, 1.0), (x, -0.4, 0.5), mat=M["iron"], bevel=0))
g(box("RailTop", (4.8, 0.05, 0.05), (XW + 4.9, -0.4, 1.0), mat=M["iron"], bevel=0))
sea = lib.basic("M_Harbour", (0.01, 0.012, 0.015), rough=0.08, spec=0.5)
box("Harbour", (600, 400, 1), (120, 260, -26), mat=sea, bevel=0)
quay = lib.basic("M_Quay", (0.03, 0.03, 0.03), rough=0.8)
box("FarShore", (600, 80, 6), (120, 480, -22), mat=quay, bevel=0)
box("FarHill", (900, 120, 70), (150, 700, 10), rot=(0, 0, 8), mat=quay, bevel=0)
for i in range(90):   # the far side of the estuary: streets of sodium dots climbing the hill
    x = R.uniform(-100, 420)
    cyl(f"HillLight{i}", 0.6, 0.4, (x, 619 + x * 0.14 - 1.5, R.uniform(-15, 40)), (90, 0, 0),
        mat=lib.emit(f"M_Hill{i}", lib.SODIUM if R.random() < 0.8 else lib.kelvin(4000), R.uniform(40, 140)),
        verts=8, bevel_w=0, origin="center")
for i, (cx, cy, h, rot) in enumerate(((150, 140, 66, 30), (185, 175, 72, -20), (225, 150, 64, 60),
                                       (265, 190, 75, 10), (120, 210, 62, -45))):
    # portal legs, machinery house, an inclined jib with its red warning lamp
    for dx in (-3.5, 3.5):
        for dy in (-3.5, 3.5):
            box(f"CraneLeg{i}{dx}{dy}", (0.9, 0.9, h - 18), (cx + dx, cy + dy, -22 + (h - 18) / 2), mat=quay, bevel=0)
    box(f"CraneHouse{i}", (7, 8, 6), (cx, cy, -22 + h - 18 + 3), mat=quay, bevel=0)
    jib = box(f"CraneJib{i}", (1.4, 42, 1.6), (cx, cy - 18, -22 + h - 6), rot=(28, 0, rot), mat=quay, bevel=0)
    tip = Vector((0, -21, 0))
    tip.rotate(jib.rotation_euler)
    tp = Vector(jib.location) + tip
    cyl(f"CraneLamp{i}", 0.5, 0.5, tp, mat=lib.emit(f"M_CraneRed{i}", (1.0, 0.05, 0.02), 60), bevel_w=0,
        origin="center")
    lib.tube_path(f"CraneRope{i}", [tuple(tp), (tp.x, tp.y, -20)], 0.08, quay)
for i in range(70):   # quay and ship lights, sodium and white, on the far side
    x = R.uniform(25, 260)
    y = R.uniform(140, 470)
    col = lib.SODIUM if R.random() < 0.7 else lib.kelvin(4500)
    cyl(f"QLight{i}", 0.35, 0.3, (x, y, R.uniform(-22, -14)), mat=lib.emit(f"M_Q{i}", col, R.uniform(30, 120)),
        verts=8, bevel_w=0, origin="center")
# a ship at the quay with a few lit portholes
box("ShipHull", (70, 12, 9), (110, 220, -21), mat=quay, bevel=0)
box("ShipBridge", (12, 10, 8), (130, 220, -12), mat=quay, bevel=0)
for i in range(12):
    cyl(f"Port{i}", 0.3, 0.2, (85 + i * 3.5, 213.9, -18), (90, 0, 0), lib.emit("M_Port", lib.kelvin(3000), 25),
        verts=8, bevel_w=0, origin="center")
# haze: the sea fret that eats the harbour (big, thin) and a denser rain mist near the street lights
lib.fog((700, 520, 60), (120, 250, -5), density=0.0012, color=(0.85, 0.85, 0.9), anisotropy=0.2)

# ---------------------------------------------------------------- low-pressure sodium street lights (1960s concrete)


def sodium_lamp(name, x, y, facing=1, on=True, z_ground=None):
    zg = -math.tan(math.radians(SLOPE)) * x if z_ground is None else z_ground
    col = cyl(f"{name}_Col", 0.11, 7.2, (x, y, zg), mat=M["lampconc"], r2=0.075, verts=8, bevel_w=0.01)
    arm_end = (x, y + facing * 1.4, zg + 7.6)
    lib.tube_path(f"{name}_Arm", [(x, y, zg + 7.0), (x, y + facing * 0.4, zg + 7.5), arm_end], 0.04, M["lampconc"])
    lan = box(f"{name}_Lantern", (0.3, 0.9, 0.18), (x, y + facing * 1.75, zg + 7.62), rot=(facing * 4, 0, 0),
              mat=lib.basic(f"M_{name}_Lan", (0.2, 0.2, 0.2), 0.4), bevel=0.04)
    if on:
        box(f"{name}_Tube", (0.08, 0.75, 0.04), (x, y + facing * 1.75, zg + 7.5), mat=lib.emit(f"M_{name}_SOX",
            lib.SODIUM, 45), bevel=0.01)
        lib.area(f"{name}_Light", (x, y + facing * 1.75, zg + 7.45), (x, y + facing * 1.75, 0), size=(0.12, 0.8),
                 energy=2600, color=lib.SODIUM, spread=150)
    return col


sodium_lamp("LampA", -6.5, -2.6, facing=-1)
sodium_lamp("LampB", 4.6, -11.0, facing=1)
sodium_lamp("LampC", 20.0, -2.6, facing=-1)
sodium_lamp("LampD", -5.6, -24.0, facing=1, on=True)

# ---------------------------------------------------------------- street life: covered car, bins, a phone box glow
car = lib.gltf("covered_car", (-8.5, -4.3, 0.42), rot_z=180, scale=1.0)
car.rotation_euler = (0, math.radians(SLOPE), math.radians(180))
for x in (8.0, 8.8):
    lib.gltf("metal_trash_can", (x, -0.5, -0.06 * x + 0.12), rot_z=R.uniform(0, 360), scale=1.0, select=r"metal_trash_can(\.|_|$)")

# ---------------------------------------------------------------- rain streaks catching the sodium light
rain_m = lib.basic("M_Rain", (0.8, 0.8, 0.8), rough=0.0, transmission=1.0, ior=1.33, alpha=0.35)
for lamp_pos, n in (((-6.5, -4.35, 7.0), 260), ((4.6, -9.25, 6.5), 260), ((-5.6, -22.25, 6.0), 120)):
    for i in range(n):
        r = math.sqrt(R.random()) * 4.0
        a = R.uniform(0, 2 * math.pi)
        x = lamp_pos[0] + r * math.cos(a)
        y = lamp_pos[1] + r * math.sin(a)
        z = R.uniform(0.5, lamp_pos[2])
        L = R.uniform(0.25, 0.55)
        o = box(f"Rain{lamp_pos[0]}_{i}", (0.0025, 0.0025, L), (x, y, z), rot=(0, 6, 0), mat=rain_m, bevel=0)
        # fainter away from the lantern
        d = Vector((x, y, z)) - Vector((lamp_pos[0], lamp_pos[1], lamp_pos[2] + 0.5))
        o.scale = (1, 1, 1)
        o["fade"] = d.length
lib.fog((40, 26, 10), (0, -10, 4), density=0.003, color=(0.9, 0.9, 0.92), anisotropy=0.5)

lib.camera((-3.6, -26.0, 1.72), (3.0, 0.0, 1.72), lens=28, fstop=None, shift=(0.0, 0.13))
lib.finish("exterior_night")
