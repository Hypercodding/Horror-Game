#!/usr/bin/env bash
# Run Unity EditMode and PlayMode tests headless and summarise (research/27 Day 23).
#   scripts/test_unity.sh            # both
#   scripts/test_unity.sh EditMode   # one
set -euo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
version="$(sed -n 's/^m_EditorVersion: //p' "$here/unity/ProjectSettings/ProjectVersion.txt")"
unity="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"
[ -x "$unity" ] || { echo "Unity $version not found (install it with Unity Hub)" >&2; exit 1; }
"$here/scripts/sync_sim.sh" >/dev/null
mkdir -p "$here/logs" "$here/reports"
platforms="${1:-EditMode PlayMode}"
fail=0
for platform in $platforms; do
  results="$here/reports/unity_tests_$platform.xml"
  rm -f "$results"
  set +e
  "$unity" -batchmode -nographics -projectPath "$here/unity" -runTests -testPlatform "$platform" \
    -testResults "$results" -logFile "$here/logs/unity_tests_$platform.log"
  code=$?
  set -e
  if [ ! -f "$results" ]; then
    echo "$platform: no results (exit $code) - see logs/unity_tests_$platform.log"
    grep -E "error CS|Exception" "$here/logs/unity_tests_$platform.log" | head -10 || true
    fail=1; continue
  fi
  "$here/tools/.venv/bin/python" - "$results" "$platform" <<'PY' || fail=1
import sys, xml.etree.ElementTree as ET
run = ET.parse(sys.argv[1]).getroot()
a = run.attrib
print(f"{sys.argv[2]}: {a.get('passed')}/{a.get('total')} passed, {a.get('failed')} failed, {a.get('skipped')} skipped ({float(a.get('duration', 0)):.1f}s)")
for case in run.iter("test-case"):
    if case.get("result") != "Passed":
        msg = case.find("./failure/message")
        print(f"  {case.get('result').upper()}: {case.get('fullname')}: {(msg.text or '').strip()[:300] if msg is not None else ''}")
sys.exit(0 if a.get("failed") == "0" and int(a.get("total", 0)) > 0 else 1)
PY
done
exit $fail
