"""Harrow Court as game data: generates data/maps/harrow_court.yaml (and the room list docs/tomorrow/map.md) from the
same layout numbers as the floor plans (harrow_layout.py), so the plans and the map cannot drift.

    tools/.venv/bin/python -m tools.hl.harrow_map            # write both files
    tools/.venv/bin/python -m tools.hl.harrow_map --check    # exit 1 if either file is out of date (tools/tests run it)

Conventions (docs/tomorrow/map.md): sim x east, y NORTH (the plans' y runs south: sim_y = 15 - plan_y); levels B, G, 1,
2, 3, R are sim floors 0..5; a storey is 3.0 m. Room ids: room.<flat>_<room> for flats (room.2b_kitchen,
room.3d_darkroom), room.<level>_<space> for the core (room.2_corridor, room.g_stair, room.1_lift), plain names for the
building's own places (room.lobby, room.laundry, room.bin_store, room.lift_motor_room).
"""
from __future__ import annotations

import argparse
import sys
from pathlib import Path

from tools.hl.harrow_layout import (
    CHUTE, COR_Y0, COR_Y1, CORE_X0, CORE_X1, D, DUMBWAITER, EAST_FLIGHT, FLAT_DOORS, FLOOR, HALF_LANDING_Y, LEVELS,
    LEVELS_ORDER, LIFT, LIFT_ROOM, SPINE_X0, SPINE_X1, STAIR, STAIR_LANDING_Y, STAIR_ROOM, STAIR_UP_FROM, STAIR_UP_TO,
    STOREY, STREET_DOOR, W, WALL, WEST_FLIGHT, YARD_DOOR, detailed, flat_rooms, flats, front_door,
)

ROOT = Path(__file__).resolve().parents[2]
MAP_PATH = ROOT / "data" / "maps" / "harrow_court.yaml"
DOC_PATH = ROOT / "docs" / "tomorrow" / "map.md"

LC = {"B": "b", "G": "g", "1": "1", "2": "2", "3": "3", "R": "r"}
FLAT_NO = {"G": {"A": "g1", "B": "g2", "C": "g3", "D": "g4"}}      # ground-floor flats are G1..G4
PEOPLE = ("player", "person")                                       # who uses stairs and rides the lift
ECHO = ("echo",)


def r2(v: float) -> float:
    return round(v + 0.0, 2)


def rect(x0, y0, x1, y1):
    """Plan box -> sim [x, y, w, d] (y flipped to point north)."""
    return [r2(x0), r2(D - y1), r2(x1 - x0), r2(y1 - y0)]


def box(x0, y0, x1, y1):
    """Plan box -> sim [x0, y0, x1, y1]."""
    return [r2(x0), r2(D - y1), r2(x1), r2(D - y0)]


def pt(x, y):
    return [r2(x), r2(D - y)]


def flat_id(level: str, key: str) -> str:
    return FLAT_NO.get(level, {}).get(key, LC[level] + key.lower())


def shared_edge(a, b):
    """Midpoint of the wall two plan boxes share, or None."""
    ax0, ay0, ax1, ay1 = a
    bx0, by0, bx1, by1 = b
    def on(v, pair):
        return any(abs(v - p) < 1e-6 for p in pair)
    for x in (ax0, ax1):
        if on(x, (bx0, bx1)):
            lo, hi = max(ay0, by0), min(ay1, by1)
            if hi - lo > 1.2:
                return (x, (lo + hi) / 2)
    for y in (ay0, ay1):
        if on(y, (by0, by1)):
            lo, hi = max(ax0, bx0), min(ax1, bx1)
            if hi - lo > 1.2:
                return ((lo + hi) / 2, y)
    return None


