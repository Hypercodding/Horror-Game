"""The face's blend shapes for the people (animate.py puts them on the body LODs, hair.py on the brow and lash cards):
analytic displacement fields in male-equivalent base metres, so every mesh gets the same expression.

  Blink    the upper lids roll down over the eyeballs (about the eye's centre, so they stay on its surface), the lower
           lids rise a little
  Worried  inner brows up and together, the upper lids a touch lower, the mouth corners down, lips pressed
  Afraid   brows up and together, upper lids raised (more white above the iris), the mouth stretched and a little
           open, the jaw dropped a few millimetres
"""
from __future__ import annotations

import math

import numpy as np

import common as C
import masks as K
import pcommon as P

ss = K.ss
NAMES = ("Blink", "Worried", "Afraid")


def g(v, c, w):
    return np.exp(-((v - c) / w) ** 2)


def rot_about_x(p, c, ang):
    """Rotate points p (n,3) about the x axis through c by ang (n,) radians (positive: the front goes down)."""
    d = p - c
    ca, sa = np.cos(ang), np.sin(ang)
    y = d[:, 1] * ca - d[:, 2] * sa
    z = d[:, 1] * sa + d[:, 2] * ca
    # -Y is the front: a positive angle turns the front (y < 0) downward
    return np.stack([d[:, 0], y, z], 1) + c


def shapes(co, o, is_body, cards=False):
    """{name: (n, 3) displaced positions} for vertices in character space co with male-equivalent o."""
    x, y, z = o[:, 0], o[:, 1], o[:, 2]
    ax = np.abs(x)
    face = is_body & (y < -0.04) & (z > 1.40)
    out = {}
    eyes = [np.array(C.place(e)) for e in C.EYES]

    def lids(close, lower_up):
        """Upper lids rolled by `close` radians at the margin (negative: opened wider), lower lids up `lower_up` m."""
        p = co.copy()
        for e_m, e_c in zip(C.EYES, eyes):
            ex, ey, ez = e_m
            dx = (x - ex) / 0.0175
            lat = np.clip(1 - dx ** 2, 0, 1) ** 0.7
            front = face & (y < ey - 0.002) & (np.abs(dx) < 1.0)
            margin_up = ez + 0.0058 * np.sqrt(np.clip(1 - (x - ex) ** 2 / 0.0145 ** 2, 0, 1)) - 0.0004
            # the upper lid: full turn at the margin, nothing at the brow bone; strongest mid-lid
            if cards:   # lashes ride the lid margin rigidly (their tips stand above it); the brows above stay
                wu = front * ss(ez + 0.0005, margin_up - 0.0002, z) * (1 - ss(ez + 0.0135, ez + 0.0165, z)) * np.clip(1 - dx ** 2, 0, 1) ** 0.3
            else:
                wu = front * ss(ez + 0.0005, margin_up - 0.0002, z) * (1 - ss(margin_up + 0.0015, ez + 0.0125, z)) * lat
            ang = close * wu
            q = rot_about_x(p, e_c, ang)
            p = np.where((wu > 0)[:, None], q, p)
            wl = front * ss(ez - 0.011, ez - 0.0045, z) * (1 - ss(ez - 0.0045, ez - 0.002, z)) * lat
            p[:, 2] += lower_up * C.SCALE * wl
        return p

    # Blink: the margin (about 26 deg above the eye's equator) rolls down to meet the lower lid (about -16 deg)
    out["Blink"] = lids(math.radians(50.0), 0.0018)

    def brows(inner_up, outer_up, together):
        d = np.zeros((len(co), 3))
        for ex, ey, ez in C.EYES:
            side = np.sign(ex)
            u = np.clip((ax - 0.008) / 0.05, 0, 1)                 # 0 at the inner end, 1 at the tail
            region = face * (np.sign(x) == side) * g(z, 1.594, 0.012) * (1 - ss(0.062, 0.072, ax)) * ss(0.002, 0.008, ax)
            region *= (1 - ss(1.615, 1.64, z)) * (y < -0.07)
            lift = inner_up * (1 - u) + outer_up * u
            d[:, 2] += region * lift
            d[:, 0] -= region * together * side * (1 - u) * g(ax, 0.02, 0.02)
        # the forehead skin moves with the brows (less higher up)
        fore = face * ss(1.60, 1.61, z) * (1 - ss(1.62, 1.66, z)) * (ax < 0.06)
        d[:, 2] += fore * (inner_up * 0.5) * g(ax, 0.01, 0.03)
        return d

    def mouth(corner_down, stretch, open_, press):
        d = np.zeros((len(co), 3))
        corner = face * g(z, 1.4985, 0.008) * g(ax, 0.031, 0.008) * (y < -0.10)
        d[:, 2] -= corner * corner_down
        d[:, 0] += corner * stretch * np.sign(x)
        d[:, 1] += corner * stretch * 0.4
        lower = face * (z < 1.5000) * (z > 1.43) * (ax < 0.04) * (y < -0.09)
        wl = lower * ss(1.43, 1.455, z) * (1 - ss(1.4985, 1.5003, z) * 0.0) * (1 - ss(0.025, 0.04, ax))
        d[:, 2] -= wl * open_
        lip_lo = face * g(z, 1.4945, 0.004) * (1 - ss(0.02, 0.03, ax)) * (y < -0.12)
        d[:, 2] += lip_lo * press
        d[:, 1] -= lip_lo * press * 0.5
        return d

    def jaw(drop):
        """The chin and jaw drop (a rotation about the jaw hinge, as a displacement)."""
        d = np.zeros((len(co), 3))
        hinge = np.array([0.0, -0.01, 1.53])
        w = face * ss(1.505, 1.492, z) * ss(1.405, 1.44, z) * (1 - ss(0.05, 0.07, ax))
        r = o - hinge
        ang = drop * w
        d[:, 1] += (r[:, 1] * np.cos(ang) - r[:, 2] * np.sin(ang) - r[:, 1])
        d[:, 2] += (r[:, 1] * np.sin(ang) + r[:, 2] * np.cos(ang) - r[:, 2])
        return d

    # Worried
    p = lids(math.radians(7.0), 0.0)
    p = p + (brows(0.0060, 0.0005, 0.0022) + mouth(0.0018, -0.0006, 0.0, 0.0008)) * C.SCALE
    out["Worried"] = p
    # Afraid
    p = lids(math.radians(-15.0), -0.0005)
    p = p + (brows(0.0070, 0.0045, 0.0020) + mouth(0.0004, 0.0030, 0.0012, 0.0) + jaw(math.radians(-2.5))) * C.SCALE
    out["Afraid"] = p
    return out


