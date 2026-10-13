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
STRANDS = int(argv[argv.index("--strands") + 1]) if "--strands" in argv else 6000
POINTS = 30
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

clumps = [(random.choice(scalp)[0], random.uniform(0.45, 0.95)) for _ in range(max(20, STRANDS // 45))]

# the parting (owner: "glimpse through hair"): a slit over her right eye socket and the hanging jaw
sys.path.insert(0, str(Path(__file__).resolve().parent))
import body as B  # noqa: E402
def posed_of(target):
    i = min(range(len(orig)), key=lambda k: (orig[k] - target).length)
    return base.vertices[i].co.copy()
EYE = posed_of(B.EYES[1])
JAW = posed_of(B.MOUTH + Vector((0, 0, -0.03)))
HEAD_C = (EYE + posed_of(B.EYES[0])) / 2 + (posed_of(Vector((0, 0.02, 1.53))) - (EYE + posed_of(B.EYES[0])) / 2) * 0.5
FWD = ((EYE + JAW) / 2 - HEAD_C).normalized()


SLIT_A = EYE + (EYE - JAW).normalized() * 0.03
SLIT_B = JAW + (JAW - EYE).normalized() * 0.07
SLIT_AXIS = (SLIT_B - SLIT_A).normalized()
SLIT_SIDE = SLIT_AXIS.cross(FWD).normalized()       # across the face
SLIT_HALF = 0.038


def side_of(p):
    return 1.0 if (p - SLIT_A).dot(SLIT_SIDE) >= 0 else -1.0


def part(p, side):
    """Keep the strand on its own side of a slit that runs from the eye socket down past the jaw (in front of the face),
    so one black socket and the hanging jaw show through. A strand never crosses the slit."""
    rel = p - SLIT_A
    t = rel.dot(SLIT_AXIS)
    if t < 0.0 or t > (SLIT_B - SLIT_A).length or (p - HEAD_C).dot(FWD) < 0.0:
        return p
    across = rel.dot(SLIT_SIDE)
    if across * side < SLIT_HALF:
        p = p + SLIT_SIDE * (side * SLIT_HALF - across)
    return p


veil_obj = bpy.data.objects.get("GEO-Matron_veil")
veil_bvh = None
if veil_obj is not None:
    vm = bpy.data.meshes.new_from_object(veil_obj.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    vm.transform(veil_obj.matrix_world)
    veil_bvh = BVHTree.FromPolygons([v.co for v in vm.vertices], [p.vertices[:] for p in vm.polygons])


def under_veil(p, head_c):
    """Hair stays beneath the veil: a point just outside the veil (away from the head) is tucked under it."""
    if veil_bvh is None:
        return p
    loc, nrm, idx, dist = veil_bvh.find_nearest(p)
    if loc is None or dist > 0.03:
        return p
    out = (loc - head_c).normalized()
    if (p - loc).dot(out) > -0.004:
        return loc - out * 0.007
    return p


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
    clump_root, clump_len = min(clumps, key=lambda c: (c[0] - root).length)
    stray = random.random() < 0.08                 # loose strands that do not join a lock
    length = clump_len * random.uniform(0.85, 1.1) * (random.uniform(0.6, 1.2) if stray else 1.0)
    seg = length / (POINTS - 1)
    p = root.copy()
    d = n.normalized()
    side = side_of(root)
    pts = []
    for i in range(POINTS):
        pts.append(p.copy())
        # wet hair barely lifts off the scalp before it hangs
        g = min(1.0, 0.55 + i / 5.0)
        d = (d * (1 - g) + Vector((0, 0, -1)) * g).normalized()
        sway = Vector((random.uniform(-1, 1), random.uniform(-1, 1), random.uniform(-0.3, 0.3))) * (0.22 if stray else 0.1)
        step = (d + sway).normalized() * seg
        # wet locks: strands pull together towards their clump's line, tighter towards the ends
        target = clump_root + Vector((0, 0, -(i * seg)))
        pull = 0.0 if stray else 0.06 + 0.18 * (i / (POINTS - 1))
        toward = Vector((target.x - p.x, target.y - p.y, 0)) * pull * g
        frizz = Vector((random.gauss(0, 1), random.gauss(0, 1), 0)) * 0.0025
        p = under_veil(push_out(part(p + step + toward + frizz, side)), HEAD_C)
    for i, q in enumerate(pts):
        curves.points[s * POINTS + i].position = q
radius = curves.attributes.new("radius", "FLOAT", "POINT")
for s in range(STRANDS):
    for i in range(POINTS):
        radius.data[s * POINTS + i].value = 0.0003 * (1.0 - 0.8 * i / (POINTS - 1))
hair = bpy.data.objects.new("HAIR-Matron", curves)
scene.collection.objects.link(hair)

m = bpy.data.materials.new("M_MatronHair")
m.use_nodes = True
nt = m.node_tree
nt.nodes.remove(nt.nodes["Principled BSDF"])
hb = nt.nodes.new("ShaderNodeBsdfHairPrincipled")
hb.parametrization = "MELANIN"
hb.inputs["Melanin"].default_value = 1.0
hb.inputs["Melanin Redness"].default_value = 0.08   # jet black, not brown
hb.inputs["Roughness"].default_value = 0.16      # wet: tight, glossy highlights
hb.inputs["Coat"].default_value = 0.3
nt.links.new(hb.outputs[0], nt.nodes["Material Output"].inputs["Surface"])
curves.materials.append(m)
bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
print(f"[matron/hair] {STRANDS} strands -> {OUT}")
