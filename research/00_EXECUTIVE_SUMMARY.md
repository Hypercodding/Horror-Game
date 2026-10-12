# 00 — Executive Summary

**Project:** Hollow Laws (working title): an original mobile-first co-op supernatural horror game for 1–5 players.
**Date:** 2026-10-06 · **Phase:** 0 (Research) complete · **Status:** ⛔ STOPPED at the RED gates. No production work has started.
**Evidence base:** 13 research passes, **834 unique cited URLs** (`25_RESEARCH_SOURCES.md`). Every document labels claims FACT / INFERENCE / Evidence insufficient.

---

## 1. The opportunity (FACT-based)
- **None of the leading PC co-op horror games has an official native mobile version.** These include Phasmophobia, DEVOUR, Lethal Company and R.E.P.O. Lethal Company's mobile listing was a scam clone.
- On mobile, online co-op horror tops out around **10M downloads** (The Ghost, Mimicry, Horrorfield), and **nobody serves it with high quality**.
- **The Ghost** (Gameplier Ltd, 10M+ downloads, 3.9★) is the closest competitor. Its weaknesses are our openings:
  - friend joins and room creation fail
  - ads mid-match disconnect players
  - six months without updates
  - no in-game tutorial
- **Genre-wide complaints:**
  - disconnects
  - repetition
  - solo play that doesn't work
  - dead players with nothing to do
  - monsters that seem to know everything
  - long content droughts
- **Asymmetric (player-controlled monster) games mostly die.** Dead by Daylight Mobile shut down in 2025, and most licensed rivals lasted 1–3 years. The recommendation is co-op against an AI monster.

## 2. Recommended game direction: Hollow Laws (✅ approved)
- Players are **Wardens** on the fog-bound **Marrow Coast**.
- Each entity obeys **3 hidden Laws** (2 can be deduced, 1 stays hidden until late).
- Players investigate, deduce the Laws, then **use them to bind the entity** in an escalating finale. This fixes Phasmophobia's anticlimactic "identify, then leave" ending.
- The match is about 15 minutes. The structure fits mobile, the content model (Laws are mostly data) supports an 8-week update cadence, and the story spine gives the rules an in-world reason: **"the Laws exist because they were written down."**
- **Eight horror pillars approved.** Highlights:
  - separation pressure
  - an honest, sensing monster plus an all-knowing director that sets the pacing
  - voice as both risk and resource
  - every threat cued through audio, visual and haptic channels

## 3. Recommended engine (🔴 D-05): **Unity 6.3 LTS + URP**, about 75% confidence
- Weighted score **7.91** vs Godot 6.62 vs Unreal 6.50, with **how well Claude can drive the engine** as the heaviest criterion (22%).
- Unity's agent tooling is vendor-backed (official MCP, CLI and Claude Code plugin, all beta), and an active community MCP exists as a fallback.
- It has the best record of small teams shipping mobile multiplayer (Among Us started with 3 people), and the deepest networking and voice ecosystem.
- **Godot** is the most agent-friendly, but has no volumetric fog on mobile and no mature mobile voice.
- **Unreal** relies on binary Blueprints, its MCP is experimental, and UE6 lands mid-project.
- **Confirm with a 2-week technical spike before locking.**

## 4. Recommended AI + Blender pipeline (🔴 D-11)
- **Blender has no built-in AI.** AI comes in through MCP servers (community `mcp-for-blender`, official Blender Lab), add-ons, and imported files.
- **Different asset types need different routes:**

| Route | Used for |
|---|---|
| AI base | Organic and hero props, monster sculpt bases (paid Meshy or Tripo) |
| By hand | Modular environment kits, player bodies |
| Procedural | Geometry Nodes and bpy scripts written by Claude, for scatter and variants |
| Buy | Generic props from a style-matched pack |

