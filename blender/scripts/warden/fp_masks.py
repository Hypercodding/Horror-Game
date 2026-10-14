"""First-person hero arms: per-vertex masks on the level-3 bake source for the skin material (fp_skin.py).

All from the measured hand joints (fp_src.py, A-pose, camera space): each vertex finds the finger chain (or the palm)
it belongs to, its distance along that finger (s), across it (lat) and its side (dorsal / palmar), and from those:

  fp_knuckle   redness over the knuckles (MCP, PIP, DIP), strongest on the middle joints
  fp_kcrease   the fine concentric wrinkles over the PIP and DIP joints (and a few over the knuckles)
  fp_pcrease   flexion creases: two at each PIP, one at each DIP, the digital crease, the palm's lines, the wrist's
  fp_nail      the nail plate; fp_lunula its pale half-moon; fp_free the free edge; fp_cuticle the cuticle line
  fp_tip       the pink, glossy finger pads
  fp_palm      palm side; fp_dorsal back side
  fp_vein      the dorsal venous network of the hand (a few raised, slightly blue veins), into the wrist
"""
from __future__ import annotations

import numpy as np

FINGERS = ("index", "middle", "ring", "pinky")


def ss(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def _seg(P, a, b):
    ab = b - a
    L = np.linalg.norm(ab)
    y = ab / L
    u = (P - a) @ y
    c = a + np.clip(u, 0, L)[:, None] * y
    return np.linalg.norm(P - c, axis=1), u, L, y


def _frame(y, z_hint):
    z = z_hint - y * (z_hint @ y)
    z /= np.linalg.norm(z)
    x = np.cross(y, z)
    return x, z


def _polyline_dist(U, V, pts):
    """2-D distance from (U, V) to a polyline."""
    d = np.full(len(U), np.inf)
    for (u0, v0), (u1, v1) in zip(pts, pts[1:]):
        du, dv = u1 - u0, v1 - v0
        L2 = du * du + dv * dv
        t = np.clip(((U - u0) * du + (V - v0) * dv) / L2, 0, 1)
        d = np.minimum(d, np.hypot(U - (u0 + t * du), V - (v0 + t * dv)))
    return d


# dorsal veins in the hand's own coordinates: u across (+ toward the thumb, in half hand widths), v from the wrist
# (0) to the knuckles (1); one network shared by both hands (mirrored), slightly different per side by `wob`
VEINS = [
    [(0.62, -0.45), (0.55, -0.05), (0.47, 0.30), (0.36, 0.58), (0.30, 0.80)],
    [(0.10, -0.45), (0.06, -0.10), (0.12, 0.25), (0.16, 0.52), (0.08, 0.80)],
    [(-0.42, -0.45), (-0.38, -0.05), (-0.30, 0.30), (-0.22, 0.55), (-0.30, 0.82)],
    [(-0.36, 0.40), (-0.12, 0.47), (0.12, 0.44), (0.36, 0.50)],
    [(0.16, 0.52), (0.30, 0.66), (0.50, 0.70)],
    [(-0.22, 0.55), (-0.45, 0.68), (-0.62, 0.72)],
]


def compute(P, N, J):
    """P, N: (n, 3) positions and normals (camera space, A-pose). J: fp_joints. Returns {name: (n,) float32}."""
    n = len(P)
    out = {k: np.zeros(n) for k in ("fp_knuckle", "fp_kcrease", "fp_pcrease", "fp_nail", "fp_lunula", "fp_free",
                                    "fp_cuticle", "fp_tip", "fp_palm", "fp_dorsal", "fp_vein")}
    rng = np.random.default_rng(7)
    for s, side in (("L", 1.0), ("R", -1.0)):
        j = {k: np.array(v) for k, v in J[s].items()}
        mine = np.sign(P[:, 0]) == side
        wrist = j["wrist"]
        dorsal = j["dorsal"] / np.linalg.norm(j["dorsal"])
        hand_y = j["middle"][0] - wrist
        hand_len = np.linalg.norm(hand_y)
        hand_y /= hand_len
        radial = j["index"][0] - j["pinky"][0]
        half_w = 0.5 * np.linalg.norm(radial) + 0.008
        radial -= hand_y * (radial @ hand_y)
        radial /= np.linalg.norm(radial)
        hz = dorsal - hand_y * (dorsal @ hand_y)
        hz /= np.linalg.norm(hz)
        # owner: nearest chain (fingers incl. a short stretch into the palm, thumb) or the palm
        chains = {f: j[f] for f in FINGERS + ("thumb",)}
        dist = {}
        for f, ch in chains.items():
            dmin = np.full(n, np.inf)
            for k in range(3):
                d, *_ = _seg(P, ch[k], ch[k + 1])
                dmin = np.minimum(dmin, d)
            dist[f] = dmin
        palm_d = np.min([_seg(P, wrist, j[f][0])[0] for f in FINGERS], axis=0) + 0.004
        names = list(chains)
        D = np.stack([dist[f] for f in names] + [palm_d], axis=1)
        own = np.argmin(D, axis=1)
        # hand-side masks
        rel = P - wrist
        hv = (rel @ hand_y) / hand_len
        hu = (rel @ radial) / half_w
        ndot = N @ hz
        dors = ss(0.05, 0.45, ndot) * mine
        palm = ss(0.05, 0.45, -ndot) * mine
        out["fp_dorsal"] += dors
        out["fp_palm"] += palm
        # palm lines (palmar side, in hand coordinates): distal and proximal transverse creases, the thenar crease
        on_palm = palm * (own == len(names)) * ss(-0.05, 0.05, hv)
        lines = [
            [(-1.0, 0.80), (-0.5, 0.86), (0.0, 0.86), (0.35, 0.92), (0.55, 1.02)],      # distal transverse ("heart")
            [(-0.8, 0.62), (-0.3, 0.68), (0.2, 0.74), (0.6, 0.80), (0.95, 0.86)],      # proximal transverse ("head")
            [(0.95, 0.80), (0.55, 0.62), (0.40, 0.40), (0.35, 0.15), (0.30, 0.0)],      # thenar ("life")
        ]
        for pts in lines:
            dl = _polyline_dist(hu * half_w, hv * hand_len, [(u * half_w, v * hand_len) for u, v in pts])
            out["fp_pcrease"] += on_palm * np.exp(-(dl / 0.0006) ** 2) * 0.9
        # wrist creases (palmar)
        sw = rel @ hand_y
        for off in (-0.004, -0.013):
            out["fp_pcrease"] += palm * np.exp(-((sw - off) / 0.0005) ** 2) * 0.7 * (np.abs(hu) < 1.1)
        # veins on the back of the hand (and into the wrist), mirrored so +u is the thumb side on both hands
        wob = 0.03 * np.sin(hv * 9.0 + (1.3 if s == "L" else 0.4)) + 0.02 * np.sin(hv * 17.0 + hu * 3.0)
        vm = np.zeros(n)
        for k, pts in enumerate(VEINS):
            dl = _polyline_dist((hu + wob) * half_w, hv * hand_len, [(u * half_w, v * hand_len) for u, v in pts])
            w = 0.0013 if k < 3 else 0.0010
            vm = np.maximum(vm, np.exp(-(dl / w) ** 2))
        out["fp_vein"] += vm * dors * ss(-0.6, -0.3, hv) * (1 - ss(0.78, 0.9, hv)) * (own == len(names)) * 0.9
        # per finger: joints, creases, nails, pads
        for fi, f in enumerate(names):
            m = mine & (own == fi)
            if not m.any():
                continue
            ch = chains[f]
            seglen = [np.linalg.norm(ch[k + 1] - ch[k]) for k in range(3)]
            joints_s = [0.0, seglen[0], seglen[0] + seglen[1]]
            total = sum(seglen)
            # arc coordinate and the nearest segment's frame
            best = np.full(n, np.inf)
            s_arc = np.zeros(n)
            lat = np.zeros(n)
            zl = np.zeros(n)
            nz = np.zeros(n)
            for k in range(3):
                d, u, L, y = _seg(P, ch[k], ch[k + 1])
                zh = 0.35 * dorsal + 0.65 * radial if f == "thumb" else dorsal     # the thumbnail faces out
                x, z = _frame(y, zh)
                better = m & (d < best)
                best = np.where(better, d, best)
                uu = np.clip(u, -0.03 if k == 0 else 0, L + (0.03 if k == 2 else 0)) + sum(seglen[:k])
                s_arc = np.where(better, uu, s_arc)
                rel_k = P - ch[k]
                lat = np.where(better, rel_k @ x, lat)
                zl = np.where(better, rel_k @ z, zl)
                nz = np.where(better, N @ z, nz)
            fd = ss(0.1, 0.5, nz) * m
            fp = ss(0.1, 0.5, -nz) * m
            radius = np.median(best[m & (s_arc > joints_s[2])]) if (m & (s_arc > joints_s[2])).any() else 0.008
            kn_amp = (0.85, 1.0, 0.75) if f != "thumb" else (0.3, 0.9, 0.7)
            for js, sig, amp in zip(joints_s, (0.0075, 0.0055, 0.0045), kn_amp):
                out["fp_knuckle"] += fd * amp * np.exp(-((s_arc - js) / sig) ** 2) * np.exp(-(lat / 0.008) ** 2)
            # dorsal wrinkles: concentric arcs over the PIP / DIP (and faint over the MCP)
            for js, lam, win, amp in ((joints_s[1], 0.0017, 0.0055, 1.0), (joints_s[2], 0.0013, 0.0035, 0.8),
                                      (joints_s[0], 0.0022, 0.006, 0.35)):
                arc = s_arc - js + 0.9 * lat ** 2 / max(radius, 0.004)
                line = np.abs(np.sin(np.pi * arc / lam)) ** 10
                jitter = 0.75 + 0.25 * np.sin(lat * 900.0 + js * 3000.0)
                out["fp_kcrease"] += fd * amp * line * jitter * np.exp(-((s_arc - js) / win) ** 2) * \
                    np.exp(-(lat / (0.9 * radius)) ** 2)
            # palmar flexion creases
            fl = [(joints_s[1] - 0.0012, 1.0), (joints_s[1] + 0.0010, 0.8), (joints_s[2] - 0.0004, 0.9)]
            if f != "thumb":
                fl.append((0.42 * seglen[0], 0.9))                               # the digital crease at the web
            else:
                fl = [(joints_s[1] - 0.0008, 0.9), (joints_s[2] - 0.0006, 1.0), (joints_s[2] + 0.0012, 0.6)]
            for ls, amp in fl:
                arc = s_arc - ls - 0.4 * lat ** 2 / max(radius, 0.004)
                out["fp_pcrease"] += fp * amp * np.exp(-(arc / 0.00045) ** 2) * np.exp(-(lat / (1.1 * radius)) ** 2)
            # the nail on the distal phalanx's back
            L3 = seglen[2]
            s_base = joints_s[2] + (0.40 if f != "thumb" else 0.36) * L3
            w = 0.78 * radius
            on_d = m & (s_arc > joints_s[2]) & (zl > 0)
            cuticle = s_base + 0.0016 * (lat / w) ** 2
            plate = on_d * ss(-0.0004, 0.0003, s_arc - cuticle) * (1 - ss(0.82 * w, w, np.abs(lat))) * \
                ss(0.25, 0.55, nz)
            out["fp_nail"] += plate
            out["fp_lunula"] += plate * (1 - ss(0.0018, 0.0028, s_arc - cuticle - 0.0012 * (lat / w) ** 2)) * \
                (1 - ss(0.5 * w, 0.75 * w, np.abs(lat)))
            tip_s = total
            out["fp_free"] += plate * ss(tip_s - 0.0018, tip_s - 0.0008, s_arc) * 0.7
            out["fp_cuticle"] += on_d * np.exp(-((s_arc - cuticle + 0.0004) / 0.00045) ** 2) * \
                (1 - ss(0.85 * w, 1.05 * w, np.abs(lat))) * ss(0.2, 0.5, nz)
            # finger pads: pink and a little glossy
            out["fp_tip"] += m * ss(total - 0.016, total - 0.006, s_arc) * (1 - plate) * 0.8 + \
                fp * ss(joints_s[1] - 0.004, joints_s[1] + 0.004, s_arc) * 0.25
    for k in out:
        out[k] = np.clip(out[k], 0, 1).astype(np.float32)
    return out