class Builder:
    def __init__(self):
        self.rooms, self.doors, self.solids, self.links = [], [], [], []
        self.flights, self.landings, self.exits, self.hides = [], [], [], {}
        self.boxes = {}                                  # room id -> plan box (for doors)

    def room(self, rid, name, level, pbox, kind="room", light="dim", **extra):
        r = {"id": rid, "name": name, "floor": FLOOR[level], "rect": rect(*pbox), "kind": kind, "light": light}
        r.update(extra)
        self.rooms.append(r)
        self.boxes[rid] = pbox
        return rid

    def door(self, did, a, b, ppos, kind="door", **extra):
        d = {"id": did, "a": a, "b": b, "pos": pt(*ppos)}
        if kind != "door":
            d["kind"] = kind
        d.update(extra)
        self.doors.append(d)

    def inner_door(self, did, a, b, kind="door"):
        p = shared_edge(self.boxes[a], self.boxes[b])
        if p is None:
            raise ValueError(f"{a} and {b} share no wall")
        self.door(did, a, b, p, kind)


# clue spots and item spots (clue_sockets, component_sockets) by room type or id; at least as many clue spots as a
# case puts in the room (data/scenarios)
SOCKETS = {"kitchen": (2, 1), "living": (2, 1), "hall": (1, 0), "bath": (1, 0), "darkroom": (2, 1), "bedroom": (1, 1),
           "box": (1, 1), "lounge": (2, 1), "lobby": (2, 1), "laundry": (2, 1), "boiler": (1, 1), "storage_cages": (2, 1),
           "bin_store": (1, 1), "b_pumps": (1, 0), "lift_pit": (1, 0), "lift_motor_room": (1, 1), "water_tanks": (1, 0),
           "stair": (1, 0), "r_stair_head": (1, 0), "washing_lines": (1, 0)}
LOCKED_IDS = {"room.g3", "room.g4", "room.1d", "room.2c", "room.3a", "room.3b", "room.3c"}


def scenario_clues() -> dict:
    """How many clues each Harrow Court case puts in each room (data/scenarios/*.yaml on this map)."""
    import yaml
    counts: dict = {}
    for f in sorted((ROOT / "data" / "scenarios").glob("*.yaml")):
        doc = yaml.safe_load(f.read_text(encoding="utf-8")) or {}
        if doc.get("map", "map.harrow_court") != "map.harrow_court":
            continue
        per: dict = {}
        def walk(node):
            if isinstance(node, dict):
                if isinstance(node.get("id"), str) and node["id"].startswith("clue.") and isinstance(node.get("room"), str):
                    per[node["room"]] = per.get(node["room"], 0) + 1
                for v in node.values():
                    walk(v)
            elif isinstance(node, list):
                for v in node:
                    walk(v)
        walk(doc)
        for room, n in per.items():
            counts[room] = max(counts.get(room, 0), n)
    return counts


ROOM_LIGHT = {"Kitchen": "lit", "Living": "lit", "Hall": "dim", "Bath": "dim", "Box": "dark", "Bedroom": "dim"}


