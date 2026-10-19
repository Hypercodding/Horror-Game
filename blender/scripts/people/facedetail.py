"""Round 4: the sculpted detail of a face, as a height field (metres, + out of the skin) in male-equivalent base coords.

game_mesh.py displaces the body's bake source (*_high, multires level 3 with the face subdivided once more: ~0.33 mm)
by it, so the body normal map (and the baked AO) carry real folds instead of round 3's per-vertex darkening:
  - for everyone (who they are, not how old): the philtrum's columns, the upper-lid crease, the alar crease round the
    nose wings, the groove under the lower lip (mentolabial), a soft nasolabial line, fine vertical lines on the lips
  - by age (skin.wrinkles 0..1; Irene 0.25 .. Dorothy 1.0): nasolabial folds with the cheek bulging over them,
    marionette lines, horizontal forehead lines (broken, wavering), the frown's two vertical lines, crow's feet
    fanning from the outer corners, tear troughs with bags over them, a lower-lid crease, smoker's lines round the
    mouth, neck bands, fine crêpe lines on the cheeks of the very old
  - left and right differ (seeded per person): depth +-12 %, the forehead lines' breaks and waver
Procedural, own work: no scans, no downloaded or generated textures.
"""
from __future__ import annotations

import math
import zlib

import numpy as np

import common as C
import eyelids as EL
import masks as K
import pcommon as P

ss = K.ss


def g(v, c, w):
    return np.exp(-((v - c) / w) ** 2)


def polyline(px, pz, pts):
    """Distance from points (px, pz) to a polyline in the (|x|, z) plane, the position along it (0..1) and the side
    (+1 on the side the cross product (direction x offset) is positive: lateral for lines drawn top to bottom and
    outward in |x|, above for lines drawn inner to outer)."""
    pts = np.asarray(pts, float)
    best = np.full(len(px), np.inf)
    along = np.zeros(len(px))
    side = np.ones(len(px))
    lens = np.linalg.norm(np.diff(pts, axis=0), axis=1)
    total = lens.sum()
    acc = 0.0
    for (ax_, az), (bx, bz), ln in zip(pts[:-1], pts[1:], lens):
        dx, dz = bx - ax_, bz - az
        t = np.clip(((px - ax_) * dx + (pz - az) * dz) / (ln * ln), 0, 1)
        cx, cz = ax_ + t * dx, az + t * dz
        dist = np.hypot(px - cx, pz - cz)
        m = dist < best
        best[m] = dist[m]
        along[m] = (acc + t[m] * ln) / total
        cr = dx * (pz - cz) - dz * (px - cx)
        side[m] = np.where(cr[m] >= 0, 1.0, -1.0)
        acc += ln
    return best, along, side


def groove(dist, depth, width):
    return -depth * np.exp(-(dist / width) ** 2)


