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
Round 5: the lids come from the MEASURED eyes (people/eyelids.py, stored on the scene by game_mesh.py): both lids roll
about the eyeball's own centre (round 4 rolled the upper lid about C.EYES, 3 mm toward the temple, and pushed the lower
lid straight up into the eyeball), and Blink's angle is what brings this person's margins together (2.5 deg overlap).
The chin and lower lip are split from the upper lip SHARPLY at the slit between the lips (they are separate
surfaces on the base mesh), so the mouth really opens instead of stretching.
"""
from __future__ import annotations

import math

import numpy as np

import common as C
import eyelids as EL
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


EYES_D = None                     # the measured eyes (eyelids.load), set by add_shapes


def shapes(co, o, is_body, cards=False, lid_mask=None):
    """{name: (n, 3) displaced positions} for vertices in character space co with male-equivalent o."""
    x, y, z = o[:, 0], o[:, 1], o[:, 2]
    ax = np.abs(x)
    face = is_body & (y < -0.04) & (z > 1.40)
    out = {}

    if EYES_D:
        eds = EYES_D
    else:                                       # an old blend without measured eyes: the analytic eyes of round 4
        eds = [{"c": list(C.place(e)), "R": 0.0122 * EL.scale(), "up": 0.0050 * EL.scale(), "lo": -0.0050 * EL.scale()}
               for e in EL.EYES]
    es = EL.scale()

    def lids(mode):
        """mode 'blink' (the margins meet), or (upper roll, lower roll up) in degrees from the rest pose."""
        p = co.copy()
        for ed in eds:
            if mode == "blink":
                a, b = EL.blink_profile(ed, es), EL.BLINK_LO
            else:
                a, b = math.radians(mode[0]), math.radians(mode[1])
            p = EL.roll(p, ed, es, a, b, cards=cards, mask=face.astype(float) * (1.0 if lid_mask is None else lid_mask))
        return p

    out["Blink"] = lids("blink")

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
    p = lids((6.0, 1.0))
    p = p + (brows(0.0075, 0.0004, 0.0028) + mouth(corner_down=0.0032, stretch=0.0008, press=0.0012)
             + jaw(math.radians(-1.0))) * C.SCALE
    out["Worried"] = p
    # Afraid: brows up and together, upper lids wide (white above the iris), the mouth open and stretched wide and
    # down (the platysma pull), the lower lip pulled off the teeth
    p = lids((-15.0, -2.5))
    p = p + (brows(0.0085, 0.0055, 0.0024) + mouth(corner_down=0.0022, stretch=0.0048, lower_down=0.0022, upper_up=0.0006)
             + jaw(math.radians(4.0))) * C.SCALE
    out["Afraid"] = p
    return out


def add_shapes(o, everything=False, lid_mask=None):
    """lid_mask (per vertex, 0..1): which vertices the lids may carry (hair.py: the lash cards only, never the brows)."""
    global EYES_D
    import bpy
    EYES_D = EL.load(bpy.context.scene)
    if not EYES_D:
        P.log("faces", "WARNING: no measured eyes on the scene (game_mesh round 5): analytic lids")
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
    for c_ in ([np.array(e["c"]) for e in EYES_D] if EYES_D else [np.array(C.place(e)) for e in EL.EYES]):
        near |= np.linalg.norm(co - c_, axis=1) < 0.02
    for r in (np.unique(roots[near]) if not everything else []):      # (hair: the lashes are small parts there too)
        part = roots == r
        if near[part].all():
            pm &= ~part
    keys = shapes(co, orig, pm, cards=everything, lid_mask=None if lid_mask is None else np.asarray(lid_mask, float))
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
