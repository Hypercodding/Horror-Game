"""Harrow Court second-floor corridor at night: polished lino, flat doors with brass numbers, peepholes and letter
plates, one door open on its chain, a TV's light under another, a doormat, the fire hose reel, half the lights out.

    blender -b --factory-startup -P blender/scripts/tomorrow_refs/corridor.py -- [--preview]
"""
import math
import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
import lib  # noqa: E402
import props_own  # noqa: E402
from lib import box, cyl, plane, text  # noqa: E402

L, W2, HT = 13.0, 0.9, 2.6
sc = lib.setup(samples=256, exposure=1.9, world_rgb=(0.003, 0.004, 0.006))

M = {}
M["lino"] = lib.pbr("M_Lino", "linoleum_brown", size=1.6, tint=(0.78, 0.62, 0.5), rough_mul=0.35, rough_add=0.02,
                    grime=0.6, sat=0.8)
M["border"] = lib.pbr("M_LinoBorder", "linoleum_brown", size=1.6, tint=(0.25, 0.16, 0.12), rough_mul=0.4, grime=0.5)
M["paint"] = lib.pbr("M_Wall", "painted_plaster_wall", size=1.4, tint=lib.hexc("#b9b7a2"), rough_mul=0.9, normal=1.3,
                     grime=0.55, sat=0.5)
M["gloss"] = lib.pbr("M_DadoGloss", "painted_plaster_wall", size=2.0, tint=lib.hexc("#5d4034"), rough_mul=0.3,
                     normal=0.5, grime=0.5, sat=0.35)
M["rail"] = lib.pbr("M_DadoRail", "wood_table_001", size=0.8, tint=(0.45, 0.3, 0.2), rough_mul=0.5, coat=0.3)
M["skirt"] = lib.basic("M_Skirt", (0.03, 0.025, 0.02), rough=0.3, coat=0.4, grime=0.9, rough_var=0.25)
M["ceiling"] = lib.pbr("M_Ceiling", "painted_plaster_wall", size=2.5, tint=lib.hexc("#d4d0c2"), grime=0.3, sat=0.4)
M["red"] = lib.basic("M_HoseRed", lib.hexc("#9b2019"), rough=0.35, coat=0.3, grime=0.6)
M["hose"] = lib.basic("M_Hose", lib.hexc("#7a1c14"), rough=0.6, noise_bump=0.2, noise_scale=120, grime=0.4)
M["brass"] = lib.basic("M_Brass", lib.hexc("#b08d57"), rough=0.3, metal=1.0, rough_var=0.15, grime=0.6)
M["opal"] = lib.basic("M_OpalOff", (0.8, 0.8, 0.78), rough=0.2, transmission=0.4, sss=0.2)

# ---------------------------------------------------------------- shell
box("Floor", (L + 1, 2 * W2, 0.1), (L / 2, 0, -0.05), mat=M["lino"], bevel=0)
for sy in (-1, 1):
    box(f"Border{sy}", (L + 1, 0.15, 0.002), (L / 2, sy * (W2 - 0.075), 0.001), mat=M["border"], bevel=0)
box("Ceiling", (L + 1, 2 * W2, 0.1), (L / 2, 0, HT + 0.05), mat=M["ceiling"], bevel=0)
DOORS_N = {"2A": 4.4, "2C": 10.2}      # north wall (y = +0.9), flats 2A and 2C
DOORS_S = {"2B": 3.0, "2D": 8.6}       # south wall (y = -0.9): 2B (the Vales), 2D (the nurse, out)
HOSE_X = 6.6
kw = dict(dado=M["gloss"], dado_h=1.1, rail=M["rail"], rail_h=1.1, skirt=M["skirt"])
kw["inside"] = (6.0, 0.0)
lib.wall("WallN", (L, W2), (-0.5, W2), HT, M["paint"],
         [(L - x - 0.48, L - x + 0.48, 0, 2.11) for x in DOORS_N.values()] + [(L - HOSE_X - 0.38, L - HOSE_X + 0.38, 0.85, 1.85)],
         **kw)