def height(o: np.ndarray) -> np.ndarray:
    """The height field (base metres) for vertices at male-equivalent coords o (n, 3)."""
    x, y, z = o[:, 0], o[:, 1], o[:, 2]
    ax = np.abs(x)
    A = float(P.SKIN.get("wrinkles", 0.0))
    age = float(P.BUILD.get("age", 0.0))
    rs = np.random.default_rng(zlib.crc32((P.TAG + "/detail").encode()))
    lr = rs.uniform(0.88, 1.12, 2)
    sidek = np.where(x > 0, lr[0], lr[1])                     # one side a little deeper than the other
    face = ss(-0.08, -0.10, y) * (z > 1.43)
    h = np.zeros(len(o))
    E = C.EYES[0]
    ez = E[2]
    # ---------------------------------------------------------------- everyone
    # philtrum: two soft columns from under the nose to the lip's peaks, a shallow dip between
    phil = face * ss(1.5085, 1.511, z) * (1 - ss(1.519, 1.523, z)) * (y < -0.13)
    h += phil * (0.00045 * g(ax, 0.0046, 0.0016) - 0.00022 * g(ax, 0.0, 0.0018))
    # upper-lid crease (supratarsal fold): follows the lid's arc a few mm over the margin
    for ex, ey, ez_ in EL.EYES:
        dx = (x - ex) / 0.0150
        arc = ez_ + 0.0055 * np.sqrt(np.clip(1 - dx ** 2, 0, 1)) + 0.0040 + 0.0012 * A - 0.0006 * float(P.FACE.get("eye_hood", 0))
        inside = (np.abs(dx) < 1.05) * (y < ey - 0.006) * face
        h += inside * groove(np.abs(z - arc), 0.00030 + 0.00025 * A, 0.00055) * (1 - 0.5 * ss(0.6, 1.05, np.abs(dx)))
        # lower-lid crease and (by age) the bag over the tear trough
        lo = ez_ - 0.0072 - 0.0012 * dx ** 2
        h += inside * groove(np.abs(z - lo), 0.00012 + 0.0003 * A, 0.0005) * (np.abs(dx) < 0.95)
    # alar crease: the groove round the top and back of each nose wing, where it meets the cheek (not under it)
    d_al = np.hypot(ax - 0.0150, (z - 1.5300) / 1.15)
    ang = np.arctan2(z - 1.5300, ax - 0.0150)                                  # 0 = lateral, + up
    arc_ = ss(-0.9, -0.5, ang) * (1 - ss(1.9, 2.3, ang))
    h += face * (y < -0.12) * arc_ * groove(np.abs(d_al - 0.0070), 0.00045, 0.0010)
    # mentolabial sulcus: the dip under the lower lip, the chin's pad below it
    h += face * (1 - ss(0.016, 0.024, ax)) * (groove(np.abs(z - 1.4855), 0.0005 + 0.0004 * age, 0.0022)
                                             + 0.0003 * g(z, 1.4745, 0.006)) * (y < -0.12)
    # lips: fine vertical lines on the vermilion (everyone), deeper and longer with age; wavering, irregular spacing
    vx = x + 0.0006 * np.sin(z * 2400.0 + 1.3) + 0.0004 * np.sin(x * 900.0)
    lines = np.abs(np.sin(vx / 0.0021 * math.pi)) ** 0.4
    lipm = face * (y < -0.125) * (1 - ss(0.017, 0.024, ax)) * (g(z, 1.5050, 0.0040) + g(z, 1.4955, 0.0038))
    h -= lipm * (1 - lines) * (0.00010 + 0.00018 * A)
    # nasolabial line (a soft line even at 30; a fold with the cheek rolling over it by 60): a wide, shallow crease and
    # a broad bulge on the cheek side, fading in below the nose wing (a crease that starts in the wing is a cut)
    d_nl, t_nl, s_nl = polyline(ax, z, [(0.0190, 1.5330), (0.0225, 1.5200), (0.0262, 1.5080), (0.0300, 1.4975),
                                        (0.0335, 1.4890)])
    nl = face * (y < -0.09) * ss(0.0, 0.15, t_nl) * (1 - 0.7 * ss(0.8, 1.0, t_nl))
    w_nl = 0.0016 + 0.0012 * A
    h += nl * groove(d_nl, (0.00020 + 0.0012 * A ** 1.2) * sidek, w_nl)
    h += nl * (s_nl > 0) * (0.0004 + 0.0022 * A ** 1.3) * np.exp(-((d_nl - 1.8 * w_nl) / (2.6 * w_nl)) ** 2) * sidek
    # round 5: tiredness (skin.tired, any age): the tear trough and the lower-lid crease deeper, a soft fullness over
    # the trough; the nasolabial line a little deeper. Not age: no forehead lines, no crow's feet from it
    ti = float(P.SKIN.get("tired", 0.0))
    if ti > 0:
        d_t, t_t, s_t = polyline(ax, z, [(0.0235, 1.5655), (0.0300, 1.5590), (0.0380, 1.5565), (0.0480, 1.5590)])
        tt = face * (y < -0.10) * (1 - 0.65 * t_t)
        h += tt * groove(d_t, 0.0007 * ti * sidek, 0.0017)
        h += tt * (s_t > 0) * 0.0005 * ti * np.exp(-((d_t - 0.0026) / 0.0020) ** 2) * (z > 1.556)
        for ex, ey, ez_ in EL.EYES:
            dx = (x - ex) / 0.0150
            lo = ez_ - 0.0068 - 0.0012 * dx ** 2
            h += face * (np.abs(dx) < 0.95) * (y < ey - 0.006) * groove(np.abs(z - lo), 0.00022 * ti, 0.0005)
        h += nl * groove(d_nl, 0.00030 * ti * sidek, w_nl)
    # moles: a small, soft rise
    for mo in P.SKIN.get("moles", []):
        rr = float(mo["r_mm"]) / 1000.0
        h += (y < -0.04) * 0.00018 * np.exp(-((x - float(mo["x"])) ** 2 + (z - float(mo["z"])) ** 2) / (0.7 * rr) ** 2)
    # ---------------------------------------------------------------- by age
    if A > 0:
        # marionette lines from the mouth corners toward the jaw, the jowl lateral to them
        d_m, t_m, s_m = polyline(ax, z, [(0.0255, 1.4975), (0.0290, 1.4840), (0.0330, 1.4680)])
        mar = face * (y < -0.09) * (1 - ss(0.8, 1.0, t_m) * 0.6)
        h += mar * groove(d_m, 0.0010 * A ** 1.5 * sidek, 0.0017)
        h += mar * (s_m > 0) * 0.0010 * A ** 1.5 * np.exp(-((d_m - 0.0025) / 0.003) ** 2)
        # forehead: 3-4 horizontal lines, wavering, broken (seeded), shallower at the temples
        fore = np.zeros(len(o))
        for i, zc in enumerate((1.6120, 1.6215, 1.6315, 1.6420)):
            ph = rs.uniform(0, 2 * math.pi, 3)
            zz = zc + 0.0016 * np.sin(x * 55.0 + ph[0]) + 0.0007 * np.sin(x * 160.0 + ph[1]) + 0.0012 * (ax / 0.05) ** 2
            brk = ss(-0.2, 0.35, np.sin(x * (70.0 + 25.0 * i) + ph[2]))              # gaps along each line
            fore += groove(np.abs(z - zz), 1.0, 0.0006 + 0.00025 * i) * brk * (0.7 + 0.3 * (i in (1, 2)))
        fore *= face * (1 - ss(0.040, 0.058, ax)) * (y < -0.10)
        h += fore * (0.00018 + 0.00055 * A) * sidek
        # the frown: two short vertical lines between the brows, a procerus line across the root of the nose
        gl = face * ss(1.5875, 1.592, z) * (1 - ss(1.603, 1.609, z)) * (y < -0.12)
        h += gl * groove(np.abs(ax - 0.0058 - 0.0006 * (z - 1.59) / 0.01), 0.00055 * A, 0.0005)
        h += face * (1 - ss(0.008, 0.013, ax)) * groove(np.abs(z - 1.5815), 0.00030 * A, 0.0006) * (y < -0.12)
        # crow's feet: 5 lines fanning from each outer corner, the lower ones longer
        crow = np.zeros(len(o))
        cx = 0.0525
        r = np.hypot(ax - cx, z - ez)
        ang = np.arctan2(z - ez, ax - cx)
        for a_, ln in ((-0.65, 0.016), (-0.32, 0.017), (0.0, 0.015), (0.30, 0.013), (0.58, 0.011)):
            a2 = a_ + 0.12 * np.sin(r * 300.0)                                         # the lines bend a little
            dist = r * np.abs(np.sin(ang - a2))
            on = (np.cos(ang - a2) > 0) * ss(0.0035, 0.0060, r) * (1 - ss(ln * 0.7, ln, r))
            crow = np.minimum(crow, groove(dist, 1.0, 0.00045 + 0.00004 * (r / 0.004)) * on)
        h += crow * (ax > 0.048) * (0.00012 + 0.00048 * A ** 1.2) * sidek
        # tear trough and the bag over it (from inner corner, down and out)
        d_t, t_t, s_t = polyline(ax, z, [(0.0235, 1.5655), (0.0300, 1.5590), (0.0380, 1.5565), (0.0480, 1.5590)])
        tt = face * (y < -0.10) * (1 - 0.6 * t_t)
        h += tt * groove(d_t, 0.0012 * A ** 1.3, 0.0016)
        h += tt * (s_t > 0) * 0.0011 * A ** 1.4 * np.exp(-((d_t - 0.0028) / 0.0022) ** 2) * (z > 1.556)
        # smoker's lines round the mouth (the old): short vertical lines above the upper and below the lower lip
        sx_ = x + 0.0008 * np.sin(z * 1300.0)
        rad = np.abs(np.sin(sx_ / 0.0034 * math.pi)) ** 0.5
        peri = face * (y < -0.12) * (1 - ss(0.018, 0.026, ax)) * (
            ss(1.5110, 1.5130, z) * (1 - ss(1.5185, 1.5225, z)) + ss(1.4805, 1.4840, z) * (1 - ss(1.4885, 1.4910, z)))
        h -= peri * (1 - rad) * 0.00035 * A ** 2.2
        # neck bands (horizontal, across the front of the neck)
        nk = (y < -0.03) * (1 - ss(0.04, 0.06, ax))
        for zc in (1.392, 1.373, 1.356):
            h += nk * groove(np.abs(z - zc - 0.003 * (ax / 0.05) ** 2), 0.00055 * A ** 1.3, 0.0011)
        # crêpe lines on the cheeks of the very old: fine diagonal hatching
        if A > 0.7:
            u = (x * np.sign(x)) * 0.8 + (z - 1.5) * 0.6
            hatch = np.abs(np.sin(u / 0.0018 * math.pi + 0.8 * np.sin(z * 700.0))) ** 0.5
            ck = face * g(z, 1.525, 0.016) * g(ax, 0.046, 0.014)
            h -= ck * (1 - hatch) * 0.00012 * (A - 0.7) / 0.3
    return h
