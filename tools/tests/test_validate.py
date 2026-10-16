import shutil
from pathlib import Path

import pytest
import yaml

from tools.hl.validate import ROOT, validate


@pytest.fixture
def data(tmp_path):
    """A writable copy of the real data/ folder."""
    dst = tmp_path / "data"
    shutil.copytree(ROOT / "data", dst)
    return dst


def edit(path: Path, fn):
    doc = yaml.safe_load(path.read_text())
    fn(doc)
    path.write_text(yaml.safe_dump(doc, sort_keys=False))


def test_real_data_is_valid():
    assert validate() == []


def test_yaml_syntax_error_reports_line(data):
    (data / "items" / "broken.yaml").write_text("id: item.broken\nname: [unclosed\n")
    errs = validate(data)
    assert any("broken.yaml" in e and "YAML syntax error" in e for e in errs)


@pytest.mark.parametrize("folder,file,mutate,needle", [
    ("laws", "flees_bell.yaml", lambda d: d.pop("tells"), "'tells' is a required property"),
    ("laws", "flees_bell.yaml", lambda d: d.update(visibility="sometimes"), "visibility"),
    ("laws", "flees_bell.yaml", lambda d: d.update(clues=d["clues"][:1]), "clues"),
    ("bodies", "matron.yaml", lambda d: d["attacks"][0].update(windup_s=0.3), "less than the minimum of 0.6"),
    ("items", "salt_pouch.yaml", lambda d: d.update(kind="weapon"), "kind"),
    ("maps", "test_grid.yaml", lambda d: d["rooms"][0].update(rect=[0, 0, 8]), "rect"),
    ("director", "default.yaml", lambda d: d["pacing"].pop("peak_threshold"), "peak_threshold"),
    ("puzzles", "valve_routing.yaml", lambda d: d.update(players=9), "players"),
])
def test_schema_violations_are_caught(data, folder, file, mutate, needle):
    edit(data / folder / file, mutate)
    errs = validate(data)
    assert errs, "expected a schema error"
    assert any(file in e and needle in e for e in errs), errs


def test_unknown_binding_component(data):
    edit(data / "laws" / "flees_bell.yaml", lambda d: d.update(binding_components=["item.does_not_exist"]))
    assert any("unknown item item.does_not_exist" in e for e in validate(data))


def test_conflict_with_unknown_law(data):
    edit(data / "laws" / "flees_bell.yaml", lambda d: d.update(conflicts=[{"law": "law.nope", "reason": "x"}]))
    assert any("unknown law law.nope" in e for e in validate(data))


def test_body_pool_unknown_law(data):
    edit(data / "bodies" / "matron.yaml", lambda d: d["law_pool"].append("law.ghost"))
    assert any("law_pool names unknown law law.ghost" in e for e in validate(data))


def test_door_to_missing_room(data):
    edit(data / "maps" / "test_grid.yaml", lambda d: d["doors"][0].update(b="room.zzz"))
    errs = validate(data)
    assert any("room.zzz" in e and "not a room" in e for e in errs)


def test_unreachable_room(data):
    def isolate(d):
        d["doors"] = [x for x in d["doors"] if "room.f" not in (x["a"], x["b"])]
    edit(data / "maps" / "test_grid.yaml", isolate)
    assert any("room.f cannot be reached" in e for e in validate(data))


def test_scenario_room_must_exist(data):
    edit(data / "laws" / "flees_bell.yaml", lambda d: d["tests"][0]["setup"]["entity"].update(room="room.nowhere"))
    assert any("room room.nowhere not in map.test_grid" in e for e in validate(data))


def test_file_name_must_match_id(data):
    (data / "items" / "salt_pouch.yaml").rename(data / "items" / "salt.yaml")
    assert any("should be named salt_pouch.yaml" in e for e in validate(data))


def test_map_requires_must_be_met_by_a_real_map(data):
    edit(data / "laws" / "flees_bell.yaml", lambda d: d.update(map_requires={"bell": 9}))
    assert any("no map in data/maps/ meets map_requires" in e for e in validate(data))


def test_errors_carry_line_numbers(data):
    edit(data / "bodies" / "matron.yaml", lambda d: d["attacks"][0].update(windup_s=0.1))
    err = next(e for e in validate(data) if "matron.yaml" in e)
    path, line, *_ = err.split(":")
    assert int(line) > 1


def test_door_point_inside_a_third_room_is_caught(data):
    def bad(d):
        for door in d["doors"]:
            if door["id"] == "door.stair_upper":
                door["pos"] = [42, 2]  # lands inside the Matron's office on floor 1
    edit(data / "maps" / "saltmarsh_slice.yaml", bad)
    errs = validate(data)
    assert any("does not touch room.ward_upper" in e or "lies inside room.matron_office" in e for e in errs), errs


def test_a_solid_may_not_block_a_doorway_or_lie_outside_every_room(data):
    def bad(d):
        d["solids"].append({"id": "solid.over_the_door", "floor": 1, "box": [39.5, 0.8, 40.5, 1.6]})   # on door.upper_office
        d["solids"].append({"id": "solid.nowhere", "floor": 1, "box": [100, 100, 101, 101]})
    edit(data / "maps" / "saltmarsh_slice.yaml", bad)
    errs = validate(data)
    assert any("solid.over_the_door blocks the way through door.upper_office" in e for e in errs), errs
    assert any("solid.nowhere lies in no room" in e for e in errs), errs


def test_law_must_be_markable_without_witnessing(data):
    def weaken(d):
        for c in d["clues"]:
            if c["type"] != "behaviour":
                c["strength"] = 0.2
    edit(data / "laws" / "flees_bell.yaml", weaken)
    assert any("searchable clues sum to" in e for e in validate(data))


def test_incident_needs_a_known_consequence(data):
    edit(data / "director" / "default.yaml", lambda d: d["incidents"]["deck"][0].update(consequence="boo"))
    assert any("boo" in e for e in validate(data))


def test_incidents_cannot_be_spammed(data):
    edit(data / "director" / "default.yaml", lambda d: d["incidents"].update(min_gap_s=5))
    assert any("min_gap_s" in e or "minimum" in e for e in validate(data))
