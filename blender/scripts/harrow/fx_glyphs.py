"""A small stroke alphabet (own work, no font files): numerals and the capitals the props need (evidence markers 1-6, the
lift's floor dial B G 1 2 3, the OUT OF ORDER card), laid as flat ribbons of geometry on a face so they stay sharp at
any texture size. Glyphs live in a 0.6 x 1.0 cell (u right, v up)."""
from __future__ import annotations

import math

from mathutils import Vector


def _arc(cx, cy, rx, ry, a0, a1, n=10):
    return [(cx + rx * math.cos(math.radians(a0 + (a1 - a0) * k / n)), cy + ry * math.sin(math.radians(a0 + (a1 - a0) * k / n)))
            for k in range(n + 1)]


GLYPHS = {
    "0": [_arc(0.3, 0.5, 0.26, 0.48, 0, 360, 20)],
    "1": [[(0.14, 0.78), (0.33, 1.0), (0.33, 0.0)], [(0.12, 0.0), (0.54, 0.0)]],
    "2": [_arc(0.3, 0.72, 0.25, 0.26, 160, -10, 9) + [(0.04, 0.0), (0.58, 0.0)]],
    "3": [_arc(0.29, 0.76, 0.23, 0.24, 150, -90, 9), _arc(0.29, 0.27, 0.27, 0.27, 90, -150, 10)],
    "4": [[(0.45, 0.0), (0.45, 1.0), (0.03, 0.3), (0.6, 0.3)]],
    "5": [[(0.55, 1.0), (0.12, 1.0), (0.08, 0.56)] + _arc(0.3, 0.32, 0.28, 0.32, 135, -150, 10)],
    "6": [[(0.5, 0.98), (0.18, 0.62)] + _arc(0.31, 0.3, 0.27, 0.3, 150, -210, 16)],
    "B": [[(0.08, 0.0), (0.08, 1.0), (0.34, 1.0)] + _arc(0.34, 0.76, 0.22, 0.24, 90, -90, 8) + [(0.08, 0.52)],
          [(0.08, 0.52), (0.37, 0.52)] + _arc(0.37, 0.26, 0.24, 0.26, 90, -90, 8) + [(0.08, 0.0)]],
    "G": [_arc(0.32, 0.5, 0.28, 0.5, 45, 330, 14) + [(0.6, 0.4), (0.36, 0.4)]],
    "O": [_arc(0.3, 0.5, 0.29, 0.5, 0, 360, 20)],
    "U": [[(0.05, 1.0), (0.05, 0.3)] + _arc(0.3, 0.3, 0.25, 0.3, 180, 360, 8) + [(0.55, 1.0)]],
    "T": [[(0.0, 1.0), (0.6, 1.0)], [(0.3, 1.0), (0.3, 0.0)]],
    "F": [[(0.56, 1.0), (0.08, 1.0), (0.08, 0.0)], [(0.08, 0.52), (0.46, 0.52)]],
    "R": [[(0.08, 0.0), (0.08, 1.0), (0.34, 1.0)] + _arc(0.34, 0.74, 0.24, 0.26, 90, -90, 8) + [(0.08, 0.48)],
          [(0.3, 0.48), (0.58, 0.0)]],
    "D": [[(0.08, 0.0), (0.08, 1.0), (0.22, 1.0)] + _arc(0.22, 0.5, 0.34, 0.5, 90, -90, 12) + [(0.08, 0.0)]],
    "E": [[(0.55, 1.0), (0.08, 1.0), (0.08, 0.0), (0.55, 0.0)], [(0.08, 0.52), (0.44, 0.52)]],
    " ": [],
}


def ribbon(m, pts2, origin, U, V, N, width, lift=0.0005):
    """A flat stroke of `width` along 2D points mapped by origin + u*U + v*V, raised `lift` along N (face normal)."""
    o, U, V, N = Vector(origin), Vector(U), Vector(V), Vector(N)
    P = [o + U * u + V * v + N * lift for (u, v) in pts2]
    for a, b in zip(P, P[1:]):
        d = b - a
        if d.length < 1e-6:
            continue
        side = N.cross(d).normalized() * (width / 2)
        ext = d.normalized() * (width * 0.45)          # overlap at the joints (no gaps)
        q = [a - side - ext, b - side + ext, b + side + ext, a + side - ext]
        m.face([tuple(x) for x in q], normal=tuple(N))


def text(m, s, origin, U, V, N, height, stroke=None, spacing=0.22, centre=True):
    """Lays the string s on a face: origin is its baseline middle (centre) or left; U along the line, V up, N out."""
    U, V = Vector(U).normalized(), Vector(V).normalized()
    adv = height * (0.6 + spacing)
    w_total = adv * len(s) - height * spacing
    start = Vector(origin) - U * (w_total / 2 if centre else 0.0)
    stroke = stroke or height * 0.13
    for i, ch in enumerate(s):
        o = start + U * (adv * i)
        for st in GLYPHS.get(ch, []):
            ribbon(m, [(u * height, v * height) for (u, v) in st], o, U, V, N, stroke)
