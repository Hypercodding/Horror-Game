"""First-person hero arms, stage 2: the grip. The right hand closes on SM_HandTorch's real barrel, the left hand
relaxes, and both poses become the rest pose (the fingers never leave them; the clips only add micro-motion).

How the right hand closes (a small grasp solver, all numpy, linear-blend skinning exactly as Unity does it):
  1. The barrel crosses the palm obliquely, from the hypothenar to the base of the index (the beam end on the thumb
     side), pressed ~1.5 mm into the palm's soft tissue.
  2. Each finger searches its three flexion angles for the pose where every phalanx touches the barrel and nothing
     sinks in (penetration costs far more than a gap; the fingertip joint follows ~2/3 of the middle one).
  3. The thumb (CMC in two axes, MCP, IP) searches for the pose that lays its pad on the barrel's top, pointing
     along it toward the head, clear of the index finger.
  4. Contact: skin left inside the barrel is pushed out to its surface and the neighbourhood relaxed, so the finger
     pads flatten against the metal instead of passing through it.
torch_socket.R is then added at the barrel's centre: +Z = beam, +Y = the top of the torch (where the thumb lies).

    blender -b blender/warden/fp_src.blend -P blender/scripts/warden/fp_grip.py -- --out blender/warden/fp_grip.blend
"""
from __future__ import annotations

import json
import math
import sys
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Euler, Matrix, Vector
from mathutils.kdtree import KDTree

sys.path.insert(0, str(Path(__file__).resolve().parent))
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "kit"))
import common as C  # noqa: E402
import hand_torch_dims as TD  # noqa: E402

OUT = Path(C.arg("--out", str(C.ROOT / "blender/warden/fp_grip.blend")))
rig = bpy.data.objects["SK_FPArms"]
low = bpy.data.objects["FP_low"]
J = json.loads(bpy.context.scene["fp_joints"])
BONES = [b.name for b in rig.data.bones]
REST = {b.name: np.array(b.matrix_local) for b in rig.data.bones}
IREST = {n: np.linalg.inv(m) for n, m in REST.items()}
PARENT = {b.name: (b.parent.name if b.parent else None) for b in rig.data.bones}
FINGERS = ("index", "middle", "ring", "pinky")
D2R = math.pi / 180


def co_of(me):
    a = np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get("co", a)
    return a.reshape(-1, 3)


CO = co_of(low.data)
_bm = bmesh.new()
_bm.from_mesh(low.data)
from mathutils.bvhtree import BVHTree  # noqa: E402
BVH = BVHTree.FromBMesh(_bm)
GI = {g.index: g.name for g in low.vertex_groups}
W = np.zeros((len(CO), len(BONES)))
BI = {n: i for i, n in enumerate(BONES)}
for v in low.data.vertices:
    for g in v.groups:
        W[v.index, BI[GI[g.group]]] = g.weight


def rotm(x=0.0, y=0.0, z=0.0):
    m = np.eye(4)
    m[:3, :3] = np.array(Euler((x * D2R, y * D2R, z * D2R), "XYZ").to_matrix())
    return m


def chain_pose(names, rots, parent_pose=None):
    """Armature-space pose matrices for a bone chain whose first parent stays at rest."""
    out = {}
    for n, R in zip(names, rots):
        p = PARENT[n]
        base = (out[p] if p in out else (parent_pose if parent_pose is not None else REST[p])) @ IREST[p] @ REST[n] \
            if p is not None else REST[n]
        out[n] = base @ R
    return out


def skin(idx, poses):
    """Deformed positions of vertices idx under the given bone poses (others at rest)."""
    v = np.c_[CO[idx], np.ones(len(idx))]
    out = np.zeros((len(idx), 3))
    wsum = np.zeros(len(idx))
    for n, P in poses.items():
        w = W[idx, BI[n]]
        if not w.any():
            continue
        out += w[:, None] * (v @ (P @ IREST[n]).T)[:, :3]
        wsum += w
    out += (1 - wsum)[:, None] * CO[idx]
    return out


