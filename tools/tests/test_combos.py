import shutil

import pytest
import yaml

from tools.hl.combos import run
from tools.hl.validate import ROOT

BAD_LAW = {
    "id": "law.silent_stalker", "name": "It makes no sound and no sign.", "module": "silent_stalker",
    "visibility": "discoverable", "hooks": ["perception"],
    "tells": {"audio": None, "visual": None},
    "suppresses_tells": ["chase_audio", "chase_visual"],
    "cancels_channels": ["observe", "light", "sound", "silence", "item", "distance", "break_sight"],
    "cost": "x", "counterplay": [{"channel": "block_path", "text": "x"}],
    "clues": [{"id": "clue.ss1", "type": "behaviour", "strength": 0.5, "text": "x"},
              {"id": "clue.ss2", "type": "behaviour", "strength": 0.5, "text": "x"}],
    "binding_components": ["item.salt_pouch"], "map_requires": {},
    "tests": [{"name": "a", "setup": {"entity": {"room": "room.a"}}, "ticks": 1, "expect": {"entity_moved": False}},
              {"name": "b", "setup": {"entity": {"room": "room.a"}}, "ticks": 1, "expect": {"entity_moved": False}}],
}


@pytest.fixture
def data(tmp_path):
    dst = tmp_path / "data"
    shutil.copytree(ROOT / "data", dst)
    return dst


def test_all_220_sets_are_checked():
    results = run(ROOT / "data", "body.matron", "map.saltmarsh_slice", None)
    assert len(results) == 220


def test_declared_conflict_fails():
    results = run(ROOT / "data", "body.matron", "map.saltmarsh_slice", None)
    bad = [r for r in results if {"law.unobserved_motion", "law.hides_among_ordinary"} <= set(r.laws)]
    assert bad and all(not r.ok for r in bad)


def test_unfair_law_is_rejected(data):
    (data / "laws" / "silent_stalker.yaml").write_text(yaml.safe_dump(BAD_LAW, sort_keys=False))
    body = yaml.safe_load((data / "bodies" / "matron.yaml").read_text())
    body["law_pool"].append("law.silent_stalker")
    (data / "bodies" / "matron.yaml").write_text(yaml.safe_dump(body, sort_keys=False))
    results = run(data, "body.matron", "map.saltmarsh_slice", None)
    with_bad = [r for r in results if "law.silent_stalker" in r.laws]
    assert with_bad and not any(r.ok for r in with_bad)
    reasons = " ".join(" ".join(r.reasons) for r in with_bad)
    assert "both chase tells suppressed" in reasons
    assert "counterplay channel" in reasons


def test_map_shortfall_fails(data):
    m = yaml.safe_load((data / "maps" / "saltmarsh_slice.yaml").read_text())
    for r in m["rooms"]:
        (r.get("features") or {}).pop("mirror", None)
    (data / "maps" / "saltmarsh_slice.yaml").write_text(yaml.safe_dump(m, sort_keys=False))
    results = run(data, "body.matron", "map.saltmarsh_slice", None)
    mirror_sets = [r for r in results if "law.unobserved_motion" in r.laws]
    assert all(not r.ok for r in mirror_sets)
    assert any("mirror" in x for r in mirror_sets for x in r.reasons)


def test_csv_written(tmp_path):
    out = tmp_path / "combos.csv"
    run(ROOT / "data", "body.matron", "map.saltmarsh_slice", out)
    lines = out.read_text().splitlines()
    assert lines[0].startswith("law_a,law_b,law_c,result") and len(lines) == 221
