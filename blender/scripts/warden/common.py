"""Shared constants and helpers for the Warden (player character / teammate) build.

Base: Blender Studio "Human Base Meshes" v1.4.1, GEO-body_male_realistic (CC0, provenance in assets.jsonl).
Landmarks are in base-mesh metres (the bundle's own space, feet on z=0, facing -Y), measured with probe renders
and cross-sections (reports/warden/probe_*.png). Everything built later is placed through `place()`.
"""
from __future__ import annotations

import math
import os
import sys
from pathlib import Path

from mathutils import Vector

ROOT = Path(__file__).resolve().parents[3]
BUNDLE = ROOT / "blender/incoming/hbm/human-base-meshes-bundle-v1.4.1/human_base_meshes_bundle.blend"
MALE = "GEO-body_male_realistic"

# ------------------------------------------------------------------ characters (HL_CHAR selects one; default the Warden)
# Every character shares the rig layout, bone names and clip names. Landmarks (J), region tests and masks are always
# evaluated in *male-equivalent* base coordinates: for the female and the heavy man a dense vertex correspondence
# (same topology in the bundle; the heavy man is a sculpt of the male) warps their base space onto the male's.
CHARS = {
    "warden": dict(tag="Warden", base=MALE, base_height=1.684, bare=1.75, work="", warp=False, joint_warp=False,
                   hair="crop", beard="shadow", sculpt=None),
    "wardenF": dict(tag="WardenF", base="GEO-body_female_realistic", base_height=1.641, bare=1.622, work="f",
                    warp=True, joint_warp=True, hair="tied", beard=None, sculpt=None),
    "wardenB": dict(tag="WardenB", base=MALE, base_height=1.684, bare=1.765, work="b", warp=True, joint_warp=False,
                    hair="receding", beard="full", sculpt="heavy"),
}
CHAR = os.environ.get("HL_CHAR", "warden")
if CHAR.startswith("person."):
    # Tomorrow's Files people (blender/scripts/people): the character comes from data/people/<id>.yaml, converted by
    # blender/scripts/people/make_spec.py into the JSON named by HL_PERSON_SPEC (work/out folders, base, hair...).
    import json
    CHARS[CHAR] = json.loads(Path(os.environ["HL_PERSON_SPEC"]).read_text())["char"]
CH = CHARS[CHAR]
TAG = CH["tag"]
BASE = CH["base"]
WORK = Path(CH["work_dir"]) if "work_dir" in CH else (ROOT / "blender/warden" / CH["work"] if CH["work"] else ROOT / "blender/warden")
OUT = Path(CH["out_dir"]) if "out_dir" in CH else ROOT / "blender/warden/out"

BASE_HEIGHT = CH["base_height"]  # the bundle's body, bare feet to crown
BARE_HEIGHT = CH["bare"]         # barefoot; boots (+2.5 cm sole) and hair add ~3 cm
SCALE = BARE_HEIGHT / BASE_HEIGHT
SOLE = CH.get("sole", 0.025)  # boot sole: the body stands this high inside the boots

# joints in male base-mesh space (left side; the right side mirrors x)
J = {
    "hips": (0.0, 0.0, 0.93), "spine": (0.0, 0.012, 1.05), "chest": (0.0, 0.012, 1.17),
    "neck": (0.0, 0.006, 1.40), "head": (0.0, -0.01, 1.50), "crown": (0.0, -0.01, 1.68),
    "clavicle": (0.025, -0.005, 1.37), "shoulder": (0.185, 0.005, 1.34), "elbow": (0.278, 0.018, 1.10),
    "wrist": (0.372, -0.05, 0.88), "knuckle": (0.405, -0.10, 0.81), "finger_mid": (0.42, -0.122, 0.765),
    "finger_tip": (0.428, -0.142, 0.722), "thumb0": (0.376, -0.085, 0.858), "thumb1": (0.372, -0.135, 0.836),
    "thumb_tip": (0.369, -0.178, 0.809),
    "hip": (0.09, -0.005, 0.885), "knee": (0.128, 0.004, 0.475), "ankle": (0.165, 0.045, 0.082),
    "ball": (0.193, -0.062, 0.022), "toe_tip": (0.212, -0.132, 0.016),
}
EYES = [(0.036, -0.122, 1.574), (-0.036, -0.122, 1.574)]