# ------------------------------------------------------------------ the barrel in the right hand

jr = {k: np.array(v) for k, v in J["R"].items()}
wrist = jr["wrist"]
mcp = {f: np.array(jr[f][0]) for f in FINGERS}
d_ax = (mcp["middle"] - wrist) / np.linalg.norm(mcp["middle"] - wrist)
n_dor = np.array(jr["dorsal"])
n_dor = n_dor - d_ax * (n_dor @ d_ax)
n_dor /= np.linalg.norm(n_dor)
r_rad = mcp["index"] - mcp["pinky"]
r_rad -= d_ax * (r_rad @ d_ax) + n_dor * (r_rad @ n_dor)
r_rad /= np.linalg.norm(r_rad)


def profile_r(ax):
    """Torch radius at axial distance `ax` from the grip centre toward the beam (kit y = -ax)."""
    return np.interp(-ax, [p[0] for p in sorted(TD.PROFILE)], [p[1] for p in sorted(TD.PROFILE)], left=0, right=0)


def palm_point(p):
    """Where a ray from inside the hand (at p) straight out of the palm leaves the skin."""
    hit = BVH.ray_cast(Vector(p), Vector(-n_dor), 0.1)
    return None if hit[0] is None else np.array(hit[0])


def barrel(back=0.018, hyp_t=0.35, web=0.0, press=0.0015):
    """The power grip's line: from the hypothenar eminence to the base of the index finger (the beam leaves on the
    thumb side), the barrel's surface pressed `press` into the palm."""
    A = palm_point(mcp["index"] - d_ax * back + r_rad * web)
    hyp = mcp["pinky"] + (wrist - mcp["pinky"]) * hyp_t - r_rad * 0.006
    B = palm_point(hyp)
    if A is None or B is None:
        return None, None
    a = (A - B) / np.linalg.norm(A - B)
    mid = B + a * ((mcp["middle"] - B) @ a)                 # the grip's centre: level with the middle finger
    palm_idx = np.where((W[:, BI["hand.R"]] > 0.4) & ((CO - wrist) @ n_dor < 0) & (np.sign(CO[:, 0]) < 0))[0]
    out = -n_dor - a * (-n_dor @ a)
    out /= np.linalg.norm(out)

    def clearance(h):
        dist, on = barrel_dist(CO[palm_idx], a, mid + out * h)
        return dist[on].min() if on.any() else 1.0

    lo, hi = -0.02, 0.06
    for _ in range(40):
        m = 0.5 * (lo + hi)
        if clearance(m) < -press:
            lo = m
        else:
            hi = m
    return a, mid + out * hi


def barrel_dist(P, a, c):
    rel = P - c
    ax = rel @ a
    rho = np.linalg.norm(rel - np.outer(ax, a), axis=1)
    r = profile_r(ax)
    return rho - r, r > 0


def finger_idx(f, s="R"):
    names = [f"{f}_0{k}.{s}" for k in (1, 2, 3)]
    sel = W[:, [BI[n] for n in names]].sum(axis=1) > 0.05
    return names, np.where(sel)[0]


def close_finger(f, a, c, steps=(1.0, 1.25, 0.8), press=0.0008, limit=(95, 110, 85)):
    """Grasp closing (as robot hands are simulated): every joint flexes in small steps with the finger's natural
    synergy; when a phalanx touches the barrel, it and the joints before it stop and the rest keep closing, so the
    proximal phalanx settles on the barrel first, then the middle one, then the tip."""
    names, idx = finger_idx(f)
    dom = [W[idx, BI[n]] > 0.45 for n in names]
    ang = [0.0, 0.0, 0.0]
    moving = [True, True, True]
    for _ in range(400):
        if not any(moving):
            break
        trial = [min(limit[k], ang[k] + (steps[k] if moving[k] else 0.0)) for k in range(3)]
        P = skin(idx, chain_pose(names, [rotm(-t) for t in trial]))
        dist, on = barrel_dist(P, a, c)
        hit = [bool(((dist < -press) & on & dom[k]).any()) for k in range(3)]
        if any(hit):
            k = max(i for i in range(3) if hit[i])
            for i in range(k + 1):
                moving[i] = False
            continue                                        # keep the last pose clear of the barrel
        ang = trial
        for k in range(3):
            if ang[k] >= limit[k]:
                moving[k] = False
    return ang


