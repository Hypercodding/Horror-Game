"""Generate the printable tabletop kit in docs/tabletop/ from data/ (research/27 Day 19).

    tools/tabletop            write the HTML pages
    tools/tabletop --check    exit 1 if any page is out of date

Law names, tells, counters, clues, the map, items and director timings come from data/.
How each Law plays on paper comes from docs/tabletop/keeper_rules.yaml.
Every page is laid out for the area shared by A4 and US Letter (190 x 259 mm inside 10 mm margins).
"""
from __future__ import annotations

import argparse
import html
import random
import sys
from pathlib import Path

import yaml

from tools.hl.validate import ROOT

OUT = ROOT / "docs" / "tabletop"
KIT_VERSION = "v3"


EVENT_TEXT = {
    "lights_fail": ("Lights fail", "One lit or dim room within 2 rooms of a Warden goes dark until a Warden spends 1 action there."),
    "false_ping": ("False ping", "Put a Ping token in a room of your choice. Nobody placed it."),
    "radio_jam": ("Radio jam", "Radio clues cannot be searched this round. Say: \"Static floods every channel.\""),
    "door_slam": ("Door slam", "A loud noise in a room within 2 rooms of the monster. It counts as noise for every Law."),
    "distant_omen": ("Distant omen", "Describe something wrong, far away. Nothing else happens."),
    "nothing": ("Nothing", "Say nothing. Wait a few seconds before you carry on."),
}

E = html.escape
SEARCH_INSTRUMENTS = {"film_camera", "tape_recorder", "radio"}  # the start kit tools a clue can require


def _load_dir(folder: Path) -> dict[str, dict]:
    out = {}
    for p in sorted(folder.glob("*.yaml")):
        d = yaml.safe_load(p.read_text())
        out[d["id"]] = d
    return out


class Kit:
    def __init__(self, data_dir: Path = ROOT / "data", rules_path: Path = OUT / "keeper_rules.yaml"):
        self.laws = _load_dir(data_dir / "laws")
        self.items = _load_dir(data_dir / "items")
        self.director = _load_dir(data_dir / "director")["director.default"]   # the real match director (never casetest/looktest)
        self.map = _load_dir(data_dir / "maps")["map.saltmarsh_slice"]
        self.body = _load_dir(data_dir / "bodies")["body.matron"]
        rules = yaml.safe_load(rules_path.read_text())
        self.map_items: dict[str, list[str]] = rules.pop("_map_items", {})
        self.rules = rules
        missing = sorted(set(self.body["law_pool"]) - set(self.rules))
        if missing:
            raise SystemExit(f"keeper_rules.yaml has no entry for: {', '.join(missing)}")
        no_rite = sorted(l for l in self.body["law_pool"] if not self.rules[l].get("rite"))
        if no_rite:
            raise SystemExit(f"keeper_rules.yaml has no binding rite for: {', '.join(no_rite)}")
        self.law_ids = sorted(self.body["law_pool"])
        self.clue_codes = self._number_clues()
        self.clue_sockets, self.comp_sockets = self._number_sockets()

    # ---------- numbering shared by several sheets ----------

    def _number_clues(self) -> dict[str, str]:
        """Stable codes C01.. in a shuffled order so codes do not group by Law."""
        ids = [c["id"] for lid in self.law_ids for c in self.laws[lid]["clues"]]
        random.Random(19).shuffle(ids)
        return {cid: f"C{i + 1:02d}" for i, cid in enumerate(ids)}

    def _number_sockets(self):
        clue, comp = {}, {}
        n, letters = 1, iter("ABCDEFGJKLMNPQRTUVWXYZ")  # no H (hide), I, O, S (salt)
        for r in self.map["rooms"]:
            clue[r["id"]] = list(range(n, n + r.get("clue_sockets", 0)))
            n += r.get("clue_sockets", 0)
            comp[r["id"]] = [next(letters) for _ in range(r.get("component_sockets", 0))]
        return clue, comp

    def start_clue(self, lid: str) -> dict:
        """The hidden Law's one clue out at the start, also used as a decoy: its faintest searchable clue."""
        return min((c for c in self.laws[lid]["clues"] if c["type"] != "behaviour"), key=lambda c: c["strength"])

    def room_name(self, rid: str) -> str:
        return next(r["name"] for r in self.map["rooms"] if r["id"] == rid)

    def visibility(self, law: dict) -> str:
        return {"either": "can be hidden", "discoverable": "never hidden", "hidden_late": "always hidden"}[law["visibility"]]

    def rounds(self) -> dict[str, int]:
        t = self.director["timeline"]
        return {
            "dormant_until": max(1, round(t["safe_until_s"] / 60)) + 1,
            "reveal": round(t["hidden_law_reveal_s"] / 60),
            "finale": round(t["finale_from_s"] / 60),
            "overtime": round(t["overtime_from_s"] / 60),
            "end": round(t["overtime_from_s"] / 60) + 2,
        }


# ---------------- page shell ----------------

CSS = """
@page { margin: 10mm; }
* { box-sizing: border-box; }
html { -webkit-print-color-adjust: exact; print-color-adjust: exact; }
body { margin: 0; color: #1d1b18; background: #fff; font: 9pt/1.35 Georgia, "Iowan Old Style", "Times New Roman", serif; }
h1, h2, h3, .label, th, .sans { font-family: "Helvetica Neue", Helvetica, Arial, sans-serif; }
h1 { font-size: 15pt; margin: 0 0 2mm; letter-spacing: .01em; }
h2 { font-size: 10.5pt; margin: 3mm 0 1mm; text-transform: uppercase; letter-spacing: .06em; }
h3 { font-size: 9pt; margin: 2mm 0 .5mm; }
p { margin: 0 0 1.5mm; }
ul, ol { margin: 0 0 1.5mm; padding-left: 4.5mm; }
li { margin: 0 0 .6mm; }
.page { width: 190mm; height: 259mm; overflow: hidden; page-break-after: always; break-after: page; position: relative; }
.page:last-child { page-break-after: auto; break-after: auto; }
.sub { color: #6b655c; font-size: 8pt; }
.foot { position: absolute; bottom: 0; left: 0; right: 0; font: 7pt "Helvetica Neue", Arial, sans-serif; color: #8a847a; display: flex; justify-content: space-between; }
.cols { column-count: 2; column-gap: 6mm; }
.cols h2:first-child { margin-top: 0; }
.box { border: .3mm solid #1d1b18; padding: 2mm 2.5mm; margin: 0 0 2mm; break-inside: avoid; }
table { border-collapse: collapse; width: 100%; }
th, td { border: .25mm solid #9b958b; padding: .8mm 1.2mm; text-align: left; vertical-align: top; }
th { font-size: 7.5pt; background: #eeebe5; }
.grid { display: grid; gap: 0; }
.card { border: .25mm dashed #9b958b; padding: 3mm; overflow: hidden; position: relative; }
.label { font-size: 6.5pt; text-transform: uppercase; letter-spacing: .08em; color: #6b655c; }
.tag { display: inline-block; font: 6.5pt "Helvetica Neue", Arial, sans-serif; border: .25mm solid #1d1b18; padding: 0 1.2mm; border-radius: 1mm; margin-right: 1mm; text-transform: uppercase; letter-spacing: .05em; }
.tag.dark { background: #1d1b18; color: #fff; }
.write { border-bottom: .25mm solid #9b958b; height: 6mm; }
"""


