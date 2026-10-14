"""The Warden, stage 1: body and rig.

Base: GEO-body_male_realistic + its eyes from the CC0 Human Base Meshes bundle, scaled to 1.75 m barefoot and lifted
onto 2.5 cm boot soles. A simple deform rig (no Rigify): root, hips, spine, chest, neck, head, clavicles, arms,
hands with a grouped finger chain and a thumb, legs, feet, toes. Bone Z axes point forward, so +X rotation bends any
bone forward (spine, arms raise forward, thighs lift forward). Weights: Blender's heat (automatic) weights on the
closed base mesh; eyes ride the head. The hands get a relaxed curl as a pose (made the rest pose in game_mesh).

    blender -b --factory-startup -P blender/scripts/warden/body.py -- --out blender/warden/warden_body.blend
"""
from __future__ import annotations

import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import common as C  # noqa: E402

OUT = Path(C.arg("--out", str(C.WORK / "warden_body.blend")))


def import_body():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with bpy.data.libraries.load(str(C.BUNDLE), link=False) as (src, dst):
        dst.objects = [n for n in src.objects if n.startswith(C.BASE)]
    body, eyes = None, []
    for o in dst.objects:
        bpy.context.scene.collection.objects.link(o)
        if o.name == C.BASE:
            body = o
        else:
            eyes.append(o)
    # put the body at the origin and the eyes into their sockets (bundle: eye centres 0.0329 m either side of the
    # midline, 0.1218 m forward, 1.5737 m up, uniform scale 0.8617 on a unit-centred eyeball)
    body.location = (0, 0, 0)
    for e in eyes:
        side = 1.0 if e.name.endswith(".L") else -1.0
        e.parent = None
        e.matrix_world = Matrix.Translation((0.0329 * side, -0.1218, 1.5737)) @ Matrix.Scale(0.8617, 4)
        e.data.transform(e.matrix_world)
        e.matrix_world = Matrix.Identity(4)
    return body, eyes


def place_mesh(o):
    me = o.data
    orig = [v.co.copy() for v in me.vertices]
    for v in me.vertices:
        v.co = C.place(v.co)
    a = me.attributes.new("hl_orig", "FLOAT_VECTOR", "POINT")
    for d, p in zip(a.data, orig):
        d.vector = p


BONES = [  # name, head joint, tail joint, parent (sides are expanded for names ending .S)
    ("hips", "hips", "spine", "root"),
    ("spine", "spine", "chest", "hips"),
    ("chest", "chest", "neck", "spine"),
    ("neck", "neck", "head", "chest"),
    ("head", "head", "crown", "neck"),
    ("clavicle.S", "clavicle", "shoulder", "chest"),
    ("upper_arm.S", "shoulder", "elbow", "clavicle.S"),
    ("forearm.S", "elbow", "wrist", "upper_arm.S"),
    ("hand.S", "wrist", "knuckle", "forearm.S"),
    ("fingers.S", "knuckle", "finger_mid", "hand.S"),
    ("fingertips.S", "finger_mid", "finger_tip", "fingers.S"),
    ("thumb.S", "thumb0", "thumb1", "hand.S"),
    ("thumb_tip.S", "thumb1", "thumb_tip", "thumb.S"),
    ("thigh.S", "hip", "knee", "hips"),
    ("shin.S", "knee", "ankle", "thigh.S"),
    ("foot.S", "ankle", "ball", "shin.S"),
    ("toe.S", "ball", "toe_tip", "foot.S"),
]
CONNECT = {"spine", "chest", "neck", "head", "forearm", "hand", "fingers", "fingertips", "thumb_tip", "shin", "foot", "toe"}


def build_rig():
    arm_data = bpy.data.armatures.new("RIG-Warden")
    rig = bpy.data.objects.new("RIG-Warden", arm_data)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    eb = arm_data.edit_bones
    root = eb.new("root")
    root.head, root.tail = Vector((0, 0, 0)), Vector((0, 0, 0.25))
    for name, a, b, parent in BONES:
        for side in (("L", "R") if name.endswith(".S") else ("",)):
            n = name.replace(".S", "." + side) if side else name
            x = eb.new(n)
            x.head, x.tail = C.joint(a, side or "L"), C.joint(b, side or "L")
            x.parent = eb[parent.replace(".S", "." + side) if side else parent]
            x.use_connect = n.split(".")[0] in CONNECT
    for b in eb:
        d = (b.tail - b.head).normalized()
        b.align_roll(Vector((0, -1, 0)) if abs(d.y) < 0.8 else Vector((0, 0, 1)))
    bpy.ops.object.mode_set(mode="OBJECT")
    return rig


def skin(body, eyes, rig):
    for m in body.modifiers:
        if m.type == "MULTIRES":
            m.levels = 0
    bpy.ops.object.select_all(action="DESELECT")
    body.select_set(True)
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.parent_set(type="ARMATURE_AUTO")
    count = {g.index: 0 for g in body.vertex_groups}
    for v in body.data.vertices:
        for x in v.groups:
            if x.weight > 0.05:
                count[x.group] += 1
    print("[warden/body] heat weights:", {body.vertex_groups[i].name: n for i, n in count.items()})
    for e in eyes:
        g = e.vertex_groups.new(name="head")
        g.add(list(range(len(e.data.vertices))), 1.0, "REPLACE")
        e.parent = rig
        m = e.modifiers.new("Armature", "ARMATURE")
        m.object = rig


def relaxed_hands(rig):
    """A relaxed hand: fingers curl toward the palm, the thumb tucks in. Bone Z is forward; the palms face the body,
    so the curl is a rotation about each finger bone's local Z (checked in the hand close-up render)."""
    for s, k in (("L", 1), ("R", -1)):
        rig.pose.bones[f"fingers.{s}"].rotation_mode = "XYZ"
        rig.pose.bones[f"fingertips.{s}"].rotation_mode = "XYZ"
        rig.pose.bones[f"thumb.{s}"].rotation_mode = "XYZ"
        rig.pose.bones[f"fingers.{s}"].rotation_euler = (0.0, 0.0, -0.36 * k)
        rig.pose.bones[f"fingertips.{s}"].rotation_euler = (0.0, 0.0, -0.45 * k)
        rig.pose.bones[f"thumb.{s}"].rotation_euler = (0.0, 0.0, -0.15 * k)


def main():
    body, eyes = import_body()
    place_mesh(body)
    for e in eyes:
        place_mesh(e)
    rig = build_rig()
    skin(body, eyes, rig)
    relaxed_hands(rig)
    body.name = "GEO-Warden_body"
    for e in eyes:
        e.name = "GEO-Warden_eye." + ("L" if sum(v.co.x for v in e.data.vertices) > 0 else "R")
    OUT.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
    h = max(v.co.z for v in body.data.vertices)
    print(f"[warden/body] crown at {h:.3f} m, scale {C.SCALE:.4f} -> {OUT}")


if __name__ == "__main__":
    main()
