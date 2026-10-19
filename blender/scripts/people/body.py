"""A person, stage 1: body and rig (the Warden's body stage with age, build and face morphs from data/people).

The CC0 base body (Human Base Meshes v1.4.1, realistic male or female) is sculpted by smooth displacement fields in
base-mesh metres (morphs below): build (weight, thin, muscle), age (jowls, eye bags, hollow temples and cheeks, a
looser neck, longer nose and ears, thinner lips, a sagging bust), a rounded upper back, and small face proportions
(round 4: nose bridge/tip/width/droop/bend, brow ridge, cheekbones and cheeks, jaw, chin, lips, lids, ears and a
seeded asymmetry; 3-7 mm at 1). Region tests use male-equivalent coordinates (the female base has the
same topology as the male, so the correspondence is exact); the warp (warp.npz) then lets every later stage find the
landmarks on the sculpted body. Rig, heat weights and the relaxed hands are the Warden's (warden/body.py).

    HL_CHAR=person.<tag> HL_PERSON_SPEC=blender/people/<tag>/spec.json \
        blender -b --factory-startup -P blender/scripts/people/body.py -- --out blender/people/<tag>/person_body.blend
"""
from __future__ import annotations

import sys
import zlib
from pathlib import Path

import bpy
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
import pcommon as P  # noqa: E402
import common as C  # noqa: E402
import masks as K  # noqa: E402
WB = P.warden_module("body")   # warden/body.py: import, rig, skin

OUT = Path(C.arg("--out", str(C.WORK / "person_body.blend")))


def g(v, c, w):
    return np.exp(-((v - c) / w) ** 2)