def page(title: str, body: str, kit_note: str = "") -> str:
    return (f"<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\">"
            f"<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">"
            f"<title>{E(title)} · Hollow Laws tabletop</title><style>{CSS}</style></head><body>{body}</body></html>\n")


def sheet(inner: str, title: str, n: int, total: int) -> str:
    return (f"<section class=\"page\">{inner}<div class=\"foot\"><span>Hollow Laws · tabletop test {KIT_VERSION} · {E(title)}</span>"
            f"<span>generated by tools/tabletop · page {n}/{total}</span></div></section>")


def sheets(title: str, inners: list[str]) -> str:
    return page(title, "".join(sheet(x, title, i + 1, len(inners)) for i, x in enumerate(inners)))


def chunks(xs, n):
    return [xs[i:i + n] for i in range(0, len(xs), n)]


# ---------------- Law cards ----------------

def law_cards(k: Kit) -> str:
    cards = []
    for lid in k.law_ids:
        law, rule = k.laws[lid], k.rules[lid]
        tells = [t for t in (law["tells"].get("audio"), law["tells"].get("visual")) if t]
        counters = "".join(f"<li>{E(c['text'])}</li>" for c in law["counterplay"])
        vis = k.visibility(law)
        cards.append(
            f"<div class=\"card\"><div class=\"label\">Law · <span class=\"tag{' dark' if vis == 'always hidden' else ''}\">{vis}</span></div>"
            f"<h3 style=\"font-size:10pt;margin:1mm 0 1.5mm\">{E(law['name'])}</h3>"
            f"<div class=\"label\">Tell</div><p>{E(' '.join(tells))}</p>"
            f"<div class=\"label\">Counter</div><ul>{counters}</ul>"
            f"<div class=\"label\">Keeper</div><p style=\"font-size:7.5pt\">{E(rule['rule'])}</p>"
            f"<p style=\"font-size:7.5pt\"><b>Say:</b> {E(rule['say'])}</p>"
            f"<div class=\"label\">Binding rite · omen</div><p style=\"font-size:7.5pt\">{E(rule['rite'])} · <i>{E(law.get('late_tell', ''))}</i></p></div>")
    grid = "display:grid;grid-template-columns:repeat(2,95mm);grid-auto-rows:84mm"
    pages = [f"<div style=\"{grid}\">{''.join(c)}</div>" for c in chunks(cards, 6)]
    return sheets("Law cards", pages)


# ---------------- clue cards ----------------

def _wrap(text: str, width: float, size: float, shrink: float = 0.85) -> list[str]:
    """Greedy word wrap for SVG text; width in map units, ~0.55 em per character.
    Lines may shrink to `shrink` x size before wrapping."""
    per_line = max(4, int(width / (0.55 * size * shrink)))
    lines, cur = [], ""
    for w in text.split():
        if cur and len(cur) + 1 + len(w) > per_line:
            lines.append(cur)
            cur = w
        else:
            cur = f"{cur} {w}".strip()
    return lines + ([cur] if cur else [])


def shaft_text(k: "Kit") -> str:
    rooms = {r["id"]: r["name"] for r in k.map["rooms"]}
    return "; ".join(f"{rooms[d['a']]} ↔ {rooms[d['b']]}" for d in k.map["doors"] if d.get("kind") == "backstage")


def stars(strength: float) -> str:
    n = 1 if strength < 0.45 else 2 if strength < 0.6 else 3
    return "★" * n + "☆" * (3 - n)


def clue_cards(k: Kit) -> str:
    cards = []
    for cid, code in sorted(k.clue_codes.items(), key=lambda kv: kv[1]):
        lid, c = next((lid, c) for lid in k.law_ids for c in k.laws[lid]["clues"] if c["id"] == cid)
        witness = c["type"] == "behaviour"
        tags = []
        if witness:
            tags.append("<span class=\"tag dark\">witness · Keeper holds</span>")
        else:
            tags.append(f"<span class=\"tag\">{E(c['type'])}</span>")
        if c.get("instrument") in SEARCH_INSTRUMENTS and not witness:
            tags.append(f"<span class=\"tag\">needs {E(c['instrument'].replace('_', ' '))}</span>")
        if c.get("lone_only"):
            tags.append("<span class=\"tag\">alone only</span>")
        faint = " · faint: 2 actions" if (not witness and c["strength"] < 0.45) else ""
        when = f"<p class=\"sub\" style=\"position:absolute;bottom:2.5mm;left:3mm;right:3mm\">Give when: {E(k.rules[lid]['witness'])}</p>" if witness else ""
        cards.append(
            f"<div class=\"card\"><div class=\"label\" style=\"display:flex;justify-content:space-between\"><span>Clue {code}</span>"
            f"<span>{stars(c['strength'])}{faint}</span></div><div style=\"margin:1.5mm 0\">{''.join(tags)}</div>"
            f"<p style=\"font-size:9.5pt\">{E(c['text'])}</p>{when}</div>")
    dust = ["Dust and old paper. A dead moth. Nothing here.", "An empty drawer that smells of carbolic. Nothing here.",
            "A child's drawing of the building, every window black. Nothing useful.", "Rust, mould, a broken thermometer. Nothing here."]
    for i in range(DUST_CARDS):
        cards.append(f"<div class=\"card\"><div class=\"label\">Dust card</div><p style=\"font-size:9.5pt;margin-top:3mm\">{E(dust[i % len(dust)])}</p></div>")
    grid = "display:grid;grid-template-columns:repeat(3,63mm);grid-auto-rows:63mm"
    pages = [f"<div style=\"{grid}\">{''.join(c)}</div>" for c in chunks(cards, 12)]
    return sheets("Clue cards", pages)


# ---------------- map ----------------

