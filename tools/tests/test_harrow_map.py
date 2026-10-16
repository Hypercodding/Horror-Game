"""Harrow Court's map data is generated from the floor plans' numbers and stays in step with them."""
import re

import yaml

from tools.hl import harrow_layout as L
from tools.hl import harrow_map, harrow_plans


def test_generated_files_are_up_to_date():
    assert harrow_map.main(["--check"]) == 0


def test_map_matches_what_the_generator_builds():
    on_disk = yaml.safe_load(harrow_map.MAP_PATH.read_text())
    assert on_disk == yaml.safe_load(harrow_map.dump(harrow_map.build()))


def test_plans_and_map_share_one_layout():
    # the plan module draws with the layout module's own objects, not copies of the numbers
    assert harrow_plans.flats is L.flats and harrow_plans.flat_rooms is L.flat_rooms and harrow_plans.LEVELS is L.LEVELS
    m = harrow_map.build()
    svg = harrow_plans.plan("2")
    # every front door drawn on the second-floor plan (open flats) is a front door of the map (same x)
    xs = sorted(round((float(a) - harrow_plans.PAD) / harrow_plans.S + 0.45, 2)
                for a, _b in re.findall(r'<line x1="([\d.]+)" y1="([\d.]+)" x2="[\d.]+" y2="[\d.]+" stroke="#efe9dc"', svg))
    fronts = sorted(round(d["pos"][0], 2) for d in m["doors"] if d["id"].startswith("door.2") and d["id"].endswith("_front") and not d.get("starts_locked"))
    assert xs == fronts


def _overlap(a, b):
    return a[0] < b[0] + b[2] - 1e-6 and b[0] < a[0] + a[2] - 1e-6 and a[1] < b[1] + b[3] - 1e-6 and b[1] < a[1] + a[3] - 1e-6


def test_rooms_fit_the_footprint_and_never_overlap():
    m = harrow_map.build()
    by_floor = {}
    for r in m["rooms"]:
        x, y, w, d = r["rect"]
        assert 0 <= x and x + w <= L.W and 0 <= y and y + d <= L.D, r["id"]
        by_floor.setdefault(r["floor"], []).append(r)
    assert sorted(by_floor) == [0, 1, 2, 3, 4, 5]
    for rooms in by_floor.values():
        for i, a in enumerate(rooms):
            for b in rooms[i + 1:]:
                assert not _overlap(a["rect"], b["rect"]), (a["id"], b["id"])


def test_the_ids_the_story_uses_exist():
    ids = {r["id"] for r in harrow_map.build()["rooms"]}
    for rid in ("room.2b_kitchen", "room.2b_hall", "room.2b_bath", "room.laundry", "room.lobby", "room.3d_darkroom",
                "room.1a_hall", "room.2a_living", "room.2d_hall", "room.g1_living", "room.bin_store", "room.lift_pit",
                "room.lift_motor_room", "room.2_corridor", "room.2_stair", "room.2_lift"):
        assert rid in ids, rid


def test_locked_flats_have_locked_front_doors():
    m = harrow_map.build()
    locked = {d["b"] for d in m["doors"] if d.get("starts_locked")}
    for flat in ("g3", "g4", "1d", "2c", "3a", "3b", "3c"):
        assert f"room.{flat}" in locked
    for flat in ("g1", "1a", "1b", "1c", "2a", "2b", "2d", "3d"):
        assert not any(d["id"] == f"door.{flat}_front" and d.get("starts_locked") for d in m["doors"])