def morph(co, n, o):
    """Displacement (n, 3) in base metres for every vertex: co = char base coords, n = normals, o = male-equivalent."""
    B, F = P.BUILD, P.FACE
    x, y, z = o[:, 0], o[:, 1], o[:, 2]
    ax = np.abs(x)
    arm = K.is_arm(o)
    torso = (~arm).astype(float)
    front = np.clip(-n[:, 1], 0, 1)
    side = np.clip(np.abs(n[:, 0]), 0, 1)
    back = np.clip(n[:, 1], 0, 1)
    face = torso * (y < -0.04) * (z > 1.40)
    t, _ = K.arm_t(o)
    d = np.zeros(len(co))                    # along the normal
    v = np.zeros((len(co), 3))               # free direction

    # ---- build
    w = B["weight"]
    if w:
        d += w * torso * 0.045 * g(z, 1.02, 0.10) * front ** 1.5 * g(x, 0.0, 0.16)            # belly
        d += w * torso * 0.016 * g(z, 1.00, 0.07) * side * K.ss(0.06, 0.12, ax)                # love handles
        d += w * torso * 0.012 * g(z, 1.10, 0.16) * (z > 0.8)                                  # girth
        d += w * torso * 0.010 * g(z, 1.40, 0.04) * (z < 1.47)                                 # neck
        d += w * torso * 0.012 * g(z, 1.445, 0.022) * front * g(x, 0.0, 0.05) * (y < -0.04)    # double chin
        d += w * torso * 0.004 * g(z, 1.50, 0.03) * K.ss(0.035, 0.06, ax) * (y < -0.05)        # fuller cheeks
        d += w * arm * 0.006 * (1 - K.ss(0.85, 0.95, t))
        d += w * torso * 0.009 * g(z, 0.72, 0.15) * (z < 0.86)                                 # thighs
    th = B["thin"]
    if th:
        d -= th * torso * 0.020 * g(z, 1.03, 0.09) * front * g(x, 0.0, 0.14)                   # flat belly
        d -= th * torso * 0.010 * g(z, 1.02, 0.08) * side * K.ss(0.07, 0.12, ax)               # narrow waist
        d -= th * torso * 0.006 * g(z, 1.18, 0.12) * (z > 0.9) * (z < 1.36)                    # slimmer chest
        d -= th * arm * 0.006 * (1 - K.ss(0.9, 0.97, t))                                       # thin arms
        d -= th * torso * 0.008 * g(z, 0.70, 0.14) * (z < 0.86)                                # thighs
        d -= th * torso * 0.004 * g(z, 0.34, 0.08) * (z < 0.5)                                 # calves
        d -= th * torso * 0.004 * g(z, 1.40, 0.03) * (z < 1.45)                                # neck
        d -= th * face * 0.0035 * g(z, 1.51, 0.018) * g(ax, 0.048, 0.014)                      # hollow under the cheekbones
    mu = B["muscle"]
    if mu:
        d += mu * torso * 0.009 * g(z, 1.40, 0.05) * g(ax, 0.09, 0.05) * (y > -0.05)           # trapezius
        d += mu * torso * 0.006 * g(z, 1.30, 0.06) * K.ss(0.12, 0.18, ax)                      # shoulders
        d += mu * arm * 0.005 * g(t, 0.25, 0.15)                                               # upper arms
        d += mu * arm * 0.006 * g(t, 0.65, 0.14)                                               # forearms
        d += mu * arm * 0.0015 * K.ss(0.95, 1.05, t)                                           # hands
        d += mu * torso * 0.006 * g(z, 1.40, 0.03) * (z < 1.46)                                # neck

    # ---- age (face, neck, bust)
    a = B["age"]
    if a:
        jaw = face * g(z, 1.457, 0.020) * g(ax, 0.046, 0.017)
        v[:, 2] -= a * 0.0065 * jaw                                                            # jowls slip down
        d += a * 0.0030 * jaw
        d += a * face * 0.0022 * g(z, 1.552, 0.006) * g(ax, 0.036, 0.013) * (y < -0.1)         # bags under the eyes
        hood = face * g(z, 1.584, 0.004) * g(ax, 0.043, 0.012) * (y < -0.1)
        v[:, 2] -= a * 0.0016 * hood                                                           # hooded upper lids
        d -= a * face * 0.0032 * g(z, 1.60, 0.02) * g(ax, 0.062, 0.009)                         # hollow temples
        d -= a * face * 0.0035 * g(z, 1.513, 0.016) * g(ax, 0.050, 0.012)                       # hollow cheeks
        d += a * face * 0.0018 * g(z, 1.520, 0.010) * g(ax, 0.029, 0.007) * (y < -0.1)          # the cheek over the fold
        v[:, 2] -= a * face * 0.0022 * g(z, 1.595, 0.008) * g(ax, 0.052, 0.012)                 # outer brows droop
        d -= a * face * 0.0008 * g(z, 1.5005, 0.006) * g(ax, 0.0, 0.025) * (y < -0.12)         # thinner lips
        v[:, 2] -= a * face * 0.0018 * g(z, 1.498, 0.006) * g(ax, 0.034, 0.006)                 # mouth corners down
        nose = face * g(x, 0.0, 0.014) * K.ss(1.515, 1.55, z) * (y < -0.13)
        v[:, 1] -= a * 0.0022 * nose                                                           # the nose keeps growing
        v[:, 2] -= a * 0.0018 * nose
        ear = torso * (ax > 0.066) * g(z, 1.555, 0.03) * (y > -0.09) * (y < 0.01)
        v[:, 2] -= a * 0.0025 * ear * K.ss(1.555, 1.52, z)                                      # longer lobes
        neck = torso * g(z, 1.418, 0.024) * front * g(x, 0.0, 0.035) * (y < -0.02)
        d += a * (0.007 if not P.FEMALE else 0.005) * neck                                     # a looser neck
        v[:, 2] -= a * 0.003 * neck
        d -= a * torso * 0.0025 * g(z, 1.40, 0.02) * g(ax, 0.03, 0.012) * front                 # neck cords show
        if P.FEMALE:
            bust = torso * g(z, 1.235, 0.05) * front * g(ax, 0.09, 0.05)
            v[:, 2] -= a * 0.026 * bust                                                        # the bust lower
            d -= a * 0.006 * bust * K.ss(1.25, 1.3, z)
    h = B["hump"]
    if h:
        d += h * torso * 0.016 * g(z, 1.33, 0.06) * back * g(x, 0.0, 0.08)                     # rounded upper back
        d += h * torso * 0.006 * g(z, 1.41, 0.03) * back * g(x, 0.0, 0.05)

    # ---- face structure (round 4): each person's own nose, brow, cheekbones, jaw, chin, lips, lids and ears. Round 3
    # had +-3 mm at most on the CC0 base (everyone read as the same smooth mannequin); real faces differ by 4-8 mm at
    # these landmarks. Fields are in male-equivalent base metres; the eyes keep their sockets (near_eye fades
    # everything within 15 mm of an eyeball's centre, the lids are snapped onto the eyeballs later by game_mesh).
    sx = np.sign(x)
    near_eye = np.zeros(len(co))
    for ex, ey, ez in C.EYES:
        near_eye = np.maximum(near_eye, np.exp(-(((x - ex) ** 2 + (y - ey) ** 2 + (z - ez) ** 2) / 0.013 ** 2)))
    keep = 1.0 - near_eye
    fr = face * K.ss(-0.10, -0.125, y)                                         # the front of the face
    k = F["nose_width"]
    if k:
        wing = face * g(z, 1.529, 0.009) * g(ax, 0.018, 0.008) * K.ss(-0.125, -0.135, y)
        v[:, 0] += k * 0.0040 * wing * sx
        d += max(k, 0.0) * 0.0012 * wing                                       # wider wings are fuller too
    k = F["nose_length"]
    if k:
        tip = face * g(x, 0.0, 0.011) * g(z, 1.535, 0.012) * K.ss(-0.135, -0.145, y)
        v[:, 1] -= k * 0.0030 * tip
        v[:, 2] -= k * 0.0018 * tip
    nose = face * g(x, 0.0, 0.013) * K.ss(1.518, 1.526, z) * (1 - K.ss(1.582, 1.592, z)) * K.ss(-0.130, -0.140, y)
    k = F["nose_bridge"]
    if k:
        dors = face * g(x, 0.0, 0.0100) * K.ss(1.538, 1.550, z) * (1 - K.ss(1.578, 1.590, z)) * K.ss(-0.128, -0.136, y)
        v[:, 1] -= k * 0.0060 * dors                                           # the dorsum forward (back if -)
        side = face * g(ax, 0.010, 0.005) * K.ss(1.545, 1.555, z) * (1 - K.ss(1.574, 1.584, z)) * (y < -0.12)
        v[:, 0] -= k * 0.0018 * side * sx                                      # a high bridge is narrow
    k = F["nose_tip"]
    if k:
        bulb = face * np.exp(-((x / 0.0095) ** 2 + ((y + 0.160) / 0.010) ** 2 + ((z - 1.535) / 0.0085) ** 2))
        d += k * 0.0032 * bulb
    k = F["nose_droop"]
    if k:
        tipz = face * np.exp(-((x / 0.012) ** 2 + ((y + 0.158) / 0.012) ** 2 + ((z - 1.533) / 0.010) ** 2))
        v[:, 2] -= k * 0.0032 * tipz
        v[:, 1] += k * 0.0008 * tipz
    k = F["nose_crooked"]
    if k:
        v[:, 0] += k * 0.0022 * nose * g(z, 1.553, 0.016)
    k = F["brow"]
    if k:
        ridge = face * g(z, 1.596, 0.008) * g(ax, 0.028, 0.026) * K.ss(-0.10, -0.12, y) * (1 - 0.6 * near_eye)
        d += k * 0.0042 * ridge
        d += k * 0.0018 * face * g(z, 1.588, 0.006) * g(x, 0.0, 0.010) * (y < -0.12)    # glabella
    k = F["cheekbones"]
    if k:
        zyg = face * g(z, 1.546, 0.011) * g(ax, 0.054, 0.014) * keep
        d += k * 0.0040 * zyg
        v[:, 0] += k * 0.0020 * zyg * sx
    k = F["cheeks"]
    if k:
        d += k * 0.0042 * face * g(z, 1.508, 0.014) * g(ax, 0.046, 0.013)
    k = F["jaw"]
    if k:
        j = torso * g(z, 1.462, 0.022) * K.ss(0.030, 0.052, ax) * (1 - K.ss(0.072, 0.082, ax)) * (y < -0.02) * (z > 1.40)
        v[:, 0] += k * 0.0048 * j * sx
        d += k * 0.0015 * j
    k = F["chin"]
    if k:
        ch = torso * g(z, 1.468, 0.014) * g(x, 0.0, 0.020) * K.ss(-0.11, -0.13, y) * (z > 1.43)
        v[:, 1] -= k * 0.0060 * ch
        v[:, 2] -= max(k, 0.0) * 0.0010 * ch
    k = F["chin_height"]
    if k:
        low = torso * K.ss(1.488, 1.470, z) * (z > 1.43) * g(x, 0.0, 0.040) * K.ss(-0.06, -0.10, y)
        v[:, 2] -= k * 0.0040 * low
    k = F["chin_width"]
    if k:
        cw = torso * g(z, 1.466, 0.014) * g(ax, 0.016, 0.009) * K.ss(-0.10, -0.12, y) * (z > 1.43)
        v[:, 0] += k * 0.0038 * cw * sx
        d += k * 0.0010 * cw
    lipz = face * g(z, 1.5005, 0.008) * g(ax, 0.0, 0.022) * K.ss(-0.120, -0.130, y)
    k = F["lips"]
    if k:
        d += k * 0.0025 * lipz
        v[:, 2] += k * 0.0016 * lipz * np.tanh((z - 1.5005) / 0.003)                 # taller when fuller
    k = F["lip_upper"]
    if k:
        up = face * g(z, 1.507, 0.005) * g(ax, 0.0, 0.020) * K.ss(-0.120, -0.130, y) * (z > 1.5005)
        d += k * 0.0018 * up
        v[:, 2] += k * 0.0010 * up
    k = F["lip_protrusion"]
    if k:
        mouth = face * g(z, 1.500, 0.016) * g(ax, 0.0, 0.026) * K.ss(-0.11, -0.13, y)
        v[:, 1] -= k * 0.0045 * mouth
    k = F["mouth_width"]
    if k:
        corner = face * g(z, 1.5005, 0.007) * g(ax, 0.024, 0.008) * K.ss(-0.115, -0.125, y)
        v[:, 0] += k * 0.0030 * corner * sx
    for ex, ey, ez in C.EYES:
        side_ = (np.sign(x) == np.sign(ex)) * face
        k = F["eye_hood"]
        if k:
            # the fold of skin between brow and lid crease slides down over the crease (not the lid margin itself)
            hood = side_ * g(z, ez + 0.0125, 0.0045) * g(x, ex + np.sign(ex) * 0.004, 0.015) * K.ss(-0.11, -0.125, y)
            v[:, 2] -= k * 0.0030 * hood
            d += k * 0.0012 * hood
        k = F["eye_tilt"]
        if k:
            outer = side_ * np.exp(-(((x - ex - np.sign(ex) * 0.019) / 0.008) ** 2 + ((z - ez) / 0.008) ** 2))
            v[:, 2] += k * 0.0016 * outer
    ear = torso * K.ss(0.066, 0.073, ax) * g(z, 1.567, 0.040) * K.ss(-0.10, -0.08, y) * (1 - K.ss(0.0, 0.015, y))
    k = F["ears"]
    if k:
        root = np.stack([sx * 0.070, np.full(len(x), -0.040), np.full(len(x), 1.565)], 1)
        v += (k * 0.15 * ear * K.ss(0.068, 0.078, ax))[:, None] * (o - root)
    k = F["ears_out"]
    if k:
        v[:, 0] += k * 0.0070 * ear * K.ss(0.070, 0.080, ax) * K.ss(-0.065, 0.0, y) * sx
    # ---- asymmetry (seeded per person, 1-3 %): one brow higher, one mouth corner, one side a little wider, the jaw
    # and an ear off by a millimetre or two. Nobody's face is a mirror.
    k = float(F.get("asym", 0.6))
    if k:
        rs = np.random.default_rng(zlib.crc32(P.TAG.encode()))
        sgn = rs.choice([-1.0, 1.0], 6)
        mag = rs.uniform(0.6, 1.0, 6)
        one = (sx == sgn[0]).astype(float)
        v[:, 2] += k * sgn[1] * mag[1] * 0.0018 * one * face * g(z, 1.598, 0.010) * g(ax, 0.035, 0.022) * keep     # a brow
        v[:, 2] += k * sgn[2] * mag[2] * 0.0012 * one * face * g(z, 1.5005, 0.006) * g(ax, 0.024, 0.008)           # a corner
        v[:, 0] += k * mag[3] * 0.020 * x * one * face * K.ss(1.44, 1.47, z) * (1 - K.ss(1.64, 1.67, z)) * keep    # 2 % wider
        v[:, 0] += k * sgn[4] * mag[4] * 0.0012 * face * g(x, 0.0, 0.012) * g(z, 1.535, 0.010) * K.ss(-0.13, -0.14, y)  # the tip
        v[:, 2] += k * sgn[5] * mag[5] * 0.0025 * one * ear                                                              # an ear
        v[:, 2] += k * sgn[3] * mag[0] * 0.0012 * one * torso * g(z, 1.462, 0.02) * K.ss(0.03, 0.055, ax) * (y < -0.02)  # the jaw
    return n * d[:, None] + v


