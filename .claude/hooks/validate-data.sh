#!/usr/bin/env bash
# PostToolUse: when a file under data/ changes, run tools/validate.
# On failure exit 2 so the validator output is fed back to Claude to fix.
set -euo pipefail
input="$(cat)"
root="${CLAUDE_PROJECT_DIR:-$(pwd)}"
path="$(jq -r '.tool_response.filePath // .tool_input.file_path // empty' <<<"$input")"
[ -z "$path" ] && exit 0
case "$path" in
  "$root"/data/*|data/*) ;;
  *) exit 0 ;;
esac
if ! out="$("$root/tools/validate" 2>&1)"; then
  echo "tools/validate failed after editing $path:" >&2
  echo "$out" >&2
  exit 2
fi
exit 0
