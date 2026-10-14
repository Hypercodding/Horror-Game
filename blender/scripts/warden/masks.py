"""Per-vertex masks for the Warden's bake materials, vectorised with numpy (the high meshes have ~10^5-10^6 vertices).

Every mask is computed from base-mesh coordinates (`hl_orig`) and normals, and written as a float point attribute
that materials.py reads with Attribute nodes. Units are base-mesh metres (see common.py).
"""
from __future__ import annotations

import math

import numpy as np

import common as C


def ss(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def band(x, centre, half, soft=0.0015):
    """1 within `half` of `centre`, soft edges."""
    return 1.0 - ss(half, half + soft, np.abs(x - centre))


def rect(u, v, u0, u1, v0, v1, soft=0.002):
    return ss(u0 - soft, u0, u) * (1 - ss(u1, u1 + soft, u)) * ss(v0 - soft, v0, v) * (1 - ss(v1, v1 + soft, v))


def outline(u, v, u0, u1, v0, v1, w=0.0025):
    inside = rect(u, v, u0, u1, v0, v1, 0.0005)
    inner = rect(u, v, u0 + w, u1 - w, v0 + w, v1 - w, 0.0005)
    return np.clip(inside - inner, 0, 1)


def J(name, side=1.0):
    x, y, z = C.J[name]
    return np.array([x * side, y, z])


def seg(o, a, b):
    ab = b - a
    u = np.clip(((o - a) @ ab) / (ab @ ab), 0, 1)
    c = a + u[:, None] * ab
    return np.linalg.norm(o - c, axis=1), u, c


def arm_t(o):
    side = np.where(o[:, 0] >= 0, 1.0, -1.0)
    out_t = np.zeros(len(o))
    out_d = np.zeros(len(o))
    for sgn in (1.0, -1.0):
        m = side == sgn
        if not m.any():
            continue
        s, e, w = J("shoulder", sgn), J("elbow", sgn), J("wrist", sgn)
        d1, u1, _ = seg(o[m], s, e)
        ew = w - e
        u2 = np.clip(((o[m] - e) @ ew) / (ew @ ew), 0, 9)
        d2 = np.linalg.norm(o[m] - (e + u2[:, None] * ew), axis=1)
        first = d1 < d2
        out_t[m] = np.where(first, 0.5 * u1, 0.5 + 0.5 * u2)
        out_d[m] = np.where(first, d1, d2)
    return out_t, out_d


def is_arm(o):
    t, d = arm_t(o)
    far = (np.abs(o[:, 0]) > 0.235) & (o[:, 2] > 0.6) & (o[:, 2] < 1.2)
    return far | ((t > 0.12) & (d < 0.065 + 0.02 * (1 - np.minimum(t, 1.0))))


def leg_frame(o):
    """Per vertex: (lateral offset from the leg axis, front/back offset, height) for the leg on its side."""
    side = np.where(o[:, 0] >= 0, 1.0, -1.0)
    ax = np.zeros(len(o))
    ay = np.zeros(len(o))
    for sgn in (1.0, -1.0):
        m = side == sgn
        pts = [J(n, sgn) for n in ("hip", "knee", "ankle")]
        z = o[m, 2]
        upper = z > pts[1][2]
        f = np.where(upper, (z - pts[1][2]) / (pts[0][2] - pts[1][2]), (z - pts[2][2]) / (pts[1][2] - pts[2][2]))
        ax[m] = np.where(upper, pts[1][0] + f * (pts[0][0] - pts[1][0]), pts[2][0] + f * (pts[1][0] - pts[2][0]))
        ay[m] = np.where(upper, pts[1][1] + f * (pts[0][1] - pts[1][1]), pts[2][1] + f * (pts[1][1] - pts[2][1]))
    return (o[:, 0] - ax) * side, o[:, 1] - ay, side


# ------------------------------------------------------------------ skin

def hair(o):
    return np.array([C.hair_weight(_V(p)) for p in o]) if len(o) < 5000 else _hair_np(o)


class _V:
    def __init__(self, p):
        self.x, self.y, self.z = float(p[0]), float(p[1]), float(p[2])


def _hair_np(o):
    ax = np.abs(o[:, 0])
    th = np.arctan2(ax, -(o[:, 1] + 0.045))
    table = np.array([(0.0, 1.648), (0.45, 1.643), (0.85, 1.622), (1.10, 1.605), (1.30, 1.574), (1.42, 1.57),
                      (1.58, 1.592), (1.95, 1.590), (2.35, 1.535), (2.8, 1.49), (math.pi, 1.478)])
    # soften sideways too: average the edge over neighbouring angles (the sideburns' front edge is near vertical)
    w = np.zeros(len(o))
    offs = (-0.16, -0.08, 0.0, 0.08, 0.16)
    for d in offs:
        h = np.interp(np.clip(th + d, 0, math.pi), table[:, 0], table[:, 1])
        w += ss(h - 0.004, h + 0.02, o[:, 2]) / len(offs)
    ear = (ax > 0.071) & (o[:, 2] > 1.515) & (o[:, 2] < 1.592) & (o[:, 1] > -0.072) & (o[:, 1] < 0.0)
    w[ear] = 0.0
    w[o[:, 2] < 1.44] = 0.0
    return w


def hair_thickness(o):
    """Volume ramps in 3 cm behind the hairline (no step at the edge): short back and sides, longer on top."""
    ax = np.abs(o[:, 0])
    th = np.arctan2(ax, -(o[:, 1] + 0.045))
    table = np.array([(0.0, 1.648), (0.45, 1.643), (0.85, 1.622), (1.10, 1.605), (1.30, 1.574), (1.42, 1.57),
                      (1.58, 1.592), (1.95, 1.590), (2.35, 1.535), (2.8, 1.49), (math.pi, 1.478)])
    h = np.interp(th, table[:, 0], table[:, 1])
    inner = ss(h + 0.004, h + 0.034, o[:, 2])
    return (0.0022 + 0.0062 * ss(1.60, 1.67, o[:, 2])) * inner


def beard(o):
    """Five o'clock shadow: jaw, chin and upper lip, with soft edges."""
    x, y, z = o[:, 0], o[:, 1], o[:, 2]
    ax = np.abs(x)
    th = np.arctan2(ax, -(y + 0.045))
    front = ss(-0.01, -0.04, y) * ss(1.42, 1.45, z)
    jaw = ss(1.43, 1.46, z) * (1 - ss(1.495, 1.53, z)) * (1 - ss(1.38, 1.5, th))
    lip = band(z, 1.519, 0.006, 0.004) * (1 - ss(0.022, 0.034, ax))
    side = ss(1.1, 1.3, th) * (1 - ss(1.38, 1.5, th)) * ss(1.46, 1.5, z) * (1 - ss(1.53, 1.56, z))
    return front * np.maximum(np.maximum(jaw, lip), side * 0.7)


def skin_masks(o):
    x, y, z = o[:, 0], o[:, 1], o[:, 2]
    ax = np.abs(x)
    face = (y < -0.06) & (z > 1.42)
    m = {"hl_hair": _hair_np(o)}
    # brows: an arc above each eye, thicker at the inner end
    ex = np.abs(ax - 0.036)
    arc = 1.594 - 0.0035 - 9.0 * (ax - 0.04) ** 2 + 0.002 * (ax < 0.03)
    m["hl_brow"] = face * band(z, arc, 0.0032 - 0.0014 * ss(0.03, 0.06, ax), 0.0028) * ss(0.01, 0.018, ax) * (1 - ss(0.052, 0.064, ax))
    # lips (upper and lower) on the front of the mouth
    lips = band(z, 1.5005, 0.0075, 0.002) * (1 - ss(0.022, 0.03, ax)) * (y < -0.135)
    m["hl_lips"] = lips
    # redness: nose, cheeks, ears, chin; knuckles and fingertips
    nose = np.exp(-(((x) / 0.014) ** 2 + ((z - 1.535) / 0.02) ** 2)) * (y < -0.12)
    cheek = np.exp(-(((ax - 0.045) / 0.02) ** 2 + ((z - 1.535) / 0.018) ** 2)) * (y < -0.07)
    ear = ((ax > 0.07) & (z > 1.515) & (z < 1.595) & (y > -0.08) & (y < 0.0)).astype(float)
    t, _ = arm_t(o)
    hand = ss(1.25, 1.4, t)
    m["hl_red"] = np.clip(0.8 * nose + 0.45 * cheek + 0.5 * ear + 0.35 * hand, 0, 1)
    # eye sockets: a soft ring round each eye
    sock = np.zeros(len(o))
    for ex_, ey, ez in C.EYES:
        d = np.sqrt(((x - ex_) / 0.02) ** 2 + ((z - ez) / 0.013) ** 2)
        sock = np.maximum(sock, np.exp(-d ** 2) * (y < -0.09))
    m["hl_socket"] = sock
    m["hl_beard"] = beard(o) * (1 - m["hl_lips"])
    return m


# ------------------------------------------------------------------ cloth

def jacket_masks(o, n):
    x, y, z = o[:, 0], o[:, 1], o[:, 2]
    ax = np.abs(x)
    arm = is_arm(o)
    t, _ = arm_t(o)
    torso = ~arm
    front = torso & (y < -0.03)
    seam = np.zeros(len(o))
    ridge = np.zeros(len(o))
    stitch = np.zeros(len(o))
    # zip placket down the centre front, from the hem to the collar
    zipm = front * band(x, 0.0, 0.0035, 0.0008)
    ridge += front * (band(ax, 0.017, 0.0016) * 0.8 - zipm * 0.4)
    stitch += front * band(ax, 0.024, 0.0007, 0.0005)
    # chest pockets with flaps
    for sgn in (1.0, -1.0):
        u = x * sgn
        pocket = front & (u > 0)
        ridge += pocket * (outline(u, z, 0.045, 0.118, 1.155, 1.285) * 0.8 + band(z, 1.255, 0.002) * rect(u, z, 0.045, 0.118, 1.15, 1.29) * 0.9)
        stitch += pocket * outline(u, z, 0.0495, 0.1135, 1.16, 1.28, 0.0012)
    # clip-on ID card over the wearer's left pocket (x > 0)
    card = (front & (x > 0)) * rect(x, z, 0.054, 0.104, 1.14, 1.226, 0.0006)
    ridge += card * 0.4
    carduv = np.stack([(x - 0.054) / 0.05, (z - 1.14) / 0.086, np.zeros(len(o))], axis=1)
    # shoulder seams, armholes, back yoke, side seams, hem band, cuffs
    seam += torso * band(y, 0.0, 0.0018) * ss(1.33, 1.36, z)
    seam += torso * band(z, 1.25, 0.0018) * (y > 0.04)
    seam += torso * band(y, 0.005, 0.0018) * (ax > 0.12) * (z < 1.22)
    seam += torso * band(z, 0.865, 0.0018)
    stitch += torso * band(z, 0.86, 0.0007, 0.0005)
    seam += arm * band(t, 0.905, 0.003)
    stitch += arm * band(t, 0.915, 0.0015, 0.001)
    # sleeve seam underneath the arm
    # wear and grime
    wear = arm * np.exp(-((t - 0.5) / 0.06) ** 2) * (y > 0.0) + torso * ss(0.9, 0.86, z) * 0.4
    grime = arm * ss(0.86, 0.96, t) * 0.8 + torso * ss(1.36, 1.41, z) * 0.7 + front * ss(1.0, 0.86, z) * 0.3
    return {"hl_seam": np.clip(seam, 0, 1), "hl_ridge": np.clip(ridge, 0, 1) - 0.5 * np.clip(seam, 0, 1),
            "hl_stitch": np.clip(stitch, 0, 1) * _dash(o, 260), "hl_zip": zipm, "hl_card": card,
            "hl_wear": np.clip(wear, 0, 1), "hl_grime": np.clip(grime, 0, 1), "hl_trouser": np.zeros(len(o))}, carduv


def trouser_masks(o, n):
    x, y, z = o[:, 0], o[:, 1], o[:, 2]
    ax = np.abs(x)
    lat, fb, side = leg_frame(o)
    leg = z < 0.86
    seam = np.zeros(len(o))
    ridge = np.zeros(len(o))
    stitch = np.zeros(len(o))
    # waistband and belt loops
    ridge += band(z, 0.955, 0.0018)
    seam += band(z, 0.955, 0.0012)
    stitch += band(z, 0.96, 0.0006, 0.0005) + band(z, 0.993, 0.0006, 0.0005)
    ang = np.arctan2(x, -y)
    for a in (-2.4, -1.25, -0.45, 0.45, 1.25, 2.4, math.pi):
        ridge += band(np.angle(np.exp(1j * (ang - a))), 0.0, 0.03, 0.01) * rect(z, z, 0.945, 1.005, 0.945, 1.005) * 0.9
    # fly (J-stitch) and seat pockets
    stitch += (y < 0) * (outline(x, z, -0.002, 0.03, 0.82, 0.955, 0.0012))
    for sgn in (1.0, -1.0):
        u = x * sgn
        ridge += (y > 0.03) * (u > 0) * outline(u, z, 0.035, 0.125, 0.83, 0.94) * 0.7
    # outer and inner leg seams; a cargo pocket on each outer thigh
    seam += leg * band(fb, 0.0, 0.0018) * (lat > 0)
    seam += leg * band(fb, 0.005, 0.0018) * (lat < 0) * (z < 0.74)
    stitch += leg * band(fb, 0.0045, 0.0006, 0.0005) * (lat > 0)
    pocket = leg * (lat > 0.03) * rect(fb, z, -0.065, 0.065, 0.52, 0.71, 0.001)
    ridge += leg * (lat > 0.03) * (outline(fb, z, -0.065, 0.065, 0.52, 0.71) * 0.8 + band(z, 0.675, 0.0018) * rect(fb, z, -0.065, 0.065, 0.5, 0.72))
    stitch += leg * (lat > 0.03) * outline(fb, z, -0.06, 0.06, 0.525, 0.705, 0.0012)
    seam += band(z, 0.175, 0.002) * leg
    wear = leg * np.exp(-((z - 0.47) / 0.05) ** 2) * (fb < -0.02) + (y > 0.05) * ss(0.84, 0.88, z) * 0.4
    grime = leg * ss(0.42, 0.17, z) + leg * np.exp(-((z - 0.47) / 0.04) ** 2) * (fb < -0.03) * 0.5
    return {"hl_seam": np.clip(seam, 0, 1), "hl_ridge": np.clip(ridge, 0, 1) - 0.5 * np.clip(seam, 0, 1) + 0.0 * pocket,
            "hl_stitch": np.clip(stitch, 0, 1) * _dash(o, 260), "hl_zip": np.zeros(len(o)), "hl_card": np.zeros(len(o)),
            "hl_wear": np.clip(wear, 0, 1), "hl_grime": np.clip(grime, 0, 1), "hl_trouser": np.ones(len(o))}


def _dash(o, freq):
    """Stitches are dashes: a fine periodic gate along every direction."""
    s = np.sin(o[:, 0] * freq * 6.28) * np.sin(o[:, 1] * freq * 6.28 + 1.0) * np.sin(o[:, 2] * freq * 6.28 + 2.0)
    return (s > -0.2).astype(float)


def boot_masks(o, n, side_sign):
    x, y, z = o[:, 0], o[:, 1], o[:, 2]
    an, ball = J("ankle", side_sign), J("ball", side_sign)
    f = ball[:2] - an[:2]
    f = f / np.linalg.norm(f)
    lat = (x - an[0]) * (-f[1]) + (y - an[1]) * f[0]          # sideways from the foot's centre line
    fwd = (x - an[0]) * f[0] + (y - an[1]) * f[1]
    sole = (z < 0.0005).astype(float)
    welt = band(z, 0.0, 0.0015)
    # laces: a criss-cross over the instep, between eyelet rows
    instep = (n[:, 2] > 0.25) & (fwd > -0.02) & (fwd < 0.09) & (z > 0.05) & (np.abs(lat) < 0.026)
    shaft = (fwd < 0.02) & (z > 0.09) & (np.abs(lat) < 0.026) & (n @ np.array([f[0], f[1], 0.0]) < -0.3)
    zone = (instep | shaft).astype(float)
    k = 2 * math.pi / 0.018
    cross = np.maximum(band(np.sin((z + lat * 0.8) * k), 1.0, 0.25, 0.2), band(np.sin((z - lat * 0.8) * k), 1.0, 0.25, 0.2))
    laces = zone * cross * (np.abs(lat) < 0.019)
    eyelets = zone * band(np.abs(lat), 0.021, 0.002) * (np.sin(z * k) > 0.6)
    ridge = 0.8 * laces + 0.6 * eyelets - 0.7 * welt + 0.4 * band(z, 0.1, 0.002)
    grime = ss(0.06, 0.0, z)
    return {"hl_sole": np.maximum(sole, ss(0.0005, 0.0, z)), "hl_laces": np.clip(laces + eyelets * 0.6, 0, 1),
            "hl_ridge": ridge, "hl_grime": grime}
