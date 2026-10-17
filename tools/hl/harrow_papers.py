"""The flats' wallpapers and emulsion (Tomorrow's Files, owner review 2026-10-17: Today must look like homes people keep,
not the sanatorium). Patterns are drawn by script in metres on the wall (U across, V = height in the storey, both 0..3 m
over one tile), printed onto a scan's paper grain. Every repeat divides 3 m, so a tile wraps without a seam.

    paper_a  1970s geometric: cream ground, soft orange and brown rings, a mustard dot, half-drop (2B's living room)
    paper_b  sage regency stripe with a cream pinstripe and a small flock lozenge
    floral   a muted sprig: dusty-pink five-petal flowers and sage leaves on cream, half-drop
    geo      a small trellis: fine warm-grey diagonals with a dot at each crossing
    anaglypta embossed paper painted white: a raised pattern that shows only in the light (the normal map)
    retro    the bold one, kept for one room: interlocking brown, orange and mustard quarter circles
    emulsion plain magnolia emulsion over lining paper

Owner audit 2026-10-17 (M1: "wallpaper too loud"): every repeat is a third smaller than round 2's 0.25 m (domestic
papers repeat at 10-20 cm), and the inks are lighter and closer to the ground (screen-printed, ten years of daylight).
Repeats: 1/6 m (18 per tile), 3/16 m (16), 1/8 m (24), 3/20 m (20), retro 0.3 m (10).
"""
from __future__ import annotations

import numpy as np


def _rgb(h: str) -> np.ndarray:
    return np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)], np.float32)