def map_sheet(k: Kit) -> str:
    m = k.map
    rooms = {r["id"]: r for r in m["rooms"]}
    S = 3.6  # mm per metre

    def floor_svg(floor: int, x0: float, y0: float, w: float, h: float) -> str:
        pad = 1.5
        parts = [f"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{(w + 2 * pad) * S}mm\" height=\"{(h + 2 * pad) * S}mm\" "
                 f"viewBox=\"{x0 - pad} {y0 - pad} {w + 2 * pad} {h + 2 * pad}\" font-family=\"Helvetica Neue, Arial, sans-serif\">"]
        fill = {"lit": "#ffffff", "dim": "#e9e6e0", "dark": "#cfcac1"}
        for r in m["rooms"]:
            if r["floor"] != floor:
                continue
            x, y, rw, rh = r["rect"]
            parts.append(f"<rect x=\"{x}\" y=\"{y}\" width=\"{rw}\" height=\"{rh}\" fill=\"{fill[r.get('light', 'dim')]}\" stroke=\"#1d1b18\" stroke-width=\"0.25\"/>")
            marks = []
            if r.get("lair_candidate"):
                marks.append("LAIR?")
            if r["id"] == m["entry_room"]:
                marks.append("START / EXIT")
            if r["id"] == m["hub_room"]:
                marks.append("HUB")
            def on_edge(d):  # any door drawn on this floor whose marker touches this room
                px, py = d["pos"]
                same_floor = floor in (rooms[d["a"]]["floor"], rooms[d["b"]]["floor"])
                return same_floor and d.get("kind") != "backstage" and x - 0.5 <= px <= x + rw + 0.5 and y - 0.5 <= py <= y + rh + 0.5
            # text block, wrapped to the room width (Helvetica is ~0.55 em per character); indent past doors on the left wall
            ty = y + 0.4
            indent = 1.6 if any(on_edge(d) and abs(d["pos"][0] - x) < 0.6 and d["pos"][1] < y + 6 for d in m["doors"]) else 0.6
            tw = rw - indent - 0.6
            text_right = x + indent  # right edge of the widest text line
            info = [r.get("light", "dim")] + marks
            feats = [f"{k2.replace('_', ' ')}{'' if v == 1 else ' x' + str(v)}" for k2, v in r.get("features", {}).items()]
            if k.map_items.get(r["id"]):
                marks.append("ITEMS")
            for text, size, weight in [(r["name"], 1.15, 700), (" · ".join(info), 0.85, 400), (", ".join(feats), 0.85, 400)]:
                if not text:
                    continue
                for ln in _wrap(text, tw, size, shrink=0.7 if weight == 700 else 0.85):
                    fs = min(size, tw / (0.55 * max(1, len(ln))))
                    ty += fs * 1.15
                    text_right = max(text_right, x + indent + 0.55 * fs * len(ln))
                    parts.append(f"<text x=\"{x + indent}\" y=\"{ty:.2f}\" font-size=\"{fs:.2f}\" font-weight=\"{weight}\" "
                                 f"fill=\"{'#4a463f' if weight == 400 else '#1d1b18'}\">{E(ln)}</text>")
            # sockets: first free grid spots from the bottom-left, clear of doors, hides and the text block
            hide_pos = [(hd["pos"][0], max(hd["pos"][1], ty + 1.2)) for hd in r.get("hides", [])]  # keep H clear of the text
            avoid = [(*d["pos"], 4.0 if d.get("kind") == "stairs" else 1.8) for d in m["doors"] if on_edge(d)] + [(hx, hy, 1.3) for hx, hy in hide_pos]
            spots = []
            yy = y + rh - 1.0
            while yy - 0.8 > y + 0.3 and len(spots) < 8:
                xx = x + 1.2
                while xx + 0.8 < x + rw:
                    beside_text = yy - 0.8 <= ty + 0.3
                    if (not beside_text or xx - 0.8 > text_right + 0.3) and all((xx - ax) ** 2 + (yy - ay) ** 2 > rad ** 2 for ax, ay, rad in avoid):
                        spots.append((xx, yy))
                    xx += 1.75
                yy -= 1.75
            sockets = [("c", n) for n in k.clue_sockets[r["id"]]] + [("k", L) for L in k.comp_sockets[r["id"]]]
            if len(spots) < len(sockets):
                raise SystemExit(f"map: no room for {len(sockets)} sockets in {r['id']}")
            for (kind_, label), (sx, sy) in zip(sockets, spots):
                shape = (f"<circle cx=\"{sx}\" cy=\"{sy}\" r=\"0.75\"" if kind_ == "c" else
                         f"<rect x=\"{sx - 0.75}\" y=\"{sy - 0.75}\" width=\"1.5\" height=\"1.5\"")
                parts.append(f"{shape} fill=\"#fff\" stroke=\"#1d1b18\" stroke-width=\"0.15\"/>"
                             f"<text x=\"{sx}\" y=\"{sy + 0.3}\" font-size=\"0.85\" text-anchor=\"middle\">{label}</text>")
            for hx, hy in hide_pos:
                parts.append(f"<text x=\"{hx}\" y=\"{hy + 0.35}\" font-size=\"0.95\" text-anchor=\"middle\" font-weight=\"700\">H</text>")
        for d in m["doors"]:
            a, b = rooms[d["a"]], rooms[d["b"]]
            kind = d.get("kind", "door")
            x, y = d["pos"]
            if kind == "backstage":
                continue
            if a["floor"] != floor and b["floor"] != floor:
                continue
            if kind == "stairs":
                other = b if a["floor"] == floor else a
                here = a if a["floor"] == floor else b
                rx, _, rw_, _ = here["rect"]
                near_right = x > rx + rw_ / 2
                parts.append(f"<text x=\"{(x - 1.2) if near_right else (rx + 0.6)}\" y=\"{y - 1.0}\" font-size=\"0.75\" font-weight=\"700\" "
                             f"text-anchor=\"{'end' if near_right and rw_ > 6 else 'start'}\">stairs {'up' if other['floor'] > floor else 'down'}</text>")
                parts.append(f"<rect x=\"{x - 0.9}\" y=\"{y - 0.5}\" width=\"1.8\" height=\"1\" fill=\"#1d1b18\"/>")
                continue
            label = ""
            if d.get("salt_socket"):
                label = "S"
            if d.get("water_channel"):
                label = "≈" + ("N" if "north" in d["water_channel"] else "S")
            r = 0.9 if label else 0.55
            parts.append(f"<circle cx=\"{x}\" cy=\"{y}\" r=\"{r}\" fill=\"#fff\" stroke=\"#1d1b18\" stroke-width=\"{0.15 if kind == 'door' else 0.1}\" "
                         f"stroke-dasharray=\"{'0.3 0.2' if kind == 'opening' else 'none'}\"/>")
            if label:
                parts.append(f"<text x=\"{x}\" y=\"{y + 0.35}\" font-size=\"0.95\" text-anchor=\"middle\" font-weight=\"700\">{label}</text>")
        parts.append("</svg>")
        return "".join(parts)

    valves = "; ".join(f"{'north' if 'north' in v['id'] else 'south'} channel starts {'running' if v['default_on'] else 'dry'}" for v in m["valves"])
    legend = (
        "<div class=\"sub\" style=\"margin-top:2mm;column-count:2;column-gap:6mm\">"
        "<p><b>Shading</b> lit / dim / dark rooms. <b>Circles</b>: clue sockets (deal clue cards face down by number). "
        "<b>Squares</b>: relic sockets. <b>ITEMS</b>: see the item list. <b>H</b>: hide spots.</p>"
        "<p><b>Doors</b>: solid circle = door, dashed = open archway, <b>S</b> = salt door, <b>≈N/≈S</b> = water channel "
        f"(valves in the Hydrotherapy baths: {E(valves)}). <b>Stairs</b> link the floors and block view.</p>"
        "<p>Rooms are spaces: a Move goes through one door, archway or stairs. "
        "<b>In view</b> = same room, or the next room through a door or archway.</p></div>")
    item_list = "; ".join(f"<b>{E(k.room_name(rid))}</b>: {E(', '.join(names))}" for rid, names in k.map_items.items())
    legend = legend.replace("</div>", f"<p><b>Items</b> (public, any match): {item_list}.</p></div>", 1)
    f0 = floor_svg(0, 0, 0, 45, 36)
    f1 = floor_svg(1, 24, 0, 24, 18)
    inner = (f"<h1>{E(m['name'])}</h1><p class=\"sub\">{E(m['description'])}</p>"
             f"<h2>Ground floor</h2>{f0}<div style=\"display:flex;gap:6mm;align-items:flex-start\"><div><h2>First floor</h2>{f1}</div>"
             f"<div style=\"flex:1\">{legend}</div></div>")
    return sheets("Map", [inner])