lib.wall("WallS", (-0.5, -W2), (L, -W2), HT, M["paint"], [(x + 0.5 - 0.48, x + 0.5 + 0.48, 0, 2.11)
                                                          for x in DOORS_S.values()], **kw)
# end wall with a steel casement window onto the night
lib.wall("WallEnd", (L, -W2), (L, W2), HT, M["paint"], [(0.45, 1.35, 0.9, 2.2)], **kw)
lib.wall("WallStart", (-0.5, W2), (-0.5, -W2), HT, M["paint"], [(0.2, 1.6, 0, 2.3)], **kw)
win = lib.basic("M_WinSteel", lib.hexc("#d9d6cc"), rough=0.4, grime=0.5)
for z in (0.9, 1.55, 2.2):
    box(f"WinH{z}", (0.06, 0.9, 0.035), (L + 0.08, 0, z), mat=win, bevel=0.003)
for y in (-0.45, 0.0, 0.45):
    box(f"WinV{y}", (0.06, 0.035, 1.3), (L + 0.08, y, 1.55), mat=win, bevel=0.003)
box("WinGlass", (0.004, 0.9, 1.3), (L + 0.09, 0, 1.55), mat=lib.glass("M_WinGlass", rough=0.03, dirt=0.3), bevel=0)
box("WinSill", (0.25, 1.0, 0.04), (L + 0.0, 0, 0.88), mat=M["skirt"], bevel=0.006)
plane("NightCard", 4, 3, (L + 2.5, 0, 1.6), (0, 0, 90), lib.emit("M_Night", (0.22, 0.28, 0.38), 0.02))
lib.area("NightSpill", (L + 0.6, 0, 1.6), (L - 2, 0, 0.2), size=(0.9, 1.2), energy=3, color=(0.55, 0.65, 0.85))

# ---------------------------------------------------------------- doors
paints = {"2A": "#33473c", "2B": "#5a2d26", "2C": "#2f3e4f", "2D": "#4b4a3a"}
doors = {}
for n, x in DOORS_N.items():
    doors[n] = props_own.flat_door(f"Door{n}", (x, W2, 0), rot_z=0, number=n, paint=paints[n],
                                   ajar_deg=15 if n == "2A" else 0)
for n, x in DOORS_S.items():
    doors[n] = props_own.flat_door(f"Door{n}", (x, -W2, 0), rot_z=180, number=n, paint=paints[n])
# 2A open on its chain: chain from the keeper on the lining to the track on the leaf's inside face
W = 0.838
a = math.radians(15)
x2a = DOORS_N["2A"]
edge = (x2a - W / 2 + W * math.cos(a) - 0.02, W2 + W * math.sin(a) + 0.03, 1.45)
props_own.door_chain("Chain2A", (x2a + W / 2 - 0.01, W2 + 0.14, 1.46), edge, sag=0.03, links=12)
# 2A's dark hall beyond the gap, a lamp on somewhere deep inside
box("Hall2A_floor", (2.0, 3.0, 0.02), (x2a, W2 + 1.7, -0.01), mat=M["border"], bevel=0)
for nm_, dims, loc in (("Hall2A_L", (0.1, 3.0, HT), (x2a - 1.0, W2 + 1.7, HT / 2)),
                       ("Hall2A_R", (0.1, 3.0, HT), (x2a + 1.0, W2 + 1.7, HT / 2)),
                       ("Hall2A_B", (2.0, 0.1, HT), (x2a, W2 + 3.2, HT / 2)),
                       ("Hall2A_T", (2.0, 3.0, 0.1), (x2a, W2 + 1.7, HT + 0.05))):
    box(nm_, dims, loc, mat=M["paint"], bevel=0)
