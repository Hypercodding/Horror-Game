"""Motion capture (CMU, cmu_amc.py) onto the Warden rig: retarget, foot cleanup, in-place cycles, loops. numpy only.

Runs inside Blender (mocap.py, which ships the clips) and outside it (tools/.venv, for previews), on a `Rig` built
from the armature's rest data. The method:

  1. FK of the trial (cmu_amc.Motion), light smoothing, the whole take turned about the vertical so the walk (or, for
     a standing take, the pelvis) faces the Warden's forward (-Y).
  2. Rotations: every mapped Warden bone takes the global rotation of its CMU bone, applied to the Warden bone
     after the smallest rotation that lays its rest direction along the CMU rest direction (the database's rest pose
     is a T-pose; the Warden's an A-pose): W = S(t) A R_rest. Bone lengths stay the Warden's.
  3. Pelvis: the hip-joint midpoint follows the CMU one scaled by the leg-length ratio; the take is lowered or
     raised so the planted feet stand on the floor.
  4. Feet: contacts are found from height and speed; while a foot is planted its ball (or heel) is pinned to one
     spot on the floor and the leg is solved with a two-bone IK (knee plane kept); the pin eases out over the swing.
  5. The torch arm: most takes have a free right arm, so it is replaced by the Warden's own torch carry (from the
     hand-keyed clip of the same gait) plus a scaled-down share of the captured arm swing, and the wrist re-aims the
     beam along the body's heading. Takes where the subject holds a torch keep the captured arm.
  6. Cycles: the window between two left-foot plants k strides apart is resampled to whole frames at 30 fps, the
     travel (a constant velocity, measured) is removed so the clip plays in place, and the small pose difference
     between the ends is spread over the clip so it loops. Standing takes loop through the best-matching pair of
     poses. One-shots (turns, starts, stops) keep their pelvis yaw and travel as a separate profile (meta) for the
     game to apply.
"""
from __future__ import annotations

import math

import numpy as np

import cmu_amc as A

FPS = 30
I3 = np.eye(3)

# Warden bone <- CMU bone (global rotation). Bones not listed keep a constant local pose (fingers, toes' children...).
MAP = {
    "hips": "root", "spine": "lowerback", "chest": "thorax", "neck": "lowerneck", "head": "head",
    "clavicle.L": "lclavicle", "upper_arm.L": "lhumerus", "forearm.L": "lwrist", "hand.L": "lhand",
    "clavicle.R": "rclavicle", "upper_arm.R": "rhumerus", "forearm.R": "rwrist", "hand.R": "rhand",
    "thigh.L": "lfemur", "shin.L": "ltibia", "foot.L": "lfoot", "toe.L": "ltoes",
    "thigh.R": "rfemur", "shin.R": "rtibia", "foot.R": "rfoot", "toe.R": "rtoes",
}
# Bones whose rest pose means the same in both skeletons (upright trunk and head, feet flat on the floor): the CMU
# rest directions of these follow the subject's own build (a head carried forward, a foot's slope), so they map
# rotation for rotation. The clavicles too: CMU's calibration lays them along a T-pose's raised shoulder line, and
# aligning to it lifted every captured shoulder ~7 cm (owner 2026-10-16: "every character's right shoulder is down"). The limbs differ (T-pose vs A-pose) and are first laid along the CMU rest direction.
UPRIGHT = ("hips", "spine", "chest", "neck", "head", "foot.L", "toe.L", "foot.R", "toe.R", "clavicle.L", "clavicle.R")
TORCH_ARM = ("upper_arm.R", "forearm.R", "hand.R")       # the clavicle stays the captured one: shoulders level
GRIP = ("fingers.R", "fingertips.R", "thumb.R", "thumb_tip.R")
LEFT_HAND = ("fingers.L", "fingertips.L", "thumb.L", "thumb_tip.L")


# ---------------------------------------------------------------- rotations
def q_from_m(R):
    """3x3 -> quaternion (w, x, y, z)."""
    t = np.trace(R)
    if t > 0:
        s = math.sqrt(t + 1.0) * 2
        q = [0.25 * s, (R[2, 1] - R[1, 2]) / s, (R[0, 2] - R[2, 0]) / s, (R[1, 0] - R[0, 1]) / s]
    elif R[0, 0] > R[1, 1] and R[0, 0] > R[2, 2]:
        s = math.sqrt(1.0 + R[0, 0] - R[1, 1] - R[2, 2]) * 2
        q = [(R[2, 1] - R[1, 2]) / s, 0.25 * s, (R[0, 1] + R[1, 0]) / s, (R[0, 2] + R[2, 0]) / s]
    elif R[1, 1] > R[2, 2]:
        s = math.sqrt(1.0 + R[1, 1] - R[0, 0] - R[2, 2]) * 2
        q = [(R[0, 2] - R[2, 0]) / s, (R[0, 1] + R[1, 0]) / s, 0.25 * s, (R[1, 2] + R[2, 1]) / s]
    else:
        s = math.sqrt(1.0 + R[2, 2] - R[0, 0] - R[1, 1]) * 2
        q = [(R[1, 0] - R[0, 1]) / s, (R[0, 2] + R[2, 0]) / s, (R[1, 2] + R[2, 1]) / s, 0.25 * s]
    q = np.array(q)
    return q / np.linalg.norm(q)


def m_from_q(q):
    w, x, y, z = q / np.linalg.norm(q)
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def qs_from_ms(Rs):
    return np.array([q_from_m(R) for R in Rs])


