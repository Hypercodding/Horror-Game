# 31 — Tomorrow's Files: a story mode, and Harrow Court

Status: **design for approval** (owner asked 2026-10-16: "create design document … with a floor-by-floor plan and reference
images along with detailed implementation plan … and it will also be realistic"). Nothing here replaces Hollow Laws:
this is a **second game mode** that shares the Warden, the office, the lobby, online play and every engine system.

Companion files: floor plans `docs/tomorrow/plans/*.svg`, reference renders `docs/tomorrow/refs/*.jpg`, web page
(owner's link). Decisions this doc asks for are listed in §12.

---

## 1. The mode in one paragraph

Seven years ago your sister vanished. Tonight the phone on the Warden's desk rings and it is her: "You have eleven
minutes. Find out how she died. Don't look under the bed." In the case cabinet a new drawer has appeared — **TOMORROW'S
FILES** — and in it a folder dated *tomorrow*: a murder that has not happened yet. You (alone or with 1–3 friends) walk
into tomorrow's crime scene, which something still haunts, then into **today** — the same building, alive, two hours
before the death — and change what happens. Back at the desk you hear what your change did. Every rescue answers one
question about your sister and opens a worse one: *are you preventing murders, or helping someone build the right
future?*

| | **Hollow Laws** (existing) | **Tomorrow's Files** (new) |
|---|---|---|
| Goal | Learn the entity's Laws, bind it, escape | Read a future murder, then prevent it today |
| Session | ~15 min | 25–40 min in 3 stages, saved between stages |
| Replay | Laws shuffle every case | Authored story; optional variants and later "anomaly" cases shuffle |
| Players | 1–5 (AI optional) | 2–4 co-op (solo with AI later) |
| Threat | The Matron (Law-bound) | **The Echo**: a Law-bound presence in *tomorrow* (§6). Today has no monster: the danger is people, time and your own changes |

## 2. What is shared (built once, used by both modes)

- The Warden profile, Warden Room, characters, names, uniforms (`PlayerProfile`, `WardenLooks`).
- The office (home screen): Tomorrow's Files is a **drawer in the existing case cabinet**; the desk phone, voicemail,
  and later the office door, carry the story (§8).
- Online: Photon lobby, room codes, crew panel, host hand-off, voice (the host picks the mode; the room card shows it).
- Player: hands + torch, hiding, HUD, task panel + NEXT line, clue inspection, case board (as the evidence board).
- Engine: deterministic sim (20 Hz), Laws, scare director, golden-asset pipeline, post-processing, tier budgets, motion
  capture locomotion (reused for townspeople), provenance + licence checks.

## 3. Harrow Court — the building

A 1964 municipal apartment block on a wet hill street in a northern port city. Five storeys and a roof, brick outside,
a central stair-and-lift core, a single corridor per floor, four flats per floor. Built cheap, kept proud: polished lino,
brass flat numbers, a porter who knows everyone. It is a **home**, which is why it frightens.

**Footprint:** 26 m × 15 m. Core in the middle (stair 3.2 × 6 m, cage lift 1.6 × 1.6 m shaft, dumbwaiter 0.6 × 0.6 m,
rubbish chute). Corridor 1.8 m wide, east–west. Flats 11 × 6 m (two north, two south of the corridor on each floor).
Ceiling height 2.6 m (flats), 2.8 m (lobby). Every room is real-world scale for the hands-and-torch camera.

**Why it plays differently from Saltmarsh:** vertical (5 levels + roof + basement), dense (14 enterable spaces), two
versions of every room (tomorrow/today), populated today, and the threat travels *inside the structure* (lift shaft,
dumbwaiter, chute, the void behind the bathtubs).

### 3.1 Floor by floor (plans: `docs/tomorrow/plans/`)

**Basement (B)** — `plan_B.svg`
- **Boiler room** — coke boiler, gauges, a ticking expansion tank; the warmest, loudest place (sound cover).
- **Laundry** — two mangles, washing lines, the milk-crate store (the delivery crates are kept here — case 1 clue).
- **Storage cages** — one wire cage per flat, padlocked; flat 3D's cage holds the darkroom chemicals (case 1).
- **Lift pit + motor access hatch** — where the Echo "rests" in tomorrow.
- **Bin store** — the rubbish chute ends here; a back door to the yard (exit route).

**Ground (G)** — `plan_G.svg`
- **Lobby** — porter's desk with the **CCTV monitor and tape** (case clue: arrivals with times), wall of brass mailboxes,
  notice board, terrazzo floor, the street door with a buzzer panel.
- **Porter's flat (G1)** — Mr Ade Okafor's home behind the desk; key board with every flat's spare key.
- **Residents' lounge (G2)** — a sad room with a television, card tables, a Christmas tree left up in March.
- **G3, G4** — locked (lives behind doors: a TV, a dog).

**First floor (1)** — `plan_1.svg`
- **1A** — Mrs Dorothy Rook, 81, widow, sharp ears, sees everything through her peephole; trusts nobody.
- **1B** — empty, mid-renovation: dust sheets, a bath on its side, exposed wall cavity to the shaft (hiding, shortcut).
- **1C** — the Pryces: a young couple who argue (sound cover; they can witness a sound you make).
- **1D** — locked.

**Second floor (2)** — `plan_2.svg` — **the case floor**
- **2B — the Vales' flat (victim's home)**: hall, **kitchen** (the scene), living room, bedroom, bathroom, box room.
  The kitchen's dumbwaiter hatch connects to the core. In tomorrow: police tape, the chalk outline, the kettle still
  warm, the tea service, the knife block one short.
- **2A** — Mr Leonard Hurst, retired schoolteacher, plays the piano at 22:00 every night (a clock you can hear).
- **2C** — locked. **2D** — a nurse on nights (empty until 23:10; her return is a complication).

**Third floor (3)** — `plan_3.svg`
- **3D — Dennis Harker's flat**: a freelance photographer. A **darkroom** in the bathroom (red safelight), contact
  sheets of the building's residents taken from across the street — and one of *your sister*.
- **3A, 3B, 3C** — locked lives (a baby crying in 3B is a sound clock).

**Roof (R)** — `plan_R.svg`
- Water tanks, the **lift motor room** (the Echo's second rest), washing lines, the stair head, a view over the harbour
  (realistic city backdrop built from CC0 HDRI + own modelling, as at Saltmarsh).

### 3.2 Streaming and performance (Samsung A05s at Low/Mid)
- Each level is its own Addressables scene section; the core (stair, lift) is always loaded; the player's level ±1 is
  loaded, others unloaded. Occlusion culling per flat; doors are portals. Target: **≤ 450 MB** RAM on Low, budgets of
  research/07 in minutes 10–15 (light budget: ≤ 3 realtime lights on Low — flats light with baked lighting + emissive
  fixtures; the torch and one failing fixture per scene are the realtime lights).
- Lived-in density via **instanced prop sets** (kitchens, living rooms) with per-flat dressing, LOD0–2, 1024/512 textures
  on Low.

## 4. One case, three stages (case 1: "The Kitchen at 2B")

### 4.1 Tomorrow (10–12 min) — *Thursday, 23:52, the scene*
- Arrive through the case file. The building is silent: police tape on 2B, the lift stuck between floors 1 and 2.
- **Investigate:** the body under a sheet (no gore focus; framing, posture, objects), the knife from the Vales' own block,
  a **teacup with a bitter almond smell**, **wet footprints** from the bathroom, the dumbwaiter hatch unlatched, the
  lobby CCTV tape (Martin Vale arrives 23:31 — *after* the time of death on the coroner's tag, 23:20).
- **Echoes:** Irene's last movements replay as sound and small physics (the chair scrapes back, the kettle clicks, a
  plate breaks). Following them reveals the order of events — and leads toward the Echo's route.
- **Threat:** the Echo (§6). When the team "understands too much" (3 key clues found), the street door buzzes and
  someone climbs the stairs. Leave with what you have, or stay for the motive.
- **Photograph** evidence (camera = the case board's photo slots). These photos *change* later (§4.4).

### 4.2 Today (10–15 min) — *Thursday, 15:00 → 18:00 in daylight, compressed; then a jump to 23:10 (D-24)*
- The same building, alive, in afternoon sun: TVs, the piano at 16:30, the nurse leaving at 15:20, the baby crying at
  17:15. At 18:00 the clock jumps to the night's Deadline (§4.3); the evening is not played (docs/tomorrow/sim.md).
- **People** (§7) follow schedules. You can talk (short choice lines), be noticed (Mrs Rook's peephole, the porter's
  rounds), and act (§4.3). Trust and suspicion are tracked per person.
- **What really happens (authored truth):** Dennis Harker (3D) photographs everyone in the building. Irene recognised
  your sister in his contact sheets and threatened to tell the police. At 17:39 he takes the Vales' **milk bottle** in
  the laundry crate store, poisons it with darkroom chemicals, and returns it; it waits there until Irene pulls it up at 23:12. At 23:15 Irene makes tea. At 23:20 she
  collapses; Harker comes down through the dumbwaiter hatch to retrieve the photos, she wakes, and it ends with the
  knife. Martin arrives at 23:31, finds her, touches the knife — and is convicted.

### 4.3 The deadline (5–8 min) — *23:10 → 23:40*
Plans become actions; several can combine. Each has a clear consequence (no hidden coin flips):

| Intervention | What it does | Consequence (tomorrow's news / photo) |
|---|---|---|
| Swap the milk (laundry crate store, before 23:15) | Irene isn't poisoned | She lives — but Harker still comes for the photos (unless the hatch is locked) |
| Lock the dumbwaiter hatch (2B kitchen / core) | Harker can't enter by the shaft | He comes by the stairs instead — Mrs Rook sees him |
| Keep Irene talking (dialogue, trust ≥ 2) | She doesn't drink at 23:15 | She lives; she asks how you know her name… |
| Tell the porter | He calls the police at 23:25 | Police take *Martin* (he's the obvious suspect): wrong man in the photo |
| Take Harker's contact sheets (3D darkroom) | Removes his motive | He searches the building for them — he now hunts *you* |
| Bring Martin home early | Witness in the flat | Martin is attacked instead: the photo shows **two** bodies |

Best outcome needs two actions (e.g. swap the milk + lock the hatch, or keep Irene talking + take the sheets). The
co-op split is natural: one keeps Irene talking, one does the laundry swap, one watches the stairwell/Harker.

### 4.4 Home: the consequence
Back at the desk: the evening paper on the desk changes headline; the case photo changes (the body is gone, or there are
two); a voicemail plays. **Case 1's ending (best outcome):** Irene, alive, calls the office. She noticed the photo of
your sister you carry. "Where did you get that?" … "Your sister called me yesterday. She said you'd come here pretending
to save me." Then — through the voicemail — footsteps outside *her* door, the same footsteps you heard in tomorrow.

### 4.5 Saves and length
- Saves at the end of each stage (local; cloud with Unity Gaming Services later). Online: the host's save; guests get a
  copy of the case progress for their own office.
- A stage can be resumed; a case can be replayed from Today to try other interventions (outcomes are recorded as
  "files" in the drawer).

## 5. The story arc (season 1, 5 cases)

1. **The Kitchen at 2B** (Harrow Court) — Irene Vale. Ending: your sister called Irene first.
2. **The Night Porter** (Harrow Court, different floors) — the porter's death; the tapes show *you* in the lobby.
3. **The Seafront** (Hotel Marisol, new location) — a guest in room 31; the first time your rescue causes a death.
4. **The Ferry at 02:10** (the night ferry) — your sister's last journey seven years ago.
5. **The Office** (the Warden's office) — tomorrow's file is about *you*.

Each case answers one concrete question (who is calling, why these people, what Harker photographed, where the calls
come from) and opens the next. The full story bible (truths, timelines, clue logic) is written before case 2.

## 6. The Echo — the threat in tomorrow (honest, Law-bound)

The scene of a death that has not happened yet is unstable. Something wears the building like a coat: **the Echo**.
It follows the same honest-monster rules as the Matron (CLAUDE.md rule 4): the director only nudges, never moves it or
gives it positions; windups ≥ 0.6 s; no teleporting into view.

- **Moves through the structure:** lift shaft, dumbwaiter, rubbish chute, wall cavities (1B). You *hear* it travel
  between floors (cable creaks, the hatch knock) — the core of the dread.
- **Laws** from the existing Law pool and 2 new Echo Laws, chosen per case (data in `data/laws`), e.g.:
  - *It cannot cross a threshold where a clock is ticking* (stopped clocks matter; you can wind one).
  - *It repeats the victim's last movements* (it will be in the kitchen at 23:20 tomorrow-time).
  - *It cannot see you in reflected light* (hall mirrors, the darkroom's red light).
  Learning a Law is how you stay safe long enough to collect evidence — Hollow Laws' core skill, reused.
- **The imitation scare (co-op):** once per case the Echo may wear a teammate. It can only repeat movements and phrases
  that teammate already did in the last minutes (recorded pose stream + radio lines) — fair to spot: wrong timing,
  a repeated line, no torch beam.
- Today has **no** monster. The danger is people (Harker, being noticed), time, and your changes.

## 7. The people (today)

Townspeople are new **characters** (CC0 base meshes + own work, the Warden pipeline: hair cards, uniforms → period
clothes, motion-capture locomotion, the same TeammateLocomotion controller). Each has:
- a **schedule** (sim data: places and times), **awareness** (sees/hears you; Mrs Rook's peephole, the porter's
  rounds), **trust** (−2…+3) changed by dialogue and actions;
- **dialogue**: short authored lines with 2–3 choices, no free text; voice: actors recommended (owner's call), text
  first.

| Person | Role | Hooks |
|---|---|---|
| Irene Vale (2B) | the victim | Teacher; brave, suspicious; recognised your sister in Harker's photos |
| Martin Vale (2B) | the obvious suspect | Night-shift docker; jealous; arrives 23:31 |
| Dennis Harker (3D) | the killer | Polite, helpful, photographs everyone; lies well |
| Ade Okafor (G1) | porter | Rounds at 21:30 and 23:00; CCTV; keys; calls the police if alarmed |
| Dorothy Rook (1A) | witness | Peephole; remembers faces; can be an ally (trust ≥ 2) |
| Leonard Hurst (2A) | neighbour | Piano at 22:00 (a clock); heard "a hatch" before |
| The Pryces (1C) | sound | Arguments cover noise; can be witnesses |

## 8. The office as the story's home
- **TOMORROW'S FILES** drawer in the existing case cabinet (tap the cabinet → choose drawer). Files show the case photo,
  date, status (unopened / tomorrow done / today done / outcome photo), and replays.
- **The desk phone** rings for story calls; **voicemail** replays; the **newspaper** on the desk changes per outcome.
- Later cases: the office lights flicker during calls; in case 5 the office door unlocks by itself. Used sparingly.

## 9. Multiplayer
- 2–4 players, Photon Shared Mode, master runs the whole sim (people, the Echo, timeline) — same model as Hollow Laws.
- Players split across floors and roles; the crew panel shows who is where by floor (no exact positions to the Echo).
- Choices that change the story (interventions, dialogue choices) are made by the player doing them; big branch moments
  (call the police?) use a quick crew vote (2 s window, majority, host breaks ties).
- Solo: playable from the start (all interventions reachable by one player, harder timing); AI teammates later.

## 10. Realism (the owner's bar: "ultra realistic, not a single thing fake")
- Golden-standard assets only (as the door/bed/lantern/trim): real dimensions, layered wear that tells a story,
  CC0 photoscans (Poly Haven, ambientCG) for wallpaper, carpet, lino, brick; own-work hero props.
- Lived-in dressing per flat: each home tells who lives there (Mrs Rook's doilies and pill box, the Vales' wedding
  photos and work boots, Harker's contact sheets and chemical smell — shown by stained trays and towels).
- Lighting: baked bounce + emissive fixtures, practical lamps, TV flicker, streetlight through blinds, stairwell timer
  lights (they click off mid-flight), red darkroom safelight; ACES + light film grade as the existing look.
- People: the Warden standard (real hair cards, motion capture, level shoulders) + a **face pass** before ship (skin
  detail, eyes, mouth) — the gap noted in the round-3 report.
- Sound: muffled life through walls (a TV, piano, baby, arguments), plumbing, lift motor, rain; silence when the Echo
  is near. Licensed/CC0 recordings + own synthesis, provenance logged.

## 11. Implementation plan (what I will follow)

Each phase ends with: all tests green (sim, net, tools, Unity EditMode/PlayMode), a device build on the emulator with
screenshots/video, a short report page, and the owner's review before the next phase. Agents work in parallel only on
separate files; one Unity at a time; disk guard on every build.

| Phase | Work | Done when | Est. |
|---|---|---|---|
| **P0 Approval** | This doc + plans + reference renders; owner decisions (§12) | Owner approves or edits | — |
| **P1 Sim foundations** | `data/scenarios/` schema + loader: people, schedules, timeline events, interventions, outcomes; `Stage` (Tomorrow/Today/Deadline); deterministic people agents (schedules, awareness, trust); outcome evaluator; save/load of case progress; tests with the case-1 data (every intervention path → the right outcome, deterministic) | Case 1 plays headless end to end in the sim with bots; ≥ 40 new tests | 6–8 days |
| **P2 Greybox Harrow Court** | Editor builder (`HarrowBuilder`, like SaltmarshBuilder) from `data/maps/harrow_court.yaml`: 6 levels, core, flats, doors, stairs, lift + dumbwaiter + chute as sim links; streaming sections; obstacles export; walkable in both states | Walk every floor on the emulator; both states load; perf baseline on Low | 5–7 days |
| **P3 Mode shell** | Office drawer + file UI; desk phone + voicemail + newspaper; stage flow (Tomorrow → home → Today/Deadline → home); lobby mode select; save points | Full loop with greybox and placeholder people, online with 2 players | 4–6 days |
| **P4 The Echo** | Echo Laws (data), structure movement (shaft/hatch/chute), echoes of the victim's movements, "understood too much" event, imitation scare (pose replay) | Tomorrow stage is scary and fair; Echo tests (honest rules) pass | 5–7 days |
| **P5 People** | 6 characters (Warden pipeline: CC0 base mesh, clothes, hair cards, faces), motion-capture locomotion, dialogue UI + lines, awareness/peephole/porter rounds, trust | Today stage playable with all people; dialogue paths tested | 8–12 days |
| **P6 Art: golden Harrow Court** | Kit: walls/wallpaper/lino/terrazzo trims, doors with peepholes + chains, kitchens, bathrooms, living rooms, lobby (desk, CCTV, mailboxes), lift cage, boiler room, laundry, darkroom, roof; lighting bake per state; exterior + harbour backdrop; every asset golden + provenance | Captures at 1/2.5/6 m in every room, High and Low; owner sign-off | 12–18 days |
| **P7 Story + audio** | Case 1 script, voicemails, newspaper headlines, clue documents; muffled-life soundscape, Echo sounds, piano/baby/TV clocks; voice lines (text or actors) | Case 1 complete with all outcomes and the twist ending | 4–6 days |
| **P8 Polish + perf** | A05s pass in minutes 20–40 (longer sessions), streaming tuning, thermal check, HUD for the mode, accessibility; real playtest with 2–4 people | Budgets hold on the A05s; playtest notes fixed | 5–7 days |

**Total for the mode + case 1:** about **7–9 weeks** at the current pace (P1–P8), then **2–3 weeks per further case**
(mostly writing, a location, testing). Hollow Laws keeps receiving updates throughout (shared systems improve both).

**Engineering rules (unchanged):** all story logic in `sim/` + `data/` (deterministic, no UnityEngine); Unity adapts
and presents; never hand-edit scenes/prefabs; honest-monster rules for the Echo; voice privacy; licensing + provenance
for every asset; zero per-frame allocations in gameplay; light budgets per tier.

**Risks**
| Risk | Mitigation |
|---|---|
| Writing quality (fair clues, satisfying reveal) | Story bible before P7; clue graph test in the sim (every truth reachable by ≥ 2 clues); playtests |
| Session length on phones | Stage saves; resume; each stage ≤ 15 min |
| People system scope creep | Fixed set per case; short choice dialogue; schedules as data |
| Bigger map on a budget phone | Floor streaming, baked light, instanced dressing, Low-tier textures; perf gate in P2 and P8 |
| Disk/RAM on this Mac | One build at a time, disk guard, GitHub repo (owner) to free 4 GB of history |

## 12. Decisions for the owner
1. **Approve the mode** and its name ("Tomorrow's Files" — or suggest another).
2. **Harrow Court + case 1 "The Kitchen at 2B"** as the first case (or one of the other locations).
3. **Voice:** actors for the sister's calls and key lines, or text + radio-style sound first.
4. **Order:** start P1 now, or finish the A05s two-phone test and the GitHub repo first (recommended: both are short).
