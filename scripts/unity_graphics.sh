#!/usr/bin/env bash
# Run a Unity editor method in batch mode WITH graphics (GPU rendering, e.g. screenshots).  Log goes to logs/unity_<method>.log; exit code is Unity's.
#   scripts/unity.sh HollowLaws.EditorTools.ProjectSetup.ApplyFromCommandLine
set -euo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
version="$(sed -n 's/^m_EditorVersion: //p' "$here/unity/ProjectSettings/ProjectVersion.txt")"
unity="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"
[ -x "$unity" ] || { echo "Unity $version not found at $unity (install it with Unity Hub)" >&2; exit 1; }
method="${1:?usage: scripts/unity.sh <Namespace.Class.Method>}"
mkdir -p "$here/logs"
log="$here/logs/unity_${method##*.}.log"
set +e
"$unity" -batchmode -projectPath "$here/unity" -executeMethod "$method" -logFile "$log"
code=$?
set -e
grep -E "\[ProjectSetup\]|\[DarkCorridor\]|error CS|Exception" "$log" | grep -v "^UnityEngine" | head -40 || true
echo "unity exit $code (log: $log)"
exit $code
