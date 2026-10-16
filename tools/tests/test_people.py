"""Tomorrow's Files people (data/people -> blender/scripts/people): looks validate and point at real story people, every
style a look names is one the pipeline makes, the spec converter gives the Blender stages what they need, and every
look gets the clips its life needs from motion-capture takes that are checksummed (scripts/fetch_cmu.sh)."""
import importlib.util
import re
import sys
from pathlib import Path

import pytest
import yaml

from tools.hl.validate import ROOT, validate

PEOPLE = sorted((ROOT / "data/people").glob("*.yaml"))
SCRIPTS = ROOT / "blender/scripts/people"


def load(name, path):
    spec = importlib.util.spec_from_file_location(name, path)
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


def test_every_case1_person_has_a_look():
    case = yaml.safe_load((ROOT / "data/scenarios/case1_kitchen_2b.yaml").read_text())
    persons = {p["id"] for p in case["people"]}
    looked = {yaml.safe_load(p.read_text())["person"] for p in PEOPLE}
    # the Pryces are heard through the wall; every other household is met face to face
    assert persons - looked <= {"person.pryces"}, persons - looked


def test_looks_validate_and_cross_check(tmp_path):
    assert validate() == []
    import shutil
    dst = tmp_path / "data"
    shutil.copytree(ROOT / "data", dst)
    p = dst / "people" / "irene_vale.yaml"
    doc = yaml.safe_load(p.read_text())
    doc["person"] = "person.nobody"
    p.write_text(yaml.safe_dump(doc))
    assert any("no case in data/scenarios/ has person.nobody" in e for e in validate(dst))


def test_every_style_is_one_the_pipeline_makes():
    garments = (SCRIPTS / "garments.py").read_text()
    tables = {}
    for name in ("TOPS", "LEGS", "FEET"):
        block = garments[garments.index(f"{name} = {{"):]
        block = block[:block.index("\n}\n")]
        tables[name] = set(re.findall(r'^\s+"([a-z_]+)":', block, re.M))
    for path in PEOPLE:
        look = yaml.safe_load(path.read_text())
        o = look["outfit"]
        assert o["top"]["style"] in tables["TOPS"], path.name
        assert o["legs"]["style"] in tables["LEGS"], path.name
        assert o["feet"]["style"] in tables["FEET"], path.name


def test_make_spec_gives_the_blender_stages_a_character():
    ms = load("make_spec", SCRIPTS / "make_spec.py")
    for path in PEOPLE:
        s = ms.spec(path)
        c = s["char"]
        assert c["tag"] == s["look"]["tag"]
        assert c["base"] in ("GEO-body_male_realistic", "GEO-body_female_realistic")
        assert c["warp"] is True and 0.01 <= c["sole"] <= 0.03
        assert c["work_dir"].endswith("blender/people/" + c["tag"].lower())
        assert c["hair"] == s["look"]["hair"]["style"]


@pytest.fixture(scope="module")
def clips():
    sys.path.insert(0, str(SCRIPTS))
    try:
        return load("people_mocap_clips", SCRIPTS / "mocap_clips.py")
    finally:
        sys.path.remove(str(SCRIPTS))


def test_every_look_gets_the_clips_its_life_needs(clips):
    sums = {line.split()[1] for f in (ROOT / "blender/scripts/warden/cmu_takes.sha256", SCRIPTS / "cmu_takes.sha256")
            for line in f.read_text().splitlines() if line.strip()}
    for path in PEOPLE:
        look = yaml.safe_load(path.read_text())
        specs = clips.specs(look["gait"])
        names = {s["name"] for s in specs}
        need = {"Person_Idle", "Person_Idle2", "Person_Talk", "Person_WalkCareful", "Person_Walk", "Person_WalkStop",
                "Person_TurnL", "Person_TurnR", "Person_Turn180L", "Person_Turn180R"}
        assert need <= names, (path.name, need - names)
        if look["gait"]["style"] == "elderly":
            assert not {"Person_Jog", "Person_Run"} & names, path.name      # nobody of 81 runs down the stairs
        if "sit_table" in look["gait"].get("extra_clips", []):
            assert "Person_Sit" in names
        for s in specs:
            assert s["arm"] == ("mocap",) and s["aim"][1] == 0.0               # both arms captured, no torch
            assert f"{s['trial']}.amc" in sums and f"{s['trial'].split('_')[0]}.asf" in sums, s["trial"]
            assert s["t1"] > s["t0"]