def add_shapes(o, everything=False):
    me = o.data
    n = len(me.vertices)
    co = np.empty(n * 3)
    me.vertices.foreach_get("co", co)
    co = co.reshape(-1, 3)
    orig = C.unplace_np(co)             # from the rest positions (attributes do not survive joins and collapses intact)
    mat_body = [i for i, m in enumerate(me.materials) if m and m.name.endswith("_Body")]
    pm = np.zeros(n, bool)
    if everything:
        pm[:] = True
    elif mat_body:
        for poly in me.polygons:
            if poly.material_index == mat_body[0]:
                pm[list(poly.vertices)] = True
    # the eyeballs (and the socket cups behind them) never move: every loose part lying wholly within 2 cm of an eye
    parent = list(range(n))

    def find(i):
        while parent[i] != i:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i
    for e in me.edges:
        a, b = find(e.vertices[0]), find(e.vertices[1])
        if a != b:
            parent[a] = b
    roots = np.array([find(i) for i in range(n)])
    near = np.zeros(n, bool)
    for e in C.EYES:
        near |= np.linalg.norm(co - np.array(C.place(e)), axis=1) < 0.02
    for r in (np.unique(roots[near]) if not everything else []):      # (hair: the lashes are small parts there too)
        part = roots == r
        if near[part].all():
            pm &= ~part
    keys = shapes(co, orig, pm, cards=everything)
    for name in keys:                   # nothing on a face moves more than 9 mm (a guard against a stray region)
        d = keys[name] - co
        m = np.linalg.norm(d, axis=1)
        far = m > 0.009
        keys[name][far] = co[far] + d[far] / m[far, None] * 0.009
    if o.data.shape_keys is None:
        o.shape_key_add(name="Basis", from_mix=False)
    moved = {}
    for name, p in keys.items():
        k = o.shape_key_add(name=name, from_mix=False)
        k.data.foreach_set("co", p.ravel())
        moved[name] = int((np.linalg.norm(p - co, axis=1) > 1e-5).sum())
    P.log("faces", f"{o.name}: blend shapes {moved}")
    return moved
