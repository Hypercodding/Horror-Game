# Stage — Story, Art Direction and Audio Research (Evidence Base)

**Project:** HOLLOW LAWS (approved concept D-01). Mobile (Android/iOS), 1–5 player online co-op, first-person supernatural horror, ~15-minute "cases".
**Date:** 2026-10-06
**Type:** RESEARCH ONLY. These are high-level frameworks. No final story, script, art or audio assets are proposed here. Every name in this file is a **[placeholder]**.
**Gates:** Story framework 🟡 YELLOW · Art direction choice 🔴 RED (owner) · Audio pillars 🟡 YELLOW · Middleware/engine choices 🔴 RED (tied to D-05 Engine)

**How to read the labels**
- **FACT** means backed by a source opened this session, or by an earlier research pass in `raw/`. URLs are in brackets and in the Source List (§D).
- **INFERENCE** means my reasoning from the evidence. It can be wrong.
- **Evidence insufficient** means I looked and could not verify.

**Method and source-quality notes (please read)**
- This session's web-search quota ran out at the start. Everything below comes from **direct page fetches** (WebFetch or curl) of known URLs, plus facts already cited in `raw/stage3_horror_design.md` and `raw/stage1_mobile.md`.
- A WebFetch passes each page through a summariser. For a few JavaScript-rendered pages (Apple Core Haptics, Apple PHASE), the page body did not render and the summary may have been filled in from general knowledge. Those claims are marked **"FACT (page did not fully render — verify)"**.
- Pages that were blocked or failed: the Audiokinetic (Wwise) pricing page (403), the Arm Mali Best Practices guide (JS shell only), the Photon Voice and EOS Voice docs, Fortnite news (403), the Dead by Daylight fandom wiki (402), TV Tropes (403) and Know Your Meme (connection reset). Claims that depend on them are marked **Evidence insufficient**.
- FMOD pricing comes from the text inside FMOD's own site bundle (`fmod.com/bundle.js`, which renders `fmod.com/licensing`), retrieved 2026-10-06.

---

## 0. Executive Summary

1. **Rules-based supernatural fiction has proven commercial pull right now.** *Control* (built on SCP-style "objects with strange rules") had sold 6M+ units by March 2026. *The Exit 8* (a single rule: anomaly → turn back) passed 2M downloads, is on iOS/Android, and got a film that grossed ~$27M. Rules horror (规则怪谈) became a Chinese internet phenomenon in November 2021. **FACT** [Wikipedia: Control; The Exit 8; zh.wikipedia 规则怪谈]. **INFERENCE:** Hollow Laws is on-trend. The flip side is that the space is getting crowded, so originality has to come from the *setting, tone and the reason the Laws exist*, not from "rules" alone.
2. **Live co-op horror games mostly under-deliver on story.** That leaves a gap. Phasmophobia sold ~22M units with almost no narrative, and its 1.0 promise is "significant story and world-building content" with no date. DBD puts lore in challenge-unlocked Tomes. Outlast Trials tells its story through seasons. Destiny 1 hid story in out-of-game Grimoire cards and was criticised, so Destiny 2 moved story in-game. **FACT** [Escapist; Wikipedia DBD; Wikipedia Outlast Trials; Destinypedia]. **INFERENCE:** The lesson is to deliver story **inside the match and the hub, in 30–90 second units**, never only in menus or external sites.
3. **The biggest resemblance risks are Alan Wake, Control and SCP, not Phasmophobia.** Founder notes that "rewrite themselves" sit close to Alan Wake's manuscript pages, which "describe scenes that have yet to occur". A deduction "case board" sits close to Alan Wake 2's Mind Place pin board. A secret order binding rule-bound entities sits close to Control's FBC and SCP's containment format, and SCP is CC BY-SA 3.0 share-alike. **FACT** for the source mechanics [Wikipedia Alan Wake; Alan Wake 2; Control; SCP licensing guide]. §A.12 lists mitigations.
4. **An original spine for the story.** The Laws exist *because they were written*. The 1979 "Catalogue" bound the dead of the Marrow Coast to their descriptions. When it broke, the entities kept only fragments of their entries, which is why each one obeys 2 known Laws plus 1 hidden Law. Players re-bind entities by *re-writing* them, so every binding adds to a catalogue that is still alive. That explains the self-rewriting founder notes as *retrospective corrections*, not prophecy, which separates them from Alan Wake. **INFERENCE/proposal.**
5. **Mobile art: "atmosphere from fog, value and a hero light" is realistic. "Pitch-black realism" is not.** Godot's volumetric fog runs only on Forward+, not on its Mobile or Compatibility renderers. Unreal says overdraw "can double" GPU time and lists mobile budgets of ≤700 draw calls and ≤500k triangles per view. Unity URP recommends per-vertex or disabled additional lights, reduced MSAA, and turning off depth and opaque textures. **FACT** [Godot docs; UE mobile guidelines; Unity URP docs]. Silent Hill 2's fog began as a fix for a PS2 draw-distance limit. **FACT** [Wikipedia SH2]. **INFERENCE:** Height fog, fake volumetric cards (kept within the overdraw budget), baked GI and one realtime shadowed flashlight fit the mobile budget and the "no pitch-black" pillar.
6. **Three art-direction options for the owner's 🔴 decision:** **(A) Grounded Coastal Gothic realism**, **(B) Painterly Dread** (stylised realism) and **(C) Analog Film Realism**. My lean is **C built on A's asset rules**, with B as the low-cost fallback. The final call is the owner's (§B.10).
7. **Audio has to survive sound-off play.** TapResearch (2022) reports >91% of mobile gamers play with sound off, and Appington (2013) found only 3% used headphones. **FACT (conflicting, old)** [TapResearch; TouchArcade]. Android's haptics guidance says "less is more" and "given the choice of buzzy haptics or no haptics… choose no haptics". **FACT** [Android haptics principles]. Every threat cue needs audio, visual and haptic channels, and haptics must be tiered by device.
8. **Middleware cost:** FMOD is free for developers with <$200k revenue per year and a budget under $600k, and $2,000 per title above the revenue threshold. **FACT** [fmod.com/licensing]. Steam Audio is Apache-2.0, supports Android and iOS, and integrates with Unity, Unreal, FMOD and Wwise. **FACT** [GitHub]. Google Resonance Audio was archived in Nov 2023. **FACT** [GitHub]. Unity ships no production HRTF spatializer. **FACT** [Unity docs]. Wwise's 2026 pricing could not be retrieved: **Evidence insufficient**.
9. **Eight audio pillars are proposed** (§C.12). In short: *every threat has an omen, silence is a cue, the monster hears what you say, voices are part of the soundscape, three channels for every threat, the sea never stops, analogue tools have analogue sound, and mobile memory and loudness are respected.*

---

# PART A — STORY

## A.1 Evidence: how successful supernatural horror tells stories

### A.1.1 Rules-based supernatural fiction
- **FACT — Control (Remedy, 2019).** The Federal Bureau of Control investigates the supernatural from the Oldest House. Objects of Power are "mundane objects imbued with extradimensional energies". Lore arrives through "hidden documents, audio recordings, full-motion video (FMV) and television shows". Sam Lake said the live-action FBC videos were "slightly crude, clumsy, amateurish by design". Jesse talks to the dead former Director through the Hotline. "The gathered writings of the fictional SCP Foundation website were a major influence on Control." Director Mikael Kasurinen emphasised "the conflict of collision of strange and mundane". The game won Best Art Direction at TGA 2019 and sold over 6M units by March 2026. Critics found the main story's ending "abrupt". [Wikipedia: Control]
- **FACT — SCP Foundation.** Entries are "mock confidential scientific reports", with numbered IDs, containment classes, a "scientific tone" and "black redaction bars and 'data expunged' markings". The wiki holds over 10,400 objects (July 2026). It is licensed CC BY-SA 3.0. [Wikipedia: SCP Foundation]
- **FACT — SCP licensing guide.** "You MUST release your work under CC-BY-SA 3.0." Attribution must name the work and author and link the source. "The idea of the SCP Foundation… has been released under Creative Commons and cannot be un-released." SCP-173's former image is excluded, and commercial use of it "may result in serious legal action". For games: "we cannot give specific legal advice". [scp-wiki licensing guide]
- **FACT — Lobotomy Corporation (2018)** is SCP-inspired. Developer Kim Jihoon said: "When I was obsessed with the SCP Foundation, I wanted to play a game where the SCP Foundation contained monsters." Players study each Abnormality's behaviour and work preferences. [Wikipedia: Lobotomy Corporation]
- **FACT — The Exit 8** was made by solo developer Kotake Create (Nov 2023). The rule is "If there are no anomalies, proceed; if there is an anomaly, turn around." It was inspired by liminal spaces, the Backrooms and *I'm on Observation Duty*. It sold 500k by April 2024 and passed 2M downloads by August 2025. It is on iOS and Android. The 2025 film grossed ~¥4bn (~$27M). [Wikipedia: The Exit 8]
- **FACT — Rules horror (规则怪谈)** became a phenomenon in November 2021 on A Island, a Chinese forum, with "The Zoo Rules Horror". The format is rule texts that read like instruction manuals, where "different texts' rules even contradict each other". Scholarly readings include "order losing control" and "allegorical commentary on bureaucratic society". It had spawned games and short videos by 2023–2025. [zh.wikipedia: 规则怪谈]
- **FACT — Liminal space and the Backrooms.** The Backrooms appeared on 4chan in May 2019. Kane Parsons' web series became an A24 film released in 2026. [Wikipedia: Liminal space (aesthetic)]
- **INFERENCE.** Rules horror works because a rule is a *promise of safety that might be false*. The core fear is "is this rule real, complete, or a trap?" Hollow Laws' hidden third Law is exactly this device. It should be framed in fiction as a **damaged or incomplete catalogue entry**, not as random difficulty.

### A.1.2 Lore delivery in co-op and live games
- **FACT — Phasmophobia** has sold ~22M units (Dec 2024). Its Wikipedia article holds "no information about story, lore, or narrative". Kinetic says 1.0 will include "significant story and world-building content", with no dates given. [Wikipedia: Phasmophobia; Escapist 2026 roadmap]
- **Evidence insufficient — Phasmophobia "Conduits".** I could not verify what "Conduits" refers to in Phasmophobia (the search quota was exhausted and the fandom wiki returned 402). Do not cite it until verified.
- **FACT — Dead by Daylight.** "These backstories are expanded in 'Tomes' where completing in-game challenges unlocks more information." Tomes were paired with the Rift battle pass. The Archives mechanic was "retired… before both were reworked in Patch 8.7.0". [Wikipedia: DBD; deadbydaylight.wiki.gg/wiki/Archives]
- **FACT — Destiny 1 Grimoire.** Story lived mainly in cards read through the companion app or website, which drew criticism. Destiny 2 replaced it: "the story is instead told in-game". [Destinypedia: Grimoire]
- **FACT — The Outlast Trials** tells its story through seasons. Examples: the Amelia escape update (Apr 2025), Project Relapse, Season 4 "Diarchy" (Jul 2025) and Invasion mode (Oct 2025). The base game has five "Rebirth" endings. [Wikipedia: Outlast Trials]
- **INFERENCE — four rules for lore in live co-op games:**
  1. **In-world first.** Lore must appear in the match or hub, not only in menus or external sites (the Destiny lesson).
  2. **Earned by play, never sold.** Unlock lore through play (the DBD Tome model), not purchase.
  3. **Season = chapter.** Each season adds a named antagonist or situation and changes the world (the Outlast Trials model).
  4. **Small units.** On a ~15-minute match, a lore unit must fit a 30–90 s read or listen, and must not delay the match.

