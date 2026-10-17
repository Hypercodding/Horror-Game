"""tools/hl/soundscape_check.py: a map's sound (data/audio) names real floors, states, rooms and clips, covers every
floor in every state, gives every case sound a clip, and keeps the Low tier small."""
import shutil
from pathlib import Path

import pytest
import yaml

from tools.hl.validate import ROOT, validate

AUDIO = "audio/harrow_court.yaml"


@pytest.fixture
def data(tmp_path):
    dst = tmp_path / "data"
    shutil.copytree(ROOT / "data", dst)
    return dst


def edit(path: Path, fn):
    doc = yaml.safe_load(path.read_text())
    fn(doc)
    path.write_text(yaml.safe_dump(doc, sort_keys=False))


def audio_errors(errs):
    return [e for e in errs if "audio/" in e]


def test_the_real_soundscape_is_valid():
    assert audio_errors(validate()) == []


@pytest.mark.parametrize("mutate,needle", [
    (lambda d: d["beds"][0].update(floors=[9]), "floor 9 is not in map.harrow_court"),
    (lambda d: d["beds"][0].update(states=["state.yesterday"]), "no state state.yesterday"),
    (lambda d: d["beds"][0]["layers"][0].update(clip="amb_does_not_exist"), "clip amb_does_not_exist has no file"),
    (lambda d: d.update(beds=[b for b in d["beds"] if b["id"] != "bed.tomorrow.roof"]), "no bed for floor 5 in state.tomorrow"),
    (lambda d: d["zones"][0].update(rooms=["room.nowhere"]), "no room room.nowhere"),
    (lambda d: d["emitters"][0].update(pos=[40.0, 40.0]), "is outside room.boiler"),
    (lambda d: d["surfaces"]["rules"][2].update(rooms=["room.*_nothing"]), "pattern room.*_nothing matches no room"),
    (lambda d: d.update(cues=[c for c in d["cues"] if c["key"] != "sound.piano_starts"]), "plays sound.piano_starts: no cue here"),
    (lambda d: d["phone"].update(cues=[c for c in d["phone"]["cues"] if c["key"] != "sound.machine_beep"]), "plays sound.machine_beep: no phone cue"),
    (lambda d: d["budgets"][0].update(beds=4, emitters=4, oneshots=4), "the Low tier plays at most 8"),
    (lambda d: d["beds"][0]["oneshots"][0].update(every_s=[30, 10]), "must not exceed"),
    (lambda d: d["beds"][0]["layers"][0].update(volume=1.5), "volume"),
])
def test_mistakes_are_reported(data, mutate, needle):
    edit(data / AUDIO, mutate)
    errs = audio_errors(validate(data))
    assert any(needle in e for e in errs), errs
