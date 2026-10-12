# 18 — Claude Code Workflow & Capability Map

**Stage:** 21 · **Date:** 2026-10-06 · **Gate:** 🟢 (information) / 🟡 (proposed workflow)
**Full evidence:** `raw/stage21_claude_workflow.md`

---

## 1. Honest headline
- Claude Code **can write most of the code, tools, tests, build scripts and pipeline automation.**
- It **cannot**:
  - judge whether the game is fun, scary or good-looking
  - hold a real phone or feel the touch controls
  - stand in for a 4-player playtest
  - create Apple or Google developer accounts or signing certificates
  - make the creative calls

  Those are yours.
- **The bottleneck for this project is your time on human-only work, not code** (INFERENCE, from evidence).
- No published case study was found of an online mobile multiplayer game shipped mainly by an AI agent (**Evidence insufficient**), so we would be early.

## 2. Capability map

| Category | What falls here | Evidence |
|---|---|---|
| **CLAUDE CAN DO DIRECTLY** | Gameplay C#, Laws and monster AI logic, netcode integration, UI code, editor tooling. Unit, EditMode and PlayMode tests run from the command line. CI (game-ci), fastlane release scripts, Firebase Test Lab runs. Headless Blender (`bpy`) scripts that check triangle budgets, UVs, texel density, naming, transforms and LOD generation, and handle export. Reading profiler and Perfetto traces, `adb logcat`. Docs, CLAUDE.md, hooks, subagents. | Unity CLI and MCP docs; game-ci; Firebase CLI; Perfetto; Blender docs (FACT) |
| **CLAUDE CAN ASSIST** (drafts; you decide) | Level greyboxes, behaviour-tree designs, shaders and post-processing (code is direct, the look is yours to approve), audio implementation, rough checks on rendered previews through the Blender MCP `look` tool, store copy and policy drafts | Blender MCP has screenshot and render tools (FACT). Judging quality from images is unproven |
| **EXTERNAL AI TOOL REQUIRED** | 3D generation (Tripo, Meshy, Rodin, Hunyuan3D; some reachable through Blender MCP), concept-image generation, AI rigging | See `08_AI_3D_TOOLS.md` |
| **BLENDER REQUIRED** (you operating Blender) | Retopology cleanup, weight painting, final UV decisions, animation polish, fixing what scripts break | INFERENCE plus practitioner consensus |
| **HUMAN ARTIST REQUIRED** (you or a freelancer) | Monster silhouettes, character readability, lighting mood, animation that conveys threat, final art direction | 52% of developers think generative AI is having a negative impact (GDC 2026); backlash risk |
| **HUMAN APPROVAL REQUIRED** | Merging to main, release builds, store submissions, any spending, MCP client connections, licences and legal, every 🔴 decision, design and fear calls | Unity requires manually accepting each MCP client (FACT) |
| **DEVICE TESTING REQUIRED** | Frame rate and heat at minute 15, touch feel, real mobile networks (Wi-Fi to 4G handoff), memory kills, real 4-player sessions | — |

## 3. Known ways agents fail, and the guardrails against each

| Failure | Evidence | Guardrail |
|---|---|---|
| Silently swaps in a worse approach | FACT (Puget: placed static meshes instead of building procedural graphs) | Acceptance criteria per task. A "report what you could NOT do" rule in CLAUDE.md |
| Breaks core systems such as the controller | FACT (Puget) | Tests for the controller and netcode. Merge only after tests pass and you've reviewed |
| Fragile edits to scene files | FACT (Unity ships its Smart Merge tool for this) | A PreToolUse hook blocks direct edits to `.unity`/`.prefab` files; scenes change only through MCP or editor scripts |
| API drift across engine versions | INFERENCE | Pin the engine version in CLAUDE.md; have Claude check docs before using an API |
| CLAUDE.md is guidance, not enforcement | FACT (Claude Code docs) | Use hooks for anything that must never happen |
| Security risk: Blender MCP's socket has no authentication and runs arbitrary code | FACT | Use safe mode; bind to localhost only; don't run it with untrusted files |
| Slow loops and high token cost when driving the editor | FACT (Unreal test) | Prefer code plus the command line over GUI automation |

## 4. Proposed working method (🟡)
1. **Repository structure:** code and data as text, binaries in Git LFS.
   - A `CLAUDE.md` under 200 lines (engine version, architecture, performance budgets, forbidden actions).
   - `.claude/rules/` for area-specific rules (netcode, Laws, rendering).
2. **Hooks:**
   - After each edit: compile plus a quick test run.
   - Block hand-edits to scene YAML, force-pushes, and edits to secrets.
3. **Subagents:**
   - netcode reviewer
   - performance-trace analyst
   - Blender asset validator
   - Laws balance tester (simulates many Law combinations headless)
4. **Daily loop:** you write 3–8 small tasks with acceptance criteria. Claude implements them, tests and opens a PR. You review, play on a device and merge.
5. **Asset loop:** AI or your own modelling, then Claude's `bpy` validator (budget, UVs, naming, LODs), then a render contact sheet, then your approval, then engine import, then the automated performance scene.
6. **Weekly:** a device performance run across 3 tiers, a multiplayer session with 3+ real people every other week, and updates to CLAUDE.md "gotchas".

## 5. What you personally need to commit (INFERENCE)
**Roughly 15–25+ hours a week:**
- planning: about 2 h
- reviewing diffs and tests: 3–5 h
- device playtesting: 3–5 h
- art generation, cleanup and approval: 5–10+ h
- admin, accounts and builds: 1–2 h
- group playtests every other week

**Hardware:** a Mac (required for iOS builds) and at least one low-end Android phone plus one iPhone (see `06_MOBILE_HARDWARE.md`).