# ------------------------------------------------------------------ the warp (identity for the Warden)
_W = {}


def _warp():
    """Correspondence: char base vertices <-> male base vertices (written by body.py to WORK/warp.npz)."""
    if "c" not in _W:
        import numpy as np
        from mathutils import kdtree
        d = np.load(WORK / "warp.npz")
        c, m = d["char"], d["male"]
        _W["c"], _W["m"] = c, m
        for key, pts in (("tc", c), ("tm", m)):
            t = kdtree.KDTree(len(pts))
            for i, p in enumerate(pts):
                t.insert(p, i)
            t.balance()
            _W[key] = t
    return _W


def _field(p, to_male: bool, k: int = 8):
    """Displacement at p (base space) from the k nearest correspondence points, inverse-distance weighted."""
    w = _warp()
    tree = w["tc"] if to_male else w["tm"]
    src, dst = (w["c"], w["m"]) if to_male else (w["m"], w["c"])
    acc, ws = Vector((0, 0, 0)), 0.0
    for _, i, dist in tree.find_n(Vector(p), k):
        f = 1.0 / (dist + 0.004) ** 2
        acc += Vector(dst[i] - src[i]) * f
        ws += f
    return acc / ws


def to_char(p) -> Vector:
    """Male-equivalent base coordinates -> this character's base coordinates."""
    p = Vector(p)
    return p + _field(p, False) if CH["warp"] else p


def to_male(p) -> Vector:
    p = Vector(p)
    return p + _field(p, True) if CH["warp"] else p


def place(p) -> Vector:
    """Male-equivalent base space -> character space (scaled to height, lifted onto the boot soles)."""
    p = to_char(p)
    return Vector((p[0] * SCALE, p[1] * SCALE, p[2] * SCALE + SOLE))


def scale_place(p) -> Vector:
    """Character base space -> character space (no warp)."""
    return Vector((p[0] * SCALE, p[1] * SCALE, p[2] * SCALE + SOLE))


def unplace(p) -> Vector:
    return to_male(Vector((p[0] / SCALE, p[1] / SCALE, (p[2] - SOLE) / SCALE)))


def unplace_np(p):
    """Vectorised unplace for (n, 3) arrays (a Python loop over the k-d tree when the character is warped)."""
    import numpy as np
    q = np.stack([p[:, 0] / SCALE, p[:, 1] / SCALE, (p[:, 2] - SOLE) / SCALE], axis=1)
    if not CH["warp"]:
        return q
    return np.array([to_male(x)[:] for x in q])


def joint(name: str, side: str = "L") -> Vector:
    x, y, z = J[name]
    p = Vector((x if side == "L" else -x, y, z))
    if CH["joint_warp"]:
        p = p + _joint_disp(p)      # a joint is inside the body: the surface all round it moves it
    return Vector((p[0] * SCALE, p[1] * SCALE, p[2] * SCALE + SOLE))


def _joint_disp(p):
    """Mean displacement of the surface points within 1.35x the nearest surface distance (the ring round a limb)."""
    w = _warp()
    _, _, dmin = w["tm"].find(Vector(p))
    near = w["tm"].find_range(Vector(p), dmin * 1.35)
    if len(near) < 32:
        near = w["tm"].find_n(Vector(p), 32)
    acc = Vector((0, 0, 0))
    for _, i, _d in near:
        acc += Vector(w["c"][i] - w["m"][i])
    return acc / len(near)


def smoothstep(e0, e1, x):
    t = max(0.0, min(1.0, (x - e0) / (e1 - e0)))
    return t * t * (3 - 2 * t)


def args() -> list[str]:
    return sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []


