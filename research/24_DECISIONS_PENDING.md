# 24 — Decisions Pending

**Date:** 2026-10-06. Only decisions that genuinely need the owner are listed. **Nothing below RED will be acted on without your explicit answer.**
Fill in the "MY DECISION" line for each.

## Already decided
| ID | Decision | Result |
|---|---|---|
| D-01 | Game concept | ✅ **Hollow Laws** (2026-10-06) |
| D-02 | Horror pillars | ✅ Approved as written |
| D-04 | Team | ✅ Solo owner + Claude Code (code) + Blender/AI tools (models). **Budget amount not yet stated; see D-18** |

---

## 🔴 D-05 — Engine
| | A: Unity 6.3 LTS + URP | B: Godot 4.7 | C: Unreal 5.8 |
|---|---|---|---|
| Pros | Agent tooling backed by Unity (official MCP, CLI and Claude plugin); proven mobile multiplayer; deepest networking and voice ecosystem | Most agent-friendly text formats; MIT licence, no vendor risk | Best visuals; built-in AI perception |
| Cons | Unity's history of changing services and pricing; AI tools still beta | No volumetric fog on mobile; no mature mobile voice; young mobile 3D track record | Binary assets and Blueprints; experimental MCP; heavy builds; UE6 transition mid-project |
| Cost | Free below $200k revenue | Free | 5% above $1M |
| Risk | Medium-Low | Medium-High | High (for this team) |
| Score | **7.91** | 6.62 | 6.50 |

**Recommendation:** A, provisional, confirmed by the 2-week technical spike (`05_ENGINE_COMPARISON.md` §5).
**MY DECISION:** ______

## 🔴 D-06 — Multiplayer architecture
| | A: Photon Fusion 2.1 Shared Mode | B: Unity NGO + Distributed Authority + Vivox | C: Dedicated servers (Edgegap/GameLift) |
|---|---|---|---|
| Pros | Room survives the host leaving; no servers to run; genre-proven vendor | One vendor; cheapest at scale; free voice to 5k users | Best fairness and anti-cheat |
| Cons | Monster AI runs on a player's phone; weaker anti-cheat; vendor lock-in | Unity networking churn; owner-drop robustness unverified | 5–10× cost; you operate servers |
| Cost at 10k daily players | ~$320–420/mo | ~$230–280/mo | ~$1–2k/mo |
| Risk | Medium-Low | Medium | Medium (ops) |

**Recommendation:** A for launch, keeping the game logic portable so it can move to C later. **Confirm with the 5-phone spike** (`12_MULTIPLAYER_ARCHITECTURE.md` §6).
**MY DECISION:** ______

## 🔴 D-07 — Voice SDK
| A: Photon Voice 2 | B: Vivox | C: ODIN (4Players) |
|---|---|---|
| Each speaker plays through its own engine audio source (easy occlusion and radio effects); native echo cancellation | Free up to 5,000 concurrent voice users; mixes 3D audio server-side (custom occlusion harder) | Built-in occlusion and radio features; €49/mo per 500 users |

**Recommendation:** A (pairs with D-06 A). **MY DECISION:** ______

## 🟡 D-08 — Camera rules
- **A:** First person in matches; third person in hub, lobby and while downed/as an echo. No switching during matches.
- **B:** Free first/third-person toggle during matches.
- **C:** Third person throughout (Identity V style).

**Recommendation:** A. B undermines hiding fairness and ambush tension. C is the fallback if first-person touch controls fail in the slice.
**MY DECISION:** ______

## 🔴 D-09 — Minimum device spec / target tier
- **A:** Wide: 4 GB / iPhone 11.
- **B:** Balanced: 6 GB recommended, 4 GB best-effort / iPhone 11.
- **C:** Premium-first: 6 GB+, Snapdragon 6 Gen 3 / A15 class.

**Recommendation:** B. **MY DECISION:** ______

## 🔴 D-10 — Launch markets
- **A:** US + Europe + Japan first (iOS-heavy, high revenue per player).
- **B:** Global including India, Brazil and SE Asia (volume, low-end phones).
- **C:** A single soft-launch market first, then decide.

**Recommendation:** C for soft launch (e.g. Canada/Philippines-style test markets), then A, with B after optimisation. **MY DECISION:** ______

## 🔴 D-11 — AI 3D pipeline
- **A:** Route-based pipeline (AI base / hand / procedural / buy) with an art bible, golden assets and automated validation (`09_AI_3D_PIPELINE.md`).
- **B:** AI-first for almost everything, with minimal cleanup.
- **C:** Mostly hand-made plus marketplace, with AI only for concepts.