# ---------------- rules (2 pages) ----------------

def rules(k: Kit) -> str:
    r = k.rounds()
    n_clue = sum(len(v) for v in k.clue_sockets.values())
    comp = [L for v in k.comp_sockets.values() for L in v]
    p1 = f"""
<h1>Hollow Laws — tabletop test {KIT_VERSION}</h1>
<p class="sub">3–5 players, about 45 minutes. Play it as horror: dim the lights, keep your voices low, let the Keeper's sounds land.</p>
<div class="cols">
<h2>The game</h2>
<p>One player is the <b>Keeper</b>: the monster (the Matron) and the director. Everyone else is a <b>Warden</b>. The Matron obeys three hidden
<b>Laws</b> from a pool of 12. Find clues, work out the Laws, survive her, <b>bind</b> her in her lair, then get out before the building comes down.
<b>Wardens win</b> if she is bound and at least one Warden reaches the Ambulance bay in time. <b>They lose</b> if every Warden is downed or an Echo,
or at the end of round {r['end']}.</p>

<h2>Setup (Keeper, in secret)</h2>
<ol>
<li><b>Laws.</b> Shuffle the Law cards; draw until you hold 3 that fit: never <i>hides among ordinary</i> with <i>moves only when no one is watching</i>.
Exactly one is the <b>hidden Law</b>; it must say “can be hidden” or “always hidden” (an “always hidden” Law must be it).</li>
<li><b>Clues.</b> Take the 3 Laws' clue cards (Keeper sheet key). Keep the <b>witness</b> cards. Deal face down onto random clue sockets (circles 1–{n_clue}):
the open Laws' other clues, the hidden Law's ◆ clue, and the ◆ clue of 2 Laws not in play (decoys). Put a <b>Dust card</b> on every empty socket. Lay faint clues <b>sideways</b> so Wardens can see they will take 2 actions.</li>
<li><b>Lair and relics.</b> Secretly pick one LAIR? room. Put the 3 identical <b>Relic</b> tokens face down on random relic sockets (squares {comp[0]}–{comp[-1]}).</li>
<li><b>Items</b> go in the rooms printed on the map. Wardens start in the Ambulance bay with camera, tape recorder, radio and flashlight
(<b>8 charges</b>). The Matron starts off the board, in the walls.</li>
</ol>

<h2>A round (about a minute)</h2>
<p><b>Wardens' phase:</b> in table order, each Warden takes 2 actions. Talk freely — everything said counts as said aloud. <b>Keeper phase:</b> see the back.</p>

<h2>Warden actions (1 action each)</h2>
<ul>
<li><b>Move</b> one room (door, archway, stairs; Wardens wade through water). <b>Sprint</b>: 2 rooms — loud, and not while injured.</li>
<li><b>Search</b> a face-down card in your room. In a dark room you need light: spend a flashlight charge or hold a lit candle.
Faint clues take 2 actions in a row by the same Warden (may carry into the next round). Photo, recording and radio clues need that instrument.</li>
<li><b>Take, drop or pass</b> an item or relic.</li>
<li><b>Hide</b> in a hide spot (H). She cannot target you — unless she saw you hide.</li>
<li><b>Watch</b>: until your next turn you watch her if she is in your room (or in the next room while you hold the mirror shard). Not two rounds running.</li>
<li><b>Inspect</b> a LAIR? room you are in (needs light if dark): the Keeper tells you whether it is her lair.</li>
<li><b>Use</b> a room or item: ring the bell · light a candle or sconce · lay salt · switch a valve (loud) · lock with the ward key ·
photograph a room in view · throw a bottle (a noise up to 2 rooms away; the bottle is gone) · fill the flask at running water.</li>
<li><b>Revive</b> a downed Warden in your room (they get up injured; she can't target them next Keeper phase).</li>
</ul>
<p><b>Noise</b>: sprint, bell, bottle, valve, shout, loud rites. Say “noise” when you make one.</p>

<h2>Marking Laws (free, once per round)</h2>
<p>The team names one Law. <b>Correct</b>: the Law card goes face up. <b>Wrong</b>: it is ruled out, she goes to Peak at once (2 more Peak phases if already
in Peak), and she hears the Warden who named it. <b>No third Law can be marked before the omen in round {r['reveal']}.</b></p>

<h2>Binding — the finale</h2>
<ol>
<li>With 3 Laws marked and 3 relics in the lair, Wardens in the lair perform the 3 marked Laws' <b>rites</b> in one Wardens' phase (1 action each; see each Law card). Rites outside the lair are wasted, but she still hears them.</li>
<li>The rites scream through the building: she goes to <b>Peak</b> and knows exactly where every Warden in the lair is. Her Laws still apply.</li>
<li>Next Wardens' phase, a Warden in the lair spends 1 action to <b>Seal</b>. If she is in the lair, she strikes the sealer first; if that downs them, the Seal fails.</li>
<li><b>Collapse:</b> 3 rounds to reach the Ambulance bay, even past round {r['end']}. You win only if the sealer, or a Warden who was in the lair at the Seal, gets out.</li>
</ol>

<h2>Hurt</h2>
<p>A <b>wind-up</b> on you resolves at her next Strike: be out of her room by then. A hit makes you <b>injured</b> (no sprinting); a second hit, <b>downed</b> (drop everything). Downed for 2 Keeper phases without a revive: you become an
<b>Echo</b> — no actions but one <b>Ping</b> a round (point at a room, say what is there). Echoes keep talking.</p>
</div>"""
    p2 = f"""
<h1>Keeper rules</h1>
<div class="cols">
<div class="box"><b>Fair, then relentless.</b> You see the whole board; she does not. She knows only Wardens <b>in view</b>, noises within 2 rooms
(shafts count), and where she last saw someone. Before each move ask: <i>could she know?</i> Inside that limit, hunt them. Your job is dread.</div>

<h2>Where she is</h2>
<p>Rounds 1–{r['dormant_until']}: in the walls, off the board. At the start of round {r['dormant_until'] + 1}, secretly place her in any room up to 2 from her lair that no
Warden has in view. Write her room every round. Show her figure only while a Warden has her in view (dark rooms block view from outside).
Never say where she is otherwise — use the <b>horror script</b> on the Keeper sheet.</p>

<h2>Keeper phase</h2>
<ol>
<li><b>Move.</b> Build-up: 1 room (2 if chasing someone she saw this round). Peak: 2 rooms. Relax: 1 room away from the Wardens she knows about.
She may stay put. She may use the shafts, but never leaves one into a room a Warden has in view.</li>
<li><b>Strike.</b> Each wound-up Warden who is in her room after she moves is hit; then remove every wind-up marker. A Warden who hid out of her sight is safe;
one who hid in front of her is not — she tears the hide open. Held in place by a Law, she still strikes in her own room.</li>
<li><b>Wind up</b> on one Warden she can see in her room (not in Relax): place the marker and say “she rears back”. They get one full turn to react.</li>
<li><b>Laws.</b> Apply every Law card. Say the tell whenever a Law acts where a Warden can see or hear it. Hand out witness cards as each card says.</li>
<li><b>Search a hide.</b> Once a Warden has hidden in a room she then entered without finding them, she may check one hide spot in her room each phase. Found: wind up on them at once.</li>
</ol>

<h2>The director</h2>
<ul>
<li><b>Arrival:</b> rounds 1–{r['dormant_until']}.</li>
<li><b>Build-up:</b> turn the 3-minute sand timer (playing by text: 2 rounds) and draw an event card.</li>
<li><b>Peak</b> when the sand runs out, a Warden is downed, or a Law is marked wrong: 2 Keeper phases at full speed. Say
<i>“{E(k.body['tells']['chase_audio'].split(';')[0])}.”</i></li>
<li><b>Relax:</b> 1 round — and make the silence feel wrong. Then Build-up again.</li>
<li><b>Round {r['reveal']}: the omen.</b> Read the hidden Law's omen (each omen fits 2–3 Laws). Its other clues replace Dust cards.
<b>Round {r['finale']}+:</b> no Relax. <b>Round {r['overtime']}+:</b> always Peak. <b>End of round {r['end']}:</b> the Wardens lose.</li>
</ul>

<h2>Binding and collapse</h2>
<p>A rite for a Law not in play, or outside the lair, does nothing, but she still hears it. <b>Inspect</b>: answer truthfully — “the cold here is wrong” in her lair,
“just a room” anywhere else. Once she is sealed, count the collapse aloud each round: “The ceiling groans.” “Plaster rains down.” “The floor gives.”
Each round, block one door with rubble — never the last way out.</p>

<h2>Voice Laws on paper</h2>
<p><i>Hunts the last speaker of her name</i> listens to the table itself. <i>Speaks with the last voice</i> uses the Lure. Both are rough stand-ins for voice chat.</p>
<p class="sub">Edge cases: see the Rulings sheet.</p>
</div>"""
    return sheets("Rules", [p1, p2])


