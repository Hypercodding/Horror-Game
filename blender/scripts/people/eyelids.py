"""Round 5: the eyelids, measured on the mesh instead of assumed (numpy; character-space metres unless named).

Why: the round-4 lids were placed by analytic numbers that did not match the base mesh:
  - warden/common.py's C.EYES puts the eyeballs at x +-0.036 (male-equivalent); the real eyeball centres are at
    +-0.033 (sphere fits on all six people, within 0.5 mm). Everything centred on C.EYES (the Blink weights, the lash
    line, the caruncle, the lash cards, the no-AO mask) sat 3 mm toward the temple: the inner third of the upper lid
    never closed in a blink
  - Blink assumed the upper margin 5.8 mm over the eye's centre; it is 3.5-5.0 mm (eye_hood, the person's morphs),
    so a blink stopped 1-2 mm short of the lower lid, and the lower lid rose straight up INTO the eyeball
This module finds each eyeball's sphere, the lid margins (rays from the front), and rolls the lids ABOUT the eyeball's
centre (a lid slides over the eye, it never cuts into it): the rest pose (the upper lid over the top 1-2 mm of the
iris, the lower lid at the iris' lower edge), Blink (the margins meet, with overlap), Worried and Afraid.

game_mesh.py measures and rolls, and stores the result on the scene as `hl_eyes` (json) so faceshapes.py (animate.py,
hair.py) and materials.py use the same eyes.
"""
from __future__ import annotations

import json
import math

import numpy as np

import common as C
import masks as K

ss = K.ss
# male-equivalent eyeball centres (sphere fits, round 5): C.EYES is (+-0.036, -0.122, 1.574)
EYES = [(0.033, -0.121, 1.5735), (-0.033, -0.121, 1.5735)]
IRIS = 0.45                      # the iris' edge in the eye texture (materials.eye: hl_eyeuv radius / the eye's rmax)
COVER = 0.0015                   # rest: the upper lid over the top of the iris by this much (male-eq m; real 1-2 mm)
LOWER_AT = 0.0002                # rest: the lower lid no lower than this under the iris' lower edge


def scale():
    """Character metres per male-equivalent metre near the eyes."""
    a, b = np.array(C.place((0.0, -0.121, 1.55))), np.array(C.place((0.0, -0.121, 1.60)))
    return float(np.linalg.norm(b - a) / 0.05)


def fit_sphere(pts):
    A = np.c_[2 * pts, np.ones(len(pts))]
    sol = np.linalg.lstsq(A, (pts ** 2).sum(1), rcond=None)[0]
    c = sol[:3]
    return c, float(np.median(np.linalg.norm(pts - c, axis=1)))


def rot_x(d, ang):
    """Rotate offsets d (n, 3) about the x axis by ang (n,) radians; positive turns the front (-y) downward."""
    ca, sa = np.cos(ang), np.sin(ang)
    return np.stack([d[:, 0], d[:, 1] * ca - d[:, 2] * sa, d[:, 1] * sa + d[:, 2] * ca], 1)


def margins(bvh, eye, dxs=(0.0,), step=0.0001):
    """Upper and lower lid margin heights over the eyeball's centre (m), per column offset dx (m): rays from the front;
    a ray 'sees the eye' where the eyeball's sphere is hit before the skin. None where the eye is shut."""
    from mathutils import Vector
    c, R = np.asarray(eye["c"]), eye["R"]
    out = []
    for dx in dxs:
        vis = []
        zs = np.arange(-0.85 * R, 0.85 * R, step)
        for dz in zs:
            rr = R * R - dx * dx - dz * dz
            if rr <= 0:
                vis.append(False)
                continue
            y_eye = c[1] - math.sqrt(rr)
            o = Vector((c[0] + dx, c[1] - 0.08, c[2] + dz))
            hit = bvh.ray_cast(o, Vector((0.0, 1.0, 0.0)), 0.2)
            vis.append(hit[0] is None or hit[0].y > y_eye)
        vis = np.array(vis)
        out.append((float(zs[vis].max()), float(zs[vis].min())) if vis.any() else (None, None))
    return out


def corners(bvh, eye, z_mid, step=0.0002):
    """The opening's inner and outer ends along the row z_mid (m over the centre): (x_min, x_max) offsets."""
    from mathutils import Vector
    c, R = np.asarray(eye["c"]), eye["R"]
    xs = np.arange(-0.95 * R, 0.95 * R, step)
    vis = []
    for dx in xs:
        rr = R * R - dx * dx - z_mid * z_mid
        if rr <= 0:
            vis.append(False)
            continue
        y_eye = c[1] - math.sqrt(rr)
        hit = bvh.ray_cast(Vector((c[0] + dx, c[1] - 0.08, c[2] + z_mid)), Vector((0.0, 1.0, 0.0)), 0.2)
        vis.append(hit[0] is None or hit[0].y > y_eye)
    vis = np.array(vis)
    return (float(xs[vis].min()), float(xs[vis].max())) if vis.any() else (0.0, 0.0)


