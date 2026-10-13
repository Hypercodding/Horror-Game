"""The Matron, stage 1: body (owner request 2026-10-13: "super realistic, very horror ghost", Blender-only).

Base: Blender Studio "Human Base Meshes" v1.4.1, GEO-body_female_realistic (CC0, provenance in assets.jsonl).
data/bodies/matron.yaml: "Tall, starched, face lost under a veil. Walks slowly, then lunges."
Art bible section 6: one wrong proportion per entity, not gore; faces covered; silhouette readable at 120 px.
Her wrongness: 2.1 m tall, a neck 14 cm too long, arms that reach past her knees with long fingers, starved limbs.

    blender -b --factory-startup -P blender/scripts/matron/body.py -- --out blender/matron/matron_body.blend
"""
from __future__ import annotations

import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[3]
BUNDLE = ROOT / "blender/incoming/hbm/human-base-meshes-bundle-v1.4.1/human_base_meshes_bundle.blend"
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = Path(argv[argv.index("--out") + 1]) if "--out" in argv else ROOT / "blender/matron/matron_body.blend"

# base-mesh landmarks (metres, before deformation; measured in reports: shoulder, wrist, neck)
SHOULDER = Vector((0.17, 0.0, 1.31))
HAND = Vector((0.39, -0.02, 0.72))
WRIST_T = 0.78          # fraction of shoulder->hand where the wrist is
NECK0, NECK1 = 1.355, 1.425
NECK_STRETCH = 0.14
ARM_K, FINGER_K = 1.22, 1.0   # fingers are lengthened by the hand bones' scale in the pose (smooth)
TARGET_HEIGHT = 2.1


def smoothstep(e0, e1, x):
    t = max(0.0, min(1.0, (x - e0) / (e1 - e0)))
    return t * t * (3 - 2 * t)


def import_body():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with bpy.data.libraries.load(str(BUNDLE), link=False) as (src, dst):
        dst.objects = [n for n in src.objects if n.startswith("GEO-body_female_realistic")]
    body = None
    for o in dst.objects:
        if o is None:
            continue
        if o.name != "GEO-body_female_realistic":
            bpy.data.objects.remove(o)      # eyes: her face is under a veil; empty sockets read better
            continue
        bpy.context.scene.collection.objects.link(o)
        body = o
    body.location = (0, 0, 0)
    return body


def arm_weight(v: Vector) -> float:
    """How much a base-mesh vertex belongs to its arm: close to the shoulder->hand axis, and past the shoulder.
    (Measured by distance to the axis, not by width: the chest is as wide as the shoulders.)"""
    side = 1.0 if v.x >= 0 else -1.0
    if abs(v.x) > 0.235 and 0.45 < v.z < 1.05:
        return 1.0        # out here, below the shoulders, there is nothing but arm and hand (thumbs sit far off the axis)
    s = Vector((SHOULDER.x * side, SHOULDER.y, SHOULDER.z))
    h = Vector((HAND.x * side, HAND.y, HAND.z))
    axis = h - s
    L = axis.length
    t = (v - s).dot(axis) / L
    if t < -0.05 or t > L + 0.3:
        return 0.0
    closest = s + axis.normalized() * max(0.0, min(L + 0.28, t))
    u = max(0.0, min(1.0, t / L))
    r = 0.075 - 0.03 * min(u / WRIST_T, 1.0) + 0.035 * smoothstep(WRIST_T, 1.0, u)   # 7.5 cm shoulder, 4.5 wrist, 8 cm hand
    return (1.0 - smoothstep(r, r + 0.03, (v - closest).length)) * smoothstep(-0.02, 0.06, t)


EYES = [Vector((0.033, -0.128, 1.535)), Vector((-0.033, -0.128, 1.535))]
MOUTH = Vector((0.0, -0.152, 1.462))


def face_void(v: Vector) -> float:
    """0..1: how much a vertex belongs to an empty eye socket or the too-wide mouth (darkened by the skin shader)."""
    if v.z < 1.40 or v.y > -0.07:
        return 0.0
    e = max(1.0 - smoothstep(0.012, 0.026, (v - c).length) for c in EYES)
    d = v - MOUTH
    m = 1.0 - smoothstep(0.7, 1.25, math.sqrt((d.x / 0.042) ** 2 + (d.z / 0.013) ** 2 + (d.y / 0.03) ** 2))
    return max(e, m)


