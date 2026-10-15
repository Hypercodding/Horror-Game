#!/usr/bin/env bash
# Screenshots of the Warden Room and the lobby (UI included, 2400x1080) -> reports/screens/lobby/. Needs the GPU.
#   scripts/capture_lobby.sh            # quality High
#   HL_CAPTURE_TIER=Low scripts/capture_lobby.sh
set -euo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
version="$(sed -n 's/^m_EditorVersion: //p' "$here/unity/ProjectSettings/ProjectVersion.txt")"
unity="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"
mkdir -p "$here/logs"
set +e
HL_CAPTURE=1 "$unity" -batchmode -projectPath "$here/unity" -runTests -testPlatform PlayMode \
  -testFilter HollowLaws.Tests.LobbyCapture -testResults "$here/logs/lobby_capture.xml" -logFile "$here/logs/lobby_capture.log"
code=$?
set -e
grep -E "\[LobbyCapture\]|error CS|Exception|AssertionException" "$here/logs/lobby_capture.log" | grep -v "^UnityEngine" | head -30 || true
echo "unity exit $code; screens in reports/screens/lobby/"
exit $code