def _ss(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


def grain(a: np.ndarray, blur_px: int = 24) -> np.ndarray:
    """The scan's fine texture only (0-centred luminance): large blotches and stains removed by a box high-pass."""
    l = a @ np.array([0.2126, 0.7152, 0.0722], np.float32)
    low = l.copy()
    for ax in (0, 1):
        c = np.cumsum(np.concatenate([low[-blur_px:] if ax == 0 else low[:, -blur_px:], low,
                                      low[:blur_px] if ax == 0 else low[:, :blur_px]], axis=ax), axis=ax)
        n = low.shape[ax]
        hi = np.take(c, np.arange(2 * blur_px, 2 * blur_px + n), axis=ax)
        lo = np.take(c, np.arange(0, n), axis=ax)
        low = (hi - lo) / (2 * blur_px)
    return np.clip(l - low, -0.12, 0.12)


def _uv(px: int):
    s = (np.arange(px, dtype=np.float32) + 0.5) / px * 3.0
    u = np.broadcast_to(s[None, :], (px, px))
    v = np.broadcast_to((3.0 - s)[:, None], (px, px))       # PNG row 0 is the top of the storey
    return u, v


def _fill(edge_m: float, d: np.ndarray, aa_m: float) -> np.ndarray:
    """1 inside (d < edge), 0 outside, anti-aliased over aa_m metres."""
    return 1 - _ss(edge_m - aa_m, edge_m + aa_m, d)


def _ink(out, mask, colour, alpha):
    """Lays one ink over the paper: screen-printed, faded, the paper's grain coming through."""
    return out * (1 - mask[..., None] * alpha) + _rgb(colour) * mask[..., None] * alpha


def paper_a(px: int, g: np.ndarray, seed: int):
    """Returns (albedo, height) for the geometric paper: rings on a 1/6 m half-drop, soft inks."""
    u, v = _uv(px)
    aa = 3.0 / px
    rep = 3.0 / 18                                          # 18 across a 3 m tile (round 2: 12)
    k = rep / 0.25                                          # every size scaled with the repeat
    col = (np.floor(u / rep)).astype(np.int32)
    vv = v + (col % 2) * rep / 2                            # half-drop
    cu = (u % rep) - rep / 2
    cv = (vv % rep) - rep / 2
    d = np.sqrt(cu ** 2 + cv ** 2)
    out = np.broadcast_to(_rgb("#E6DABF"), (px, px, 3)).copy()
    ring_o = _fill(0.082 * k, d, aa) - _fill(0.068 * k, d, aa)
    ring_i = _fill(0.05 * k, d, aa) - _fill(0.04 * k, d, aa)
    dot = _fill(0.017 * k, d, aa)
    du = np.abs(((u + rep / 2) % rep) - rep / 2)
    dv = np.abs(((vv + rep / 2) % rep) - rep / 2)
    dia = _fill(0.02 * k, du + dv * 1.6, aa) * (1 - _fill(0.1 * k, d, aa))
    for mask, c in ((ring_o, "#CC9A70"), (ring_i, "#A08468"), (dot, "#CCB078"), (dia, "#B89C7C")):
        out = _ink(out, mask, c, 0.42)
    ink = np.clip(ring_o + ring_i + dot + dia, 0, 1)
    out = out * (1 + g[..., None] * 0.9)
    return np.clip(out, 0, 1), ink * 0.2


def paper_b(px: int, g: np.ndarray, seed: int):
    """Sage regency stripe on a 1/6 m repeat: the broad stripe only a shade darker than the ground."""
    u, v = _uv(px)
    aa = 3.0 / px
    rep = 3.0 / 18
    k = rep / 0.25
    x = (u % rep)
    stripe = _fill(0.04 * k, np.abs(x - rep / 2), aa)
    pin = _fill(0.003, np.abs(x - 0.02 * k), aa) + _fill(0.003, np.abs(x - (rep - 0.02 * k)), aa)
    lu = np.abs(x - rep / 2)
    lv = np.abs(((v + (np.floor(u / rep) % 2) * rep / 2) % rep) - rep / 2)
    loz = _fill(0.016 * k, lu + lv * 0.55, aa) * stripe
    out = np.broadcast_to(_rgb("#BCC2A8"), (px, px, 3)).copy()
    out = out * (1 - stripe[..., None]) + _rgb("#A7AF8F") * stripe[..., None]
    out = _ink(out, pin, "#E2DDC6", 0.7)
    out = _ink(out, loz, "#8E987A", 0.6)
    out = out * (1 + g[..., None] * 0.8)
    return np.clip(out, 0, 1), loz * 0.35 + stripe * 0.04


def floral(px: int, g: np.ndarray, seed: int):
    """A muted sprig on a 3/16 m half-drop: a dusty-pink five-petal flower with a mustard eye, two sage leaves, and a
    small bud in the gaps; inks well faded into the cream."""
    u, v = _uv(px)
    aa = 3.0 / px
    rep = 3.0 / 16
    col = np.floor(u / rep).astype(np.int32)
    vv = v + (col % 2) * rep / 2
    cu = (u % rep) - rep / 2
    cv = (vv % rep) - rep / 2
    r = np.sqrt(cu ** 2 + cv ** 2)
    th = np.arctan2(cv, cu)
    out = np.broadcast_to(_rgb("#E9E1CB"), (px, px, 3)).copy()
    petal_r = 0.024 * (0.62 + 0.38 * np.abs(np.cos(2.5 * th)))           # five rounded petals
    flower = _fill(0.0, r - petal_r, aa)
    eye = _fill(0.006, r, aa)
    # two leaves: ellipses down-left and down-right of the flower, on a short stem
    leaves = np.zeros_like(r)
    for sx, ang in ((-1, 0.6), (1, -0.6)):
        lx, ly = cu - sx * 0.022, cv + 0.026
        ca, sa = np.cos(ang), np.sin(ang)
        a1, b1 = lx * ca - ly * sa, lx * sa + ly * ca
        leaves = np.maximum(leaves, _fill(1.0, (a1 / 0.017) ** 2 + (b1 / 0.007) ** 2, 0.15))
    stem = _fill(0.0012, np.abs(cu), aa) * (cv < -0.01) * (cv > -0.045)
    # a bud in the half-drop's gap
    bu, bv = ((u + rep / 2) % rep) - rep / 2, ((vv + rep / 2) % rep) - rep / 2
    bud = _fill(0.006, np.sqrt(bu ** 2 + (bv * 1.4) ** 2), aa)
    out = _ink(out, np.clip(leaves + stem, 0, 1), "#A9B092", 0.55)
    out = _ink(out, flower, "#D2AFA6", 0.5)
    out = _ink(out, eye, "#C9A868", 0.55)
    out = _ink(out, bud, "#D2AFA6", 0.45)
    ink = np.clip(flower + leaves + bud, 0, 1)
    out = out * (1 + g[..., None] * 0.85)
    return np.clip(out, 0, 1), ink * 0.18


def geo(px: int, g: np.ndarray, seed: int):
    """A small trellis on a 1/8 m repeat: fine diagonals in warm grey on a pale stone ground, a dot at each crossing."""
    u, v = _uv(px)
    aa = 3.0 / px
    rep = 3.0 / 24
    a = ((u + v) % rep) - rep / 2
    b = ((u - v) % rep) - rep / 2
    line = np.maximum(_fill(0.0016, np.abs(a), aa), _fill(0.0016, np.abs(b), aa))
    cu, cv = (u % rep) - rep / 2, (v % rep) - rep / 2
    dot = _fill(0.0055, np.sqrt(cu ** 2 + cv ** 2), aa)
    out = np.broadcast_to(_rgb("#DED6C3"), (px, px, 3)).copy()
    out = _ink(out, line, "#B8AC92", 0.55)
    out = _ink(out, dot, "#9E9073", 0.6)
    out = out * (1 + g[..., None] * 0.85)
    return np.clip(out, 0, 1), np.clip(line + dot, 0, 1) * 0.15


def anaglypta(px: int, g: np.ndarray, seed: int):
    """Embossed paper painted white (the 1960s cover for tired plaster): a raised quatrefoil and bead pattern on a 3/20 m
    repeat. The colour is one white; the pattern lives in the height (a strong relief), with a trace of dirt settled in
    the hollows."""
    u, v = _uv(px)
    rep = 3.0 / 20
    cu, cv = (u % rep) - rep / 2, (v % rep) - rep / 2
    r = np.sqrt(cu ** 2 + cv ** 2)
    th = np.arctan2(cv, cu)
    lobe = 0.045 * (0.7 + 0.3 * np.cos(4 * th))
    quatre = _ss(0.006, 0.0, r - lobe) * (1 - _ss(0.022, 0.016, r) * 0.6)     # a raised rim round a softer centre
    du, dv = ((u + rep / 2) % rep) - rep / 2, ((v + rep / 2) % rep) - rep / 2
    bead = _ss(0.012, 0.004, np.sqrt(du ** 2 + dv ** 2))
    h = np.clip(quatre + bead * 0.8, 0, 1)
    out = np.broadcast_to(_rgb("#ECE8DE"), (px, px, 3)).copy()
    hollow = 1 - _ss(0.0, 0.3, h)
    out = out * (1 - hollow[..., None] * 0.035)
    out = out * (1 + g[..., None] * 0.5)
    return np.clip(out, 0, 1), h * 0.9


def retro(px: int, g: np.ndarray, seed: int):
    """The bold 1970s print, for one room: quarter circles of chocolate, orange and mustard bands turned tile by tile
    (0.3 m tiles, 10 across), on cream. Still faded a little, not a poster."""
    u, v = _uv(px)
    aa = 3.0 / px
    rep = 0.3
    ci, ri = np.floor(u / rep).astype(np.int32), np.floor(v / rep).astype(np.int32)
    fu, fv = (u % rep) / rep, (v % rep) / rep
    turn = (ci + 2 * ri) % 4                                  # which corner the arcs centre on
    cx = np.where((turn == 1) | (turn == 2), 1.0, 0.0)
    cy = np.where(turn >= 2, 1.0, 0.0)
    d = np.sqrt((fu - cx) ** 2 + (fv - cy) ** 2) * rep
    out = np.broadcast_to(_rgb("#E7D5AE"), (px, px, 3)).copy()
    bands = (("#5C3B24", 0.27, 0.3), ("#C76A2E", 0.205, 0.255), ("#D6A246", 0.14, 0.19), ("#5C3B24", 0.075, 0.125))
    ink = np.zeros_like(d)
    for c, r0, r1 in bands:
        m = _fill(r1, d, aa) - _fill(r0, d, aa)
        out = _ink(out, m, c, 0.82)
        ink += m
    dot = _fill(0.03, d, aa)
    out = _ink(out, dot, "#C76A2E", 0.82)
    out = out * (1 + g[..., None] * 0.9)
    return np.clip(out, 0, 1), np.clip(ink + dot, 0, 1) * 0.22


def emulsion(px: int, g: np.ndarray, seed: int):
    out = np.broadcast_to(_rgb("#E8DFCB"), (px, px, 3)).copy()
    out = out * (1 + g[..., None] * 0.6)
    return np.clip(out, 0, 1), np.zeros((px, px), np.float32)


def ceiling(px: int, g: np.ndarray, seed: int):
    """White emulsion with a faint stipple (the plasterer's float), nothing else."""
    out = np.broadcast_to(_rgb("#EEEAE0"), (px, px, 3)).copy()
    out = out * (1 + g[..., None] * 0.5)
    return np.clip(out, 0, 1), np.clip(g * 2, -0.2, 0.2)


def seams(px: int, rep_m: float = 0.5) -> np.ndarray:
    """Butt joints between the rolls (every rep_m across): a hairline, barely there on a cared-for wall."""
    u, _ = _uv(px)
    return np.exp(-(((u + 1e-4) % rep_m) / 0.0025) ** 2) + np.exp(-((rep_m - (u % rep_m)) / 0.0025) ** 2)


PAPERS = {"HarrowWallFlat": paper_a, "HarrowWallPaperB": paper_b, "HarrowWallPaint": emulsion, "HarrowWallFloral": floral,
          "HarrowWallGeo": geo, "HarrowWallAnaglypta": anaglypta, "HarrowWallRetro": retro}
"""Which seam spacing (roll width, metres) each paper hangs at; it divides 3 m."""
SEAMS = {"HarrowWallPaperB": 0.75, "HarrowWallRetro": 0.6}
