"""Day 42-43 acceptance: the headless Blender validator passes the good sample and fails the broken ones with clear
reasons, LODs come out at about half the triangles, and each file validates in under 30 s. Skipped without Blender."""
import json
import os
import shutil
import subprocess
from pathlib import Path

import pytest

ROOT = Path(__file__).resolve().parents[2]
BLENDER = os.environ.get("BLENDER", "/Applications/Blender.app/Contents/MacOS/Blender")
pytestmark = pytest.mark.skipif(not Path(BLENDER).exists(), reason="Blender not installed")


def blender(*args):
    return subprocess.run([BLENDER, "-b", *args], capture_output=True, text=True, timeout=300)


def validate(blend, cls, *extra):
    p = blender(str(blend), "-P", str(ROOT / "blender/scripts/validate_asset.py"), "--", "--class", cls, *extra)
    line = next(l for l in p.stdout.splitlines() if l.startswith("HL_RESULT "))
    return p.returncode, json.loads(line[len("HL_RESULT "):])


@pytest.fixture(scope="module")
def samples(tmp_path_factory):
    out = tmp_path_factory.mktemp("blend")
    p = blender("--factory-startup", "-P", str(ROOT / "blender/scripts/tests/make_samples.py"), "--", str(out))
    assert (out / "good_barrel.blend").exists(), p.stdout[-2000:] + p.stderr[-2000:]
    return out


def rules(result):
    return {e["rule"] for e in result["errors"]}


def test_good_sample_passes(samples):
    code, r = validate(samples / "good_barrel.blend", "prop", "--allow-missing-lods")
    assert code == 0 and r["passed"], r["errors"]
    assert r["seconds"] < 30


def test_broken_prop_fails_with_reasons(samples):
    code, r = validate(samples / "broken_crate.blend", "prop", "--allow-missing-lods")
    assert code == 1
    assert {"naming", "uv", "scale", "pivot", "provenance"} <= rules(r)


def test_broken_figure_fails_with_reasons(samples):
    code, r = validate(samples / "broken_figure.blend", "npc", "--allow-missing-lods")
    assert code == 1
    assert {"uv_overlap", "ngons", "influences", "provenance"} <= rules(r)
    assert any("Hunyuan" in e["message"] for e in r["errors"])


def test_missing_lods_fail_without_the_flag(samples):
    code, r = validate(samples / "good_barrel.blend", "prop")
    assert code == 1 and rules(r) == {"lods"}


def test_make_lods_halves_and_still_validates(samples, tmp_path):
    work = tmp_path / "lods.blend"
    shutil.copy(samples / "good_barrel.blend", work)
    p = blender(str(work), "-P", str(ROOT / "blender/scripts/make_lods.py"), "--", "--class", "prop", "--save")
    assert p.returncode == 0, p.stderr[-2000:]
    code, r = validate(work, "prop")
    assert code == 0, r["errors"]
    t = r["stats"]["triangles"]
    assert t["LOD1"] <= t["LOD0"] * 0.55 and t["LOD2"] <= t["LOD1"] * 0.65
