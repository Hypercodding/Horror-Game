import json

import pytest

from tools.hl.licences import Dep, classify, main, scan


@pytest.mark.parametrize("licence,status", [
    ("MIT", "ok"), ("BSD-3-Clause", "ok"), ("Apache-2.0", "ok"), ("MS-.NET-Library (Microsoft)", "ok"),
    ("GPL-3.0-only", "blocked"), ("GPL-2.0-or-later", "blocked"), ("AGPL-3.0", "blocked"),
    ("GNU General Public License v3 (GPLv3)", "blocked"), ("GNU Affero General Public License v3", "blocked"),
    ("MIT OR GPL-2.0", "blocked"),  # dual licences are blocked until someone signs off the permissive choice
    ("LGPL-2.1", "review"), ("GNU Lesser General Public License v3 (LGPLv3)", "review"),
    ("", "review"), ("UNKNOWN", "review"),
])
def test_classify(licence, status):
    assert classify(licence) == status


def test_allowlist_signs_off_a_blocked_dependency():
    deps, failed = scan([Dep("nuget", "Dual", "1", "MIT OR GPL-2.0")], {"nuget:Dual": "used under MIT"}, strict=False)
    assert not failed and deps[0].note.startswith("signed off")


def test_unknown_fails_only_when_strict():
    assert scan([Dep("unity", "x", "1", "")], {}, strict=False)[1] is False
    assert scan([Dep("unity", "x", "1", "")], {}, strict=True)[1] is True


def test_a_gpl_dependency_fails_the_scan(tmp_path):
    extra = tmp_path / "extra.json"
    extra.write_text(json.dumps([{"ecosystem": "python", "name": "copyleft-test", "version": "1.0", "licence": "GPL-3.0-only"}]))
    out = tmp_path / "licences.md"
    assert main(["--extra", str(extra), "--out", str(out), "--allow", str(tmp_path / "none.yaml")]) == 1
    assert "| blocked | python | copyleft-test" in out.read_text()


def test_the_project_itself_passes(tmp_path):
    assert main(["--out", str(tmp_path / "licences.md")]) == 0


def test_vendored_sdks_are_checked(tmp_path):
    from tools.hl import licences as lic
    sdk = tmp_path / "unity/Assets/Vendor"
    (sdk / "Plugins").mkdir(parents=True)
    (sdk / "Plugins/libok.so").write_bytes(b"\0")
    (sdk / "Plugins/libstray.so").write_bytes(b"\0")
    (sdk / "LICENSE.txt").write_text("MIT License\nPermission is hereby granted")
    (sdk / "GPL.txt").write_text("GNU GENERAL PUBLIC LICENSE Version 3")
    manifest = tmp_path / "vendored.yaml"
    manifest.write_text(
        "roots: [unity/Assets/Vendor]\n"
        "components:\n"
        "  - {name: ok, version: '1', path: unity/Assets/Vendor/Plugins, match: libok, licence: MIT, licence_file: unity/Assets/Vendor/LICENSE.txt}\n"
        "  - {name: gpl, version: '1', path: unity/Assets/Vendor, match: nothing, licence: MIT, licence_file: unity/Assets/Vendor/GPL.txt}\n")
    deps = lic.vendored_deps(tmp_path, manifest)
    by = {d.name: d for d in deps}
    assert by["ok"].licence == "MIT"
    assert "GPL" in by["gpl"].licence                                   # the licence file's text wins
    assert any(d.name.endswith("libstray.so") for d in deps)            # a binary nobody declared
    _, failed = lic.scan(deps, {}, strict=False)
    assert failed


def test_the_real_vendored_manifest_passes():
    from tools.hl import licences as lic
    deps, failed = lic.scan(lic.vendored_deps(), {}, strict=False)
    assert not failed, [(d.name, d.licence, d.note) for d in deps if d.status != "ok"]