### A.1.3 Episodic structure, foreshadowing and the case board
- **FACT — Alan Wake (2010).** It is organised into TV-style episodes with "Previously on Alan Wake…" recaps and cliffhangers. Manuscript pages "often describe scenes that have yet to occur and act as warning and instructions". Light is the weapon: a flashlight burns away the darkness protecting the Taken. Radio shows and the TV show *Night Springs* fill in the world. [Wikipedia: Alan Wake]
- **FACT — Alan Wake 2 (2023).** The **Mind Place** is a "3D menu" where Saga manages a pin board to "connect clues". The Writer's Room alters the plot. It sold 3M+ by Q2 2026 and has no mobile version. [Wikipedia: Alan Wake 2]
- **FACT — Kentucky Route Zero** came out in episodes over seven years (2013–2020). It is magical realism about economic decline and debt along a Kentucky highway, with low-poly art, theatrical lighting and Southern Gothic influence, and it won a BAFTA in 2021. [Wikipedia: KRZ]
- **INFERENCE.** KRZ shows that a melancholic regional setting can carry a story on its own. Its seven-year schedule also shows the risk of long gaps between episodes for a solo developer. An 8-week cadence needs chapters that are *small and finishable*.

### A.1.4 Psychological symbolism, regional melancholy and folk horror
- **FACT — Silent Hill 2.** "The town draws upon the psyche of its visitors." Pyramid Head is designed to "suggest the possibility of pain". The fog was "technically a hardware limitation addressing PlayStation 2's draw distance constraints" and became thematically essential. Yamaoka: "selecting moments of silence is another way of producing sound." [Wikipedia: SH2]
- **FACT — Pathologic 2.** A town on the Gorkhon with districts named after body parts ("The Gut"), a day/night time-pressure loop, and a theatre play that "cryptically predict[s] future events". Reception was mixed (64–73 Metacritic) because survival mechanics were punishing. [Wikipedia: Pathologic 2]
- **FACT — Folk horror** features rural settings, isolation, superstition, folk religion and sacrifice, and focuses "on people's beliefs rather than supernatural entities". Scovell's "Unholy Trinity" stresses "landscape which subsequently isolates its communities". The recurring chain runs landscape → isolation → skewed belief → ritual event. Game examples are Darkwood, Mundaun and *The Excavation of Hob's Barrow*. [Wikipedia: Folk horror]
- **INFERENCE.** For the Marrow Coast, the *landscape* (fog, tide, cut-off causeways) creates *isolation*. The *skewed belief* is the 1979 cataloguers' conviction that the dead could be filed. The *happening* is each binding. In this framing the Wardens are the cult, not the victims. That is a quiet, original folk-horror twist.

### A.1.5 Maritime horror references
- **FACT — Dredge (Black Salt Games, 2023).** "The day is serene, while the night contains the game's horror elements." A panic meter rises if you stay out after dark. It sold 100k in 24 hours and 1M by Oct 2023. iOS/Android versions launched Feb 27, 2025. [Wikipedia: Dredge]
- **FACT — Iron Lung (2022).** The submarine's viewport is welded shut. You navigate by coordinates and a "low-quality camera", and photographs reveal increasingly surreal things. The idea came from the creator's visit to a Loch Ness museum. [Wikipedia: Iron Lung]
- **FACT — The Lighthouse (2019).** Two keepers on an isolated island. Seabird superstition ("bad luck to kill a seabird", after Coleridge), mermaid hallucinations, black and white in a 1.19:1 aspect ratio. [Wikipedia: The Lighthouse]
- **INFERENCE.** Iron Lung is the strongest precedent for **the film camera as an information tool**: you only learn what the photo reveals, and photos can show what eyes did not. Dredge is the precedent for **tide and time-of-day as a dread clock**. The Lighthouse shows that sailors' superstitions (salt, birds, bells, whistling) are a rich, public-domain Law vocabulary.

### A.1.6 Analogue tools and the analog-horror trend
- **FACT — Analog horror** uses "low-fidelity graphics, cryptic messages, few – if any – traditional jump scares", VHS and analogue-TV aesthetics, and settings "somewhere between the 1960s and 2000s". Key works: *Local 58* (2015), *Gemini Home Entertainment* (2019), *The Mandela Catalogue* (2021) and *The Backrooms* (Kane Pixels, 2022). [Wikipedia: Analog horror]
- **INFERENCE.** Hollow Laws' 1979 catalogue and present-day analogue tools fit this trend. *The Mandela Catalogue*'s title and its doppelgängers that "manipulate audiovisual media" are a resemblance risk for any "catalogue" plus "voice-mimic" combination (§A.12).

### A.1.7 Environmental storytelling
- **FACT** — Control fills its world with documents, recordings and FMV [Wikipedia: Control]. Silent Hill 2 makes the environment reflect the protagonist [Wikipedia: SH2]. Little Nightmares builds a space "where all the worst things in the world could be left to rot" [Wikipedia: Little Nightmares].
- **INFERENCE — environmental storytelling for 15-minute co-op matches:**
  - **"Three-glance rooms."** Each key room tells one story beat that can be read in three glances: an object, a trace and a contradiction. Example: a child's cot, salt poured across the doorway, and the salt line broken from the *inside*.
  - **Shared discoveries.** One player reads and another watches the corridor. That produces a co-op role naturally.
  - **Stories that also tell gameplay.** Every environmental story beat should double as a **Law clue**, so lore is never homework that competes with survival. This is the single most important story-design rule for this concept.

---

## A.2 Framework — Universe

| Element | Framework (high-level, all names [placeholder]) | Basis |
|---|---|---|
| **Place** | The **Marrow Coast**. A fictional, fog-bound, tidal coastline. Dying fishing towns, a closed sanatorium, ferry terminals, a church drowned when a reservoir or sea wall failed, a coastal radio station, causeways that flood at high tide. | Approved concept |
| **Time** | Present day. Analogue tools are used *deliberately* because the Hollow interferes with digital devices (phones show static, GPS drifts). | INFERENCE: this justifies analogue tools in fiction and also cuts UI clutter |
| **The 1979 event** | The **Marrow Survey** [placeholder] was a mixed team (a parish archivist, a sanatorium doctor, a folklorist, a radio engineer and the future founder). They attempted to **catalogue** the coast's dead: to name, describe and *file* every restless one. The catalogue worked. Each described dead thing became **bound to its description**. Then the catalogue was **damaged** (flood, fire, or a deliberate act: mystery M1), and the bound dead slipped loose with **only fragments of their entries**. | Original proposal |
| **The Hollow** | The loosed entities. They are not ghosts of whole people. They are **what is left of a person after being reduced to a written description**: hollowed. This is the tragic core, and it supports "uncanny, not gory". | Original; links to the Tinwell uncanny findings (§B.6) |
| **The Laws** | **A Law is a surviving line of a catalogue entry.** "Moves only when unobserved", "cannot cross running water", "answers to its name". Two lines are legible (deducible from clues). One is water-damaged or redacted (the hidden third Law). | Original; explains game rules inside the fiction |
| **The Order of Wardens** | Founded by the survey's last member to *keep the catalogue* and re-bind what escapes. It is small, under-funded and half-forgotten: a parish-hall feel, not a government agency. | INFERENCE: deliberately *not* Control's federal bureau or SCP's global foundation |
| **The Founder** | **[placeholder: "the Keeper"]**. She vanished. Her case notes in the Order's archive keep **changing**: lines crossed out, new margin notes, dates altered. | Approved concept |
| **Why notes rewrite (proposal)** | The catalogue is still "live". Each time Wardens bind an entity, they *write* a new entry, and the founder's older notes **correct themselves to match**. The rewriting is **retrospective** (the past is edited), not prophetic. | Original; avoids Alan Wake's foretelling pages (§A.12) |

### A.2.1 Supernatural rules: the consistency contract
These are the "physics" that writers and designers must never break. **INFERENCE/proposal, grounded in rules-horror evidence (§A.1.1) and earlier fairness research in `raw/stage3_horror_design.md` (believable versus cheating monsters).**

1. **Every entity is bound by exactly 3 Laws per case.** Two can be deduced from clues. One is hidden and can only be confirmed late or by sacrifice.
2. **Laws are never lies.** The *clues* about Laws can mislead (a damaged page, a misheard tape). The Laws themselves never change mid-case. This is the fairness anchor: rules horror's fear of contradiction lives in the documents, not in the engine.
3. **Every Law has a tell, a cost and a counter.** The tell is an observable sign. The cost is the danger if you ignore it. The counter is how Wardens exploit it to bind.
4. **Writing binds.** Binding is always an act of *recording*: a tape, a photograph, an ink entry, a radio broadcast. This makes the analogue tools both the fiction and the mechanic.
5. **Names have weight.** Speaking an entity's catalogue name draws it. This echoes Phasmophobia's voice recognition, where saying "the ghost's name" raises activity (**FACT** [Kinetic blog]), so it must be **one optional Law, not a universal rule** (§A.12).
6. **The Hollow cannot be killed, only re-filed.** There is no combat, and the finale is always a binding.
7. **Salt, tide and light belong to the coast, not to every entity.** Folk counters (salt, running water, bells, candles) work *only* when an entity's Law says so. This keeps deduction meaningful.
8. **The catalogue remembers Wardens too.** This is the long-arc mystery (§A.7).

## A.3 Framework — Protagonists for co-op

| Option | How it works | Pros | Cons | Evidence |
|---|---|---|---|---|
| **P1. Silent player-avatars (Wardens)** with light role kits (Archivist, Medium, Mechanic, Watcher) | Players are newly recruited Wardens. No player VO and no set backstory. Cosmetics are found during cases. | Scales to 1–5 players and to cosmetics. No VO cost. Matches Phasmophobia and DBD-style survivor anonymity. | Players carry no emotional arc of their own | **FACT**: DBD uses per-character backstories in Tomes, while Phasmophobia has no named protagonists [Wikipedia DBD; Phasmophobia] |
| **P2. Named, playable Wardens** with backstories | Each playable character has a story unlocked through play | Richer lore hooks and a sales hook | VO and animation cost per character. Breaks with 5 identical-role players. | INFERENCE |
| **P3 (recommended). Silent avatars + named NPC cast** | Players are anonymous Wardens. The story is carried by **3–5 named NPCs** who speak through tape, radio, letters and a few in-engine scenes. | Cheapest. The story survives any lobby make-up. Fits minimal VO. | Needs strong NPC writing | INFERENCE, consistent with Control's dead-Director Hotline and Alan Wake's radio shows as remote voices [Wikipedia] |

## A.4 Framework — Supporting cast (roles, not scripts)