def ms_from_qs(qs):
    return np.array([m_from_q(q) for q in qs])


def continuous(qs):
    """Flip quaternions onto one hemisphere along the series (q and -q are the same rotation)."""
    qs = qs.copy()
    for i in range(1, len(qs)):
        if np.dot(qs[i], qs[i - 1]) < 0:
            qs[i] = -qs[i]
    return qs


def slerp(a, b, t):
    d = float(np.dot(a, b))
    if d < 0:
        b, d = -b, -d
    if d > 0.9995:
        r = a + (b - a) * t
        return r / np.linalg.norm(r)
    th = math.acos(min(1.0, d))
    s = math.sin(th)
    return (math.sin((1 - t) * th) * a + math.sin(t * th) * b) / s


def axis_angle(axis, ang):
    axis = np.asarray(axis, float)
    n = np.linalg.norm(axis)
    if n < 1e-12 or abs(ang) < 1e-12:
        return I3.copy()
    x, y, z = axis / n
    c, s = math.cos(ang), math.sin(ang)
    C = 1 - c
    return np.array([[c + x * x * C, x * y * C - z * s, x * z * C + y * s],
                     [y * x * C + z * s, c + y * y * C, y * z * C - x * s],
                     [z * x * C - y * s, z * y * C + x * s, c + z * z * C]])


def align(a, b):
    """Smallest rotation taking direction a onto direction b."""
    a = a / np.linalg.norm(a)
    b = b / np.linalg.norm(b)
    v = np.cross(a, b)
    c = float(np.dot(a, b))
    if c < -0.999999:
        perp = np.cross(a, [1, 0, 0]) if abs(a[0]) < 0.9 else np.cross(a, [0, 1, 0])
        return axis_angle(perp, math.pi)
    return axis_angle(v, math.atan2(np.linalg.norm(v), c))


def rot_angle(R):
    return math.acos(max(-1.0, min(1.0, (np.trace(R) - 1) / 2)))


def scale_rot(R, f):
    """The same rotation axis, f times the angle."""
    q = q_from_m(R)
    if q[0] < 0:
        q = -q
    ang = 2 * math.acos(min(1.0, q[0]))
    if ang < 1e-9:
        return I3.copy()
    return axis_angle(q[1:], ang * f)


def rz(deg):
    return axis_angle([0, 0, 1], math.radians(deg))


def mean_rot(Rs):
    qs = continuous(qs_from_ms(Rs))
    m = qs.mean(axis=0)
    return m_from_q(m / np.linalg.norm(m))


def gauss_smooth(x, sigma):
    """Gaussian low-pass along axis 0 (edges held)."""
    if sigma <= 0:
        return x
    r = int(math.ceil(3 * sigma))
    k = np.exp(-0.5 * (np.arange(-r, r + 1) / sigma) ** 2)
    k /= k.sum()
    pad = np.concatenate([np.repeat(x[:1], r, 0), x, np.repeat(x[-1:], r, 0)], 0)
    out = np.empty_like(x)
    flat = pad.reshape(len(pad), -1)
    o = out.reshape(len(x), -1)
    for j in range(flat.shape[1]):
        o[:, j] = np.convolve(flat[:, j], k, "valid")
    return out


def smooth_rots(Rs, sigma):
    qs = continuous(qs_from_ms(Rs))
    qs = gauss_smooth(qs, sigma)
    return ms_from_qs(qs)


# ---------------------------------------------------------------- the Warden rig
class Rig:
    """Rest data of the armature (armature space == world: the rig object has an identity transform)."""

    def __init__(self, bones: dict, idle_basis: dict, clips: dict | None = None):
        self.parent = {n: b["parent"] for n, b in bones.items()}
        self.M = {n: np.array(b["matrix_local"]) for n, b in bones.items()}
        self.Q = {n: m[:3, :3] for n, m in self.M.items()}
        self.head = {n: m[:3, 3] for n, m in self.M.items()}
        self.length = {n: b["length"] for n, b in bones.items()}
        self.mode = {n: b["mode"] for n, b in bones.items()}
        self.order = []
        left = list(bones)
        while left:
            for n in list(left):
                if self.parent[n] is None or self.parent[n] in self.order:
                    self.order.append(n)
                    left.remove(n)
        # constant local poses (fingers, grip): from the hand-keyed idle's first frame
        self.idle = {n: m_from_q(np.array(v["q"])) for n, v in idle_basis.items()}
        self.clips = clips or {}
        self.rel = {}
        for n in self.order:
            p = self.parent[n]
            self.rel[n] = self.Q[n] if p is None else self.Q[p].T @ self.Q[n]          # rest rotation in the parent
        self.off = {n: (self.head[n] if self.parent[n] is None else self.Q[self.parent[n]].T @ (self.head[n] - self.head[self.parent[n]])) for n in self.order}
        self.l_thigh = np.linalg.norm(self.head["shin.L"] - self.head["thigh.L"])
        self.l_shin = np.linalg.norm(self.head["foot.L"] - self.head["shin.L"])
        self.ground_ball = float(self.head["toe.L"][2])
        self.ground_ankle = float(self.head["foot.L"][2])
        # the ball and the toe tip in the foot's frame

    def clip_mean_local(self, clip: str, bone: str):
        fr = self.clips[clip]
        return mean_rot(np.array([m_from_q(np.array(f[bone][:4])) for f in fr]))

    def world(self, local: dict, hips_loc):
        """FK: local rotations {bone: (N,3,3)} and the hips' location (N,3) -> world rotations and head positions."""
        n = len(hips_loc)
        W, H = {}, {}
        for b in self.order:
            p = self.parent[b]
            L = local[b]
            if p is None:
                W[b] = np.einsum("ij,njk->nik", self.rel[b], L)
                H[b] = np.repeat(self.head[b][None], n, 0)
            else:
                W[b] = np.einsum("nij,jk,nkl->nil", W[p], self.rel[b], L)
                if b == "hips":
                    H[b] = H[p] + np.einsum("nij,j->ni", W[p], self.off[b]) + np.einsum("nij,nj->ni", np.einsum("nij,jk->nik", W[p], self.rel[b]), hips_loc)
                else:
                    H[b] = H[p] + np.einsum("nij,j->ni", W[p], self.off[b])
        return W, H

    def local_from_world(self, W: dict):
        L = {}
        for b in self.order:
            p = self.parent[b]
            if p is None:
                L[b] = np.einsum("ji,njk->nik", self.rel[b], W[b])
            else:
                L[b] = np.einsum("ji,nkj,nkl->nil", self.rel[b], W[p], W[b])
        return L


