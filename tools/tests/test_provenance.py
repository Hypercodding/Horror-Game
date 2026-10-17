"""tools/hl/provenance.py: every shipped art file needs a clean provenance line (CLAUDE.md rule 6)."""
import json
from pathlib import Path

from tools.hl import provenance as pv


def _row(asset, path, **kw):
    r = {"asset": asset, "path": path, "date": "2026-10-15", "tool": "Blender 4.2 (script)", "plan": "n/a",
         "licence": "own work", "prompt": "none (no AI generation)", "human_edits": "modelled by script"}
    r.update(kw)
    return r


def _art(tmp_path: Path) -> tuple[Path, Path]:
    unity = tmp_path / "unity"
    art = unity / "Assets" / "Art" / "Environment"
    art.mkdir(parents=True)
    (art / "SM_Door.fbx").write_bytes(b"door")
    (art / "T_Door_A.png").write_bytes(b"albedo")
    (art / "M_Door.mat").write_text("made in Unity, not shipped art")
    return unity, unity / "Assets" / "Art"


def test_every_shipped_file_needs_a_line(tmp_path):
    unity, art = _art(tmp_path)
    rows = [_row("SM_Door", "Assets/Art/Environment/SM_Door.fbx")]
    problems, _ = pv.check(rows=rows, art=art, unity=unity)
    assert problems == ["no provenance line: Assets/Art/Environment/T_Door_A.png"]     # the .mat is not shipped art


def test_old_lines_match_by_asset_name(tmp_path):
    unity, art = _art(tmp_path)
    rows = [_row("SM_Door", "Assets/Art/Environment/SM_Door.fbx"), _row("T_Door_A", "Art/elsewhere/T_Door_A.png")]
    assert pv.check(rows=rows, art=art, unity=unity)[0] == []


def test_banned_sources_fail(tmp_path):
    unity, art = _art(tmp_path)
    rows = [_row("SM_Door", "Assets/Art/Environment/SM_Door.fbx", tool="Hunyuan3D 2.1"),
            _row("T_Door_A", "Assets/Art/Environment/T_Door_A.png", licence="GPL-3.0")]
    problems, _ = pv.check(rows=rows, art=art, unity=unity)
    assert any("Hunyuan".lower() in p.lower() or "hunyuan" in p for p in problems)
    assert any("gpl" in p for p in problems)


def test_missing_fields_fail(tmp_path):
    unity, art = _art(tmp_path)
    rows = [_row("SM_Door", "Assets/Art/Environment/SM_Door.fbx", human_edits=""),
            _row("T_Door_A", "Assets/Art/Environment/T_Door_A.png")]
    problems, _ = pv.check(rows=rows, art=art, unity=unity)
    assert problems == ["line 1 (SM_Door): missing human_edits"]


def test_changed_file_is_stale_not_missing(tmp_path):
    unity, art = _art(tmp_path)
    rows = [_row("SM_Door", "Assets/Art/Environment/SM_Door.fbx", sha256="0" * 64),
            _row("T_Door_A", "Assets/Art/Environment/T_Door_A.png", sha256=pv.sha256(art / "Environment/T_Door_A.png"))]
    problems, stale = pv.check(rows=rows, art=art, unity=unity)
    assert problems == [] and stale == ["stale sha256 (changed since logged): Assets/Art/Environment/SM_Door.fbx"]


def test_gpl_means_the_asset_licence_not_the_tool():
    assert pv.banned_words(_row("A", "x", licence="CC0 1.0", tool="Blender 4.2 (GPL software; its output is ours)")) == []
    assert pv.banned_words(_row("A", "x", licence="CC0 1.0", note="no gplike thing")) == []
    assert pv.banned_words(_row("A", "x", licence="GPL-3.0")) == ["gpl"]
    assert pv.banned_words(_row("A", "x", licence="own work", prompt="free-tier Meshy")) == ["free-tier"]


def test_add_refuses_banned_and_duplicates(tmp_path, monkeypatch):
    unity, art = _art(tmp_path)
    log = tmp_path / "assets.jsonl"
    monkeypatch.setattr(pv, "UNITY", unity)
    monkeypatch.setattr(pv, "LOG", log)
    base = ["add", "--path", "Assets/Art/Environment/SM_Door.fbx", "--tool", "Blender 4.2", "--licence", "own work", "--human-edits", "x"]
    assert pv.main(base) == 0
    row = json.loads(log.read_text().splitlines()[0])
    assert row["asset"] == "SM_Door" and row["sha256"] == pv.sha256(art / "Environment/SM_Door.fbx")
    assert pv.main(base) == 1                                   # already logged
    assert pv.main(base + ["--replace"]) == 0 and len(log.read_text().splitlines()) == 1
    assert pv.main(["add", "--path", "Assets/Art/Environment/T_Door_A.png", "--tool", "Hunyuan3D", "--licence", "x", "--human-edits", "x"]) == 1


def test_sounds_shipped_from_resources_need_a_line_too(tmp_path):
    unity, art = _art(tmp_path)
    res = unity / "Assets" / "Resources" / "HarrowAudio"
    res.mkdir(parents=True)
    (res / "amb_tone_flat.wav").write_bytes(b"RIFF")
    (res / "amb_tone_flat.wav.meta").write_text("unity meta, not shipped")
    rows = [_row("SM_Door", "Assets/Art/Environment/SM_Door.fbx"), _row("T_Door_A", "Assets/Art/Environment/T_Door_A.png")]
    problems, _ = pv.check(rows=rows, art=art, unity=unity)
    assert problems == ["no provenance line: Assets/Resources/HarrowAudio/amb_tone_flat.wav"]
    rows.append(_row("amb_tone_flat", "Assets/Resources/HarrowAudio/amb_tone_flat.wav"))
    assert pv.check(rows=rows, art=art, unity=unity)[0] == []