| Role [placeholder] | Function | Channel | Cost note |
|---|---|---|---|
| **The Keeper (founder)** | The absent centre. Her rewriting notes drive the season mystery. | Handwritten pages, one short tape per chapter | Mostly text plus 1–2 min VO per season |
| **The Archivist-in-residence** (hub NPC) | Briefs cases and reacts to outcomes. The "voice of the Order". | Radio before and after the case, text in the hub | Main recurring VO, short lines |
| **The Ferryman / causeway keeper** | Local who knows the tides. Folklore source and unreliable narrator. | Letters, radio, hub presence | Text-heavy |
| **A 1979 Survey member (alive, elderly)** | Living witness who contradicts the founder's notes | Recorded interviews found on cassette | Tape VO, which can be lo-fi |
| **The Voice on Channel 9** [placeholder] | Unknown radio voice heard only in cases. The ally-or-enemy twist carrier. | Diegetic radio | Processed VO; synthetic voice possible (see the voice-mimic caution in §A.12) |

**INFERENCE:** Keep every NPC **off-screen or seen only from behind or at distance**. That avoids expensive face animation and the uncanny valley *for allies* (Tinwell: poor lip-sync reads as frightening, **FACT** [Tinwell PDF]), and saves the uncanny for the Hollow.

## A.5 Framework — Monster origins
- **Single origin for all entities (INFERENCE/proposal):** every Hollow was a real Marrow Coast person (drowned sailor, sanatorium patient, ferry passenger, chorister) **reduced to a catalogue entry**. Its "body archetype" reflects *how the cataloguer described them*, not how they died. That is the "uncanny, not gory" lever. Example: a woman catalogued only as "the one who counts the beds" becomes a figure endlessly counting.
- **Each entity carries:** (1) a **catalogue name** (e.g., "Entry 41 — The Passenger") [placeholder]; (2) a **body archetype**; (3) a **Law pool** of 6–10 thematically fitting Laws, from which 3 are drawn per case; (4) an **omen** (audio, visual and haptic signature, §C); (5) a **human trace** found in the map (a photo, a letter, a possession) that restores a little humanity when the entity is bound. That last element is optional story progress.
- **INFERENCE:** Tying Law pools to backstory lets players *infer* Laws from lore ("she was a ferry passenger, so check running water"). Lore then becomes a gameplay advantage, and story reading gets rewarded by survival rather than by achievements.

## A.6 Framework — Mysteries (season-spanning questions)

| ID | Mystery | Answered by |
|---|---|---|
| M1 | What broke the catalogue in 1979: accident, sabotage or mercy? | Chapter 2 |
| M2 | Where is the Keeper, and why are her notes changing? | Partial in Ch1, major in Ch3 |
| M3 | Who are the Hollow? (Answer: real, named people of the coast) | Prologue hint, Ch1 reveal |
| M4 | Who is the Voice on Channel 9? | Ch3 cliffhanger |
| M5 | Is binding a mercy or a second imprisonment? (moral question, never fully answered) | Ongoing |
| M6 | Why do the notes mention *the current Wardens by name*? | Prologue hook, Season 2+ |

## A.7 Framework — Clues (types and delivery)
**INFERENCE/proposal.** Each clue type maps to an analogue tool, so story and Law deduction share one system.

| Clue type | Tool | Story function | Law function | Mobile note |
|---|---|---|---|---|
| **Founder's pages** | Found in map, read in notebook | Season mystery | Sometimes hints at the hidden Law | ≤80 words per page, readable at phone size |
| **Survey tapes (1979)** | Cassette player | Voice of the past | Describes the original entry (and may be wrong) | Subtitled; 30–60 s |
| **Photographs** | Film camera | Reveals what eyes miss (Iron Lung precedent, §A.1.5) | Shows Law tells (the entity *moved* between frames) | The photo develops in the hub or after a delay |
| **Radio intercepts** | Radio | Channel 9 voice, local chatter | Direction and proximity cue | Doubles as an audio cue with subtitles |
| **Environmental traces** | None | "Three-glance rooms" | Physical Law evidence (salt broken from inside) | Must read in bright rooms: rely on shape, not darkness |
| **Catalogue fragments** | Collected ink cards | Long-arc lore | Confirms a Law once bound (fills the Bestiary) | Card UI, large text |

## A.8 Framework — Cinematics (cheap, in-engine)
- **FACT** — Control's FBC videos were "amateurish by design" [Wikipedia: Control]. Analog horror relies on lo-fi presentation with few jump scares [Wikipedia: Analog horror].
- **INFERENCE — cheap cinematic toolkit, in rising order of cost:**
  1. **Static-camera "slides"**: a held in-engine shot with a slow push-in, text and a tape VO. Almost free.
  2. **Diegetic playback**: a projector, slide carousel or TV in the hub plays 1979 footage, which can be rendered stills with grain and gate weave.
  3. **First-person scripted moments**: a short camera nudge plus an event (a door closing, lights dying) without taking control away for more than 2–3 s.
  4. **Hub transformation**: the hub changes between chapters, and players discover it themselves. This costs zero cinematic time.
  5. **Rare full in-engine scene** at season start or end: ≤60 s, no lip-sync, characters seen from behind or in silhouette.
- **Avoid:** live-action FMV (Control and Alan Wake 2 use it, which is a resemblance risk, and the cost is high), facial close-ups and long unskippable scenes on mobile.

## A.9 Framework — Dialogue (minimal VO, text and tape)
- **FACT:** One source reports >91% of mobile players have sound off (TapResearch), so text must carry all story. [TapResearch via `raw/stage3`]
- **INFERENCE — rules:**
  - Every line of VO is **subtitled with speaker and sound tags** (GAG basic: "Provide subtitles for all important speech"; intermediate: "visual indication of who is currently speaking", **FACT** [GAG]).
  - **Budget:** ~3–6 minutes of NPC VO per chapter, mostly tapes and radio. These can be lo-fi or processed, which hides budget recording and suits the fiction.
  - **No player VO.** Players' own voices are the dialogue (proximity voice).
  - Text units are short: ≤80 words per page, ≤2 lines per subtitle.
  - **Synthetic and AI voices:** if used for the voice-mimic Law or NPCs, disclose this and follow platform and union norms. The legal and ethical review is out of scope here, so it is flagged for the IP stage.

## A.10 Framework — Chapter (season) structure

| Layer | Unit | Content | Cadence (aligned with the 8-week plan in `04_GAME_CONCEPTS.md`) |
|---|---|---|---|
| **Case** (match) | ~15 min | 1 entity, 3 Laws, 1 map. 0–2 story items. | Every match |
| **Case File** | 3–5 cases | A themed set (e.g., "The Sanatorium Files") with a short arc and a "closing" case | Within a chapter |
| **Chapter** | ~8 weeks | New entity or map, 1 major reveal, hub change, 6–12 founder pages, 2–4 tapes | Season |
| **Season arc** | 3 chapters + prologue | Answers 1–2 mysteries and opens a new one | ~6–8 months |
| **Weekly "Anomalous Case"** | 1 fixed Law combination | Optional lore flavour text | Weekly |

**Reveal pacing rule (INFERENCE):** one **major reveal per chapter**, delivered in the **hub** (where nobody is under threat), and **one small twist per Case File**, delivered **inside a case** (where it adds dread). Cliffhangers go on founder pages found in the *last* Case File of each chapter.

## A.11 HIGH-LEVEL CHAPTER PROPOSALS (one paragraph each, all names [placeholder])

