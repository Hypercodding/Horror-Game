# 13 — Gameplay Architecture (modular, data-driven, AI-agent-friendly)

**Stage:** 16 · **Date:** 2026-10-06 · **Gate:** 🟡
**Full evidence:** `raw/stage_monster_level_gameplay.md` Part C

## 1. Shape (proposed)

```
/data   (text = source of truth)   YAML/JSON: laws/ bodies/ maps/meta/ items/ puzzles/ objectives/
   │                                 director/ dialogue (.yarn/.ink) liveops/   → validated by JSON Schema in CI
   ▼
/sim    (pure C#, no engine types) match state · Laws · director · entity brain · perception math ·
   │                                 case board · objectives · damage/downed/revive · economy rules
   │                                 deterministic from (content_version, seed, command_log) → headless tests
   ▼
/net    (authority boundary)       clients → Commands (inputs incl. view yaw/pitch, interact, ping)
   │                                 server → snapshots + domain events
   ▼
/engine (presentation adapters)    rendering · animation · audio · VFX · UI · input · navmesh queries
                                     (navmesh/physics behind interfaces; fake grid-nav for tests)
```

**The single most important decision for working with an AI agent (INFERENCE):** the rules live in `/sim` with no engine dependencies. That lets Claude run and fix thousands of tests without launching the engine. Our own text data then **generates** the engine assets, so Claude never hand-edits fragile Unity YAML.

## 2. Patterns (with evidence)

| Pattern | Use | Evidence |
|---|---|---|
| Commands in, events out | All player and bot intent becomes `Command{tick, player, type, payload}`. The server validates it and emits domain events. Command logs double as **replays** and **regression tests** | Nystrom, *Game Programming Patterns*; Gambetta on authoritative servers (FACT) |
| Typed event channels, **not one global bus** | One channel per domain | Nystrom warns that a global bus behaves like global variables (FACT) |
| State machines as data tables | Match phase, player life state, director pacing, entity top level | — |
| Ability / Effect / Tag model (inspired by Unreal's GAS) | Laws, items, injuries and roles are all expressed as effects on attributes (health, stamina, noise_mult, visibility_mult) | Unreal GAS docs (FACT) |
| "ECS-lite" | Plain data plus systems inside `/sim`, and the engine's normal components for presentation. Full ECS isn't needed with fewer than 10 complex agents | Overwatch ECS at GDC 2017 (FACT) shows the benefit; at our scale it's overkill (INFERENCE) |
| Remote config for live ops | Law pool weights, weekly "Anomalous Case" seeds, event toggles, tuning. **Every remote value is checked against a schema** | Unity Remote Config / Firebase docs (FACT) |
| Text dialogue | Yarn Spinner or ink | Both open source (FACT) |

## 3. Systems at a glance

| System | Key design | Authority |
|---|---|---|
| Player controller | Server-authoritative; the local player is predicted. Movement speed sets noise and visibility multipliers | Server; client predicts its own player |
| Camera | First person in matches, third person in the hub. **View direction is sent as input** because the observation Laws need it | Client renders |
| Interaction | `Interactable{id, verbs, duration, noise, requires_tags}`; the server checks range, line of sight and tags | Server |
| Inventory | 4 slots plus 1 role tool (Lethal Company precedent) | Server |
| Objectives | A graph of steps with prerequisites | Server |
| Puzzles | **Templates** filled in per match from map sockets and Laws; automated solvability tests | Server |
| Case board | Each clue lists the Laws it supports or contradicts, plus reliability. A wrong mark costs menace and draws a director card | Server |
| Damage | Healthy → Injured → Downed | Server |
| Downed / revive | Bleed-out timer that shortens with each down (Left 4 Dead "third strike" precedent) | Server |
| Death / echo | Faint view of the entity, pings, small nudges, degraded voice. **Echoes cannot reveal hiding spots to the entity** | Server |
| Story | Founder's pages as data; season unlocks | Server / backend |
| Save | **All progression is stored on the server**; the phone only caches it (lost progress is a top mobile complaint) | Backend |
| Cosmetics | Presentation only; no gameplay effects | Backend |

## 4. Testability
1. A deterministic simulation: fixed tick and seeded random number generators per subsystem.
2. Test scenarios written inside each Law file, compiled into headless tests.
3. The Law-combination validator plus a bot-simulation sweep in CI.
4. **Golden replays:** 20–50 recorded playtest logs that must keep producing the same outcomes.
5. Engine-side tests cover only the adapters (navmesh, animation events, serialisation).
6. Monster AI transition reason strings are written to a text log that Claude can read to diagnose problems.
7. A headless match-runner command: `run_match --seed 42 --laws a,b,c --bots 4 --speed 20x`.

## 5. Agent-friendly conventions
- One concept per file, small files, an ID scheme (`law.*`, `body.*`, `puzzle.*`), and localisation keys.
- Schemas for everything, plus a `validate` command that returns machine-readable errors.
- Behaviour trees and state machines written as text. Visual graph editors are for viewing only.
- Docs generated from data: Bestiary pages and tuning sheets come from the Law files.
