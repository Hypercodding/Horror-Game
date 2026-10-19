"""Per-vertex masks for the people's skin and clothes (numpy, base-mesh metres, male-equivalent coordinates).

Skin (people/materials.py reads them as attributes): the Warden's (hair, brows, lips, redness, sockets) plus what a
face met in dialogue needs: age lines by depth (forehead, glabella, crow's feet, under-eye, nasolabial, marionette,
lip lines, neck bands), age spots, thread veins, stubble by density, a lash line, the inner eye corner, the lip line,
tights/stockings on the visible legs.

Clothes: every garment has hl_l2 / hl_l3 (the second and third fabric: the blouse in a cardigan's V, a vest's shirt
sleeves, a tie, a yoke), hl_btn (buttons: 0..1 height), hl_metal, hl_seam, hl_ridge, hl_stitch, hl_rib (ribbed
knit bands), hl_quilt, hl_wear, hl_grime, plus `hl_pocket`. Styles: people/garments.py.
"""
from __future__ import annotations

import math

import numpy as np

import common as C
import eyelids as EL
import masks as K
import pcommon as P

ss, band, rect, outline = K.ss, K.band, K.rect, K.outline


def g(v, c, w):
    return np.exp(-((v - c) / w) ** 2)


# ------------------------------------------------------------------ skin
def skin_masks(o):
    m = K.skin_masks(o)                    # hair, brow, lips, red, socket, beard (Warden kinds), thin, wrinkle
    x, y, z = o[:, 0], o[:, 1], o[:, 2]
    ax = np.abs(x)
    face = ((y < -0.05) & (z > 1.40)).astype(float)
    # brows: female bases get the finer brow; everyone gets a natural, fuller inner end and hair-direction noise in
    # the material
    if P.FEMALE:
        arc = 1.594 - 0.0035 - 9.0 * (ax - 0.04) ** 2 + 0.002 * (ax < 0.03)
        m["hl_brow"] = m["hl_brow"] * band(z, arc + 0.0006, 0.0021 - 0.001 * ss(0.03, 0.06, ax), 0.0018)
    # stubble / facial hair by the look
    st = P.SKIN.get("stubble", "none")
    shadow = K.beard(o)
    m["hl_beard"] = shadow * {"none": 0.0, "light": 0.45, "heavy": 1.0}[st] * (1 - m["hl_lips"])
    fac = P.HAIR.get("facial", "none")
    if fac == "full":
        m["hl_beard"] = np.maximum(m["hl_beard"], K.beard_full(o))
    m["hl_moustache"] = moustache(o) if fac == "moustache" else np.zeros(len(o))
    # age lines (0..1 depth; the material darkens and the normal bake cuts them)
    a = float(P.SKIN.get("wrinkles", 0.0))
    m["hl_wrinkle"] = np.clip(wrinkles(o, a), 0, 1) if a > 0 else np.zeros(len(o))
    # lash line and lid creases: a thin dark line on the upper lid margin, the lid crease above it
    lash = np.zeros(len(o))
    crease = np.zeros(len(o))
    inner = np.zeros(len(o))
    for ex, ey, ez in EL.EYES:
        dx = (x - ex) / 0.0145
        up = ez + 0.0055 * np.sqrt(np.clip(1 - dx ** 2, 0, 1)) - 0.0005
        lo = ez - 0.0040 * np.sqrt(np.clip(1 - dx ** 2, 0, 1)) + 0.0004
        inside = (np.abs(dx) < 1.08) * (y < ey - 0.006)
        lash = np.maximum(lash, inside * band(z, up, 0.0006, 0.0008) * (1 - 0.4 * ss(0.4, 1.0, dx * np.sign(ex))))
        lash = np.maximum(lash, 0.35 * inside * band(z, lo, 0.0004, 0.0006))
        crease = np.maximum(crease, inside * band(z, up + 0.0042 + 0.001 * a, 0.0007, 0.0012))
        # the inner corner (caruncle): pink, wet
        cx = ex - np.sign(ex) * 0.0150
        inner = np.maximum(inner, np.exp(-(((x - cx) / 0.0025) ** 2 + ((z - ez + 0.0005) / 0.0022) ** 2)) * (y < ey - 0.004))
    m["hl_lash"] = np.clip(lash * face, 0, 1)
    m["hl_crease"] = np.clip(crease * face, 0, 1)
    m["hl_caruncle"] = np.clip(inner * face, 0, 1)
    # round 5: tiredness (skin.tired): a darker, cooler crescent under each eye, over the tear trough (the lower lid's
    # skin and the hollow under it), strongest below the inner half; moles (skin.moles: male-equivalent x, z, radius)
    ti = float(P.SKIN.get("tired", 0.0))
    tired = np.zeros(len(o))
    if ti > 0:
        for ex, ey, ez in EL.EYES:
            dx = (x - ex) / 0.016
            zc = ez - 0.0072 - 0.0010 * dx ** 2 + 0.0008 * dx * np.sign(ex)
            tired = np.maximum(tired, (np.abs(dx) < 1.1) * np.exp(-((z - zc) / 0.0030) ** 2) * (1 - 0.5 * ss(-0.2, 0.9, dx * np.sign(ex)))
                               * (y < ey - 0.004) * ss(1.0, 0.6, np.abs(dx)))
    m["hl_tired"] = np.clip(tired * face * ti, 0, 1)
    mole = np.zeros(len(o))
    for mo in P.SKIN.get("moles", []):
        rr = float(mo["r_mm"]) / 1000.0
        d2 = ((x - float(mo["x"])) ** 2 + (z - float(mo["z"])) ** 2) / rr ** 2
        mole = np.maximum(mole, (y < -0.04) * (1 - ss(0.55, 1.15, np.sqrt(d2))))
    m["hl_mole"] = np.clip(mole, 0, 1)
    # the lip line (where the lips meet) and the vermilion border
    m["hl_lipline"] = face * band(z, 1.5005, 0.0004, 0.0006) * (1 - ss(0.020, 0.027, ax)) * (y < -0.125)
    # age spots and thread veins (positions only; the material places the blotches)
    t, _ = K.arm_t(o)
    hand = ss(1.0, 1.15, t)
    m["hl_spots"] = np.clip((face * (1 - m["hl_hair"]) + hand) * float(P.SKIN.get("age_spots", 0.0)), 0, 1)
    cheek = g(z, 1.53, 0.016) * g(ax, 0.042, 0.016) + 0.8 * g(z, 1.535, 0.012) * g(ax, 0.012, 0.01)
    m["hl_veins"] = np.clip(face * cheek * float(P.SKIN.get("thread_veins", 0.0)), 0, 1)
    # tights / stockings on the legs below the knee band (skirt, housecoat)
    lw = P.OUTFIT.get("legwear")
    m["hl_legwear"] = (z < 0.62).astype(float) * (float(lw["opacity"]) if lw else 0.0)
    m["hl_nail"] = nails(o)
    # colour zones of real skin (round 2): a slightly sallow forehead, a greyer, darker ring round the mouth, a paler
    # underside of the jaw and neck, warmer ears and nose tip; male beard area a blue-grey cast even when shaved
    m["hl_fore"] = face * ss(1.585, 1.605, z) * (1 - m["hl_hair"]) * (1 - ss(0.05, 0.07, ax))
    m["hl_perioral"] = face * np.exp(-((x / 0.026) ** 2 + ((z - 1.497) / 0.016) ** 2)) * (1 - m["hl_lips"]) * (y < -0.10)
    m["hl_under"] = ss(1.46, 1.43, z) * ss(1.37, 1.40, z) * (y < 0.0) * (1 - ss(0.03, 0.06, ax)) + 0.0 * x
    m["hl_shave"] = shadow * (0.0 if P.FEMALE else 1.0) * (1 - m["hl_lips"])
    return m