# ---------------------------------------------------------------- source preparation
def mirror_motion(m: A.Motion):
    """Left <-> right: x mirrored, the l*/r* bones swapped (for the other-side turn)."""
    Mx = np.diag([-1.0, 1.0, 1.0])
    sw = lambda b: ("r" + b[1:]) if b.startswith("l") and ("r" + b[1:]) in m.rot else (("l" + b[1:]) if b.startswith("r") and ("l" + b[1:]) in m.rot else b)
    rot = {b: np.einsum("ij,njk,kl->nil", Mx, m.rot[sw(b)], Mx) for b in m.rot}
    pos = {b: m.pos[sw(b)] * np.array([-1, 1, 1]) for b in m.pos}
    m.rot, m.pos = rot, pos
    m.root_rot = np.einsum("ij,njk,kl->nil", Mx, m.root_rot, Mx)
    m.root_pos = m.root_pos * np.array([-1, 1, 1])
    m.dir_mirror = True
    return m


def src_dir(m: A.Motion, bone: str):
    d = A.P @ m.skel.bones[bone]["direction"]
    if getattr(m, "dir_mirror", False):
        other = ("r" + bone[1:]) if bone.startswith("l") else ("l" + bone[1:]) if bone.startswith("r") else bone
        if other in m.skel.bones:
            d = A.P @ m.skel.bones[other]["direction"]
        d = d * np.array([-1, 1, 1])
    return d / np.linalg.norm(d)


def heading_of(R):
    """Yaw (deg) of the forward (-Y at rest) of a rotation; 0 = facing -Y, + = turned toward +X (his left)."""
    f = R @ np.array([0, -1.0, 0])
    return math.degrees(math.atan2(f[0], -f[1]))


# ---------------------------------------------------------------- retarget
def retarget(rig: Rig, m: A.Motion, f0: int, f1: int, yaw_fix: float, smooth_s: float = 0.012):
    """Frames [f0, f1) of the source (its own rate) onto the rig. Returns world rotations, hips location, positions."""
    sl = slice(f0, f1)
    n = f1 - f0
    Rz = rz(yaw_fix)
    sig = smooth_s * m.fps
    S = {b: smooth_rots(np.einsum("ij,njk->nik", Rz, m.rot[b][sl]), sig) for b in m.rot}
    S["root"] = smooth_rots(np.einsum("ij,njk->nik", Rz, m.root_rot[sl]), sig)
    # hip joints: lhipjoint/rhipjoint end points
    hipmid = 0.5 * (m.pos["lhipjoint"][sl] + m.pos["rhipjoint"][sl])
    hipmid = gauss_smooth(np.einsum("ij,nj->ni", Rz, hipmid), sig)
    k = (rig.l_thigh + rig.l_shin) / (m.skel.bones["lfemur"]["length"] + m.skel.bones["ltibia"]["length"])
    W = {}
    for b in rig.order:
        p = rig.parent[b]
        if b in MAP:
            src = MAP[b]
            if b in UPRIGHT:
                Al = I3
            else:
                Al = align(rig.Q[b][:, 1], src_dir(m, src))
            W[b] = np.einsum("nij,jk->nik", S[src], Al @ rig.Q[b])
        elif p is None:
            W[b] = np.repeat(rig.Q[b][None], n, 0)
        else:
            W[b] = np.einsum("nij,jk->nik", W[p], rig.rel[b] @ rig.idle[b])
    # the hips' head from the hip-joint midpoint
    rest_mid = 0.5 * (rig.head["thigh.L"] + rig.head["thigh.R"])
    tgt_mid = hipmid * k
    # W_hips maps the hips' rest frame; the midpoint's offset from the hips head is fixed in that frame
    off = rig.Q["hips"].T @ (rest_mid - rig.head["hips"])
    hips_head = tgt_mid - np.einsum("nij,j->ni", W["hips"], off)
    return dict(W=W, hips_head=hips_head, k=k, n=n, S=S)


def hips_loc_from_head(rig: Rig, hips_head):
    """The hips' pose-location (in its rest frame) that puts its head at `hips_head` (root bone unposed)."""
    return np.einsum("ji,nj->ni", rig.Q["hips"], hips_head - rig.head["hips"])