def weights(co, eye, s, cards=False, lateral=True):
    """Per-vertex (upper, lower) lid weights for one eye: 1 at the margin, fading up to the brow / down the cheek and
    (lateral) toward the corners; and each vertex's dx from the eye's centre. `cards`: lashes and brow cards (lashes
    ride the margin rigidly; the brows stay)."""
    c, R = np.asarray(eye["c"]), eye["R"]
    d = co - c
    dx, dz = d[:, 0], d[:, 2]
    pr = eye.get("profile") or []
    if len(pr) >= 3:
        # the margins where each vertex is (the opening's measured arc; round 5 first used the centre's height
        # everywhere and the corners' lid skin, below it, hardly moved)
        pr = np.array(pr)
        up = np.interp(dx, pr[:, 0], pr[:, 1])
        lo = np.interp(dx, pr[:, 0], pr[:, 2])
    else:
        up, lo = np.full(len(co), eye["up"]), np.full(len(co), eye["lo"])
    mid = 0.5 * (up + lo)
    up_lo = np.minimum(mid, 0.0005 * s)                  # where the upper lid's weight starts (the centre: +0.5 mm)
    lo_hi = np.maximum(mid, -0.0005 * s)
    half = 0.0200 * s                    # the opening is +-10-12 mm: the corners still get ~75 % of the roll
    u = dx / half
    front = (d[:, 1] < -0.3 * R) & (np.abs(u) < 1.0)
    lat = np.clip(1 - u ** 2, 0, 1) ** 0.4 if lateral else np.ones(len(co))
    if cards:
        # lashes ride the margin rigidly; the brow cards (16+ mm up) stay put (round 4 dragged them onto the lid)
        wu = front * ss(up_lo, np.maximum(up - 0.0002 * s, up_lo + 0.0003 * s), dz) * (1 - ss(up + 0.0070 * s, up + 0.0090 * s, dz))
        wu = wu * (np.clip(1 - u ** 2, 0, 1) ** 0.3 if lateral else 1.0)
    else:
        wu = front * ss(up_lo, np.maximum(up - 0.0002 * s, up_lo + 0.0003 * s), dz) * \
            (1 - ss(up + 0.0015 * s, np.maximum(0.0125 * s, up + 0.004 * s), dz)) * lat
    wl = front * ss(lo - 0.0042 * s, lo - 0.0002 * s, dz) * \
        (1 - ss(np.minimum(lo + 0.0004 * s, lo_hi - 0.0003 * s), lo_hi, dz)) * np.clip(1 - u ** 2, 0, 1) ** 0.4
    if cards:
        wl = wl * 0.0                                    # no lower lashes
    return wu, wl, dx


def roll(co, eye, s, up_ang, lo_ang, cards=False, mask=None):
    """Upper lid rolled down by up_ang (rad; negative opens it; or a function of each vertex's dx: a per-column
    profile), lower lid rolled UP by lo_ang (rad), both about the eyeball's centre (the lids stay on the eye's sphere).
    Returns new positions."""
    c = np.asarray(eye["c"])
    prof = callable(up_ang)
    wu, wl, dx = weights(co, eye, s, cards, lateral=not prof)
    if mask is not None:
        wu, wl = wu * mask, wl * mask
    p = co.copy()
    sel = wu > 0
    if sel.any():
        ang = up_ang(dx[sel]) if prof else up_ang
        p[sel] = c + rot_x(p[sel] - c, ang * wu[sel])
    sel = wl > 0
    if sel.any():
        p[sel] = c + rot_x(p[sel] - c, -lo_ang * wl[sel])
    return p


def elev(z, R):
    return math.asin(max(-1.0, min(1.0, z / R)))


def rest_angles(eye, rmax, s):
    """How far to roll each lid for the rest pose: the upper margin COVER over the iris' top, the lower margin at the
    iris' lower edge; never opens a lid that already covers more (a hooded or tired eye keeps it)."""
    R = eye["R"]
    ri = IRIS * rmax
    up_t, lo_t = ri - COVER * s, -(ri + LOWER_AT * s)
    a_up = max(0.0, elev(eye["up"], R) - elev(up_t, R))
    a_lo = max(0.0, elev(lo_t, R) - elev(eye["lo"], R))
    return a_up, a_lo


BLINK_LO = math.radians(3.0)          # the lower lid rises this much in a blink
BLINK_OVER = math.radians(5.0)        # and the upper margin comes down this far past it


def blink_angles(eye):
    """Blink from the rest pose at the centre column: (upper roll, lower roll) in radians."""
    R = eye["R"]
    return elev(eye["up"], R) - (elev(eye["lo"], R) + BLINK_LO) + BLINK_OVER, BLINK_LO


def blink_profile(eye, s):
    """Blink's upper roll per column (a function of dx): each column of the measured opening rolls exactly far enough
    to meet its own lower margin (on the eyeball's circle at that dx: the corners need more angle for the same
    millimetres; round 4's single angle left the outer corners open), smoothed, fading to 0 past the corners."""
    pr = eye.get("profile") or []
    R = eye["R"]
    if len(pr) < 3:
        a, _ = blink_angles(eye)
        return lambda dx: np.full(len(dx), a)
    half = 0.0200 * s
    xs, need = [], []
    for dx, up, lo in pr:
        rc = math.sqrt(max(R * R - dx * dx, 1e-10))
        latl = max(0.0, 1 - (dx / half) ** 2) ** 0.4
        need.append(elev(up, rc) - (elev(lo, rc) + BLINK_LO * latl) + BLINK_OVER)
        xs.append(dx)
    xs, need = np.array(xs), np.array(need)
    need = np.maximum(need, np.maximum(np.r_[need[1:], need[-1]], np.r_[need[0], need[:-1]]))   # cover between samples
    x0, x1 = xs[0] - 0.0015, xs[-1] + 0.0015
    xs = np.r_[-half, x0, xs, x1, half]
    need = np.r_[0.0, need[0], need, need[-1], 0.0]
    return lambda dx: np.interp(dx, xs, need)


def save(scene, eyes):
    scene["hl_eyes"] = json.dumps(eyes)


def load(scene):
    v = scene.get("hl_eyes") if scene is not None else None
    return json.loads(v) if v else None