def moustache(o):
    """A neat moustache over the upper lip, clear of the lip line, to the mouth corners. Round 3: it starts above the
    upper lip's red (the lips run to z 1.508-1.510; round 2 began at 1.5035 and covered the lip line) and its upper
    edge follows the lip's arc down toward the corners (a band 1 cm deep in the middle, 6 mm at the ends)."""
    x, y, z = o[:, 0], o[:, 1], o[:, 2]
    ax = np.abs(x)
    bot = 1.5105 - 0.003 * (ax / 0.025) ** 2
    top = 1.5215 - 0.0075 * (ax / 0.026) ** 2
    cov = ss(bot, bot + 0.0025, z) * (1 - ss(top - 0.003, top + 0.0005, z)) * (1 - ss(0.021, 0.027, ax))
    return np.clip(cov * (y < -0.115), 0, 1)


def wrinkles(o, a):
    """Age lines, deeper with `a` (0..1): forehead, frown (glabella), crow's feet, under the eyes, nasolabial and
    marionette folds, lip lines (smoker's lines for the old), neck bands."""
    x, y, z = o[:, 0], o[:, 1], o[:, 2]
    ax = np.abs(x)
    face = (y < -0.07).astype(float)
    w = K.wrinkles(o)                                                     # the Senior Warden's set
    fore = face * ss(1.603, 1.61, z) * (1 - ss(1.640, 1.650, z)) * (1 - ss(0.045, 0.06, ax))
    fore = fore * np.clip(np.sin((z - 1.6 + 0.004 * np.sin(x * 60)) / 0.0075 * 2 * math.pi) * 1.6 - 0.95, 0, 1)
    glab = face * band(ax, 0.0055, 0.0008, 0.0012) * ss(1.588, 1.596, z) * (1 - ss(1.607, 1.614, z))
    under = np.zeros(len(o))
    for ex, ey, ez in EL.EYES:
        dx = (x - ex) / 0.017
        under += face * band(z, ez - 0.0085 - 0.0015 * dx ** 2, 0.0006, 0.0012) * (np.abs(dx) < 1.0) * (y < ey)
    mari = face * band(ax, 0.031 + 0.004 * (1.497 - z) / 0.025, 0.0010, 0.0016) * ss(1.468, 1.476, z) * (1 - ss(1.492, 1.498, z))
    lips = face * (np.sin(x / 0.0032 * math.pi) ** 8) * ((band(z, 1.5085, 0.0025, 0.002) + band(z, 1.492, 0.0022, 0.002))
                                                          * (1 - ss(0.016, 0.024, ax))) * (y < -0.12)
    neck = (band(z, 1.392, 0.0012, 0.002) + band(z, 1.372, 0.0012, 0.002)) * (y < -0.02) * (z > 1.35)
    out = 0.6 * a * w + a * (0.5 * fore + 0.6 * glab + 0.45 * under) + a ** 1.5 * (0.7 * mari + 0.55 * lips + 0.5 * neck)
    return out