def fk_all(rig: Rig, W: dict, hips_head):
    L = rig.local_from_world(W)
    W2, H = rig.world(L, hips_loc_from_head(rig, hips_head))
    return L, W2, H


def ball_pos(rig, W, H, s):
    """The ball of the foot (the toe bone's head) from the foot's world rotation and the ankle."""
    off = rig.Q[f"foot.{s}"].T @ (rig.head[f"toe.{s}"] - rig.head[f"foot.{s}"])
    return H[f"foot.{s}"] + np.einsum("nij,j->ni", W[f"foot.{s}"], off)


def runs(mask):
    """[(a, b)) intervals where mask is true."""
    out, i, n = [], 0, len(mask)
    while i < n:
        if mask[i]:
            j = i
            while j < n and mask[j]:
                j += 1
            out.append((i, j))
            i = j
        else:
            i += 1
    return out


def clean_mask(mask, min_on, min_off):
    m = mask.copy()
    for a, b in runs(~m):                       # close short gaps
        if b - a < min_off and a > 0 and b < len(m):
            m[a:b] = True
    for a, b in runs(m):                        # drop blips
        if b - a < min_on:
            m[a:b] = False
    return m


def ground_offset(rig, W, H):
    """Vertical shift that stands the planted feet on the floor (median over the lowest foot point per frame)."""
    lows = []
    for s in "LR":
        ball = ball_pos(rig, W, H, s)
        lows.append(np.minimum(ball[:, 2] - rig.ground_ball, H[f"foot.{s}"][:, 2] - rig.ground_ankle))
    low = np.minimum(lows[0], lows[1])
    return -float(np.percentile(low, 20))


def two_bone_ik(rig, W, H, s, target):
    """Thigh and shin of side s so the ankle reaches `target` (N,3); the knee keeps its plane; foot world rotation kept."""
    th, sh = f"thigh.{s}", f"shin.{s}"
    Hh, K, Ak = H[th], H[sh], H[f"foot.{s}"]
    l1, l2 = rig.l_thigh, rig.l_shin
    for i in range(len(target)):
        a = target[i] - Hh[i]
        d = np.linalg.norm(a)
        d = min(max(d, abs(l1 - l2) + 1e-3), l1 + l2 - 1e-4)
        an = a / np.linalg.norm(a)
        n = np.cross(K[i] - Hh[i], Ak[i] - Hh[i])
        if np.linalg.norm(n) < 1e-6:
            n = np.cross(an, W[th][i][:, 2])
        n /= np.linalg.norm(n)
        ca = (l1 * l1 + d * d - l2 * l2) / (2 * l1 * d)
        ang = math.acos(max(-1.0, min(1.0, ca)))
        cands = [Hh[i] + l1 * (axis_angle(n, sg * ang) @ an) for sg in (1, -1)]
        Kn = min(cands, key=lambda c: np.linalg.norm(c - K[i]))
        R1 = align(K[i] - Hh[i], Kn - Hh[i])
        Wt = R1 @ W[th][i]
        Ws = R1 @ W[sh][i]
        An = Kn + (Ws @ rig.Q[sh].T @ (rig.head[f"foot.{s}"] - rig.head[sh]))
        R2 = align(An - Kn, Hh[i] + an * d - Kn)
        W[th][i] = Wt
        W[sh][i] = R2 @ Ws


def plant_feet(rig, W, hips_head, fps, speed_thr=0.3, height_thr=0.035, before_ik=None):
    """Pin planted feet to the floor (world space, before the travel is removed). The ankle targets are found on the
    pose as captured; `before_ik(W, hips_head)` may then change the body (a crouch) before the legs are solved onto
    them. Returns contact masks."""
    L, W2, H = fk_all(rig, W, hips_head)
    contacts, targets = {}, {}
    for s in "LR":
        ball = ball_pos(rig, W2, H, s)
        ank = H[f"foot.{s}"]
        vb = np.r_[0, np.linalg.norm(np.diff(ball[:, :2], axis=0), axis=1)] * fps
        va = np.r_[0, np.linalg.norm(np.diff(ank[:, :2], axis=0), axis=1)] * fps
        cb = clean_mask((ball[:, 2] < rig.ground_ball + height_thr) & (vb < speed_thr), int(0.06 * fps), int(0.06 * fps))
        ch = clean_mask((ank[:, 2] < rig.ground_ankle + height_thr) & (va < speed_thr), int(0.06 * fps), int(0.06 * fps))
        c = cb | ch
        contacts[s] = c
        corr = np.full((len(ball), 3), np.nan)
        for a, b in runs(c):
            seg_b = cb[a:b]
            if seg_b.any():
                anchor = np.median(ball[a:b][seg_b], axis=0)
                anchor[2] = rig.ground_ball
                for i in range(a, b):
                    if cb[i]:
                        corr[i] = anchor - ball[i]
                    else:                                    # heel down, ball not yet / no longer: heel to the floor
                        corr[i] = np.array([anchor[0] - ball[i][0], anchor[1] - ball[i][1], max(0.0, rig.ground_ankle - ank[i][2])])
                        corr[i][:2] *= 0.6
            else:
                anchor = np.median(ank[a:b], axis=0)
                for i in range(a, b):
                    corr[i] = np.array([anchor[0] - ank[i][0], anchor[1] - ank[i][1], rig.ground_ankle - ank[i][2]])
        # swing: ease the correction between the neighbouring plants
        idx = np.arange(len(corr))
        ok = ~np.isnan(corr[:, 0])
        if ok.any():
            for j in range(3):
                corr[:, j] = np.interp(idx, idx[ok], corr[ok, j])
        else:
            corr[:] = 0
        corr = gauss_smooth(corr, 0.02 * fps)
        target = ank + corr
        # never through the floor
        lift = np.maximum(0.0, rig.ground_ankle - 0.004 - target[:, 2])
        target[:, 2] += lift
        targets[s] = target
    if before_ik is not None:
        before_ik(W, hips_head)
    _, W2, H = fk_all(rig, W, hips_head)
    for s in "LR":
        two_bone_ik(rig, W, H, s, targets[s])
    return contacts


