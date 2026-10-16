"""Own-work hero props shared by the Harrow Court reference scenes: flat door, rotary telephone, fluorescent fitting.

All modelled here from primitives (no downloads). Real dimensions: UK flush flat door 838 x 1981 mm in a 2040 mm
frame, GPO 706-style telephone (about 220 x 180 x 120 mm), 5 ft (1500 mm) batten fluorescent fitting.
"""
import math

import bmesh
import bpy
from mathutils import Matrix, Vector

import lib
from lib import box, cyl, text


def _group(name, objs, loc, rot_z):
    root = lib.collect(name, objs)
    root.location = Vector(loc)
    root.rotation_euler = (0, 0, math.radians(rot_z))
    return root


def flat_door(name, loc, rot_z=0.0, number=None, paint="#3d4f45", wall_mat=None, ajar_deg=0.0, chain=True,
              peephole=True, letterbox=True, frame_paint="#d8d0bc", knob="lever", mats=None):
    """A painted flush flat door in its frame, facing -Y (the corridor) in local space. loc = centre of the
    threshold on the corridor face of the wall."""
    W, Hh, T = 0.838, 1.981, 0.044
    mats = mats or {}
    paint_m = mats.get("paint") or lib.pbr(f"M_DoorPaint_{name}", "painted_plaster_wall", size=1.2, tint=paint,
                                           rough_mul=0.45, normal=0.35, grime=0.55, sat=0.4)
    frame_m = mats.get("frame") or lib.pbr(f"M_Frame_{name}", "painted_plaster_wall", size=1.2, tint=frame_paint,
                                           rough_mul=0.5, normal=0.3, grime=0.6, sat=0.4)
    brass = mats.get("brass") or lib.basic("M_DoorBrass", lib.hexc("#b5915a"), rough=0.3, metal=1.0,
                                           rough_var=0.15, grime=0.5)
    steel = mats.get("steel") or lib.basic("M_Chain", (0.6, 0.6, 0.58), rough=0.35, metal=1.0)
    objs = []
    # architrave (frame) on the corridor face
    aw = 0.07
    objs.append(box(f"{name}_ArchL", (aw, 0.022, Hh + 0.06 + aw), (-W / 2 - 0.006 - aw / 2, -0.011, (Hh + 0.06 + aw) / 2),
                    mat=frame_m, bevel=0.005))
    objs.append(box(f"{name}_ArchR", (aw, 0.022, Hh + 0.06 + aw), (W / 2 + 0.006 + aw / 2, -0.011, (Hh + 0.06 + aw) / 2),
                    mat=frame_m, bevel=0.005))
    objs.append(box(f"{name}_ArchT", (W + 0.012 + 2 * aw, 0.022, aw), (0, -0.011, Hh + 0.06 + aw / 2), mat=frame_m,
                    bevel=0.005))
    # lining (reveal)
    for sx in (-1, 1):
        objs.append(box(f"{name}_Lin{sx}", (0.03, 0.12, Hh + 0.06), (sx * (W / 2 + 0.006 + 0.015 - 0.03), 0.06,
                        (Hh + 0.06) / 2), mat=frame_m, bevel=0.002))
    objs.append(box(f"{name}_LinT", (W + 0.06, 0.12, 0.03), (0, 0.06, Hh + 0.06 + 0.015), mat=frame_m, bevel=0.002))
    # the leaf, hinged on the left (local -X), opening inward (+Y)
    leaf = []
    leaf.append(box(f"{name}_Leaf", (W, T, Hh), (W / 2, T / 2, Hh / 2), mat=paint_m, bevel=0.003))
    if peephole:
        leaf.append(cyl(f"{name}_Peep", 0.011, 0.012, (W / 2, -0.004, 1.52), (90, 0, 0), brass, bevel_w=0.003))
        leaf.append(cyl(f"{name}_PeepLens", 0.005, 0.002, (W / 2, -0.0105, 1.52), (90, 0, 0),
                        lib.glass("M_Lens", (0.2, 0.2, 0.22), 0.02), bevel_w=0))
    if letterbox:
        leaf.append(box(f"{name}_Letter", (0.26, 0.008, 0.06), (W / 2, -0.004, 0.95), mat=brass, bevel=0.003))
        leaf.append(box(f"{name}_LetterFlap", (0.22, 0.004, 0.034), (W / 2, -0.009, 0.95), mat=brass, bevel=0.002))
    if number:
        lib.text(f"{name}_No", number, 0.12, (W / 2, -0.007, 1.68), (90, 0, 0), brass, lib.FONT_SANS,
                 extrude=0.004, bevel_d=0.0008)
        leaf.append(bpy.data.objects[f"{name}_No"])
    # handle + escutcheons + Yale-type night latch
    if knob == "lever":
        leaf.append(box(f"{name}_Rose", (0.045, 0.01, 0.17), (W - 0.065, -0.005, 1.0), mat=brass, bevel=0.004))
        leaf.append(lib.tube_path(f"{name}_Lever", [(W - 0.065, -0.012, 1.04), (W - 0.065, -0.05, 1.04),
                                                    (W - 0.18, -0.055, 1.04)], 0.009, brass))
    leaf.append(cyl(f"{name}_Latch", 0.022, 0.012, (W - 0.075, -0.006, 1.42), (90, 0, 0), brass, bevel_w=0.003))
    leaf.append(box(f"{name}_KeySlot", (0.002, 0.004, 0.012), (W - 0.075, -0.0125, 1.42), mat=lib.basic(
        "M_Slot", (0.01, 0.01, 0.01), 0.5), bevel=0))
    hinge = lib.collect(f"{name}_Hinge", leaf)
    hinge.location = (-W / 2, 0.002, 0)
    hinge.rotation_euler = (0, 0, math.radians(ajar_deg))
    objs.append(hinge)
    if chain and ajar_deg == 0:
        # door chain: track on the leaf, chain hanging in a loop to the keeper on the frame (inside face, seen
        # only when open) - from the corridor only the track's screws show, so it goes on the inside here
        pass
    return _group(name, objs, loc, rot_z)


