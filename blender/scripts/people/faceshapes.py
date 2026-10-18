"""The face's blend shapes for the people (animate.py puts them on the body LODs, hair.py on the brow and lash cards):
analytic displacement fields in male-equivalent base metres, so every mesh gets the same expression.

  Blink    the upper lids roll down over the eyeballs (about the eye's centre, so they stay on its surface), the lower
           lids rise a little
  Worried  inner brows up and together, the upper lids a touch lower, the mouth corners down, lips pressed
  Afraid   brows up and together, upper lids raised (more white above the iris), the mouth open, stretched wide and
           pulled down, the lower lip off the teeth
  Talk     (round 2) the open vowel of speech: the jaw turns down 4.5 deg about its hinge (the lips part ~1 cm on the
           base mesh's own mouth bag, painted dark with teeth by game_bake.py), lips parted and a little forward.
           PersonView drives it in syllables while a person speaks.
The chin and lower lip are split from the upper lip SHARPLY at the slit between the lips (they are separate
surfaces on the base mesh), so the mouth really opens instead of stretching.
"""
from __future__ import annotations

import math

import numpy as np

import common as C
import masks as K
import pcommon as P

ss = K.ss
NAMES = ("Blink", "Worried", "Afraid", "Talk")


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
            wl = front * ss(ez - 0.0085, ez - 0.0048, z) * (1 - ss(ez - 0.0048, ez - 0.0028, z)) * lat
            p[:, 2] += lower_up * C.SCALE * wl
        return p

    # Blink: the margin (about 26 deg above the eye's equator) rolls down to meet the lower lid (about -16 deg)
    out["Blink"] = lids(math.radians(50.0), 0.0018)

    def brows(inner_up, outer_up, together):
        """Brows up (inner/outer ends) and drawn together; smooth across the glabella (no seam at the midline)."""
        d = np.zeros((len(co), 3))
        u = np.clip((ax - 0.010) / 0.048, 0, 1)                     # 0 at the inner end, 1 at the tail
        region = face * g(z, 1.594, 0.014) * (1 - ss(0.060, 0.074, ax)) * (y < -0.065)
        region *= (1 - ss(1.620, 1.650, z)) * ss(1.570, 1.582, z)
        lift = inner_up * (1 - u) ** 1.3 + outer_up * u
        d[:, 2] += region * lift
        d[:, 0] -= region * together * np.sign(x) * ss(0.0, 0.012, ax) * (1 - u)
        fore = face * ss(1.60, 1.612, z) * (1 - ss(1.625, 1.665, z)) * (ax < 0.065)
        d[:, 2] += fore * inner_up * 0.45 * g(ax, 0.0, 0.035)
        return d

    def lower_face(ax_, z_):
        """1 on the chin, the lower lip and the floor of the mouth; 0 on the upper lip and above. Sharp at the slit
        between the lips (the base mesh's lips are separate surfaces there), widening to a soft cheek blend outside
        the mouth corners."""
        k = np.clip((ax_ - 0.020) / 0.026, 0, 1)
        width = 0.0014 + 0.024 * k ** 1.5
        centre = 1.5004 - 0.010 * k
        return 1 - np.clip((z_ - (centre - width / 2)) / width, 0, 1)

    LOW = face * lower_face(ax, z) * ss(1.400, 1.432, z) * (1 - ss(0.050, 0.068, ax))

    def jaw(drop):
        """The chin, the lower lip and the floor of the mouth turn down about the jaw hinge (radians)."""
        d = np.zeros((len(co), 3))
        hinge = np.array([0.0, -0.005, 1.535])
        r = o - hinge
        ang = drop * LOW
        d[:, 1] += (r[:, 1] * np.cos(ang) - r[:, 2] * np.sin(ang) - r[:, 1])
        d[:, 2] += (r[:, 1] * np.sin(ang) + r[:, 2] * np.cos(ang) - r[:, 2])
        return d

    def mouth(corner_down=0.0, stretch=0.0, press=0.0, upper_up=0.0, lower_down=0.0, pucker=0.0):
        """Lips: corners down/out, the upper lip raised off the teeth, the lower lip pulled down (both in their middle
        third), lips pressed (rolled in) or pushed forward and narrowed (pucker)."""
        d = np.zeros((len(co), 3))
        corner = face * g(z, 1.4995, 0.007) * g(ax, 0.030, 0.009) * (y < -0.10)
        d[:, 2] -= corner * corner_down
        d[:, 0] += corner * (stretch - pucker) * np.sign(x)
        d[:, 1] += corner * stretch * 0.5
        mid = face * (1 - ss(0.012, 0.026, ax)) * (y < -0.12)
        up = mid * g(z, 1.5065, 0.0055) * (1 - LOW)
        lo = mid * g(z, 1.4935, 0.0055) * LOW
        d[:, 2] += up * upper_up - lo * lower_down
        d[:, 1] -= (up + lo) * (pucker * 0.6) - (up * upper_up + lo * lower_down) * 0.25
        lips_ = face * g(z, 1.5005, 0.006) * (1 - ss(0.020, 0.030, ax)) * (y < -0.12)
        d[:, 1] += lips_ * press * 0.6                                      # rolled in a little
        d[:, 2] += lips_ * press * np.where(z < 1.5005, 0.5, -0.5)          # toward each other
        return d

    # Talk: the open vowel of speech ("ah"): jaw down 4.5 deg (about 1 cm at the lips), the lips part, corners in
    out["Talk"] = co + (jaw(math.radians(4.5)) + mouth(lower_down=0.0018, upper_up=0.0008, pucker=0.0012)) * C.SCALE
    # Worried: inner brows up and together, lids a touch lower, mouth corners down, lips pressed, chin up a little
    p = lids(math.radians(8.0), 0.0004)
    p = p + (brows(0.0075, 0.0004, 0.0028) + mouth(corner_down=0.0032, stretch=0.0008, press=0.0012)
             + jaw(math.radians(-1.0))) * C.SCALE
    out["Worried"] = p
    # Afraid: brows up and together, upper lids wide (white above the iris), the mouth open and stretched wide and
    # down (the platysma pull), the lower lip pulled off the teeth
    p = lids(math.radians(-17.0), -0.0006)
    p = p + (brows(0.0085, 0.0055, 0.0024) + mouth(corner_down=0.0022, stretch=0.0048, lower_down=0.0022, upper_up=0.0006)
             + jaw(math.radians(4.0))) * C.SCALE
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
    for name in keys:                   # nothing on a face moves more than 16 mm (a guard against a stray region)
        d = keys[name] - co
        m = np.linalg.norm(d, axis=1)
        far = m > 0.016
        keys[name][far] = co[far] + d[far] / m[far, None] * 0.016
    if o.data.shape_keys is None:
        o.shape_key_add(name="Basis", from_mix=False)
    moved = {}
    for name, p in keys.items():
        k = o.shape_key_add(name=name, from_mix=False)
        k.data.foreach_set("co", p.ravel())
        moved[name] = int((np.linalg.norm(p - co, axis=1) > 1e-5).sum())
    P.log("faces", f"{o.name}: blend shapes {moved}")
    return moved