**Recommendation:** A. B fails on consistency, deformation and backlash risk. C is too slow for one person.
**Tool subscription (spending):** trial Tripo Pro **or** Meshy Pro for 1 month, plus Auto-Rig Pro ($50). **MY DECISION:** **No paid AI 3D tools** (owner, 2026-10-15: "dont go for paid models"). Assets are built in Blender by script to the golden standard (Days 44–45: door, bed, lantern, wall trim) from CC0 sources and own work; the Meshy/Tripo bake-off (Days 46–49) is dropped.

## 🔴 D-12 — Art direction
- **A:** Grounded Coastal Gothic Realism.
- **B:** Painterly Dread.
- **C:** Analog Film Realism.

**Recommendation:** C on A's asset rules, with B's silhouette discipline. Fallback B. **Decide finally after the one-room look test** on a low-tier phone in a bright room. **MY DECISION (direction to prototype):** **Mix of A and C** (owner, 2026-10-13, after look test 01 `reports/lookdev/`): A's grounded realism with only a light touch of C's film (subtle grain, gentle split tone, slight halation, small black lift).

## 🔴 D-13 — First monster
- **A:** *The Matron* (sanatorium; tall, slow, sudden lunge; gurney tell).
- **B:** *The Passenger* (prologue; waits facing the sea).
- **C:** *The Choir* (a group entity).

**Recommendation:** A. It fits the first map and is a single humanoid-adjacent rig (cheapest). C is technically harder. **MY DECISION:** ______

## 🔴 D-14 — First map
- **A:** Saltmarsh Sanatorium (interior, teaching map).
- **B:** Gullhaven Ferry Terminal (tide system).
- **C:** Kettle Cove & Drowned Church (semi-open).

**Recommendation:** A. It is the cheapest on mobile and simplest technically. **MY DECISION:** ______

## 🔴 D-15 — Monetization
- **A:** "Free Case, Full Licence" ($5.99 licence + direct cosmetics + paid Case Files; no ads, no gacha, no battle pass).
- **B:** Pure premium ($4.99–9.99 upfront).
- **C:** Free-to-play with cosmetics + menu-only rewarded ads + a later battle pass.

**Recommendation:** A. **MY DECISION:** ______

## 🔴 D-03 — Horror intensity / age rating
- **A:** Teen-plus dread (implied violence; target PEGI 12–16 / ESRB T / Apple 13+).
- **B:** Mature (explicit gore; PEGI 18 / M).
- **C:** Softer (PEGI 12 / 9+).

**Recommendation:** A. Research shows gore isn't what scares players, and a lower rating widens reach. **MY DECISION:** ______

## 🟡 D-16 — Story direction
Adopt the "the Laws exist because they were written down" spine, silent Warden avatars + 3–5 off-screen NPCs, and the Prologue → Ch3 outline (`14_STORY_DIRECTION.md`).
**Recommendation:** adopt as the working framework, pending a legal check of names. **MY DECISION:** ______

## 🟡 D-17 — Progression model
- **A:** Warden rank + Bestiary + cosmetics earned during cases (no power progression).
- **B:** Perk trees that grant gameplay advantages (as in The Ghost).
- **C:** Roguelite unlocks per run.

**Recommendation:** A. Perks that grant gameplay advantages split lobbies and invite pay-to-win complaints. **MY DECISION:** ______

## 🔴 D-18 — Budget envelope (information only you have)
- Monthly tool and service budget (AI 3D tool, Unity plan, voice, device farm).
- Up-front hardware: Mac, if not owned; test phones, about US$900–1,000.
- Whether freelancers (creature art, audio, QA, lawyer) are an option.

**MY ANSWER:** ______

## 🟡 D-19 — Asymmetric / player-controlled monster mode
**Recommendation:** not at launch. Possibly a later limited-time "possess the monster" event if the player population allows. **MY DECISION:** ______

## 🔴 D-20 — Approve Phase 1–3 start
After the decisions above: approve **Phase 1 (concept lock)**, **Phase 2 (paper design + tabletop test of Laws)**, and **Phase 3 (2–4 week technical spike = RESEARCH PROTOTYPE code)**.
**MY DECISION:** ______

---
## ✅ 2026-10-12: Owner delegated approval
Owner instruction (2026-10-12): *"start working on creating game and approve whats necessary and complete it only ask me where its super important."*
On that basis, every decision below is **adopted at its recommended option**, and Phases 1–3 (D-20) are approved:
D-03 teen-plus dread · D-05 Unity 6.3 LTS (provisional until the Phase 3 test build) · D-06 Photon Fusion 2.1 Shared · D-07 Photon Voice 2 · D-08 first person in matches / third person in the hub · D-09 balanced minimum spec · D-10 one soft-launch market first · D-11 route-based AI 3D pipeline · D-12 art option C (confirmed after the look test) · D-13 The Matron · D-14 Saltmarsh Sanatorium · D-15 "Free Case, Full Licence" · D-16 story framework · D-17 Warden rank + Bestiary + earned cosmetics · D-19 no asymmetric mode at launch · D-20 start Phases 1–3.

