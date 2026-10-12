# Claude Code setup

How Claude Code is configured for this project, and how to check it still works.

## Files

| Path | Purpose |
|---|---|
| `.claude/settings.json` | Project settings (committed). Wires up the hooks below. |
| `.claude/hooks/guard.sh` | PreToolUse guard: blocks edits to Unity serialized files and force-pushes. |
| `.claude/hooks/validate-data.sh` | PostToolUse: runs `tools/validate` when a file under `data/` changes. |
| `tools/validate` | Data validator. **Placeholder that always passes** until Day 7 replaces it with the schema validator. |
| `.claude/agents/*.md` | Four project subagents (below). |
| `tests/hooks/test_hooks.sh` | 21 pipe-tests for the hooks. |

## Hooks

### 1. Guard (PreToolUse)
Runs before every `Edit`, `Write`, `MultiEdit`, `NotebookEdit` and `Bash` call. Exit code 2 blocks the call, and the reason is shown to Claude.

| Blocks | Why |
|---|---|
| Editing or writing `*.unity`, `*.prefab`, `*.asset`, `*.meta` | Unity's YAML uses GUID/fileID references that break easily when edited by hand. Scenes and prefabs must be changed through Unity MCP or editor scripts. |
| `git push --force`, `--force-with-lease`, `-f` (also inside chained commands) | Protects history. Normal pushes still work. |

Reading these files is still allowed. Bash commands that write them (for example `sed -i` on a `.unity` file) are **not** caught. The guard only inspects the file tools, plus force-push commands in Bash. Treat it as a guardrail, not a security boundary.

### 2. Data validation (PostToolUse)
Runs after `Edit`, `Write` or `MultiEdit`. If the changed file is inside `data/`, it runs `tools/validate`. If validation fails, the hook exits 2 and the validator's output goes back to Claude to fix. Files outside `data/` are ignored.

## Subagents

| Agent | Role | Tools |
|---|---|---|
| `netcode-reviewer` | Reviews multiplayer changes for authority mistakes, desync, host-migration gaps and cheat openings. Read-only reporter. | Read, Grep, Glob, Bash |
| `perf-analyst` | Analyses phone performance captures against the per-tier budgets (minutes 10–15) and ranks fixes. Writes reports to `reports/perf/`. | Read, Grep, Glob, Bash |
| `asset-validator` | Runs the headless Blender checks and provenance checks on 3D assets; reports pass/fail per rule. | Read, Grep, Glob, Bash |
| `law-balancer` | Runs the combo validator and bot simulations; proposes or applies data-only tuning in `data/`. The only agent allowed to edit files. | Read, Grep, Glob, Bash, Edit, Write |

Use one by asking for it, for example: "Use the netcode-reviewer agent on this branch."

## Verify it works

```bash
tests/hooks/test_hooks.sh          # expect: 21 passed, 0 failed
jq . .claude/settings.json         # settings must be valid JSON, or all project settings are ignored
```

Live check: ask Claude to edit any `.unity` file. It should be refused with "Blocked by project hook". Open `/hooks` in Claude Code to see, edit or disable the hooks.

## Requirements
`bash` and `jq` must be on PATH (both present on this Mac: `/usr/bin/jq`).
