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
import numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import common as C  # noqa: E402
import masks as K  # noqa: E402

OUT = Path(C.arg("--out", str(C.WORK / "warden_body.blend")))


def import_body():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    names = [C.BASE, C.BASE + ".eye.L", C.BASE + ".eye.R"]
    if C.BASE != C.MALE:
        names.append(C.MALE)                 # the correspondence source for the warp
    with bpy.data.libraries.load(str(C.BUNDLE), link=False) as (src, dst):
        dst.objects = [n for n in src.objects if n in names]
    body, eyes, male = None, [], None
    for o in dst.objects:
        bpy.context.scene.collection.objects.link(o)
        if o.name == C.BASE:
            body = o
        elif o.name == C.MALE:
            male = o
        else:
            eyes.append(o)
    # put the body at the origin and the eyes into their sockets, keeping the bundle's own eye placement
    bpy.context.view_layer.update()
    inv = Matrix.Translation(-body.matrix_world.to_translation())
    for e in eyes:
        mw = inv @ e.matrix_world
        e.parent = None
        e.data.transform(mw)
        e.matrix_world = Matrix.Identity(4)
    body.location = (0, 0, 0)
    male_co = None
    if male is not None:
        male_co = np.array([v.co[:] for v in male.data.vertices])
        bpy.data.objects.remove(male)
    return body, eyes, male_co


def sculpt_heavy(body, eyes):
    """The older, heavier man (wardenB): a belly, love handles, a thick neck and jowls, a broader jaw and nose, heavier
    limbs; the joints stay where they are (all offsets are along the surface normal). Base-space metres."""
    me = body.data
    me.update()
    co = np.array([v.co[:] for v in me.vertices])
    n = np.array([v.normal[:] for v in me.vertices])
    x, y, z = co[:, 0], co[:, 1], co[:, 2]
    ax = np.abs(x)
    arm = K.is_arm(co)
    torso = (~arm).astype(float)
    g = lambda v, c, w: np.exp(-((v - c) / w) ** 2)
    front = np.clip(-n[:, 1], 0, 1)
    side = np.clip(np.abs(n[:, 0]), 0, 1)
    d = np.zeros(len(co))
    d += torso * 0.050 * g(z, 1.02, 0.10) * front ** 1.5 * g(x, 0.0, 0.16)                 # belly
    d += torso * 0.018 * g(z, 1.00, 0.07) * side * K.ss(0.06, 0.12, ax)                       # love handles
    d += torso * 0.012 * g(z, 1.10, 0.16) * (z > 0.8)                                         # general girth
    d += torso * 0.010 * g(z, 1.24, 0.06) * front * K.ss(0.03, 0.09, ax)                       # chest
    d += torso * 0.010 * g(z, 0.86, 0.06) * np.clip(n[:, 1], 0, 1)                             # seat
    d += torso * 0.011 * g(z, 1.40, 0.04) * (z < 1.47)                                         # neck
    d += torso * 0.014 * g(z, 1.445, 0.022) * front * g(x, 0.0, 0.05) * (y < -0.04)             # double chin
    d += torso * 0.007 * g(z, 1.465, 0.025) * K.ss(0.02, 0.05, ax) * (y < -0.02) * (ax < 0.075)  # jowls
    d += torso * 0.004 * g(z, 1.50, 0.03) * K.ss(0.035, 0.06, ax) * (y < -0.05)               # broad cheeks/jaw
    d += torso * 0.0035 * g(z, 1.535, 0.025) * g(x, 0.0, 0.012) * (y < -0.11)                  # bigger nose
    d += torso * 0.002 * g(z, 1.598, 0.008) * g(ax, 0.035, 0.03) * (y < -0.09)                  # brow ridge
    t, _ = K.arm_t(co)
    d += arm * 0.008 * (1 - K.ss(0.35, 0.55, t))                                              # heavy upper arms
    d += arm * 0.004 * K.ss(0.35, 0.55, t) * (1 - K.ss(0.85, 0.95, t))                        # forearms
    d += torso * 0.010 * g(z, 0.72, 0.15) * (z < 0.86)                                        # thighs
    d += torso * 0.004 * g(z, 0.33, 0.08)                                                     # calves
    new = co + n * d[:, None]
    me.vertices.foreach_set("co", new.ravel())
    me.update()
    print(f"[warden/body] heavy sculpt: max offset {d.max() * 1000:.1f} mm")


def place_mesh(o, male_co=None):
    me = o.data
    orig = [v.co.copy() for v in me.vertices]
    for v in me.vertices:
        v.co = C.scale_place(v.co)          # the character's own base coordinates, scaled and lifted
    a = me.attributes.new("hl_orig", "FLOAT_VECTOR", "POINT")
    if male_co is not None:
        a.data.foreach_set("vector", male_co.ravel())        # exact correspondence: masks see the male layout
    else:
        for d, p in zip(a.data, orig):
            d.vector = C.to_male(p) if C.CH["warp"] else p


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
    body, eyes, male_co = import_body()
    if C.CH["sculpt"] == "heavy":
        male_co = np.array([v.co[:] for v in body.data.vertices])
        sculpt_heavy(body, eyes)
    if C.CH["warp"]:
        C.WORK.mkdir(parents=True, exist_ok=True)
        char_co = np.array([v.co[:] for v in body.data.vertices])
        np.savez(C.WORK / "warp.npz", char=char_co, male=male_co)
    place_mesh(body, male_co)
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
    print(f"[warden/body] {C.CHAR}: crown at {h:.3f} m, scale {C.SCALE:.4f} -> {OUT}")


if __name__ == "__main__":
    main()