def nails(o):
    """Finger and thumb nails: the backs of the finger tips (the hand's outward side)."""
    t, d = K.arm_t(o)
    tip = ss(1.33, 1.42, t)
    return np.clip(tip * (np.abs(o[:, 0]) > 0.38) * 0.0, 0, 1)        # (the base mesh's fingers are fused; kept 0)


# ------------------------------------------------------------------ clothes
def _zero(n):
    return {k: np.zeros(n) for k in ("hl_l2", "hl_l3", "hl_btn", "hl_metal", "hl_seam", "hl_ridge", "hl_stitch", "hl_rib",
                                     "hl_quilt", "hl_wear", "hl_grime", "hl_pocket", "hl_sole", "hl_laces", "hl_trouser")}


def _dash(o, freq):
    s = np.sin(o[:, 0] * freq * 6.28) * np.sin(o[:, 1] * freq * 6.28 + 1.0) * np.sin(o[:, 2] * freq * 6.28 + 2.0)
    return (s > -0.2).astype(float)


def _buttons(m, x, y, z, xs, zs, r, front, metal=0.0):
    for bx in xs:
        for bz in zs:
            d = np.sqrt((x - bx) ** 2 + (z - bz) ** 2)
            disc = (1 - ss(r * 0.85, r, d)) * front
            m["hl_btn"] = np.maximum(m["hl_btn"], disc * (0.6 + 0.4 * np.cos(np.clip(d / r, 0, 1) * math.pi / 2)))
            m["hl_ridge"] += front * band(d, r, 0.0008, 0.0008) * 0.6
            if metal:
                m["hl_metal"] = np.maximum(m["hl_metal"], disc * metal)