# ---------------- Keeper sheet ----------------

def keeper_sheet(k: Kit) -> str:
    rows = []
    for lid in k.law_ids:
        law = k.laws[lid]
        start = k.start_clue(lid)
        codes = []
        for c in law["clues"]:
            code = k.clue_codes[c["id"]]
            mark = " (W)" if c["type"] == "behaviour" else (" ◆" if c is start else "")
            codes.append(f"{code}{mark}")
        rows.append(f"<tr><td>{E(law['name'])}</td><td>{k.visibility(law)}</td><td>{', '.join(codes)}</td></tr>")
    key = ("<table><tr><th>Law</th><th>Hidden?</th><th>Clue codes — W = witness (you hold it); ◆ = the hidden Law's start clue and the decoy clue</th></tr>"
           + "".join(rows) + "</table>")
    r = k.rounds()
    log_rows = "".join(f"<tr><td>{i}</td><td></td><td></td><td></td><td></td></tr>" for i in range(1, r["end"] + 1))
    log = ("<table><tr><th style=\"width:8mm\">Rnd</th><th style=\"width:38mm\">Her room</th><th style=\"width:24mm\">Phase</th>"
           "<th style=\"width:30mm\">Laws marked (✓/✗)</th><th>Notes (tells said, witness cards given, confusion)</th></tr>" + log_rows + "</table>")
    events = "".join(f"<li><b>{E(EVENT_TEXT[e][0])}</b> — {E(EVENT_TEXT[e][1])}</li>" for e in k.director["event_deck"])
    p1 = (f"<h1>Keeper sheet</h1><p class=\"sub\">Keep this hidden. One sheet per match.</p>"
          f"<p><b>Backstage shafts</b> (hers only; Wardens never see them): {E(shaft_text(k))}. A shaft move costs 1 room.</p>"
          f"<h2>Clue key</h2>{key}<h2>Event cards</h2><ul style=\"column-count:2;column-gap:6mm\">{events}</ul>"
          "<h2>This match</h2><table><tr><th>Laws in play</th><th>Hidden Law</th><th>Lair</th><th>Name (patient record)</th></tr>"
          "<tr><td style=\"height:12mm\"></td><td></td><td></td><td></td></tr></table>")
    t = k.body["tells"]
    dist = [("3+ rooms", "Silence. Or one distant, unplaceable sound. Never confirm she is far."),
            ("2 rooms", f"“{t['far_audio']}” Name the wing, never the room."),
            ("1 room", f"“{t['near_audio']}” Lower your voice. Tap the table slowly."),
            ("In view", f"“{t['approach_visual']}” Then: {k.body['description']}"),
            ("Peak", f"“{t['chase_audio'].split(';')[0]}.” “{t['chase_visual']}” Tap the table fast.")]
    dist_rows = "".join(f"<tr><th style=\"width:18mm\">{E(a)}</th><td>{E(b)}</td></tr>" for a, b in dist)
    room_rows = "".join(f"<li><b>{E(k.room_name(rid))}:</b> {E(line)}</li>" for rid, line in ROOM_LINES.items())
    p_horror = (
        "<h1>Horror script</h1><p class=\"sub\">Fear comes from what they hear before they see, and from not knowing. Read this before the first round.</p>"
        f"<h2>Her distance — say this</h2><table>{dist_rows}</table>"
        "<h2>Technique</h2><ul>"
        "<li>Never name her room. Sounds come from a wing or a floor.</li>"
        "<li>Pause three seconds before you reveal a search, a strike, or what is in a room.</li>"
        "<li>Describe what they <i>hear</i> first, then what they see.</li>"
        "<li>When she leaves view, never say she has gone. Say what is <i>missing</i>: the starch stopped rustling; the wheel is quiet.</li>"
        "<li>In Relax, make the silence wrong: the building stops creaking all at once; the cold gets closer.</li>"
        "<li>Use a Warden's name when something is close to <i>them</i>.</li>"
        "<li><b>Tells only from Law cards</b>, framed as “You hear: …” or “You see: …”. Atmosphere never describes her moving, light, water, breath, voices or beds.</li>"
        "<li>Never choose a move whose only explanation is a Law that is not in play.</li></ul>"
        f"<h2>Room lines (once each, when a Warden first enters)</h2><ul style=\"column-count:2;column-gap:6mm\">{room_rows}</ul>")
    rec = ("<h2>Match record (copy into docs/tabletop/results.md)</h2><table>"
           "<tr><th>Players (Wardens)</th><th>Outcome (bound / wiped / time)</th><th>Last round</th><th>Downs</th><th>Wrong marks</th></tr>"
           "<tr><td style=\"height:9mm\"></td><td></td><td></td><td></td><td></td></tr>"
           "<tr><th>Round of 1st correct mark</th><th>2nd</th><th>3rd</th><th colspan=\"2\">Law that confused people most, and why</th></tr>"
           "<tr><td style=\"height:9mm\"></td><td></td><td></td><td colspan=\"2\"></td></tr></table>")
    p2 = f"<h1>Keeper log</h1>{log}{rec}"
    return sheets("Keeper sheet", [p1, p_horror, p2])


