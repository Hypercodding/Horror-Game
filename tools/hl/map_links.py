"""Cross-checks for a map's vertical links, stair geometry, exits and states (validate.py calls check() per map).
Harrow Court (data/maps/harrow_court.yaml) is the first map that has them; Saltmarsh has none and is unaffected."""
from __future__ import annotations


def _touches(room: dict, p, tol: float = 0.05) -> bool:
    if not (isinstance(room.get("rect"), list) and len(room["rect"]) == 4):
        return True
    x, y, w, d = room["rect"]
    return x - tol <= p[0] <= x + w + tol and y - tol <= p[1] <= y + d + tol


def _box_in_room(room: dict, b, tol: float = 0.05) -> bool:
    x, y, w, d = room["rect"]
    return x - tol <= b[0] and b[2] <= x + w + tol and y - tol <= b[1] and b[3] <= y + d + tol


def check(d, rooms: dict, report) -> None:
    data = d.data
    doors = {x["id"]: x for x in data.get("doors", [])}
    nodes: dict[str, tuple[dict, dict]] = {}
    for li, link in enumerate(data.get("links", []) or []):
        floors = []
        for ni, n in enumerate(link.get("nodes", [])):
            if n["id"] in nodes:
                report.add(d, ["links", li, "nodes", ni, "id"], f"duplicate link node {n['id']}")
            nodes[n["id"]] = (link, n)
            room = rooms.get(n["room"])
            if room is None:
                report.add(d, ["links", li, "nodes", ni, "room"], f"link node room {n['room']} is not in this map")
                continue
            floors.append(room["floor"])
            if not _touches(room, n["pos"]):
                report.add(d, ["links", li, "nodes", ni, "pos"], f"{n['id']} at {n['pos']} is not on {n['room']}")
            gate = n.get("gate")
            if gate is not None:
                g = doors.get(gate)
                if g is None:
                    report.add(d, ["links", li, "nodes", ni, "gate"], f"unknown gate door {gate}")
                elif n["room"] not in (g["a"], g["b"]) or g.get("kind") != "lift_gate":
                    report.add(d, ["links", li, "nodes", ni, "gate"], f"{gate} must be a lift_gate opening into {n['room']}")
        usable = [n for n in link.get("nodes", []) if n.get("openable", True)]
        if len(usable) < 2:
            report.add(d, ["links", li, "nodes"], f"{link['id']} needs at least two nodes that open")
        if link["kind"] == "lift":
            if floors != sorted(floors) or len(set(floors)) != len(floors):
                report.add(d, ["links", li, "nodes"], f"{link['id']}: one node per floor, bottom to top")
            car = link.get("car")
            stops = [n["id"] for n in link.get("nodes", []) if n.get("gate")]
            if car is None or car.get("start") not in stops:
                report.add(d, ["links", li, "car"], f"{link['id']}: car.start must be a stop (a node with a gate)")
    for si, st in enumerate(data.get("states", []) or []):
        for r in st.get("dim_rooms", []) or []:
            if r not in rooms:
                report.add(d, ["states", si, "dim_rooms"], f"unknown room {r}")
        for key in ("taped_doors", "locked_doors"):
            for x in st.get(key, []) or []:
                if x not in doors:
                    report.add(d, ["states", si, key], f"unknown door {x}")
        stuck = st.get("lift_stuck_between")
        if stuck:
            pair = [nodes.get(x) for x in stuck]
            if not all(pair) or pair[0][0] is not pair[1][0] or pair[0][0]["kind"] != "lift":
                report.add(d, ["states", si, "lift_stuck_between"], f"{stuck} must be two stops of one lift")
            else:
                stops = [n["id"] for n in pair[0][0]["nodes"] if n.get("gate")]
                i0, i1 = sorted(stops.index(x) for x in stuck) if all(x in stops for x in stuck) else (0, 0)
                if i1 - i0 != 1:
                    report.add(d, ["states", si, "lift_stuck_between"], f"{stuck} must be adjacent stops")
    stairs = [r for r in rooms.values() if r.get("kind") == "stairs"]
    for key in ("flights", "landings"):
        for i, f in enumerate(data.get(key, []) or []):
            b = f["box"]
            if not (b[0] < b[2] and b[1] < b[3]):
                report.add(d, [key, i, "box"], f"{f['id']}: box must be [x0, y0, x1, y1]")
            elif not any(r["floor"] == f["floor"] and _box_in_room(r, b) for r in stairs):
                report.add(d, [key, i, "box"], f"{f['id']} is not inside a stairwell on floor {f['floor']}")
    for i, e in enumerate(data.get("exits", []) or []):
        room = rooms.get(e["room"])
        if room is None:
            report.add(d, ["exits", i, "room"], f"exit room {e['room']} is not in this map")
        elif not _touches(room, e["pos"]):
            report.add(d, ["exits", i, "pos"], f"{e['id']} at {e['pos']} is not on {e['room']}")
