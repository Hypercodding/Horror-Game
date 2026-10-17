"""The flats' wallpapers and emulsion (Tomorrow's Files, owner review 2026-10-17: Today must look like homes people keep,
not the sanatorium). Patterns are drawn by script in metres on the wall (U across, V = height in the storey, both 0..3 m
over one tile), printed onto a scan's paper grain. Every repeat divides 3 m, so a tile wraps without a seam.

    paper_a  1970s geometric: cream ground, orange and brown rings, a mustard dot, half-drop on a 0.5 m repeat (2B)
    paper_b  sage regency stripe with a cream pinstripe and a small flock lozenge
    emulsion plain magnolia emulsion over lining paper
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


def paper_a(px: int, g: np.ndarray, seed: int):
    """Returns (albedo, height) for the geometric paper."""
    u, v = _uv(px)
    aa = 3.0 / px
    rep = 0.25                                              # 12 across a 3 m tile: a domestic scale, not a poster
    col = (np.floor(u / rep)).astype(np.int32)
    vv = v + (col % 2) * rep / 2                            # half-drop
    cu = (u % rep) - rep / 2
    cv = (vv % rep) - rep / 2
    d = np.sqrt(cu ** 2 + cv ** 2)
    ground = _rgb("#E6D8B8")
    out = np.broadcast_to(ground, (px, px, 3)).copy()
    ring_o = _fill(0.082, d, aa) - _fill(0.066, d, aa)
    ring_i = _fill(0.05, d, aa) - _fill(0.038, d, aa)
    dot = _fill(0.017, d, aa)
    # a small diamond between the medallions (the gaps of the half-drop)
    du = np.abs(((u + rep / 2) % rep) - rep / 2)
    dv = np.abs(((vv + rep / 2) % rep) - rep / 2)
    dia = _fill(0.022, du + dv * 1.6, aa) * (1 - _fill(0.1, d, aa))
    for mask, c in ((ring_o, "#C98450"), (ring_i, "#8A6646"), (dot, "#C9A458"), (dia, "#A88058")):
        # screen-printed ink, faded by ten years of daylight, the paper grain coming through
        out = out * (1 - mask[..., None] * 0.7) + _rgb(c) * mask[..., None] * 0.7
    ink = np.clip(ring_o + ring_i + dot + dia, 0, 1)
    out = out * (1 + g[..., None] * 0.9)
    return np.clip(out, 0, 1), ink * 0.25


def paper_b(px: int, g: np.ndarray, seed: int):
    u, v = _uv(px)
    aa = 3.0 / px
    rep = 0.25                                              # 12 per tile
    x = (u % rep)
    ground = _rgb("#B7BEA0")
    stripe = _fill(0.04, np.abs(x - rep / 2), aa)          # the broad darker stripe
    pin = _fill(0.0035, np.abs(x - 0.02), aa) + _fill(0.0035, np.abs(x - (rep - 0.02)), aa)
    lu = np.abs(x - rep / 2)
    lv = np.abs(((v + (np.floor(u / rep) % 2) * 0.125) % 0.25) - 0.125)
    loz = _fill(0.018, lu + lv * 0.55, aa) * stripe
    out = np.broadcast_to(ground, (px, px, 3)).copy()
    out = out * (1 - stripe[..., None]) + _rgb("#8E9A78") * stripe[..., None]
    out = out * (1 - pin[..., None]) + _rgb("#E4DEC4") * pin[..., None]
    out = out * (1 - loz[..., None]) + _rgb("#6F7A5C") * loz[..., None]
    out = out * (1 + g[..., None] * 0.8)
    return np.clip(out, 0, 1), loz * 0.4 + stripe * 0.05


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


PAPERS = {"HarrowWallFlat": paper_a, "HarrowWallPaperB": paper_b, "HarrowWallPaint": emulsion}
