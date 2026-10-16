"""Floor plans for Harrow Court (research/31_TOMORROWS_FILES.md §3.1), drawn to scale as SVG.

    tools/.venv/bin/python -m tools.hl.harrow_plans --out docs/tomorrow/plans

One file per level (plan_B, plan_G, plan_1, plan_2, plan_3, plan_R). The numbers live in harrow_layout.py, which also
generates the game's data/maps/harrow_court.yaml (harrow_map.py), so the plans and the map cannot drift.
Metres, x east, y south (north at top).
"""
from __future__ import annotations

import argparse
from pathlib import Path

from tools.hl.harrow_layout import (  # the layout's one source (shared with harrow_map.py)
    CORE_X0, CORE_X1, COR_Y0, COR_Y1, D, LEVELS, STREET_DOOR, W, WALL, YARD_DOOR, core_items, detailed, flat_rooms,
    flats, front_door,
)

S = 34.0                       # px per metre
PAD = 70

PAPER, INK, MUTED, ACCENT, RED, HATCH = "#efe9dc", "#2a2622", "#8a8176", "#b0781e", "#a8322a", "#d8d0c1"


def esc(s: str) -> str:
    return s.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")


def X(m: float) -> float:
    return PAD + m * S


def Y(m: float) -> float:
    return PAD + 30 + m * S


def rect(x0, y0, x1, y1, fill="none", stroke=INK, sw=1.4, extra=""):
    return f'<rect x="{X(x0):.1f}" y="{Y(y0):.1f}" width="{(x1-x0)*S:.1f}" height="{(y1-y0)*S:.1f}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}" {extra}/>'


def text(x, y, s, size=11, fill=INK, anchor="middle", weight="400", style=""):
    lines = s.split("\n")
    out = []
    for i, ln in enumerate(lines):
        out.append(f'<text x="{x:.1f}" y="{y + i * (size + 2):.1f}" font-family="Barlow Condensed, Arial Narrow, sans-serif" '
                   f'font-size="{size}" fill="{fill}" text-anchor="{anchor}" font-weight="{weight}" {style}>{esc(ln)}</text>')
    return "".join(out)


def door(x, y, horizontal=True, w=0.9):
    """A door gap with a swing arc on a wall line at (x, y)."""
    if horizontal:
        return (f'<line x1="{X(x):.1f}" y1="{Y(y):.1f}" x2="{X(x + w):.1f}" y2="{Y(y):.1f}" stroke="{PAPER}" stroke-width="4"/>'
                f'<path d="M{X(x):.1f},{Y(y):.1f} A{w*S:.1f},{w*S:.1f} 0 0,1 {X(x + w):.1f},{Y(y) - w*S:.1f}" fill="none" stroke="{MUTED}" stroke-width="0.8"/>'
                f'<line x1="{X(x):.1f}" y1="{Y(y):.1f}" x2="{X(x):.1f}" y2="{Y(y) - w*S:.1f}" stroke="{MUTED}" stroke-width="0.8"/>')
    return (f'<line x1="{X(x):.1f}" y1="{Y(y):.1f}" x2="{X(x):.1f}" y2="{Y(y + w):.1f}" stroke="{PAPER}" stroke-width="4"/>')


def stair_svg(x0, y0, x1, y1):
    out = [rect(x0, y0, x1, y1, fill="#e6dfd0")]
    mid = (x0 + x1) / 2
    out.append(f'<line x1="{X(mid):.1f}" y1="{Y(y0+0.4):.1f}" x2="{X(mid):.1f}" y2="{Y(y1):.1f}" stroke="{INK}" stroke-width="1"/>')
    n = 14
    for i in range(n + 1):
        yy = y0 + 0.4 + (y1 - y0 - 0.4) * i / n
        out.append(f'<line x1="{X(x0):.1f}" y1="{Y(yy):.1f}" x2="{X(x1):.1f}" y2="{Y(yy):.1f}" stroke="{MUTED}" stroke-width="0.6"/>')
    out.append(f'<path d="M{X(x0+0.6):.1f},{Y(y1-0.4):.1f} L{X(x0+0.6):.1f},{Y(y0+0.9):.1f}" stroke="{ACCENT}" stroke-width="1.4" marker-end="url(#arr)"/>')
    out.append(f'<path d="M{X(x1-0.6):.1f},{Y(y0+0.9):.1f} L{X(x1-0.6):.1f},{Y(y1-0.4):.1f}" stroke="{ACCENT}" stroke-width="1.4" marker-end="url(#arr)"/>')
    return "".join(out)


