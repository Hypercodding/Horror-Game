"""Floor plans for Harrow Court (research/31_TOMORROWS_FILES.md §3.1), drawn to scale as SVG.

    tools/.venv/bin/python -m tools.hl.harrow_plans --out docs/tomorrow/plans

One file per level (plan_B, plan_G, plan_1, plan_2, plan_3, plan_R). The layout here is the design's source; the game's
data/maps/harrow_court.yaml will be generated from the same numbers in phase P2. Metres, x east, y south (north at top).
"""
from __future__ import annotations

import argparse
from pathlib import Path

W, D = 26.0, 15.0              # footprint
WALL = 0.3                     # outer wall
COR_Y0, COR_Y1 = 6.6, 8.4      # corridor band (1.8 m)
CORE_X0, CORE_X1 = 10.5, 15.5  # stair/lift core
S = 34.0                       # px per metre
PAD = 70

PAPER, INK, MUTED, ACCENT, RED, HATCH = "#efe9dc", "#2a2622", "#8a8176", "#b0781e", "#a8322a", "#d8d0c1"


def flat_rooms(x0: float, y0: float, x1: float, y1: float, corridor_below: bool, core_west: bool):
    """A flat's rooms (kitchen beside the core, where the dumbwaiter hatch is). Returns [(name, x0, y0, x1, y1)]."""
    w, d = x1 - x0, y1 - y0

    def r(name, a, b, c, e):            # local (a..c across from the core side, b..e from the outer wall)
        ax0 = x1 - c if core_west is False else x0 + a
        ax1 = x1 - a if core_west is False else x0 + c
        if core_west is False:
            ax0, ax1 = x0 + (w - c), x0 + (w - a)
        if corridor_below:
            ay0, ay1 = y0 + b, y0 + e
        else:
            ay0, ay1 = y1 - e, y1 - b
        return (name, min(ax0, ax1), ay0, max(ax0, ax1), ay1)

    # 'a' runs from the core wall outward; the kitchen sits against the core
    return [
        r("Kitchen", 0.0, d - 2.9, 3.7, d),
        r("Bedroom", 0.0, 0.0, 3.7, d - 2.9),
        r("Hall", 3.7, d - 2.5, 6.2, d),
        r("Bath", 3.7, 1.6, 6.2, d - 2.5),
        r("Box", 3.7, 0.0, 6.2, 1.6),
        r("Living", 6.2, 0.0, w, d),
    ]


def flats():
    n0, n1 = WALL, COR_Y0
    s0, s1 = COR_Y1, D - WALL
    return {
        "A": (WALL, n0, CORE_X0, n1, True, False),    # north-west: core to the east
        "B": (CORE_X1, n0, W - WALL, n1, True, True),  # north-east: core to the west
        "C": (WALL, s0, CORE_X0, s1, False, False),
        "D": (CORE_X1, s0, W - WALL, s1, False, True),
    }


def core_items(level: str):
    items = [("Stair", 10.7, 0.5, 13.8, 6.3, "stair")]
    items.append(("Lift", 14.0, 4.7, 15.3, 6.3, "lift"))
    items.append(("Dumbwaiter", 14.6, 3.8, 15.3, 4.5, "shaft"))   # beside the kitchens (its hatch opens into 2B's)
    items.append(("Chute", 14.6, 2.6, 15.3, 3.3, "shaft"))
    return items


LEVELS = {
    "B": dict(title="Basement", flats={
        "A": ("Boiler room", "coke boiler · gauges · loud and warm (sound cover)"),
        "B": ("Laundry", "mangles · washing lines · MILK-CRATE STORE (case clue)"),
        "C": ("Storage cages", "one padlocked cage per flat · 3D's cage: darkroom chemicals"),
        "D": ("Bin store", "rubbish chute ends here · back door to the yard (exit)"),
    }, core_note="Lift pit + motor hatch — the Echo rests here (tomorrow)", south_core="Riser / pumps", open=set("ABCD")),
    "G": dict(title="Ground floor", flats={
        "A": ("G1 Porter's flat", "Ade Okafor · key board with every spare key"),
        "B": ("G2 Residents' lounge", "TV · card tables · Christmas tree left up in March"),
        "C": ("G3", "locked — a TV through the door"),
        "D": ("G4", "locked — a dog barks"),
    }, core_note="LOBBY: porter's desk + CCTV tape · brass mailboxes · notice board", south_core="Street door + buzzer", open=set("AB")),
    "1": dict(title="First floor", flats={
        "A": ("1A Mrs Rook", "81 · peephole · sees everything · ally at trust ≥ 2"),
        "B": ("1B Empty — renovation", "dust sheets · bath on its side · wall cavity to the shaft"),
        "C": ("1C The Pryces", "young couple · arguments cover noise · witnesses"),
        "D": ("1D", "locked"),
    }, core_note="Lift stuck between 1 and 2 (tomorrow)", south_core="Riser · fire hose", open=set("ABC")),
    "2": dict(title="Second floor — the case floor", flats={
        "A": ("2A Mr Hurst", "piano at 22:00 (a clock) · heard 'a hatch' before"),
        "B": ("2B THE VALES (victim)", "kitchen = the scene · dumbwaiter hatch · police tape (tomorrow)"),
        "C": ("2C", "locked"),
        "D": ("2D Night nurse", "out until 23:10 — her return is a complication"),
    }, core_note="Dumbwaiter hatch opens into 2B's kitchen", south_core="Riser · fire hose", open=set("ABD"), hero="B"),
    "3": dict(title="Third floor", flats={
        "A": ("3A", "locked"),
        "B": ("3B", "locked — a baby cries at 22:30 (a clock)"),
        "C": ("3C", "locked"),
        "D": ("3D Dennis Harker", "photographer · DARKROOM in the bathroom · contact sheets"),
    }, core_note="Stair continues to the roof", south_core="Riser · fire hose", open=set("D"), hero="D"),
    "R": dict(title="Roof", flats={
        "A": ("Water tanks", "two galvanised tanks on steel stands"),
        "B": ("Lift motor room", "winding gear · the Echo's second rest"),
        "C": ("Washing lines", "open roof · harbour view to the south"),
        "D": ("Parapet walk", "low parapet · the city below"),
    }, core_note="Stair head + roof door", south_core="Roof hatch", open=set("ABCD")),
}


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
        if is_open and level in ("1", "2", "3", "G") and not (level == "G" and key == "B"):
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
            # front door on the corridor wall
            dx = (x0 + x1) / 2 + (1.3 if core_west else -2.2)
            o.append(door(dx, COR_Y0 if cor_below else COR_Y1))
        # space label: in the living room for detailed flats, centred otherwise
        cy = (y0 + y1) / 2
        detailed = is_open and level in ("1", "2", "3", "G") and not (level == "G" and key == "B")
        if detailed:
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
        o.append(door(12.2, D, True, 1.6))
    if level == "B":
        o.append(door(22.0, D, True, 1.0))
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
