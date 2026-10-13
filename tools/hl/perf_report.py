"""Turn a PerfRecorder session (JSON from the device) into reports/perf/<device>-<date>.md with PNG charts.

    tools/perf_report reports/perf/raw/<session>.json [--out reports/perf]

Pass rule (research/07, research/27 Day 28): p95 frame time within the frame budget (1000 / target fps, +5% slack)
in minutes 10-15 of the session. Steady state for allocations: everything after the first 30 s.
"""
from __future__ import annotations

import argparse
import json
import re
import sys
from pathlib import Path

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt  # noqa: E402

from tools.hl.validate import ROOT  # noqa: E402

THERMAL = {0: "none", 1: "light", 2: "moderate", 3: "severe", 4: "critical", 5: "emergency", 6: "shutdown"}


def load(path: Path) -> dict:
    return json.loads(path.read_text())


def slug(text: str) -> str:
    return re.sub(r"[^a-z0-9]+", "-", text.lower()).strip("-") or "device"


def summarise(s: dict) -> dict:
    w = s["windows"]
    budget = 1000.0 / max(1, s.get("targetFps", 30)) * 1.05
    soak = [x for x in w if 600 <= x["t"] <= 900]
    steady = [x for x in w if x["t"] > 30]
    out = {
        "budget_ms": budget,
        "duration_s": w[-1]["t"] if w else 0,
        "p95_all": max((x["frameP95Ms"] for x in w), default=0),
        "fps_median": sorted(x["fps"] for x in w)[len(w) // 2] if w else 0,
        "soak_windows": len(soak),
        "soak_p95_worst": max((x["frameP95Ms"] for x in soak), default=None),
        "gc_max_steady": max((x["gcAllocBytesPerFrameMax"] for x in steady), default=None),
        "gc_avg_steady": (sum(x["gcAllocBytesPerFrameAvg"] for x in steady) / len(steady)) if steady else None,
        "mem_peak": max((x["usedMemoryMb"] for x in w), default=-1),
        "headroom_max": max((x["thermalHeadroom"] for x in w if x["thermalHeadroom"] >= 0), default=None),
        "thermal_worst": max((x["thermalStatus"] for x in w), default=-1),
        "battery_drop": (w[0]["battery"] - w[-1]["battery"]) if w and w[0]["battery"] >= 0 else None,
        "draw_calls_max": max((x["drawCalls"] for x in w), default=-1),
        "tris_max": max((x["triangles"] for x in w), default=-1),
        "governor": [e for e in s.get("events", []) if e["kind"] == "governor"],
    }
    out["soak_pass"] = None if not soak else out["soak_p95_worst"] <= budget
    return out


def charts(s: dict, out_dir: Path, stem: str) -> list[str]:
    w = s["windows"]
    t = [x["t"] / 60 for x in w]
    budget = 1000.0 / max(1, s.get("targetFps", 30))
    gov = [e["t"] / 60 for e in s.get("events", []) if e["kind"] == "governor"]
    files = []

    def mark(ax):
        for g in gov:
            ax.axvline(g, color="#b45309", alpha=0.35, linewidth=1)
        ax.axvspan(10, 15, color="#64748b", alpha=0.08)

    fig, ax = plt.subplots(figsize=(9, 3.4))
    for key, label, color in (("frameP50Ms", "p50", "#64748b"), ("frameP95Ms", "p95", "#1d4ed8"), ("frameP99Ms", "p99", "#94a3b8")):
        ax.plot(t, [x[key] for x in w], label=label, color=color, linewidth=1.4 if key == "frameP95Ms" else 1)
    ax.axhline(budget, color="#b91c1c", linestyle="--", linewidth=1, label=f"budget {budget:.1f} ms")
    mark(ax)
    ax.set_xlabel("minutes"); ax.set_ylabel("frame time (ms)"); ax.legend(loc="upper left", fontsize=8, frameon=False)
    ax.set_title("Frame time per 5 s window (grey band: minutes 10-15; orange lines: governor actions)", fontsize=9)
    files.append(save(fig, out_dir, f"{stem}-frametime.png"))

    fig, ax = plt.subplots(figsize=(9, 2.8))
    head = [x["thermalHeadroom"] for x in w]
    if any(h >= 0 for h in head):
        ax.plot(t, [h if h >= 0 else None for h in head], color="#b45309", label="thermal headroom (1.0 = throttling)")
        ax.axhline(1.0, color="#b91c1c", linestyle="--", linewidth=1)
    bat = [x["battery"] for x in w]
    if any(b >= 0 for b in bat):
        ax2 = ax.twinx()
        ax2.plot(t, [b * 100 if b >= 0 else None for b in bat], color="#15803d", label="battery %")
        ax2.set_ylabel("battery %")
    mark(ax)
    ax.set_xlabel("minutes"); ax.set_ylabel("headroom")
    ax.set_title("Thermal headroom and battery (blank when the device does not report them)", fontsize=9)
    files.append(save(fig, out_dir, f"{stem}-thermal.png"))

    fig, ax = plt.subplots(figsize=(9, 2.8))
    ax.plot(t, [x["gcAllocBytesPerFrameMax"] for x in w], color="#7c3aed", label="GC bytes/frame (max in window)")
    ax.plot(t, [x["gcAllocBytesPerFrameAvg"] for x in w], color="#c4b5fd", label="GC bytes/frame (average)")
    mark(ax)
    ax.set_xlabel("minutes"); ax.set_ylabel("bytes"); ax.legend(loc="upper right", fontsize=8, frameon=False)
    ax.set_title("Managed allocations per frame (target: 0 in steady state)", fontsize=9)
    files.append(save(fig, out_dir, f"{stem}-alloc.png"))
    return files


def save(fig, out_dir: Path, name: str) -> str:
    fig.tight_layout()
    fig.savefig(out_dir / name, dpi=110)
    plt.close(fig)
    return name


def render(s: dict, raw: Path, out_dir: Path) -> Path:
    out_dir.mkdir(parents=True, exist_ok=True)
    stem = f"{slug(s['device'])}-{s['startedUtc'][:16].replace('T', '-')}"
    files = charts(s, out_dir, stem)
    m = summarise(s)

    def ok(v):
        return "n/a" if v is None else ("PASS" if v else "FAIL")

    worst = "" if m["soak_p95_worst"] is None else f" (worst p95 {m['soak_p95_worst']:.1f} ms)"
    battery = "n/a" if m["battery_drop"] is None else f"{m['battery_drop'] * 100:.0f} %"
    lines = [
        f"# Performance — {s['device']} ({s['startedUtc']})",
        "",
        f"{s['os']} · {s['gpu']} · {s['graphicsApi']} · Unity {s['unity']} · {s['buildType']} build · scene `{s['scene']}`"
        f" · target {s['targetFps']} fps · raw data `{raw.as_posix()}`",
        "",
        "| Check | Result |",
        "|---|---|",
        f"| Session length | {m['duration_s'] / 60:.1f} min |",
        f"| **Minutes 10-15: p95 within {m['budget_ms']:.1f} ms** | **{ok(m['soak_pass'])}**{worst} |",
        f"| Median fps | {m['fps_median']:.1f} |",
        f"| Worst p95 frame time (whole run) | {m['p95_all']:.1f} ms |",
        f"| GC allocation per frame, steady state (after 30 s) | max {fmt_bytes(m['gc_max_steady'])}, average {fmt_bytes(m['gc_avg_steady'])} ({s['allocationSource']}) |",
        f"| Peak used memory | {'n/a' if m['mem_peak'] < 0 else str(m['mem_peak']) + ' MB'} |",
        f"| Draw calls / triangles (max) | {na(m['draw_calls_max'])} / {na(m['tris_max'])} |",
        f"| Thermal | worst status {THERMAL.get(m['thermal_worst'], 'n/a')}, max headroom {na(m['headroom_max'])} |",
        f"| Battery used | {battery} |",
        f"| Governor actions | {len(m['governor'])} |",
        "",
    ]
    lines += [f"![{f}]({f})" for f in files]
    if m["governor"]:
        lines += ["", "## Governor actions", "", "| Time | Action |", "|---|---|"]
        lines += [f"| {e['t'] / 60:.1f} min | {e['detail']} |" for e in m["governor"]]
    other = [e for e in s.get("events", []) if e["kind"] != "governor"]
    if other:
        lines += ["", "## Events", ""] + [f"- {e['t']:.0f} s: {e['kind']} {e['detail']}" for e in other]
    path = out_dir / f"{stem}.md"
    path.write_text("\n".join(lines) + "\n")
    return path


def fmt_bytes(v):
    if v is None:
        return "n/a"
    return f"{v:.0f} B" if v < 1024 else f"{v / 1024:.1f} KB"


def na(v):
    return "n/a" if v is None or v == -1 else f"{v:.2f}" if isinstance(v, float) else str(v)


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("json", nargs="+", type=Path)
    ap.add_argument("--out", type=Path, default=ROOT / "reports" / "perf")
    a = ap.parse_args(argv)
    for p in a.json:
        print(render(load(p), p.relative_to(ROOT) if p.is_absolute() and ROOT in p.parents else p, a.out))
    return 0


if __name__ == "__main__":
    sys.exit(main())
