# 03 — Horror Design & Pillars

**Stage:** 3 · **Date:** 2026-10-06 · **Gate:** 🟡 YELLOW (pillars are shown to you; you can approve or change them)
**Full evidence and source list:** `raw/stage3_horror_design.md`
(The brief also asked for `HORROR_DESIGN_PILLARS.md`; this file serves both purposes.)

---

## 1. Core findings

| # | Finding | Label | Key source |
|---|---|---|---|
| 1 | Enjoyment follows an **inverted U** against fear. Players enjoy moderate, *fluctuating* fear most, not maximum terror. | FACT | Andersen et al. 2020, *Psychological Science* (n=110 haunted-house visitors with heart-rate monitors) |
| 2 | **Anticipation beats shock.** Valve built Left 4 Dead around "dramatic anticipation". Anxiety centres on *uncertain* threat. | FACT | Booth GDC 2009 (Valve PDF); Grupe & Nitschke 2013 |
| 3 | **Unexpected scares give the largest physical response**, but startles fade with repetition. Mixing many scare types *blunts* the response. | FACT | Tashjian et al. 2022 |
| 4 | **Co-op does not reduce fear; it changes what players fear.** Friends raise overall arousal ("fear contagion"). Co-op Dark Pictures players were *more* stressed because they also feared for their partner. | FACT | Tashjian 2022; Andersen 2026 *Emotion*; Marak et al. 2024 (HICSS) |
| 5 | **Co-op also produces laughter.** People laugh after a scare once they judge it harmless. | FACT | Hye-Knudsen et al. 2024 |
| 6 | **Separation is the strongest co-op fear lever.** Left 4 Dead's special infected exist to "make players fear becoming separated". | FACT | Booth 2009 |
| 7 | **The monster must sense honestly.** Alien: Isolation uses an all-knowing director plus an alien limited to its own senses, with a "menace gauge" and behaviours that unlock over time. | FACT | Tommy Thompson analyses (Game Developer) |
| 8 | **Death and long monster exposure *release* fear.** Repeated hide-and-seek makes players impatient rather than afraid. | FACT (designer testimony) | Thomas Grip (Frictional); Kotaku on SOMA |
| 9 | **Static scares get memorised.** Replayability comes from "structured unpredictability": randomness inside designed limits, with no repeats. | FACT | Booth 2009 (AIIDE) |
| 10 | **Mobile works against horror audio and darkness.** 91% play with sound off (TapResearch 2022), yet only 3% used headphones (Appington 2013); the sources conflict. Multiplayer session median is about 10 minutes. 53% play in bed. | FACT (conflicting / old) | GameAnalytics 2025; MocoSpace 2012 |
| 11 | **Uncanny wrongness** (lip-sync that doesn't match, a frozen upper face) rated *most* frightening. | FACT (clip-rating study) | Tinwell et al. |
| 12 | Players described interactive fear as feeling "helpless, hunted, overwhelmed". **Interactivity is the #1 cause of fear in games.** | FACT | Lynch & Martins 2015 |

## 2. Answers to the five questions

**What creates genuine fear?**
- Anticipating an uncertain but credible threat.
- Vulnerability and lack of control.
- Rare, legitimate surprise attacks.
- The unknown: heard but not seen.
- A monster that senses honestly.
- Social stakes: being separated, a friend in danger, voices going silent.
- Oscillating (not constant) arousal.
- Uncanny wrongness.

**What creates cheap frustration?**
- Trial-and-error death loops.
- Omniscient or random AI.
- Invisible leashes and teleporting monsters.
- Constant intensity, or long dead time.
- On mobile: fiddly chase controls, cues that are audio-only, losing progress to an interruption.

**What makes players laugh instead of scared?**
- A harmless or trivial threat.
- A startle with nothing after it.
- Physics jank.
- Watching a friend panic from safety.
- A monster seen too much, or stuck on geometry.

**What makes horror repetitive?**
- Scares and spawns in fixed places.
- Startles that players have got used to.
- Repeated hide-and-seek.
- A monster whose behaviour can be fully learned.
- Death and retry.

**What makes horror replayable?**
- Structured unpredictability.
- An adaptive director.
- A monster that changes per run and has to be deduced.
- Social stories that emerge from voice.
- Escalating, "learning" monsters.
- Risk and reward that let each player choose how much fear to take on.

## 3. The design tension we must resolve

**Authored versus systemic.** The best single-player horror is authored and slow-burn (Frictional). Replayable co-op needs systems (Valve). Recommended resolution (INFERENCE, 🟡): **designers author the building blocks** (rooms, scare events, monster "moves", story beats), and **a director combines them under constraints** each match. A thin authored story layer sits across matches.

**Comedy versus fear.** We will not prevent laughter, and we shouldn't try. The goal is **"laugh, then pay"**: the comic release makes noise, and noise has consequences.

---

## 4. HORROR DESIGN PILLARS (proposed, 🟡 for your approval)

There were 12 candidate pillars in the raw research. They are merged here into **8 pillars**: fewer pillars are easier to enforce.

### P1 — Dose, Don't Flood
An **adaptive tension director** runs build-up, peak, fade and relax cycles, two to four per 15-minute match, then a finale. It tracks every player's stress and responds to the *most*-stressed player.
- **Do:** Peaks of a few seconds, real valleys, scripted finale beats that skip the adaptive pacing.
- **Don't:** Hold maximum threat for minutes. Follow a fixed timeline.
- *Evidence: Andersen 2020; Booth 2009 · Confidence: High*

### P2 — Dread Over Jolt
Every threat has a recognisable **omen** (sound, light, haptic). Real jump scares are rare, vary in timing, and **always have consequences**.
- **Don't:** Put scripted scares in fixed spots, or use loud stings in place of an actual threat.
- *Evidence: Booth; Hitchcock; Tashjian; Grip · Confidence: High*

### P3 — Together Is Safer, Apart Is Necessary
Objectives **reward splitting up**: parallel puzzles, clues only a lone player can perceive, two-room mechanisms. The monster **hunts stragglers**. Regrouping feels like relief.
- **Don't:** Use invisible leashes, or let staying in a clump always be optimal.
- *Evidence: Booth; Phasmophobia; Marak 2024 · Confidence: High*

### P4 — Voices in the Dark
- Proximity voice with occlusion. Long-range radios are scarce, and **the monster's presence jams them**.
- The monster **hears loud voices** (opt-in and tunable). Laughter is noise.
- A full **ping and auto-callout system** means voice is never required.
- Dead players become **degraded signals**, not silence.
- **Don't:** Punish noisy rooms with false triggers. Allow free, perfect global chat.
- *Evidence: Phasmophobia, Lethal Company, Left 4 Dead callouts · Confidence: Medium-High (mobile mic adoption needs testing)*

### P5 — An Honest Predator
- **Two brains:** an all-knowing *director* sets pacing; the *monster* senses only through sight cones, graded hearing and light.
- Its states are **readable** through sound and animation.
- Behaviours **unlock** across a match ("it learned your hiding spot").
- It never teleports into view, never has perfect knowledge, and always leaves counterplay (hide, distract, stun, break line of sight).
- *Evidence: Alien: Isolation; Granny reviews; Labyrinthine complaints · Confidence: High*

### P6 — Imagine More, Show Less (without pitch black)
- Fear comes from **information limits**, not darkness alone: narrow light cones, fog, occlusion, sound-only presence, unreliable instruments, partial sightings.
- The monster's full form is rare.
- There is a brightness calibration screen; nothing depends on near-black pixels that disappear in daylight.
- *Evidence: Lynch & Martins; Grip; mobile glare inference · Confidence: High in principle, Medium for mobile execution*

### P7 — Down, Not Out
- Downed state, then bleed-out, then team rescue, with **escalating cost**: fewer revives, the monster "marks" you, injuries persist.
- The dead become **echoes** with limited, meaningful influence.
- No gory death cameras (they release tension); no instant game-over and reload.
- *Evidence: Grip; Booth; R.E.P.O. and Escape the Backrooms complaints · Confidence: High*

### P8 — Structured Unpredictability, Built for the Phone
- Authored blocks, shuffled per run. The **monster's ruleset changes each match** and must be *deduced*. Rare "legend" events exist.
- Mobile-native: every threat cue goes through **audio, visual and haptic channels**.
- Matches run 15 minutes.
- **Disconnect tolerance:** a short-term AI stand-in plus rejoin.
- Fear comes from **decisions, not dexterity**.
- An "uncanny over gory" art rule: fidelity spent on light and wrongness, not gore volume.
- *Evidence: Booth; Phasmophobia; GameAnalytics; DBD Mobile touch review; Tinwell · Confidence: Medium-High*

---

## 5. Horror intensity — a 🔴 decision deferred to the concept gate
The pillars work at any gore level, so intensity is a separate choice. Two broad paths:
- **"Teen-plus dread":** psychological and supernatural, implied violence, aiming for roughly a PEGI 12–16 / ESRB T rating.
- **"Mature":** explicit gore, PEGI 18 / ESRB M.

This changes audience size, ad and user-acquisition channels, and store featuring. Ratings bodies (PEGI, ESRB, IARC) are researched in the IP and licensing stage. **Recommendation, provisional:** teen-plus dread. The research says gore is not what scares people.

## 6. Open questions to answer in the vertical slice
1. Does a 4-player mobile lobby stay scary with P3 and P4 in place, or does it become pure comedy?
2. Mic adoption and false-trigger rates for voice detection on phone mics in real rooms.
3. How readable dark scenes are on phones in bright rooms. No research exists; test it on devices.
4. Whether first person causes motion discomfort on mobile for this game, and how chase usability works on touch.
