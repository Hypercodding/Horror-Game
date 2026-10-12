"""Check every 3-Law combination for one body on one map against the static
fairness rules in research/11_MONSTER_SYSTEM.md section 5.

Writes reports/combos.csv (one row per set) and prints a summary.
Exit code 0 always unless data fails to load; failing sets are data, not errors."""
from __future__ import annotations

import argparse
import csv
import itertools
import sys
from dataclasses import dataclass
from pathlib import Path

import yaml

from tools.hl.validate import ROOT, validate

TELL_KINDS = ("chase_audio", "chase_visual", "approach_audio", "approach_visual")


@dataclass
class Result:
    laws: tuple[str, ...]
    ok: bool
    reasons: list[str]
    hidden_candidates: list[str]


def load(data_dir: Path):
    def folder(name):
        out = {}
        for p in sorted((data_dir / name).glob("*.yaml")):
            d = yaml.safe_load(p.read_text())
            out[d["id"]] = d
        return out
    return folder("laws"), folder("bodies"), folder("maps")


def map_feature_totals(m: dict) -> dict[str, int]:
    totals: dict[str, int] = {}
    for r in m.get("rooms", []):
        for f, n in (r.get("features") or {}).items():
            totals[f] = totals.get(f, 0) + n
    totals["salt_socket"] = totals.get("salt_socket", 0) + sum(1 for d in m.get("doors", []) if d.get("salt_socket"))
    totals["water_valve"] = max(totals.get("water_valve", 0), len(m.get("valves", [])))
    totals["component_sockets"] = sum(r.get("component_sockets", 0) for r in m.get("rooms", []))
    return totals


def check_set(combo: tuple[dict, ...], body: dict, m: dict) -> Result:
    ids = tuple(l["id"] for l in combo)
    reasons: list[str] = []

    # 6. declared conflicts
    for l in combo:
        for c in l.get("conflicts", []) or []:
            if c["law"] in ids and l["id"] < c["law"]:
                reasons.append(f"conflict {l['id']} x {c['law']}: {c['reason']}")

    # 1. at least 2 independent counterplay channels survive
    cancelled = {ch for l in combo for ch in (l.get("cancels_channels") or [])}
    channels = {cp["channel"] for l in combo for cp in l["counterplay"]} - cancelled
    if len(channels) < 2:
        reasons.append(f"only {len(channels)} counterplay channel(s) left: {sorted(channels)}")

    # 2. at least one audio and one visual chase tell
    suppressed = {t for l in combo for t in (l.get("suppresses_tells") or [])}
    audio = (0 if "chase_audio" in suppressed else 1) + sum(1 for l in combo if l["tells"].get("audio"))
    visual = (0 if "chase_visual" in suppressed else 1) + sum(1 for l in combo if l["tells"].get("visual"))
    if "chase_audio" in suppressed and "chase_visual" in suppressed:
        reasons.append("both chase tells suppressed: a chase could start with no warning")
    if audio < 1:
        reasons.append("no audio tell left")
    if visual < 1:
        reasons.append("no visual tell left")

    # 3. no two Laws silencing the same sense, no tell suppressed twice
    for sense in ("sight", "hearing"):
        n = sum(1 for l in combo if l.get("silences_sense") == sense)
        if n > 1:
            reasons.append(f"{n} Laws silence {sense}")
    for t in TELL_KINDS:
        n = sum(1 for l in combo if t in (l.get("suppresses_tells") or []))
        if n > 1:
            reasons.append(f"{n} Laws suppress {t}")

    # 4. map requirements (summed across the set)
    totals = map_feature_totals(m)
    need: dict[str, int] = {}
    for l in combo:
        for f, n in (l.get("map_requires") or {}).items():
            need[f] = max(need.get(f, 0), n)
    for f, n in need.items():
        if totals.get(f, 0) < n:
            reasons.append(f"map has {totals.get(f, 0)} {f}, set needs {n}")

    # 5. binding components must fit in the map's component sockets
    comps = {c for l in combo for c in l["binding_components"]}
    if totals["component_sockets"] < len(comps):
        reasons.append(f"{len(comps)} binding components but only {totals['component_sockets']} component sockets")

    # 7. assignability: 2 discoverable + 1 hidden, and the hidden one must not
    #    silently cancel a visible Law's counter (needs a late tell).
    hidden_ok = []
    for h in combo:
        if h["visibility"] not in ("hidden_late", "either"):
            continue
        others = [l for l in combo if l is not h]
        if not all(o["visibility"] in ("discoverable", "either") for o in others):
            continue
        cancels = set(h.get("cancels_channels") or [])
        other_channels = {cp["channel"] for o in others for cp in o["counterplay"]}
        if cancels & other_channels and not h.get("late_tell"):
            continue
        hidden_ok.append(h["id"])
    if not hidden_ok:
        reasons.append("no Law in the set can fairly be the hidden third Law")

    # body must be allowed to use every Law
    pool = set(body.get("law_pool", []))
    for i in ids:
        if i not in pool:
            reasons.append(f"{i} not in {body['id']} law_pool")

    return Result(ids, not reasons, reasons, hidden_ok)


def run(data_dir: Path, body_id: str, map_id: str, out_csv: Path | None) -> list[Result]:
    laws, bodies, maps = load(data_dir)
    body, m = bodies[body_id], maps[map_id]
    pool = [laws[i] for i in body["law_pool"] if i in laws]
    results = [check_set(c, body, m) for c in itertools.combinations(pool, 3)]
    if out_csv:
        out_csv.parent.mkdir(parents=True, exist_ok=True)
        with out_csv.open("w", newline="") as f:
            w = csv.writer(f)
            w.writerow(["law_a", "law_b", "law_c", "result", "hidden_candidates", "reasons"])
            for r in results:
                w.writerow([*r.laws, "pass" if r.ok else "fail", " ".join(r.hidden_candidates), " | ".join(r.reasons)])
    return results


def main(argv=None) -> int:
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--body", default="body.matron")
    ap.add_argument("--map", default="map.saltmarsh_slice")
    ap.add_argument("--data", default=str(ROOT / "data"))
    ap.add_argument("--out", default=str(ROOT / "reports" / "combos.csv"))
    a = ap.parse_args(argv)
    errors = validate(Path(a.data))
    if errors:
        print("Data is invalid; run tools/validate first.", file=sys.stderr)
        for e in errors[:10]:
            print(e, file=sys.stderr)
        return 1
    results = run(Path(a.data), a.body, a.map, Path(a.out))
    passed = sum(r.ok for r in results)
    print(f"{len(results)} sets for {a.body} on {a.map}: {passed} pass, {len(results) - passed} fail "
          f"({100 * passed / max(1, len(results)):.0f}% pass). Written to {a.out}")
    reasons: dict[str, int] = {}
    for r in results:
        for x in r.reasons:
            key = x.split(":")[0] if x.startswith("conflict") else x
            reasons[key] = reasons.get(key, 0) + 1
    for k, n in sorted(reasons.items(), key=lambda kv: -kv[1])[:8]:
        print(f"  {n:4d} x {k}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