- Every route ends with **Claude-written headless Blender validation** (budgets, UVs, texel density, LODs) and an automated mobile performance gate. Then you approve or reject.
- **An art bible and 3–5 golden assets come first**, because AI output doesn't stay consistent across a set.
- **Rules:**
  - paid plans only for anything that ships
  - **no Hunyuan3D output**: its licence excludes the EU, UK and South Korea
  - a provenance log for every asset
  - human finishing on every hero asset, both for copyright and to avoid backlash against AI-made art

## 5. Recommended multiplayer (🔴 D-06/07): **Photon Fusion 2.1 Shared Mode + Photon Voice 2 + Unity Gaming Services + Crashlytics**
- **A host leaving is a non-event.** The room keeps the state and a new master is chosen automatically. An unresponsive master can be replaced after about 2 s.
- No servers to operate. About $10–20/month at 1k daily players and about $320–420 at 10k.
- **Mandatory design rules:**
  - room codes include the region (e.g. `EU-K7Q9F`)
  - invite deep links
  - version gating
  - reconnect with an AI takeover and a 120 s slot hold
  - rewards granted by the backend only
- **Known tension:** the monster AI then runs on one player's phone. It is capped at ≤1 ms per frame on low-end phones, and the logic stays portable so it can move to dedicated servers later.

## 6. Recommended first vertical slice (`20_VERTICAL_SLICE.md`)
- **Saltmarsh Sanatorium**, reduced to about 10–12 rooms.
- **The Matron** as the monster, with **6 Laws** (3 per match).
- 1–5 players with an AI companion.
- First person in matches, third person in the hub.
- Valve-routing puzzle, chase, downed/revive/echo, escape, the hidden-Law reveal moment, proximity voice with occlusion.
- Tested on low and mid Android phones and a mid-range iPhone.
- **Pass criteria** include:
  - median fear ≥ 5/7 *in groups of 4*
  - ≥70% want to play again immediately
  - ≤15% say the monster cheated
  - ≥30 fps at minute 15 on low-end phones
  - ≥98% of joins succeed
  - rooms survive the host leaving 100% of the time

## 7. Biggest risks (`23_RISK_REGISTER.md`, 36 risks)
1. **Scope:** one person can't produce launch-scale content. The vertical slice (6–12 months) is the realistic near-term goal. A full launch likely needs freelancers or more time.
2. **Fear turns into comedy** with 4 players on voice. This is the slice's core test.
3. **AI-made art looks inconsistent, or players react against it.**
4. **Join reliability** (the competitor's #1 failure).
5. **Low-end performance** once phones heat up after 10–15 minutes.

**Monetisation reality:** the base-case estimate is about $56k net in year 1. That is a solo-developer income scenario, not studio funding.

## 8. Decisions requiring your approval (`24_DECISIONS_PENDING.md`)
🔴 D-05 engine · D-06 networking · D-07 voice SDK · D-09 minimum device spec · D-10 launch markets · D-11 AI 3D pipeline + tool spend · D-12 art direction · D-13 first monster · D-14 first map · D-15 monetisation · D-03 horror intensity · D-18 budget · D-20 approve Phases 1–3
🟡 D-08 camera rules · D-16 story framework · D-17 progression · D-19 asymmetric mode

## 9. Exact next step after approval
1. **Phase 1 (1 week):** lock the concept one-pager, intensity, rating target and markets.
2. **Phase 2 (2–4 weeks):** design the Laws v1 data (12 Laws, 1 body) and write the combo validator spec. **Run a no-code paper playtest of the Laws deduction** with 3–4 people.
3. **Phase 3 (2–4 weeks, RESEARCH PROTOTYPE code):** the engine and networking spike.
   - the dark corridor benchmark on 3 devices
   - a 5-phone test of Fusion vs Distributed Authority
   - measure install size
   - prove the full Claude loop: MCP → C# → command-line tests → headless APK → device logs

   **Exit criteria** confirm D-05 and D-06.
4. **In parallel:** register domains and social handles; buy the low-tier Android and iPhone test devices; trial one AI 3D tool on 10 assets.
