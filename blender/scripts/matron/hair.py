"""The Matron, stage 2b: long black hair falling from under the veil (Cycles hair curves, own work).

Roots on the posed scalp; each strand leaves the scalp, then falls under gravity in wet clumps, pushed out of the
body so it drapes over the shoulders and face instead of passing through.

    blender -b blender/matron/matron_dressed.blend -P blender/scripts/matron/hair.py -- --out blender/matron/matron_dressed.blend
"""
import math
import random
import sys
from pathlib import Path

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

argv = sys.argv[sys.argv.index("--") + 1:]
OUT = Path(argv[argv.index("--out") + 1])
STRANDS = int(argv[argv.index("--strands") + 1]) if "--strands" in argv else 3000
POINTS = 16
random.seed(1979)

scene = bpy.context.scene
body = bpy.data.objects["GEO-Matron_body"]
deps = bpy.context.evaluated_depsgraph_get()
ev = body.evaluated_get(deps)
mesh = bpy.data.meshes.new_from_object(ev)
mesh.transform(body.matrix_world)
bvh = BVHTree.FromPolygons([v.co for v in mesh.vertices], [p.vertices[:] for p in mesh.polygons])

# scalp: the base (multires level 0) vertices whose ORIGINAL position is on the back and top of the head
orig = [Vector(a.vector) for a in body.data.attributes["hl_orig"].data]
mr = body.modifiers["Multires"]
keep = mr.levels
mr.levels = 0
deps = bpy.context.evaluated_depsgraph_get()
base = bpy.data.meshes.new_from_object(body.evaluated_get(deps))
mr.levels = keep
base.transform(body.matrix_world)
scalp = [(base.vertices[i].co.copy(), base.vertices[i].normal.copy()) for i, o in enumerate(orig)
         if (o.z > 1.56 or (o.z > 1.47 and o.y > -0.07)) and abs(o.x) < 0.1 and o.z < 1.66]
print(f"[matron/hair] {len(scalp)} scalp points")

clumps = [random.choice(scalp) for _ in range(max(12, STRANDS // 60))]


def push_out(p, margin=0.006):
    loc, nrm, idx, dist = bvh.find_nearest(p)
    if loc is None:
        return p
    d = p - loc
    if d.dot(nrm) < 0 or d.length < margin:
        return loc + nrm * margin
    return p


curves = bpy.data.hair_curves.new("HAIR-Matron")
curves.add_curves([POINTS] * STRANDS)
for s in range(STRANDS):
    root, n = random.choice(scalp)
    root = root + Vector((random.uniform(-0.01, 0.01), random.uniform(-0.01, 0.01), random.uniform(-0.01, 0.01)))
    clump_root = min(clumps, key=lambda c: (c[0] - root).length)[0]
    length = random.uniform(0.55, 0.85)
    seg = length / (POINTS - 1)
    p = root.copy()
    d = n.normalized()
    pts = []
    for i in range(POINTS):
        pts.append(p.copy())
        # first leave the scalp, then hang: blend the direction to straight down
        g = min(1.0, 0.55 + i / 5.0)   # wet hair barely lifts off the scalp before it hangs
        d = (d * (1 - g) + Vector((0, 0, -1)) * g).normalized()
        sway = Vector((random.uniform(-1, 1), random.uniform(-1, 1), 0)) * 0.12
        step = (d + sway).normalized() * seg
        # wet clumping: strands drift towards their clump's line
        target = clump_root + Vector((0, 0, -(i * seg)))
        toward = Vector((target.x - p.x, target.y - p.y, 0)) * (0.08 * g)
        p = push_out(p + step + toward)
    for i, q in enumerate(pts):
        curves.points[s * POINTS + i].position = q
radius = curves.attributes.new("radius", "FLOAT", "POINT")
for s in range(STRANDS):
    for i in range(POINTS):
        radius.data[s * POINTS + i].value = 0.00045 * (1.0 - 0.7 * i / (POINTS - 1))
hair = bpy.data.objects.new("HAIR-Matron", curves)
scene.collection.objects.link(hair)

m = bpy.data.materials.new("M_MatronHair")
m.use_nodes = True
nt = m.node_tree
nt.nodes.remove(nt.nodes["Principled BSDF"])
hb = nt.nodes.new("ShaderNodeBsdfHairPrincipled")
hb.parametrization = "MELANIN"
hb.inputs["Melanin"].default_value = 0.95
hb.inputs["Roughness"].default_value = 0.22      # wet: tighter highlights
hb.inputs["Coat"].default_value = 0.3
nt.links.new(hb.outputs[0], nt.nodes["Material Output"].inputs["Surface"])
curves.materials.append(m)
bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
print(f"[matron/hair] {STRANDS} strands -> {OUT}")