def build() -> dict:
    b = Builder()
    # ---------------------------------------------------------------- per level
    for lv in LEVELS_ORDER:
        L, lc = LEVELS[lv], LC[lv]
        roof = lv == "R"
        # the corridor band
        if roof:
            corridor = b.room("room.roof_walk", "Roof walk", lv, (WALL, COR_Y0, W - WALL, COR_Y1), "corridor", "dark", outdoor=True)
        elif lv == "B":
            corridor = b.room("room.b_passage", "Basement passage", lv, (WALL, COR_Y0, W - WALL, COR_Y1), "corridor", "dim")
        elif lv == "G":
            corridor = b.room("room.g_hall", "Ground-floor hall", lv, (WALL, COR_Y0, W - WALL, COR_Y1), "corridor", "lit")
        else:
            corridor = b.room(f"room.{lc}_corridor", f"Corridor, floor {lv}", lv, (WALL, COR_Y0, W - WALL, COR_Y1), "corridor", "dim")
        # the stairwell
        if roof:
            stair = b.room("room.r_stair_head", "Stair head", lv, STAIR_ROOM, "stairs", "dim")
            b.door("door.roof", stair, corridor, ((STAIR_ROOM[0] + STAIR_ROOM[2]) / 2, COR_Y0))
        else:
            stair = b.room(f"room.{lc}_stair", f"Stair, {'basement' if lv == 'B' else 'ground floor' if lv == 'G' else 'floor ' + lv}", lv, STAIR_ROOM, "stairs", "dim")
            b.door(f"door.{lc}_stair", corridor, stair, ((STAIR_ROOM[0] + STAIR_ROOM[2]) / 2, COR_Y0), "opening")
        # the lift: a landing gate on G..3, the pit in the basement; the winding gear sits in the roof's motor room
        if lv == "B":
            pit = b.room("room.lift_pit", "Lift pit", lv, LIFT_ROOM, "lair", "dark", lair_candidate=True)
            b.door("door.lift_pit", corridor, pit, ((LIFT_ROOM[0] + LIFT_ROOM[2]) / 2, COR_Y0))
        elif not roof:
            car = b.room(f"room.{lc}_lift", f"Lift, {'ground floor' if lv == 'G' else 'floor ' + lv}", lv, LIFT_ROOM, "lift", "dim")
            b.door(f"door.{lc}_lift", corridor, car, ((LIFT_ROOM[0] + LIFT_ROOM[2]) / 2, COR_Y0), "lift_gate")
        # the core's south half
        south = (CORE_X0, COR_Y1, CORE_X1, D - WALL)
        mid = ((CORE_X0 + CORE_X1) / 2, COR_Y1)
        if lv == "B":
            b.door("door.b_pumps", corridor, b.room("room.b_pumps", "Pump room", lv, south, "flavour", "dark"), mid)
        elif lv == "G":
            lobby = b.room("room.lobby", "Lobby", lv, south, "entry", "lit")
            b.door("door.lobby", corridor, lobby, mid, "opening")
        elif roof:
            b.door("door.roof_hatch", corridor, b.room("room.roof_hatch", "Roof over the lobby", lv, south, "room", "dark", outdoor=True), mid, "opening")
        else:
            b.door(f"door.{lc}_riser", corridor, b.room(f"room.{lc}_riser", f"Riser cupboard, floor {lv}", lv, south, "flavour", "dark"), mid, starts_locked=True)
        # flats and the spaces that take their place
        for key, (x0, y0, x1, y1, cor_below, core_west) in flats().items():
            name, _note = L["flats"][key]
            fpos = front_door(key)
            if lv == "B" or roof:
                rid = "room." + {"Boiler room": "boiler", "Laundry": "laundry", "Storage cages": "storage_cages", "Bin store": "bin_store",
                                 "Water tanks": "water_tanks", "Lift motor room": "lift_motor_room", "Washing lines": "washing_lines",
                                 "Parapet walk": "parapet_walk"}[name]
                outdoor = roof and rid != "room.lift_motor_room"
                kind = "lair" if rid == "room.lift_motor_room" else "room"
                extra = {"outdoor": True} if outdoor else {}
                if rid == "room.lift_motor_room":
                    extra["lair_candidate"] = True
                b.room(rid, name, lv, (x0, y0, x1, y1), kind, "dark" if roof or rid != "room.laundry" else "lit", **extra)   # the laundry is used by day: three fittings (owner QA 2026-10-17)
                b.door("door." + rid[5:], corridor, rid, fpos, "opening" if outdoor else "door")
                continue
            fid = flat_id(lv, key)
            if not detailed(lv, key):
                locked = key not in L["open"]
                title = name if not locked else f"Flat {fid.upper()} (locked)"
                rid = f"room.{fid}" if locked else f"room.{fid}_lounge"
                b.room(rid, title, lv, (x0, y0, x1, y1), "room", "dark" if locked else "dim")
                b.door(f"door.{fid}_front", corridor, rid, fpos, starts_locked=True) if locked else b.door(f"door.{fid}_front", corridor, rid, fpos)
                continue
            parts = {}
            for rn, a0, b0, a1, b1 in flat_rooms(x0, y0, x1, y1, cor_below, core_west):
                short = {"Box": "box", "Bath": "bath", "Living": "living", "Hall": "hall", "Kitchen": "kitchen", "Bedroom": "bedroom"}[rn]
                if fid == "3d" and rn == "Bath":
                    short = "darkroom"
                title = {"Box": "box room", "Bath": "bathroom", "Living": "living room"}.get(rn, rn.lower())
                if short == "darkroom":
                    title = "darkroom (bathroom)"
                parts[rn] = b.room(f"room.{fid}_{short}", f"{fid.upper()} {title}", lv, (a0, b0, a1, b1), "room", ROOM_LIGHT[rn])
            b.door(f"door.{fid}_front", corridor, parts["Hall"], fpos)
            for ra, rb in FLAT_DOORS:
                ida, idb = parts[ra][len("room." + fid) + 1:], parts[rb][len("room." + fid) + 1:]
                b.inner_door(f"door.{fid}_{ida}_{idb}", parts[ra], parts[rb], "opening" if fid == "1b" else "door")   # 1B: doors taken off
    # ---------------------------------------------------------------- the stair: flights, landings, its two ends
    for i, lv in enumerate(LEVELS_ORDER[:-1]):
        up = LEVELS_ORDER[i + 1]
        lo = "room.r_stair_head" if lv == "R" else f"room.{LC[lv]}_stair"
        hi = "room.r_stair_head" if up == "R" else f"room.{LC[up]}_stair"
        # what a walker covers that the two floors' plans do not show: each flight's slope beyond its run, and the walk
        # across the half landing from one flight's top to the other's
        run = STAIR_LANDING_Y - HALF_LANDING_Y
        travel = 2 * (((run ** 2 + (STOREY / 2) ** 2) ** 0.5) - run) + abs(STAIR_UP_TO[0] - STAIR_UP_FROM[0])
        b.door(f"door.stair_{LC[lv]}_{LC[up]}", lo, hi, STAIR_UP_FROM, "stairs", pos_b=pt(*STAIR_UP_TO), walkers=list(PEOPLE), travel_m=r2(travel))
        f = FLOOR[lv]
        b.flights.append({"id": f"flight.{LC[lv]}_{LC[up]}_1", "floor": f, "box": box(*WEST_FLIGHT), "from": 0.0, "to": STOREY / 2, "climbs": "north"})
        b.flights.append({"id": f"flight.{LC[lv]}_{LC[up]}_2", "floor": f, "box": box(*EAST_FLIGHT), "from": STOREY / 2, "to": STOREY, "climbs": "south"})
        b.landings.append({"id": f"landing.{LC[lv]}_{LC[up]}_half", "floor": f, "box": box(STAIR[0], STAIR[1], STAIR[2], HALF_LANDING_Y), "height": STOREY / 2})
    for lv in LEVELS_ORDER:
        f = FLOOR[lv]
        if lv == "B":   # the bottom: the whole stairwell floor (the far half is the void under the first flight up)
            b.landings.append({"id": "landing.b", "floor": f, "box": box(*STAIR_ROOM), "height": 0.0})
        else:
            b.landings.append({"id": f"landing.{LC[lv]}", "floor": f, "box": box(STAIR_ROOM[0], STAIR_LANDING_Y, STAIR_ROOM[2], STAIR_ROOM[3]), "height": 0.0})
        sid = "room.r_stair_head" if lv == "R" else f"room.{LC[lv]}_stair"
        if lv == "R":
            b.solids.append({"id": "solid.r_stair_void", "floor": f, "box": box(CORE_X0, WALL, SPINE_X1, STAIR_LANDING_Y),
                             "note": "the stairwell below the stair head (no flight climbs further): a balustrade round it"})
        else:
            b.solids.append({"id": f"solid.{LC[lv]}_stair_spine", "floor": f, "box": box(SPINE_X0, WALL, SPINE_X1, STAIR_LANDING_Y),
                             "note": "the wall between the flights: up the west half, down the east half, round by the landing"})
        if lv == "B":
            b.solids.append({"id": "solid.b_under_stair", "floor": f, "box": box(SPINE_X1, WALL, STAIR_ROOM[2], STAIR_LANDING_Y),
                             "note": "under the first flight to the ground floor: no headroom"})
        _ = sid
    # ---------------------------------------------------------------- vertical links
    lift_nodes = [{"id": "shaft.lift_pit", "room": "room.lift_pit", "pos": pt((LIFT_ROOM[0] + LIFT_ROOM[2]) / 2, (LIFT_ROOM[1] + LIFT_ROOM[3]) / 2), "walkers": list(ECHO)}]
    for lv in ("G", "1", "2", "3"):
        lift_nodes.append({"id": f"stop.lift_{LC[lv]}", "room": f"room.{LC[lv]}_lift", "pos": pt((LIFT_ROOM[0] + LIFT_ROOM[2]) / 2, (LIFT_ROOM[1] + LIFT_ROOM[3]) / 2),
                           "walkers": list(PEOPLE + ECHO), "gate": f"door.{LC[lv]}_lift"})
    lift_nodes.append({"id": "shaft.lift_motor", "room": "room.lift_motor_room", "pos": pt(CORE_X1, (LIFT[1] + LIFT[3]) / 2), "walkers": list(ECHO)})
    b.links.append({"id": "link.lift", "kind": "lift", "name": "Cage lift", "shaft": box(*LIFT),
                    "car": {"start": "stop.lift_g", "speed_mps": 0.4, "gate_s": 1.5, "dwell_s": 5.0},
                    "nodes": lift_nodes,
                    "note": "players and people ride the car between the stops; the Echo climbs the shaft from the pit to the winding gear"})
    dw = []
    hatch_y = (DUMBWAITER[1] + DUMBWAITER[3]) / 2
    beside = {"B": "room.laundry", "G": "room.g2_lounge", "1": "room.1b_kitchen", "2": "room.2b_kitchen", "3": "room.3b"}
    for lv in ("B", "G", "1", "2", "3"):
        if lv != "B":   # the basement's stair wall there is the void under the first flight: no hatch
            dw.append({"id": f"hatch.dumbwaiter_core_{LC[lv]}", "room": f"room.{LC[lv]}_stair", "pos": pt(STAIR_ROOM[2], hatch_y), "walkers": list(ECHO)})
        rid = beside[lv]
        dw.append({"id": f"hatch.dumbwaiter_{rid[5:]}", "room": rid, "pos": pt(CORE_X1, hatch_y), "walkers": list(ECHO),
                   **({} if rid == "room.2b_kitchen" else {"openable": False})})
    b.links.append({"id": "link.dumbwaiter", "kind": "dumbwaiter", "name": "Dumbwaiter", "shaft": box(*DUMBWAITER), "nodes": dw,
                    "note": "a hatch in the stair wall on every floor and one into each north-east flat's kitchen; only 2B's kitchen hatch still opens"})
    chute_y = (CHUTE[1] + CHUTE[3]) / 2
    ch = [{"id": f"hatch.chute_{LC[lv]}", "room": f"room.{LC[lv]}_stair", "pos": pt(STAIR_ROOM[2], chute_y), "walkers": list(ECHO)} for lv in ("G", "1", "2", "3")]
    ch.append({"id": "hatch.chute_bin_store", "room": "room.bin_store", "pos": pt(CORE_X1, COR_Y1 + 0.6), "walkers": list(ECHO)})
    b.links.append({"id": "link.chute", "kind": "chute", "name": "Rubbish chute", "shaft": box(*CHUTE), "one_way": "down", "nodes": ch,
                    "note": "a hatch on every residential floor's stair; it ends in the bin store (a duct under the basement passage)"})
    b.links.append({"id": "link.cavity_1b", "kind": "cavity", "name": "1B wall cavity", "nodes": [
        {"id": "hatch.cavity_1b", "room": "room.1b_kitchen", "pos": pt(CORE_X1, (LIFT[1] + LIFT[3]) / 2), "walkers": list(ECHO)},
        {"id": "shaft.cavity_1b", "room": "room.1_lift", "pos": pt(CORE_X1, (LIFT[1] + LIFT[3]) / 2), "walkers": list(ECHO)}],
        "note": "the renovation opened 1B's kitchen wall onto the lift shaft (players can hide in it: hide.1b_cavity)"})
    # ---------------------------------------------------------------- hiding places, clue and item spots
    for r in b.rooms:
        if r["id"] == "room.1b_kitchen":
            r["hides"] = [{"id": "hide.1b_cavity", "type": "cavity", "pos": pt(CORE_X1 + 0.4, (LIFT[1] + LIFT[3]) / 2)}]
    for lv in ("G", "1", "2", "3"):
        for key, (x0, y0, x1, y1, cor_below, core_west) in flats().items():
            if not detailed(lv, key):
                continue
            fid = flat_id(lv, key)
            parts = {rn: (a0, b0, a1, b1) for rn, a0, b0, a1, b1 in flat_rooms(x0, y0, x1, y1, cor_below, core_west)}
            bx0, by0, bx1, by1 = parts["Bedroom"]
            outer_y = by0 + 0.4 if cor_below else by1 - 0.4          # against the outside wall
            core_x = bx0 + 0.62 if core_west else bx1 - 0.62          # in the corner by the core, a 1.0 m wardrobe clear of the window (owner QA 2026-10-17)
            ax0, ay0, ax1, ay1 = parts["Bath"]
            tub_y = ay0 + 0.45 if cor_below else ay1 - 0.45           # along the box room's wall, away from the hall door
            bath_id = "darkroom" if fid == "3d" else "bath"
            for r in b.rooms:
                if r["id"] == f"room.{fid}_bedroom":
                    r["hides"] = [{"id": f"hide.{fid}_wardrobe", "type": "closet", "pos": pt(core_x, outer_y)}]
                if r["id"] == f"room.{fid}_{bath_id}" and fid != "3d":   # the darkroom's bath is full of trays
                    r["hides"] = [{"id": f"hide.{fid}_bath", "type": "tub", "pos": pt((ax0 + ax1) / 2, tub_y)}]
    clues = scenario_clues()
    for r in b.rooms:
        base_c, base_k = SOCKETS.get(r["id"].split("_")[-1] if r["id"].count("_") else r["id"][5:], (0, 0))
        base_c, base_k = SOCKETS.get(r["id"][5:], (base_c, base_k))
        if r["kind"] == "corridor" and not r.get("outdoor"):
            base_c, base_k = 1, 0
        if r.get("light") == "dark" and r["id"] in LOCKED_IDS:
            base_c, base_k = 0, 0
        n = max(base_c, clues.get(r["id"], 0))
        if n:
            r["clue_sockets"] = n
        if base_k:
            r["component_sockets"] = base_k
    b.exits = [
        {"id": "exit.street", "room": "room.lobby", "pos": pt(STREET_DOOR[0] + STREET_DOOR[1] / 2, D - WALL), "width": STREET_DOOR[1], "note": "street door + buzzer panel"},
        {"id": "exit.yard", "room": "room.bin_store", "pos": pt(YARD_DOOR[0] + YARD_DOOR[1] / 2, D - WALL), "width": YARD_DOOR[1], "note": "back door to the yard"},
    ]
    states = [
        {"id": "state.today", "name": "Today: Thursday afternoon (15:00-18:00), then the night to 23:40; the building alive", "lights": "on"},
        {"id": "state.tomorrow", "name": "Tomorrow: Thursday 23:52, the scene", "lights": "off",
         "dim_rooms": ["room.lobby", "room.2b_kitchen", "room.2_corridor"],
         "lift_stuck_between": ["stop.lift_1", "stop.lift_2"], "taped_doors": ["door.2b_front"]},
    ]
    return {
        "id": "map.harrow_court", "name": "Harrow Court",
        "description": "1964 municipal apartment block on a wet hill street (Tomorrow's Files, research/31 section 3). Five storeys and a roof round a stair-and-lift core; four flats a floor.",
        "entry_room": "room.lobby", "hub_room": "room.lobby", "escape_room": "room.lobby",
        "storey_height_m": STOREY,
        "rooms": b.rooms, "doors": b.doors, "solids": b.solids, "links": b.links,
        "flights": b.flights, "landings": b.landings, "exits": b.exits, "states": states,
    }