def descendants(rig, bone):
    out, todo = [], [bone]
    while todo:
        b = todo.pop()
        out.append(b)
        todo.extend(c for c, p in rig.parent.items() if p == b)
    return out


def crouch(rig, drop, lean):
    """A crouch made from a standing take: the pelvis `drop` metres lower and tipped forward, the trunk leaning
    `lean` degrees (a third in the pelvis and spine, the rest in the chest), arms and head carried with it; the legs
    are then solved back onto the captured footfalls (plant_feet), so the steps stay the captured ones."""
    def apply(W, hh):
        n = len(hh)
        upper = descendants(rig, "spine")
        chest_up = descendants(rig, "chest")
        for i in range(n):
            lat = W["hips"][i] @ (rig.Q["hips"].T @ np.array([1.0, 0, 0]))
            R1 = axis_angle(lat, math.radians(lean * 0.33))
            R2 = axis_angle(lat, math.radians(lean * 0.67))
            W["hips"][i] = axis_angle(lat, math.radians(lean * 0.15)) @ W["hips"][i]
            for b in upper:
                W[b][i] = R1 @ W[b][i]
            for b in chest_up:
                W[b][i] = R2 @ W[b][i]
        hh[:, 2] -= drop
    return apply


# ---------------------------------------------------------------- the torch arm
# The torch arm of a healthy person carrying a torch (owner 2026-10-16): the upper arm hangs relaxed by the side, a
# little forward and out; the elbow is bent ~75 deg with the forearm forward and slightly in; the beam goes ahead and
# down. Directions in the chest's rest frame (+X his left, -Y forward, +Z up). Running: the elbow bends to ~90.
CARRY_POSE = {"walk": ((-0.10, -0.12, -1.0), (0.20, -1.0, -0.20)),
              "run": ((-0.10, 0.02, -1.0), (0.22, -1.0, 0.05))}


def _unit(v):
    v = np.asarray(v, float)
    return v / np.linalg.norm(v)


def torch_carry(rig, W, carry_clip, swing, srcS, m, pose="walk"):
    """Replace the right arm with a torch carry: the grip and the arm's twist from the hand-keyed clip, the upper arm
    and forearm laid along CARRY_POSE in the chest's frame (so the trunk carries them), plus `swing` x the captured
    arm's swing about its mean, so the torch is held, not swung like a free arm. The clavicle stays the captured one,
    so the shoulders stay level."""
    n = len(W["hips"])
    Lc = {b: rig.clip_mean_local(carry_clip, b) for b in TORCH_ARM + GRIP}
    rel = np.einsum("nji,njk->nik", srcS["rclavicle"], srcS["rhumerus"])
    relm = mean_rot(rel)
    F = rig.Q["clavicle.R"]                                            # source clavicle frame -> its local (no offset)
    ua_rest, fa_rest = (_unit(v) for v in CARRY_POSE[pose])
    for i in range(n):
        Wcl = W["clavicle.R"][i]
        # the carry without swing, then the smallest turns that lay it along the pose
        Wua0 = Wcl @ rig.rel["upper_arm.R"] @ Lc["upper_arm.R"]
        Cw = W["chest"][i] @ rig.Q["chest"].T
        R1 = align(Wua0[:, 1], Cw @ ua_rest)
        Wua0 = R1 @ Wua0
        Wfa0 = Wua0 @ rig.rel["forearm.R"] @ Lc["forearm.R"]
        R2 = align(Wfa0[:, 1], Cw @ fa_rest)
        R2u = Wua0.T @ R2 @ Wua0                                       # the elbow's bend, in the upper arm's frame
        Lua = Lc["upper_arm.R"]
        if swing > 0:
            D = scale_rot(rel[i] @ relm.T, swing)
            Dl = F.T @ D @ F
            Lua = rig.rel["upper_arm.R"].T @ Dl @ rig.rel["upper_arm.R"] @ Lua
        Wua = R1 @ (Wcl @ rig.rel["upper_arm.R"] @ Lua)
        W["upper_arm.R"][i] = Wua
        Wfa = (Wua @ R2u @ Wua.T) @ (Wua @ rig.rel["forearm.R"] @ Lc["forearm.R"])
        W["forearm.R"][i] = Wfa
        W["hand.R"][i] = Wfa @ rig.rel["hand.R"] @ Lc["hand.R"]
        for b in GRIP:
            W[b][i] = W[rig.parent[b]][i] @ rig.rel[b] @ Lc[b]