def top_masks(o, n, style, hem, collar=None):
    """Masks for one top shell (with its collar ring). Male-equivalent base coordinates."""
    x, y, z = o[:, 0], o[:, 1], o[:, 2]
    ax = np.abs(x)
    arm = K.is_arm(o)
    t, _ = K.arm_t(o)
    torso = ~arm
    front = (torso & (y < -0.03)).astype(float)
    side = x * x / (x * x + (y - 0.005) ** 2 + 1e-9)                              # garments.NECK_SIDE_LIFT (round 3)
    neck_ring = torso & (z > 1.375 + 0.045 * ss(-0.07, 0.07, y) + 0.026 * side - 0.003) & (np.hypot(x, y - 0.006) < 0.072)
    if collar is not None:
        neck_ring = neck_ring | (collar > 0.5)                                    # the collar ring (garments.top)
    m = _zero(len(o))
    cuff = arm * ss(0.88, 0.93, t)
    if style in ("blouse_cardigan", "shirt_cardigan"):
        # a V-neck cardigan: the blouse / shirt in the V and its collar; ribbed hem, cuffs and button band
        v_bot = 1.20 if style == "blouse_cardigan" else 1.17
        vw = 0.006 + 0.052 * ss(v_bot, 1.38, z)
        inv = front * (ax < vw) * (z > v_bot)
        m["hl_l2"] = np.maximum(inv, neck_ring.astype(float))
        bandw = front * band(ax, 0.0, 0.010, 0.002) * (z < v_bot + 0.004) + front * band(ax, vw + 0.006, 0.006, 0.002) * (z >= v_bot)
        m["hl_rib"] = np.clip(bandw + torso * ss(hem + 0.05, hem + 0.045, z) + arm * ss(0.885, 0.895, t), 0, 1) * (1 - m["hl_l2"])
        _buttons(m, x, y, z, [0.0], list(np.linspace(v_bot - 0.025, hem + 0.06, 5)), 0.0075, front)
        if style == "shirt_cardigan":
            # baggy patch pockets at the hips, the elbows worn thin
            for sgn in (1, -1):
                u = x * sgn
                m["hl_pocket"] += front * (u > 0) * rect(u, z, 0.05, 0.14, hem + 0.03, hem + 0.15, 0.002)
                m["hl_ridge"] += front * (u > 0) * outline(u, z, 0.05, 0.14, hem + 0.03, hem + 0.15, 0.003) * 0.8
            m["hl_wear"] += arm * np.exp(-((t - 0.5) / 0.05) ** 2) * (y > 0.0) * 1.2
        m["hl_stitch"] += m["hl_l2"] * band(z, 1.405, 0.0006, 0.0005)
    elif style == "shirt_vest":
        # a V-neck sleeveless pullover over a shirt and tie: arms are shirt, the V shows shirt + tie
        v_bot = 1.19
        vw = 0.006 + 0.05 * ss(v_bot, 1.38, z)
        inv = front * (ax < vw) * (z > v_bot)
        m["hl_l2"] = np.clip(arm.astype(float) + inv + neck_ring, 0, 1)
        tie = front * (z > v_bot - 0.01) * (ax < 0.006 + 0.012 * ss(1.33, 1.36, z) - 0.004 * ss(1.36, 1.38, z)) * (z < 1.385)
        m["hl_l3"] = np.clip(tie, 0, 1)
        m["hl_rib"] = np.clip(front * band(ax, vw + 0.005, 0.005, 0.002) * (z >= v_bot) + torso * ss(hem + 0.04, hem + 0.035, z)
                              + torso * (1 - neck_ring) * ss(0.2, 0.12, np.abs(t - 0.13)) * (np.abs(x) > 0.15), 0, 1) * (1 - m["hl_l2"])
        m["hl_ridge"] += arm * band(t, 0.905, 0.003)                                   # shirt cuffs
        _buttons(m, x, y, z, [0.0], [], 0.004, front)
        m["hl_wear"] += arm * ss(0.85, 0.95, t) * 0.4
    elif style == "donkey_jacket":
        # melton wool; a black PVC yoke across the shoulders and down the back; four big buttons; flap pockets
        yoke = torso * ((y > 0.02) * ss(1.24, 1.25, z) + (y <= 0.02) * ss(1.335, 1.345, z) * (ax > 0.05))
        yoke = np.maximum(yoke, arm * (1 - ss(0.07, 0.09, t)) * (z > 1.30))
        m["hl_l3"] = np.clip(yoke, 0, 1) * (1 - neck_ring)
        m["hl_seam"] += torso * band(z, 1.245, 0.0018) * (y > 0.02) + torso * band(z, 1.34, 0.0018) * (y <= 0.02) * (ax > 0.05)
        m["hl_stitch"] += torso * band(z, 1.238, 0.0006) * (y > 0.02)
        inv = front * (ax < 0.004 + 0.035 * ss(1.30, 1.38, z)) * (z > 1.30)
        m["hl_l2"] = np.clip(inv + 0.0, 0, 1) * (1 - neck_ring)                       # the jumper at the throat
        _buttons(m, x, y, z, [0.012], [1.27, 1.17, 1.07, 0.97], 0.0115, front)
        for sgn in (1, -1):
            u = x * sgn
            m["hl_ridge"] += front * (u > 0) * (outline(u, z, 0.06, 0.16, hem + 0.07, hem + 0.17, 0.003) * 0.6
                                                + band(z, hem + 0.17, 0.003) * rect(u, z, 0.055, 0.165, hem + 0.06, hem + 0.18) * 0.9)
        m["hl_wear"] += arm * np.exp(-((t - 0.5) / 0.06) ** 2) + torso * ss(hem + 0.05, hem, z) * 0.6 + m["hl_l3"] * 0.5
        m["hl_grime"] += cuff * 0.8 + torso * ss(hem + 0.12, hem, z) * 0.5 + front * g(z, 1.05, 0.12) * 0.25
    elif style == "porter_jacket":
        # navy serge, single-breasted, four brass buttons, brass collar badges, a breast pocket; shirt + tie at the throat
        inv = front * (ax < 0.004 + 0.03 * ss(1.31, 1.38, z)) * (z > 1.31)
        tie = front * (ax < 0.0065) * (z > 1.31) * (z < 1.385)
        m["hl_l2"] = np.clip(inv * (1 - tie), 0, 1)
        m["hl_l3"] = np.clip(tie, 0, 1)
        _buttons(m, x, y, z, [0.0], [1.285, 1.18, 1.075, 0.97], 0.0085, front, metal=1.0)
        badge = neck_ring * front * g(ax, 0.045, 0.008) * g(z, 1.405, 0.008)
        m["hl_metal"] = np.maximum(m["hl_metal"], (badge > 0.5).astype(float))
        m["hl_btn"] = np.maximum(m["hl_btn"], (badge > 0.5) * 0.5)
        m["hl_ridge"] += front * (x > 0) * outline(x, z, 0.05, 0.12, 1.19, 1.25, 0.0025) * 0.7
        for sgn in (1, -1):
            u = x * sgn
            m["hl_ridge"] += front * (u > 0) * band(z, hem + 0.15, 0.0025) * rect(u, z, 0.06, 0.16, hem + 0.13, hem + 0.17) * 0.9
        m["hl_seam"] += front * band(ax, 0.0, 0.0015) * (z < 1.30) + arm * band(t, 0.89, 0.002)
        m["hl_stitch"] += front * band(ax, 0.006, 0.0005) * (z < 1.30)
        m["hl_wear"] += arm * np.exp(-((t - 0.5) / 0.06) ** 2) * 0.4 + cuff * 0.3
    elif style == "housecoat":
        # quilted nylon (diamonds), a contrasting piped collar, a zip down the front
        q1 = np.sin((x + z) / 0.045 * math.pi)
        q2 = np.sin((x - z) / 0.045 * math.pi)
        m["hl_quilt"] = torso * (1 - neck_ring) * (np.abs(q1) < 0.12).astype(float) + torso * (1 - neck_ring) * (np.abs(q2) < 0.12)
        m["hl_quilt"] += arm * (np.abs(np.sin(t / 0.05 * math.pi)) < 0.12)
        m["hl_l2"] = neck_ring.astype(float) + arm * ss(0.9, 0.91, t)
        m["hl_seam"] += front * band(ax, 0.0, 0.0025)
        m["hl_metal"] += front * band(ax, 0.0, 0.0015) * 0.0
        m["hl_wear"] += arm * ss(0.85, 0.93, t) + front * g(z, 1.0, 0.05) * 0.5
        m["hl_grime"] += cuff * 0.5
    else:   # jumper
        m["hl_rib"] = np.clip(torso * ss(hem + 0.05, hem + 0.045, z) + arm * ss(0.885, 0.895, t) + neck_ring, 0, 1)
    m["hl_seam"] += torso * band(y, 0.0, 0.0018) * ss(1.33, 1.36, z) * (1 - neck_ring)        # shoulder seams
    m["hl_seam"] += torso * band(y, 0.005, 0.0018) * (ax > 0.12) * (z < 1.22)                   # side seams
    m["hl_seam"] += arm * band(t, 0.13, 0.003)                                                  # set-in sleeves
    m["hl_stitch"] = np.clip(m["hl_stitch"], 0, 1) * _dash(o, 260)
    m["hl_wear"] += 0.4 * neck_ring * (y > 0.0)
    m["hl_grime"] += 0.5 * neck_ring * (y > 0.0) + cuff * 0.3
    for k_ in m:
        m[k_] = np.clip(m[k_], -1, 1)
    return m