def arg(name: str, default=None):
    a = args()
    return a[a.index(name) + 1] if name in a else default


# ------------------------------------------------------------------ regions (base-mesh coordinates)

def arm_t(o: Vector) -> tuple[float, float]:
    """(t, dist): fraction along shoulder->wrist (0 at the shoulder, 1 at the wrist) and distance to that axis."""
    side = 1.0 if o.x >= 0 else -1.0
    s = Vector((J["shoulder"][0] * side, J["shoulder"][1], J["shoulder"][2]))
    e = Vector((J["elbow"][0] * side, J["elbow"][1], J["elbow"][2]))
    w = Vector((J["wrist"][0] * side, J["wrist"][1], J["wrist"][2]))
    # two segments: shoulder->elbow (t 0..0.5) and elbow->wrist (t 0.5..1, beyond 1 on the hand)
    res = []
    for a, b, t0, top in ((s, e, 0.0, 1.0), (e, w, 0.5, 9.0)):
        ab = b - a
        u = max(0.0, min(top, (o - a).dot(ab) / ab.length_squared))
        res.append(((a + ab * u - o).length, t0 + 0.5 * u))
    d, t = min(res)
    return t, d


def is_arm(o: Vector) -> bool:
    """Arm and hand vertices (beyond the armpit); the chest is as wide as the shoulders, so test by distance to the axis."""
    if abs(o.x) > 0.235 and 0.6 < o.z < 1.2:
        return True
    t, d = arm_t(o)
    return t > 0.12 and d < 0.065 + 0.02 * (1 - min(t, 1.0))


def is_hand(o: Vector) -> bool:
    return is_arm(o) and arm_t(o)[0] > 0.97


def hair_weight(o: Vector) -> float:
    """0..1 how much a base-mesh vertex is under the (short, sculpted) hair: a hairline around the skull."""
    if o.z < 1.44:
        return 0.0
    ax = abs(o.x)
    # the ears stay bare
    if ax > 0.071 and 1.515 < o.z < 1.592 and -0.072 < o.y < 0.0:
        return 0.0
    th = math.atan2(ax, -(o.y + 0.045))          # 0 at the forehead, pi at the nape
    table = [(0.0, 1.648), (0.45, 1.643), (0.85, 1.622), (1.10, 1.605), (1.30, 1.574), (1.42, 1.57),
             (1.58, 1.592), (1.95, 1.590), (2.35, 1.535), (2.8, 1.49), (math.pi, 1.478)]
    for (a0, h0), (a1, h1) in zip(table, table[1:]):
        if a0 <= th <= a1:
            h = h0 + (h1 - h0) * (th - a0) / (a1 - a0)
            break
    return smoothstep(h - 0.002, h + 0.012, o.z)


def hair_thickness(o: Vector) -> float:
    """Short back and sides, a little longer on top (metres, before scaling)."""
    top = smoothstep(1.60, 1.67, o.z)
    return 0.0035 + 0.0075 * top


def beard_weight(o: Vector) -> float:
    """Five o'clock shadow: jaw, chin and upper lip."""
    if o.z < 1.42 or o.z > 1.56 or o.y > -0.02:
        return 0.0
    ax = abs(o.x)
    th = math.atan2(ax, -(o.y + 0.045))
    if th > 1.45:
        return 0.0
    jaw = (1 - smoothstep(1.515, 1.535, o.z)) * smoothstep(1.43, 1.46, o.z)
    lips = 1.0 - smoothstep(0.004, 0.012, abs(o.z - 1.501) - 0.008) if ax < 0.032 and o.y < -0.13 else 0.0
    upper_lip = 1.0 if (1.511 < o.z < 1.527 and ax < 0.03) else 0.0
    side = smoothstep(1.2, 1.4, th) * (1 - smoothstep(1.53, 1.56, o.z)) * smoothstep(1.48, 1.52, o.z)
    w = max(jaw, upper_lip, side * 0.8) * (1 - lips)
    return w
