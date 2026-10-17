#!/usr/bin/env bash
# Harrow Court round-3 fixtures (owner audit 2026-10-17): own-work models from blender/scripts/harrow/fixtures.py
# (fx_wet, fx_plant, fx_rooms, fx_home), one Blender at a time:
#   1. fixtures.py --bake --only <Name>  -> blender/harrow/<Name>.blend + T_Hw<Name minus SM_>_A/_N/_MS[/_E].png
#   2. scripts/asset_pipeline.sh --class harrow_prop --no-unity (validate, LODs, FBX into Harrow/Models, provenance line)
#   3. sha256 on the FBX line; one provenance line per texture (own work: Cycles bake of procedural shading)
#   scripts/harrow_fixtures.sh                 # every fixture
#   scripts/harrow_fixtures.sh SM_HwBath SM_HwWC
# Logs: logs/fixtures_<Name>.log. Stops a prop on failure and goes on with the next; exit 1 if any failed.
set -uo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
BLENDER="${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}"
py="$here/tools/.venv/bin/python"
TEX="unity/Assets/Art/Environment/Harrow/Props"
mkdir -p "$here/logs" "$here/blender/harrow"

names=("$@")
if [ ${#names[@]} -eq 0 ]; then
  read -r -a names <<< "$("$BLENDER" -b --factory-startup -P "$here/blender/scripts/harrow/fixtures.py" -- --out /tmp --list 2>/dev/null | sed -n 's/^\[fixtures\] //p')"
fi
fail=0
for name in "${names[@]}"; do
  while pgrep -x Blender >/dev/null; do sleep 5; done            # never two Blenders
  avail=$(df -g / | awk 'NR==2 {print $4}')
  if [ "${avail:-0}" -lt 6 ]; then echo "STOP: only ${avail} GB free"; exit 2; fi
  log="$here/logs/fixtures_$name.log"
  set_name="${name#SM_}"
  "$py" - "$here/provenance/assets.jsonl" "$name" "$set_name" <<'PY'
import json, sys
p, name, s = sys.argv[1:]
lines = [l for l in open(p).read().splitlines() if l.strip()]
keep = [l for l in lines if json.loads(l).get("asset") != name and not json.loads(l).get("asset", "").startswith(f"T_{s}_")]
open(p, "w").write("".join(l + "\n" for l in keep))
PY
  rm -f "$here/reports/assets/${name}"*.json
  if "$BLENDER" -b --factory-startup -P "$here/blender/scripts/harrow/fixtures.py" -- --out "$here/blender/harrow" --bake --only "$name" > "$log" 2>&1 \
     && "$here/scripts/asset_pipeline.sh" "$here/blender/harrow/$name.blend" --class harrow_prop --no-unity >> "$log" 2>&1; then
    "$py" - "$here" "$name" "$set_name" "$TEX" <<'PY'
import datetime, hashlib, json, sys
from pathlib import Path
root, name, s, tex = Path(sys.argv[1]), sys.argv[2], sys.argv[3], sys.argv[4]
p = root / "provenance/assets.jsonl"
rows = [json.loads(l) for l in p.read_text().splitlines() if l.strip()]
sha = lambda f: hashlib.sha256(f.read_bytes()).hexdigest()
fbx = root / "unity/Assets/Art/Environment/Harrow/Models" / f"{name}.fbx"
for r in rows:
    if r.get("asset") == name:
        r["sha256"] = sha(fbx)
for f in sorted((root / tex).glob(f"T_{s}_*.png")):
    rows.append({"asset": f.stem, "path": str(f.relative_to(root / "unity")), "date": datetime.date.today().isoformat(),
                 "tool": "Blender 4.2 LTS Cycles bake of procedural shading (blender/scripts/harrow/fixtures.py, fx_*.py)",
                 "plan": "n/a", "licence": "own work", "prompt": "none (no AI generation)",
                 "human_edits": "Harrow Court round-3 fixture atlas (owner audit 2026-10-17), baked from own procedural shaders; no external images",
                 "sha256": sha(f)})
p.write_text("".join(json.dumps(r) + "\n" for r in rows))
PY
    echo "ok   $name: $(grep -h '^\[harrow_props\]' "$log" | sed 's/.*: //') | $(grep -hE 'PASS|FAIL' "$log" | tail -1)"
  else
    echo "FAIL $name: see logs/fixtures_$name.log"; grep -E "ERROR|Traceback|Error|FAIL" "$log" | head -5; fail=1
  fi
done
exit $fail