# a natural cylinder grip on a ~38 mm barrel (MCP, PIP, DIP; the little finger closes more at the MCP)
START = {"index": (48, 62, 40), "middle": (54, 64, 42), "ring": (58, 64, 42), "pinky": (63, 60, 40)}


def finger_rots(ang):
    """Flexion of the three joints; a fourth value is the knuckle's sideways spread (abduction)."""
    abd = ang[3] if len(ang) > 3 else 0.0
    return [rotm(-ang[0], 0.0, abd), rotm(-ang[1]), rotm(-ang[2])]


def posed_points(f, ang):
    names, idx = finger_idx(f)
    P = skin(idx, chain_pose(names, finger_rots(ang)))
    return [P[W[idx, BI[n]] > 0.45] for n in names]


def contact_cost(groups, a, c, gap_w):
    cst = 0.0
    for g, wk in zip(groups, gap_w):
        dist, on = barrel_dist(g, a, c)
        if not on.any():
            cst += wk * 15.0 ** 2
            continue
        pen = np.clip(-(dist[on] + 0.0012), 0, None) * 1000
        cst += 30 * (pen ** 2).sum() + wk * max(0.0, dist[on].min() * 1000 - 0.2) ** 2
    return cst


def fit_centre(ang, a, c0):
    """With the axis fixed, the barrel centre (across the axis) where the closed hand holds it best."""
    groups, gw = [], []
    for f in FINGERS:
        for g, w in zip(posed_points(f, ang[f]), (0.7, 1.0, 1.3)):
            groups.append(g)
            gw.append(w)
    palm_idx = np.where((W[:, BI["hand.R"]] > 0.4) & ((CO - wrist) @ n_dor < 0) & (np.sign(CO[:, 0]) < 0))[0]
    groups.append(CO[palm_idx])
    gw.append(1.5)
    u = -n_dor - a * (-n_dor @ a)
    u /= np.linalg.norm(u)
    v = np.cross(a, u)
    best = None
    for du in np.arange(-0.03, 0.0301, 0.002):
        for dv in np.arange(-0.03, 0.0301, 0.002):
            c = c0 + u * du + v * dv
            cst = contact_cost(groups, a, c, gw)
            if best is None or cst < best[0]:
                best = (cst, du, dv)
    _, du0, dv0 = best
    for du in np.arange(du0 - 0.002, du0 + 0.00201, 0.0004):
        for dv in np.arange(dv0 - 0.002, dv0 + 0.00201, 0.0004):
            c = c0 + u * du + v * dv
            cst = contact_cost(groups, a, c, gw)
            if cst < best[0]:
                best = (cst, du, dv)
    return c0 + u * best[1] + v * best[2], best[0]