### PROLOGUE — "Intake"
**Map:** *Saltmarsh Ferry Terminal* [placeholder]. A small closed terminal, a waiting room, a ticket office, a car deck and a jetty. It doubles as the tutorial and is the smallest, cheapest map. **Entity:** *The Passenger* [placeholder]. A tall, coat-wrapped figure who waits facing the sea. Teaching Law set: *it follows whoever holds a ticket*; *it cannot cross running water* (the jetty's tidal sluice); hidden Law: *it boards only when the foghorn sounds*.

New Wardens are sent to "process" a routine disturbance at a terminal closed since a 1979 sinking. Through a radio-guided first case, players learn to observe, record tells on the case board, and bind the entity by photographing it at the moment it obeys its Law, "filing" it. Back in the Order's hub (a converted lifeboat station), the Archivist hands them the founder's casebook. **Key reveal:** the founder's handwritten 1979 intake page for The Passenger lists the passengers lost in the sinking, and the last lines are being **rewritten in fresh ink** as players watch. The new lines describe the case they just finished, *including details only the players knew*. **Cliffhanger hook:** the bottom of the page now carries a new heading in the founder's hand, **"Wardens — intake, 2026"**, followed by blank lines.

### CHAPTER 1 — "Low Water"
**Map:** *St. Brannoc's Sanatorium* [placeholder]. A coastal tuberculosis and convalescent hospital on a tidal island, reachable by causeway only at low tide. That gives a fiction-backed match timer (the tide returns), which follows Dredge's time-as-dread logic (§A.1.5). **Entity:** *The Night Nurse* [placeholder]. A figure who counts beds. Law pool includes *hunts whoever is loudest* (proximity-voice Law), *cannot enter a room with a lit lamp*, *moves only when no one is looking*, and *rearranges beds in unobserved wards*.

The Order sends Wardens to recover the Survey's medical records, stored at the sanatorium where two cataloguers worked. Case Files take players through wards, the hydrotherapy baths and the records office. Each case recovers patient files that match the Laws of the entities faced so far. **Key reveal:** the Hollow are not spirits but **specific, named patients**. The 1979 catalogue entries were written from *their medical charts*, so each Law is a distorted line from a chart ("patient restless when observed" → *moves only when unobserved*). The cataloguers didn't describe the dead; they *defined* them. **Twist:** one chart is signed by the founder as attending clinician, and her own notes now call her "patient" instead. **Cliffhanger:** a cassette in the final Case File holds the founder's voice saying the catalogue "must never be closed", followed by the sound of the tide coming in.

### CHAPTER 2 — "The Drowned Choir"
**Map:** *Church of St. Cuthred-under-Water* [placeholder]. A church in a valley flooded by a 1950s reservoir or sea wall, walkable only during a rare drawdown. Silt-floored nave, collapsed bell tower, waterlogged vestry. **Entity:** *The Choir* [placeholder]. A group entity seen only as one figure at a time. Law pool includes *speaks with the last voice it heard* (the approved voice-mimic Law, synthetic voice only), *is blind while a bell rings*, *cannot cross a salt line*, and *answers to its name*.

Wardens investigate why the reservoir has drained when the weather doesn't explain it, and find the Survey's original catalogue room in the church crypt, where the 1979 binding was performed. **Key reveal (answers M1):** the catalogue was **broken deliberately**, by the founder herself. Recovered Survey tapes show she realised binding didn't lay the dead to rest; it trapped them *as their descriptions* forever. Breaking the catalogue was an act of mercy that let them loose. The Order she founded afterwards was her penance: re-binding only those that became dangerous, and trying to find a better ending. **Twist:** every binding the players have done has **re-written fresh entries into the catalogue**, which is why the founder's notes change. Players are completing the work she tried to undo. **Cliffhanger:** the drowned choir's last recovered hymn sheet lists the choristers' names, and the final name is the founder's own, written in *the players' handwriting style*. It is a distorted copy of the notebook font players have been writing in all season.

### CHAPTER 3 — "Lantern Station"
**Map:** *Marrow Head Radio & Light Station* [placeholder]. A Cold War coastal radio relay and lighthouse on a headland, where the Survey broadcast "readings" of entries along the coast. Interiors include a transmitter hall, a lamp room, keepers' quarters and a cliff tunnel. **Entity:** *The Keeper's Shadow* / *The Announcer* [placeholder]. A figure that appears only in reflections and radio static. Law pool includes *rearranges unobserved rooms* (limited to one wing for technical safety), *can be heard only on the radio*, *flees from the lighthouse beam*, and *mimics the founder's handwriting on surfaces*.

The Voice on Channel 9 leads Wardens to the station, where the Survey once **broadcast** entries, so that binding spread along the whole coast by radio. Players fight to restore the transmitter for a final, coast-wide re-binding. **Key reveal (M2):** the founder is not missing. She **catalogued herself** into the remaining fragment of the catalogue to keep the broken entries from tearing loose entirely. The self-rewriting notes are *her*, still writing from inside the catalogue. The Voice on Channel 9 is the part of her the catalogue reduced to a description. **Twist:** binding the chapter's entity on the strongest setting would also bind *her*. Players choose (community-wide, tallied across all cases that week) to **broadcast** (secure the coast, lose her) or **jam** (keep her, leave the coast unstable). **Season cliffhanger:** whichever way the community votes, the hub's archive gains a new card drawer labelled with the current season's **Warden roster**: the players' own profile names. The catalogue has begun to describe *them* (M6 → Season 2).

> **Implementation note (INFERENCE):** The community-choice beat follows a common live-game pattern, but its outcome must be **cosmetic or narrative only** so it never splits the player base or matchmaking. A personal-name archive drawer must respect privacy settings: use display names only, with an opt-out.

## A.12 Originality check — accidental resemblance risks

| Our element | Resembles | Evidence (FACT) | Risk | Mitigation (INFERENCE) |
|---|---|---|---|---|
| A secret order that binds rule-bound supernatural things | **Control** (FBC, Objects of Power), **SCP** (containment) | Control "heavily influenced by" SCP [Wikipedia] | **High** (tone) | Small rural parish-hall order, not a bureaucracy. No "containment", "classes", "procedures", numbered object IDs or redaction-bar format. Entities are *people*, not objects. The fiction centres on mercy versus imprisonment, not institutional control. |
| Documents in clinical report style | **SCP** (CC BY-SA 3.0 share-alike) | Licensing guide: derivatives "MUST" be CC BY-SA [scp-wiki] | **High (legal)** | Write in a **1979 handwritten field-notebook / parish-register** voice, not a clinical report. Never copy SCP text, numbering or class names. Get a legal review before launch. |
| Founder's notes that change and foretell | **Alan Wake** manuscript pages ("scenes that have yet to occur") | [Wikipedia: Alan Wake] | **Medium-High** | Our notes are **retrospective corrections** (they rewrite *the past* to match what players did), never prophecy. The visual language is crossings-out and margin edits, not typed manuscript pages. |
| Case/deduction board | **Alan Wake 2** Mind Place pin board | [Wikipedia: AW2] | **Medium** | Build the in-match UI as a **pocket notebook + tide-table/ledger grid** (tick Laws in columns). Use a physical corkboard only as hub decoration, and avoid red-string "connect clues" gameplay. |
| Flashlight as weapon/hero light; candle Law | **Alan Wake** (light burns darkness off the Taken) | [Wikipedia: Alan Wake] | **Low-Medium** | The flashlight is **only illumination**. Light-based counters exist only as *some entities' Laws*, never universal damage. |
| Voice: saying the name draws the entity; the monster hears noise | **Phasmophobia** voice recognition | "Say the ghost's name… increase the ghost's activity" [Kinetic blog] | **Medium** | Keep "answers to its name" as one optional Law among many. Make loudness-based hearing a *Law* or system with different tells. Avoid Phasmophobia-like equipment names (EMF, Spirit Box, ghost-type lists). |
| Evidence → identify entity type | **Phasmophobia** journal | Previous research `raw/stage1_coop_pc.md` | **Medium** | Our deduction targets **Laws (behaviour rules) that are then used to bind**, not a species label, which keeps the approved differentiation. |
| Fog + "the Entity" + captured realm | **Dead by Daylight** (the Entity, the Fog) | [Wikipedia: DBD] | **Low-Medium** | Our fog is weather on a real-feeling coast, and there is no single god-entity. Avoid the term "Entity" in-fiction. |
| "Catalogue" + doppelgänger voice mimicry | **The Mandela Catalogue** | [Wikipedia: Analog horror] | **Medium** | Don't use "Catalogue" as a title word. Call it the *Marrow Survey* or *the Register* [placeholder]. Keep mimicry limited to replaying *players'* last words via synthetic voice. Avoid "it's not who you think" doppelgänger framing. |
| "Moves only when unobserved" | **SCP-173**, Weeping Angels (Doctor Who) | SCP-173 image legally excluded [scp-wiki] | **Medium** | Keep as one Law among many, with different staging (counting, rearranging beds) and **no statue look**. |
| Anomaly spotting / "turn back" | **The Exit 8** | [Wikipedia: Exit 8] | **Low** | Use only as a single Law ("hides among the ordinary"), not as the main loop. |
| 5-player online co-op mobile horror | **The Ghost** (Gameplier, 10M+) | `raw/stage1_mobile.md` | **Low (story)** / Medium (market) | Our differentiation is structural (Laws and binding), plus regional melancholic lore. |
| Studying entity behaviour to manage it | **Lobotomy Corporation** | [Wikipedia] | **Low** | Different genre and loop. |
| Names "Hollow", "Warden" | Hollow Knight; Minecraft's Warden; Dragon Age's Grey Wardens | General knowledge, not verified this session | **Unknown** | **Evidence insufficient.** Run a trademark search in the IP stage before any public naming. |

---

# PART B — ART DIRECTION

## B.1 Evidence: what atmospheric games achieved on limited hardware

| Game | What it shows | Label |
|---|---|---|
| **Inside** (Playdead, Unity) | Mostly monochrome with sparse colour (red protagonist). Shipped on iOS in 2017. GDC 2016 talk covers "local shadowed volumetrics", artist-friendly SSR, "analytic primitive-based ambient occlusion" and "properly using dithering to get rid of distracting artefacts". Sound was recorded through a human skull for a "bone-conducting sound". | **FACT** [Wikipedia: Inside; GDC Vault 1023002] |
| **Little Nightmares** (Tarsier) | Multiple "Best Art Direction" nominations. Small protagonist in huge spaces. Came to iOS and Android in Dec 2023. | **FACT** [Wikipedia] |
| **Silent Hill 2** | Fog that began as a hardware fix became the defining atmosphere | **FACT** [Wikipedia] |
| **Sky: Children of the Light** (thatgamecompany) | Custom engine, first on Apple Metal. Mobile-first atmospheric art. 50M downloads by Oct 2020. | **FACT** [Wikipedia] |
| **Genshin Impact** (Unity) | Anime-style art across mobile and console | **FACT** [Wikipedia]. Pipeline details: **Evidence insufficient** (Unity case-study URL returned 404) |
| **Resident Evil Village (iOS, Oct 2023)** | Photoreal on A17-class iPhones only. "Forgoes ray tracing". MetalFX "struggles with aliasing and image stability". "Shader compilation issues". | **FACT** [Wikipedia]. iPhone sales figures: **Evidence insufficient** |
| **Alan Wake 2** | No mobile or iPhone version | **FACT** [Wikipedia] |
| **Dredge** (mobile 2025) | Stylised art, day calm and night dread, on mobile | **FACT** [Wikipedia] |
| **Kentucky Route Zero** | Low-poly + theatrical lighting = strong mood at low geometry cost | **FACT** [Wikipedia] |
| **Control** | Best Art Direction TGA 2019, brutalist reference architecture | **FACT** [Wikipedia] |

**INFERENCE:** The most cited "great atmosphere on weak hardware" examples (Inside, Little Nightmares, Sky, SH2, KRZ) all **limit what you see** with fog, value and silhouette, and **control colour tightly**. Photoreal mobile (RE Village) is limited to top-tier devices and drew image-stability complaints. For a solo developer targeting a broad Android range, **grounded realism needs to be "atmospheric realism", not "photorealism"**.

## B.2 Evidence: mobile rendering constraints (cost notes)

| Area | Evidence | Label |
|---|---|---|
| Overdraw / transparency | UE: "for masked and translucency, every single layer will have to be shaded. The total GPU time of a frame can be doubled or more by having overdraw." Godot: "Transparent objects are also particularly bad for fill rate." | **FACT** [UE mobile guidelines; Godot GPU optimisation] |
| Post-processing | UE: Bloom and DoF are on by default on mobile, but "many features can cost 60 milliseconds or more". Godot: "Post-processing effects and shadows can also be expensive in terms of fragment shading activity." | **FACT** [UE; Godot] |
| Draw calls / triangles | UE mobile: ≤700 draw calls and ≤500k triangles per view (30 fps guidance) | **FACT** [UE] |
| Lights | URP: set Additional Lights to "Disabled" or "Per Vertex". Reduce soft shadows. Use Baked Lit for static and Simple Lit for dynamic objects. Avoid Complex Lit. Reduce or disable MSAA. Disable Depth and Opaque Texture unless needed. Disable HDR or use 32-bit. | **FACT** [Unity URP perf docs] |
| Fog | Godot: volumetric fog is "only supported in the Forward+ renderer, not the Mobile or Compatibility renderers". Ordinary fog, glow, tonemap and adjustments/colour correction work in all renderers. (The Godot environment page also has a conflicting line saying volumetric fog is supported "across renderers"; the dedicated page is more specific, so treat volumetrics as **unavailable on Godot Mobile**.) UE: vertex fog can be disabled for performance. | **FACT** [Godot docs; UE] |
| Screen-space effects | Godot: SSR, SSIL and SDFGI are Forward+ only. Simplified SSAO is in Compatibility from 4.6. | **FACT** [Godot] |
| Tile-based GPUs | Godot: "Tiles that rely on the results of rendering in different tiles or on the results of earlier operations being preserved can be very slow." | **FACT** [Godot] |
| Textures | Android: ASTC is supported on >75% of active devices, ETC2 on >90%. Mipmaps add 33% memory. "Texture filtering may account for up to half of the total GPU energy consumption." Bilinear + 2x aniso is often better than trilinear. Pack AO/roughness/metal into one texture. | **FACT** [Android textures guide] |
| Shaders | Godot: "consider using the simplest possible shaders you can reasonably afford" | **FACT** [Godot] |
| Device range | PUBG Mobile: 22,000+ device models, low-end >55% of market, multi-tier optimisation, thermal monitoring | **FACT** [`raw/stage1_mobile.md` → GDC 2023 / PocketGamer.biz] |
| Arm Mali best-practice specifics | Not retrieved (page did not render) | **Evidence insufficient** |

## B.3 Lighting (framework)
**INFERENCE, grounded in §B.2:**
- **Baked GI everywhere static**, using lightmaps plus light probes for dynamic objects. Baking also gives "painted" control of mood at near-zero runtime cost.
- **One hero realtime light per player: the flashlight.** On low and mid tiers, only the *local* player's flashlight casts a realtime shadow. Teammates' flashlights are unshadowed spot or cookie lights, or per-vertex. A **light cookie** (a scratched lens texture) adds character for free.
- **"Warm safe pools" are baked**, not realtime: candles, sodium lamps, hub fire.
- **Realtime light cap per view on low tier: 1 shadowed + ~2–4 unshadowed (INFERENCE).** Profile per engine.
- **Light as a Law tool:** entity Laws that use light ("blind to candlelight") should read via **colour plus shape plus particles**, not brightness alone (bright-room readability pillar).
- **No pitch-black areas.** Use a **minimum ambient floor** (e.g., a fog-scatter tint) so geometry silhouettes always read on a phone in daylight. Danger is shown by *fog density, colour shift and audio*, not by blackness. This is consistent with `raw/stage3_horror_design.md` §2 (darkness fails on phones in bright rooms).
- **Mandatory brightness/gamma calibration screen** ("adjust until the symbol is barely visible"), as recommended in `raw/stage3`.

## B.4 Fog (framework)
- **FACT:** SH2's fog was a draw-distance fix that became thematic. Godot Mobile has no volumetric fog [Wikipedia SH2; Godot].
- **INFERENCE — layered fog stack (cheap → expensive):**
  1. **Distance + height fog** in the base shader (all tiers). Cheapest, and it hides draw distance (the SH2 lesson, used deliberately).
  2. **Fog cards / sheet meshes**: a few large, soft-edged, camera-faded planes in corridors and outdoors. Keep **≤2–3 overlapping layers on screen** for overdraw. Fade them when the camera is close to avoid hard intersections.
  3. **Fake light shafts**: additive cone meshes under windows and flashlight beams (one mesh, cheap), with soft depth-fade *only* on tiers where a depth texture is affordable (URP warns to disable the depth texture unless needed).
  4. **Realtime volumetric fog: high tier only, if the engine supports it on mobile.** Treat it as optional polish, never as gameplay-critical.
- **Fog is gameplay:** fog density can rise near the entity, as a visual threat cue redundant with audio and haptics (approved multi-channel pillar).

## B.5 Shadows and materials
- **Shadows (INFERENCE from §B.2):** one shadowed realtime light (the flashlight) plus baked shadows. Lower shadow-map resolution on low tier. Use blob or contact shadows for characters on low tier. **Entity shadows can be a Law cue** (e.g., it casts no shadow), so shadow behaviour must be designed per tier so that **Laws stay readable on every tier**. That is a fairness requirement.
- **Materials:** realistic PBR is feasible on mobile with a **simplified lit shader** (URP Simple Lit or Baked Lit for statics, **FACT** [Unity]) and **channel-packed masks** (**FACT** [Android]).
  - **Wet surfaces:** fake them with a roughness-lowering mask plus a cheap planar or probe reflection. Avoid SSR on mobile (Forward+ only in Godot, **FACT**).
  - **Salt crust / rust / algae:** use **tiling detail textures + vertex-colour masks** instead of unique high-res textures. This suits AI-generated 3D assets: retexture a generated mesh with a shared material library for consistency.
  - **Trim sheets** for coastal architecture (tiles, clapboard, iron railings, sanatorium tile) keep memory low and the style consistent.
- **INFERENCE (AI 3D tools):** AI-generated meshes vary in topology and texel density. A **shared material library + trim sheets + strict palette LUT** is what makes mixed-source assets look like one game. This matters more than raw fidelity.

## B.6 Uncanny design and monster silhouettes
- **FACT — Tinwell, Grimshaw & Williams (N = 100, mostly male games students):** strangeness rose when voice, facial expression and lip-sync were less human-like. Characters with the worst speech–lip asynchrony were rated **most frightening**. A lack of upper-face expression increased uncanniness. [Tinwell PDF, via `raw/stage3`; participant demographics confirmed from PDF text this session]
- **FACT — Mori / uncanny valley design principles.** Mismatched realism levels look uncanny: "A robot may look uncanny when human and nonhuman elements are mixed." "If an animated character looks more human than its movement, this gives a negative impression." Tinwell proposes an "unscalable uncanny wall". [Wikipedia: Uncanny valley]
- **FACT — Valve, TF2 illustrative rendering (NPAR 2007).** Characters were validated so they're identifiable "only in silhouette with no internal shading at all". "Silhouettes are emphasized with rim highlights". Environments use "muted colors dominating and small areas of saturation". [Valve PDF]
- **INFERENCE — monster design rules for small screens:**
  1. **Silhouette first.** Each body archetype must be identifiable as a **solid black shape at 5% of screen height** (phone at arm's length). Test by thumbnailing.
  2. **One wrong proportion per entity** (too-long neck, too-still upper body, head turned too far), not gore. *Deliberately mismatch realism*: realistic clothing on a body that moves wrong. This applies Mori's mismatch rule as a weapon.
  3. **Frozen upper face / covered face.** Hats, veils, hair or fog over the eyes cut animation cost *and* trigger the Tinwell effect.
  4. **Movement is the scare.** Spend animation budget on wrong timing (stillness → sudden step, snapping between poses), not on facial rigs.
  5. **Rim or fog separation:** a faint cold rim or back-scatter keeps the silhouette readable in bright-room play without lighting the whole figure.
  6. **Mostly shown at distance, through fog, in reflections or photos** (Imagine More Show Less). Close-ups are rare, short and from the Law's perspective.

## B.7 Colour language (proposal)

| Meaning | Colour | Use | Accessibility pairing |
|---|---|---|---|
| **Safety / human / the Order** | Warm amber–sodium (candle, lamp, hub fire) | Safe pools, UI accents for "safe" | Always paired with **shape** (flame icon) and sound |
| **The Hollow / wrongness** | Cold desaturated cyan–green ("sea glass") | Entity rim, fog tint near the entity, ink of rewritten notes | Paired with **motion** (shimmer) and **haptic**, never colour alone |
| **The coast (neutral)** | Low-saturation grey-blue, bone, rust brown | World base | — |
| **1979 / the past** | Faded film yellow-magenta shift | Flashbacks, photos, tapes UI | Paired with a grain/frame border |
| **Danger now** | Fog density + vignette pulse, not red | Proximity threat | Red avoided as sole signal (deuteranopia/protanopia) |

- **FACT:** GAG basic: "Ensure no essential information is conveyed by a fixed colour alone." Apple: never rely on colour alone. Text contrast 4.5:1, large text 3:1. [GAG; Apple HIG Accessibility]
- **INFERENCE:** Amber versus cyan is a hue *and* luminance contrast that survives most colour-vision deficiencies better than red versus green, but it must still be backed by shape, motion and haptics. Validate with simulators.

## B.8 Post-processing on mobile (cost notes)

| Effect | Value for this game | Mobile cost (FACT where cited, otherwise INFERENCE) | Tier guidance (INFERENCE) |
|---|---|---|---|
| **Tonemapping** | Essential for consistent mood | In all Godot renderers (**FACT**). Cheap if merged into a final pass | All tiers |
| **Colour grading LUT** | *The* main tool for a consistent look across AI-sourced assets | Godot adjustments/colour correction in all renderers (**FACT**). One 3D texture lookup | All tiers |
| **Vignette** | Focus and dread pulse | Cheap (one multiply) | All tiers |
| **Film grain** | Analogue identity. Hides banding and texture compression artefacts | Cheap if procedural in the final pass. Inside used dithering against banding (**FACT** [GDC]) | All tiers (with an accessibility toggle) |
| **Bloom** | Lamp glow, sea-glass entity glow | UE says GPU-heavy features "can cost 60 ms or more" (**FACT**). Downsampled bloom is affordable mid+ | Mid/high. Fake glow sprites on low |
| **Depth of field** | Photos/cinematics only | Expensive (**FACT** UE) | Cinematics / photo mode, high tier only |
| **Motion blur** | Low value, causes nausea | Expensive | Off (accessibility) |
| **SSAO** | Contact grounding | Forward+/limited on mobile (**FACT** Godot). Bake AO instead | Baked AO all tiers |
| **SSR** | Wet floors | Forward+ only in Godot (**FACT**) | Avoid; use probes/planar on high |
| **Chromatic aberration / lens distortion** | Camera, photo and tape moments only | Cheap-moderate | Short events only; accessibility toggle |
| **MSAA / TAA** | Edge quality | URP recommends reducing MSAA on mobile (**FACT**). RE Village's MetalFX had image-stability issues (**FACT**) | 2x MSAA mid/high, none low. Render-scale option |

**INFERENCE:** Merge tonemap, LUT, vignette and grain into **one uber final pass**. That one pass delivers 80% of the "look" for a small per-frame cost. Render scale (e.g., 0.7–1.0) is the main per-tier lever.

## B.9 VFX / particles
- **FACT:** Overdraw "can double" GPU time. Transparent objects are bad for fill rate [UE; Godot].
- **INFERENCE rules:**
  - Particles are **small on screen and few**. Prefer **mesh-based effects** (fog cards, light cones) over many soft sprites.
  - **Hollow manifestation VFX** should be shape-driven: dripping ink or water trails, frost or salt creep (decals), and cyan shimmer on edges (a shader, not particles).
  - **Per-tier caps** on particle counts and on full-screen transparent layers (≤2 on low tier).
  - Use **decals** for salt lines, wet footprints and ink, which are cheap and readable.

## B.10 Character style (grounded, slightly stylised realism)
- **FACT:** Identity V (stylised gothic, mobile asymmetric horror) succeeded at scale with 300M+ users claimed [`raw/stage3` → press]. Uncanny effects come from mismatch, while cartoonish features reduce the uncanny [Wikipedia: Uncanny valley].
- **INFERENCE:**
  - **Player Wardens:** grounded, slightly stylised (simplified forms, larger readable shapes, painted-feeling textures over realistic proportions). Faces are mostly unseen in first person. Third-person views (hub, spectating, downed) use **hoods, scarves and oilskins**: coastal workwear that hides facial-animation limits and gives a cosmetics canvas.
  - **NPCs:** seen at distance or from behind (§A.4).
  - **Entities:** more realistic textures than players (cloth, skin) on wrong proportions and timing, the deliberate mismatch (§B.6).

## B.11 UI (diegetic and readability)
- **FACT — Dead Space:** health is "displayed on the back of his suit". All menus "appear as holographic displays", and "while the player is browsing menus, time in the game does not pause". [Wikipedia: Dead Space]
- **FACT — Touch and readability:** Apple recommends a **44×44 pt** minimum touch target and **4.5:1** text contrast [Apple HIG]. GAG basic: "Ensure interactive elements / virtual controls are large and well spaced, particularly on small or touch screens". Readable default font, adjustable size (advanced), and haptics toggle/slider (basic). [GAG]
- **INFERENCE — proposed UI model ("Warden's Kit"):**
  - **Notebook (in-match deduction)**: a pocket notebook drawn as a **ledger grid** (Law rows × evidence columns). Tap to tick or cross. **Time does not pause** (Dead Space lesson: deduction under pressure), but the notebook view keeps the world visible at the top and the player can still be heard and warned.
  - **Instruments are diegetic**: the radio dial shows signal strength (direction cue), the tape counter, film shots left on the camera, a pocket watch or tide clock for the match timer.
  - **Minimal HUD fallback**: a small "threat compass" ring for players who need it (accessibility/sound-off), off by default for headphone players.
  - **Readability:** diegetic does not mean small. Notebook text at ≥16 pt-equivalent with high-contrast ink on paper, a large-text option, and touch targets ≥44 pt / 48 dp.
  - **Colour-blind modes + shape coding** for every Law icon.
  - **Hub as a living UI**: the case board, archive drawers and the founder's desk *are* the menus. Story changes appear as physical changes there.

## B.12 What is realistic per device tier (INFERENCE, to validate in the engine and performance stages)

| Feature | Low tier (≈3–4 GB RAM Android, older GPUs) | Mid tier | High tier (recent flagships, A17+/M-class) |
|---|---|---|---|
| Target fps | 30 | 30–60 | 60 (90/120 optional on allow-listed devices) |
| Render scale | ~0.65–0.75 | ~0.8–0.9 | 1.0 |
| Lighting | Baked GI + probes. 1 shadowed flashlight (local). Others unshadowed | Same + higher shadow res | + optional extra shadowed light in set pieces |
| Fog | Distance/height fog + ≤2 fog-card layers | + light-shaft meshes | + engine volumetrics if supported |
| Post | Uber pass (tonemap/LUT/vignette/grain) | + downsampled bloom, 2x MSAA | + bloom quality, DoF in photo/cinematics |
| Textures | ASTC/ETC2, 512–1k, packed masks | 1k–2k | 2k hero assets |
| Particles | Hard caps, mesh FX | Moderate | Fuller |
| Entities | Simplified shader, rim via vertex/fresnel | Full shader | + subtle extra FX |

Grounding: per-tier presets and fps caps follow the PUBG Mobile pattern (**FACT** [`raw/stage1_mobile.md`]). Specific numbers are **INFERENCE** until profiled.

## B.13 ART DIRECTION OPTIONS — 🔴 RED decision for the owner

### Option A — "Grounded Coastal Gothic Realism"
**Look:** Believable PBR coastal architecture (sanatorium tile, wet slate, rusted ferry iron, salt crust). Baked moody lighting, heavy height fog, desaturated grey-blue with amber safe-light, realistic-proportioned characters in coastal workwear.
**References:** SH2's fog logic, Control's "strange in mundane" architecture, Dredge/The Lighthouse coastal mood (references only; nothing copied).
- **Pros:** Strongest "real place" dread. Fits the realistic "PUBG-quality" gap seen in `raw/stage1_mobile.md`. AI 3D tools output realistic-ish PBR by default. Marketing screenshots read as "premium".
- **Cons:** Highest risk of **uncanny-in-a-bad-way** human characters and inconsistent AI assets. Most texture memory. Hard to look good on low tier. Brightness/readability tension.
- **Cost / complexity:** **High** (asset consistency labour, LOD and texture work). **Risk:** Medium-High for a solo developer.

### Option B — "Painterly Dread" (stylised realism)
**Look:** Realistic proportions with simplified forms and **hand-painted or AI-assisted painted textures**, baked painterly lighting, strong silhouettes, bold value design (TF2-style silhouette and rim principles applied to horror), limited palette.
**References:** Little Nightmares and Inside's value control, KRZ's theatrical lighting, Sky's mobile-first atmosphere, TF2's readability principles.
- **Pros:** **Cheapest and most robust across tiers.** Hides AI-asset inconsistency (repaint to one style). Ages well. Best small-screen readability. Avoids unwanted uncanny on humans while keeping deliberate uncanny entities.
- **Cons:** Can read "less scary" or "cosy" if overdone. Weaker "premium realistic" marketing hook. Needs a strong painter's eye (or a well-steered AI texture pipeline) to avoid generic "mobile stylised".
- **Cost / complexity:** **Low-Medium.** **Risk:** Low (technical), Medium (tone).

### Option C — "Analog Film Realism"
**Look:** Grounded realism (A's asset rules, slightly simplified) seen **through a 1970s–80s film stock**. Strong LUT (faded blacks, film-yellow highlights, cold-cyan shadows), procedural grain, light gate weave in cinematics, halation-style bloom on high tier. UI and lore in photographic, cassette and paper textures. The camera tool's photos are the signature visual.
**References:** Analog horror's lo-fi tradition, Iron Lung's photo reveals, The Lighthouse's period-film commitment (references only).
- **Pros:** Ties art directly to the **fiction (1979 Survey) and mechanics (camera, tapes)**. Grain and LUT **hide** texture compression, low render scale and AI-asset variance cheaply (one uber pass, §B.8). Very distinctive on store pages. Reads well in bright rooms if the LUT lifts blacks.
- **Cons:** Analog horror is a recognisable trend and risks looking derivative if leaned on cliché VCR glitches. Heavy grain or chromatic effects can hurt readability and accessibility, so toggles are required. Grading must be tuned per tier and per display.
- **Cost / complexity:** **Medium.** **Risk:** Medium (trend saturation).

| | A Grounded Coastal Gothic | B Painterly Dread | C Analog Film Realism |
|---|---|---|---|
| Fear potential | High | Medium-High | High |
| Low-tier robustness | Low | **High** | Medium-High |
| AI-asset tolerance | Low | **High** | **High** |
| Bright-room readability | Low-Medium | **High** | Medium-High |
| Distinctiveness | Medium | Medium | **High** |
| Solo cost | High | **Low-Medium** | Medium |
| Fit with fiction (1979, analogue tools) | Medium | Medium | **High** |

**My lean (INFERENCE, owner decides): Option C on top of A's asset rules, with B's silhouette and value discipline.** That means realistic-but-simplified assets, the film LUT and grain uber pass, and strict silhouette/value rules. **Fallback:** B, if prototype profiling or AI-asset consistency fails. **Before deciding:** build a one-room grey-box "look test" in each option on a low-tier Android phone in a bright room.

---

# PART C — AUDIO

## C.1 Evidence: horror audio craft
- **FACT — Dead Space:** "Fear Emitters" were "a tool that controlled the volume of music and sound effects based on distance from threats or key events". The "Creepy Ambi Patch" was "a multitrack organiser for the various sound layers and added randomised internal sounds". The score was three hours long. [Wikipedia: Dead Space] Don Veca: music is "sometimes very subtle, but can at a moment's notice move seamlessly into a blaring dissonant cacophony"; "We recorded most of the raw source audio ourselves". [Designing Sound 2009]
- **FACT — Silent Hill 2 (Yamaoka):** "selecting moments of silence is another way of producing sound." [Wikipedia: SH2]
- **FACT — Inside:** sound routed through a human skull, giving a "bone-conducting sound" with a "sombre, chill quality". [Wikipedia: Inside]
- **FACT — L4D "Dramatic Anticipation":** event X (the Witch's sobbing, the Tank's distant footsteps) implies Y. [Booth 2009, via `raw/stage3`]
- **FACT — Phasmophobia** voice recognition: Spirit Box phrases, and saying the ghost's name raises activity. [Kinetic blog]
- **INFERENCE:** The proven toolkit is **signature omens** (L4D), **distance-driven mix** (Dead Space Fear Emitters), **randomised ambience layers** (Creepy Ambi Patch), **silence** (SH2) and **unusual source recording** (Inside, Dead Space). All of this is achievable for a solo developer with field recording plus processing.

## C.2 Footsteps (surface-based)
- **INFERENCE (no fetched source; standard practice):** surface tags on colliders or materials (wet stone, tile, wood, metal grating, shingle, silt, shallow water, carpet) × movement (crouch, walk, run, land) × 4–6 variations, with random pitch ±3–5% and volume ±2 dB. Teammates' footsteps are **spatialised and audible to the entity** if a Law or system says the entity hears noise.
- **Game-specific:** "Surface = risk" readable to players: shingle and metal grating are loud, silt and carpet are quiet. This gives stealth routing that maps to Laws.
- **Mobile:** short PCM/ADPCM footstep clips are cheap on CPU (**FACT** [Unity audio compression docs]).

## C.3 Spatial audio on mobile (HRTF etc.)

| Option | Status / facts | Label |
|---|---|---|
| **Steam Audio** (Valve) | Apache-2.0, v4.8.1. Platforms include Android (armv7, arm64, x86, x64) and iOS. Integrations: Unity 2017.3+, Unreal 4.27+, FMOD Studio 2.0+, Wwise 2023.1+. Features: HRTF binaural, physics-based occlusion and reflection, baked propagation. Godot is not listed as official. | **FACT** [GitHub; steam-audio site] |
| **Resonance Audio** (Google) | **Archived, read-only since Nov 11, 2023.** Apache-2.0. Unity/FMOD/Wwise plugins, Android/iOS builds. | **FACT** [GitHub] |
| **Unity built-in** | No production HRTF spatializer ships. The SDK example "is intended for example purposes only". | **FACT** [Unity docs] |
| **Unreal built-in** | Docs describe panning, soundfield (ambisonics) and binaural/HRTF approaches, plus third-party plugins. Mobile support and CPU cost are not stated on the overview page. | **FACT (partial)** [UE docs]. Mobile cost: **Evidence insufficient** |
| **Godot built-in** | AudioStreamPlayer3D: attenuation models, Doppler, area-based bus redirection (reverb zones), **distance low-pass filter** ("applied to distant sounds"), emission angle, max polyphony. **No HRTF mentioned.** | **FACT** [Godot docs] |
| **Apple PHASE** | Apple's Physical Audio Spatialization Engine (iOS 15+), with geometry-aware spatial audio | **FACT (page did not fully render — verify details)** [Apple docs] |
| **Android Spatializer** (platform) | API exists (android.media.Spatializer). Details not retrieved. | **Evidence insufficient** |

**INFERENCE:**
- HRTF only helps on **headphones**. Since most mobile players use speakers or sound off (§C.9), HRTF is **a high-tier/headphone enhancement, not a dependency**.
- The cheapest robust approach is **engine panning + distance low-pass + occlusion low-pass via raycasts + reverb zones**, with **Steam Audio HRTF as an optional headphones toggle** if the CPU budget allows.
- Do not adopt Resonance for new work (it is archived).

## C.4 Occlusion / obstruction and proximity
- **FACT:** Steam Audio offers physics-based occlusion [GitHub]. Godot offers a distance low-pass and area bus redirection [Godot docs].
- **INFERENCE — affordable model:**
  - 1–3 raycasts per *important* emitter (entity, teammates' voices, omens) at 5–10 Hz, not per frame. Blocked rays → low-pass + attenuation. Per-room "portal" checks for doors.
  - **Proximity zones** (Dead Space Fear Emitter style): entity distance drives a *dread parameter* that moves the ambience mix, music layers, heartbeat haptic and fog density together. One parameter drives every channel.

## C.5 Monster sound design (signature omens)
- **FACT basis:** L4D anticipation cues; Dead Space distance-driven mix [§C.1].
- **INFERENCE — each body archetype gets an omen kit:**
  1. **Far omen** (10–30 m): an environmental sign that *could* be natural (a ferry horn, a ward bell, a hymn hum, radio squelch).
  2. **Near omen** (3–10 m): a signature texture unique to the entity (counting whispers, wet cloth drag, a reversed choir breath).
  3. **Law tell sound**: an audible confirmation when the entity obeys or breaks a Law, a learnable "click" of understanding.
  4. **Strike**: rare and short, always with consequence (`raw/stage3` pillar).
- Each omen has a **visual twin** (fog thickening, a light flicker, frost decals) and a **haptic twin** (§C.10).
- **Source ideas (INFERENCE, Inside/Dead Space-inspired):** record through objects (a hospital bedframe, a church bell with the clapper wrapped, a ferry hull, cassette tape slowed and stretched) for distinctive, cheap, ownable timbres.

## C.6 Breathing, heartbeat, ambience beds and silence
- **Breathing:** local player only, as a stamina and fear indicator (fades with sprint and proximity). **INFERENCE**
- **Heartbeat:** primarily **haptic** (works with sound off), with optional audio. **INFERENCE**, consistent with `raw/stage3` pillar 2.
- **Ambience beds:** 2–4 looping layers per area (sea, wind, building creak, distant town) plus **randomised one-shots** (Creepy Ambi Patch model, **FACT** [Dead Space]). The **sea never stops**, so its absence becomes a cue.
- **Silence as a tool:** **FACT** SH2/Yamaoka. **INFERENCE:** "the sea goes quiet" is a signature threat state. Duck the ambience bed to near-zero *before* major events, and pair it with a **visual twin** (fog freezing, gulls stopping) and a **haptic pause** (heartbeat stops) so sound-off players also feel it.

## C.7 Voice chat integration, ducking and proximity effects
- **FACT — Vivox:** "proximity-based 3D positional voice" plus 2D team channels. Platforms include iOS and Android. "Start for free with Unity Gaming Services". Enterprise pricing via sales. [Unity Vivox page]
- **FACT — Tencent GME** (used by PUBG Mobile): range (proximity) voice, 3D voice, echo suppression. [`raw/stage1_mobile.md` → Tencent docs]
- **Evidence insufficient:** Photon Voice and EOS Voice details (pages blocked or empty this session); Vivox PCU pricing and audio-tap/effect access.
- **INFERENCE — design:**
  - **Proximity voice is the main channel**, with **radio as a tool** (push-to-talk walkie: long-range, compressed, band-passed, with static that rises near the entity). This gives "voices in the dark" a fiction and a mechanic.
  - **Effects:** wall occlusion low-pass (re-use the §C.4 raycasts), room reverb send, radio band-pass (~300–3,000 Hz) + light distortion + squelch. **Feasibility depends on whether the chosen voice SDK exposes per-speaker audio streams to the engine's mixer.** That is a key engine/voice-stage check (**Evidence insufficient** now).
  - **Ducking:** voice ducks music and ambience by a few dB (sidechain). **Never duck entity omens** below audibility.
  - **The monster hears you:** use the voice activity level (VAD/RMS) as a noise emitter where Laws use sound. Always show a **"you are loud" mic meter** so the rule is fair and visible.
  - **Death/spectator:** dead players hear only static on the radio (Phasmophobia-style separation, **FACT** via `raw/stage3`). Keep it different by adding a fiction-specific twist (dead Wardens hear the *catalogue*), avoiding a straight copy.
  - **Safety:** per-player mute, push-to-talk or open-mic toggle, quick-chat pings for no-mic players (`raw/stage1_mobile.md`).

## C.8 Dynamic / adaptive music
- **FACT:** Dead Space Fear Emitters and a music range from subtle to "blaring dissonant cacophony" [Wikipedia; Designing Sound]. SH2 uses silence [Wikipedia].
- **INFERENCE — model:**
  - **Vertical layering** driven by the dread parameter: (0) no music, only the sea; (1) low drone; (2) pulse or texture; (3) dissonant layer; (4) chase.
  - **Stingers** only on *confirmed Law tells* and bindings (rewarding understanding), and **rarely** on threats, to avoid habituation (`raw/stage3`: startle habituates).
  - **Mostly non-melodic**, diegetic-adjacent (radio, organ, ferry horn tuned to the score's key).
  - **Binding finale:** a rising ritual layer built from the entity's own omen sounds.

## C.9 Mobile constraints
- **FACT — speakers and sound-off:** TapResearch 2022 says >91% play with sound off. Appington 2013 says 73% sound on but 3% headphones. They conflict. [`raw/stage3`]
- **FACT — formats (Unity):** PCM is easy on CPU. ADPCM gives 3.5x compression with more CPU and artefacts on music. Vorbis/MP3 have a quality slider. Load types are Decompress on Load, Compressed in Memory and Streaming. [Unity docs]
- **FACT — Godot:** max polyphony per player node cuts the oldest sounds [Godot docs].
- **FACT — FMOD licensing (2026-10-06):** **Indie: "Free or $2,000/title"**, "Available for budgets under $600k", "Free when company revenue <$200k". **Basic: $6,000/title** (budgets under $1.8M). **Premium: $18,000/title** (over $1.8M). Revenue means "total gross revenue / funding per year for the developer, before expenses", whole company. [fmod.com/licensing]
- **Evidence insufficient — Wwise 2026 pricing** (site returned 403). Wikipedia states it is free for non-commercial use and licensed for commercial use [Wikipedia: Wwise]. Check directly before the engine/middleware decision.
- **Evidence insufficient — mobile loudness standard.** I could not retrieve an official target this session (e.g., Sony's ASWG documents). Set a provisional integrated-loudness target in the audio stage and validate on phone speakers.
- **INFERENCE — mobile audio rules:**
  - **Voice limit:** ~24–32 simultaneous voices, with priority (omens > voice chat > teammates > footsteps > ambience one-shots). Virtualise distant sounds.
  - **Formats:** short SFX as ADPCM/PCM, decompressed on load. Ambience and music as Vorbis/Opus streamed or compressed in memory. Keep the audio memory budget per tier.
  - **Phone-speaker mix:** omen sounds must have **mid-high frequency identity** (1–4 kHz), because phone speakers lose sub-bass. Test every omen on a cheap Android speaker.
  - **Two mix presets:** *Headphones* (wide dynamics, HRTF option, quiet ambience) and *Speaker* (compressed, brighter omens, louder cue layer).
  - **Middleware choice (🔴 with engine):** built-in engine audio + Steam Audio is the cheapest. FMOD is free under the thresholds above and brings mature adaptive-music tools. Re-check thresholds if revenue grows.

## C.10 Haptics as audio substitute
- **FACT — Android:** "When it comes to haptic feedback on mobile devices, less is more." Clear, rich and buzzy categories. "Given the choice of buzzy haptics or no haptics for touch feedback, choose no haptics." Rich haptics need `VibrationEffect.Composition` primitives on fewer devices, so implement fallbacks. Check with `areAllPrimitivesSupported()` and `hasAmplitudeControl()`. Avoid legacy `createOneShot()`; use 10–20 ms signals. Co-design visual, audio and haptic. [Android haptics docs + principles]
- **FACT (page did not fully render — verify): iOS Core Haptics** offers CHHapticEngine, transient and continuous events, intensity and sharpness parameters, AHAP pattern files and audio-synced haptics, on iPhone 8 and later. [Apple Core Haptics docs]
- **FACT — GAG basic:** "Include toggle/slider for any haptics." [GAG]
- **INFERENCE — haptic language (keep it to ~6 patterns so it can be learned):**

| Pattern | Meaning | iOS (Core Haptics) | Android rich tier | Android basic tier |
|---|---|---|---|---|
| Heartbeat (slow → fast) | Entity proximity (dread parameter) | Paired transients, intensity by distance | Composition primitives | Subtle clear ticks or **none** (never buzzy) |
| Long low swell | Far omen | Continuous, low sharpness | Composition | None |
| Sharp double tick | Law tell confirmed | Two crisp transients | Primitive "click" | HapticFeedbackConstants |
| Stopped heartbeat | "The sea goes quiet" (major threat) | Absence after heartbeat | Absence | Absence |
| Static flutter | Radio / Channel 9 | Rapid low-intensity transients | Composition | None |
| Strong single thud | Strike / downed | High intensity transient | Primitive "thud" | Short clear effect |

## C.11 Accessibility (audio)
- **FACT — GAG:** basic: "Ensure no essential information is conveyed by sounds alone"; "Provide separate volume controls or mutes for effects, speech and background / music"; subtitles for important speech. Intermediate: replicate important audio information in text or visuals; captions for significant background sounds; speaker indication; customisable subtitle presentation. Basic: "Avoid flickering images and repetitive patterns". [GAG]
- **Evidence insufficient (not retrieved this session):** details of Fortnite's "Visualize Sound Effects" feature. It is commonly cited as the reference implementation of directional sound indicators. Verify before citing specifics.
- **INFERENCE — features:** sound-description captions ("[distant bell — left]", "[counting, behind you]"), an optional directional sound ring (§B.11), separate volume sliders (voice chat, NPC VO, SFX, music, ambience), mono-audio option, haptics slider, "speaker mode" mix, and a visual mic-loudness meter (fairness for the "monster hears you" systems).

## C.12 PROPOSED AUDIO DESIGN PILLARS (8) — 🟡 YELLOW

### 1. "Every Threat Has an Omen"
Each entity has a learnable far omen → near omen → strike ladder, plus a Law-tell sound.
- **Do:** make omens unique per body archetype; tune omens to survive phone speakers (1–4 kHz identity); keep strikes rare and consequential.
- **Don't:** use loud stingers on non-events; reuse one generic "monster growl"; let a strike happen with no prior omen except by explicit Law design.
- *Evidence:* L4D Dramatic Anticipation; Dead Space; startle habituation (`raw/stage3`).

### 2. "Silence Is a Cue"
The sea and ambience never stop, except when something terrible is near. Absence is information.
- **Do:** duck ambience before major events; pair silence with visual (fog freezes) and haptic (heartbeat stops) twins.
- **Don't:** fill every second with music; use silence randomly so it loses meaning.
- *Evidence:* Yamaoka on silence (SH2).

### 3. "The Monster Hears What You Do"
Voice, footsteps and tools are emitters the entity can perceive *when its Laws say so*. The rules are visible and fair.
- **Do:** show a mic-loudness meter; make surfaces read as loud or quiet; let players exploit noise (decoy a tape recorder).
- **Don't:** punish hidden or unknowable noise; make every entity hear voice (that would copy Phasmophobia).
- *Evidence:* Phasmophobia voice recognition; approved "Voices in the Dark" pillar.

### 4. "Voices Belong to the World"
Player voices are spatialised, occluded and radio-processed. The radio is a tool, not a free party line.
- **Do:** muffle through walls; band-pass radio with static that rises near the entity; duck music under speech; give no-mic players pings.
- **Don't:** duck omens under voice; ship without per-player mute and push-to-talk.
- *Evidence:* Vivox proximity voice; Tencent GME range voice; `raw/stage1_mobile.md` voice complaints.

### 5. "Three Channels for Every Threat"
Every critical audio cue has a visual twin and a haptic twin, with a full sound-off mode.
- **Do:** drive audio mix, music layers, fog density and heartbeat haptic from one dread parameter; caption important sounds with direction.
- **Don't:** convey essential info by sound alone; ship buzzy haptics on low-end Android (choose none instead).
- *Evidence:* TapResearch/Appington; GAG; Android haptics principles.

### 6. "The Coast Is Always Breathing"
The ambience beds sell place: sea, wind, gulls, rigging, distant foghorns, with randomised layers so maps never sound looped.
- **Do:** use 2–4 bed layers plus randomised one-shots per zone; record real coastal and building sources; make each map's bed distinct.
- **Don't:** use one loop per map; use stock sounds every horror game has (the generic "creepy drone").
- *Evidence:* Dead Space Creepy Ambi Patch and own-source recording.

### 7. "Analogue Tools Sound Analogue"
Tape, radio and film camera have tactile, period-correct sound that *carries information* (tape warble near the entity, the camera shutter as a Law-binding moment).
- **Do:** give instrument sounds diegetic distortion that scales with the dread parameter; make the binding moment sonically satisfying.
- **Don't:** use digital UI bleeps; overuse VHS glitch clichés (analog-horror trend risk).
- *Evidence:* Analog horror aesthetics; Control's lo-fi FBC materials.

### 8. "Built for the Phone in Your Hand"
Mobile-first mix and memory: speaker and headphone presets, strict voice limits, compressed streaming beds, HRTF as a bonus.
- **Do:** test every cue on a cheap phone speaker; prioritise voices; stream long audio; offer mono and separate volume sliders.
- **Don't:** rely on sub-bass or HRTF for critical cues; adopt archived spatializers (Resonance); let audio memory spike on low tier.
- *Evidence:* Unity compression docs; Godot polyphony; Steam Audio/Resonance status; GAG.

---

## Decisions this research feeds (for `24_DECISIONS_PENDING.md`)

| Proposed ID | Decision | Gate | Recommendation |
|---|---|---|---|
| D-ART | Art direction option (A/B/C) | 🔴 RED | Lean C on A's asset rules, fallback B. Run a look test first. |
| D-STORY | Story framework (catalogue-binding spine, silent avatars + NPC cast, Prologue–Ch3 outline) | 🟡 YELLOW | Adopt as working framework. Legal/IP check of names and SCP distance. |
| D-AUDIO-MW | Audio middleware (engine built-in + Steam Audio vs FMOD vs Wwise) | 🔴 RED (with D-05 Engine) | Decide with the engine. Verify Wwise 2026 pricing. |
| D-VOICE | Voice SDK (Vivox / GME / Photon / EOS / other) | 🔴 RED (with networking) | Must expose per-speaker streams for occlusion and radio FX. |
| D-AUDIO-PILLARS | 8 audio pillars | 🟡 YELLOW | Adopt. |

## Open questions / Evidence gaps
1. Phasmophobia "Conduits": unverified.
2. Wwise 2026 pricing and limits: unverified (403).
3. Whether voice SDKs expose per-speaker PCM for custom DSP (Vivox, GME, Photon, EOS): unverified.
4. Arm Mali best-practice specifics: unretrieved. Profile on real devices.
5. RE Village iPhone sales: unretrieved.
6. Mobile loudness target standard: unretrieved.
7. Fortnite Visualize Sound Effects specifics: unretrieved.
8. Trademark availability of "Hollow Laws", "Hollow", "Warden", "Marrow Coast": not checked.
9. Unreal mobile HRTF CPU cost; Android Spatializer behaviour: unretrieved.

---

# D. SOURCE LIST

**Fetched this session (2026-10-06)**
- Control (video game) — https://en.wikipedia.org/wiki/Control_(video_game)
- SCP Foundation — https://en.wikipedia.org/wiki/SCP_Foundation
- SCP Wiki Licensing Guide — https://scp-wiki.wikidot.com/licensing-guide
- The Exit 8 — https://en.wikipedia.org/wiki/The_Exit_8
- 规则怪谈 (Rules horror) — https://zh.wikipedia.org/wiki/规则怪谈
- Liminal space (aesthetic) — https://en.wikipedia.org/wiki/Liminal_space_(aesthetic)
- Analog horror — https://en.wikipedia.org/wiki/Analog_horror
- Lobotomy Corporation — https://en.wikipedia.org/wiki/Lobotomy_Corporation
- Kentucky Route Zero — https://en.wikipedia.org/wiki/Kentucky_Route_Zero
- Pathologic 2 — https://en.wikipedia.org/wiki/Pathologic_2
- Folk horror — https://en.wikipedia.org/wiki/Folk_horror
- Dredge — https://en.wikipedia.org/wiki/Dredge_(video_game)
- Iron Lung — https://en.wikipedia.org/wiki/Iron_Lung_(video_game)
- The Lighthouse (2019) — https://en.wikipedia.org/wiki/The_Lighthouse_(2019_film)
- Silent Hill 2 — https://en.wikipedia.org/wiki/Silent_Hill_2
- Alan Wake — https://en.wikipedia.org/wiki/Alan_Wake
- Alan Wake 2 — https://en.wikipedia.org/wiki/Alan_Wake_2
- Phasmophobia — https://en.wikipedia.org/wiki/Phasmophobia_(video_game)
- Phasmophobia 2026 roadmap (Escapist) — https://www.escapistmagazine.com/news-kinetic-reveals-phasmophobia-2026-roadmap-features/
- Phasmophobia voice recognition (Kinetic Games) — https://kineticgames.co.uk/blog/phasmophobia-voice-recognition-update
- Dead by Daylight — https://en.wikipedia.org/wiki/Dead_by_Daylight
- DBD Archives (wiki.gg) — https://deadbydaylight.wiki.gg/wiki/Archives
- Destiny Grimoire — https://www.destinypedia.com/Grimoire
- The Outlast Trials — https://en.wikipedia.org/wiki/The_Outlast_Trials
- Uncanny valley — https://en.wikipedia.org/wiki/Uncanny_valley
- Tinwell, Grimshaw & Williams, *Uncanny behaviour in survival horror games* (PDF) — https://vbn.aau.dk/ws/files/63140720/Uncanny_behaviour_in_survival_horror_games.pdf
- Valve, *Illustrative Rendering in Team Fortress 2* (NPAR 2007) — https://steamcdn-a.akamaihd.net/apps/valve/2007/NPAR07_IllustrativeRenderingInTeamFortress2.pdf
- Little Nightmares — https://en.wikipedia.org/wiki/Little_Nightmares
- Inside — https://en.wikipedia.org/wiki/Inside_(video_game)
- GDC Vault, *Low Complexity, High Fidelity: The Rendering of INSIDE* — https://www.gdcvault.com/play/1023002/Low-Complexity-High-Fidelity-INSIDE
- Sky: Children of the Light — https://en.wikipedia.org/wiki/Sky:_Children_of_the_Light
- Genshin Impact — https://en.wikipedia.org/wiki/Genshin_Impact
- Resident Evil Village — https://en.wikipedia.org/wiki/Resident_Evil_Village
- Dead Space (2008) — https://en.wikipedia.org/wiki/Dead_Space_(2008_video_game)
- Designing Sound, *All about the sound of Dead Space* — https://designingsound.org/2009/06/all-about-the-sound-of-dead-space/
- Unreal Engine, mobile performance guidelines — https://dev.epicgames.com/documentation/en-us/unreal-engine/performance-guidelines-for-mobile-devices-in-unreal-engine
- Unreal Engine, spatialization overview — https://dev.epicgames.com/documentation/en-us/unreal-engine/spatialization-overview-in-unreal-engine
- Unity URP, configure for better performance — https://docs.unity3d.com/6000.0/Documentation/Manual/urp/configure-for-better-performance.html
- Unity Audio Spatializer SDK — https://docs.unity3d.com/Manual/AudioSpatializerSDK.html
- Unity audio compression formats — https://docs.unity3d.com/Manual/AudioFiles-compression.html
- Godot volumetric fog — https://docs.godotengine.org/en/stable/tutorials/3d/volumetric_fog.html
- Godot environment and post-processing — https://docs.godotengine.org/en/stable/tutorials/3d/environment_and_post_processing.html
- Godot GPU optimisation — https://docs.godotengine.org/en/stable/tutorials/performance/gpu_optimization.html
- Godot AudioStreamPlayer3D — https://docs.godotengine.org/en/stable/classes/class_audiostreamplayer3d.html
- Android texture optimisation — https://developer.android.com/games/optimize/textures
- Android haptics overview — https://developer.android.com/develop/ui/views/haptics
- Android haptics design principles — https://developer.android.com/develop/ui/views/haptics/haptics-principles
- Apple Core Haptics (page did not fully render) — https://developer.apple.com/documentation/corehaptics
- Apple PHASE (page did not fully render) — https://developer.apple.com/documentation/phase
- Apple HIG Accessibility — https://developer.apple.com/design/human-interface-guidelines/accessibility
- Game Accessibility Guidelines (full list) — https://gameaccessibilityguidelines.com/full-list/
- FMOD licensing (text from site bundle) — https://www.fmod.com/licensing
- Steam Audio (site) — https://valvesoftware.github.io/steam-audio/
- Steam Audio (GitHub) — https://github.com/ValveSoftware/steam-audio
- Resonance Audio (GitHub, archived) — https://github.com/resonance-audio/resonance-audio
- Audiokinetic Wwise (Wikipedia) — https://en.wikipedia.org/wiki/Audiokinetic_Wwise
- Unity Vivox — https://unity.com/products/vivox-voice-chat
- Fortnite Battle Royale (Wikipedia; no accessibility info found) — https://en.wikipedia.org/wiki/Fortnite_Battle_Royale

**Attempted, failed or blocked (claims marked Evidence insufficient)**
- Wwise pricing — https://www.audiokinetic.com/en/pricing/ (403)
- Arm Mali GPU Best Practices — https://support.arm.com/documentation/101897/latest/ (JS shell only)
- Photon Voice docs — https://doc.photonengine.com/voice/current/getting-started/voice-intro (bot check)
- EOS Voice docs — https://dev.epicgames.com/docs/game-services/voice (empty)
- Fortnite news, Visualize Sound Effects — https://www.fortnite.com/news/fortnite-visualize-sound-effects (403)
- DBD fandom Archives — https://deadbydaylight.fandom.com/wiki/Archives (402)
- TV Tropes Rules Horror (403); Know Your Meme Rules Horror (connection reset)
- Unity Genshin case study (404); Android overdraw page (404); Apple Metal GPU perf page (404); UE mobile lighting page (empty)
- Android Spatializer reference (content not rendered)

**Carried over from earlier research passes (see those files for full citations)**
- TapResearch sound preferences — https://blog.tapresearch.com/how-sound-preferences-impact-player-engagement
- Appington / TouchArcade 2013 — https://toucharcade.com/2013/11/05/73-of-mobile-gamers-play-with-the-sound-on/
- Booth, Valve L4D AI Systems (GDC 2009) — https://cdn.fastly.steamstatic.com/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf
- Designing Sound, Don Veca interview — https://designingsound.org/2009/09/24/interview-with-don-veca-audio-director-for-dead-space-extraction/
- PUBG Mobile device range (GDC 2023) — https://gdcvault.com/play/1028709/LIGHTSPEED-STUDIOS-Developer-Summit-PUBG ; https://www.pocketgamer.biz/pubg-mobile-co-developer-discusses-optimising-unreal-for-thousands-of-phone-types/
- Tencent GME voice — https://intl.cloud.tencent.com/document/product/607/50220
- `raw/stage1_mobile.md` (The Ghost, PUBG Mobile tiers, voice complaints); `raw/stage3_horror_design.md` (fear research, Tinwell, Identity V)
