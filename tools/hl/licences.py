"""Licence scanner (CLAUDE.md rule 6, research/27 Day 39): blocks GPL and AGPL dependencies.

Scans the Python tool venv, the .NET restore graphs (sim/*/obj/project.assets.json, transitive included) and the
Unity package lock. A dependency is:
  blocked  GPL or AGPL (any version)                          -> exit 1
  review   LGPL, or a licence we cannot read                  -> exit 1 only with --strict (or if LGPL)
  ok       everything else
Signed-off exceptions live in tools/licence_allow.yaml as `<ecosystem>:<name>: reason`.

    tools/licences                # scan, write reports/licences.md
    tools/licences --strict       # also fail on unknown licences
"""
from __future__ import annotations

import argparse
import json
import re
import sys
from dataclasses import dataclass
from importlib import metadata
from pathlib import Path

import yaml

ROOT = Path(__file__).resolve().parents[2]
NUGET = Path.home() / ".nuget" / "packages"
MS_LICENCE_URL = re.compile(r"go\.microsoft\.com/fwlink|dotnet\.microsoft\.com|licenses\.nuget\.org/MIT", re.I)


@dataclass
class Dep:
    ecosystem: str
    name: str
    version: str
    licence: str
    status: str = ""
    note: str = ""


def classify(licence: str) -> str:
    text = licence or ""
    if not text.strip() or text.strip().upper() in {"UNKNOWN", "NONE"}:
        return "review"
    # LGPL first: "GNU Lesser General Public License" also contains "General Public License"
    lgpl = re.search(r"\bLGPL|Lesser General Public|Library General Public", text, re.I)
    gpl = re.search(r"(?<![L])\bA?GPL\b|(?<!Lesser )(?<!Library )General Public License|Affero", re.sub(r"\bLGPL[-\w.+]*", "", text), re.I)
    if gpl:
        return "blocked"
    if lgpl:
        return "review"
    return "ok"


def python_deps() -> list[Dep]:
    out = []
    for dist in metadata.distributions():
        m = dist.metadata
        name = m.get("Name") or "?"
        expr = m.get("License-Expression") or ""
        classifiers = [c.split("::")[-1].strip() for c in (m.get_all("Classifier") or []) if c.startswith("License ::")]
        raw = m.get("License") or ""
        licence = expr or "; ".join(classifiers) or (raw.splitlines()[0][:80] if raw else "")
        out.append(Dep("python", name, dist.version, licence))
    return out


def nuspec_licence(name: str, version: str) -> str:
    spec = NUGET / name.lower() / version.lower() / f"{name.lower()}.nuspec"
    if not spec.exists():
        return ""
    text = spec.read_text(errors="replace")
    m = re.search(r"<license[^>]*>([^<]+)</license>", text)
    if m:
        return m.group(1).strip()
    url = re.search(r"<licenseUrl>([^<]+)</licenseUrl>", text)
    if url and MS_LICENCE_URL.search(url.group(1)):
        return "MS-.NET-Library (Microsoft)"
    return url.group(1).strip() if url else ""


def dotnet_deps(root: Path = ROOT) -> list[Dep]:
    seen: dict[tuple[str, str], Dep] = {}
    for assets in sorted(root.glob("sim/*/obj/project.assets.json")):
        libs = json.loads(assets.read_text()).get("libraries", {})
        for key, lib in libs.items():
            if lib.get("type") != "package":
                continue
            name, version = key.split("/", 1)
            seen.setdefault((name, version), Dep("nuget", name, version, nuspec_licence(name, version)))
    return list(seen.values())


def unity_deps(root: Path = ROOT) -> list[Dep]:
    lock = root / "unity/Packages/packages-lock.json"
    if not lock.exists():
        return []
    out = []
    for name, p in json.loads(lock.read_text())["dependencies"].items():
        unity = name.startswith("com.unity.")
        out.append(Dep("unity", name, str(p.get("version", "")), "Unity Companion / Unity terms" if unity else ""))
    return out


BINARY = re.compile(r"\.(dll|so|a|aar|dylib|bundle|jar)$", re.I)