def legs_masks(o, n, style, hem):
    m = _zero(len(o))
    x, y, z = o[:, 0], o[:, 1], o[:, 2]
    if style in ("skirt", "housecoat_skirt"):
        if style == "skirt":
            m["hl_ridge"] += band(z, 0.965, 0.0018)                        # waistband
            m["hl_seam"] += band(np.abs(x), 0.0, 0.002) * (y > 0.03)           # back seam
            m["hl_stitch"] += band(z, hem + 0.025, 0.0006, 0.0005)          # hem stitching
        else:
            m["hl_seam"] += band(np.abs(x), 0.0, 0.0025) * (y < 0)            # the front opening
            for sgn in (1, -1):
                m["hl_pocket"] += (y < -0.03) * (x * sgn > 0) * rect(x * sgn, z, 0.06, 0.15, 0.76, 0.86, 0.002)
                m["hl_ridge"] += (y < -0.03) * (x * sgn > 0) * outline(x * sgn, z, 0.06, 0.15, 0.76, 0.86, 0.003) * 0.7
            q1 = np.sin((x + z) / 0.045 * math.pi)
            q2 = np.sin((x - z) / 0.045 * math.pi)
            m["hl_quilt"] = (np.abs(q1) < 0.12).astype(float) + (np.abs(q2) < 0.12)
        m["hl_wear"] += ss(hem + 0.04, hem, z) * 0.5 + (y > 0.04) * g(z, 0.82, 0.06) * 0.5         # seat shine
        m["hl_grime"] += ss(hem + 0.06, hem, z) * 0.4
        m["hl_trouser"] = np.ones(len(o)) * 0.0
        return m
    tm = K.trouser_masks(o, n)
    for k in ("hl_seam", "hl_ridge", "hl_stitch", "hl_wear", "hl_grime"):
        m[k] = tm[k]
    if style != "work_trousers":
        # plain trousers: no cargo pockets; a pressed crease down the front of each leg
        lat, fb, side = K.leg_frame(o)
        leg = z < 0.86
        m["hl_ridge"] = np.where(leg & (np.abs(lat) > 0.02) & (fb > -0.07) & (fb < 0.07) & (z < 0.71) & (z > 0.5), 0.0, m["hl_ridge"])
        m["hl_ridge"] += leg * band(lat, 0.0, 0.0012) * (fb < -0.02) * 0.9
        m["hl_grime"] *= 0.3
    m["hl_trouser"] = np.ones(len(o))
    return m