# ---------------- notebook ----------------

def notebook(k: Kit) -> str:
    rows = "".join(
        f"<tr><td><b>{E(k.laws[l]['name'])}</b><br><span class=\"sub\">{E(k.laws[l]['tells'].get('audio') or k.laws[l]['tells'].get('visual') or '')}</span></td>"
        f"<td></td><td style=\"text-align:center\">☐</td><td style=\"text-align:center\">☐</td><td style=\"text-align:center\">☐</td></tr>"
        for l in k.law_ids)
    ledger = ("<table><tr><th style=\"width:72mm\">Law and its tell</th><th>Clues that point here (codes)</th>"
              "<th style=\"width:13mm\">Seen it</th><th style=\"width:13mm\">Ruled out</th><th style=\"width:13mm\">Marked</th></tr>" + rows + "</table>")
    clue_rows = "".join("<tr><td style=\"height:6.5mm\"></td><td></td><td></td><td></td></tr>" for _ in range(7))
    log = ("<table><tr><th style=\"width:12mm\">Code</th><th style=\"width:32mm\">Room</th><th>What it says / what we think</th><th style=\"width:30mm\">Law?</th></tr>"
           + clue_rows + "</table>")
    track = ("<table><tr><th style=\"width:30mm\">Flashlight charges</th><td>" + " ".join("☐" for _ in range(8)) + "</td>"
             "<th style=\"width:24mm\">Relics found</th><td>☐ ☐ ☐</td><th style=\"width:18mm\">Lair</th><td style=\"width:30mm\"></td></tr></table>")
    inner = ("<h1>Warden notebook</h1><p class=\"sub\">One per team. Names: ______________________________ &nbsp; Match: ___</p>"
             f"{track}<h2>Law ledger</h2>{ledger}<h2>Clue log</h2>{log}")
    return sheets("Notebook", [inner])


# ---------------- feedback ----------------

def feedback(k: Kit) -> str:
    def scale(n):
        return " ".join(f"<span class=\"tag\" style=\"min-width:5mm;text-align:center\">{i}</span>" for i in range(1, n + 1))

    law_rows = "".join("<tr><td style=\"height:6mm\"></td><td>☐</td><td>☐</td><td>☐</td><td>☐</td></tr>" for _ in range(3))
    slip = f"""
<div style="height:124mm;padding:2mm 0;border-bottom:.3mm dashed #9b958b;overflow:hidden">
<h3 style="margin-top:0">Feedback slip — fill in alone, right after the match</h3>
<p class="sub">Name or initials: __________ &nbsp; Match: ___ &nbsp; Role: Warden ☐ Keeper ☐ &nbsp; Played horror co-op games before? yes ☐ no ☐</p>
<table>
<tr><th style="width:9mm">F1</th><td>How scared were you? (1 = not at all, 7 = very)</td><td style="width:62mm">{scale(7)}</td></tr>
<tr><th>F2</th><td>Did you laugh? &nbsp;&nbsp; Was it still scary afterwards?</td><td>yes ☐ no ☐ &nbsp;&nbsp; yes ☐ no ☐</td></tr>
<tr><th>F3</th><td>Do you want to play another round right now?</td><td>yes ☐ no ☐</td></tr>
<tr><th>F4</th><td>About which round did your team work out its 2nd Law? (Keeper: write the real round.)</td><td>round ____ &nbsp; never ☐</td></tr>
<tr><th>F5</th><td>Did the Laws change how you played?<br><span class="sub">If yes, how?</span></td><td>yes ☐ no ☐<div class="write"></div></td></tr>
<tr><th></th><td>How fun was working out the Laws? (1–7)</td><td>{scale(7)}</td></tr>
</table>
<table style="margin-top:1.5mm"><tr><th>Law in play (name)</th><th style="width:16mm">Too easy</th><th style="width:16mm">Just right</th><th style="width:16mm">Too hard</th><th style="width:16mm">Confusing</th></tr>{law_rows}</table>
<p style="margin-top:1.5mm">One thing you would change: </p><div class="write"></div><div class="write"></div>
</div>"""
    inner = slip + slip
    return sheets("Feedback slips", [inner])