def main():
    body, eyes, male_co = WB.import_body()
    me = body.data
    me.update()
    co = np.array([v.co[:] for v in me.vertices])
    nrm = np.array([v.normal[:] for v in me.vertices])
    if male_co is None:                                  # male base: male-equivalent = the body before the sculpt
        male_co = co.copy()
    disp = morph(co, nrm, male_co)
    # a light smoothing pass of the field over the mesh (no ridges at the Gaussians' edges)
    nb = [[] for _ in range(len(co))]
    for e in me.edges:
        a_, b_ = e.vertices
        nb[a_].append(b_)
        nb[b_].append(a_)
    for _ in range(2):
        disp = np.array([0.5 * disp[i] + 0.5 * disp[n_].mean(0) if n_ else disp[i] for i, n_ in enumerate(nb)])
    me.vertices.foreach_set("co", (co + disp).ravel())
    me.update()
    # the eyes ride the head: they keep their sockets (the face around them moves by a millimetre or two at most)
    P.log("body", f"morph max {np.linalg.norm(disp, axis=1).max() * 1000:.1f} mm; build {P.BUILD}; face {P.FACE}")
    C.WORK.mkdir(parents=True, exist_ok=True)
    np.savez(C.WORK / "warp.npz", char=co + disp, male=male_co)
    WB.place_mesh(body, male_co)
    for e in eyes:
        WB.place_mesh(e)
    rig = WB.build_rig()
    WB.skin(body, eyes, rig)
    WB.relaxed_hands(rig)
    body.name = "GEO-Warden_body"
    for e in eyes:
        e.name = "GEO-Warden_eye." + ("L" if sum(v.co.x for v in e.data.vertices) > 0 else "R")
    OUT.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
    h = max(v.co.z for v in body.data.vertices)
    P.log("body", f"crown at {h:.3f} m, scale {C.SCALE:.4f} -> {OUT}")


if __name__ == "__main__":
    main()
