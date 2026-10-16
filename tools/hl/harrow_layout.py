"""Harrow Court's layout: the one set of numbers behind the floor plans (harrow_plans.py) and the game's map
(harrow_map.py -> data/maps/harrow_court.yaml). research/31_TOMORROWS_FILES.md section 3.

Everything here is in PLAN space: metres, x east, y SOUTH (north at the top of the drawings). The map generator flips y
into sim space (y north): sim_y = D - plan_y. Levels are B, G, 1, 2, 3, R; their sim floors are 0..5 (FLOOR).
"""
from __future__ import annotations

W, D = 26.0, 15.0              # footprint
WALL = 0.3                     # outer wall
COR_Y0, COR_Y1 = 6.6, 8.4      # corridor band (1.8 m)
CORE_X0, CORE_X1 = 10.5, 15.5  # stair/lift core
STOREY = 3.0                   # floor to floor (2.6 m flats under a dropped ceiling, 2.8 m lobby)
SLAB = 0.2                     # floor/ceiling slab

LEVELS_ORDER = ["B", "G", "1", "2", "3", "R"]
FLOOR = {lv: i for i, lv in enumerate(LEVELS_ORDER)}       # sim floor index: B = 0 ... R = 5

# ---- the core (plan numbers; the stair room is the stairwell between the core walls)
STAIR = (10.7, 0.5, 13.8, 6.3)             # the flights and landings as drawn
STAIR_ROOM = (CORE_X0, WALL, 13.9, COR_Y0)  # the stairwell room (walls on its edges)
LIFT = (14.0, 4.7, 15.3, 6.3)              # cage lift shaft as drawn
LIFT_ROOM = (13.9, 4.7, CORE_X1, COR_Y0)   # the lift landing/car room (its gate on the corridor wall)
DUMBWAITER = (14.6, 3.8, 15.3, 4.5)
CHUTE = (14.6, 2.6, 15.3, 3.3)
# a dog-leg stair: from each floor's landing (south, by the corridor) the first flight climbs north up the WEST half to a
# half landing at the north wall; the second climbs south down the EAST half to the next floor's landing.
STAIR_LANDING_Y = 5.2          # floor landing: y 5.2 .. corridor
HALF_LANDING_Y = 1.7           # half landing: north wall .. y 1.7
SPINE_X0, SPINE_X1 = 12.2, 12.3  # the wall between the two flights
WEST_FLIGHT = (STAIR[0], HALF_LANDING_Y, SPINE_X0, STAIR_LANDING_Y)
EAST_FLIGHT = (SPINE_X1, HALF_LANDING_Y, STAIR[2], STAIR_LANDING_Y)
STAIR_UP_FROM = (11.3, 1.1)    # where a floor's flight reaches the half landing (sim: the stair door, lower side)
STAIR_UP_TO = (13.2, 1.1)      # where the next floor's flight leaves it (sim: the stair door, upper side)


def flat_rooms(x0: float, y0: float, x1: float, y1: float, corridor_below: bool, core_west: bool):
    """A flat's rooms (kitchen beside the core, where the dumbwaiter hatch is). Returns [(name, x0, y0, x1, y1)]."""
    w, d = x1 - x0, y1 - y0

    def r(name, a, b, c, e):            # local (a..c across from the core side, b..e from the outer wall)
        if core_west:
            ax0, ax1 = x0 + a, x0 + c
        else:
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


# which rooms of a flat open into which (the hall serves the kitchen, bathroom and living room; the box room opens off
# the living room and leads on to the bedroom)
FLAT_DOORS = [("Hall", "Kitchen"), ("Hall", "Bath"), ("Hall", "Living"), ("Living", "Box"), ("Box", "Bedroom")]


def flats():
    n0, n1 = WALL, COR_Y0
    s0, s1 = COR_Y1, D - WALL
    return {
        "A": (WALL, n0, CORE_X0, n1, True, False),    # north-west: core to the east
        "B": (CORE_X1, n0, W - WALL, n1, True, True),  # north-east: core to the west
        "C": (WALL, s0, CORE_X0, s1, False, False),
        "D": (CORE_X1, s0, W - WALL, s1, False, True),
    }


def front_door(key: str) -> tuple[float, float]:
    """The flat's front door on the corridor wall: the middle of its hall's corridor side."""
    x0, y0, x1, y1, cor_below, core_west = flats()[key]
    hall = [r for r in flat_rooms(x0, y0, x1, y1, cor_below, core_west) if r[0] == "Hall"][0]
    return ((hall[1] + hall[3]) / 2, COR_Y0 if cor_below else COR_Y1)


def core_items(level: str):
    items = [("Stair", *STAIR, "stair")]
    items.append(("Lift", *LIFT, "lift"))
    items.append(("Dumbwaiter", *DUMBWAITER, "shaft"))   # beside the kitchens (its hatch opens into 2B's)
    items.append(("Chute", *CHUTE, "shaft"))
    return items


def detailed(level: str, key: str) -> bool:
    """Is this flat drawn (and built) room by room? Open flats on the residential floors; the lounge is one room."""
    return key in LEVELS[level]["open"] and level in ("1", "2", "3", "G") and not (level == "G" and key == "B")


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

# street door (lobby, south wall) and the basement back door to the yard (bin store, south wall): x0, width
STREET_DOOR = (12.2, 1.6)
YARD_DOOR = (22.0, 1.0)
