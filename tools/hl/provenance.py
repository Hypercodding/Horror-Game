"""Provenance log for shipped assets (CLAUDE.md rule 6: every shipped asset needs a provenance line).

    tools/provenance add --asset SM_Door --path Assets/Art/Environment/SM_Door.fbx --tool "Blender 4.2 (script)" \
        --licence "own work" --human-edits "modelled by script, wear pass" [--plan n/a] [--prompt "none (no AI generation)"]
        [--sources "ambientCG Plaster003"] [--hours 2.5] [--replace]
    tools/provenance check [--strict]      # exit 1 if a shipped art file has no line or a banned source
    tools/provenance rehash                # refresh sha256 of lines whose file changed (after a deliberate re-export)

One JSON object per line in provenance/assets.jsonl. "path" is relative to unity/. A file is covered when a line has its
path, or (older lines) its file name without extension as "asset". check also reports lines whose sha256 no longer
matches the file (stale: the asset changed after it was logged); --strict makes stale lines fail too.
"""
from __future__ import annotations

import argparse
import datetime
import hashlib
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
LOG = ROOT / "provenance" / "assets.jsonl"
UNITY = ROOT / "unity"
ART = UNITY / "Assets" / "Art"
# what ships as art: models, textures, audio (not Unity's own .mat/.prefab/.controller/.asset, which are made in-editor)
SHIPPED = {".fbx", ".obj", ".png", ".jpg", ".jpeg", ".tga", ".exr", ".hdr", ".psd", ".tif", ".tiff", ".wav", ".ogg", ".mp3"}
# rule 6: no free-tier AI output, no Hunyuan3D output, no GPL/AGPL; no SCP / Weeping Angel material
BANNED = ("hunyuan", "free tier", "free-tier", "agpl", "gpl", "scp foundation", "weeping angel")
REQUIRED = ("asset", "path", "date", "tool", "plan", "licence", "prompt", "human_edits")


