"""Secret leak check (CLAUDE.md: keys never in git): fails if a Photon App ID is in any tracked or staged file.

Looks for (1) the exact values in the git-ignored config/*.secret.json files, and (2) any non-blank AppId* in Photon
settings assets (the committed PhotonAppSettings.asset must stay blank; the IDs reach the app at runtime from a
git-ignored Resources file written by scripts/sync_sim.sh).

    tools/secrets_check            # exit 1 and list the files on a leak
"""
from __future__ import annotations

import json
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
APPID_LINE = re.compile(r"^[ \t]*AppId\w*:[ \t]*(\S*)[ \t]*$", re.M)
MAX_BYTES = 64 * 1024 * 1024


def secret_values(root: Path = ROOT) -> list[str]:
    out = []
    for f in sorted((root / "config").glob("*.secret.json")):
        try:
            data = json.loads(f.read_text())
        except (OSError, ValueError):
            continue
        for v in data.values():
            if isinstance(v, str) and len(v) >= 16:      # ids and keys, not short values like a region
                out.append(v)
    return out


def tracked_files(root: Path = ROOT) -> list[Path]:
    res = subprocess.run(["git", "-C", str(root), "ls-files", "-z", "--cached", "--others", "--exclude-standard"],
                         capture_output=True, check=True)
    return [root / p for p in res.stdout.decode().split("\0") if p]


def scan(files: list[Path], secrets: list[str]) -> list[str]:
    problems = []
    needles = [s.encode() for s in secrets]
    for f in files:
        try:
            if not f.is_file() or f.stat().st_size > MAX_BYTES:
                continue
            data = f.read_bytes()
        except OSError:
            continue
        for n in needles:
            if n in data:
                problems.append(f"{f.relative_to(ROOT) if f.is_relative_to(ROOT) else f}: contains a value from config/*.secret.json")
                break
        if f.name.endswith(".asset") and b"AppId" in data:
            for m in APPID_LINE.finditer(data.decode(errors="replace")):
                if m.group(1) not in ("", "''", '""'):
                    problems.append(f"{f.relative_to(ROOT) if f.is_relative_to(ROOT) else f}: non-blank {m.group(0).strip().split(':')[0]}")
    return problems


def main(argv: list[str] | None = None) -> int:
    problems = scan(tracked_files(), secret_values())
    for p in problems:
        print("SECRET LEAK:", p)
    print(f"secrets_check: {'FAIL' if problems else 'OK'}")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
