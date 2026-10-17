"""tools/validate on Tomorrow's Files cases (data/scenarios/, tools/hl/story_check.py)."""
import shutil
from pathlib import Path

import pytest
import yaml

from tools.hl.validate import ROOT, validate

CASE = "case1_kitchen_2b.yaml"


@pytest.fixture
def data(tmp_path):
    dst = tmp_path / "data"
    shutil.copytree(ROOT / "data", dst)
    return dst


def edit(data: Path, fn):
    path = data / "scenarios" / CASE
    doc = yaml.safe_load(path.read_text())
    fn(doc)
    path.write_text(yaml.safe_dump(doc, sort_keys=False))


def errors(data):
    return [e for e in validate(data) if CASE in e]


def person(doc, pid):
    return next(p for p in doc["people"] if p["id"] == pid)


def test_case1_is_valid():
    assert [e for e in validate() if "scenarios" in e] == []


def test_schema_refuses_a_bad_time(data):
    edit(data, lambda d: d["events"][0].update(at="25:00"))
    assert any("25:00" in e for e in errors(data))


def test_flag_typo_is_caught(data):
    edit(data, lambda d: d["events"][3].update(requires=["sheets_takne"]))
    assert any("flag sheets_takne is never set" in e for e in errors(data))


def test_every_truth_needs_two_clues(data):
    edit(data, lambda d: d.update(clues=[c for c in d["clues"] if c["id"] not in ("clue.police_letter", "clue.under_bed")]))
    assert any("truth.motive is revealed by 1 clue" in e for e in errors(data))


def test_rooms_must_exist_in_the_case_map(data):
    edit(data, lambda d: d["clues"][0].update(room="room.nowhere"))
    assert any("room room.nowhere is not in map.harrow_court" in e for e in errors(data))


def test_unknown_person_and_clue(data):
    def f(d):
        d["events"][2]["actor"] = "person.nobody"
        d["interventions"][0]["needs_clues_any"] = ["clue.nothing"]
    edit(data, f)
    errs = errors(data)
    assert any("unknown person person.nobody" in e for e in errs)
    assert any("unknown clue clue.nothing" in e for e in errs)


def test_schedules_must_not_overlap(data):
    edit(data, lambda d: person(d, "person.irene_vale")["schedule"][1].update({"from": "15:30"}))
    assert any("overlap" in e for e in errors(data))


def test_fallback_outcome_must_be_last_and_unconditional(data):
    edit(data, lambda d: d["outcomes"][-1].update(requires=["irene_dead"]))
    assert any("fallback" in e for e in errors(data))


def test_today_must_end_before_the_deadline_begins(data):
    edit(data, lambda d: d["stages"]["deadline"].update({"from": "17:00"}))
    assert any("today.to <= deadline.from" in e for e in errors(data))


def test_case1_jumps_from_the_afternoon_to_the_night():
    st = yaml.safe_load((ROOT / "data" / "scenarios" / CASE).read_text())["stages"]   # owner decision D-24
    assert (st["today"]["from"], st["today"]["to"], st["deadline"]["from"]) == ("15:00", "18:00", "23:10")
    assert (st["today"]["light"], st["deadline"]["light"], st["tomorrow"]["light"]) == ("afternoon", "night", "night")


def test_schema_refuses_an_unknown_light(data):
    edit(data, lambda d: d["stages"]["today"].update(light="teatime"))
    assert any("teatime" in e for e in errors(data))


def test_nothing_may_happen_inside_the_time_jump(data):
    def f(d):
        d["events"][0]["at"] = "20:00"                                   # Today ends 18:00, the Deadline starts 23:10
        d["interventions"][0].update({"from": "19:00", "to": "21:00"})
    edit(data, f)
    errs = errors(data)
    assert sum("inside the time jump" in e for e in errs) == 2


def test_dialogue_has_two_or_three_choices(data):
    edit(data, lambda d: person(d, "person.irene_vale")["dialogue"][0].update(choices=person(d, "person.irene_vale")["dialogue"][0]["choices"][:1]))
    assert errors(data)
