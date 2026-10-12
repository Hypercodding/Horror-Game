# 20 — Vertical Slice Definition

**Stage:** 23 · **Date:** 2026-10-06 · **Gate:** 🔴 the slice scope is part of the final approval; the slice result is the go/no-go for production
**The one question the slice must answer:** **"Is Hollow Laws actually fun and scary, on phones, with 2–5 people?"**

## 1. Scope: the smallest thing that answers the question

| Area | In the slice | Explicitly OUT |
|---|---|---|
| Map | **Saltmarsh Sanatorium, reduced:** hub + 2 wings (Patient Ward, Hydrotherapy Annexe) + 1 lair (2 candidates), about 10–12 rooms, 2 floors | Records wing, full variants, other maps |
| Player character | 1 Warden body, 2 outfits, first-person arms | Role kits beyond 1, face customisation |
| Monster | **1 body (The Matron)** with full states, perception and director | Other bodies |
| Laws | **6 Laws** (e.g. moves-only-unobserved, cannot-cross-running-water, hunts-loudest, blind-to-candlelight, answers-to-name with button fallback, rearranges-unobserved-beds), drawn 3 per match; combo validator on | Voice mimic, the full 24 |
| Players | 1–5 (design for 4); **AI companion** fills empty slots | Public matchmaking at scale |
| Camera | **First person in the match, third person in the lobby and hub**, switched automatically by context | A free FPS/TPS toggle during matches (see critical note §4) |
| Movement | Walk, crouch, sprint (noise and visibility multipliers), interact, hide | Climbing, vaulting |
| Interaction / inventory | 4 slots + 1 tool; tape recorder, film camera, salt, candle, valve | Item crafting |
| Objective | Find the anchor → mark 2 Laws → gather 2 components → bind → escape | Optional story collectibles beyond 3 pages |
| Puzzle | **Valve routing (2 players)** + record cross-reference | Others |
| Chase | Director peaks, finite loops, telegraphed grabs | — |
| Downed / revive / death | Downed → bleed-out → revive (shortening timer) → **echo** with ping + 1 nudge ability + degraded voice | Full echo kit |
| Escape | Ambulance bay, with an overtime squeeze | Alternative routes |
| Audio | 1 omen kit, ambience beds for 2 zones, footstep surfaces, dread-parameter music (3 layers), proximity voice with occlusion + radio | Full score |
| Haptics | Heartbeat, Law tell, strike | Full language |
| VFX | Flashlight cones, fog cards, salt/water decals, dissolve | Bloom on low tier |
| UI | Notebook (Law ledger), pings, settings (graphics/fps tiers, HUD layout, sensitivity, brightness calibration, subtitles, haptics) | Store, battle pass |
| Cinematic moment | **The hidden-Law reveal (~10 min):** a scripted omen (the PA system crackles the last voice heard) + 2 s camera nudge; plus the arrival shot | Full cutscenes |
| Networking | Chosen stack (after the D-06 spike): region-coded room codes, invite deep link, reconnect with a 120 s hold, version gating | Dedicated servers |
| Platforms | **Android LOW + MID + iOS MID** reference devices | All tiers |
| Telemetry | Match funnel, fps/thermal, deaths, Law outcomes, quit points | Full analytics |

## 2. Acceptance criteria (measurable)

### Fun and fear (the real test)
Run **≥8 playtest sessions** with **≥24 unique external players**, mixing groups of friends, solo players with bots, and duos. **All criteria must pass:**

| # | Criterion | Target |
|---|---|---|
| F1 | Post-match "How scared were you?" (1–7) | Median ≥ 5 in groups of 4 (proves fear holds at 4 players) |
| F2 | "Did you laugh?" and "Was it still scary afterwards?" | ≥60% yes to both (the "laugh, then pay" pillar) |
| F3 | "Want to play another round immediately?" | ≥70% yes |
| F4 | Teams that correctly deduce ≥2 Laws by minute 8 (after one tutorial case) | 50–80% (too easy above, too hard below) |
| F5 | Teams that say Laws changed how they played | ≥70% |
| F6 | Match completion (bind or legitimately wipe; not quit) | ≥85% |
| F7 | "The monster felt unfair / cheated" | ≤15% |
| F8 | Echo players who stayed engaged (didn't leave before match end) | ≥80% |
| F9 | Solo player + 3 bots rate it "worth playing" | ≥60% |

### Technical
| # | Criterion | Target |
|---|---|---|
| T1 | Frame rate in minutes 10–15 | LOW Android ≥ 30 fps p95; MID ≥ 30 (60 optional); iOS MID ≥ 30 |
| T2 | Hitches > 50 ms during monster reveal/chase | 0 per match |
| T3 | Peak memory | Under per-tier caps (`07_MOBILE_PERFORMANCE.md`) |
| T4 | Join by code / link | ≥ 98% success (≥ 100 attempts) |
| T5 | Host/master leaves mid-match | Room survives 100%; recovery < 3 s |
| T6 | App backgrounded 60 s → return | Rejoins in < 10 s, inventory intact |
| T7 | Load to match on LOW | ≤ 20 s |
| T8 | Crash-free sessions | ≥ 99% |
| T9 | Battery per 15-min match (MID) | Measured and reported (target ≤ 12%, INFERENCE) |
| T10 | Agent workflow | All slice systems covered by headless tests; combo validator green for all 20 three-Law sets from 6 Laws |

## 3. Outcomes
- **Pass:** proceed to Phase 7 (production map) with the measured velocity.
- **Fear fails but fun passes:** repositioning decision (🔴). Options: lean into horror-comedy, or rework the separation and voice systems, then re-test.
- **Technical fails:** fix or reduce scope (e.g. raise the minimum spec, drop to 4 players) before production.
- **Both fail:** stop or pivot. Keep the reusable tech (`/sim`, networking, pipeline).

## 4. Critical note on FPS/TPS switching
The brief asks for first person and third person "where appropriate".
- **Recommendation (🟡, D-08):**
  - **First person** for all exploration and threat.
  - **Third person** in the lobby and hub, and possibly while downed or as an echo.
  - **No free switching during a match.**
- **Why:** third person lets players see around corners and over cover. That kills ambush tension and breaks hiding fairness (INFERENCE from horror-pillar evidence P5/P6, and from Dead by Daylight giving survivors third person *because* they are hunted by a first-person killer — a different design goal).
- Identity V uses third person for touch readability (FACT). That **is a legitimate alternative** if first-person touch controls test poorly in the slice.