def door_chain(name, start, end, sag=0.05, links=14, mat=None):
    """A hanging chain between two points (local coords already world)."""
    mat = mat or lib.basic("M_ChainSteel", (0.62, 0.62, 0.6), rough=0.3, metal=1.0)
    s, e = Vector(start), Vector(end)
    objs = []
    for i in range(links):
        t = (i + 0.5) / links
        p = s.lerp(e, t) + Vector((0, 0, -sag * 4 * t * (1 - t)))
        tor = bpy.data.meshes.new(f"{name}_{i}")
        bm = bmesh.new()
        bmesh.ops.create_circle(bm, segments=10, radius=0.006)
        bm.to_mesh(tor)
        bm.free()
        o = bpy.data.objects.new(f"{name}_{i}", tor)
        bpy.context.collection.objects.link(o)
        o.location = p
        o.rotation_euler = (math.radians(90 * (i % 2)), 0, math.atan2(e.y - s.y, e.x - s.x))
        o.scale = (1.5, 1, 1)
        sk = o.modifiers.new("Skin", "SKIN")
        for v in o.data.skin_vertices[0].data:
            v.radius = (0.0016, 0.0016)
        o.modifiers.new("Sub", "SUBSURF").levels = 1
        o.data.materials.append(mat)
        objs.append(o)
    return objs


