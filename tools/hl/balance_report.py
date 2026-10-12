"""Summarise balance sweeps (tools/run_match --sweep) into a markdown report.

    tools/balance_report reports/balance_v1_baseline.csv reports/balance.csv --out reports/balance_tables.md

The first CSV is the "before", the last is the "after". Outliers are sets with a win rate
below 25% or above 90% (research/27 Day 18).
"""
from __future__ import annotations

import argparse
import csv
import sys
from collections import defaultdict
from pathlib import Path

LOW, HIGH = 0.25, 0.90


def load(path: Path) -> dict[frozenset, dict]:
    out = {}
    with path.open() as f:
        for r in csv.DictReader(f):
            out[frozenset((r["law_a"], r["law_b"], r["law_c"]))] = r
    return out


def _f(r: dict, k: str) -> float:
    return float(r[k])


def _short(law: str) -> str:
    return law.removeprefix("law.")


def _mean(rows, k):
    return sum(_f(r, k) for r in rows) / len(rows) if rows else 0.0


def summary_line(name: str, rows: list[dict]) -> str:
    low = sum(_f(r, "win_rate") < LOW for r in rows)
    high = sum(_f(r, "win_rate") > HIGH for r in rows)
    return (f"| {name} | {len(rows)} | {_mean(rows, 'win_rate'):.0%} | {_mean(rows, 'wipe_rate'):.0%} | "
            f"{_mean(rows, 'timeout_rate'):.0%} | {_mean(rows, 'mean_downs'):.1f} | {low} | {high} |")


def per_law(rows: list[dict]) -> dict[str, list[dict]]:
    by = defaultdict(list)
    for r in rows:
        for k in ("law_a", "law_b", "law_c"):
            by[r[k]].append(r)
    return by


def render(paths: list[Path]) -> str:
    sweeps = [(p.stem, load(p)) for p in paths]
    before_name, before = sweeps[0]
    after_name, after = sweeps[-1]
    lines = ["## Sweeps", "",
             "| Sweep | Sets | Mean win | Mean wipe | Mean timeout | Downs/match | Sets < 25% | Sets > 90% |",
             "|---|---|---|---|---|---|---|---|"]
    lines += [summary_line(n, list(s.values())) for n, s in sweeps]

    lines += ["", f"## Per Law ({before_name} → {after_name})", "",
              "Mean over every set containing the Law.", "",
              "| Law | Win before | Win after | Wipe after | Timeout after | Sets < 25% after |",
              "|---|---|---|---|---|---|"]
    pb, pa = per_law(list(before.values())), per_law(list(after.values()))
    for law in sorted(pa, key=lambda l: _mean(pa[l], "win_rate")):
        lines.append(f"| {_short(law)} | {_mean(pb.get(law, []), 'win_rate'):.0%} | {_mean(pa[law], 'win_rate'):.0%} | "
                     f"{_mean(pa[law], 'wipe_rate'):.0%} | {_mean(pa[law], 'timeout_rate'):.0%} | "
                     f"{sum(_f(r, 'win_rate') < LOW for r in pa[law])} |")

    outliers = sorted((r for r in after.values() if not LOW <= _f(r, "win_rate") <= HIGH), key=lambda r: _f(r, "win_rate"))
    lines += ["", f"## Outliers remaining in {after_name} ({len(outliers)})", "",
              "| Set | Win | Wipe | Timeout | Downs | Win before |", "|---|---|---|---|---|---|"]
    for r in outliers:
        key = frozenset((r["law_a"], r["law_b"], r["law_c"]))
        prev = before.get(key)
        lines.append(f"| {', '.join(_short(r[k]) for k in ('law_a', 'law_b', 'law_c'))} | {_f(r, 'win_rate'):.0%} | "
                     f"{_f(r, 'wipe_rate'):.0%} | {_f(r, 'timeout_rate'):.0%} | {_f(r, 'mean_downs'):.1f} | "
                     f"{(_f(prev, 'win_rate') if prev else float('nan')):.0%} |")
    return "\n".join(lines) + "\n"


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("csvs", nargs="+", type=Path)
    ap.add_argument("--out", type=Path)
    a = ap.parse_args(argv)
    text = render(a.csvs)
    if a.out:
        a.out.write_text(text)
        print(f"wrote {a.out}")
    else:
        print(text)
    return 0


if __name__ == "__main__":
    sys.exit(main())
