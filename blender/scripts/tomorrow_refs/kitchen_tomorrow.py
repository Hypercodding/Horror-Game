"""Flat 2B's kitchen, tomorrow (Thursday 23:52, after the death), seen from the hall by torchlight through the police
tape: chair pushed back, the dumbwaiter hatch ajar, tea service with one cup tipped, knife block one short, a white
sheet over a shape on the lino (suggested, never shown: no gore, no blood, no body visible).

    blender -b --factory-startup -P blender/scripts/tomorrow_refs/kitchen_tomorrow.py -- [--preview] [--photo]

--photo renders the flash-lit evidence print used in the office scene (gen/crime_photo.png).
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

PHOTO = "--photo" in lib.ARGS
RX, RY, HT = 3.0, 3.6, 2.6
sc = lib.setup(samples=256, exposure=1.3, world_rgb=(0.002, 0.0025, 0.004))

M = {}
M["lino"] = lib.pbr("M_KitchenLino", "old_linoleum_flooring_01", size=2.0, tint=(0.85, 0.82, 0.75), rough_mul=0.6,
                    sat=0.55, grime=0.8)
M["wall"] = lib.pbr("M_KitchenWall", "painted_plaster_wall", size=2.0, tint=lib.hexc("#cfc8a6"), rough_mul=0.8,
                    normal=0.6, grime=0.65, sat=0.6)
M["tiles"] = lib.pbr("M_Splash", "T_TileWall", size=0.9, tint=lib.hexc("#efe9d6"), grime=0.5)
M["unit"] = lib.pbr("M_UnitPaint", "painted_plaster_wall", size=1.2, tint=lib.hexc("#9fb3a6"), rough_mul=0.4,
                    normal=0.3, grime=0.6, sat=0.5)
M["formica"] = lib.basic("M_Formica", lib.hexc("#d9d3c0"), rough=0.3, coat=0.3, grime=0.5, noise_bump=0.02)
M["chrome"] = lib.basic("M_Chrome", (0.8, 0.8, 0.78), rough=0.12, metal=1.0, rough_var=0.06)
M["steel"] = lib.basic("M_Steel", (0.7, 0.7, 0.68), rough=0.28, metal=1.0, rough_var=0.12, grime=0.4)
M["enamel"] = lib.basic("M_CookerEnamel", lib.hexc("#e8e3d6"), rough=0.2, coat=0.5, grime=0.7)
M["black"] = lib.basic("M_Black", (0.02, 0.02, 0.02), rough=0.5)
M["wood"] = lib.pbr("M_Block", "wood_table_001", size=0.6, tint=(0.62, 0.42, 0.26), rough_mul=0.6, grime=0.4)
M["sheet"] = lib.pbr("M_Sheet", "rough_linen", size=0.5, tint=(1.0, 1.0, 1.0), sat=0.0, val=1.25, grime=0.25)
M["ceiling"] = lib.pbr("M_Ceil", "painted_plaster_wall", size=2.5, tint=lib.hexc("#d2cdbd"), grime=0.3, sat=0.3)

# ---------------------------------------------------------------- room
box("Floor", (RX + 2, RY + 3, 0.1), (RX / 2, RY / 2 - 1, -0.05), mat=M["lino"], bevel=0)
box("Ceiling", (RX + 2, RY + 3, 0.1), (RX / 2, RY / 2 - 1, HT + 0.05), mat=M["ceiling"], bevel=0)
DOOR = (0.45, 1.35)
lib.wall("WallFront", (RX, 0), (0, 0), HT, M["wall"], [(RX - DOOR[1], RX - DOOR[0], 0, 2.04)], thick=0.12, inside=(1.5, 1.8))
lib.wall("WallBack", (0, RY), (RX, RY), HT, M["wall"], [(0.45, 1.65, 1.0, 2.2), (1.85, 2.45, 0.95, 1.55)], thick=0.2, inside=(1.5, 1.8))
lib.wall("WallLeft", (0, 0), (0, RY), HT, M["wall"], [], thick=0.12, inside=(1.5, 1.8))
lib.wall("WallRight", (RX, RY), (RX, 0), HT, M["wall"], [], thick=0.12, inside=(1.5, 1.8))
# hall behind the camera
lib.wall("HallL", (0.0, -2.5), (0.0, 0), HT, M["wall"], [], thick=0.1, inside=(0.95, -1.2))
lib.wall("HallR", (1.9, 0), (1.9, -2.5), HT, M["wall"], [], thick=0.1, inside=(0.95, -1.2))
# door frame (architrave) into the kitchen, door swung open against the hall wall
fr = lib.basic("M_FramePaint", lib.hexc("#e2dccb"), rough=0.4, grime=0.6)
for x in DOOR:
    box(f"Arch{x}", (0.065, 0.02, 2.1), (x, -0.13, 1.05), mat=fr, bevel=0.004)
box("ArchT", (DOOR[1] - DOOR[0] + 0.13, 0.02, 0.065), ((DOOR[0] + DOOR[1]) / 2, -0.13, 2.07), mat=fr, bevel=0.004)

# ---------------------------------------------------------------- units along the left wall: sink, drainer, cupboards
UZ = 0.9
for i, y0 in enumerate((0.6, 1.2, 1.8, 2.4, 3.0)):
    box(f"Base{i}", (0.55, 0.6, UZ - 0.1), (0.31, y0 + 0.3, 0.1 + (UZ - 0.1) / 2), mat=M["unit"], bevel=0.004)
    box(f"BaseDoor{i}", (0.02, 0.56, 0.62), (0.595, y0 + 0.3, 0.46), mat=M["unit"], bevel=0.004)
    box(f"BaseDrawer{i}", (0.02, 0.56, 0.14), (0.595, y0 + 0.3, 0.86 - 0.08), mat=M["unit"], bevel=0.004)
    box(f"Handle{i}", (0.015, 0.1, 0.012), (0.61, y0 + 0.3, 0.79), mat=M["chrome"], bevel=0.004)
    box(f"Handle2{i}", (0.015, 0.012, 0.1), (0.61, y0 + 0.52, 0.6), mat=M["chrome"], bevel=0.004)
box("Plinth", (0.5, 3.0, 0.1), (0.28, 2.1, 0.05), mat=M["black"], bevel=0)
box("Worktop", (0.62, 3.0, 0.035), (0.33, 2.1, UZ + 0.017), mat=M["formica"], bevel=0.006)
box("Sink", (0.5, 1.0, 0.03), (0.33, 2.7, UZ + 0.04), mat=M["steel"], bevel=0.004)
box("SinkBowl", (0.36, 0.45, 0.17), (0.33, 2.85, UZ - 0.05), mat=M["steel"], bevel=0.01)
cyl("Tap", 0.012, 0.25, (0.08, 2.85, UZ + 0.04), mat=M["chrome"], bevel_w=0.002)
lib.tube_path("TapSpout", [(0.08, 2.85, UZ + 0.28), (0.2, 2.85, UZ + 0.28), (0.24, 2.85, UZ + 0.22)], 0.01, M["chrome"])
# tiled splashback and wall cupboards
box("Splash", (0.012, 3.0, 0.5), (0.006 + 0.0, 2.1, UZ + 0.28), mat=M["tiles"], bevel=0)
for i, y0 in enumerate((0.6, 1.2, 1.8)):
    box(f"Wall{i}", (0.32, 0.6, 0.7), (0.17, y0 + 0.3, 1.75), mat=M["unit"], bevel=0.004)
    box(f"WallHandle{i}", (0.015, 0.012, 0.08), (0.335, y0 + 0.52, 1.47), mat=M["chrome"], bevel=0.004)
# knife block on the worktop, one knife missing
kb = box("KnifeBlock", (0.1, 0.16, 0.2), (0.4, 1.0, UZ + 0.035 + 0.1), rot=(0, -18, 0), mat=M["wood"], bevel=0.01)
for i, dy in enumerate((-0.045, -0.015, 0.015, 0.045)):
    slot = box(f"KnifeSlot{i}", (0.02, 0.004, 0.06), (0.0, dy, 0.1), mat=M["black"], bevel=0)
    slot.parent = kb
    if i != 1:   # the second slot is empty
        h = box(f"KnifeHandle{i}", (0.022, 0.016, 0.1), (0.0, dy, 0.15), mat=lib.basic("M_KnifeHandle",
                (0.05, 0.035, 0.025), 0.4), bevel=0.006)
        h.parent = kb
        cyl(f"Rivet{i}", 0.003, 0.018, (0.0, dy, 0.15), (90, 0, 0), M["chrome"], bevel_w=0, origin="center").parent = kb
# cooker against the right wall (front faces -x), kettle on the hob
CKX, CKY = RX - 0.3, 2.95
box("Cooker", (0.55, 0.55, 0.9), (CKX, CKY, 0.45), mat=M["enamel"], bevel=0.008)
box("CookerTop", (0.55, 0.55, 0.02), (CKX, CKY, 0.91), mat=M["black"], bevel=0.003)
for dx in (-0.13, 0.13):
    for dy in (-0.13, 0.13):
        cyl(f"Burner{dx}{dy}", 0.05, 0.02, (CKX + dx, CKY + dy, 0.92), mat=M["black"], bevel_w=0.003)
box("Grill", (0.3, 0.55, 0.3), (RX - 0.15, CKY, 1.25), mat=M["enamel"], bevel=0.008)
for i in range(4):
    cyl(f"Knob{i}", 0.018, 0.02, (CKX - 0.285, CKY - 0.18 + i * 0.12, 0.82), (0, 90, 0), M["black"], bevel_w=0.003,
        origin="center")
box("OvenDoorLine", (0.004, 0.5, 0.004), (CKX - 0.277, CKY, 0.72), mat=M["black"], bevel=0)
lib.tube_path("OvenHandle", [(CKX - 0.28, CKY - 0.2, 0.68), (CKX - 0.31, CKY - 0.2, 0.68), (CKX - 0.31, CKY + 0.2, 0.68),
                             (CKX - 0.28, CKY + 0.2, 0.68)], 0.007, M["chrome"])
lib.gltf("vintage_electric_kettle", (CKX - 0.12, CKY - 0.1, 0.93), rot_z=120, scale=0.9)
# window over the sink with a net curtain, the street light beyond
net = lib.basic("M_Net", (0.92, 0.9, 0.85), rough=0.9, alpha=0.55, sheen=0.5)
plane("NetCurtain", 1.15, 0.75, (1.05, RY - 0.02, 1.6), (0, 0, 180), net)
lib.tube_path("NetWire", [(0.45, RY - 0.03, 1.98), (1.65, RY - 0.03, 1.98)], 0.003, M["chrome"])
for z in (1.0, 2.2):
    box(f"WinRail{z}", (1.2, 0.06, 0.04), (1.05, RY + 0.06, z), mat=fr, bevel=0.004)
box("WinMull", (0.04, 0.06, 1.2), (1.05, RY + 0.06, 1.6), mat=fr, bevel=0.004)
box("WinGlass", (1.2, 0.004, 1.2), (1.05, RY + 0.08, 1.6), mat=lib.glass("M_WG", rough=0.03, dirt=0.4), bevel=0)
plane("Outside", 6, 4, (1.0, RY + 3.0, 1.5), (0, 0, 180), lib.emit("M_Outside", (0.3, 0.33, 0.42), 0.06))
lib.area("Street", (1.3, RY + 1.6, 2.6), (1.4, 1.2, 0.0), size=(0.5, 0.5), energy=280, color=(0.75, 0.82, 1.0))
# calendar on the wall
plane("Calendar", 0.24, 0.36, (RX - 0.008, 1.5, 1.6), (0, 0, 90), lib.image_mat("M_Cal", lib.GEN / "calendar.png", 0.8))

# ---------------------------------------------------------------- dumbwaiter hatch (right wall), slightly open
hxc, hz = 2.15, 1.25          # on the back wall, right of the window
hy = RY - 0.005
box("HatchFrameT", (0.7, 0.03, 0.05), (hxc, hy - 0.01, hz + 0.325), mat=fr, bevel=0.004)
box("HatchFrameB", (0.7, 0.03, 0.05), (hxc, hy - 0.01, hz - 0.325), mat=fr, bevel=0.004)
for sx in (-1, 1):
    box(f"HatchFrameS{sx}", (0.05, 0.03, 0.7), (hxc + sx * 0.325, hy - 0.01, hz), mat=fr, bevel=0.004)
box("HatchShaft", (0.6, 0.6, 0.6), (hxc, RY + 0.32, hz), mat=lib.basic("M_ShaftDark", (0.03, 0.028, 0.025), 0.9),
    bevel=0)
box("HatchRope", (0.012, 0.012, 0.6), (hxc + 0.22, RY + 0.4, hz), mat=lib.basic("M_Rope", (0.35, 0.3, 0.22), 0.9),
    bevel=0)
door = box("HatchDoor", (0.58, 0.025, 0.58), (0.29, 0, 0), mat=M["unit"], bevel=0.003)
piv = lib.collect("HatchHinge", [door])
piv.location = (hxc - 0.29, hy - 0.03, hz)
piv.rotation_euler = (0, 0, math.radians(-16))     # unlatched, swung a little into the room
box("HatchKnob", (0.03, 0.02, 0.03), (0.53, -0.025, 0), mat=M["chrome"], bevel=0.008).parent = piv
box("HatchLatch", (0.06, 0.012, 0.02), (hxc + 0.33, hy - 0.025, hz), mat=M["chrome"], bevel=0.003)

# ---------------------------------------------------------------- table, chairs, tea service
TX, TY = 1.95, 2.2
tbl = lib.gltf("dining_table", (TX, TY, 0), rot_z=90, scale=0.62)
tbl.scale = (0.62, 0.62, 0.95)     # a small kitchen table, full height
TOP = 0.786 * 0.95 + 0.012
c1 = lib.gltf("painted_wooden_chair_01", (TX - 0.05, TY - 0.72, 0), rot_z=200, scale=1.0)
c1.rotation_euler = (math.radians(-6), 0, math.radians(205))      # pushed back hard, tipping on its rear legs
c1.location = (TX - 0.18, TY - 0.86, 0.02)
lib.gltf("painted_wooden_chair_01", (TX + 0.05, TY + 0.68, 0), rot_z=0, scale=1.0)
tea = lib.gltf("tea_set_01", (TX - 0.02, TY + 0.02, TOP), rot_z=90, scale=1.0)
# tip one cup on its side and spill a stain on the cloth beside it
for o in tea.children_recursive:
    if o.name.startswith("tea_set_01_cup_small_01"):
        o.rotation_euler.rotate_axis("X", math.radians(88))
        o.location.z += 0.035
    if "plate_large_square" in o.name:
        o.hide_render = True
stain = lib.basic("M_TeaStain", (0.35, 0.22, 0.12), rough=0.5, alpha=0.5)
o = cyl("Stain", 0.09, 0.0005, (TX - 0.13, TY - 0.1, TOP + 0.0003), mat=stain, verts=24, bevel_w=0)
o.scale = (1.4, 0.8, 1)

# ---------------------------------------------------------------- the sheet over the shape (cloth simulation)
proxy = []
for nm_, dims, loc, rz in (("PTorso", (0.36, 0.62, 0.22), (1.15, 1.35, 0.11), 28),
                           ("PHead", (0.2, 0.22, 0.18), (1.32, 1.72, 0.09), 28),
                           ("PLegs", (0.32, 0.85, 0.15), (0.88, 0.75, 0.075), 18),
                           ("PArm", (0.1, 0.5, 0.08), (1.5, 1.2, 0.04), 60)):
    p = box(nm_, dims, loc, rot=(0, 0, rz), mat=None, bevel=0.06, segs=4)
    p.modifiers.new("Col", "COLLISION")
    p.collision.thickness_outer = 0.01
    p.hide_render = True
    proxy.append(p)
fl = box("ClothFloor", (4, 4, 0.02), (1.2, 1.2, -0.01), bevel=0)
fl.modifiers.new("Col", "COLLISION")
fl.hide_render = True
bm = bmesh.new()
bmesh.ops.create_grid(bm, x_segments=70, y_segments=50, size=1.0)
for v in bm.verts:
    v.co.x *= 0.75
    v.co.y *= 1.1
me = bpy.data.meshes.new("Sheet")
bm.to_mesh(me)
bm.free()
sheet = bpy.data.objects.new("Sheet", me)
bpy.context.collection.objects.link(sheet)
sheet.location = (1.1, 1.2, 0.55)
sheet.rotation_euler = (0, 0, math.radians(24))
cl = sheet.modifiers.new("Cloth", "CLOTH")
cl.settings.quality = 6
cl.settings.mass = 0.2
cl.settings.tension_stiffness = 8
cl.settings.compression_stiffness = 8
cl.settings.bending_stiffness = 0.2
cl.collision_settings.distance_min = 0.004
cl.collision_settings.use_self_collision = False
cl.point_cache.frame_end = 60
sc.frame_start, sc.frame_end = 1, 60
for f in range(1, 61):
    sc.frame_set(f)
dg = bpy.context.evaluated_depsgraph_get()
ev = sheet.evaluated_get(dg)
baked = bpy.data.meshes.new_from_object(ev)
draped = bpy.data.objects.new("SheetDraped", baked)
bpy.context.collection.objects.link(draped)
draped.matrix_world = sheet.matrix_world.copy()
bpy.data.objects.remove(sheet, do_unlink=True)
draped.modifiers.new("Solid", "SOLIDIFY").thickness = 0.002
draped.modifiers.new("Sub", "SUBSURF").levels = 1
for p in baked.polygons:
    p.use_smooth = True
baked.materials.append(M["sheet"])
# UVs for the linen weave (planar, metres)
uvl = baked.uv_layers.new(name="UVMap")
for poly in baked.polygons:
    for li in poly.loop_indices:
        co = baked.vertices[baked.loops[li].vertex_index].co
        uvl.data[li].uv = (co.x, co.y)
sc.frame_set(60)
for p in proxy + [fl]:
    p.modifiers.clear()

# wet footprints from the bathroom (hall side) toward the hatch, drying
wet = lib.basic("M_WetPrint", (0.05, 0.045, 0.04), rough=0.04, alpha=0.4)
for i, (x, y) in enumerate(((1.75, 0.4), (2.0, 0.75), (2.15, 1.05), (2.45, 1.2), (2.6, 1.5))):
    o = cyl(f"Print{i}", 0.05, 0.0005, (x, y, 0.0003), (0, 0, -30 + i * 8), wet, verts=16, bevel_w=0)
    o.scale = (0.55, 1.3, 1)

# ---------------------------------------------------------------- police tape across the doorway (sagging X)
tape = lib.image_mat("M_Tape", lib.GEN / "police_tape.png", rough=0.35, coat=0.3, extension="REPEAT")


def tape_strip(name, p0, p1, sag, twist=0.0, width=0.075):
    p0, p1 = Vector(p0), Vector(p1)
    n = 40
    bm = bmesh.new()
    uvl = bm.loops.layers.uv.new("UVMap")
    rows = []
    L = (p1 - p0).length
    for i in range(n + 1):
        t = i / n
        c = p0.lerp(p1, t) + Vector((0, 0.03 * math.sin(t * math.pi * 2), -sag * 4 * t * (1 - t)))
        ang = twist * math.sin(t * math.pi)
        up = Vector((0, math.sin(ang), math.cos(ang))) * width / 2
        rows.append((bm.verts.new(c - up), bm.verts.new(c + up), t * L / 0.9))
    for i in range(n):
        a0, b0, u0 = rows[i]
        a1, b1, u1 = rows[i + 1]
        f = bm.faces.new((a0, a1, b1, b0))
        for loop, uv in zip(f.loops, ((u0, 0), (u1, 0), (u1, 1), (u0, 1))):
            loop[uvl].uv = uv
    o = lib.mesh_from_bm(name, bm, tape)
    o.modifiers.new("Solid", "SOLIDIFY").thickness = 0.0006
    return o


tape_strip("Tape1", (DOOR[0] - 0.04, -0.14, 1.75), (DOOR[1] + 0.04, -0.14, 0.95), sag=0.05, twist=0.5)
tape_strip("Tape2", (DOOR[0] - 0.04, -0.15, 0.9), (DOOR[1] + 0.04, -0.15, 1.55), sag=0.06, twist=-0.7)

lib.fog((RX + 2, RY + 3, HT), (RX / 2, RY / 2 - 1, HT / 2), density=0.03, anisotropy=0.55)

if PHOTO:
    # evidence photograph: flash from above the photographer's head, looking down at the sheet and the table
    sc.render.resolution_x, sc.render.resolution_y = 1000, 700
    sc.cycles.samples = 96
    for o in bpy.data.objects:
        if o.name.startswith("Tape") or o.name == "Fog":
            o.hide_render = True
    sc.view_settings.exposure = -0.5
    lib.point("Flash", (1.3, 0.1, 2.4), energy=40, color=(1, 1, 1), radius=0.05)
    lib.camera((1.25, 0.05, 2.3), (1.4, 1.6, 0.0), lens=24)
    out = lib.SCRATCH / "crime_photo_src.png"
    lib.SCRATCH.mkdir(parents=True, exist_ok=True)
    sc.render.filepath = str(out)
    bpy.ops.render.render(write_still=True)
    import subprocess
    subprocess.run([str(lib.VENV_PY), str(Path(__file__).with_name("textures_gen.py")), "photo", str(out)], check=True)
else:
    cam_loc = Vector((1.06, -1.05, 1.62))
    lib.camera(cam_loc, (1.62, 2.4, 0.5), lens=28, fstop=2.8, focus=2.6)
    lib.torch(cam_loc + Vector((0.18, 0.1, -0.3)), (1.35, 1.65, 0.25), energy=120, angle=44)
    lib.point("HallSpill", (0.95, -2.3, 2.3), energy=2, color=lib.kelvin(3600), radius=0.2)
    lib.finish("kitchen_tomorrow")
