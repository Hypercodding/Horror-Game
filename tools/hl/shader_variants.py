"""Shader variant gate (research/07 sections 3.3 and 5; research/27 Day 29).

Reads reports/shader_variants.json (written by unity/Assets/Editor/ShaderVariantReport.cs during every player
build) and compares it with the committed baseline reports/shader_variants_baseline.json.
Fails when the total grows by more than 10 %, unless the change is signed off with --accept (which makes the
current counts the new baseline).

    tools/shader_variants            # compare, write reports/shader_variants.md, exit 1 on >10 % growth
    tools/shader_variants --accept   # sign off: current counts become the baseline
"""
from __future__ import annotations

import argparse
import json
import shutil
import sys
from pathlib import Path

MAX_GROWTH = 0.10
ROOT = Path(__file__).resolve().parents[2]


def compare(current: dict, baseline: dict | None) -> dict:
    cur = {**current.get("shaders", {}), **{f"[compute] {k}": v for k, v in current.get("compute", {}).items()}}
    base = {} if baseline is None else {
        **baseline.get("shaders", {}), **{f"[compute] {k}": v for k, v in baseline.get("compute", {}).items()}}
    total, base_total = sum(cur.values()), sum(base.values())
    growth = None if not base_total else (total - base_total) / base_total
    rows = sorted(((name, base.get(name), cur.get(name)) for name in set(cur) | set(base)),
                  key=lambda r: -(r[2] or 0))
    return {"total": total, "baseline_total": base_total if baseline else None, "growth": growth,
            "pass": growth is None or growth <= MAX_GROWTH, "rows": rows, "platform": current.get("platform", "?")}


def render(result: dict) -> str:
    g = result["growth"]
    lines = ["# Shader variants", "",
             "Variants that survive stripping in the last player build (`ShaderVariantReport.cs`), against the signed-off "
             "baseline. Gate (research/07): no growth above 10 % per change without sign-off (`tools/shader_variants --accept`).", "",
             f"Platform: {result['platform']} · total **{result['total']}**"
             + ("" if result["baseline_total"] is None else f" · baseline {result['baseline_total']} · change {g * 100:+.1f} %"), "",
             "| Shader | Baseline | Now |", "|---|---|---|"]
    for name, b, c in result["rows"]:
        lines.append(f"| `{name}` | {'-' if b is None else b} | {'-' if c is None else c} |")
    lines += ["", "**PASS**" if result["pass"] else f"**FAIL**: variants grew {g * 100:.1f} % (limit 10 %)."]
    if result["baseline_total"] is None:
        lines.append("No baseline yet: run `tools/shader_variants --accept` to sign off these counts.")
    return "\n".join(lines) + "\n"


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--current", type=Path, default=ROOT / "reports/shader_variants.json")
    ap.add_argument("--baseline", type=Path, default=ROOT / "reports/shader_variants_baseline.json")
    ap.add_argument("--out", type=Path, default=ROOT / "reports/shader_variants.md")
    ap.add_argument("--accept", action="store_true", help="sign off: make the current counts the baseline")
    a = ap.parse_args(argv)
    if not a.current.exists():
        print(f"no {a.current}: build the player first (scripts/build_android.sh)", file=sys.stderr)
        return 1
    if a.accept:
        shutil.copyfile(a.current, a.baseline)
        print(f"baseline updated: {a.baseline}")
    current = json.loads(a.current.read_text())
    baseline = json.loads(a.baseline.read_text()) if a.baseline.exists() else None
    result = compare(current, baseline)
    a.out.write_text(render(result))
    change = "" if result["growth"] is None else f" ({result['growth'] * 100:+.1f} % vs baseline {result['baseline_total']})"
    print(f"shader variants: {result['total']}{change} -> {'PASS' if result['pass'] else 'FAIL'}; {a.out}")
    return 0 if result["pass"] else 1


if __name__ == "__main__":
    sys.exit(main())
