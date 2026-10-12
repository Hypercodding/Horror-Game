# 02 — Competitive Gap Analysis

**Stage:** 2 · **Date:** 2026-10-06 · **Gate:** 🟢 GREEN (analysis); the differentiator choice becomes 🔴 RED inside the concept decision
**Inputs:** `01_COMPETITOR_ANALYSIS.md`, `raw/stage1_*.md`, `raw/stage3_horror_design.md`
(The brief called this file `COMPETITIVE_GAP_ANALYSIS.md`; it is named `02_COMPETITIVE_GAP.md` to match the final package list.)

---

## A. Ten things competitors do well (FACT-based)

| # | Strength | Who | Lesson for us |
|---|---|---|---|
| 1 | **Deduction as the core loop.** Identify the monster from evidence; there are about 30 types, so runs differ | Phasmophobia | Variety in *what* you face beats variety in *where* you are |
| 2 | **Proximity voice with occlusion**, plus a long-range radio as a separate channel | Phasmophobia (Vivox), Lethal Company, R.E.P.O. | Distance should mean silence |
| 3 | **Voice and noise as the monster's input.** A loud mic during a hunt attracts the ghost | Phasmophobia, In Silence, Pacify, Escape the Backrooms | Talking is a risk; this turns laughter back into tension |
| 4 | **Escalation tied to progress.** Each ritual item makes the monster faster and angrier | DEVOUR, Ghost Exorcism Inc. | Matches should rise toward a climax, not stay flat |
| 5 | **Audio signature that warns of the threat** (terror-radius heartbeat with distance-banded music layers) | Dead by Daylight | Readable dread; the mobile port added visual versions of the cues |
| 6 | **Earned cosmetics found during runs** | R.E.P.O. | Progression can feel generous without pay-to-win |
| 7 | **Seasonal live ops with named villains** | Outlast Trials, Dead by Daylight | Content cadence is the retention engine |
| 8 | **Mobile polish infrastructure**: separate graphics and frame-rate settings, HUD editor, resource packs, gyroscope | PUBG Mobile | The baseline that mobile players expect |
| 9 | **Consistent monster rules that feel fair** ("doesn't teleport", hears noise) | Granny | Fairness creates fear; cheating creates rage |
| 10 | **Tiny install and long-tail support** (226 MB, weekly updates for 13 years) | Eyes | Small install and steady care beat spectacle for longevity |

## B. Ten common weaknesses (FACT-based)

| # | Weakness | Evidence |
|---|---|---|
| 1 | **Can't reliably play with friends.** Rooms fail, the host leaving kills the room, region and version mismatches | The Ghost, Specimen Zero, Backrooms Co., Forewarned; disconnects are the #1 negative theme on PC |
| 2 | **Ads during gameplay** that break tension or disconnect the room | The Ghost, Horrorfield, Ice Scream, Death Park, Mimicry, Boiled One |
| 3 | **Content droughts** of 6–10 months, or outright abandonment | Lethal Company, The Ghost 2026, In Silence, Forewarned, Content Warning |
| 4 | **Solo play doesn't work**, or bots are hidden as humans | Every PC co-op game; Horrorfield |
| 5 | **Boredom after death.** Long spectating; Escape the Backrooms cuts dead players from voice | R.E.P.O., Cursed House, Escape the Backrooms |
| 6 | **AI that feels omniscient and instant deaths with no counterplay** | Labyrinthine Miner, DEVOUR Slaughterhouse, Lethal Company |
| 7 | **No onboarding** | The Ghost, DEVOUR, Lethal Company, Escape the Backrooms |
| 8 | **Same objective template on every map**, so once memorised, fear is gone | DEVOUR (10 items everywhere), Phasmophobia tells, Escape the Backrooms "copy-pasted" levels |
| 9 | **Update regressions and stability debt** | Phasmophobia (May 2026), PUBG Mobile 4.6, Ghost Exorcism Inc. |
| 10 | **Weak finales.** Phasmophobia's "identify, then walk out" ending is an anticlimax; lobby comedy dissolves fear by the late game | Phasmophobia, the friendslop genre |

## C. Ten underserved player needs (INFERENCE from the complaints above)

1. **"I want to play with my 2–4 friends right now, on phones, with no setup."** No serious mobile title delivers this reliably.
2. **"I want it to be scary even with 4 friends on voice."** Every co-op game drifts into comedy as player count rises.
3. **"I want to play when my friends aren't online"** without being matched with bots pretending to be humans.
4. **"When I die I still want to matter."**
5. **"I want a session that fits a 15-minute window"** (the mobile multiplayer median is about 10 minutes; DEVOUR runs up to an hour).
6. **"I want a story that actually goes somewhere."** Co-op horror games are mostly loops with lore scraps; Labyrinthine and Outlast are partial exceptions.
7. **"I want the monster to feel smart, not psychic."**
8. **"I want to play with sound off sometimes, or with no mic, and still not be useless."**
9. **"I don't want my progress or purchases to vanish."** (DBD Mobile, Identity V, Horrorfield.)
10. **"I want fair monetisation: no pay-to-win perks, no ads during a run, no gacha traps."**

## D. Ten opportunities for differentiation (concrete)