def aim_torch(rig, W, H, pitch_deg, strength, yaw_follow=None, max_deg=40.0):
    """Turn the right hand (wrist) so the beam points along the body's heading, pitched down; optionally following
    the head's yaw. `strength` 0..1 of the correction."""
    n = len(W["hips"])
    sock_rel = rig.rel["torch_socket.R"]
    for i in range(n):
        fwd = W["hips"][i] @ (rig.Q["hips"].T @ np.array([0, -1.0, 0]))
        if yaw_follow is not None:
            hf = W["head"][i] @ (rig.Q["head"].T @ np.array([0, -1.0, 0]))
            fwd = (1 - yaw_follow) * fwd + yaw_follow * hf
        fwd[2] = 0
        fwd /= max(1e-6, np.linalg.norm(fwd))
        p = math.radians(pitch_deg)
        want = np.array([fwd[0] * math.cos(p), fwd[1] * math.cos(p), -math.sin(p)])
        Ws = W["hand.R"][i] @ sock_rel
        beam = Ws[:, 2]
        R = align(beam, want)
        ang = rot_angle(R)
        f = strength * min(1.0, math.radians(max_deg) / max(ang, 1e-6))
        W["hand.R"][i] = scale_rot(R, f) @ W["hand.R"][i]


def trunk_level(rig, W, keep=0.0):
    """Shoulders level: a take's standing sideways lean of the trunk (the subject's habit, read on a Warden as a
    dropped shoulder) is taken out, the sway about it kept. The roll about the body's forward axis is corrected 40 %
    in the spine and 60 % in the chest; arms and head go with the chest."""
    n = len(W["chest"])
    lat = np.einsum("nij,j->ni", W["chest"], rig.Q["chest"].T @ np.array([1.0, 0, 0]))
    roll = np.degrees(np.arcsin(np.clip(lat[:, 2], -1, 1)))          # + : his left shoulder higher
    c = -(float(roll.mean()) - keep)
    if abs(c) < 0.2:
        return 0.0
    upper = descendants(rig, "spine")
    chest_up = descendants(rig, "chest")
    for i in range(n):
        f = W["hips"][i] @ (rig.Q["hips"].T @ np.array([0, -1.0, 0]))
        f[2] = 0
        f /= max(1e-6, np.linalg.norm(f))
        Rt = axis_angle(f, math.radians(c))
        if (Rt @ lat[i])[2] - lat[i][2] > 0 and c < 0 or (Rt @ lat[i])[2] - lat[i][2] < 0 and c > 0:
            f = -f                                                   # the sense that moves the roll the right way
        R1, R2 = axis_angle(f, math.radians(0.4 * c)), axis_angle(f, math.radians(0.6 * c))
        for b in upper:
            W[b][i] = R1 @ W[b][i]
        for b in chest_up:
            W[b][i] = R2 @ W[b][i]
    return c


def head_tilt(rig, W):
    """Forward tilt (deg) of the head bone from the vertical, toward the pelvis' forward, per frame."""
    d = W["head"][:, :, 1]
    f = np.einsum("nij,j->ni", W["hips"], rig.Q["hips"].T @ np.array([0, -1.0, 0]))
    return np.degrees(np.arctan2((d * f).sum(1), d[:, 2]))


def head_level(rig, W, want):
    """The CMU calibration pose holds the head back and some subjects carry it low: bring the take's mean head tilt
    to `want` degrees (the movement about it is kept), 40 % in the neck, the rest in the head."""
    if want is None:
        return
    c = math.radians(want - float(head_tilt(rig, W).mean()))
    for i in range(len(W["head"])):
        lat = W["chest"][i] @ (rig.Q["chest"].T @ np.array([1.0, 0, 0]))
        W["neck"][i] = axis_angle(lat, 0.4 * c) @ W["neck"][i]
        W["head"][i] = axis_angle(lat, c) @ W["head"][i]


# ---------------------------------------------------------------- resampling, loops
def resample_locals(L, hips_loc, t_src, t_out):
    """Local rotations (slerp) and hips location (linear) at times t_out (source frame times t_src)."""
    out = {}
    for b, Rs in L.items():
        qs = continuous(qs_from_ms(Rs))
        o = []
        for t in t_out:
            j = int(np.clip(np.searchsorted(t_src, t) - 1, 0, len(t_src) - 2))
            u = (t - t_src[j]) / (t_src[j + 1] - t_src[j])
            o.append(slerp(qs[j], qs[j + 1], float(np.clip(u, 0, 1))))
        out[b] = continuous(np.array(o))
    hl = np.stack([np.interp(t_out, t_src, hips_loc[:, j]) for j in range(3)], 1)
    return out, hl


def close_loop(Q, hl, keep_xy_drift=False):
    """Spread the difference between the last and first frame over the clip so it loops (last frame == first)."""
    n = len(hl) - 1
    for b, qs in Q.items():
        d = qs[0]
        e = qs[-1]
        # correction c with c * e = d  ->  c = d e^-1, applied progressively
        c = q_mul(d, q_conj(e))
        if c[0] < 0:
            c = -c
        for i in range(n + 1):
            ci = slerp(np.array([1.0, 0, 0, 0]), c, i / n)
            qs[i] = q_mul(ci, qs[i])
        Q[b] = continuous(qs)
    diff = hl[-1] - hl[0]
    hl = hl - np.outer(np.arange(n + 1) / n, diff)
    return Q, hl


