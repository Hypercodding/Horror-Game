"""tools/validate on a case's office text (data/scenarios/<case>_text.yaml, schema story_text, tools/hl/story_check.py)."""
import shutil
from pathlib import Path

import pytest
import yaml

from tools.hl.validate import ROOT, validate

TEXT = "case1_kitchen_2b_text.yaml"


@pytest.fixture
def data(tmp_path):
    dst = tmp_path / "data"
    shutil.copytree(ROOT / "data", dst)
    return dst


def edit(data: Path, fn):
    path = data / "scenarios" / TEXT
    doc = yaml.safe_load(path.read_text())
    fn(doc)
    path.write_text(yaml.safe_dump(doc, sort_keys=False))


def errors(data):
    return [e for e in validate(data) if TEXT in e]


def test_the_text_is_valid_and_not_read_as_a_case():
    assert [e for e in validate() if "scenarios" in e] == []


def test_a_voicemail_must_be_an_outcomes(data):
    edit(data, lambda d: d["calls"].append({"id": "vm.case1.nobody", "kind": "voicemail", "from": "x", "lines": [{"who": "", "text": "hi"}]}))
    assert any("vm.case1.nobody is not any outcome's voicemail" in e for e in errors(data))


def test_a_paper_needs_a_real_outcome(data):
    edit(data, lambda d: d.setdefault("papers", []).append({"outcome": "outcome.nope", "headline": "X"}))
    assert any("unknown outcome outcome.nope" in e for e in errors(data))


def test_schema_refuses_an_unknown_kind(data):
    edit(data, lambda d: d["calls"][0].update(kind="letter"))
    assert any("letter" in e for e in errors(data))


def test_the_id_must_name_the_case(data):
    edit(data, lambda d: d.update(id="scenario_text.other_case"))
    assert any("names no case" in e for e in errors(data))


def test_a_call_variant_names_a_real_clue(data):
    edit(data, lambda d: next(c for c in d["calls"] if c["id"] == "call.case1.between_looked").update(if_clue="clue.nope"))
    assert any("unknown clue clue.nope" in e for e in errors(data))


def test_when_is_only_for_calls(data):
    edit(data, lambda d: next(c for c in d["calls"] if c["kind"] == "voicemail").update(when="after_tomorrow"))
    assert any("when is for calls" in e for e in errors(data))