| # | Differentiator | Why it is concrete, not generic |
|---|---|---|
| 1 | **Monster identity is a mystery each match, solved through investigation, then *used* in a finale** (bind, banish, trap or escape using what you deduced) | Fixes Phasmophobia's anticlimax and DEVOUR's sameness at once. Deduction becomes the means of survival, not paperwork |
| 2 | **Fear that holds up as player count rises**: separation-forcing objectives, plus a monster that punishes noise, plus "lost signal" voice degradation that scales with distance and the monster's influence | A direct design answer to the friendslop drift (four separate pillars from Stage 3) |
| 3 | **The dead become echoes**: a ghost-side role with limited, meaningful actions (whisper a clue, flicker a light, briefly sense the monster), and it keeps voice with the living through a degraded channel | Solves dead-player boredom, which every competitor shares |
| 4 | **"Party-proof" networking**: invite deep links, server-hosted rooms (no host to lose), reconnect into the match after a phone call | The #1 mobile complaint, turned into a selling point |
| 5 | **Honest AI companions** for 1–3 player parties: labelled, competent at support tasks, responsive to pings | Solo and duo viability without the Horrorfield-style deceit |
| 6 | **Touch-native fear**: tension comes from decisions (split or group, hide or run, speak or stay silent), not twitch aim; haptic heartbeat; tap-anywhere quick-time events | DBD Mobile failed on touch precision; haptics are an advantage only mobile has |
| 7 | **15-minute "case" structure, with an authored season-long story** built from short sessions that each reveal a piece | Matches mobile session data, and adds the narrative competitors lack |
| 8 | **Voice as a mechanic with a no-mic path**: speaking draws the monster; incantations work by voice *or* by gesture or button; pings and auto-callouts for mic-less players | Phasmophobia proved voice works as a mechanic; mobile needs the fallback; Demonologist proved silent failure ruins it |
| 9 | **A cosmetic-only, ad-free-run promise, published as a player charter** (including human-made art and voices) | Trust is the weakest point in mobile horror right now (Identity V boycott, ad backlash) |
| 10 | **Content built for an 8-week cadence from day one**: a modular monster "ruleset" system, so a new monster is mostly data plus a model, not new code | Every competitor's decline started when content slowed; this makes cadence something you can afford |

## E. "If this game launched today, why would a player choose it over The Ghost, DEVOUR or Phasmophobia?"

Concrete answers, each tied to a specific failure of a named competitor:

1. **Versus The Ghost:**
   - Your friend's invite link actually puts you in the same room, first time, and the match survives the host's phone dying.
   - No ad ever interrupts a match.
   - A new case or monster arrives on a published 8-week schedule, not after a 6-month silence.
   - Objectives are taught in-game, not on YouTube.
2. **Versus DEVOUR:**
   - It runs natively on your phone; DEVOUR is PC-only, with GeForce NOW as the only way to play it on a phone.
   - Matches run 15 minutes, not up to an hour.
   - Each match has a *different* monster ruleset to deduce, not the same 10-item ritual.
   - A tutorial case exists.
3. **Versus Phasmophobia:**
   - It is on mobile; Phasmophobia has no mobile version and only targets Switch 2 in H2 2027.
   - Identifying the monster is the *midpoint*, not the ending: what you deduced decides how you survive the finale.
   - It is stable, with a beta branch before every update so regressions are caught.
   - Dead players stay in the game as echoes rather than sitting silent.
4. **Versus all three:**
   - It stays scary with 4–5 people on voice, because the game deliberately splits you up and listens to you.
   - It works with 1–3 humans thanks to honest AI companions.

**Critical caveat (INFERENCE):** None of these is a moat on its own. Points 1–3 are **execution promises**, which a competitor can copy within a year (The Ghost could fix its networking). The *design* differentiators are #1 (deduce, then use), #2 (fear that holds up at higher player counts) and #3 (echo death). They are harder to copy because they shape the whole game. They are also **unproven**: the vertical slice must test them. If playtests show that a 4-player lobby still turns into pure comedy, differentiator #2 fails, and the positioning has to shift toward "horror-comedy, done well".

## F. Assumptions in the original brief that this research challenges

| Brief assumption | Challenge | Evidence |
|---|---|---|
| "PUBG Mobile-quality graphics" | PUBG Mobile is Tencent's LightSpeed + Quantum studios with a $9B+ revenue history, tuned across 22K devices. **Matching its polish is a team-size question, not a tool question.** Matching its *settings depth and responsiveness* is achievable; matching its asset volume and device coverage is not, for a small team. | PUBG GDC 2023; Wikipedia revenue |
| "Realistic humans" | Realistic human faces are the most expensive and riskiest asset class (uncanny valley, facial rigs, mobile shader cost). Research suggests *uncanny wrongness* frightens more cheaply than fidelity does. Recommend "grounded, stylised-real" humans and putting the fidelity budget into lighting and atmosphere. | Tinwell uncanny studies; Demonologist hardware wall |
| "FPS and TPS, switchable" | Third person lets players see around corners, which kills ambush tension and stealth fairness. First person is scarier but harder on touch and causes motion sickness for some players. Recommend **first person during exploration and threat**, third person in hubs and lobbies (and possibly while downed or as an echo). This is a 🔴/🟡 decision for later. | DBD uses third-person survivors and a first-person killer; Identity V is all third person for touch readability |
| "4–5 players" | More players makes horror funnier. 4 is the genre norm; 5 adds matchmaking and server cost and dilutes fear. Recommend **designing for 4, allowing 5** (Shift At Midnight players revolted when it was capped at 3, so don't go below 4). | Stage 3 social-fear research; Shift At Midnight |
| "Full horror" + mobile mass market | The biggest mobile horror audiences skew young. A Mature rating narrows reach and ad/UA options. Intensity level is a 🔴 decision. | Sensor Tower chart composition |
| Asymmetric / player-monster | Not at launch. Possibly later as an optional "possess the monster" event mode. | `raw/stage1_asymmetric.md` |