def q_mul(a, b):
    w1, x1, y1, z1 = a
    w2, x2, y2, z2 = b
    return np.array([w1 * w2 - x1 * x2 - y1 * y2 - z1 * z2, w1 * x2 + x1 * w2 + y1 * z2 - z1 * y2,
                     w1 * y2 - x1 * z2 + y1 * w2 + z1 * x2, w1 * z2 + x1 * y2 - y1 * x2 + z1 * w2])


def q_conj(q):
    return np.array([q[0], -q[1], -q[2], -q[3]])


def pose_distance(L, i, j, bones=("hips", "spine", "chest", "neck", "head", "thigh.L", "shin.L", "foot.L", "thigh.R",
                                    "shin.R", "foot.R", "upper_arm.L", "forearm.L")):
    return sum(rot_angle(L[b][i].T @ L[b][j]) for b in bones)


# ---------------------------------------------------------------- one clip, end to end
def polar_to_forward(v):
    """Yaw (deg, about +Z) that turns the horizontal direction v onto -Y."""
    return -90.0 - math.degrees(math.atan2(v[1], v[0]))


def build_clip(rig: Rig, spec: dict, m: A.Motion):
    """spec: name, kind (cycle | idle | oneshot), t0/t1 (s, the source window), strides (cycle), loop_s (idle),
    arm ('carry', clip, swing) or ('mocap',), aim (pitch deg, strength, head-yaw follow)."""
    fps = m.fps
    f0, f1 = int(spec["t0"] * fps), min(m.n, int(spec["t1"] * fps))
    kind = spec["kind"]
    # face the Warden's forward
    if kind == "cycle":
        d = m.root_pos[f1 - 1] - m.root_pos[f0]
        yaw = polar_to_forward(d)
    else:
        fw = np.mean([m.root_rot[i] @ np.array([0, -1.0, 0]) for i in range(f0, min(f1, f0 + int(0.5 * fps)))], 0)
        yaw = polar_to_forward(fw)
    yaw += spec.get("yaw", 0.0)
    r = retarget(rig, m, f0, f1, yaw)
    W, hh, n = r["W"], r["hips_head"], r["n"]
    arm = spec.get("arm", ("carry", "Warden_Idle", 0.0))
    if arm[0] == "carry":
        torch_carry(rig, W, arm[1], arm[2], r["S"], m, spec.get("carry", "walk"))
    trunk_level(rig, W)
    _, W2, H = fk_all(rig, W, hh)
    hh[:, 2] += ground_offset(rig, W2, H)
    cr = spec.get("crouch")
    contacts = plant_feet(rig, W, hh, fps, before_ik=crouch(rig, *cr) if cr else None, **spec.get("plant", {}))
    head_level(rig, W, spec.get("head_tilt", 4.0))
    _, W2, H = fk_all(rig, W, hh)
    pitch, strength, follow = spec.get("aim", (12.0, 0.75, None))
    if strength > 0:
        # the carry pose sets the hand's place; the wrist puts the beam ahead and down (fully: a torch held at
        # the belly points where its holder walks)
        aim_torch(rig, W, H, pitch, 1.0 if arm[0] == "carry" else strength, follow, max_deg=90.0)
    t_src = np.arange(n) / fps
    meta = {"source": spec["trial"], "source_fps": fps, "source_window_s": [round(spec["t0"], 3), round(spec["t1"], 3)],
            "mirrored": bool(spec.get("mirror", False))}
    if kind == "cycle":
        k = spec.get("strides", 2)
        on = [a for a, b in runs(contacts["L"]) if a > 0]
        if len(on) < k + 1:                          # a short take: stride from the right foot's plants instead
            on = [a for a, b in runs(contacts["R"]) if a > 0]
        if len(on) < k + 1:
            raise RuntimeError(f"{spec['name']}: only {len(on)} left plants in the window")
        i0 = spec.get("first_plant", 0)
        ta, tb = t_src[on[i0]], t_src[on[i0 + k]]
    elif kind == "idle":
        L0 = rig.local_from_world(W)
        want = int(spec["loop_s"] * fps)
        best = None
        step = max(1, int(fps / 30))
        for i in range(0, n - want - int(0.6 * fps), step * 2):
            for j in range(i + want - int(0.6 * fps), min(n, i + want + int(0.6 * fps)), step):
                dpos = np.linalg.norm(hh[j] - hh[i])
                dd = pose_distance(L0, i, j) + 4.0 * dpos
                if best is None or dd < best[0]:
                    best = (dd, i, j)
        ta, tb = t_src[best[1]], t_src[best[2]]
        meta["loop_mismatch"] = round(best[0], 3)
    else:
        ta, tb = t_src[0], t_src[-1]
    N = max(2, int(round((tb - ta) * FPS)))
    t_out = np.linspace(ta, tb, N + 1)
    # travel and (one-shots) yaw, then into the clip's own space
    hx = np.stack([np.interp(t_out, t_src, hh[:, j]) for j in range(3)], 1)
    Wr = {}
    for b in W:
        qs = continuous(qs_from_ms(W[b]))
        o = []
        for t in t_out:
            j = int(np.clip(np.searchsorted(t_src, t) - 1, 0, n - 2))
            u = (t - t_src[j]) / (t_src[j + 1] - t_src[j])
            o.append(m_from_q(slerp(qs[j], qs[j + 1], float(np.clip(u, 0, 1)))))
        Wr[b] = np.array(o)
    dur = N / FPS
    if kind == "cycle":
        v = (hx[-1] - hx[0]) / dur
        v[2] = 0
        hx = hx - np.outer(np.arange(N + 1) / FPS, v)
        meta["speed_m_s"] = round(float(np.linalg.norm(v[:2])), 3)
        meta["stride_m"] = round(float(np.linalg.norm(v[:2])) * dur / spec.get("strides", 2), 3)
        meta["lateral_m_s"] = round(float(v[0]), 3)
    elif kind == "oneshot":
        # root profile: the pelvis' ground point and heading, smoothed; the clip is expressed relative to it
        hd = np.array([heading_of(R @ rig.Q["hips"].T) for R in Wr["hips"]])
        hd = np.degrees(np.unwrap(np.radians(hd)))
        hd = gauss_smooth(hd[:, None], 0.08 * FPS)[:, 0]
        gx = gauss_smooth(hx[:, :2], 0.08 * FPS)
        # start at the origin facing forward
        hd0, g0 = hd[0], gx[0].copy()
        prof = []
        for i in range(N + 1):
            dpsi = hd[i] - hd0
            R = rz(-dpsi)          # undo the turn so far (heading_of + = toward +X; rz + = CCW, +X -> +Y)
            for b in Wr:
                if b != "root":                  # the root bone stays at rest (the game moves the body)
                    Wr[b][i] = R @ Wr[b][i]
            hx[i] = R @ (hx[i] - np.array([gx[i][0], gx[i][1], 0.0]))           # the clip stands on the origin
            # in the character's start frame, game-ready: (right m, forward m, yaw to the right deg). The Warden faces
            # -Y with his left at +X; a heading + turns him to his left.
            d = np.array([gx[i][0] - g0[0], gx[i][1] - g0[1]])
            c0, s0 = math.cos(math.radians(hd0)), math.sin(math.radians(hd0))
            fwd0, left0 = np.array([s0, -c0]), np.array([c0, s0])
            prof.append([float(-d @ left0), float(d @ fwd0), float(-dpsi)])
        meta["root_profile"] = [[round(a, 4), round(b, 4), round(c, 2)] for a, b, c in prof]
        meta["turn_deg"] = round(float(hd[-1] - hd0), 1)
        meta["travel_m"] = round(float(np.linalg.norm(gx[-1] - g0)), 3)
    # stand the body over the origin: the feet's mean ground point at (0, 0)
    L, W3, H = fk_all(rig, Wr, hx)
    if kind != "oneshot":
        mid = 0.5 * (H["foot.L"][:, :2] + H["foot.R"][:, :2]).mean(0) - 0.5 * (rig.head["foot.L"][:2] + rig.head["foot.R"][:2])
        hx[:, :2] -= mid
    Q = {b: continuous(qs_from_ms(L[b])) for b in L}
    hl = hips_loc_from_head(rig, hx)
    if kind in ("cycle", "idle"):
        Q, hl = close_loop(Q, hl)
    drift = foot_drift(rig, {"Q": Q, "hips_loc": hl, "meta": meta,
                             "_root": (gx, hd - hd0, np.zeros(2)) if kind == "oneshot" else None}, contacts, t_src, t_out)
    if kind == "cycle":
        # every cycle starts on the left foot's plant, so the blend tree's clips (synced by normalised time) step together
        cl = np.interp(t_out, t_src, contacts["L"].astype(float)) > 0.5
        ons = [i for i in range(1, N) if cl[i] and not cl[i - 1]]
        shift = 0 if cl[0] and not cl[-2] else (ons[0] if ons else 0)
        if shift:
            Q = {b: continuous(np.concatenate([q[shift:N], q[:shift], q[shift:shift + 1]])) for b, q in Q.items()}
            hl = np.concatenate([hl[shift:N], hl[:shift], hl[shift:shift + 1]])
            meta["phase_shift_frames"] = int(shift)
    meta.update(frames=N, seconds=round(dur, 3), loop=kind in ("cycle", "idle"))
    out = {"name": spec["name"], "Q": Q, "hips_loc": hl, "meta": meta}
    if kind == "oneshot":
        out["_root"] = (gx, hd - hd0, np.zeros(2))
    out["meta"]["foot_drift_mm_per_frame"] = drift
    return out