**Still needs the owner (not something Claude can approve):** D-18 budget; any purchase (phones, Apple/Google accounts, AI 3D tool subscriptions, Auto-Rig Pro); signing in to Unity, Photon, Firebase and the Apple developer account; installing Unity Hub/Xcode with an account; trademark/legal spend.

## ✅ 2026-10-12: Binding uses generic relics plus one rite per Law (owner: "fix and run on v2")
**Why:** the AI tabletop playtest of kit v1 (`reports/playtest_ai_v1/REPORT.md`) found that themed binding components named their Law, so 8 of 9 Law marks needed no deduction. The same flaw would exist in the video game.
**Decision:** binding items are generic relics that say nothing about the Laws. Each Law adds its own rite to the binding (e.g. ring the bell in the lair, say her name aloud). The binding is loud and draws the Matron; the escape is a timed collapse.
**Status:** done in the paper kit v2. The sim and data (`binding_components` in data/laws) still use themed components; change them when the game's binding is built (Phase 3+), and re-run the balance sweep then.
**Owner direction (same day):** the game must be very horror and tense; v2 adds the horror script, darkness and limited light, and a monster that can actually land hits.

## ✅ 2026-10-12: Where the fear comes from (owner direction)
Owner: "what actually tells if it's scary or not is its actual realistic graphics of horror and sudden incidents of horror."
**Meaning for the plan:** the paper kit and bot sims test rules, deduction and dominant strategies only. Fear is
tested in the Unity vertical slice (Phase 3+) with realistic lighting, audio and **sudden incidents** (scripted shocks the
director can play), measured on real players (research/20 F1, F2). The honest-monster rules still apply: a shock may
never move the Matron, show her where she is not, or fake damage.
**Follow-up:** before Phase 3, write a "scare director" spec (shock types, cooldowns, how they pair with the
Build-up/Peak/Relax pacing, and per-tier performance cost).

## ✅ 2026-10-12: Scope of sim determinism (found while bringing the sim into Unity)
**Finding:** for the same seed, Unity's Mono runtime and .NET 8 produced different matches. The first split was a clue
found one tick apart: float seconds were compared against a threshold, and Mono keeps float intermediates at a different
precision. After switching those thresholds to whole ticks, full 1,100 s matches play out with **identical events** in both
runtimes, and positions differ only in the last float bits (< 1 mm).
**Decision:** the sim is bit-exact within one runtime (replays, tests). Across runtimes the guarantee is identical events,
with floats within tolerance, enforced by `unity/Assets/Tests/EditMode/SimInUnityTests.cs`. Multiplayer stays
authority-based (Fusion Shared Mode, the master client runs the monster), never lockstep. Rule added to CLAUDE.md.
**To do on device (Day 22+):** run the same check in an IL2CPP build on the phone.

## ⏳ 2026-10-13: Phase 3 gate (D-05 engine, D-06 networking): waiting for the owner
**Report:** `reports/phase3_gate.md`.
**Claude's recommendation:**
- Keep **Unity 6.3 LTS**, and confirm it after one real Low-phone soak.
- Keep **Photon Fusion 2.1 Shared** provisional: joins and host recovery are untested until the owner provides the Photon app IDs.

**Owner decision (2026-10-13):** keep **Unity 6.3 LTS** (D-05 locked). Use **Photon Fusion 2 Shared + Photon Voice 2** (D-06/D-07 locked); the owner created the app IDs, which are stored in `config/photon.secret.json` (git-ignored). The owner will judge performance and fear with real visuals after the Blender work, not with the grey test scenes. GitHub/CI comes after that testing.

## ✅ 2026-10-13: Art tools and Blender version (owner)
- **Blender-only for now:** the look-test room, props and a stand-in monster are built procedurally in Blender (own work, no licence risk). The owner decides on a paid Meshy/Tripo plan after seeing those visuals.
- **Stay on Blender 4.2 LTS** for now; move to 5.2 later and re-run `tools/tests/test_blender_pipeline.py`.
- **Reference images:** the owner asked Claude to make them (Blender renders, own work) and offer options to choose from, instead of collecting photos.