def vendored_deps(root: Path = ROOT, manifest: Path | None = None) -> list[Dep]:
    """SDKs copied into unity/Assets (tools/vendored.yaml): licence files are read, and every binary under a vendored
    root must be covered by an entry (uncovered ones come back as 'review' with an unknown licence)."""
    manifest = manifest or root / "tools/vendored.yaml"
    if not manifest.exists():
        return []
    data = yaml.safe_load(manifest.read_text()) or {}
    comps = data.get("components") or []
    out = []
    for c in comps:
        path = root / c["path"]
        licence = c.get("licence", "")
        note = c.get("note", "") + ("" if c.get("ships", True) else " (does not ship)")
        if not path.exists():
            licence, note = "", f"missing path {c['path']}"
        lf = c.get("licence_file")
        if lf:
            f = root / lf
            if not f.exists():
                licence, note = "", f"missing licence file {lf}"
            elif classify(f.read_text(errors="replace")) == "blocked":
                licence = "GPL text in " + lf
        out.append(Dep("vendored", c["name"], str(c.get("version", "")), licence, note=note.strip()))
    for r in data.get("roots") or []:
        base = root / r
        if not base.exists():
            continue
        for f in sorted(base.rglob("*")):
            if not BINARY.search(f.name) or any(p.suffix == ".bundle" for p in f.parents):
                continue
            rel = f.relative_to(root).as_posix()
            covered = [c for c in comps if rel.startswith(c["path"].rstrip("/") + "/")
                       and (not c.get("match") or c["match"].lower() in f.name.lower())]
            if not covered:
                out.append(Dep("vendored", rel, "", "", note="binary not covered by tools/vendored.yaml"))
    return out


def scan(deps: list[Dep], allow: dict[str, str], strict: bool) -> tuple[list[Dep], bool]:
    failed = False
    for d in deps:
        d.status = classify(d.licence)
        key = f"{d.ecosystem}:{d.name}"
        if key in allow:
            d.note = f"signed off: {allow[key]}"
            continue
        uncovered = d.ecosystem == "vendored" and d.status != "ok"   # an unaccounted vendored binary always fails
        if d.status == "blocked" or uncovered or (d.status == "review" and (strict or "GPL" in d.licence.upper())):
            failed = True
    return deps, failed


def render(deps: list[Dep], failed: bool) -> str:
    order = {"blocked": 0, "review": 1, "ok": 2}
    lines = ["# Dependency licences", "",
             "Generated by `tools/licences` (CLAUDE.md rule 6: no GPL/AGPL). Blocked = GPL/AGPL; review = LGPL or unreadable.", "",
             f"**{'FAIL' if failed else 'PASS'}** · {len(deps)} dependencies · "
             + ", ".join(f"{sum(d.status == s for d in deps)} {s}" for s in order), "",
             "| Status | Ecosystem | Package | Version | Licence | Note |", "|---|---|---|---|---|---|"]
    for d in sorted(deps, key=lambda d: (order[d.status], d.ecosystem, d.name.lower())):
        lines.append(f"| {d.status} | {d.ecosystem} | {d.name} | {d.version} | {d.licence or '?'} | {d.note} |")
    return "\n".join(lines) + "\n"


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--strict", action="store_true", help="fail on unknown licences too")
    ap.add_argument("--allow", type=Path, default=ROOT / "tools/licence_allow.yaml")
    ap.add_argument("--out", type=Path, default=ROOT / "reports/licences.md")
    ap.add_argument("--extra", type=Path, help="JSON list of {ecosystem,name,version,licence} to scan as well (tests, vendored SDKs)")
    a = ap.parse_args(argv)
    allow = (yaml.safe_load(a.allow.read_text()) or {}) if a.allow.exists() else {}
    deps = python_deps() + dotnet_deps() + unity_deps() + vendored_deps()
    if a.extra:
        deps += [Dep(**e) for e in json.loads(a.extra.read_text())]
    deps, failed = scan(deps, allow, a.strict)
    a.out.parent.mkdir(parents=True, exist_ok=True)
    a.out.write_text(render(deps, failed))
    for d in deps:
        if d.status != "ok" and not d.note:
            print(f"{d.status.upper()}: {d.ecosystem}:{d.name} {d.version} ({d.licence or 'unknown licence'})")
    print(f"licences: {len(deps)} dependencies -> {'FAIL' if failed else 'PASS'}; {a.out}")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