# ---------------- tokens ----------------

def tokens(k: Kit) -> str:
    def tok(label, sub="", dark=False, w=30, h=14):
        style = f"width:{w}mm;height:{h}mm;border:.25mm dashed #9b958b;display:flex;flex-direction:column;justify-content:center;align-items:center;text-align:center;padding:1mm;"
        if dark:
            style += "background:#1d1b18;color:#fff;"
        return f"<div class=\"sans\" style=\"{style}\"><b style=\"font-size:8pt\">{E(label)}</b><span style=\"font-size:6.5pt\">{E(sub)}</span></div>"

    items = []
    items += [tok("THE MATRON", "monster figure", True)]
    items += [tok(f"Warden {i}", "") for i in range(1, 6)]
    for iid in ("item.film_camera", "item.tape_recorder", "item.radio", "item.flashlight"):
        items.append(tok(k.items[iid]["name"], "start kit"))
    items += [tok("Relic", "face down until taken", True) for _ in range(3)]
    for rid, names in k.map_items.items():
        for name in names:
            items.append(tok(name.capitalize(), k.room_name(rid)))
    items += [tok("Wind-up", "she rears back", True) for _ in range(2)]
    items += [tok("Injured", "") for _ in range(2)] + [tok("Downed", "", True) for _ in range(2)]
    items += [tok("Salt line", "") for _ in range(4)] + [tok("Candle lit", "") for _ in range(3)]
    items += [tok("Valve N", "on / off"), tok("Valve S", "on / off"), tok("Ward locked", ""), tok("Beds block door", "1 action to shove")]
    items += [tok("Furniture", "is it her?", True) for _ in range(3)]
    items += [tok("Lure", "a familiar voice", True), tok("Dark", "until relit"), tok("Dark", "until relit")]
    items += [tok("Rubble", "door blocked", True) for _ in range(3)]
    items += [tok("Ping", "") for _ in range(4)]
    items += [tok("Round", "marker"), tok("Build-up / Peak / Relax", "phase marker", w=30), tok("BOUND", "collapse: 3 rounds", True)]
    deck = [tok(EVENT_TEXT[e][0], EVENT_TEXT[e][1], w=60, h=22) for e in k.director["event_deck"]] * 2
    grid = "display:grid;grid-template-columns:repeat(6,30mm);grid-auto-rows:14mm;gap:1.5mm"
    tok_pages = [f"<h1>Tokens</h1><p class=\"sub\">Cut out. Coins or pawns work for figures.</p><div style=\"{grid}\">{''.join(c)}</div>"
                 for c in chunks(items, 6 * 15)]
    deck_page = f"<h1>Event cards</h1><p class=\"sub\">Two copies of each; shuffle. Draw one each time Build-up starts.</p><div style=\"display:grid;grid-template-columns:repeat(3,60mm);grid-auto-rows:22mm;gap:2mm\">{''.join(deck)}</div>"
    return sheets("Tokens", tok_pages + [deck_page])


DUST_CARDS = 8  # empty sockets get one, so a visible card no longer means a clue


def rulings(k: Kit) -> str:
    items = [
        ("Board", "Card and relic positions are public; Dust cards hide which sockets matter. Searching a Dust card uses the action."),
        ("View", "In view = same room, or next room through a door or archway. Stairs and shafts block view. From inside a dark room you see out; nobody sees in. Wardens see the same way."),
        ("Turn order", "Each Warden finishes both actions before the next Warden acts. Marking is free and happens at any point in the Wardens' phase."),
        ("Faint clues", "Laid sideways, so you know before you start. The same Warden's next action must continue the search, even across rounds; anything else wastes the first action."),
        ("Instruments", "Searching a photo, recording or radio clue without that instrument spends the action and tells you only the clue's type."),
        ("Start kit", "One shared set: camera, tape recorder, radio, flashlight. Pass items freely in the same room."),
        ("Hides", "Leaving a hide is part of your next Move. An escape by hiding = you hid in a room she then entered without finding you."),
        ("Light", "A lit candle stub lasts until dropped. The flashlight has 8 charges; one per dark search. A room made dark by an event stays dark until a Warden spends 1 action there."),
        ("Water", "Wardens wade through running water. Filling the flask: 1 action at a door with running water."),
        ("Watch", "Watch lasts until your next turn and counts at any moment she is in view."),
        ("Wind-ups", "Every marker is removed at her next Strike, hit or miss. Also cleared when she flees the bell, or if she cannot see the target at the strike (hidden out of sight, candlelight)."),
        ("Locks", "No counter holds her forever: Watch can't be repeated by the same Warden two rounds running; a water channel runs 2 rounds; a noise source draws her once in a row. Held in place, she still winds up and strikes in her own room."),
        ("Law order", "When effects clash, apply in order: barriers (salt, water) > being watched > the bell > noise > everything else. The rites' scream sets Peak and tells her where the binders are; it never breaks a Law."),
        ("Dormant", "Laws, far sounds and events start when she is placed on the board."),
        ("Events", "One card each time Build-up starts."),
        ("Relics", "All three are alike; any relic counts. Carried relics count once the carrier stands in the lair."),
        ("Binding", "Relics must be in the lair before the first rite. Rites can be split between Wardens but all 3 must happen in one Wardens' phase. Sealing with her in the lair: she strikes the sealer first; if that downs them, the Seal fails and the rites must be redone."),
        ("Collapse", "Always runs 3 rounds, even past the last round. A Warden waiting in the Ambulance bay does not count unless they were in the lair at the Seal."),
        ("Lure", "The voice is one she heard: a Warden who spoke in the last 2 rounds. The forced action is a plain Move (no sprint)."),
        ("Shafts", "Hers only. Moving through one costs 1 room. Its rooms count for noise distance. Describe any sound from a shaft as coming \"from inside the walls\"."),
        ("Echoes", "Echoes cannot be targeted and cannot carry. Their pings are public."),
    ]
    rows = "".join(f"<tr><th style=\"width:26mm\">{E(a)}</th><td>{E(b)}</td></tr>" for a, b in items)
    inner = f"<h1>Rulings</h1><p class=\"sub\">Answers to the questions the first playtests raised. The Keeper decides anything not covered, and writes it in the log.</p><table>{rows}</table>"
    return sheets("Rulings", [inner])


