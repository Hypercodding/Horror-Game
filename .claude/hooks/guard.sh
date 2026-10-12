#!/usr/bin/env bash
# PreToolUse guard. Exit 2 = block the tool call; stderr is shown to Claude.
# Blocks: Edit/Write/NotebookEdit on Unity serialized files (*.unity *.prefab *.asset *.meta)
#         and force-pushes (git push --force / --force-with-lease / -f).
set -euo pipefail
input="$(cat)"
tool="$(jq -r '.tool_name // empty' <<<"$input")"

case "$tool" in
  Edit|Write|MultiEdit|NotebookEdit)
    path="$(jq -r '.tool_input.file_path // .tool_input.notebook_path // empty' <<<"$input")"
    case "$path" in
      *.unity|*.prefab|*.asset|*.meta)
        echo "Blocked by project hook: '$path' is a Unity serialized file. Change scenes/prefabs/assets through Unity MCP or an editor script, never by editing the YAML directly (see CLAUDE.md)." >&2
        exit 2 ;;
    esac ;;
  Bash)
    cmd="$(jq -r '.tool_input.command // empty' <<<"$input")"
    if grep -Eq '(^|[;&|[:space:]])git([[:space:]]+-[^[:space:]]+)*[[:space:]]+push([[:space:]].*)?[[:space:]](--force(-with-lease)?(=[^[:space:]]*)?|-[a-zA-Z]*f[a-zA-Z]*)([[:space:]]|$)' <<<"$cmd"; then
      echo "Blocked by project hook: force-push is not allowed. Push normally or ask the owner." >&2
      exit 2
    fi ;;
esac
exit 0
