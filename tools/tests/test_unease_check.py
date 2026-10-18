"""tools/validate on a case's Tomorrow incidents (data/scenarios/<case>_unease.yaml, schema story_unease, tools/hl/unease_check.py)."""
import shutil
from pathlib import Path

import pytest
import yaml

from tools.hl.validate import ROOT, validate

FILE = "case1_kitchen_2b_unease.yaml"


@pytest.fixture
def data(tmp_path):
    dst = tmp_path / "data"
    shutil.copytree(ROOT / "data", dst)
    return dst


def edit(data: Path, fn):
    path = data / "scenarios" / FILE
    doc = yaml.safe_load(path.read_text())
    fn(doc)
    path.write_text(yaml.safe_dump(doc, sort_keys=False))


def errors(data):
    return [e for e in validate(data) if FILE in e]


def inc(doc, iid):
    return next(i for i in doc["incidents"] if i["id"] == iid)


def test_the_unease_is_valid_and_not_read_as_a_case(data):
    assert errors(data) == []
    assert not any("scenario_unease" in e and "case1_kitchen_2b.yaml" in e for e in validate(data))


def test_a_beat_must_name_a_room_of_the_map(data):
    edit(data, lambda d: inc(d, "unease.kitchen_clock")["beat"].update(ids=["room.nowhere"]))
    assert any("room.nowhere" in e for e in errors(data))


def test_a_clue_beat_must_name_a_clue_of_the_case(data):
    edit(data, lambda d: inc(d, "unease.breath_close")["beat"]["ids"].append("clue.nope"))
    assert any("clue.nope" in e for e in errors(data))


def test_the_presentation_must_be_one_unity_stages(data):
    edit(data, lambda d: inc(d, "unease.lamp_dies").update(presentation="unease.jumpscare"))
    assert any("unease.jumpscare is not one Unity stages" in e for e in errors(data))


def test_a_stopped_clock_incident_cannot_use_a_ticking_clock(data):
    edit(data, lambda d: inc(d, "unease.kitchen_clock")["place"].update(clock_stopped="clock.1a_hall"))
    assert any("starts ticking" in e for e in errors(data))


def test_windows_run_forwards_and_ids_are_unique(data):
    def bad(d):
        inc(d, "unease.radio_on")["random"]["window_s"] = [500, 100]
        d["incidents"].append(dict(inc(d, "unease.lift_bell")))
    edit(data, bad)
    e = errors(data)
    assert any("runs backwards" in x for x in e)
    assert any("duplicate incident unease.lift_bell" in x for x in e)


def test_schema_refuses_an_unknown_place_rule(data):
    edit(data, lambda d: inc(d, "unease.steps_above")["place"].update(rule="teleport"))
    assert any("teleport" in e for e in errors(data))
