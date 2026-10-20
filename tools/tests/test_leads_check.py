"""tools/validate on a case's Today notebook (data/scenarios/<case>_leads.yaml, schema story_leads, tools/hl/leads_check.py)."""
import shutil
from pathlib import Path

import pytest
import yaml

from tools.hl.validate import ROOT, validate

FILE = "case1_kitchen_2b_leads.yaml"


@pytest.fixture
def data(tmp_path):
    dst = tmp_path / "data"
    shutil.copytree(ROOT / "data" / "scenarios", dst / "scenarios")
    for folder in ("laws", "bodies", "items", "maps", "director", "puzzles", "controller", "obstacles", "audio", "people"):
        if (ROOT / "data" / folder).exists():
            shutil.copytree(ROOT / "data" / folder, dst / folder)
    return dst


def edit(data: Path, fn):
    path = data / "scenarios" / FILE
    doc = yaml.safe_load(path.read_text())
    fn(doc)
    path.write_text(yaml.safe_dump(doc, sort_keys=False))


def errors(data):
    return [e for e in validate(data) if FILE in e]


def lead(doc, lid):
    return next(x for x in doc["leads"] if x["id"] == lid)


def test_the_notebook_is_valid_and_not_read_as_a_case(data):
    assert errors(data) == []
    assert not any("scenario_leads" in e and "case1_kitchen_2b.yaml" in e for e in validate(data))


def test_every_clue_must_become_a_lead(data):
    def drop(d):
        lead(d, "lead.martin")["clues"].remove("clue.knife")
        lead(d, "lead.martin")["notes"] = [n for n in lead(d, "lead.martin")["notes"] if n["clue"] != "clue.knife"]
    edit(data, drop)
    assert any("clue.knife is in no lead" in e for e in errors(data))


def test_each_clue_of_a_lead_needs_a_note(data):
    edit(data, lambda d: lead(d, "lead.hatch")["notes"].pop())
    assert any("no note says what clue.rook_notebook means" in e for e in errors(data))


def test_a_window_never_promises_more_than_the_intervention_allows(data):
    edit(data, lambda d: lead(d, "lead.milk")["steps"][0]["windows"][0].update(by="23:30"))
    assert any("outside intervention.swap_milk" in e for e in errors(data))
    edit(data, lambda d: lead(d, "lead.milk")["steps"][0]["windows"][0].update(by="23:15", **{"from": "15:00"}))
    assert any("outside intervention.swap_milk" in e for e in errors(data))


def test_windows_run_forwards(data):
    edit(data, lambda d: lead(d, "lead.sheets")["steps"][0]["windows"].reverse())
    assert any("out of order" in e for e in errors(data))


def test_rooms_people_and_interventions_must_exist(data):
    def bad(d):
        st = lead(d, "lead.hatch")["steps"][0]
        st["room"] = "room.nowhere"
        st["intervention"] = "intervention.nope"
        lead(d, "lead.hatch")["people"][0]["person"] = "person.nobody"
    edit(data, bad)
    e = errors(data)
    assert any("room.nowhere" in x for x in e)
    assert any("intervention.nope" in x for x in e)
    assert any("person.nobody" in x for x in e)


def test_hints_cover_both_sources_and_levels_with_unique_ids(data):
    edit(data, lambda d: lead(d, "lead.milk")["hints"].pop())
    assert any("exactly one phone hint at level 2" in e for e in errors(data))
    edit(data, lambda d: lead(d, "lead.milk")["hints"].append(dict(lead(d, "lead.hatch")["hints"][0], source="phone", level=2)))
    assert any("duplicate hint id" in e for e in errors(data))


def test_a_spoken_line_may_not_hold_a_stage_direction(data):
    path = data / "scenarios" / "case1_kitchen_2b.yaml"
    path.write_text(path.read_text().replace('line: "Can I help you? Visitors sign the book."',
                                             'line: "(He looks up.) Can I help you? Visitors sign the book."'))
    assert any("stage direction in brackets" in e for e in validate(data))
