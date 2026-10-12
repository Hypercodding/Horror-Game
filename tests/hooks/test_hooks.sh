#!/usr/bin/env bash
# Pipe-tests for .claude/hooks. Run: tests/hooks/test_hooks.sh
set -u
root="$(cd "$(dirname "$0")/../.." && pwd)"
guard="$root/.claude/hooks/guard.sh"
post="$root/.claude/hooks/validate-data.sh"
pass=0; fail=0
expect() { # name expected_exit hook json
  local name="$1" want="$2" hook="$3" json="$4" got
  CLAUDE_PROJECT_DIR="$root" "$hook" <<<"$json" >/dev/null 2>&1; got=$?
  if [ "$got" = "$want" ]; then pass=$((pass+1)); echo "PASS  $name"; else fail=$((fail+1)); echo "FAIL  $name (exit $got, want $want)"; fi
}
for ext in unity prefab asset meta; do
  expect "Edit blocks .$ext"  2 "$guard" "{\"tool_name\":\"Edit\",\"tool_input\":{\"file_path\":\"$root/unity/Assets/x.$ext\"}}"
  expect "Write blocks .$ext" 2 "$guard" "{\"tool_name\":\"Write\",\"tool_input\":{\"file_path\":\"x.$ext\"}}"
done
expect "Edit allows .cs"           0 "$guard" '{"tool_name":"Edit","tool_input":{"file_path":"unity/Assets/Game/Player.cs"}}'
expect "Edit allows .assets.md"    0 "$guard" '{"tool_name":"Edit","tool_input":{"file_path":"docs/unity.assets.md"}}'
expect "Read is not blocked"       0 "$guard" '{"tool_name":"Read","tool_input":{"file_path":"Main.unity"}}'
expect "push --force blocked"      2 "$guard" '{"tool_name":"Bash","tool_input":{"command":"git push --force origin main"}}'
expect "push -f blocked"           2 "$guard" '{"tool_name":"Bash","tool_input":{"command":"git push -f"}}'
expect "push --force-with-lease"   2 "$guard" '{"tool_name":"Bash","tool_input":{"command":"git push --force-with-lease origin main"}}'
expect "chained push --force"      2 "$guard" '{"tool_name":"Bash","tool_input":{"command":"git add . && git push origin main --force"}}'
expect "normal push allowed"       0 "$guard" '{"tool_name":"Bash","tool_input":{"command":"git push origin main"}}'
expect "branch name with f ok"     0 "$guard" '{"tool_name":"Bash","tool_input":{"command":"git push origin fix-fog"}}'
expect "other bash allowed"        0 "$guard" '{"tool_name":"Bash","tool_input":{"command":"ls -f"}}'
expect "post: data file validated" 0 "$post"  "{\"tool_name\":\"Write\",\"tool_input\":{\"file_path\":\"$root/data/laws/x.yaml\"}}"
expect "post: non-data ignored"    0 "$post"  '{"tool_name":"Write","tool_input":{"file_path":"/tmp/x.yaml"}}'
# validator failure must surface as exit 2: swap in a failing validator temporarily
cp "$root/tools/validate" "$root/tools/validate.bak"
printf '#!/usr/bin/env bash\necho "bad file"; exit 1\n' > "$root/tools/validate"
expect "post: failing validator blocks" 2 "$post" "{\"tool_name\":\"Edit\",\"tool_input\":{\"file_path\":\"$root/data/laws/x.yaml\"}}"
mv "$root/tools/validate.bak" "$root/tools/validate"
echo; echo "$pass passed, $fail failed"; [ "$fail" = 0 ]