ROOM_LINES = {
    # Atmosphere only: the room's smell, temperature and objects. Never movement, light, water, breath, voices,
    # beds shifting or anything else a Law tell uses (tools/tests/test_tabletop.py checks this).
    "room.rotunda": "Dust sheets over the visitors' chairs. The reception clock stopped at ten past three.",
    "room.ward_lower": "Carbolic, and under it something sweet. Name cards still slotted above each bed.",
    "room.ward_upper": "It is colder up here than it should be. A child's slipper sits in the middle of the floor.",
    "room.linen_store": "Shelves of folded shrouds, each tagged with a date. The newest tag is tonight's.",
    "room.hydro_baths": "Cracked green tiles. Leather restraints hang from the rim of every tub.",
    "room.morgue": "Every drawer has a name card. One card is blank.",
    "room.boiler": "The iron door of the furnace is warm to the touch, though nothing has burned here in fifty years.",
    "room.solarium": "Wicker chairs face the marsh. On the sill, a row of medicine cups, all empty.",
    "room.matron_office": "The duty roster has tonight's date. Your names are on it.",
    "room.annexe_hall": "A wheelchair stands against the wall, its brake on, a blanket folded on the seat.",
    "room.stairwell": "Fingernail marks in the paint, at the height of a kneeling person.",
    "room.ambulance_bay": "The old ambulance's rear doors are open. The stretcher inside has been strapped down.",
}


# ---------------- index ----------------

PAGES = [
    ("rules.html", "Rules", "2 pages — everyone reads page 1; the Keeper reads page 2."),
    ("rulings.html", "Rulings", "1 page of edge-case answers. Keep it on the table."),
    ("law_cards.html", "Law cards", "2 pages, 12 cards. Cut out. The Keeper draws 3 in secret."),
    ("clue_cards.html", "Clue cards", "Every clue for every Law, coded C01…, plus Dust cards for empty sockets. Cut out."),
    ("map.html", "Map", "Saltmarsh Sanatorium, both floors, with sockets and items."),
    ("keeper_sheet.html", "Keeper sheet", "Clue key, events, horror script, round log, match record. One per match."),
    ("notebook.html", "Warden notebook", "Law ledger, flashlight and relic tracker. One per team per match."),
    ("feedback.html", "Feedback slips", "Two per page. One per player per match."),
    ("tokens.html", "Tokens and event cards", "Cut out once."),
]


def index(k: Kit) -> str:
    rows = "".join(f"<tr><td><a href=\"{f}\">{E(t)}</a></td><td>{E(d)}</td></tr>" for f, t, d in PAGES)
    inner = (f"<h1>Hollow Laws — tabletop kit {KIT_VERSION}</h1>"
             "<p class=\"sub\">v2 after the first AI playtest (reports/playtest_ai_v1): generic relics with a rite per Law, a monster with teeth, "
             "darkness and a flashlight, a binding she can interrupt and a collapse to escape, a horror script, and a rulings sheet.</p>"
             "<p>A paper prototype to test whether working out the Laws is fun before any game code depends on it (research/27, days 19–20).</p>"
             f"<h2>Print</h2><table><tr><th>Sheet</th><th>What</th></tr>{rows}</table>"
             "<p class=\"sub\">Print at 100% scale (\"actual size\") on A4 or US Letter. Everything is generated from <code>data/</code> by "
             "<code>tools/tabletop</code>; do not edit the HTML by hand. Change how a Law plays on paper in <code>docs/tabletop/keeper_rules.yaml</code>.</p>"
             "<h2>Running a test session</h2><ol>"
             "<li>3+ rounds with 3–4 people; swap the Keeper between rounds if you can.</li>"
             "<li>Before the first round, play 5 minutes of a tutorial: deal 2 open Laws only, no hidden Law.</li>"
             "<li>After each round: feedback slips, then the match record on the Keeper sheet.</li>"
             "<li>Type the results into <code>docs/tabletop/results.md</code>.</li></ol>"
             "<h2>Targets (research/20)</h2><ul>"
             "<li>F4: 50–80% of teams work out 2 Laws by round 8.</li><li>F3: 70%+ want another round straight away.</li>"
             "<li>F5: 70%+ say the Laws changed how they played.</li><li>F1: median fear 5+ out of 7.</li></ul>")
    return sheets("Index", [inner])


RESULTS_TEMPLATE = """# Tabletop results

Fill in one block per match from the Keeper sheet and feedback slips (research/27 Day 20).

## Match 1
- Date:
- Players (Wardens / Keeper):
- Laws in play (hidden Law marked):
- Outcome (bound / wiped / time) and last round:
- Round of 1st / 2nd / 3rd correct mark:
- Wrong marks:
- Downs:

| Player | F1 scared (1-7) | F2 laughed | F2 still scary | F3 again | F5 Laws changed play | Fun of deduction (1-7) |
|---|---|---|---|---|---|---|
|  |  |  |  |  |  |  |

| Law | Too easy | Just right | Too hard | Confusing | Notes |
|---|---|---|---|---|---|
|  |  |  |  |  |  |

Things people said / would change:
-
"""


def render_all(k: Kit) -> dict[str, str]:
    return {
        "index.html": index(k), "rules.html": rules(k), "rulings.html": rulings(k), "law_cards.html": law_cards(k),
        "clue_cards.html": clue_cards(k), "map.html": map_sheet(k), "keeper_sheet.html": keeper_sheet(k),
        "notebook.html": notebook(k), "feedback.html": feedback(k), "tokens.html": tokens(k),
    }


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--check", action="store_true", help="fail if any page is out of date")
    args = ap.parse_args(argv)
    pages = render_all(Kit())
    if args.check:
        stale = [n for n, t in pages.items() if not (OUT / n).exists() or (OUT / n).read_text() != t]
        if stale:
            print(f"out of date: {', '.join(stale)}; run tools/tabletop", file=sys.stderr)
            return 1
        print(f"{len(pages)} tabletop pages up to date")
        return 0
    OUT.mkdir(parents=True, exist_ok=True)
    for name, text in pages.items():
        (OUT / name).write_text(text)
    results = OUT / "results.md"
    if not results.exists():  # never overwrite the owner's playtest notes
        results.write_text(RESULTS_TEMPLATE)
    print(f"wrote {len(pages)} pages to {OUT}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
