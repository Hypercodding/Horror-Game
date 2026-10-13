"""The Matron, stage 2: her uniform (cloth simulation, applied as static meshes for the hero render).

  - Bodice: a shell grown off the posed body, from the hips to a high starched collar, sleeves to the elbow
  - Skirt: a long flared tube pinned at the waist, simulated against her legs, the hem torn
  - Veil: a nurse's veil pinned to the crown, simulated so it drapes over her lolled head and face

    blender -b blender/matron/matron_body.blend -P blender/scripts/matron/clothes.py -- --out blender/matron/matron_dressed.blend
"""
from __future__ import annotations

import math
import random
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import body as B  # noqa: E402  (region tests on the original base mesh)

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = Path(argv[argv.index("--out") + 1])
FRAMES = int(argv[argv.index("--frames") + 1]) if "--frames" in argv else 45

scene = bpy.context.scene
rig = bpy.data.objects["RIG-Matron"]
body = bpy.data.objects["GEO-Matron_body"]


def posed_copy(name, level=0):
    """The posed body as a plain mesh in world space (multires at `level`)."""
    mr = body.modifiers["Multires"]
    keep = mr.levels
    mr.levels = level
    deps = bpy.context.evaluated_depsgraph_get()
    ev = body.evaluated_get(deps)
    me = bpy.data.meshes.new_from_object(ev)
    mr.levels = keep
    me.transform(body.matrix_world)
    o = bpy.data.objects.new(name, me)
    scene.collection.objects.link(o)
    return o


def link(obj):
    if obj.name not in scene.collection.objects:
        scene.collection.objects.link(obj)


def cloth(obj, pin_group, frames, mass=0.3, bending=5.0, shrink=0.0):
    m = obj.modifiers.new("Cloth", "CLOTH")
    s = m.settings
    s.quality = 8
    s.mass = mass
    s.tension_stiffness = 25
    s.compression_stiffness = 25
    s.bending_stiffness = bending
    s.air_damping = 1.0
    s.vertex_group_mass = pin_group
    s.shrink_min = shrink
    c = m.collision_settings
    c.distance_min = 0.006
    c.use_self_collision = False
    m.point_cache.frame_start = 1
    m.point_cache.frame_end = frames
    return m


def collider(obj, thickness=0.008):
    m = obj.modifiers.new("Collision", "COLLISION")
    obj.collision.thickness_outer = thickness
    obj.collision.cloth_friction = 40   # the veil must catch on the head, not slide off
    return m


def simulate_and_apply(objs, frames):
    for f in range(1, frames + 1):
        scene.frame_set(f)
    for o in objs:
        with bpy.context.temp_override(object=o, active_object=o):
            bpy.ops.object.modifier_apply(modifier="Cloth")


# ------------------------------------------------------------------ bodice

def bodice(orig):
    shell = posed_copy("GEO-Matron_bodice", level=0)
    bm = bmesh.new()
    bm.from_mesh(shell.data)
    bm.verts.ensure_lookup_table()
    drop = []
    for v, o in zip(bm.verts, orig):
        wa = B.arm_weight(o)
        if wa > 0.5:
            side = 1 if o.x >= 0 else -1
            s = Vector((B.SHOULDER.x * side, B.SHOULDER.y, B.SHOULDER.z))
            h = Vector((B.HAND.x * side, B.HAND.y, B.HAND.z))
            t = (o - s).dot((h - s).normalized()) / (h - s).length
            if t > 0.5:            # sleeves end just below the elbow
                drop.append(v)
            continue
        if o.z < 0.84 or o.z > 1.395:   # hips to a high collar under the jaw
            drop.append(v)
    bmesh.ops.delete(bm, geom=drop, context="VERTS")
    bm.to_mesh(shell.data)
    bm.free()
    # starched cotton does not follow anatomy: smooth the base shape hard before subdividing
    sm = shell.modifiers.new("Starch", "SMOOTH")     # stable (a strong Laplacian smooth broke the normals)
    sm.factor = 0.8
    sm.iterations = 30
    shell.modifiers.new("Sub", "SUBSURF").levels = 2
    d = shell.modifiers.new("Off", "DISPLACE")
    d.strength = 0.036
    d.mid_level = 0.0

    sol = shell.modifiers.new("Thick", "SOLIDIFY")
    sol.thickness = 0.004
    sol.offset = 1.0
    for p in shell.data.polygons:
        p.use_smooth = True
    return shell


# ------------------------------------------------------------------ skirt

def ring(orig_mesh_verts, posed_verts, z0, z1):
    pts = [p for p, o in zip(posed_verts, orig_mesh_verts) if z0 <= o.z <= z1 and B.arm_weight(o) < 0.1]
    c = sum(pts, Vector()) / len(pts)
    r = max(math.hypot(p.x - c.x, p.y - c.y) for p in pts)
    return c, r