## ✅ 2026-10-13: Front end, modes and launch maps (owner)
- **Home screen: a 3D Warden's office.** The menu is a dark room. The case board is Play, the archive drawers are Cases, and the desk lamp is Settings. The camera moves between them. A splash comes before it.
- **Modes at launch:**
  - Solo with AI Wardens
  - Play with friends (room code, 2–5 players, voice)
  - Quick match
  - Tutorial / practice case
- **Maps: one great map first.** The full Saltmarsh Sanatorium (about 12 rooms, 2 floors, lair candidates) is built to a high standard. More maps come after launch.
- Also from the owner's phone test: a modern PUBG-like HUD (always-visible joystick, opacity setting, door icon on the door), a map, an objectives list, no visible glitches, and a scarier capture. All are done in cc3f0f5.

## ✅ 2026-10-13: Realism direction, and how the Matron's model is made (owner)
- **Owner:** "ultra realistic everything": lighting, textures, every object, and the ghost.
- **Surfaces and props:** CC0 photoscans and scanned props from Poly Haven and ambientCG (tools/hl/scans.py, blender/scripts/props). No AI output; every file has a provenance line.
- **The Matron's model stays free:** the owner chose to keep improving the Blender model over buying a base model or hiring an artist. Expect a lower realism ceiling. She is staged in darkness, at arm's length, and in strobe flashes (research/30). Revisit if testers still find her fake.

## ✅ 2026-10-15: D-21 Online seats: never an AI in a person's place (owner)
- **Owner:** "never an AI take place of disconnected or left player; a left player must be marked inactive honestly; AI
  teammates only if the friends match is marked with AI teammates." Supersedes research/12 §4 rule 6 (AI takeover).
- **Away** (app in the background, or the connection dropped): the Warden is out of play at once: nobody drives it, the
  Matron cannot see, hear or target it, it counts for nothing (the lair, a revive), and what it carried drops where it
  stood. The squad panel says LOST CONNECTION or AWAY. Back within **120 s**: in play again where it left (or the entry),
  empty-handed, 5 s of grace; everyone sees "SAM is back".
- **Left** (LEAVE / leaving the case, quitting, or away past the hold): gone for good, marked LEFT, toast "SAM left the
  shift". Never replaced; cannot rejoin that case (the next case starts from the room's lobby).
- **AI fill** is a host switch in the friends lobby, **off by default** ("Friends only"); on, AI Wardens take the empty
  seats at the start only, never later. Quick match keeps AI fill (strangers, a team of four), labelled in its lobby.
  Solo and Night Shift are unchanged (AI modes by choice).
- Rules in `sim/HollowLaws.Sim/Match.Commands.cs` (tests: LeaveTests, TakeoverTests); network in NetMatchDriver (Bye,
  lobby flag; tests: SeatTests). Balance without AI: there is no player-count scaling in the director; the Matron stays
  honest (she hunts who is there). Bots-only sweeps for reference in docs/netcode.md §5b.


## ✅ 2026-10-16: D-22 No difficulty scaling by team size (owner)
Question: the Matron does not scale with the number of Wardens (bots-only win rate: 1 Warden 23%, 2 → 70%, 3 → 92%, 4 → 96%; `reports/balance_team_size.md`). **Owner decision:** "no, keep matron 1" — one Matron, the same for every team size; no player-count scaling. Small teams are meant to be harder.

## ✅ 2026-10-16: D-23 Tomorrow's Files: a second game mode (owner)
**Owner decision:** "its good, implement it" (on research/31_TOMORROWS_FILES.md and its page). Approved: the mode and its
name, Harrow Court, case 1 "The Kitchen at 2B", the implementation plan P1–P8. Hollow Laws stays unchanged as the other
mode. Voice: text + radio-style sound first (actors can replace lines later, owner's call). Build starts now (P1 sim
foundations, P2 greybox Harrow Court).

## ✅ 2026-10-17: D-24 Today is in daylight; the Deadline stays at night (owner)
After testing Today on the emulator ("still like night", "very dark"). **Owner decision:** "Afternoon, then night":
Today runs in daylight (about 15:00–18:00, sun through the windows); then a time jump; the Deadline stays that night
(23:10–23:40), dark. The death at 23:20 and Tomorrow are unchanged. People's Today schedules and any lines that name
times are re-timed to the afternoon.

## ✅ 2026-10-17: D-25 Characters stay free (owner)
Question: buy a realistic human kit (Character Creator, Asset Store humans) or keep the people free? **Owner decision:**
"No, keep it free." Improve the six people with free, licence-clean sources (CC0 scans, MakeHuman/MPFB CC0 output,
own work). Do not propose paid character kits again unless the owner raises it.
