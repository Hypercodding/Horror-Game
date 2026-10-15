"""No Photon App ID may ever be committed (the IDs reach the app at runtime only)."""
from pathlib import Path

from tools.hl import secrets_check as sc


def test_the_repository_holds_no_secret():
    problems = sc.scan(sc.tracked_files(), sc.secret_values())
    assert problems == [], problems


def test_a_leak_is_found(tmp_path: Path):
    leaked = tmp_path / "Settings.cs"
    leaked.write_text('const string Id = "0123456789abcdef-leak";')
    asset = tmp_path / "PhotonAppSettings.asset"
    asset.write_text("    AppIdRealtime: \n    AppIdFusion: abcd-1234\n    AppIdVoice: \n")
    blank = tmp_path / "Blank.asset"
    blank.write_text("    AppIdFusion: \n    AppIdVoice: \n")
    sc.ROOT = tmp_path
    problems = sc.scan([leaked, asset, blank], ["0123456789abcdef-leak"])
    assert any("Settings.cs" in p for p in problems)
    assert any("AppIdFusion" in p for p in problems)
    assert not any("Blank.asset" in p for p in problems)