def refine_finger(f, ang, a, c, span=27.0, step=3.0):
    """Grid search on the finger's three flexion angles around the closing result: every phalanx on the metal (the
    finger rolls round the barrel: more knuckle, less fingertip curl), none in it."""
    s0 = START[f]

    def cost(t):
        return (contact_cost(posed_points(f, t), a, c, (1.0, 1.0, 1.0))
                + 0.004 * sum((x - y) ** 2 for x, y in zip(t, s0)) + 0.003 * (t[2] - 0.65 * t[1]) ** 2)

    best = (cost(list(ang)[:3] + [0.0]), list(ang)[:3] + [0.0])
    rng = np.arange(-span, span + 0.1, step)
    for ab in (-12.0, -6.0, 0.0, 6.0, 12.0):
        for d1 in rng:
            for d2 in rng:
                for d3 in rng:
                    t = [ang[0] + d1, ang[1] + d2, ang[2] + d3, ab]
                    if min(t[:3]) < 0 or t[0] > 95 or t[1] > 110 or t[2] > 85:
                        continue
                    cst = cost(t) + 0.01 * ab ** 2
                    if cst < best[0]:
                        best = (cst, t)
    b0 = best[1]
    for d1 in np.arange(-2, 2.1, 1.0):
        for d2 in np.arange(-2, 2.1, 1.0):
            for d3 in np.arange(-2, 2.1, 1.0):
                for da in (-2.0, 0.0, 2.0):
                    t = [b0[0] + d1, b0[1] + d2, b0[2] + d3, b0[3] + da]
                    cst = cost(t) + 0.01 * t[3] ** 2
                    if cst < best[0]:
                        best = (cst, t)
    return best[1]


def gaps_of(f, ang, a, c):
    out = []
    for g in posed_points(f, ang):
        dist, on = barrel_dist(g, a, c)
        out.append(float(dist[on].min() * 1000) if on.any() else float("nan"))
    return out


def solve_thumb(a, c, finger_rot):
    """Thumb pad on the barrel's top, pointing along it toward the head, not inside the index finger."""
    names, idx = finger_idx("thumb")
    dom = [W[idx, BI[n]] > 0.5 for n in names]
    # the index finger as posed, for clearance (a point cloud with normals)
    inames, iidx = finger_idx("index")
    ip = chain_pose(inames, finger_rot["index"])
    IP = skin(iidx, ip)
    kd = KDTree(len(IP))
    for i, p in enumerate(IP):
        kd.insert(p, i)
    kd.balance()
    top = n_dor + r_rad                             # the barrel's top: the thumb lies along it, radial and dorsal
    top = top - a * (top @ a)
    top /= np.linalg.norm(top)
    cand = []
    for x1 in np.arange(-60, 61, 5.0):
        for z1 in np.arange(-60, 61, 5.0):
            for t2 in np.arange(-10, 51, 5.0):
                for t3 in np.arange(0, 61, 6.0):
                    poses = chain_pose(names, [rotm(x1, 0, z1), rotm(-t2), rotm(-t3)])
                    P = skin(idx, poses)
                    dist, on = barrel_dist(P, a, c)
                    pen = np.clip(-(dist + 0.001), 0, None)[on] * 1000
                    cost = 30 * (pen ** 2).sum()
                    g3 = dist[dom[2] & on]
                    g2 = dist[dom[1] & on]
                    cost += 1.5 * (max(0, g3.min() * 1000) if len(g3) else 10) ** 2
                    cost += 0.5 * (max(0, g2.min() * 1000 - 2) if len(g2) else 10) ** 2
                    tdir = poses[names[2]][:3, 1]
                    ang = math.degrees(math.acos(max(-1, min(1, float(tdir @ a)))))
                    cost += 0.004 * (ang - 25) ** 2
                    pad = P[dom[2]].mean(axis=0) - c
                    pad -= a * (pad @ a)
                    around = math.degrees(math.acos(max(-1.0, min(1.0, float(pad @ top / np.linalg.norm(pad))))))
                    cost += 0.01 * around ** 2           # the thumb lies on top of the barrel, not behind the hand
                    cost += 0.0003 * (x1 ** 2 + z1 ** 2 + t2 ** 2 + t3 ** 2)
                    cand.append((cost, x1, z1, t2, t3))
    cand.sort()
    for cost, x1, z1, t2, t3 in cand[:300]:
        poses = chain_pose(names, [rotm(x1, 0, z1), rotm(-t2), rotm(-t3)])
        P = skin(idx, poses)
        clash = 0.0
        for p in P[::2]:
            q, i, dd = kd.find(Vector(p))
            if dd < 0.0035:
                clash += (0.0035 - dd) * 1000
        if clash < 2.0:
            return (cost + clash, x1, z1, t2, t3)
    return cand[0]