def feet_masks(o, n, side_sign, style):
    m = _zero(len(o))
    b = K.boot_masks(o, n, side_sign)
    m["hl_sole"] = b["hl_sole"]
    m["hl_ridge"] = b["hl_ridge"]
    m["hl_grime"] = b["hl_grime"]
    if style == "work_boots":
        m["hl_laces"] = b["hl_laces"]
    elif style == "shoes":
        m["hl_laces"] = b["hl_laces"] * (o[:, 2] < 0.07)
        m["hl_grime"] *= 0.3
    else:
        m["hl_laces"] = np.zeros(len(o))
        m["hl_ridge"] = b["hl_ridge"] * 0.2 - 0.6 * band(o[:, 2], 0.012, 0.002)
    return m


def acc_masks(o, n, piece):
    m = _zero(len(o))
    x, y, z = o[:, 0], o[:, 1], o[:, 2]
    if piece == "cap":
        # the peak (lower, in front) is the second material: tweed peak for a flat cap, black patent for a porter's
        m["hl_l2"] = ((z < 1.632) & (y < -0.07)).astype(float)
        m["hl_seam"] += band(np.abs(np.angle(np.exp(1j * (np.arctan2(x, -y) * 4)))), 0.0, 0.02, 0.01) * (z > 1.66)
        badge = (np.abs(x) < 0.008) * (z > 1.648) * (z < 1.665) * (y < -0.07)
        m["hl_metal"] = badge.astype(float)
        m["hl_btn"] = badge * 0.6
        m["hl_l3"] = ((z > 1.612) & (z < 1.645)).astype(float) * (y > -0.2)
    elif piece == "camera":
        m["hl_metal"] = (np.abs(y - y.min()) < 0.004).astype(float) * 0.0
    return m