def plan(level: str) -> str:
    L = LEVELS[level]
    w_px, h_px = int(PAD * 2 + W * S), int(PAD * 2 + 30 + D * S + 150)
    o = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w_px} {h_px}" width="{w_px}" height="{h_px}">',
         f'<defs><pattern id="hatch" width="8" height="8" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><line x1="0" y1="0" x2="0" y2="8" stroke="{HATCH}" stroke-width="3"/></pattern>'
         f'<marker id="arr" markerWidth="8" markerHeight="8" refX="4" refY="4" orient="auto"><path d="M0,0 L8,4 L0,8 z" fill="{ACCENT}"/></marker></defs>',
         f'<rect width="100%" height="100%" fill="{PAPER}"/>',
         text(PAD, PAD - 18, f"HARROW COURT · {L['title'].upper()}", 22, INK, "start", "700"),
         text(PAD, PAD + 2, "Plan to scale · 26 × 15 m · north at top · Tomorrow's Files, case 1 'The Kitchen at 2B'", 12, MUTED, "start")]
    # outer wall
    o.append(rect(0, 0, W, D, fill="none", sw=WALL * S))
    if level == "R":
        o.append(rect(WALL, WALL, W - WALL, D - WALL, fill="#e2dccd", sw=0.8))
    # corridor
    if level != "R":
        o.append(rect(WALL, COR_Y0, W - WALL, COR_Y1, fill="#e6dfd0", sw=1))
        o.append(text(X(5.2), Y((COR_Y0 + COR_Y1) / 2) + 4, "CORRIDOR" if level not in ("G", "B") else ("LOBBY" if level == "G" else "PASSAGE"), 12, MUTED))
        o.append(text(X(20.8), Y((COR_Y0 + COR_Y1) / 2) + 4, "CORRIDOR" if level not in ("G", "B") else ("LOBBY" if level == "G" else "PASSAGE"), 12, MUTED))
    # flats / spaces
    for key, (x0, y0, x1, y1, cor_below, core_west) in flats().items():
        name, note = L["flats"][key]
        is_open = key in L["open"]
        hero = L.get("hero") == key
        fill = "#f6f1e6" if is_open else "url(#hatch)"
        o.append(rect(x0, y0, x1, y1, fill=fill, stroke=RED if hero else INK, sw=3 if hero else 2))
        if detailed(level, key):
            for rn, a0, b0, a1, b1 in flat_rooms(x0, y0, x1, y1, cor_below, core_west):
                o.append(rect(a0, b0, a1, b1, fill="none", stroke=INK, sw=0.9))
                lab = rn
                if rn == "Living":
                    o.append(text((X(a0) + X(a1)) / 2, Y(b1) - 10, "Living", 10.5, INK))
                    continue
                if hero and rn == "Kitchen" and level == "2":
                    lab = "KITCHEN\n(the scene)"
                if level == "3" and key == "D" and rn == "Bath":
                    lab = "DARKROOM"
                o.append(text((X(a0) + X(a1)) / 2, (Y(b0) + Y(b1)) / 2 + 4, lab, 10.5, RED if (hero and rn == "Kitchen" and level == "2") or lab == "DARKROOM" else INK, weight="600" if lab != rn else "400"))
            # front door on the corridor wall, into the hall
            fx, fy = front_door(key)
            o.append(door(fx - 0.45, fy))
        # space label: in the living room for detailed flats, centred otherwise
        cy = (y0 + y1) / 2
        if detailed(level, key):
            liv = [r for r in flat_rooms(x0, y0, x1, y1, cor_below, core_west) if r[0] == "Living"][0]
            lx, lw = (X(liv[1]) + X(liv[3])) / 2, (liv[3] - liv[1]) * S
            o.append(text(lx, Y(liv[2]) + 22, name, 12.5, RED if hero else INK, weight="700"))
            words, line, lines = note.split(" "), "", []
            for wd in words:
                if len(line) + len(wd) > max(14, int(lw / 5.6)):
                    lines.append(line.strip()); line = ""
                line += wd + " "
            lines.append(line.strip())
            o.append(text(lx, Y(liv[2]) + 40, "\n".join(lines), 9.5, MUTED))
        else:
            o.append(text(X((x0 + x1) / 2), Y(cy) - 4, name, 13, RED if hero else INK, weight="700"))
            o.append(text(X((x0 + x1) / 2), Y(cy) + 13, note, 9.5, MUTED))
    # core
    if level != "R":
        o.append(rect(CORE_X0, WALL, CORE_X1, COR_Y0, fill="#ebe4d6", sw=1.6))
        o.append(rect(CORE_X0, COR_Y1, CORE_X1, D - WALL, fill="#ebe4d6", sw=1.6))
        o.append(text(X((CORE_X0 + CORE_X1) / 2), Y(10.9), L["south_core"], 11, INK, weight="600"))
    else:
        o.append(rect(CORE_X0, WALL, CORE_X1, COR_Y0, fill="#ebe4d6", sw=1.6))
    for nm, x0, y0, x1, y1, kind in core_items(level):
        if level == "R" and kind != "stair" and nm != "Lift":
            continue
        if kind == "stair":
            o.append(stair_svg(x0, y0, x1, y1))
            o.append(text((X(x0) + X(x1)) / 2, Y(y0) + 14, "STAIR", 11, INK, weight="700"))
        else:
            o.append(rect(x0, y0, x1, y1, fill="#cfc6b5" if kind == "lift" else "#bdb3a1", sw=1.2))
            o.append(f'<line x1="{X(x0):.1f}" y1="{Y(y0):.1f}" x2="{X(x1):.1f}" y2="{Y(y1):.1f}" stroke="{INK}" stroke-width="0.7"/>'
                     f'<line x1="{X(x1):.1f}" y1="{Y(y0):.1f}" x2="{X(x0):.1f}" y2="{Y(y1):.1f}" stroke="{INK}" stroke-width="0.7"/>')
            if kind == "lift":
                o.append(f'<rect x="{X((x0+x1)/2)-13:.1f}" y="{Y((y0+y1)/2)-9:.1f}" width="26" height="13" fill="#cfc6b5"/>')
                o.append(text((X(x0) + X(x1)) / 2, (Y(y0) + Y(y1)) / 2 + 2, nm, 9.5, INK, weight="600"))
            else:
                o.append(text(X(x0) - 3, (Y(y0) + Y(y1)) / 2 + 3, nm, 9, INK, anchor="end"))
    if level == "G":
        o.append(door(STREET_DOOR[0], D, True, STREET_DOOR[1]))
    if level == "B":
        o.append(door(YARD_DOOR[0], D, True, YARD_DOOR[1]))
    # notes, scale, north
    ny = Y(D) + 34
    o.append(text(PAD, ny, "CORE · " + L["core_note"], 12, ACCENT, "start", "600"))
    sx = PAD
    o.append(f'<rect x="{sx}" y="{ny+22}" width="{5*S}" height="6" fill="{INK}"/><rect x="{sx+5*S}" y="{ny+22}" width="{5*S}" height="6" fill="none" stroke="{INK}"/>')
    o.append(text(sx, ny + 46, "0", 10, MUTED, "start") + text(sx + 5 * S, ny + 46, "5 m", 10, MUTED) + text(sx + 10 * S, ny + 46, "10 m", 10, MUTED))
    nx = PAD + W * S - 20
    o.append(f'<path d="M{nx},{ny+40} L{nx},{ny+8}" stroke="{INK}" stroke-width="2" marker-end="url(#arr)"/>' + text(nx, ny + 56, "N", 12, INK, weight="700"))
    o.append(text(PAD, ny + 70, "Hatched = locked flat (life heard through the door) · red = case location · arrows = stair up/down", 10.5, MUTED, "start"))
    o.append("</svg>")
    return "".join(o)


def main(argv=None) -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default="docs/tomorrow/plans")
    a = ap.parse_args(argv)
    out = Path(a.out)
    out.mkdir(parents=True, exist_ok=True)
    for lv in LEVELS:
        (out / f"plan_{lv}.svg").write_text(plan(lv), encoding="utf-8")
    print(f"harrow_plans: {len(LEVELS)} plans -> {out}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