WRIST = {"R": (float(C.arg("--dev", 35.0)), float(C.arg("--ext", 12.0))), "L": (0.0, -16.0)}


def wrist_local(side, dev, ext):
    """Hand-local direction of the forearm (elbow -> wrist) for a wrist bent `dev` degrees toward the little finger
    and `ext` degrees back (negative: flexed toward the palm). Shared with fp_arms.py."""
    hb = REST[f"hand.{side}"]
    t = REST[f"index_01.{side}"][:3, 3] - REST[f"pinky_01.{side}"][:3, 3]      # toward the thumb side
    sgn = 1.0 if hb[:3, 0] @ t > 0 else -1.0
    return Vector((sgn * math.sin(dev * D2R) * math.cos(ext * D2R), math.cos(dev * D2R) * math.cos(ext * D2R),
                   -math.sin(ext * D2R)))


# the left hand at ease: a little more curl than the scan's rest, cascading toward the little finger
LEFT = {"index": (3, 7, 5), "middle": (10, 16, 9), "ring": (17, 23, 12), "pinky": (24, 30, 16)}


def apply_pose_as_rest():
    """Bake the grip into the mesh and make it the rig's rest pose (weights are kept)."""
    with bpy.context.temp_override(object=low, active_object=low):
        bpy.ops.object.modifier_apply(modifier=low.modifiers[0].name)
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode="POSE")
    bpy.ops.pose.select_all(action="SELECT")
    bpy.ops.pose.armature_apply(selected=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    m = low.modifiers.new("Armature", "ARMATURE")
    m.object = rig


def flatten_contacts(a, c, lift=0.0001, soft=6):
    """Skin inside the barrel goes to its surface and the push spreads a few millimetres into the neighbouring skin,
    the way finger pads and the palm flatten on metal."""
    me = low.data
    P = co_of(me)
    right = np.sign(P[:, 0]) < 0
    rel = P - c
    ax = rel @ a
    radial = rel - np.outer(ax, a)
    rho = np.linalg.norm(radial, axis=1)
    r = profile_r(ax)
    inside = right & (r > 0) & (rho < r + lift)
    D = np.zeros_like(P)
    D[inside] = radial[inside] / rho[inside, None] * (r[inside] + lift - rho[inside])[:, None]
    e = np.empty(len(me.edges) * 2, dtype=np.int64)
    me.edges.foreach_get("vertices", e)
    e = e.reshape(-1, 2)
    cnt = np.zeros(len(P))
    np.add.at(cnt, e[:, 0], 1)
    np.add.at(cnt, e[:, 1], 1)
    hard = D.copy()
    for _ in range(soft):
        acc = np.zeros_like(D)
        np.add.at(acc, e[:, 0], D[e[:, 1]])
        np.add.at(acc, e[:, 1], D[e[:, 0]])
        D = 0.5 * D + 0.5 * acc / np.maximum(cnt, 1)[:, None]
        D[inside] = hard[inside]
    D[~right] = 0
    me.vertices.foreach_set("co", (P + D).ravel())
    me.update()
    return int(inside.sum())


def socket_up(a, c):
    """The torch's top: where the thumb lies along it (radial and dorsal of the barrel)."""
    t = n_dor + r_rad
    t = t - a * (t @ a)
    return t / np.linalg.norm(t)


def add_socket(a, c, up):
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    eb = rig.data.edit_bones
    sb = eb.new("torch_socket.R")
    sb.head = Vector(c)
    sb.tail = Vector(c + up * 0.05)
    sb.align_roll(Vector(a))
    sb.parent = eb["hand.R"]
    sb.use_deform = False
    bpy.ops.object.mode_set(mode="OBJECT")


def finger_clearance():
    """Closest approach between neighbouring fingers (and thumb to index) on the gripping hand, after contact."""
    P = co_of(low.data)
    out = {}
    for f, g in (("index", "middle"), ("middle", "ring"), ("ring", "pinky"), ("thumb", "index")):
        a_ = P[(W[:, [BI[f"{f}_0{k}.R"] for k in (2, 3)]].sum(axis=1) > 0.6)]
        b_ = P[(W[:, [BI[f"{g}_0{k}.R"] for k in (2, 3)]].sum(axis=1) > 0.6)]
        kd = KDTree(len(b_))
        for i, p in enumerate(b_):
            kd.insert(p, i)
        kd.balance()
        out[f"{f}-{g}"] = min(kd.find(Vector(p))[2] for p in a_) * 1000
    return out


TILT = (float(C.arg("--tilt-min", 40)), float(C.arg("--tilt-max", 72)))
# the barrel's angle off the knuckle line: the diagonal from the heel of the hand to the web of the thumb (steeper
# angles run the barrel through the index and middle fingers)
TILTS = tuple(float(x) for x in C.arg("--tilts", "46,50,54").split(","))


def barrel_at(theta, along, lateral, press=0.0015):
    """A barrel `theta` degrees off the knuckle line (toward the fingers on the thumb side), its centre `along` metres
    from the middle knuckle toward the wrist and `lateral` toward the thumb, pressed into the palm."""
    a = r_rad * math.cos(theta * D2R) + d_ax * math.sin(theta * D2R)
    a /= np.linalg.norm(a)
    mid = mcp["middle"] - d_ax * along + r_rad * lateral
    palm_idx = np.where((W[:, BI["hand.R"]] > 0.4) & ((CO - wrist) @ n_dor < 0) & (np.sign(CO[:, 0]) < 0))[0]
    out = -n_dor - a * (-n_dor @ a)
    out /= np.linalg.norm(out)

    def clearance(h):
        dist, on = barrel_dist(CO[palm_idx], a, mid + out * h)
        return dist[on].min() if on.any() else 1.0

    lo, hi = -0.02, 0.08
    for _ in range(40):
        m = 0.5 * (lo + hi)
        if clearance(m) < -press:
            lo = m
        else:
            hi = m
    return a, mid + out * hi


def main():
    best = None
    # a torch is held in the diagonal grip: the barrel from the heel of the hand to the web between thumb and index,
    # 35-55 degrees off the knuckle line, so the beam runs out ahead of the forearm (the 20-degree hammer grip
    # would point it across the body)
    for back, hyp_t, web in [(t, al, la) for t in TILTS for al in (0.005, 0.01, 0.015)
                             for la in (-0.015, -0.01, -0.005)]:
        if True:
            a, c = barrel_at(back, hyp_t, web)
            if a is None:
                continue
            ang = {f: close_finger(f, a, c) for f in FINGERS}
            gaps = {f: gaps_of(f, v, a, c) for f, v in ang.items()}
            sc = sum(abs(g) if g == g else 20.0 for gs in gaps.values() for g in gs)
            sc += sum(10.0 for v in ang.values() for t, L in zip(v, (95, 110, 85)) if t >= L - 0.5)
            tilt = math.degrees(math.acos(abs(float(a @ r_rad))))
            if not TILT[0] <= tilt <= TILT[1]:
                continue
            print(f"[fp_grip] back {back * 1000:.0f} web {web * 1000:.0f} hyp {hyp_t:.2f} tilt {tilt:.0f}: score {sc:.1f}  " + "  ".join(
                f"{f} {v[0]:.0f}/{v[1]:.0f}/{v[2]:.0f} ({'/'.join(f'{g:.0f}' for g in gaps[f])})" for f, v in ang.items()))
            if best is None or sc < best[0]:
                best = (sc, a, c, ang)
    _, a, c, ang = best
    for f, v in ang.items():
        if sum(v) < 30:          # stuck at the start (the relaxed finger already lies where the barrel goes): wrap it
            v[:] = [45.0, 70.0, 45.0]
    START.update({f: tuple(v) for f, v in ang.items()})
    ang = {f: refine_finger(f, ang[f], a, c) for f in FINGERS}
    print("[fp_grip] refined: " + "  ".join(
        f"{f} {v[0]:.0f}/{v[1]:.0f}/{v[2]:.0f} abd {v[3]:.0f} gaps {'/'.join(f'{g:.1f}' for g in gaps_of(f, v, a, c))}"
        for f, v in ang.items()))
    rot = {f: finger_rots(v) for f, v in ang.items()}
    sol = {f: (0.0, *v) for f, v in ang.items()}
    th = solve_thumb(a, c, rot)
    print(f"[fp_grip] thumb: cost {th[0]:.1f} CMC x {th[1]:.0f} z {th[2]:.0f}, MCP {th[3]:.0f}, IP {th[4]:.0f}")
    pose = {}
    for f, s in sol.items():
        for k in range(3):
            pose[f"{f}_0{k + 1}.R"] = (-s[k + 1], 0.0, (s[4] if k == 0 else 0.0))
    pose["thumb_01.R"] = (th[1], 0.0, th[2])
    pose["thumb_02.R"] = (-th[3], 0.0, 0.0)
    pose["thumb_03.R"] = (-th[4], 0.0, 0.0)
    for f, (m, p_, d_) in LEFT.items():
        for k, t in enumerate((m, p_, d_)):
            pose[f"{f}_0{k + 1}.L"] = (-t, 0.0, 0.0)
    pose["thumb_01.L"] = (10.0, 0.0, 0.0)          # a little away from the index (no pinch)
    pose["thumb_02.L"] = (-3.0, 0.0, 0.0)          # the thumb lies relaxed beside the index, not against it
    pose["thumb_03.L"] = (-5.0, 0.0, 0.0)
    for n, e in pose.items():
        pb = rig.pose.bones[n]
        pb.rotation_mode = "XYZ"
        pb.rotation_euler = tuple(x * D2R for x in e)
    bpy.context.view_layer.update()
    # the wrists too: the right bent toward the little finger and cocked back (how a torch is held level), the left
    # loosely flexed. Baked into the rest pose, the sleeves are then built round the bent wrist and the clips barely
    # turn it (fp_arms.py reads the same angles from scene["fp_grip"]["wrist"])
    for side, (dev, ext) in WRIST.items():
        pb = rig.pose.bones[f"hand.{side}"]
        H0 = pb.matrix.copy()
        F = (rig.pose.bones[f"forearm.{side}"].tail - rig.pose.bones[f"forearm.{side}"].head).normalized()
        Q = (H0.to_3x3() @ wrist_local(side, dev, ext)).normalized().rotation_difference(F)
        pb.matrix = Matrix.Translation(H0.translation) @ (Q.to_matrix() @ H0.to_3x3()).to_4x4()
        bpy.context.view_layer.update()
        if side == "R":                      # the barrel turns with the hand
            piv = np.array(H0.translation)
            Qm = np.array(Q.to_matrix())
            a = Qm @ a
            c = piv + Qm @ (c - piv)
        print(f"[fp_grip] wrist {side}: deviation {dev:.0f}, extension {ext:.0f} deg baked into the rest pose")
    # the bake keeps an A-pose copy (same topology) so the level-3 sculpt still lines up with it
    ap = low.copy()
    ap.data = low.data.copy()
    ap.name = ap.data.name = "FP_low_apose"
    ap.modifiers.clear()
    ap.parent = None
    bpy.context.scene.collection.objects.link(ap)
    apply_pose_as_rest()
    pushed = flatten_contacts(a, c)
    up = socket_up(a, c)
    add_socket(a, c, up)
    clear = finger_clearance()
    print(f"[fp_grip] contact: {pushed} skin vertices pressed onto the barrel; closest neighbouring fingers "
          + ", ".join(f"{k} {v:.1f} mm" for k, v in clear.items()))
    bpy.context.scene["fp_grip"] = json.dumps({"pose": pose, "axis": list(a), "centre": list(c), "up": list(up),
                                               "wrist": WRIST})
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
    print(f"[fp_grip] -> {OUT}")


main()