# ---------------------------------------------------------------- YAML out (flow style per item, readable diffs)

def scalar(v) -> str:
    if isinstance(v, bool):
        return "true" if v else "false"
    if isinstance(v, int):
        return str(v)
    if isinstance(v, float):
        return repr(round(v, 2))
    s = str(v)
    plain = s and all(c.isalnum() or c in "._- '()" for c in s) and not s[0].isdigit() and s.lower() not in ("true", "false", "null", "yes", "no", "on", "off")
    if plain and ":" not in s and not s.startswith(("'", " ")) and "'" not in s:
        return s
    return '"' + s.replace("\\", "\\\\").replace('"', '\\"') + '"'


def flow(v) -> str:
    if isinstance(v, dict):
        return "{" + ", ".join(f"{k}: {flow(x)}" for k, x in v.items()) + "}"
    if isinstance(v, list):
        return "[" + ", ".join(flow(x) for x in v) + "]"
    return scalar(v)


def dump(m: dict) -> str:
    out = ["# GENERATED by tools/hl/harrow_map.py from tools/hl/harrow_layout.py (the floor plans' numbers). Do not edit by hand:",
           "#   tools/.venv/bin/python -m tools.hl.harrow_map",
           "# Harrow Court (research/31 section 3, docs/tomorrow/map.md). Sim space: x east, y north (the plans' y is flipped),",
           "# levels B G 1 2 3 R = floors 0..5, a storey is 3 m. Stairs are dog-legs: a stair door joins a floor's flight top",
           "# (pos) to the next floor's flight top across the half landing (pos_b). Vertical links (lift, dumbwaiter, chute,",
           "# the 1B cavity) are walker-typed: people ride the lift; the Echo travels the shafts."]
    for k in ("id", "name", "description", "entry_room", "hub_room", "escape_room", "storey_height_m"):
        out.append(f"{k}: {scalar(m[k])}")
    out.append("rooms:")
    floor = None
    for r in m["rooms"]:
        if r["floor"] != floor:
            floor = r["floor"]
            out.append(f"  # ---- floor {floor}: level {LEVELS_ORDER[floor]} ({LEVELS[LEVELS_ORDER[floor]]['title']})")
        out.append("  - " + flow(r))
    for key in ("doors", "solids", "flights", "landings", "exits", "states"):
        out.append(f"{key}:")
        out.extend("  - " + flow(x) for x in m[key])
    out.append("links:")
    for ln in m["links"]:
        head = {k: v for k, v in ln.items() if k != "nodes"}
        out.append(f"  - id: {ln['id']}")
        for k, v in head.items():
            if k != "id":
                out.append(f"    {k}: {flow(v)}")
        out.append("    nodes:")
        out.extend("      - " + flow(n) for n in ln["nodes"])
    return "\n".join(out) + "\n"


