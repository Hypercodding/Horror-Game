"""Flat 3D's bathroom, Dennis Harker's darkroom: red safelight, three dishes on a board across the bath, contact
sheets and prints pegged on a line, brown chemical bottles, the enlarger with its lamp on, window blacked out.

    blender -b --factory-startup -P blender/scripts/tomorrow_refs/darkroom.py -- [--preview]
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

RX, RY, HT = 2.1, 3.0, 2.45
sc = lib.setup(samples=256, exposure=0.9, world_rgb=(0, 0, 0))

M = {}
M["tile"] = lib.pbr("M_BathTile", "T_TileWall", size=0.9, tint=lib.hexc("#ebe6d6"), grime=0.6)
M["wall"] = lib.pbr("M_BathWall", "painted_plaster_wall", size=2.0, tint=lib.hexc("#d8d4c4"), rough_mul=0.8,
                    normal=0.6, grime=0.65, sat=0.4)
M["floor"] = lib.pbr("M_BathFloor", "T_FloorSmallTile", size=0.8, tint=(0.9, 0.88, 0.84), grime=0.7)
M["enamel"] = lib.basic("M_BathEnamel", lib.hexc("#efece4"), rough=0.12, coat=0.6, grime=0.8)
M["ply"] = lib.pbr("M_Ply", "wood_table_001", size=0.8, tint=(0.75, 0.6, 0.45), rough_mul=1.0, grime=0.8, sat=0.7)
M["tray"] = lib.basic("M_Tray", lib.hexc("#e8e4dc"), rough=0.35, grime=0.5)
M["trayR"] = lib.basic("M_TrayR", lib.hexc("#b8402e"), rough=0.35, grime=0.4)
M["trayG"] = lib.basic("M_TrayG", lib.hexc("#56606a"), rough=0.35, grime=0.4)
M["liquid"] = lib.basic("M_Liquid", (0.25, 0.22, 0.15), rough=0.02, transmission=0.5, ior=1.34)
M["black"] = lib.basic("M_Black", (0.015, 0.015, 0.015), rough=0.45, grime=0.3)
M["blackcard"] = lib.basic("M_BlackCard", (0.01, 0.01, 0.01), rough=0.9, noise_bump=0.3, noise_scale=40)
M["chrome"] = lib.basic("M_Chrome", (0.78, 0.78, 0.76), rough=0.15, metal=1.0, rough_var=0.08)
M["amber"] = lib.basic("M_AmberGlass", (0.35, 0.12, 0.02), rough=0.05, transmission=0.9, ior=1.5)
M["peg"] = lib.pbr("M_Peg", "wood_table_001", size=0.2, tint=(0.85, 0.75, 0.6), sat=0.6, rough_mul=1.0)
M["towel"] = lib.pbr("M_Towel", "rough_linen", size=0.3, tint=(0.55, 0.48, 0.4), val=0.9, grime=0.8)

# ---------------------------------------------------------------- room
box("Floor", (RX + 1, RY + 1, 0.1), (RX / 2, RY / 2, -0.05), mat=M["floor"], bevel=0)
box("Ceiling", (RX + 1, RY + 1, 0.1), (RX / 2, RY / 2, HT + 0.05), mat=M["wall"], bevel=0)
for nm_, a, b, op in (("WallBack", (0, RY), (RX, RY), []), ("WallLeft", (0, 0), (0, RY), []),
                      ("WallRight", (RX, RY), (RX, 0), [(0.9, 1.5, 1.25, 1.95)]), ("WallFront", (RX, 0), (0, 0), [(0.15, 0.9, 0, 2.0)])):
    lib.wall(nm_, a, b, HT, M["wall"], op, dado=M["tile"], dado_h=1.25, thick=0.12,
             cap=lib.basic("M_TileCapB", lib.hexc("#2d4a44"), 0.25, coat=0.5), inside=(1.0, 1.2))
# window blacked out with card and brown tape
box("WinCard", (0.01, 0.62, 0.72), (RX - 0.02, RY - 1.2, 1.6), mat=M["blackcard"], bevel=0.002)
tapem = lib.basic("M_BrownTape", (0.45, 0.3, 0.15), rough=0.4, alpha=0.9)
for z, w in ((1.95, 0.66), (1.25, 0.66)):
    box(f"Tape{z}", (0.012, w, 0.05), (RX - 0.027, RY - 1.2, z), mat=tapem, bevel=0)
box("TapeV", (0.012, 0.05, 0.74), (RX - 0.028, RY - 1.52, 1.6), mat=tapem, bevel=0)

# ---------------------------------------------------------------- bath along the back wall, board and dishes on it
BX0, BX1, BY0, BY1, BH = 0.05, 1.75, RY - 0.72, RY - 0.02, 0.56
outer = box("BathOuter", (BX1 - BX0, BY1 - BY0, BH), ((BX0 + BX1) / 2, (BY0 + BY1) / 2, BH / 2), mat=M["enamel"],
            bevel=0.04, segs=5)
inner = box("BathInner", (BX1 - BX0 - 0.14, BY1 - BY0 - 0.14, BH), ((BX0 + BX1) / 2, (BY0 + BY1) / 2, BH / 2 + 0.12),
            bevel=0.12, segs=6)
inner.hide_render = True
inner.display_type = "WIRE"
bo = outer.modifiers.new("Hollow", "BOOLEAN")
bo.object = inner
bo.operation = "DIFFERENCE"
outer.modifiers.move(1, 0)
box("BathPanel", (BX1 - BX0 - 0.04, 0.02, BH - 0.06), ((BX0 + BX1) / 2, BY0 - 0.005, (BH - 0.06) / 2), mat=M["enamel"],
    bevel=0.01)
cyl("BathTap1", 0.02, 0.12, (BX1 - 0.12, BY1 - 0.07, BH), mat=M["chrome"], bevel_w=0.003)
cyl("BathTap2", 0.02, 0.12, (BX1 - 0.12, BY1 - 0.22, BH), mat=M["chrome"], bevel_w=0.003)
box("Board", (1.62, 0.66, 0.018), ((BX0 + BX1) / 2, (BY0 + BY1) / 2, BH + 0.009), mat=M["ply"], bevel=0.003)
DZ = BH + 0.018


def dish(name, x, mat, liquid=True, print_img=None, rot=0):
    w, d, h = 0.36, 0.3, 0.06
    o = box(name, (w, d, h), (x, (BY0 + BY1) / 2 - 0.02, DZ + h / 2), rot=(0, 0, rot), mat=mat, bevel=0.012, segs=3)
    cut = box(name + "_cut", (w - 0.02, d - 0.02, h), (x, (BY0 + BY1) / 2 - 0.02, DZ + h / 2 + 0.008), rot=(0, 0, rot),
              bevel=0.01, segs=3)
    cut.hide_render = True
    cut.display_type = "WIRE"
    m = o.modifiers.new("Hollow", "BOOLEAN")
    m.object = cut
    m.operation = "DIFFERENCE"
    o.modifiers.move(1, 0)
    if print_img:
        plane(name + "_print", 0.2, 0.25, (x, (BY0 + BY1) / 2 - 0.02, DZ + 0.012), (-90, 0, rot + 90),
              lib.image_mat(name + "_pm", print_img, rough=0.3))
    if liquid:
        box(name + "_liq", (w - 0.025, d - 0.025, 0.002), (x, (BY0 + BY1) / 2 - 0.02, DZ + 0.03), rot=(0, 0, rot),
            mat=M["liquid"], bevel=0)


dish("DishDev", 0.38, M["tray"], print_img=lib.GEN / "contact_2.png", rot=4)
dish("DishStop", 0.9, M["trayR"], rot=-3)
dish("DishFix", 1.42, M["trayG"], print_img=lib.GEN / "contact_3.png", rot=2)
for x, r in ((0.62, 20), (1.15, -14)):   # print tongs
    t = lib.tube_path(f"Tongs{x}", [(x, BY0 + 0.1, DZ + 0.075), (x + 0.12 * math.cos(math.radians(r)), BY0 + 0.1 +
                      0.12 * math.sin(math.radians(r)), DZ + 0.01)], 0.006, lib.basic(f"M_Tong{x}", (0.75, 0.7, 0.4), 0.4))

# ---------------------------------------------------------------- washing line with contact sheets and prints
LZ = 1.72
LY = 1.95                   # the line is strung across the room in front of the bath
line = lib.tube_path("Line", [(0.0, LY + 0.02, LZ), (0.7, LY, LZ - 0.04), (1.4, LY, LZ - 0.04),
                              (RX, LY + 0.02, LZ)], 0.0018, lib.basic("M_String", (0.6, 0.58, 0.5), 0.8))
hung = [("negatives.png", 0.04, 0.3, 0.12, 0), ("contact_2.png", 0.2, 0.25, 0.35, 3), ("prints_a", 0.2, 0.25, 0.6, -2),
        ("contact_1.png", 0.2, 0.25, 0.86, 1), ("contact_3.png", 0.2, 0.25, 1.12, -4), ("prints_b", 0.2, 0.25, 1.38, 2),
        ("contact_2.png", 0.2, 0.25, 1.64, -1), ("negatives.png", 0.04, 0.3, 1.86, 0)]
for i, (img, w, h, x, rz) in enumerate(hung):
    z = LZ - 0.04 - h / 2 + 0.01
    if img.startswith("prints"):
        m = lib.basic(f"M_PrintBack{i}", lib.hexc("#e9e6dc"), 0.4)   # back of a drying print (curled toward us)
        p = plane(f"Hung{i}", w, h, (x, LY, z), (0, 0, rz), m)
    else:
        p = plane(f"Hung{i}", w, h, (x, LY, z), (0, 0, rz), lib.image_mat(f"M_Hung{i}", lib.GEN / img, rough=0.35))
    p.modifiers.new("Bend", "SIMPLE_DEFORM").deform_method = "BEND"
    p.modifiers["Bend"].angle = math.radians(lib.RNG.uniform(-25, 25))
    p.modifiers["Bend"].deform_axis = "Z"
    sub = p.modifiers.new("Sub", "SUBSURF")
    sub.subdivision_type = "SIMPLE"
    sub.levels = 3
    p.modifiers.move(1, 0)
    for dx in (-w / 2 + 0.02, w / 2 - 0.02) if w > 0.1 else (0,):
        box(f"Peg{i}{dx}", (0.012, 0.012, 0.07), (x + dx, LY, LZ - 0.05), mat=M["peg"], bevel=0.003)

# ---------------------------------------------------------------- the enlarger on a cabinet (left), lamp on
EX, EY = 0.32, 1.35
box("Cabinet", (0.55, 0.6, 0.8), (EX, EY, 0.4), mat=lib.pbr("M_CabPaint", "painted_plaster_wall", size=1.0,
    tint=lib.hexc("#cfc8b2"), rough_mul=0.5, grime=0.7), bevel=0.006)
box("Baseboard", (0.5, 0.42, 0.025), (EX, EY, 0.8125), mat=lib.basic("M_Base", (0.08, 0.08, 0.08), 0.6), bevel=0.003)
box("Easel", (0.3, 0.26, 0.012), (EX + 0.03, EY - 0.04, 0.83), mat=lib.basic("M_Easel", (0.75, 0.72, 0.62), 0.6),
    bevel=0.002)
box("EaselBlades", (0.24, 0.2, 0.005), (EX + 0.03, EY - 0.04, 0.838), mat=lib.basic("M_EaselW", (0.92, 0.9, 0.85),
    0.7), bevel=0)
cyl("Column", 0.022, 0.95, (EX, EY + 0.17, 0.825), mat=M["chrome"], bevel_w=0.002)
HZ = 1.42
box("Carriage", (0.08, 0.08, 0.12), (EX, EY + 0.13, HZ), mat=M["black"], bevel=0.008)
box("Arm", (0.06, 0.16, 0.05), (EX, EY + 0.06, HZ), mat=M["black"], bevel=0.008)
lamphouse = box("Lamphouse", (0.17, 0.2, 0.14), (EX, EY - 0.02, HZ + 0.08), mat=M["black"], bevel=0.02, segs=3)
cyl("LampVent", 0.06, 0.06, (EX, EY - 0.02, HZ + 0.15), mat=M["black"], bevel_w=0.01)
box("Negcarrier", (0.2, 0.15, 0.015), (EX, EY - 0.02, HZ - 0.0), mat=M["chrome"], bevel=0.003)
cyl("Bellows", 0.055, 0.12, (EX, EY - 0.02, HZ - 0.13), mat=lib.basic("M_Bellows", (0.02, 0.02, 0.02), 0.8,
    noise_bump=0.6, noise_scale=40), bevel_w=0.004)
cyl("Lens", 0.03, 0.05, (EX, EY - 0.02, HZ - 0.18), mat=M["chrome"], bevel_w=0.003)
cyl("LensGlass", 0.02, 0.002, (EX, EY - 0.02, HZ - 0.182), mat=lib.emit("M_LensGlow", (1.0, 0.95, 0.85), 3.0),
    bevel_w=0)
lib.spot("EnlargerBeam", (EX, EY - 0.02, HZ - 0.19), (EX + 0.03, EY - 0.04, 0.83), energy=3.5,
         color=lib.kelvin(3200), angle=28, blend=0.15, radius=0.004)
# chemicals: brown bottles with labels on the cabinet and the floor, a plastic jug
labels = ["label_dev.png", "label_stop.png", "label_fix.png", "label_cyan.png"]
for i, (x, y, s) in enumerate(((0.12, 1.15, 1.0), (0.12, 1.57, 0.85), (0.5, 1.57, 0.9), (0.12, 1.02, 0.7))):
    zb = 0.825
    b = cyl(f"Bottle{i}", 0.05 * s, 0.17 * s, (x, y, zb), mat=M["amber"], verts=24, bevel_w=0.01)
    cyl(f"BottleNeck{i}", 0.018 * s, 0.05 * s, (x, y, zb + 0.17 * s), mat=M["amber"], r2=0.014 * s, verts=16,
        bevel_w=0.002)
    cyl(f"BottleCap{i}", 0.017 * s, 0.025 * s, (x, y, zb + 0.215 * s), mat=M["black"], verts=16, bevel_w=0.002)
    lab = plane(f"BottleLabel{i}", 0.07 * s, 0.055 * s, (x + 0.0505 * s, y, zb + 0.08 * s), (0, 0, 90),
                lib.image_mat(f"M_BL{i}", lib.GEN / labels[i], rough=0.7))
    lab.modifiers.new("Curve", "SIMPLE_DEFORM").deform_method = "BEND"
    lab.modifiers["Curve"].angle = math.radians(70)
    lab.modifiers["Curve"].deform_axis = "Z"
    sub = lab.modifiers.new("Sub", "SUBSURF")
    sub.subdivision_type = "SIMPLE"
    sub.levels = 3
    lab.modifiers.move(1, 0)
jug = lib.gltf("plastic_bottle_gallon", (0.62, 0.45, 0.0), rot_z=30, scale=0.9)
cyl("Measure", 0.03, 0.22, (0.5, 1.13, 0.825), mat=lib.glass("M_Measure", rough=0.05), bevel_w=0.002)
lib.gltf("Camera_01", (0.48, 1.27, 0.825), rot_z=150, scale=1.0, select=r"Camera_01$")
# towel rolled along the bottom of the door; a bucket; the toilet edge (right)
lib.tube_path("TowelRoll", [(0.15, 0.1, 0.05), (0.9, 0.1, 0.05)], 0.05, M["towel"])

# ---------------------------------------------------------------- the safelight
SL = (1.72, RY - 0.06, 1.95)
box("SafeHousing", (0.24, 0.12, 0.18), (SL[0], SL[1] - 0.06, SL[2]), mat=M["black"], bevel=0.01)
box("SafeFilter", (0.2, 0.004, 0.14), (SL[0], SL[1] - 0.122, SL[2]), mat=lib.emit("M_SafeRed", lib.SAFE_RED, 2.5),
    bevel=0)
lib.tube_path("SafeFlex", [(SL[0] + 0.1, SL[1] - 0.02, SL[2] + 0.09), (SL[0] + 0.5, SL[1] - 0.02, HT - 0.02)], 0.004,
              lib.basic("M_Flex", (0.6, 0.55, 0.45), 0.6))
lib.area("Safelight", (SL[0], SL[1] - 0.13, SL[2]), (SL[0] - 0.1, 0.9, 0.6), size=(0.2, 0.14), energy=40,
         color=lib.SAFE_RED, spread=100)

lib.fog((RX, RY, HT), (RX / 2, RY / 2, HT / 2), density=0.04, anisotropy=0.4)
lib.camera((1.48, 0.32, 1.45), (0.72, 2.6, 1.12), lens=28, fstop=4.0, focus=1.7)
lib.finish("darkroom")
