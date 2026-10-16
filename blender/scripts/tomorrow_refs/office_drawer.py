"""The Warden's office (the game's home screen, unity/Assets/Editor/OfficeBuilder.cs layout) with the case cabinet's
bottom drawer pulled open: TOMORROW'S FILES. A manila folder stamped with tomorrow's date, the crime-scene print
paper-clipped to it, the 1960s rotary desk phone, the warm desk lamp.

    blender -b --factory-startup -P blender/scripts/tomorrow_refs/office_drawer.py -- [--preview]
Uses the game's own kit/prop blends (blender/kit, blender/props) so it matches reports/screens/lobby/00_office_home.png.
Needs gen/crime_photo.png (kitchen_tomorrow.py --photo).
"""
import math
import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
import lib  # noqa: E402
import props_own  # noqa: E402
from lib import box, cyl, plane, text  # noqa: E402

HT = 3.5
KIT, PROPS = lib.ROOT / "blender/kit", lib.ROOT / "blender/props"
sc = lib.setup(samples=256, exposure=0.7, world_rgb=(0.002, 0.0025, 0.003))

M = {}
M["plaster"] = lib.pbr("M_Plaster", "T_Plaster", size=2.0, grime=0.5)
M["tile"] = lib.pbr("M_TileWall", "T_TileWall", size=1.0, tint=(0.92, 0.92, 0.88), grime=0.6)
M["floor"] = lib.pbr("M_FloorConcrete", "T_FloorConcrete", size=2.0, grime=0.6)
M["ceiling"] = lib.pbr("M_Ceiling", "T_Ceiling", size=2.0, grime=0.3)
M["steel"] = lib.pbr("M_CabinetSteel", "T_Rust", size=0.8, tint=(0.62, 0.7, 0.64), grime=0.6)
M["chrome"] = lib.basic("M_Chrome", (0.72, 0.72, 0.7), rough=0.25, metal=1.0, rough_var=0.12, grime=0.5)
M["manila"] = lib.basic("M_Manila", lib.hexc("#c39f68"), rough=0.75, noise_bump=0.08, noise_scale=60, grime=0.4)
M["susp"] = lib.basic("M_Suspension", lib.hexc("#3f5a3c"), rough=0.7, grime=0.4)
M["dark"] = lib.basic("M_Dark", (0.01, 0.01, 0.01), rough=0.8)

# ---------------------------------------------------------------- room (x -2..2, y 0..4 = Unity z), tiles to 1.5 m
box("Floor", (4.4, 4.4, 0.1), (0, 2, -0.05), mat=M["floor"], bevel=0)
box("Ceiling", (4.4, 4.4, 0.1), (0, 2, HT + 0.05), mat=M["ceiling"], bevel=0)
kw = dict(dado=M["tile"], dado_h=1.5, thick=0.225)
lib.wall("WallBack", (-2.2, 4), (2.2, 4), HT, M["plaster"], inside=(0.0, 2.0), **kw)
lib.wall("WallRight", (2, 4.2), (2, -0.2), HT, M["plaster"], inside=(0.0, 2.0), **kw)
lib.wall("WallLeft", (-2, -0.2), (-2, 4.2), HT, M["plaster"], [(2.5, 3.9, 0.9, 2.6)], inside=(0.0, 2.0), **kw)
lib.wall("WallFront", (2.2, 0), (-2.2, 0), HT, M["plaster"], inside=(0.0, 2.0), **kw)
# window: moonlit night, the kit's bars
plane("NightCard", 3, 3, (-3.2, 3.2, 1.8), (0, 0, -90), lib.emit("M_NightSky", (0.12, 0.2, 0.24), 0.35))
lib.area("Moon", (-2.4, 3.2, 1.8), (0.5, 2.5, 0.6), size=(1.4, 1.7), energy=20, color=(0.5, 0.72, 0.69))
box("WinGlass", (0.005, 1.4, 1.7), (-2.12, 3.2, 1.75), mat=lib.glass("M_Win", rough=0.05, dirt=0.5), bevel=0)
for z in (1.75,):
    box("WinBar", (0.04, 1.4, 0.04), (-2.1, 3.2, z), mat=M["chrome"], bevel=0.004)
box("WinMull", (0.04, 0.04, 1.7), (-2.1, 3.2, 1.75), mat=M["chrome"], bevel=0.004)
lib.append_blend(KIT / "SM_Radiator.blend", "SM_Radiator_LOD0", (-1.75, 3.2, 0.0), (0, 0, 90))