def doc(m: dict) -> str:
    out = ["# Harrow Court — map ids (Tomorrow's Files)", "",
           "Generated by `tools/hl/harrow_map.py` with `data/maps/harrow_court.yaml`; do not edit by hand. Design:",
           "`research/31_TOMORROWS_FILES.md` §3; plans: `docs/tomorrow/plans/*.svg` (same numbers, `tools/hl/harrow_layout.py`).", "",
           "## Conventions", "",
           "- **Space:** sim metres, x east, y **north** (the plan drawings have y south: `sim_y = 15 - plan_y`). Footprint 26 × 15 m.",
           "- **Levels → sim floors:** B = 0, G = 1, 1 = 2, 2 = 3, 3 = 4, R = 5. A storey is 3.0 m (`storey_height_m`); Unity puts floor f at y = 3f.",
           "  (The sim's `Vec2.FloorHeight` stays 4 m: it only weighs distances between floors.)",
           "- **Ids:** flats `room.<flat>_<room>` (`room.2b_kitchen`, `room.3d_darkroom`); locked flats are one room `room.<flat>`",
           "  behind a `starts_locked` front door (`room.2c`); the core per level `room.<level>_corridor|stair|lift|riser`; the",
           "  building's own places by name (`room.lobby`, `room.laundry`, `room.bin_store`, `room.lift_pit`, `room.lift_motor_room`).",
           "- **Stairs** are dog-legs: `door.stair_<from>_<to>` joins the lower floor's flight top (`pos`) to the upper floor's",
           "  (`pos_b`) across the half landing; a solid spine between the flights makes walkers go round by the landing.",
           "  Stairs are for players and people (`walkers`); the Echo travels the structure instead (links).",
           "- **Vertical links** (`links:`): `link.lift` (stops G–3 for riders; pit and motor room for the Echo), `link.dumbwaiter`",
           "  (only `hatch.dumbwaiter_2b_kitchen` and the stair-wall core hatches open), `link.chute` (one way down to the bin store),",
           "  `link.cavity_1b` (1B kitchen ↔ the lift shaft). Edges are walker-typed; the lift car's state lives in the sim (`LiftCar`).",
           "- **States:** `state.today` (lights on) and `state.tomorrow` (dark, police tape on `door.2b_front`, the lift stuck",
           "  between `stop.lift_1` and `stop.lift_2`).", ""]
    for floor, lv in enumerate(LEVELS_ORDER):
        out.append(f"## Floor {floor} — level {lv}: {LEVELS[lv]['title']}")
        out.append("")
        out.append("| Room id | Name | Kind | Light (today) |")
        out.append("|---|---|---|---|")
        for r in m["rooms"]:
            if r["floor"] == floor:
                out.append(f"| `{r['id']}` | {r['name']} | {r['kind']}{' (outdoor)' if r.get('outdoor') else ''} | {r['light']} |")
        out.append("")
        ds = [d for d in m["doors"] if any(x["id"] in (d["a"], d["b"]) and x["floor"] == floor for x in m["rooms"]) and d.get("kind") != "stairs"]
        out.append("Doors: " + ", ".join(f"`{d['id']}`" + (" (locked)" if d.get("starts_locked") else "") for d in ds))
        out.append("")
    out.append("## Vertical links")
    out.append("")
    for d in m["doors"]:
        if d.get("kind") == "stairs":
            out.append(f"- `{d['id']}`: `{d['a']}` → `{d['b']}` (walkers: {', '.join(d['walkers'])})")
    for ln in m["links"]:
        nodes = ", ".join(f"`{n['id']}` ({n['room']}{'' if n.get('openable', True) else ', painted shut'})" for n in ln["nodes"])
        out.append(f"- `{ln['id']}` ({ln['kind']}{', one way ' + ln['one_way'] if ln.get('one_way') else ''}): {nodes}")
    out.append("")
    return "\n".join(out)


def main(argv=None) -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--check", action="store_true", help="fail if the generated files are out of date")
    a = ap.parse_args(argv)
    m = build()
    want = {MAP_PATH: dump(m), DOC_PATH: doc(m)}
    if a.check:
        stale = [str(p.relative_to(ROOT)) for p, text in want.items() if not p.exists() or p.read_text(encoding="utf-8") != text]
        if stale:
            print("harrow_map: out of date: " + ", ".join(stale) + " (run tools/.venv/bin/python -m tools.hl.harrow_map)", file=sys.stderr)
            return 1
        print("harrow_map: up to date")
        return 0
    for p, text in want.items():
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text(text, encoding="utf-8")
    print(f"harrow_map: {len(m['rooms'])} rooms, {len(m['doors'])} doors, {len(m['links'])} links -> {MAP_PATH.relative_to(ROOT)}, {DOC_PATH.relative_to(ROOT)}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