def fingertip(v: Vector) -> float:
    """0..1 along the last few centimetres of the fingers (the shader blackens them)."""
    if abs(v.x) < 0.3 or v.z > 0.8:
        return 0.0
    side = 1.0 if v.x >= 0 else -1.0
    s = Vector((SHOULDER.x * side, SHOULDER.y, SHOULDER.z))
    h = Vector((HAND.x * side, HAND.y, HAND.z))
    t = (v - s).dot((h - s).normalized())
    return smoothstep((h - s).length + 0.02, (h - s).length + 0.075, t)


def deform(v: Vector) -> Vector:
    p = v.copy()
    # the face: sockets sink in, the mouth is dragged open and wide
    void = face_void(v)
    if void > 0:
        if v.z > 1.5:
            p.y += 0.009 * void
        else:
            p.y += 0.006 * void
            p.x *= 1.0 + 0.25 * void
    # the jaw hangs open: lower lip and chin drop 2.5 cm; the upper lip stays; the neck below blends
    if 1.37 < v.z < 1.462 and abs(v.x) < 0.07 and v.y < -0.06:
        w = smoothstep(1.37, 1.40, v.z) * (1.0 - smoothstep(1.452, 1.461, v.z)) * (1.0 - smoothstep(0.045, 0.07, abs(v.x)))
        p.z -= 0.025 * w
        p.y += 0.008 * w
    side = 1.0 if p.x >= 0 else -1.0
    # arms: lengthen along the shoulder->hand axis, fingers more; thin the cross-section
    w_arm = arm_weight(v)
    if w_arm > 0:
        s = Vector((SHOULDER.x * side, SHOULDER.y, SHOULDER.z))
        h = Vector((HAND.x * side, HAND.y, HAND.z))
        axis = (h - s).normalized()
        d = p - s
        t = d.dot(axis)
        perp = d - axis * t
        L = (h - s).length
        tw = WRIST_T * L
        # stretch up to the wrist; the hand rides along unstretched (stretching it at an angle shears the fingers)
        t_new = t * ARM_K if t <= tw else tw * ARM_K + (t - tw)
        thin = 1.0 - 0.2 * smoothstep(0.03, 0.12, t) * (1.0 - smoothstep(tw - 0.04, tw, t))
        target = s + axis * t_new + perp * thin
        p = p.lerp(target, w_arm)
    # legs and waist: starved
    if p.z < 0.62:
        cx = 0.09 * (1 if p.x >= 0 else -1)
        k = 0.84 * smoothstep(0.08, 0.2, p.z) + 1.0 * (1 - smoothstep(0.08, 0.2, p.z))  # keep the feet
        p.x = cx + (p.x - cx) * k
        p.y = 0.02 + (p.y - 0.02) * k
    w_waist = smoothstep(0.82, 0.95, p.z) * (1 - smoothstep(1.08, 1.2, p.z)) * (1 - w_arm)
    if w_waist > 0:
        p.x *= 1 - 0.13 * w_waist
        p.y = 0.0 + (p.y - 0.0) * (1 - 0.1 * w_waist)
    # the neck: too long (only the neck column and what is above it: the tops of the shoulders stay put)
    on_neck = max(1.0 - smoothstep(0.075, 0.13, abs(v.x)), smoothstep(NECK1 - 0.01, NECK1 + 0.03, v.z))
    p.z += NECK_STRETCH * smoothstep(NECK0, NECK1, v.z) * on_neck
    return p


def apply_deform(body):
    me = body.data
    ORIGINAL.extend(v.co.copy() for v in me.vertices)
    for v in me.vertices:
        v.co = deform(v.co)
    me.update()
    scale = TARGET_HEIGHT / (max(v.co.z for v in me.vertices) - min(v.co.z for v in me.vertices))
    return scale


# ------------------------------------------------------------------ rig
# Joint positions are taken through the same deformation, so the rig fits the deformed body.