def foot_drift(rig, clip, contacts, t_src, t_out):
    """Planted-ball drift against the floor, in place: the floor runs back (+Y) at the clip's speed."""
    L = {b: ms_from_qs(q) for b, q in clip["Q"].items()}
    W, H = rig.world(L, clip["hips_loc"])
    v = clip["meta"].get("speed_m_s", 0.0) / FPS
    res = []
    root = clip.get("_root")
    for s in "LR":
        c = np.interp(t_out, t_src, contacts[s].astype(float)) > 0.99
        ball = ball_pos(rig, W, H, s)
        if root is not None:                         # one-shots: back into the world through the root profile
            gx, dpsi, g0 = root
            g3 = np.array([g0[0], g0[1], 0.0])
            ball = np.array([rz(dpsi[i]) @ (ball[i] - g3) + np.array([gx[i][0], gx[i][1], 0.0]) for i in range(len(ball))])
        for i in range(len(c) - 1):
            if c[i] and c[i + 1] and ball[i][2] < rig.ground_ball + 0.01:
                dlt = ball[i + 1][:2] - ball[i][:2] - np.array([0.0, v])
                res.append(float(np.linalg.norm(dlt)))
    if not res:
        return {"max": 0.0, "mean": 0.0}
    return {"max": round(max(res) * 1000, 1), "mean": round(sum(res) / len(res) * 1000, 1)}