# ---------------------------------------------------------------- desk, lamp, case board (the home-screen props)
lib.append_blend(PROPS / "SM_OfficeDesk.blend", "SM_OfficeDesk", (0.0, 2.6, 0.0), (0, 0, 0))
DESK_Z = 0.788
lib.append_blend(PROPS / "SM_SchoolChair.blend", "SM_SchoolChair", (-0.85, 3.35, 0.0), (0, 0, 165))
board = lib.append_blend(KIT / "SM_CaseBoardFrame.blend", "SM_CaseBoardFrame_LOD0", (0, 3.98, 1.15), (0, 0, 0))
box("Cork", (1.54, 0.01, 0.92), (0, 3.965, 1.66), mat=lib.pbr("M_CaseBoard", "T_CaseBoard", size=1.6, normal=0),
    bevel=0)
lib.append_blend(PROPS / "SM_WallClock.blend", "SM_WallClock", (1.25, 3.97, 2.3), (0, 0, 0))
lib.append_blend(PROPS / "SM_TrashCanRusty.blend", "SM_TrashCanRusty", (1.05, 1.6, 0.0), (0, 0, 30), scale=0.55)
lib.append_blend(PROPS / "SM_BinderClosed.blend", "SM_BinderClosed", (0.62, 2.82, DESK_Z), (0, 0, 6))
lib.append_blend(PROPS / "SM_Clipboard.blend", "SM_Clipboard", (-0.25, 2.5, DESK_Z), (0, 0, -12))
lamp = lib.append_blend(KIT / "SM_DeskLamp.blend", "SM_DeskLamp_LOD0", (0.82, 2.9, DESK_Z), (0, 0, -100))
shade = (0.95, 2.85, DESK_Z + 0.3)
lib.spot("DeskLamp", shade, (1.55, 3.05, 0.3), energy=70, color=lib.kelvin(2700), angle=110, blend=0.8,
         radius=0.03)
lib.point("LampBounce", (0.4, 2.2, 1.3), energy=2.5, color=lib.kelvin(2600), radius=0.4)
# old case folders on the desk (the home screen's two manila folders)
for i, (x, y, r) in enumerate(((0.12, 2.45, 8), (0.18, 2.47, -4))):
    box(f"DeskFolder{i}", (0.24, 0.32, 0.012), (x, y, DESK_Z + 0.006 + i * 0.012), rot=(0, 0, r), mat=M["manila"],
        bevel=0.002)
# the rotary phone at the desk's right end, receiver on
props_own.rotary_phone("Phone", (0.8, 2.45, DESK_Z), rot_z=-40, colour=(0.01, 0.01, 0.01))
plane("Newspaper", 0.3, 0.42, (0.45, 2.75, DESK_Z + 0.0015), (-90, 0, 100),
      lib.image_mat("M_News", lib.GEN / "newspaper.png", rough=0.9))

_before = set(bpy.data.objects)
# ---------------------------------------------------------------- the case cabinet, bottom drawer open
CX, CY = 1.66, 3.45          # back-right corner, drawers face -x
W, D, H = 0.5, 0.635, 1.32
box("CabBody", (D, W, H), (CX + 0.0, CY, H / 2), mat=M["steel"], bevel=0.006)
FX = CX - D / 2              # drawer-front plane
DRW_H = (H - 0.05) / 4
OPEN = 0.48
for i in range(4):
    z0 = 0.04 + i * DRW_H
    op = OPEN if i == 0 else 0.0
    zc = z0 + DRW_H / 2
    front = box(f"DrawerFront{i}", (0.022, W - 0.02, DRW_H - 0.012), (FX - 0.011 - op, CY, zc), mat=M["steel"],
                bevel=0.005)
    box(f"Pull{i}", (0.03, 0.14, 0.025), (FX - 0.035 - op, CY, zc + 0.03), mat=M["chrome"], bevel=0.006)
    box(f"Holder{i}", (0.006, 0.17, 0.06), (FX - 0.025 - op, CY, zc + 0.1), mat=M["chrome"], bevel=0.002)
    if i == 0:
        plane("DrawerLabel", 0.155, 0.05, (FX - 0.0285 - op, CY, zc + 0.1), (0, 0, -90),
              lib.image_mat("M_DrawerLabel", lib.GEN / "drawer_label.png", rough=0.8))
    else:
        old = ["CASES 01-04", "SALTMARSH", "MISC."][i - 1]
        box(f"OldCard{i}", (0.002, 0.088, 0.03), (FX - 0.0285 - op, CY, zc + 0.1), mat=lib.basic(
            f"M_OldCard{i}", lib.hexc("#d9cfb2"), 0.8), bevel=0)
        text(f"OldCardTxt{i}", old, 0.011, (FX - 0.0298 - op, CY, zc + 0.1), (90, 0, -90),
             lib.basic("M_TypeInk", (0.03, 0.03, 0.03), 0.6), lib.FONT_TYPE)
