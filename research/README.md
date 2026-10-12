# Research Package — Original Mobile Multiplayer Supernatural Horror

Status: PHASE 0 — RESEARCH ONLY. No production work is authorized.

## Conventions
- **FACT** — verifiable, with a source URL (see `25_RESEARCH_SOURCES.md` and per-doc source lists)
- **INFERENCE** — reasoned conclusion from facts; may be wrong
- **RECOMMENDATION** — what we propose; requires the approval colour below
- **Evidence insufficient** — we looked and could not verify

## Approval gates
- 🟢 GREEN — no approval needed
- 🟡 YELLOW — shown to owner, can be modified
- 🔴 RED — STOP; explicit owner approval required

## Stage order and dependencies
| Stage | Topic | Depends on | Gate |
|---|---|---|---|
| 1 | Competitor landscape → `01_COMPETITOR_ANALYSIS.md` | — | 🟢 |
| 2 | Competitive gap → `02_COMPETITIVE_GAP.md` | 1 | 🟢 |
| 3 | Horror design → `03_HORROR_DESIGN.md` | — | 🟢 |
| 4 | Game concepts → `04_GAME_CONCEPTS.md` | 1–3 | 🔴 concept choice |
| 5–8 | Engine, hardware, performance, AI 3D tools | (mostly concept-independent) | 🔴 engine, 🟡/🔴 pipeline |
| 9+ | Pipelines, monster, multiplayer, gameplay, story, levels, art, audio, workflow, roadmap, slice, money, IP, risks | 4–8 | various |

`raw/` holds the unedited findings from each research pass, with citations.
