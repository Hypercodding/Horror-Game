# 19 — Production Roadmap

**Stage:** 22 · **Date:** 2026-10-06 · **Gate:** 🟡 (the phase structure); every phase exit is an approval gate
**Basis:** every earlier document. **Durations are INFERENCE for a solo owner working with Claude Code at roughly 25–40 h/week. No published benchmark for this kind of team exists (Evidence insufficient).** Treat the durations as planning ranges; re-estimate them after Phase 3.

## Critical scope warning
For a solo developer, **Phases 0–6 (through the vertical slice) are the realistic near-term goal: about 6–12 months.**
- **A full launch** (several maps, a season of story, live ops) **realistically needs outside help** (freelance art, QA, audio) **or a much longer timeline** (INFERENCE, supported by `18_CLAUDE_CODE_WORKFLOW.md` §1).
- The roadmap is built so that **each phase can stop with a useful result** (for example, a vertical slice to pitch to publishers or investors).

## Phases

| # | Phase | Objective | Key deliverables | Depends on | Main risks | Exit / acceptance | Gate | Est. effort | Automatable by Claude |
|---|---|---|---|---|---|---|---|---|---|
| 0 | **Research** | Evidence-based blueprint | These 26 docs | — | Evidence gaps | Owner approves the research + RED decisions | 🔴 | done | Research, docs |
| 1 | **Concept lock** | Freeze the concept, pillars, tone, intensity, target markets | 1-page concept, intensity and rating target, market list | 0 | Scope creep | Owner sign-off | 🔴 | 1 wk | Drafts |
| 2 | **Game design** | Paper design of core systems | GDD-lite: Laws v1 (12), 1 body, objective graph, case-board rules, director timeline, controls, onboarding flow. **Paper or tabletop playtest of the Laws deduction** (no code) | 1 | Deduction isn't fun | Paper playtest with 3–4 people: they can deduce 2 Laws in about 5 min and want to replay | 🟡 | 2–4 wks | Data schemas, Law YAML drafts, combo validator spec |
| 3 | **Technical prototype** (= the engine validation spike) | Prove the engine, networking, performance floor and agent loop | Dark corridor benchmark; 5-phone Fusion vs Distributed Authority test; install size; Claude MCP → C# → tests → headless APK loop | 2, D-05/06 provisional | Low-tier performance fails; netcode instability | **Low tier holds 30 fps at minute 15; 20/20 code joins; host-kill recovery < 3 s; agent loop works** | 🔴 confirms engine + networking | 2–4 wks | Most code, CI, benchmarks, logs |
| 4 | **Art prototype** | Prove the look and the AI-3D pipeline | Art bible; 3–5 golden assets; one-room look test in options A/B/C; 10 assets per pipeline route with measured hours; validator script | 2 | AI-asset inconsistency; time per asset | Owner picks the art option on a low-tier phone in a bright room; per-asset time recorded | 🔴 art direction | 3–6 wks (overlaps 3) | bpy validation, LOD and export scripts, contact sheets |
| 5 | **Multiplayer prototype** | Core loop online | Rooms + invite links + reconnect + voice + pings + AI companion v0; server-side monster with 2 Laws on a greybox map | 3 | Mobile network edge cases | 4 real people on phones across Wi-Fi and LTE complete matches; 0 room deaths in 20 sessions | 🟡 | 4–8 wks | Most code; bot stress tests |
| 6 | **Vertical slice** | Answer "is it fun and scary?" | See `20_VERTICAL_SLICE.md` | 3–5 | Not scary with 4 players; too complex on touch | Slice acceptance criteria + external playtests | 🔴 **Go / no-go for production** | 8–16 wks | Systems, tests, telemetry |
| 7 | **First production map** | Saltmarsh Sanatorium to shipping quality | Final art, 3 lair candidates, room variants, 8–12 Laws, 1 body polished | 6 | Art throughput | Performance gates pass on 3 tiers; playtest metrics | 🟡 | 10–20 wks | Content validation, perf CI |
| 8 | **Story** | Prologue + Chapter 1 content | Founder pages, tapes, hub, Archivist VO, onboarding case | 6 | Writing quality; VO cost | Narrative playtest comprehension | 🟡 | parallel to 7 | Drafts (owner/writer edits) |
| 9 | **Content expansion** | Launch content set | 2nd body, 16–24 Laws, weekly cases, cosmetics v1, second map *if* capacity allows | 7 | Treadmill burnout | Combo validator green; retention in tests | 🟡 | 12–24 wks | Law data, balancing sims |
| 10 | **Optimization** | Device coverage | Tier tuning, governor, memory, install size, device allow/block lists | 7–9 | Fragmentation | All tiers meet budgets at minute 15; crash-free > 99.5% | 🟡 | 4–8 wks (ongoing) | Profiling analysis, CI gates |
| 11 | **QA** | Stability | Test plans, device-farm runs, bug bash, accessibility pass, compliance (age gate, chat safety, privacy) | 10 | Untested edge cases | Defect thresholds met; store policy checklist done | 🟡 | 4–8 wks | Test automation, triage |
| 12 | **Soft launch** | Real-market data | 1–3 test countries; telemetry dashboards; licence pricing test | 11 | Weak retention | D1/D7 and licence conversion vs targets (`21_MONETIZATION.md` §4) | 🔴 | 6–12 wks | Analytics queries, reports |
| 13 | **Release** | Global launch | Store assets (human-made), trailer, press kit, community channels, live-ops calendar | 12 | Launch-day load; review bombs | Launch checklist | 🔴 | — | Release automation (fastlane), notes |

## Cross-phase rules
- **Never start a phase whose RED gate is open.**
- Every phase ends with a **one-page report** (results vs criteria, risks, recommendation) to the owner.
- **Measure, then re-plan.** The asset-throughput and velocity numbers from Phases 3–4 replace the estimates above.
- **Help to consider hiring (INFERENCE):**
  - a freelance creature/character artist for the hero monster
  - a sound designer for the omen kits
  - a QA contractor for device coverage
  - a lawyer for the trademark, privacy policy and AI-terms review
