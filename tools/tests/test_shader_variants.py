import json

from tools.hl.shader_variants import compare, main, render


def build(urp: int, fog: int = 4, compute: int = 10) -> dict:
    return {"platform": "Android", "shaders": {"Universal Render Pipeline/Lit": urp, "HollowLaws/FogCard": fog},
            "compute": {"StpSetup": compute}}


def test_growth_within_ten_percent_passes():
    r = compare(build(100), build(95))
    assert r["pass"] and abs(r["growth"] - 5 / 109) < 1e-9


def test_growth_over_ten_percent_fails():
    r = compare(build(150), build(100))
    assert not r["pass"]
    assert "FAIL" in render(r)


def test_no_baseline_passes_and_asks_for_sign_off():
    r = compare(build(100), None)
    assert r["pass"] and r["growth"] is None
    assert "--accept" in render(r)


def test_new_and_removed_shaders_are_listed():
    cur = build(100)
    cur["shaders"]["HollowLaws/New"] = 2
    out = render(compare(cur, build(100, fog=0) | {"shaders": {"Old": 3, "Universal Render Pipeline/Lit": 100}}))
    assert "`HollowLaws/New` | - | 2" in out and "`Old` | 3 | -" in out


def test_cli_accept_then_gate(tmp_path):
    cur, base, out = tmp_path / "c.json", tmp_path / "b.json", tmp_path / "o.md"
    cur.write_text(json.dumps(build(100)))
    args = ["--current", str(cur), "--baseline", str(base), "--out", str(out)]
    assert main(args + ["--accept"]) == 0 and base.exists()
    cur.write_text(json.dumps(build(200)))
    assert main(args) == 1
    assert "FAIL" in out.read_text()