def rotary_phone(name, loc, rot_z=0.0, colour=(0.012, 0.012, 0.012), handset_off=False):
    """GPO 706-style desk telephone: tapered body, dial with ten finger holes, cradle, handset, coiled cord."""
    shell = lib.basic(f"M_Phone_{name}", colour, rough=0.18, coat=0.6, noise_bump=0.03, grime=0.4)
    chrome = lib.basic("M_PhoneMetal", (0.75, 0.75, 0.73), rough=0.15, metal=1.0, rough_var=0.08)
    card = lib.basic("M_DialCard", lib.hexc("#e6dfcc"), rough=0.6)
    ink = lib.basic("M_DialInk", (0.03, 0.03, 0.03), 0.5)
    objs = []
    # body: a box tapering toward the top, front face sloped
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        x, y, z = v.co
        sx = 0.22 if z < 0 else 0.17
        sy = 0.21 if z < 0 else 0.11
        yoff = 0.0 if z < 0 else 0.035
        v.co = Vector((x * sx, y * sy + yoff, (z + 0.5) * 0.105))
    me = bpy.data.meshes.new(f"{name}_Body")
    bm.to_mesh(me)
    bm.free()
    body = bpy.data.objects.new(f"{name}_Body", me)
    bpy.context.collection.objects.link(body)
    me.materials.append(shell)
    bv = body.modifiers.new("Bevel", "BEVEL")
    bv.width, bv.segments = 0.022, 5
    body.modifiers.new("Sub", "SUBSURF").levels = 1
    for p in me.polygons:
        p.use_smooth = True
    objs.append(body)
    # dial on the sloped front face
    slope = math.degrees(math.atan2(0.105, 0.21 / 2 - (0.11 / 2 - 0.035)))
    fc = Vector((0, -0.068, 0.058))
    rot = (slope, 0, 0)
    ring = cyl(f"{name}_DialRing", 0.05, 0.004, fc, (rot[0], 0, 0), card, verts=48, bevel_w=0.001, origin="center")
    objs.append(ring)
    # finger plate in the body colour; the white number ring shows through its ten holes
    disc = cyl(f"{name}_Dial", 0.047, 0.006, fc, (rot[0], 0, 0), shell, verts=48, bevel_w=0.001, origin="center")
    n = Vector((0, 0, 1))
    n.rotate(disc.rotation_euler)
    disc.location = fc + n * 0.004
    for i in range(10):
        a = math.radians(60 + i * 27)
        hc = cyl(f"{name}_Hole{i}", 0.0075, 0.03, (0, 0, 0), (0, 0, 0), None, verts=16, bevel_w=0, origin="center")
        hc.location = (math.cos(a) * 0.034, math.sin(a) * 0.034, 0)
        hc.parent = disc
        hc.display_type = "WIRE"
        hc.hide_render = True
        mod = disc.modifiers.new(f"Hole{i}", "BOOLEAN")
        mod.object = hc
        mod.operation = "DIFFERENCE"
        objs.append(hc)
    objs.append(disc)
    # dial hub card + finger stop
    hub = cyl(f"{name}_Hub", 0.016, 0.003, (0, 0, 0), (0, 0, 0), card, verts=32, bevel_w=0, origin="center")
    hub.parent = disc
    hub.location = (0, 0, 0.004)
    stop = box(f"{name}_Stop", (0.004, 0.012, 0.006), (0, 0, 0), mat=chrome, bevel=0.001)
    stop.parent = disc
    stop.location = (math.cos(math.radians(30)) * 0.044, math.sin(math.radians(30)) * 0.044 - 0.0, 0.005)
    objs += [hub, stop]
    # cradle prongs
    for sx in (-1, 1):
        objs.append(box(f"{name}_Prong{sx}", (0.02, 0.05, 0.03), (sx * 0.06, 0.045, 0.115), mat=shell, bevel=0.008))
        objs.append(box(f"{name}_Plunger{sx}", (0.012, 0.012, 0.012), (sx * 0.06, 0.03, 0.124), mat=chrome,
                        bevel=0.003))
    # handset: curved grip with ear and mouth cups
    hz = 0.14
    pts = [(-0.11, 0.045, hz), (-0.06, 0.04, hz + 0.022), (0.0, 0.04, hz + 0.028), (0.06, 0.04, hz + 0.022),
           (0.11, 0.045, hz)]
    grip = lib.tube_path(f"{name}_Grip", pts, 0.017, shell, verts=16)
    grip.data.splines[0].type = "NURBS"
    grip.data.splines[0].use_endpoint_u = True
    grip.data.splines[0].order_u = 4
    objs.append(grip)
    for sx in (-1, 1):
        objs.append(cyl(f"{name}_Cup{sx}", 0.033, 0.035, (sx * 0.115, 0.045, hz - 0.03), (0, 0, 0), shell,
                        r2=0.024, bevel_w=0.006))
    # coiled cord from the handset end to the body side
    cu = bpy.data.curves.new(f"{name}_Cord", "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = 0.0028
    sp = cu.splines.new("POLY")
    turns, n_pts = 34, 34 * 10
    sp.points.add(n_pts - 1)
    a0, a1 = Vector((-0.115, 0.06, hz - 0.06)), Vector((-0.13, 0.12, 0.02))
    for i, p in enumerate(sp.points):
        t = i / (n_pts - 1)
        c = a0.lerp(a1, t) + Vector((-0.05 * math.sin(math.pi * t), 0.05 * math.sin(math.pi * t), -0.06 * math.sin(math.pi * t)))
        ang = t * turns * 2 * math.pi
        p.co = (c.x + 0.008 * math.cos(ang), c.y + 0.008 * math.sin(ang) * 0.5, c.z + 0.008 * math.sin(ang), 1)
    cord = bpy.data.objects.new(f"{name}_Cord", cu)
    bpy.context.collection.objects.link(cord)
    cu.materials.append(shell)
    objs.append(cord)
    return _group(name, objs, loc, rot_z)


def fluorescent(name, loc, rot_z=0.0, length=1.5, lit=True, strength=1.0, tube_rgb=None, diffuser=False):
    """Surface-mounted 5 ft batten: white enamel body, bare tube (or opal diffuser), with the area light under it."""
    enamel = lib.basic("M_BattenEnamel", lib.hexc("#e4e0d4"), rough=0.35, grime=0.6)
    tube_on = lib.emit(f"M_Tube_{name}", tube_rgb or lib.FLUO, 9.0 * strength) if lit else \
        lib.basic("M_TubeOff", (0.75, 0.75, 0.72), rough=0.2, transmission=0.3)
    objs = [box(f"{name}_Body", (length + 0.04, 0.09, 0.06), (0, 0, -0.03), mat=enamel, bevel=0.01)]
    objs.append(cyl(f"{name}_Tube", 0.0135, length, (-length / 2, 0, -0.085), (0, 90, 0), tube_on, verts=16,
                    bevel_w=0, origin="bottom"))
    for sx in (-1, 1):
        objs.append(box(f"{name}_Cap{sx}", (0.03, 0.05, 0.05), (sx * (length / 2 + 0.005), 0, -0.075),
                        mat=enamel, bevel=0.005))
        objs.append(cyl(f"{name}_End{sx}", 0.0145, 0.025, (sx * (length / 2 - 0.012), 0, -0.085), (0, 90, 0),
                        lib.basic("M_TubeEnd", (0.3, 0.3, 0.3), 0.4, metal=1.0), verts=16, bevel_w=0, origin="center"))
    if lit:
        l = lib.area(f"{name}_Light", (0, 0, -0.1), size=(length, 0.04), energy=55 * strength, color=tube_rgb or lib.FLUO,
                     rot=(0, 0, 0))
        objs.append(l)
    return _group(name, objs, loc, rot_z)