def sha256(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def load(log: Path | None = None) -> list[dict]:
    log = LOG if log is None else log
    if not log.exists():
        return []
    rows = []
    for n, line in enumerate(log.read_text(encoding="utf-8").splitlines(), 1):
        if line.strip():
            try:
                rows.append(json.loads(line))
            except json.JSONDecodeError as e:
                raise SystemExit(f"{log}:{n}: not JSON ({e.msg})")
    return rows


def banned_words(row: dict) -> list[str]:
    """Banned sources in a line. GPL/AGPL is about what the asset is licensed under (licence, sources), not the tool
    that made it: Blender is GPL, its output is ours. AI and IP bans apply everywhere."""
    everywhere = " ".join(str(row.get(k, "")) for k in ("tool", "plan", "licence", "sources", "source_asset", "note", "prompt")).lower()
    licensed = " ".join(str(row.get(k, "")) for k in ("licence", "sources", "source_asset")).lower()
    hits = [w for w in BANNED if w not in ("gpl", "agpl") and w in everywhere]
    tokens = {t.strip("(),;:.[]") for t in licensed.split()}
    if tokens & {"agpl", "agplv3", "agpl-3.0"}:
        hits.append("agpl")
    if tokens & {"gpl", "gplv2", "gplv3", "gpl-2.0", "gpl-3.0", "lgpl", "lgpl-3.0"}:
        hits.append("gpl")
    return hits


def shipped_files(art: Path = ART) -> list[Path]:
    return sorted(p for p in art.rglob("*") if p.is_file() and p.suffix.lower() in SHIPPED)


def resources_files(unity: Path = UNITY) -> list[Path]:
    """Art shipped from Resources (sounds loaded by name: Resources/Echo, Resources/HarrowAudio): it needs a line too."""
    res = unity / "Assets" / "Resources"
    return shipped_files(res) if res.is_dir() else []


def check(strict: bool = False, rows: list[dict] | None = None, art: Path = ART, unity: Path = UNITY) -> tuple[list[str], list[str]]:
    """(problems, warnings). Problems fail the check; warnings fail only with strict."""
    rows = load() if rows is None else rows
    by_path, by_asset = {}, {}
    for r in rows:
        by_path[r.get("path", "")] = r                      # later lines win (an asset re-logged after an update)
        by_asset[r.get("asset", "")] = r
    problems, warnings = [], []
    for i, r in enumerate(rows, 1):
        missing = [k for k in REQUIRED if not str(r.get(k, "")).strip()]
        if missing:
            problems.append(f"line {i} ({r.get('asset', '?')}): missing {', '.join(missing)}")
        bad = banned_words(r)
        if bad:
            problems.append(f"line {i} ({r.get('asset', '?')}): banned source ({', '.join(bad)})")
    for f in shipped_files(art) + resources_files(unity):
        rel = f.relative_to(unity).as_posix()
        r = by_path.get(rel) or by_asset.get(f.stem)
        if r is None:
            problems.append(f"no provenance line: {rel}")
            continue
        if r.get("sha256") and r.get("path") == rel and r["sha256"] != sha256(f):
            warnings.append(f"stale sha256 (changed since logged): {rel}")
    return problems, warnings


def add(args: argparse.Namespace) -> int:
    rel = args.path
    f = UNITY / rel
    if not f.is_file():
        print(f"provenance: {rel} not found under unity/", file=sys.stderr)
        return 1
    row = {
        "asset": args.asset or Path(rel).stem, "path": rel, "date": args.date or datetime.date.today().isoformat(),
        "tool": args.tool, "plan": args.plan, "licence": args.licence, "prompt": args.prompt,
        "human_edits": args.human_edits, "sha256": sha256(f),
    }
    if args.sources:
        row["sources"] = args.sources
    if args.hours is not None:
        row["hours"] = args.hours
    bad = banned_words(row)
    if bad:
        print(f"provenance: refused, banned source ({', '.join(bad)}) - CLAUDE.md rule 6", file=sys.stderr)
        return 1
    rows = load()
    if any(r.get("path") == rel for r in rows) and not args.replace:
        print(f"provenance: {rel} already logged (pass --replace to log a new version)", file=sys.stderr)
        return 1
    if args.replace:
        rows = [r for r in rows if r.get("path") != rel]
    rows.append(row)
    LOG.write_text("".join(json.dumps(r, ensure_ascii=False) + "\n" for r in rows), encoding="utf-8")
    print(f"provenance: logged {row['asset']} ({rel})")
    return 0


def rehash() -> int:
    rows, n = load(), 0
    for r in rows:
        f = UNITY / r.get("path", "")
        if r.get("sha256") and f.is_file():
            h = sha256(f)
            if h != r["sha256"]:
                r["sha256"] = h
                n += 1
    LOG.write_text("".join(json.dumps(r, ensure_ascii=False) + "\n" for r in rows), encoding="utf-8")
    print(f"provenance: refreshed {n} hash(es)")
    return 0


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(prog="tools/provenance", description=__doc__.split("\n\n")[0])
    sub = ap.add_subparsers(dest="cmd", required=True)
    a = sub.add_parser("add", help="log a shipped asset")
    a.add_argument("--asset")
    a.add_argument("--path", required=True, help="relative to unity/, e.g. Assets/Art/Environment/SM_Door.fbx")
    a.add_argument("--tool", required=True)
    a.add_argument("--licence", required=True)
    a.add_argument("--human-edits", required=True)
    a.add_argument("--plan", default="n/a")
    a.add_argument("--prompt", default="none (no AI generation)")
    a.add_argument("--sources")
    a.add_argument("--hours", type=float)
    a.add_argument("--date")
    a.add_argument("--replace", action="store_true")
    c = sub.add_parser("check", help="every shipped art file has a valid line")
    c.add_argument("--strict", action="store_true", help="stale hashes fail too")
    sub.add_parser("rehash", help="refresh hashes of changed files")
    args = ap.parse_args(argv)
    if args.cmd == "add":
        return add(args)
    if args.cmd == "rehash":
        return rehash()
    problems, warnings = check(args.strict)
    for w in warnings:
        print(("FAIL " if args.strict else "warn ") + w)
    for p in problems:
        print("FAIL " + p)
    files = len(shipped_files())
    failed = bool(problems) or (args.strict and bool(warnings))
    print(f"provenance: {files} shipped art files, {len(problems)} problem(s), {len(warnings)} stale hash(es) -> {'FAIL' if failed else 'OK'}")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