# the open drawer's box (sides, back, bottom) and its contents
dz0 = 0.04 + 0.02
for nm_, dims, loc in (("DrawerSideL", (D - 0.05, 0.01, DRW_H - 0.06), (FX - OPEN + (D - 0.05) / 2, CY - W / 2 + 0.03, dz0 + (DRW_H - 0.06) / 2)),
                       ("DrawerSideR", (D - 0.05, 0.01, DRW_H - 0.06), (FX - OPEN + (D - 0.05) / 2, CY + W / 2 - 0.03, dz0 + (DRW_H - 0.06) / 2)),
                       ("DrawerBottom", (D - 0.05, W - 0.06, 0.01), (FX - OPEN + (D - 0.05) / 2, CY, dz0)),
                       ("DrawerBack", (0.01, W - 0.06, DRW_H - 0.06), (FX - OPEN + D - 0.05, CY, dz0 + (DRW_H - 0.06) / 2))):
    box(nm_, dims, loc, mat=M["steel"], bevel=0.002)
box("CabCavity", (0.02, W - 0.04, DRW_H - 0.02), (FX + 0.005, CY, 0.04 + DRW_H / 2), mat=M["dark"], bevel=0)
# hanging suspension files with manila folders standing in them, tabs up
for k in range(9):
    x = FX - OPEN + 0.07 + k * 0.05
    lean = lib.RNG.uniform(-8, 8)
    box(f"Susp{k}", (0.004, W - 0.08, DRW_H - 0.1), (x, CY, dz0 + 0.02 + (DRW_H - 0.1) / 2), rot=(0, lean, 0),
        mat=M["susp"] if k % 3 else M["manila"], bevel=0.001)
    box(f"Tab{k}", (0.003, 0.06, 0.02), (x, CY - 0.15 + (k % 4) * 0.09, dz0 + DRW_H - 0.06), rot=(0, lean, 0),
        mat=lib.basic(f"M_Tab{k % 2}", [lib.hexc("#e8e2cc"), lib.hexc("#b5c2cc")][k % 2], 0.6), bevel=0)
# tomorrow's folder lying across the top of the files, the crime-scene print clipped to it
fz = dz0 + DRW_H - 0.035
folder = plane("TomorrowFolder", 0.33, 0.25, (FX - OPEN + 0.26, CY - 0.02, fz), (-90 + 6, 0, 264),   # top edge toward the drawer back
               lib.image_mat("M_FolderFront", lib.GEN / "folder_front.png", rough=0.75, bump=0.25))
folder.modifiers.new("Solid", "SOLIDIFY").thickness = 0.003
photo = plane("CrimePhoto", 0.127, 0.1, (FX - OPEN + 0.3, CY - 0.06, fz + 0.012), (-90 + 6, 0, 258),
              lib.image_mat("M_CrimePhoto", lib.GEN / "crime_photo.png", rough=0.25, coat=0.4))
photo.modifiers.new("Solid", "SOLIDIFY").thickness = 0.0005
pcx, pcy = FX - OPEN + 0.3, CY - 0.06            # photo centre; its "up" points along (0.98, -0.21)
ux, uy, sx_, sy_ = 0.98, -0.21, -0.21, -0.98
clip = [(pcx + ux * u + sx_ * s_, pcy + uy * u + sy_ * s_, fz + 0.017) for u, s_ in
        ((0.025, 0.006), (0.075, 0.006), (0.075, -0.006), (0.035, -0.006))]
lib.tube_path("PaperClip", clip, 0.0009, M["chrome"])

# the whole cabinet was built facing -x (as OfficeBuilder places it); turn it to face the room (-y) beside the desk so
# the open drawer is not hidden behind the desk
cab = bpy.data.objects.new("CabinetPivot", None)
bpy.context.collection.objects.link(cab)
cab.location = (CX, CY, 0)
bpy.context.view_layer.update()
for o in set(bpy.data.objects) - _before:
    if o.parent is None and o is not cab:
        o.parent = cab
        o.matrix_parent_inverse = cab.matrix_world.inverted()
cab.rotation_euler = (0, 0, math.radians(90))
cab.location = (1.62, 3.62, 0)

# dead pendant (the kit), dust in the lamp light
lib.append_blend(KIT / "SM_LampPendant.blend", "SM_LampPendant_LOD0", (0, 2.0, HT - 0.95), (0, 0, 0))
lib.fog((4, 4, HT), (0, 2, HT / 2), density=0.012, anisotropy=0.45)
lib.camera((0.6, 1.85, 1.45), (1.3, 3.0, 0.45), lens=30, fstop=4.0, focus=1.45)
lib.finish("office_drawer")
