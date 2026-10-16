"""Harrow Court ground-floor lobby at night: terrazzo floor, porter's desk with the CCTV monitor (stair footage),
wall of brass letterboxes, notice board, the street door with the buzzer panel, fluorescent battens, rain walked in.

    blender -b --factory-startup -P blender/scripts/tomorrow_refs/lobby.py -- [--preview]
Needs gen/cctv.png (stairwell_lift.py --cctv) and the textures_gen.py printed matter.
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import lib  # noqa: E402
import props_own  # noqa: E402
from lib import box, cyl, plane, text  # noqa: E402

X0, X1, Y0, Y1, HT = -2.8, 2.8, 0.0, 7.6, 2.8
sc = lib.setup(samples=256, exposure=1.2, world_rgb=(0.003, 0.004, 0.006))

M = {}
M["floor"] = lib.pbr("M_Terrazzo", "terrazzo_tiles", size=2.0, tint=(0.82, 0.8, 0.76), rough_mul=0.6, sat=0.75,
                     grime=1.0)
M["tile"] = lib.pbr("M_DadoTile", "T_WallTileSmall", size=1.0, tint=lib.hexc("#d9d3bd"), rough_mul=0.6, grime=1.0)
M["paint"] = lib.pbr("M_UpperWall", "painted_plaster_wall", size=2.0, tint=lib.hexc("#b9bca6"), rough_mul=0.9,
                     normal=0.6, grime=0.55, sat=0.6)
M["ceiling"] = lib.pbr("M_Ceiling", "painted_plaster_wall", size=2.5, tint=lib.hexc("#d6d2c4"), grime=0.4, sat=0.4)
M["trim"] = lib.basic("M_TileCap", lib.hexc("#4a3528"), rough=0.25, coat=0.5, grime=0.3)
M["brass"] = lib.basic("M_Brass", lib.hexc("#a8844e"), rough=0.32, metal=1.0, rough_var=0.18, grime=0.7)
M["dark"] = lib.basic("M_Dark", (0.012, 0.011, 0.01), rough=0.6)
M["card"] = lib.basic("M_NameCard", lib.hexc("#e2dac2"), rough=0.8)
M["ink"] = lib.basic("M_Ink", (0.03, 0.03, 0.035), rough=0.5)
M["wood"] = lib.pbr("M_DeskVeneer", "wood_table_001", size=1.0, sat=0.6, tint=(0.66, 0.52, 0.38), rough_mul=0.6, coat=0.25,
                    grime=0.5)
M["door"] = lib.pbr("M_StreetDoor", "wood_table_001", size=1.4, tint=(0.38, 0.24, 0.15), rough_mul=0.6, coat=0.3,
                    grime=0.6)
M["alu"] = lib.basic("M_Alu", (0.62, 0.62, 0.6), rough=0.35, metal=1.0, rough_var=0.1, grime=0.5)
M["cork"] = lib.basic("M_Cork", lib.hexc("#8a6440"), rough=0.9, noise_bump=0.6, noise_scale=180)
M["wired"] = lib.glass("M_WiredGlass", (0.9, 0.92, 0.9), rough=0.02, dirt=0.12)

# ---------------------------------------------------------------- shell
box("Floor", (X1 - X0, Y1 - Y0, 0.1), ((X0 + X1) / 2, (Y0 + Y1) / 2, -0.05), mat=M["floor"], bevel=0)
box("Ceiling", (X1 - X0, Y1 - Y0, 0.1), ((X0 + X1) / 2, (Y0 + Y1) / 2, HT + 0.05), mat=M["ceiling"], bevel=0)
DADO = 1.35


def wall(name, a, b, openings=()):
    lib.wall(name, a, b, HT, M["paint"], openings, dado=M["tile"], dado_h=DADO, cap=M["trim"], skirt=M["trim"],
             inside=(0.0, 3.8))


DOOR_T0, DOOR_T1 = 2.85, 3.95      # along the far wall from X0 (x = 0.05 .. 1.15)
SIDE_T0, SIDE_T1 = 4.02, 4.6
wall("WallFar", (X0, Y1), (X1, Y1), [(DOOR_T0, DOOR_T1, 0, 2.3), (SIDE_T0, SIDE_T1, 0.45, 2.3)])
wall("WallLeft", (X0, Y0), (X0, Y1), [])
wall("WallRight", (X1, Y1), (X1, Y0), [(0.75, 1.6, 0, 2.05)])     # porter's flat door (G1)
wall("WallBack", (X1, Y0), (X0, Y0), [(1.8, 3.8, 0, 2.4)])         # opening to the stair core

# ---------------------------------------------------------------- street door, side light, outside
dx0, dx1 = X0 + DOOR_T0, X0 + DOOR_T1
for nm_, dims, loc in (("FrameL", (0.07, 0.2, 2.3), (dx0 + 0.035, Y1 + 0.1, 1.15)),
                       ("FrameR", (0.07, 0.2, 2.3), (dx1 + 0.035, Y1 + 0.1, 1.15)),
                       ("FrameT", (dx1 - dx0 + 0.14, 0.2, 0.08), ((dx0 + dx1) / 2 + 0.035, Y1 + 0.1, 2.26))):
    box(nm_, dims, loc, mat=M["door"], bevel=0.006)
# door leaf: timber stiles and rails around a big wired-glass panel
lx0, lx1 = dx0 + 0.07, dx1
lz = 2.22
for nm_, dims, loc in (("StileL", (0.11, 0.05, lz), (lx0 + 0.055, Y1 + 0.06, lz / 2)),
                       ("StileR", (0.11, 0.05, lz), (lx1 - 0.055, Y1 + 0.06, lz / 2)),
                       ("RailB", (lx1 - lx0, 0.05, 0.32), ((lx0 + lx1) / 2, Y1 + 0.06, 0.16)),
                       ("RailM", (lx1 - lx0, 0.05, 0.1), ((lx0 + lx1) / 2, Y1 + 0.06, 1.0)),
                       ("RailT", (lx1 - lx0, 0.05, 0.12), ((lx0 + lx1) / 2, Y1 + 0.06, lz - 0.06))):
    box(nm_, dims, loc, mat=M["door"], bevel=0.005)
box("DoorGlassLo", (lx1 - lx0 - 0.2, 0.006, 0.6), ((lx0 + lx1) / 2, Y1 + 0.06, 0.66), mat=M["wired"], bevel=0)
box("DoorGlassHi", (lx1 - lx0 - 0.2, 0.006, 1.05), ((lx0 + lx1) / 2, Y1 + 0.06, 1.58), mat=M["wired"], bevel=0)
box("KickPlate", (lx1 - lx0 - 0.02, 0.004, 0.25), ((lx0 + lx1) / 2, Y1 + 0.033, 0.14), mat=M["alu"], bevel=0.001)
box("PushPlate", (0.08, 0.004, 0.32), (lx1 - 0.1, Y1 + 0.033, 1.15), mat=M["alu"], bevel=0.001)
lib.tube_path("PullBar", [(lx1 - 0.1, Y1 + 0.03, 0.85), (lx1 - 0.1, Y1 - 0.02, 0.88), (lx1 - 0.1, Y1 - 0.02, 1.32),
                          (lx1 - 0.1, Y1 + 0.03, 1.35)], 0.011, M["alu"])
box("DoorCloser", (0.3, 0.06, 0.07), (lx1 - 0.3, Y1 + 0.0, 2.33), mat=M["alu"], bevel=0.01)
# side light
sx0, sx1 = X0 + SIDE_T0, X0 + SIDE_T1
box("SideFrame", (sx1 - sx0, 0.1, 0.06), ((sx0 + sx1) / 2, Y1 + 0.1, 0.48), mat=M["door"], bevel=0.005)
box("SideGlass", (sx1 - sx0, 0.006, 1.85), ((sx0 + sx1) / 2, Y1 + 0.1, 1.37), mat=M["wired"], bevel=0)
# wire in the glass (Georgian wired glass: 12 mm square mesh)
wire_m = lib.basic("M_Wire", (0.25, 0.25, 0.25), rough=0.4, metal=1.0)
for gx0, gx1, gz0, gz1, gy in ((lx0 + 0.1, lx1 - 0.1, 0.36, 0.96, Y1 + 0.063), (lx0 + 0.1, lx1 - 0.1, 1.06, 2.1, Y1 + 0.063),
                               (sx0, sx1, 0.45, 2.3, Y1 + 0.103)):
    n = int((gx1 - gx0) / 0.025)
    for i in range(n + 1):
        box(f"WireV_{gx0:.2f}_{i}", (0.0008, 0.0008, gz1 - gz0), (gx0 + i * (gx1 - gx0) / n, gy, (gz0 + gz1) / 2),
            mat=wire_m, bevel=0)
    n = int((gz1 - gz0) / 0.025)
    for i in range(n + 1):
        box(f"WireH_{gx0:.2f}_{i}", (gx1 - gx0, 0.0008, 0.0008), ((gx0 + gx1) / 2, gy, gz0 + i * (gz1 - gz0) / n),
            mat=wire_m, bevel=0)
# outside: wet porch step and the sodium-lit street (blurred through the wired glass)
box("Porch", (3.0, 2.0, 0.12), (0.6, Y1 + 1.2, -0.08), mat=lib.pbr("M_Porch", "concrete_floor_02", size=1.5, wet=0.8,
    tint=(0.6, 0.6, 0.6)), bevel=0)
street = lib.image_mat("M_Street", lib.GEN / "street_night.png", emission=1.0, rough=1.0)
plane("StreetGlow", 8, 6, (0.6, Y1 + 4.0, 2.0), (0, 0, 180), street)
lib.area("Sodium", (1.6, Y1 + 3.0, 4.0), (0.3, Y1 - 1.5, 0.0), size=(0.6, 0.6), energy=140, color=lib.SODIUM)
for i in range(70):   # rain streaks lit by the lamp, outside the glass
    x, y, z = lib.jitter(0.6, 1.2), lib.jitter(Y1 + 1.4, 0.8), lib.jitter(1.4, 1.0)
    box(f"Rain_{i}", (0.0012, 0.0012, lib.RNG.uniform(0.12, 0.3)), (x, y, z), rot=(0, 8, 0),
        mat=lib.emit("M_Rain", (1.0, 0.6, 0.3), 1.2), bevel=0)

# buzzer / entry-phone panel beside the door (residents' push buttons with name cards)
bp = (sx1 + 0.38, Y1 - 0.012, 1.42)
box("BuzzPanel", (0.26, 0.012, 0.44), bp, mat=M["alu"], bevel=0.004)
grille = lib.basic("M_Grille", (0.05, 0.05, 0.05), rough=0.5, metal=0.8, noise_bump=0.4, noise_scale=400)
cyl("BuzzGrille", 0.05, 0.004, (bp[0], bp[1] - 0.007, bp[2] + 0.15), (90, 0, 0), grille, bevel_w=0.001, origin="center")
names = ["OKAFOR", "", "", "", "ROOK", "", "PRYCE", "", "HURST", "VALE", "", "MORGAN", "", "", "", "HARKER"]
for i in range(16):
    r, c = divmod(i, 2)
    yy = bp[2] + 0.06 - r * 0.045
    xx = bp[0] - 0.05 + c * 0.11
    cyl(f"Btn_{i}", 0.008, 0.008, (xx + 0.035, bp[1] - 0.008, yy), (90, 0, 0), M["brass"], bevel_w=0.002, origin="center")
    box(f"BtnCard_{i}", (0.06, 0.002, 0.018), (xx - 0.01, bp[1] - 0.007, yy), mat=M["card"], bevel=0)
    if names[i]:
        text(f"BtnName_{i}", names[i], 0.009, (xx - 0.01, bp[1] - 0.0085, yy), (90, 0, 0), M["ink"], lib.FONT_TYPE)

# ---------------------------------------------------------------- letterboxes (left wall)
MB_Y0, MB_Z0 = 4.45, 0.85
flats = ["G1", "G2", "G3", "G4", "1A", "1B", "1C", "1D", "2A", "2B", "2C", "2D", "3A", "3B", "3C", "3D",
         "4A", "4B", "4C", "4D", "", "", "", ""]
surn = {"1A": "ROOK", "1C": "PRYCE", "2A": "HURST", "2B": "VALE", "3D": "HARKER", "G1": "PORTER", "2D": "MORGAN",
        "3B": "ELLIS"}
box("MBCabinet", (0.06, 6 * 0.3 + 0.04, 4 * 0.24 + 0.04), (X0 + 0.04, MB_Y0 + 0.9, MB_Z0 + 0.48), mat=M["wood"],
    bevel=0.004)
for i, f in enumerate(flats):
    r, c = divmod(i, 6)
    yc = MB_Y0 + 0.15 + c * 0.3
    zc = MB_Z0 + 0.12 + (3 - r) * 0.24
    xf = X0 + 0.072
    box(f"MB_{i}", (0.006, 0.29, 0.23), (xf, yc, zc), mat=M["brass"], bevel=0.003)
    box(f"MBSlot_{i}", (0.01, 0.2, 0.025), (xf + 0.001, yc, zc + 0.06), mat=M["dark"], bevel=0.003)
    box(f"MBFlap_{i}", (0.004, 0.21, 0.03), (xf + 0.006, yc, zc + 0.075), rot=(0, -12, 0), mat=M["brass"], bevel=0.002)
    box(f"MBCardHolder_{i}", (0.004, 0.11, 0.035), (xf + 0.005, yc - 0.05, zc - 0.04), mat=M["brass"], bevel=0.001)
    box(f"MBCard_{i}", (0.002, 0.095, 0.025), (xf + 0.0075, yc - 0.05, zc - 0.04), mat=M["card"], bevel=0)
    cyl(f"MBKey_{i}", 0.008, 0.006, (xf + 0.006, yc + 0.09, zc - 0.04), (0, 90, 0), M["brass"], bevel_w=0.002,
        origin="center")
    if f:
        label = f + (" " + surn[f] if f in surn else "")
        text(f"MBTxt_{i}", label, 0.011, (xf + 0.0088, yc - 0.05, zc - 0.04), (90, 0, 90), M["ink"], lib.FONT_TYPE)
# a letter sticking out of 2B's box
box("Letter2B", (0.003, 0.15, 0.09), (X0 + 0.08, MB_Y0 + 0.15 + 3 * 0.3, MB_Z0 + 0.12 + 1 * 0.24 + 0.09),
    rot=(0, -20, 4), mat=lib.basic("M_Envelope", lib.hexc("#d8ceb2"), 0.85), bevel=0)

# ---------------------------------------------------------------- notice board (left wall, nearer the door)
NB_X, NB_Z = -1.55, 1.6
box("NBFrame", (1.3, 0.03, 0.9), (NB_X, Y1 - 0.02, NB_Z), mat=M["wood"], bevel=0.006)
box("NBCork", (1.2, 0.012, 0.8), (NB_X, Y1 - 0.036, NB_Z), mat=M["cork"], bevel=0)
pin = lib.basic("M_Pin", (0.6, 0.08, 0.06), rough=0.3)
for i, (img, w, h, dx, dz, rz) in enumerate([("notice_lift.png", 0.21, 0.297, -0.38, 0.12, -2),
                                             ("notice_chute.png", 0.18, 0.24, -0.06, 0.16, 3),
                                             ("notice_coffee.png", 0.15, 0.2, 0.2, 0.2, -4),
                                             ("notice_rent.png", 0.21, 0.28, 0.05, -0.17, 1),
                                             ("notice_cat.png", 0.14, 0.19, 0.4, -0.12, 6)]):
    m = lib.image_mat(f"M_Notice{i}", lib.GEN / img, rough=0.85, bump=0.2)
    plane(f"Notice{i}", w, h, (NB_X + dx, Y1 - 0.044 - i * 0.0006, NB_Z + dz), (0, rz, 0), m)
    cyl(f"Pin{i}", 0.006, 0.006, (NB_X + dx, Y1 - 0.05, NB_Z + dz + h / 2 - 0.015), (90, 0, 0), pin, bevel_w=0.002,
        origin="center")
lib.append_blend(lib.ROOT / "blender/kit/SM_Radiator.blend", "SM_Radiator_LOD0", (-1.55, Y1 - 0.12, 0.0), (0, 0, 0))

# ---------------------------------------------------------------- porter's desk (right side)
DX, DY0, DY1 = 2.05, 3.3, 5.4      # counter front face at x = DX - 0.35
cw = DY1 - DY0
box("DeskFront", (0.04, cw, 1.02), (DX - 0.33, (DY0 + DY1) / 2, 0.51), mat=M["wood"], bevel=0.004)
for k in range(1, 4):   # vertical veneer panel joints
    box(f"DeskJoint{k}", (0.002, 0.004, 0.96), (DX - 0.352, DY0 + k * cw / 4, 0.51), mat=M["dark"], bevel=0)
box("DeskPlinth", (0.04, cw, 0.08), (DX - 0.31, (DY0 + DY1) / 2, 0.04), mat=M["dark"], bevel=0.002)
box("DeskTop", (0.75, cw + 0.04, 0.035), (DX, (DY0 + DY1) / 2, 1.05), mat=M["wood"], bevel=0.006)
box("DeskReturn", (0.7, 0.04, 1.02), (DX, DY0, 0.51), mat=M["wood"], bevel=0.004)
box("DeskWork", (0.65, cw - 0.1, 0.03), (DX + 0.03, (DY0 + DY1) / 2, 0.76), mat=M["wood"], bevel=0.004)
# CCTV monitor on the counter, angled to the porter's chair, showing the stair camera
tv = lib.gltf("television_02", (DX + 0.05, DY1 - 0.5, 1.068), rot_z=-55, scale=0.85)
tvs = tv["size"]
scr = lib.image_mat("M_CCTV", lib.GEN / "cctv.png", rough=0.15, emission=2.2, coat=1.0)
# screen card placed just in front of the model's own screen; the TV faces local -Y after the import
s = plane("CCTVScreen", 0.24, 0.18, (0, 0, 0), (0, 0, 0), scr)
s.parent = tv
s.location = (-0.03, -tvs[1] / 2 - 0.004, tvs[2] * 0.52)
lib.point("CCTVGlow", (DX - 0.05, DY1 - 0.65, 1.3), energy=0.6, color=(0.75, 0.85, 1.0), radius=0.1)
# logbook open on the counter, biro, mug, newspaper, desk lamp (off), telephone
logm = lib.image_mat("M_Logbook", lib.GEN / "logbook.png", rough=0.85, bump=0.2)
plane("Logbook", 0.42, 0.3, (DX - 0.05, DY0 + 0.6, 1.0705), (-90, 0, 95), logm)
box("LogbookCover", (0.31, 0.43, 0.012), (DX - 0.05, DY0 + 0.6, 1.0635), rot=(0, 0, 5),
    mat=lib.basic("M_LogCover", lib.hexc("#3a2a24"), 0.6), bevel=0.003)
lib.tube_path("Biro", [(DX - 0.2, DY0 + 0.88, 1.072), (DX - 0.06, DY0 + 0.94, 1.072)], 0.004,
              lib.basic("M_Biro", (0.05, 0.08, 0.3), 0.3))
mug = cyl("Mug", 0.041, 0.095, (DX + 0.22, DY0 + 1.05, 1.068), mat=lib.basic("M_Mug", lib.hexc("#e8e0cc"), 0.1,
          coat=0.5, grime=0.6), bevel_w=0.003)
cyl("Tea", 0.038, 0.002, (DX + 0.22, DY0 + 1.05, 1.068 + 0.08), mat=lib.basic("M_Tea", (0.12, 0.05, 0.02), 0.05),
    bevel_w=0)
news = lib.image_mat("M_News", lib.GEN / "newspaper.png", rough=0.9)
plane("Newspaper", 0.32, 0.44, (DX + 0.15, DY0 + 0.3, 1.0705), (-90, 0, 80), news)
props_own.rotary_phone("DeskPhone", (DX + 0.05, DY0 + 1.45, 1.0675), rot_z=70, colour=lib.hexc("#2a2724"))
lib.gltf("vintage_electric_kettle", (DX + 0.25, DY1 - 0.15, 0.775), rot_z=40, scale=0.95)
# porter's chair and the key board on the wall behind him
lib.append_blend(lib.ROOT / "blender/props/SM_WoodChair.blend", "SM_WoodChair", (DX + 0.55, DY0 + 1.0, 0.0), (0, 0, 75))
box("KeyBoard", (0.02, 0.8, 0.55), (X1 - 0.01, 4.3, 1.65), mat=M["wood"], bevel=0.004)
for i in range(24):
    r, c = divmod(i, 6)
    yk, zk = 4.0 + c * 0.12, 1.83 - r * 0.12
    lib.tube_path(f"Hook{i}", [(X1 - 0.02, yk, zk), (X1 - 0.05, yk, zk), (X1 - 0.055, yk, zk + 0.012)], 0.0025, M["brass"])
    if lib.RNG.random() < 0.8:
        box(f"Key{i}", (0.003, 0.018, 0.05), (X1 - 0.05, yk, zk - 0.03), mat=M["brass"], bevel=0.001)
        box(f"KeyTag{i}", (0.003, 0.024, 0.032), (X1 - 0.048, yk, zk - 0.07),
            mat=lib.basic(f"M_Tag{i % 3}", [lib.hexc("#b9372c"), lib.hexc("#d8c79a"), lib.hexc("#3f5e8a")][i % 3], 0.6),
            bevel=0.001)
# porter's flat door (G1) behind the desk
props_own.flat_door("DoorG1", (X1 - 0.0, 6.42, 0), rot_z=90, number="G1", paint="#4a3a2f")

# ---------------------------------------------------------------- lights: two battens, one dead
props_own.fluorescent("BattenNear", (0.0, 2.4, HT), rot_z=90, lit=True, strength=1.7)
props_own.fluorescent("BattenDoor", (0.6, 6.6, HT), rot_z=0, lit=False)
props_own.fluorescent("BattenFar", (0.3, 4.7, HT), rot_z=90, lit=True, strength=0.18, tube_rgb=(0.85, 0.95, 1.0))

# ---------------------------------------------------------------- lived-in: doormat, wet footprints, clutter
box("Doormat", (1.0, 0.6, 0.018), ((dx0 + dx1) / 2, Y1 - 0.45, 0.009), rot=(0, 0, 2),
    mat=lib.basic("M_Coir", lib.hexc("#33271b"), rough=0.55, noise_bump=1.2, noise_scale=300, rough_var=0.3, grime=0.8),
    bevel=0.004)
wetm = lib.basic("M_WetPrint", (0.03, 0.028, 0.025), rough=0.02, alpha=0.22)
steps = [(0.75, 6.5), (0.48, 6.05), (0.82, 5.55), (0.6, 5.05), (0.98, 4.55), (0.82, 4.05), (1.25, 3.6), (1.08, 3.1),
         (1.5, 2.7), (1.38, 2.2)]
for i, (x, y) in enumerate(steps):
    fade = 1.0 - i / len(steps)
    rz = lib.RNG.uniform(-15, 15)
    sole = cyl(f"Print{i}", 0.05, 0.0006, (x, y + 0.04, 0.0003), (0, 0, rz), wetm, verts=20, bevel_w=0)
    sole.scale = (0.95 * (0.6 + fade * 0.4), 1.7 * (0.6 + fade * 0.4), 1)
    heel = cyl(f"Heel{i}", 0.04, 0.0006, (x - 0.02 * math.sin(math.radians(rz)), y - 0.11, 0.0003), (0, 0, rz), wetm,
               verts=16, bevel_w=0)
    heel.scale = (0.95 * (0.6 + fade * 0.4), 0.9 * (0.6 + fade * 0.4), 1)
lib.append_blend(lib.ROOT / "blender/props/SM_Bucket.blend", "SM_Bucket", (DX - 0.55, DY0 - 0.35, 0.0), (0, 0, 20))
lib.tube_path("Mop", [(DX - 0.55, DY0 - 0.35, 0.2), (DX - 0.4, DY0 - 0.25, 1.35)], 0.012, M["wood"])
lib.append_blend(lib.ROOT / "blender/props/SM_CardboardBox.blend", "SM_CardboardBox", (X0 + 0.5, 2.2, 0.0), (0, 0, 12))
lib.append_blend(lib.ROOT / "blender/props/SM_TrashCan.blend", "SM_TrashCan", (DX + 0.1, DY1 + 0.55, 0.0), (0, 0, 90),
                 scale=0.6)
# a bicycle leaning on the left wall by the stair (someone's, always there)
bike_m = lib.basic("M_BikeFrame", lib.hexc("#2c3e5c"), rough=0.3, coat=0.5, grime=0.5)
tyre = lib.basic("M_Tyre", (0.015, 0.015, 0.015), rough=0.7)
for nm_, cy in (("Rear", 2.95), ("Front", 4.0)):
    t = cyl(f"Wheel{nm_}", 0.33, 0.035, (X0 + 0.16, cy, 0.34), (0, 90, 0), tyre, verts=48, bevel_w=0.012, origin="center")
    hole = cyl(f"WheelHole{nm_}", 0.3, 0.2, (X0 + 0.16, cy, 0.34), (0, 90, 0), None, verts=48, bevel_w=0, origin="center")
    hole.hide_render = True
    hole.display_type = "WIRE"
    m = t.modifiers.new("Hole", "BOOLEAN")
    m.object = hole
    m.operation = "DIFFERENCE"
    t.modifiers.move(1, 0)
    for k in range(18):
        a = k / 18 * 2 * math.pi
        lib.tube_path(f"Spoke{nm_}{k}", [(X0 + 0.16, cy, 0.34), (X0 + 0.16, cy + 0.3 * math.cos(a), 0.34 + 0.3 * math.sin(a))],
                      0.0012, M["alu"])
for nm_, pts in (("Down", [(1.42, 0.36), (1.95, 0.88)]), ("Top", [(1.92, 0.9), (2.32, 0.9)]),
                 ("Seat", [(1.42, 0.36), (1.6, 0.95)]), ("Chain", [(1.35, 0.34), (1.42, 0.36)]),
                 ("Fork", [(2.4, 0.34), (2.3, 1.0)]), ("Stay", [(1.35, 0.34), (1.62, 0.92)])):
    lib.tube_path(f"Bike{nm_}", [(X0 + 0.16, y + 1.6, z) for y, z in pts], 0.014, bike_m)
lib.tube_path("Bars", [(X0 + 0.05, 3.88, 1.05), (X0 + 0.16, 3.9, 1.02), (X0 + 0.38, 3.88, 1.05)], 0.011, M["alu"])
box("Saddle", (0.09, 0.25, 0.05), (X0 + 0.16, 3.2, 0.98), mat=lib.basic("M_Saddle", (0.03, 0.025, 0.02), 0.5),
    bevel=0.02)
# bundle of evening papers for the residents, tied with string, at the desk end
for i in range(6):
    box(f"Paper{i}", (0.3, 0.42, 0.012), (DX - 0.6, DY1 + 0.45, 0.006 + i * 0.012), rot=(0, 0, lib.RNG.uniform(-6, 6)),
        mat=lib.basic("M_Newsprint", lib.hexc("#cfc8b4"), rough=0.9, noise_bump=0.3, noise_scale=90), bevel=0.001)
plane("PaperTop", 0.3, 0.42, (DX - 0.6, DY1 + 0.45, 0.073), (-90, 0, 0), lib.image_mat("M_PaperTop", lib.GEN / "newspaper.png", 0.9))
# the tube does not reach evenly: a narrower spread, so the corners and the far wall fall off
import bpy  # noqa: E402
for nm_ in ("BattenNear_Light", "BattenFar_Light"):
    if nm_ in bpy.data.objects:
        bpy.data.objects[nm_].data.spread = math.radians(140)
# scuffs and grime: shoe scuffs on the terrazzo by the door, kick marks along the skirting, a dirty path
scuff = bpy.data.materials.new("M_Scuff")
scuff.use_nodes = True
nt = scuff.node_tree
bsdf = nt.nodes["Principled BSDF"]
bsdf.inputs["Base Color"].default_value = (0.02, 0.018, 0.015, 1)
bsdf.inputs["Roughness"].default_value = 0.7
nz = nt.nodes.new("ShaderNodeTexNoise")
nz.inputs["Scale"].default_value = 9
nz.inputs["Detail"].default_value = 12
cr = nt.nodes.new("ShaderNodeMapRange")
cr.inputs[1].default_value = 0.5
cr.inputs[2].default_value = 0.75
cr.inputs[4].default_value = 0.55
nt.links.new(nz.outputs[0], cr.inputs[0])
grad = nt.nodes.new("ShaderNodeTexGradient")
grad.gradient_type = "SPHERICAL"
tc = nt.nodes.new("ShaderNodeTexCoord")
sc2 = nt.nodes.new("ShaderNodeVectorMath")
sc2.operation = "SCALE"
sc2.inputs["Scale"].default_value = 2.2
nt.links.new(tc.outputs["Object"], sc2.inputs[0])
nt.links.new(sc2.outputs[0], grad.inputs[0])
mul = nt.nodes.new("ShaderNodeMath")
mul.operation = "MULTIPLY"
nt.links.new(cr.outputs[0], mul.inputs[0])
nt.links.new(grad.outputs[1], mul.inputs[1])
nt.links.new(mul.outputs[0], bsdf.inputs["Alpha"])
for i in range(14):   # black heel marks on the skirting and the tiles by the door
    x = lib.RNG.uniform(-2.4, 2.6)
    box(f"Kick{i}", (lib.RNG.uniform(0.03, 0.12), 0.002, lib.RNG.uniform(0.008, 0.02)), (x, Y1 - 0.023 - 0.002,
        lib.RNG.uniform(0.04, 0.3)), rot=(0, lib.RNG.uniform(-20, 20), 0), mat=lib.basic("M_Kick", (0.02, 0.02, 0.02),
        0.5, alpha=0.6), bevel=0)
lib.fog((X1 - X0, Y1 - Y0, HT), ((X0 + X1) / 2, (Y0 + Y1) / 2, HT / 2), density=0.0025, anisotropy=0.3)

lib.camera((-0.9, 0.35, 1.65), (0.45, 7.6, 1.15), lens=28, fstop=5.6, focus=4.5)
lib.finish("lobby")
