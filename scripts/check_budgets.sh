#!/usr/bin/env bash
# CI-ready static budget checks (research/27 Day 29, research/07 section 5).
#   scripts/check_budgets.sh           # light counts per scene and tier (Unity, headless) + shader variant gate
# Light counts: reports/light_budget.md. Shader variants come from the last player build (reports/shader_variants.json,
# written by ShaderVariantReport.cs); the gate compares them with reports/shader_variants_baseline.json.
set -euo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
version="$(sed -n 's/^m_EditorVersion: //p' "$here/unity/ProjectSettings/ProjectVersion.txt")"
unity="${UNITY:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}"
mkdir -p "$here/logs"
fail=0
if "$unity" -batchmode -nographics -projectPath "$here/unity" -executeMethod HollowLaws.EditorTools.LightBudgetCheck.RunFromCommandLine \
     -logFile "$here/logs/light_budget.log"; then
  echo "lights: PASS (reports/light_budget.md)"
else
  echo "lights: FAIL (reports/light_budget.md, logs/light_budget.log)"; grep "\[LightBudget\]" "$here/logs/light_budget.log" || true; fail=1
fi
"$here/tools/shader_variants" || fail=1
exit $fail