def skirt(orig, posed):
    waist_c, waist_r = ring(orig, posed, 0.93, 0.98)
    floor = min(p.z for p in posed)
    top, bottom = waist_c.z, floor + 0.04
    segs, rows = 64, 36
    bm = bmesh.new()
    grid = []
    for j in range(rows + 1):
        u = j / rows
        z = top + (bottom - top) * u
        r = waist_r + 0.02 + (0.5 - waist_r) * u ** 1.4      # flares to the floor
        row = []
        for i in range(segs):
            a = 2 * math.pi * i / segs
            row.append(bm.verts.new((waist_c.x + r * math.cos(a), waist_c.y + r * math.sin(a) * 0.85, z)))
        grid.append(row)
    for j in range(rows):
        for i in range(segs):
            bm.faces.new((grid[j][i], grid[j][(i + 1) % segs], grid[j + 1][(i + 1) % segs], grid[j + 1][i]))
    me = bpy.data.meshes.new("GEO-Matron_skirt")
    bm.to_mesh(me)
    bm.free()
    sk = bpy.data.objects.new("GEO-Matron_skirt", me)
    link(sk)
    pin = sk.vertex_groups.new(name="pin")
    pin.add(list(range(segs)), 1.0, "REPLACE")
    pin.add(list(range(segs, 2 * segs)), 0.6, "REPLACE")
    for p in me.polygons:
        p.use_smooth = True
    cloth(sk, "pin", FRAMES, mass=0.35, bending=2.0)
    return sk


# ------------------------------------------------------------------ veil

def veil():
    """Dropped from above onto the lolled head: it falls over the side of the head and across the face."""
    deps = bpy.context.evaluated_depsgraph_get()
    hb = rig.pose.bones["head"]
    m = rig.matrix_world @ hb.matrix
    head_c = m @ Vector((0, hb.length * 0.5, 0))
    top = max((body.matrix_world @ v.co).z for v in body.evaluated_get(deps).data.vertices
              if ((body.matrix_world @ v.co) - head_c).length < 0.22)
    # a round, torn piece of gauze centred over the crown: soft enough to hug the skull, edge ragged, no straight cuts
    bpy.ops.mesh.primitive_circle_add(vertices=64, radius=0.36, fill_type="NGON", location=(head_c.x, head_c.y - 0.03, top + 0.03))
    v = bpy.context.active_object
    v.name = "GEO-Matron_veil"
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.poke()
    bpy.ops.mesh.subdivide(number_cuts=5)
    bpy.ops.object.mode_set(mode="OBJECT")
    random.seed(7)
    bm = bmesh.new()
    bm.from_mesh(v.data)
    for vert in bm.verts:     # ragged edge: the rim is pulled in and out
        r = Vector((vert.co.x, vert.co.y, 0)).length       # distance from the centre in the cloth plane
        if r > 0.27:
            k = 1.0 + random.uniform(-0.16, 0.08) * (r - 0.27) / 0.09
            vert.co.x *= k
            vert.co.y *= k
    torn = [f for f in bm.faces if Vector((f.calc_center_median().x, f.calc_center_median().y, 0)).length > 0.25 and random.random() < 0.12]
    bmesh.ops.delete(bm, geom=torn, context="FACES")
    bm.to_mesh(v.data)
    bm.free()
    for p in v.data.polygons:
        p.use_smooth = True
    m_ = cloth(v, "", FRAMES, mass=0.05, bending=0.04, shrink=0.06)
    m_.settings.use_pressure = False
    m_.collision_settings.distance_min = 0.004
    return v


def tear_hem(sk):
    """Ragged hem: noise on the bottom rows, some faces torn away."""
    random.seed(1979)
    bm = bmesh.new()
    bm.from_mesh(sk.data)
    zs = [v.co.z for v in bm.verts]
    zmin = min(zs)
    kill = [f for f in bm.faces if min(v.co.z for v in f.verts) < zmin + 0.07 and random.random() < 0.35]
    bmesh.ops.delete(bm, geom=kill, context="FACES")
    for v in bm.verts:
        if v.co.z < zmin + 0.12:
            v.co.z += random.uniform(-0.02, 0.03)
    bm.to_mesh(sk.data)
    bm.free()


def main():
    orig = [Vector(a.vector) for a in body.data.attributes["hl_orig"].data]
    collide_body = posed_copy("COL-Matron_body", level=1)
    collider(collide_body)
    collide_body.hide_render = True
    posed0 = posed_copy("tmp_posed0", level=0)
    posed = [v.co.copy() for v in posed0.data.vertices]
    bpy.data.objects.remove(posed0)

    bod = bodice(orig)
    sk = skirt(orig, posed)
    vl = veil()
    simulate_and_apply([sk, vl], FRAMES)
    tear_hem(sk)
    for o in (sk, vl):
        sol = o.modifiers.new("Thick", "SOLIDIFY")
        sol.thickness = 0.003
        o.modifiers.new("Sub", "SUBSURF").levels = 1
    scene.frame_set(1)
    bpy.data.objects.remove(collide_body)
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
    print(f"[matron/clothes] bodice, skirt, veil -> {OUT}")


if __name__ == "__main__":
    main()
