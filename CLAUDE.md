# Hollow Laws — project rules for Claude

Original mobile (Android + iOS) co-op supernatural horror for 1–5 players. Players investigate an entity, deduce the hidden **Laws** it obeys, then use them to **bind** it. Matches last about 15 minutes. Design and research live in `research/` (start with `research/00_EXECUTIVE_SUMMARY.md`). The day-by-day plan is `research/27_DAILY_PLAN.md`; the decisions log is `research/24_DECISIONS_PENDING.md`.

## Stack (decided 2026-10-12)
- Engine: **Unity 6.3 LTS + URP** (Forward+, three quality tiers). Provisional until the Phase 3 test build confirms it.
- Netcode: **Photon Fusion 2.1, Shared Mode** (the master client runs the monster). Voice: **Photon Voice 2**.
- Backend: Unity Gaming Services (auth, cloud save, remote config, Cloud Code) + Firebase Crashlytics.
- 3D: **Blender 5.2 LTS**, headless `bpy` scripts for validation and export.
- Tooling: .NET 8 (`~/.dotnet/dotnet`), Python 3 with a venv at `tools/.venv`.

## Where things live
| Path | What |
|---|---|
| `data/` | **Source of truth for game content**, as YAML: laws, bodies, maps, items, director. Validated by `tools/validate` (a hook runs it automatically). |
| `schemas/` | JSON Schemas for everything in `data/`. |
| `sim/` | Pure C# rules engine (`HollowLaws.Sim`, netstandard2.1) plus xUnit tests. **No UnityEngine types, ever.** |
| `tools/` | CLIs: `validate`, `combos`, `run_match`, balance sweep, provenance. |
| `unity/` | Unity project: thin adapters over `sim/`, plus presentation only. |
| `blender/` | `.blend` sources (Git LFS) and `scripts/`. |
| `provenance/assets.jsonl` | One line per shipped asset: tool, plan, date, prompt, licence, human edits. |
| `reports/` | Generated reports (balance, perf, gates). |

## Hard rules
1. **Never hand-edit** `.unity`, `.prefab`, `.asset` or `.meta` files. Use Unity MCP or editor scripts. A hook blocks this.
2. **Game rules go in `sim/` or `data/`**, never in Unity MonoBehaviours. Unity code only adapts input, time and presentation.
3. The sim is **deterministic**: fixed 20 Hz tick, seeded RNG per subsystem, no wall-clock time, no `System.Random` without a seed. Bit-exact within one runtime; across .NET/Mono/IL2CPP the events must match and floats agree within tolerance (Unity EditMode test), so never design lockstep netcode. Compare durations as whole ticks, not float seconds.
4. **Honest monster.** The director may only output hints, budgets, unlocks, backstage and events. It never moves the monster or gives it player positions. Attacks have windups of at least 0.6 s. No teleporting into view.
5. **Voice privacy.** Only a loudness level or a keyword flag reaches the sim. Never record, store or clone player audio.
6. **Licensing.** No free-tier AI output and no Hunyuan3D output in shipped assets. No SCP or Weeping Angel names, text or likeness. No GPL/AGPL dependencies. Every shipped asset needs a provenance line.
7. **Monetisation.** No paid randomness, no ads during play, no pay-to-win, no expiring offers.
8. Small files, one concept per file, IDs like `law.*`, `body.*`, `item.*`, `map.*`.

## Performance budgets (summary; full table in research/07)
- LOW 30 fps / MID 30 (60 optional) / HIGH 60. Budgets must hold in **minutes 10–15** of a match.
- Shadowed realtime lights 0/1/2–3. Average overdraw ≤2.0/2.5/3.0×. **Zero managed allocations per frame** in gameplay.
- Monster AI ≤ 1 ms/frame on a LOW phone acting as master.

## How to work
- Run tests after every change: `~/.dotnet/dotnet test sim/` and `tools/.venv/bin/pytest tools/tests`, plus `tools/validate`.
- Commit small, with clear messages, on a feature branch.
- Finish every task with: what changed, how to verify it, and **what you could NOT do**. Never silently substitute a weaker approach.
- Ask the owner only for money, accounts, sign-ins, devices, or creative calls listed as theirs.
