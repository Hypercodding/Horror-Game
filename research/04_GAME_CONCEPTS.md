# 04 — Original Game Concepts

**Stage:** 4 · **Date:** 2026-10-06 · **Gate:** 🔴 **RED — final concept choice requires explicit owner approval. Nothing here is being implemented.**
**Inputs:** `01_COMPETITOR_ANALYSIS.md`, `02_COMPETITIVE_GAP.md`, `03_HORROR_DESIGN.md`

All names are **working titles**. None has been trademark-searched; clearance is part of the IP stage, and at least one obvious collision ("Vigil") was already avoided.

**Shared baseline for every concept** (from Stages 1–3):
- 4 players by design, 5 allowed.
- Honest AI companions fill empty slots.
- Server-hosted rooms with invite links.
- Matches of about 15 minutes.
- Downed → revive → echo death.
- Proximity voice with pings.
- Threat cues on audio, visual and haptic channels.
- No ads during a run; cosmetic monetisation.

The concepts differ in **core fantasy, core loop and signature mechanic**.

---

## Concept A — HOLLOW LAWS *(recommended)*

| Field | Content |
|---|---|
| **High concept** | Co-op supernatural investigation. Every entity obeys hidden **Laws**. Investigate to discover which Laws this one follows, then use them to **bind it** before it takes you. |
| **Core fantasy** | "We figured out the rules of the thing in the dark — and turned them against it." Smart and scared at the same time. |
| **Setting** | **The Marrow Coast**, a fictional fog-bound coastline of dying towns, sanatoriums, ferry terminals and drowned churches. Present day, with analogue tools (tape recorders, film cameras, radios), because electronics behave strangely near entities. |
| **Story premise** | In 1979 a group of researchers tried to "catalogue" the dead of the Marrow Coast and broke something. The things they bound, the **Hollow**, have been slipping loose ever since. Players are newly recruited **Wardens** of the surviving order. Its founder has vanished, and her case notes are rewriting themselves. |
| **Player role** | Warden. Light role kits (Archivist, Medium, Mechanic, Watcher) change *how* you gather information, not your raw power. |
| **Monster role** | An AI entity built from a **Law set** drawn each match from a pool. Laws include, for example: *it only moves when no one is looking at it*; *it hunts whoever last spoke its name*; *it cannot cross salt or running water*; *it mimics the last voice it heard*; *it rearranges rooms nobody is in*; *it is blind to the light of a candle*. Each entity has a **body archetype** (the model and movement set) plus 3 Laws (2 visible through clues, 1 hidden until late). |
| **Multiplayer structure** | 1–5 players, co-op against an AI entity. Private rooms, quick play, AI companions. |
| **Core loop** | **Arrive** → **Investigate** (clues, instruments, environmental storytelling; split up to cover ground) → **Deduce** (mark suspected Laws on the shared case board; a wrong mark carries a cost) → **Prepare** (collect binding components that the Laws call for, which vary per match) → **Bind** (a finale ritual under escalating pressure; the Laws you deduced are your weapons) → **Escape or fall**. Between matches: hub, case files, story progress, cosmetics. |
| **Objectives** | Find the anchor room. Identify the Laws. Gather the binding components. Perform the binding. Optional: recover the founder's pages, which drive the story. |
| **Puzzles** | Generated from Laws and the map. Examples: route the entity across running water; arrange mirrors so it is always "observed"; decode a ritual's order from scattered records; two-room mechanisms that need separated players. A pool of puzzle "templates" is filled in per match. |
| **Investigation** | Physical evidence (marks, temperature, sound recordings, photographs) plus behavioural evidence (watching *how* it reacts). Clues **contradict** each other until cross-checked, so players have to talk. |
| **Horror system** | Pillars P1–P8. Director pacing. The entity escalates with each binding step (the DEVOUR lesson). Lone players perceive certain clues (separation pressure). Voice is noise. The radio is jammed near the entity. |
| **Signature mechanic** | **Laws.** Deduction is not the end of the match (fixing Phasmophobia's anticlimax); it is your survival toolkit. "It can't see us while we hold the candles — go!" |
| **Replayability** | Body archetypes × Law combinations × map variants × director events. With 8 bodies and 24 Laws you already get thousands of distinct encounters, and a hidden third Law keeps veterans guessing. Weekly "Anomalous Cases" fix a rare combination for everyone. |
| **Progression** | Warden rank unlocks harder case tiers and Law pools. Earned cosmetics are found during cases (the R.E.P.O. lesson). A **Bestiary** fills as Laws are confirmed. Story chapters unlock per season. |
| **Monetisation potential** | F2P cosmetics (outfits, lanterns, tape-recorder skins, hub decoration), a season pass, a possible premium "Founder's Edition". **No power sold**: Laws are knowledge, not purchasable. |
| **Content expansion** | A new Law is mostly **data plus a behaviour module**. A new body is a model plus an animation set. A new map is the expensive part. This structure makes an **8-week cadence affordable**: alternate drops of (new body + 2 Laws) and (new map). |
| **Technical complexity** | Medium. A rule-driven AI on a shared behaviour core, deterministic Law checks on the server, puzzle templates. The trickiest parts are "rearranges rooms" and "only moves when unseen" (server-side visibility checks for 4–5 players). |
| **Mobile feasibility** | High. Fear comes from decisions and information. Moderately sized indoor maps suit occlusion culling. No twitch aiming. |
| **Biggest risks** | (1) Deduction may feel like homework on a phone; it needs a tactile case-board UI. (2) Law combinations can produce unfair or unwinnable mixes; they need validation rules and playtesting. (3) The "rules horror" trend may be crowded by launch. (4) Teaching Laws without wikis requires very good onboarding. |
| **Why it's different** | Phasmophobia makes you *identify*. DEVOUR makes you *collect*. The Ghost makes you *escape*. Hollow Laws makes you **understand, then exploit**, so the finale is different every match. The concept can also absorb the best mechanics of the other concepts as individual Laws (voice mimicry from B, anomaly-spotting from C, shifting rooms from E, hidden possession from F). |

---

## Concept B — DEAD FREQUENCY

| Field | Content |
|---|---|
| **High concept** | A rescue crew in a town swallowed by **the Static**, where an entity hunts by sound and **imitates your teammates' voices** over the radio. |
| **Core fantasy** | "Is that really you?" Paranoia over comms. |
| **Setting** | A mountain mining town cut off by a broadcast that never stopped, in 1987. |
| **Story premise** | A numbers station began transmitting from the mine. Everyone who listened went silent. Your search-and-rescue team goes in to find survivors and the source. |
| **Player role** | Rescue crew; radio operator, medic, climber, engineer. |
| **Monster role** | An AI "Listener" that navigates by sound and impersonates voices (synthesised lines, or *optionally* captured snippets of players' voices). |
| **Multiplayer structure** | 2–5 co-op, plus an optional mode where one player is secretly "tuned" (traitor). |
| **Core loop** | Triangulate survivor signals → navigate sound-dark zones → escort survivors → find and shut down transmitters → escape. |
| **Objectives / puzzles** | Frequency tuning, triangulation, signal-routing puzzles, codes passed between separated players. |
| **Investigation** | Light; mostly navigation and signal reading. |
| **Horror system** | Sound is life and death; radio trust; silence zones. |
| **Signature mechanic** | **Voice mimicry over the radio**, plus monsters that hunt by noise. |
| **Replayability** | Medium. Survivor and transmitter placement is randomised; the mimicry novelty wears off. |
| **Progression / monetisation** | Crew ranks, radio and outfit cosmetics. |
| **Content expansion** | New towns and listener variants. Moderate cost. |
| **Technical complexity** | **High.** Real voice capture and synthesis creates privacy, consent and age-rating exposure (COPPA/GDPR-K), voice cloning carries legal and platform-policy risk, and latency is a problem. Synthetic-only mimicry is safer but less impressive. |
| **Mobile feasibility** | Medium-Low. Relies on mic and headphones, which mobile data says many players don't use (FACT: TapResearch; conflicting Unity/Harris data). |
| **Biggest risks** | MIMESIS (2025) already did this, and **retention was poor** (8K peak → ~370 average) despite 2M sales. Privacy and legal exposure. Unplayable with no mic. |
| **Why it's different** | It isn't different enough. Its best mechanic works better as **one Law** inside Concept A. |

---

## Concept C — NIGHT PROTOCOL

| Field | Content |
|---|---|
| **High concept** | Your crew works the night shift at a remote facility (a ferry, a sleep clinic, a motorway service station) and must follow a **protocol** as anomalies appear, while one "colleague" may not be who they seem. |
| **Core fantasy** | "Something is wrong with this place, and we have to keep working." |
| **Setting** | An overnight car ferry crossing a sea that shouldn't be this wide. |
| **Story premise** | The crossing takes six hours. It has been taking six hours for forty years. |
| **Player role** | Crew members with jobs: bridge, engine, galley, security. |
| **Monster role** | Anomalies plus a doppelganger entity; AI by default. |
| **Multiplayer structure** | 1–5 co-op; optional hidden-impostor mode. |
| **Core loop** | Do your shift tasks → spot anomalies against the "normal" baseline → apply the matching protocol → survive until dawn (or until the ship reaches the port that doesn't exist). |
| **Objectives / puzzles** | Spot-the-difference anomalies, protocol lookups, task coordination. |
| **Investigation** | Light (observation rather than deduction). |
| **Horror system** | Slow-burn wrongness; the mundane turning uncanny. Strong fit with the "uncanny over gory" pillar. |
| **Signature mechanic** | **Anomaly protocol** (the Exit 8 / Shift At Midnight lineage). |
| **Replayability** | Medium-Low. Anomaly pools get memorised (The Ghost's Apartments mode shows reviewers already find it unfair). |
| **Progression / monetisation** | Shifts, ranks, uniform cosmetics. |
| **Content expansion** | Cheap: new anomalies are mostly art swaps. Novelty fades fast. |
| **Technical complexity** | Low-Medium. |
| **Mobile feasibility** | High. Fixed location, low performance cost. |
| **Biggest risks** | A crowded trend: The Exit 8 imitators, Shift At Midnight, and **The Ghost already ships this mode**. Shallow long-term replay. Weak chase and monster fantasy. |
| **Why it's different** | Tone and setting, not structure. Better used as one **Law/map type** inside A. |

---

## Concept D — THE UNDERSTAIR

| Field | Content |
|---|---|
| **High concept** | A roguelite descent. The crew goes down an **endless stairwell beneath a condemned tenement**, floor by floor, recovering relics. Each floor is assembled from authored rooms, and the thing climbing up toward you gets closer every floor. |
| **Core fantasy** | "One more floor." Greed against fear. |
| **Setting** | The Calder Tenement, a 1950s housing block whose basement stairs go down forever. |
| **Story premise** | Residents have been "moving downstairs" for decades. You are hired to find out where they went, and to bring back what they took. |
| **Player role** | Salvagers. Gear and upgrades are bought between descents. |
| **Monster role** | One persistent ascending entity, plus floor-specific threats. |
| **Multiplayer structure** | 1–5 co-op. |
| **Core loop** | Descend → loot rooms → choose: extract now (bank the relics) or go deeper (bigger rewards, worse floors) → the entity's ascent timer forces the choice → extract or wipe. |
| **Objectives / puzzles** | Floor puzzles (locks, power, routing); extraction logistics. |
| **Investigation** | Light (lore scraps). |
| **Horror system** | Escalating depth, scarce light, a persistent stalker. |
| **Signature mechanic** | **Push-your-luck depth** combined with an ascending stalker. |
| **Replayability** | High (roguelite structure, modular floors). |
| **Progression / monetisation** | Strong: meta-upgrades, cosmetics, seasonal "depth records". |
| **Content expansion** | New room sets, floor themes and stalkers. Moderate cost. |
| **Technical complexity** | Medium-High. Procedural floor assembly, streaming, navmesh generation and physics loot sync (R.E.P.O.'s "primary challenge") are all harder on mobile. |
| **Mobile feasibility** | Medium. Streaming many floor chunks and building navmesh at runtime is costly on low-end Android. |
| **Biggest risks** | **Drifts into the friendslop loop** (Lethal Company, R.E.P.O.): looting replaces fear, and the genre loses most of its players after a spike. Weak story. |
| **Why it's different** | The setting and the vertical stalker. The structure is a known quantity. |

---

## Concept E — ASHGROVE HOUSE

| Field | Content |
|---|---|
| **High concept** | One vast, **living house** is the whole game and the main antagonist. Its rooms rearrange whenever nobody is watching. A story campaign unfolds as the crew returns night after night and the house adapts to them. |
| **Core fantasy** | "The house is learning us." |
| **Setting** | Ashgrove, an Edwardian estate grown far larger inside than out. |
| **Story premise** | A family vanished in 1912 and the house kept growing. Each chapter opens a new wing and a new resident horror. |
| **Player role** | Heirs and claimants, each tied to the family's history. |
| **Monster role** | The House (map manipulation) plus one embodied resident per chapter. |
| **Multiplayer structure** | 1–5 co-op, chapter-based. |
| **Core loop** | Enter → navigate a shifting layout (call out landmarks, leave markers) → recover heirlooms and memories → survive the resident → reach the night's exit. |
| **Objectives / puzzles** | Spatial puzzles that exploit the shifting itself (watch a door to keep it in place), family-history puzzles. |
| **Investigation** | Strong narrative investigation. |
| **Horror system** | Disorientation, separation (the house splits you up), betrayal of familiar spaces. |
| **Signature mechanic** | **Unobserved rooms rearrange.** |
| **Replayability** | Medium-High while the shifting stays fresh; risks disorientation fatigue. |
| **Progression / monetisation** | Chapter-based, which suits a premium episodic model or chapter-unlock monetisation. |
| **Content expansion** | New wings and residents. High art cost per wing. |
| **Technical complexity** | **High.** Networked room re-arrangement with consistent observation checks for every player, navmesh rebuilds, AI pathing across changing layouts, and occlusion culling all have to work together. |
| **Mobile feasibility** | Medium. Runtime layout changes complicate baked lighting and occlusion, two of the cheapest mobile performance tools. |
| **Biggest risks** | Disorientation becomes frustration on a small screen. Technical risk. A single setting limits variety. |
| **Why it's different** | Strong and original, but its signature mechanic fits as **one Law/map variant** inside A at far lower risk. |

---

## Concept F — THE HOLLOWED (possession social deduction)

| Field | Content |
|---|---|
| **High concept** | Co-op exorcists, but **one of you has been quietly possessed**, and the possessed player works for the entity while pretending to help. |
| **Core fantasy** | Trust nobody, including the friend on voice. |
| **Setting** | A remote monastery-turned-retreat in the mountains. |
| **Story premise** | Pilgrims come here to have things cast out of them. Lately the things have been staying. |
| **Player role** | Exorcist team; one secret Hollowed. |
| **Monster role** | AI entity, plus a player-saboteur. |
| **Multiplayer structure** | 4–6 required for deduction to work. |
| **Core loop** | Perform rites, gather relics, watch each other, accuse, exorcise the right person or the entity wins. |
| **Signature mechanic** | **Hidden possession.** |
| **Replayability** | High socially (Among Us lineage), but only with full lobbies of humans. |
| **Monetisation** | Cosmetics; works well on Twitch and YouTube. |
| **Technical complexity** | Medium. |
| **Mobile feasibility** | Medium-High technically, but **needs 4–6 humans plus voice**, which is weak for solo and small parties, and a public-lobby population (the asymmetric-population problem from Stage 1). |
| **Biggest risks** | Becomes a social game, not a horror game. Toxic accusations in public lobbies. Can't be played solo. Mimicry and Project Winter already occupy this space. |
| **Why it's different** | It isn't, as a whole game. It works well as a **limited-time mode or mutator** in A. |

---

## Ranking

Weights reflect what the research says decides success or failure. Scores run 1–5; the weighted total is out of 5.00.

| Criterion (weight) | A Hollow Laws | B Dead Frequency | C Night Protocol | D Understair | E Ashgrove | F Hollowed |
|---|---|---|---|---|---|---|
| Fear survives 4–5 players (15%) | 4 | 4 | 3 | 2 | 4 | 2 |
| Replayability without huge content cost (15%) | 5 | 2 | 2 | 4 | 3 | 4 |
| Differentiation vs The Ghost / DEVOUR / Phasmophobia (15%) | 5 | 2 | 2 | 3 | 4 | 2 |
| Mobile feasibility, performance and touch (15%) | 4 | 2 | 5 | 3 | 2 | 4 |
| Solo/duo viability (10%) | 4 | 3 | 4 | 4 | 4 | 1 |
| Affordable 8-week content cadence (10%) | 5 | 3 | 4 | 4 | 2 | 4 |
| Technical / legal risk, inverted (10%) | 3 | 1 | 5 | 3 | 2 | 4 |
| Story and franchise potential (5%) | 5 | 3 | 3 | 2 | 5 | 2 |
| Monetisation fit, cosmetic F2P (5%) | 4 | 3 | 3 | 4 | 3 | 4 |
| **Weighted total** | **4.35** | **2.50** | **3.40** | **3.20** | **3.15** | **3.00** |

How the weighted total is computed: each score is multiplied by its weight, and the products are summed (e.g. A = 0.15·(4+5+5+4) + 0.10·(4+5+3) + 0.05·(5+4) = 2.70 + 1.20 + 0.45 = 4.35). **These scores are reasoned judgements, not measurements.** Their purpose is to make the reasoning visible and open to challenge. Sensitivity check: if the weight on "technical/legal risk" is raised (and the other weights are scaled down proportionally), C only overtakes A once that weight passes about 39%. A also stays ahead of E unless story is weighted far more heavily than any live-service plan would justify.

**Ranking: A (4.35) > C (3.40) > D (3.20) ≈ E (3.15) > F (3.00) > B (2.50).**

## Recommendation (🔴 requires your approval)

**Concept A — HOLLOW LAWS**, with the best mechanics from the other concepts kept as *content* rather than *pillars*:
- B's voice mimicry → a Law ("It speaks with the last voice it heard"), synthetic voice only.
- C's anomaly-spotting → a Law ("It hides among the ordinary").
- E's shifting rooms → a Law ("It rearranges what is unobserved"), limited to specific map wings.
- F's possession → a later limited-time mode.
- D's push-your-luck → an optional "stay longer for founder's pages" risk/reward in each case.

**Why:**
- It has the strongest answer to the three biggest gaps found in Stages 1–2: sameness, the anticlimactic finale, and content cadence.
- It fits mobile constraints (decisions rather than dexterity; contained maps).
- Its content model (Laws are data) is the most affordable route to an 8-week cadence.

**What would change this recommendation:**
- If the team is very small (1–3 people) and the priority is shipping fast, **C** is the lower-risk entry point, with A as the sequel.
- If you want a premium story game more than a live service, **E** is the stronger narrative fit.

## Alternatives on how to decide
1. Approve A as recommended.
2. Approve A, but change specific elements (setting, tone, roles, intensity).
3. Choose a different concept.
4. Ask for 2–3 concepts to be developed further before deciding (adds time; a paper prototype or playtest of the Laws idea can be done without code).