lib.point("Hall2A_lamp", (x2a + 0.5, W2 + 1.2, 1.5), energy=14, color=lib.kelvin(2400), radius=0.1)
# 2D: the nurse is out (2D in the design is empty till 23:10) - so the TV is 2C, north, light under its door
x2c = DOORS_N["2C"]
hinge = bpy.data.objects["Door2C_Hinge"]
hinge.location.z += 0.012                       # undercut: 12 mm gap under the leaf
for nm_, dims, loc in (("Room2C_floor", (2.4, 3.5, 0.02), (x2c, W2 + 1.9, -0.01)),
                       ("Room2C_L", (0.1, 3.5, HT), (x2c - 1.2, W2 + 1.9, HT / 2)),
                       ("Room2C_R", (0.1, 3.5, HT), (x2c + 1.2, W2 + 1.9, HT / 2)),
                       ("Room2C_B", (2.4, 0.1, HT), (x2c, W2 + 3.6, HT / 2)),
                       ("Room2C_T", (2.4, 3.5, 0.1), (x2c, W2 + 1.9, HT + 0.05))):
    box(nm_, dims, loc, mat=lib.basic("M_Room2C", (0.5, 0.48, 0.45), 0.8), bevel=0)
tv_light = lib.area("TV2C", (x2c + 0.1, W2 + 0.5, 0.12), (x2c, W2 - 0.4, 0.0), size=(0.6, 0.15), energy=900,
                    color=(1.0, 0.82, 0.62))   # a warm old set, flickering: the spill fans out under the door
# doormat outside 2B (the Vales), and a pint of milk on the step
box("Mat2B", (0.75, 0.45, 0.016), (DOORS_S["2B"], -W2 + 0.3, 0.008), rot=(0, 0, -3),
    mat=lib.basic("M_Mat", lib.hexc("#4e3c2a"), rough=0.95, noise_bump=1.2, noise_scale=280, grime=0.5), bevel=0.004)
milk = lib.basic("M_MilkGlass", (0.95, 0.95, 0.93), rough=0.05, transmission=0.6)
cyl("MilkBottle", 0.035, 0.2, (DOORS_S["2B"] + 0.48, -W2 + 0.1, 0.0), mat=lib.basic("M_Milk", (0.93, 0.93, 0.9), 0.15,
    coat=0.8, sss=0.3), r2=0.022, bevel_w=0.004)
cyl("MilkCap", 0.0225, 0.006, (DOORS_S["2B"] + 0.48, -W2 + 0.1, 0.2), mat=lib.basic("M_Foil", (0.8, 0.78, 0.7), 0.25,
    metal=1.0, noise_bump=0.5, noise_scale=200), bevel_w=0.001)

# ---------------------------------------------------------------- fire hose reel in its recess (north wall)
hz = 1.35
box("HoseRecessBack", (0.76, 0.02, 1.0), (HOSE_X, W2 + 0.18, hz), mat=M["paint"], bevel=0)
cyl("HoseDrum", 0.27, 0.03, (HOSE_X, W2 + 0.12, hz), (90, 0, 0), M["red"], bevel_w=0.004, origin="center")
cyl("HoseHub", 0.08, 0.17, (HOSE_X, W2 + 0.09, hz), (90, 0, 0), M["red"], bevel_w=0.006, origin="center")
for i in range(5):   # coiled hose on the drum
    r = 0.11 + i * 0.028
    t = bpy.data.curves.new(f"Coil{i}", "CURVE")
    t.dimensions = "3D"
    t.bevel_depth = 0.0125
    sp = t.splines.new("POLY")
    sp.points.add(63)
    for k, p in enumerate(sp.points):
        ang = k / 63 * 2 * math.pi
        p.co = (HOSE_X + r * math.cos(ang), W2 + 0.04 - i * 0.002, hz + r * math.sin(ang), 1)
    sp.use_cyclic_u = True
    o = bpy.data.objects.new(f"Coil{i}", t)
    bpy.context.collection.objects.link(o)
    t.materials.append(M["hose"])
lib.tube_path("HoseTail", [(HOSE_X + 0.23, W2 + 0.03, hz - 0.05), (HOSE_X + 0.3, W2 - 0.0, hz - 0.3),
                           (HOSE_X + 0.26, W2 - 0.02, hz - 0.5)], 0.0125, M["hose"])