def joints():
    j = {}
    def put(name, x, y, z):
        j[name] = deform(Vector((x, y, z)))
    put("hips", 0, 0.0, 0.95)
    put("spine", 0, 0.0, 1.08)
    put("chest", 0, 0.0, 1.22)
    put("neck0", 0, 0.01, 1.355)
    put("neck1", 0, 0.0, 1.39)
    put("head", 0, -0.01, 1.425)
    put("top", 0, -0.02, 1.62)
    for side, sx in (("L", 1), ("R", -1)):
        s = Vector((SHOULDER.x * sx, SHOULDER.y, SHOULDER.z))
        h = Vector((HAND.x * sx, HAND.y, HAND.z))
        put(f"clav_{side}", 0.04 * sx, 0.0, 1.3)
        put(f"shoulder_{side}", s.x, s.y, s.z)
        e = s.lerp(h, 0.45)
        put(f"elbow_{side}", e.x, e.y, e.z)
        w = s.lerp(h, WRIST_T)
        put(f"wrist_{side}", w.x, w.y, w.z)
        put(f"tip_{side}", h.x + 0.04 * sx * 0, h.y, h.z - 0.07)
        put(f"hip_{side}", 0.09 * sx, 0.0, 0.88)
        put(f"knee_{side}", 0.09 * sx, -0.01, 0.47)
        put(f"ankle_{side}", 0.08 * sx, 0.03, 0.08)
        put(f"toe_{side}", 0.08 * sx, -0.12, 0.02)
    return j


def build_rig(body):
    j = joints()
    arm_data = bpy.data.armatures.new("RIG-Matron")
    rig = bpy.data.objects.new("RIG-Matron", arm_data)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    eb = arm_data.edit_bones

    def bone(name, a, b, parent=None, connect=False):
        x = eb.new(name)
        x.head, x.tail = j[a], j[b]
        if parent:
            x.parent = eb[parent]
            x.use_connect = connect
        return x

    bone("hips", "hips", "spine")
    bone("spine", "spine", "chest", "hips", True)
    bone("chest", "chest", "neck0", "spine", True)
    bone("neck_lower", "neck0", "neck1", "chest", True)
    bone("neck_upper", "neck1", "head", "neck_lower", True)
    bone("head", "head", "top", "neck_upper", True)
    for s in ("L", "R"):
        bone(f"clavicle.{s}", "neck0", f"shoulder_{s}", "chest")
        bone(f"upper_arm.{s}", f"shoulder_{s}", f"elbow_{s}", f"clavicle.{s}", True)
        bone(f"forearm.{s}", f"elbow_{s}", f"wrist_{s}", f"upper_arm.{s}", True)
        bone(f"hand.{s}", f"wrist_{s}", f"tip_{s}", f"forearm.{s}", True)
        bone(f"thigh.{s}", f"hip_{s}", f"knee_{s}", "hips")
        bone(f"shin.{s}", f"knee_{s}", f"ankle_{s}", f"thigh.{s}", True)
        bone(f"foot.{s}", f"ankle_{s}", f"toe_{s}", f"shin.{s}", True)
    # roll: point every bone's Z axis forward (-Y) so poses are predictable
    for b in eb:
        b.align_roll(Vector((0, -1, 0)) if abs((b.tail - b.head).normalized().y) < 0.9 else Vector((0, 0, 1)))
    bpy.ops.object.mode_set(mode="OBJECT")
    skin(body, rig, j)
    return rig


CHAINS = {
    "arm.L": ["chest", "clavicle.L", "upper_arm.L", "forearm.L", "hand.L"],
    "arm.R": ["chest", "clavicle.R", "upper_arm.R", "forearm.R", "hand.R"],
    "leg.L": ["hips", "thigh.L", "shin.L", "foot.L"],
    "leg.R": ["hips", "thigh.R", "shin.R", "foot.R"],
    "torso": ["hips", "spine", "chest", "neck_lower", "neck_upper", "head", "clavicle.L", "clavicle.R"],
}


def region(v: Vector) -> str:
    """The non-arm part a base-mesh vertex belongs to, from its ORIGINAL position (before deform)."""
    side = "L" if v.x >= 0 else "R"
    if v.z < 0.86 and 0.012 < abs(v.x) < 0.24:
        return "leg." + side
    return "torso"


def seg_dist(p, a, b):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / max(ab.length_squared, 1e-9)))
    return (a + ab * t - p).length