cyl("Nozzle", 0.016, 0.14, (HOSE_X + 0.26, W2 - 0.02, hz - 0.64), mat=M["brass"], r2=0.008, bevel_w=0.002)
box("HoseValve", (0.06, 0.06, 0.08), (HOSE_X - 0.3, W2 + 0.12, hz + 0.38), mat=M["brass"], bevel=0.006)
sign = lib.basic("M_SignEnamel", lib.hexc("#e8e4da"), rough=0.2, coat=0.6, grime=0.4)
box("HoseSign", (0.36, 0.006, 0.09), (HOSE_X, W2 - 0.004, 2.0), mat=sign, bevel=0.003)
text("HoseSignTxt", "FIRE HOSE REEL", 0.038, (HOSE_X, W2 - 0.0075, 2.0), (90, 0, 0), M["red"], lib.FONT_SANS)

# ---------------------------------------------------------------- ceiling lights: opal globes, two of four dead
for i, x in enumerate((1.4, 4.8, 8.2, 11.6)):
    lit = i in (0, 1, 3)
    cyl(f"Gallery{i}", 0.09, 0.03, (x, 0, HT - 0.03), mat=M["brass"], bevel_w=0.004)
    g = cyl(f"Globe{i}", 0.13, 0.22, (x, 0, HT - 0.25), mat=lib.emit(f"M_Globe{i}", lib.kelvin(3200), 3.0) if lit
            else M["opal"], verts=32, r2=0.09, bevel_w=0.04)
    if lit:
        lib.point(f"GlobeLight{i}", (x, 0, HT - 0.2), energy=(45, 50, 0, 18)[i], color=lib.kelvin(3200), radius=0.11)

# a new mat at 2A, wellies at 2D, heel scuffs along the skirting, the timer switch by the stair door
box("Mat2A", (0.7, 0.42, 0.014), (x2a, W2 - 0.28, 0.007), rot=(0, 0, 2),
    mat=lib.basic("M_MatNew", lib.hexc("#7a2e25"), rough=0.9, noise_bump=0.8, noise_scale=300), bevel=0.004)
lib.append_blend(lib.ROOT / "blender/props/SM_RubberBoots.blend", "SM_RubberBoots", (DOORS_S["2D"] + 0.62, -W2 + 0.2, 0.0),
                 (0, 0, 160))
for i in range(40):
    sy = lib.RNG.choice((-1, 1))
    x = lib.RNG.uniform(0.5, L - 0.5)
    box(f"Scuff{i}", (lib.RNG.uniform(0.04, 0.2), 0.002, lib.RNG.uniform(0.006, 0.02)),
        (x, sy * (W2 - 0.023), lib.RNG.uniform(0.03, 0.12)), rot=(0, lib.RNG.uniform(-15, 15), 0),
        mat=lib.basic("M_ScuffMark", (0.015, 0.015, 0.015), 0.5, alpha=0.55), bevel=0)
cyl("TimerBoxC", 0.045, 0.035, (1.15, -W2 + 0.018, 1.32), (90, 0, 0), lib.basic("M_Bakelite", (0.03, 0.022, 0.018), 0.25,
    coat=0.4), bevel_w=0.006)
cyl("TimerBtnC", 0.016, 0.02, (1.15, -W2 + 0.04, 1.32), (90, 0, 0), M["brass"], bevel_w=0.004)
box("SwitchPlate", (0.085, 0.01, 0.085), (1.35, -W2 + 0.005, 1.32), mat=lib.basic("M_SwitchPlate", lib.hexc("#e9e4d6"),
    0.3, grime=0.6), bevel=0.004)
box("SwitchRocker", (0.02, 0.012, 0.035), (1.35, -W2 + 0.014, 1.33), rot=(8, 0, 0), mat=lib.basic("M_Rocker",
    lib.hexc("#e9e4d6"), 0.3), bevel=0.003)
lib.fog((L + 1, 2 * W2, HT), (L / 2, 0, HT / 2), density=0.008, anisotropy=0.3)
lib.camera((0.15, -0.42, 1.65), (L, 0.3, 1.3), lens=30, fstop=4.0, focus=4.5)
lib.finish("corridor")