def skin(body, rig, j):
    """Weights by distance to the bones of the vertex's own limb only: hands near thighs never grab a thigh bone."""
    bones = {b.name: (b.head_local.copy(), b.tail_local.copy()) for b in rig.data.bones}
    groups = {n: body.vertex_groups.new(name=n) for n in bones}
    orig = ORIGINAL
    sigma = 0.045
    def two_nearest(co, chain):
        d = sorted((seg_dist(co, *bones[n]), n) for n in chain)[:2]
        w = [math.exp(-(dd / sigma) ** 2) for dd, _ in d]
        if w[0] + w[1] < 1e-9:
            w = [1.0, 0.0]
        tot = w[0] + w[1]
        return [(n, ww / tot) for (dd, n), ww in zip(d, w)]

    for v, o in zip(body.data.vertices, orig):
        # blend the arm chain and the body chain by how much the vertex belongs to the arm: no seams at the armpit
        wa = arm_weight(o)
        side = "L" if o.x >= 0 else "R"
        acc = {}
        if wa > 0.0:
            for n, w in two_nearest(v.co, CHAINS["arm." + side]):
                acc[n] = acc.get(n, 0.0) + w * wa
        if wa < 1.0:
            for n, w in two_nearest(v.co, CHAINS[region(o)]):
                acc[n] = acc.get(n, 0.0) + w * (1.0 - wa)
        for n, w in acc.items():
            if w > 0.01:
                groups[n].add([v.index], w, "REPLACE")
    mod = body.modifiers.new("Armature", "ARMATURE")
    mod.object = rig
    body.parent = rig


ORIGINAL = []


# ------------------------------------------------------------------ pose: hunched, head lolled, arms hanging past the knees

# directions in armature space (Z up, her front is -Y, her left is +X), parents before children
AIM = [
    ("spine", (0.0, -0.18, 1.0)),
    ("chest", (0.0, -0.38, 1.0)),
    ("neck_lower", (0.08, -0.55, 0.83)),
    ("neck_upper", (0.22, -0.62, 0.75)),       # the long neck cranes forward, towards you
    ("head", (0.5, -0.42, 0.75)),              # and the head hangs tilted 40 degrees: peering
    ("upper_arm.L", (0.12, -0.06, -1.0)), ("forearm.L", (0.05, -0.16, -1.0)), ("hand.L", (0.02, -0.12, -1.0)),
    ("upper_arm.R", (-0.1, -0.22, -1.0)), ("forearm.R", (-0.05, -0.55, -0.85)), ("hand.R", (-0.04, -0.62, -0.78)),
    ("thigh.R", (-0.02, -0.14, -1.0)), ("shin.R", (0.0, 0.12, -1.0)),
]
HAND_LENGTH = 1.32       # long fingers: the hand bones scale along their length


def aim(rig, name, direction):
    pb = rig.pose.bones[name]
    cur = (pb.tail - pb.head).normalized()
    want = Vector(direction).normalized()
    q = cur.rotation_difference(want)
    from mathutils import Matrix
    head = pb.head.copy()
    pb.matrix = Matrix.Translation(head) @ q.to_matrix().to_4x4() @ Matrix.Translation(-head) @ pb.matrix
    bpy.context.view_layer.update()


def pose(rig):
    bpy.context.view_layer.update()
    for name, d in AIM:
        aim(rig, name, d)
    for s in ("L", "R"):
        rig.pose.bones[f"hand.{s}"].scale = (1.0, HAND_LENGTH, 1.0)


def main():
    body = import_body()
    scale = apply_deform(body)
    # keep the pre-deform positions: later stages (clothes) classify regions by where a vertex started
    attr = body.data.attributes.new("hl_orig", "FLOAT_VECTOR", "POINT")
    for a, o in zip(attr.data, ORIGINAL):
        a.vector = o
    tips = body.data.attributes.new("hl_tips", "FLOAT", "POINT")
    for a, o in zip(tips.data, ORIGINAL):
        a.value = fingertip(o)
    void = body.data.attributes.new("hl_void", "FLOAT", "POINT")
    for a, o in zip(void.data, ORIGINAL):
        a.value = face_void(o)
    rig = build_rig(body)
    pose(rig)
    rig.scale = (scale, scale, scale)
    body.name = "GEO-Matron_body"
    OUT.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
    print(f"[matron/body] scale {scale:.3f} -> {OUT}")


if __name__ == "__main__":
    main()
