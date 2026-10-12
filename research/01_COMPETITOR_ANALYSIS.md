# 01 — Competitor Analysis

**Stage:** 1 (Competitor Landscape) · **Date:** 2026-10-06 · **Gate:** 🟢 GREEN (information only)
**Detail and full citations:** `raw/stage1_mobile.md`, `raw/stage1_coop_pc.md`, `raw/stage1_asymmetric.md`

Labels: **FACT** (sourced; URL in the raw files) · **INFERENCE** (our reasoning) · **Evidence insufficient**.

---

## 0. Method and limits

- **Store data** (Google Play, App Store via the iTunes API, Steam review API, SteamCharts) was pulled live on 2026-10-06. Steam was mid-Autumn Sale, which inflates some player counts (e.g. Outlast Trials).
- **Complaint themes** come from keyword-tagging recent reviews: up to 500 App Store reviews per mobile game, and 300 positive plus 300 negative Steam reviews per PC game. Treat them as **directional signals, not measurements**.
- **Reddit was blocked** for automated research. Community voice comes from store reviews, which are the primary player voice, plus press and official posts.
- SteamDB returned HTTP 403, so SteamCharts was used for player counts. Several publisher pages also blocked fetching. **Any number destined for investor or greenlight material must be re-checked in a browser.**
- **Evidence insufficient** across the board:
  - exact mobile downloads and revenue (Play shows bands only; AppMagic and Sensor Tower are estimates)
  - The Ghost's network stack and match length
  - Horrorfield's real bot ratio
  - official match lengths for most games

---

## 1. The landscape in one table

| Game | Platform | Players | Format | Scale signal (FACT, 2026-10-06) | Money model | Status / trend |
|---|---|---|---|---|---|---|
| **The Ghost** (Gameplier Ltd) | Android, iOS | up to 5 | Co-op escape plus a player-ghost mode, with PvPvE ranked | Play 10M+, 3.9★ (154K); iOS 3.91★ | Ads (incl. interstitials) + IAP (XP, perks, skins) | No build between Jan 23 and Aug 11 2026 (about 6.5 months) |
| **DEVOUR** (Straight Back, 2 people) | PC/Mac (+GeForce NOW streaming) | 1–4 | Co-op ritual escape | Steam 90.5% of 88K; ~670 avg CCU | $9.99 + supporter DLC | About one map per year; next map due 2027 |
| **Phasmophobia** (Kinetic) | PC, PS5, Xbox, PS VR2 | 1–4 | Co-op investigation (identify the ghost) | 94.4% of 840K; ~8.7K avg CCU; 25M+ copies (dev-reported) | $19.99, no store | Still in Early Access after 6 years; 1.0 slipped to H2 2027; May 2026 update review-bombed (~25% positive) |
| **Lethal Company** (solo dev) | PC | 1–4 | Co-op scavenging toward a quota | 97% of 511K; peak 239K → ~2.7K avg | $9.99 | Major updates 9–10 months apart; modding keeps it alive |
| **R.E.P.O.** (semiwork) | PC | 1–6 | Physics extraction | 96% of 427K; peak 267K → ~17K avg | $9.99; cosmetics **earned, not sold** | Photon stack; console planned |
| **Content Warning** (Landfall) | PC + consoles (2026) | 1–4 | Film monsters for views | 93.8% of 164K; ~700 avg | $7.99 (launched free for 24h → 6.2M claims) | Seen by players as under-supported |
| **The Outlast Trials** (Red Barrels) | PC, PS, Xbox | 1–4 (+PvP Invasion) | Stealth co-op trials | Record ~94.5K CCU at 90% off (Oct 2026) | $39.99 + cosmetic DLC + seasons | Removing mods and adding PvP caused a backlash |
| **Identity V** (NetEase) | iOS, Android, PC | 1v4 | Asymmetric | ~$880M lifetime (AppMagic est.); revenue 44% CN, 38% JP, 9% US | F2P gacha cosmetics, crossovers, esports | Recent US iOS reviews ≈1.85★ (AI-art backlash, prices) |
| **Dead by Daylight** (Behaviour) | PC, consoles | 1v4 (+2v8) | Asymmetric | 70M lifetime players; Steam record of 169K in May 2026 | Paid + 51 DLCs + Rift pass | Growing in year 10. **DBD Mobile shut down 2025-03-20** |
| **PUBG Mobile** (Tencent) | Android, iOS | squads | Battle royale (polish benchmark) | 1B+ Play; 48.7M reviews | Pass + cosmetics + Prime sub | Major version about every 2 months; recent reviews 2.65★ (crashes after updates) |

Further games and their findings are in the raw files:
- **Mobile:** Eyes (100M+), Granny (500M+), Ice Scream, Evil Nun, Specimen Zero, Death Park, Mimicry (10M+), Horrorfield (10M+), The Baby in Yellow (100M+), Poppy Playtime (paid, about 1M), Cursed House MP (10M+), plus small Lethal Company and R.E.P.O. clones.
- **PC co-op:** Demonologist, Ghost Exorcism Inc., Labyrinthine, Pacify, In Silence, Forewarned, Escape the Backrooms; 2026 breakouts Shift At Midnight, MIMESIS and YAPYAP.
- **Asymmetric:** Texas Chain Saw, Evil Dead, Friday the 13th, Killer Klowns, Project Winter, VHS, Propnight, Carnival Hunt (2026), Halloween: The Game (Sept 2026).

---

## 2. Per-title findings that matter

### 2.1 The Ghost — the closest direct competitor
- **FACT (store listing and patch notes):**
  - Up to 5 players, voice chat.
  - Maps: Hospital (escape), School (rescue students), Cursed Apartments (an anomaly-spotting elevator in the style of *The Exit 8*) and Slaughterhouse (Phasmophobia-style thermometer and evidence).
  - A perk tree that includes **premium perks**.
  - Revive mechanic: "reviving a dead teammate will sacrifice you".
  - Ranked changed from PvE to **PvPvE** in Oct 2025.
  - Trust-factor reporting.
  - An "Easy (no ghosts)" mode.
- **FACT, what players hate** (from iOS negative reviews):
  - Room creation and joining friends fail: "server unreachable", "we spend 2 hours… decided to delete it".
  - **Ads mid-run that disconnect you from the room.**
  - Too few maps.
  - Unclear objectives, so new players turn to YouTube.
  - Anomaly-spotting logic that feels unfair.
  - Desync.
  - No cloud save.
- **FACT, what players love:** being scared with a partner on voice, and visuals that feel realistic.
- **INFERENCE:** The Ghost proves people want this game on mobile (10M+ downloads). Its execution gaps are exactly what we would attack: networking, ads, content cadence and onboarding. It borrows freely from Phasmophobia and The Exit 8, so its identity is diffuse.

### 2.2 DEVOUR
- **FACT:**
  - Find and burn 10 ritual items while a possessed cultist escalates with each one.
  - The UV flashlight stun recharges.
  - Downed players are revived by teammates; the team loses if everyone is down.
  - Matches run "up to an hour".
  - The developer has shipped about one map a year.
- **FACT, what players hate:**
  - Repetition (58 of 300 negative reviews).
  - Unfair late-game difficulty: "not a very scary game, it's just a hard game".
  - No tutorial or objective list.
  - Desync, and being killed "through a WALL".
- **INFERENCE:** Escalation tied to progress is a strong structure. Using the same 10-item loop on every map, with no onboarding, is the weakness.

### 2.3 Phasmophobia
- **FACT:**
  - 7 evidence types, about 30 ghost types (each identified by a unique trio of evidence), 17 maps, 5 difficulty tiers plus custom difficulty.
  - **Vivox proximity voice** with about 20 m range; the walkie-talkie works as global chat.
  - **Loud mic input during a hunt attracts the ghost.**
  - Voice recognition (offline **VOSK** on console) drives the Spirit Box and Ouija board, with a **text fallback**.
  - Dead players can hear the living, but not the reverse.
- **FACT, problems:**
  - Six years in Early Access.
  - Update regressions (the May 2026 Player Character Update).
  - Connection bugs (59 of 300 negative reviews).
  - Toxic public lobbies.
  - Repetition once players have memorised each ghost's tells.
- **INFERENCE:** Identifying the monster through deduction is the deepest retention loop in the genre. Its weakness is the ending: you identify the ghost, then leave. Ghost Exorcism Inc. and Forewarned add an escalating exorcism finale to fix this.

### 2.4 Lethal Company / R.E.P.O. / Content Warning (the "friendslop" wave)
- **FACT:**
  - All three are cheap ($8–10), PC-only and built on proximity voice.
  - Each had a huge spike and then a 90–99% drop in concurrent players within 6–18 months (Lethal Company 239K → 2.7K; Content Warning 63K → 0.7K).
- **FACT, R.E.P.O.:**
  - Runs on Photon PUN, Photon Voice and Photon Cloud, and scaled to hundreds of thousands of concurrent players. Physics sync was "the primary challenge".
  - Revive by carrying a dead teammate's **head** to extraction.
  - Cosmetics are found during runs, not sold.
- **FACT, Lethal Company:**
  - A day lasts 700 seconds (11 min 40 s of real time).
  - Instant-death monsters have no counterplay.
  - No progression carries across runs.
- **FACT, shared complaints:**
  - Solo play doesn't work.
  - Dead players are bored.
  - Cheaters in public lobbies (R.E.P.O.).
  - No tutorial.
- **INFERENCE:** These games became **comedy with horror trappings**. They show that proximity voice plus physics produces viral clips, and that this kind of game does not keep players unless it has depth or a steady flow of content.

### 2.5 The Outlast Trials
- **FACT:**
  - Stealth only, no combat.
  - A between-run hub, cosmetics and perks.
  - Seasonal live ops with named villains.
  - **A record 94.5K concurrent players came only after its first 90%-off sale.**
  - Load times of 5–12 minutes are a complaint.
  - Removing mod support and adding PvP Invasion caused a backlash.
- **INFERENCE:** There is a very large latent audience for co-op horror that price unlocks. Adding PvP to a PvE horror game splits the community.

### 2.6 Identity V / Dead by Daylight / the asymmetric graveyard
- **FACT:**
  - Asymmetric horror has two winners: DBD, which got there first and has 10 years of content, and Identity V, which runs on NetEase-scale gacha in China and Japan.
  - Licensed rivals died within 1–3 years: Texas Chain Saw (support ended May 2025), Evil Dead (delisted May 2025), Friday the 13th (servers off Dec 2024), VHS, Propnight. Killer Klowns and Carnival Hunt lost most of their players within months.
  - **DBD Mobile failed even with the genre's biggest brand.** Its review cited clumsy touch controls, tiny skill-check tap targets and long loads.
  - Behaviour targets about a **60% kill rate** to keep the killer frightening.
  - The 2v8 mode produced killer queues of 5–30 minutes because the two roles are needed in a fixed ratio.
- **INFERENCE:**
  - Horror fades as players master the game, and asymmetric play turns competitive and "sweaty".
  - Matchmaking needs roughly 1,000–2,000 concurrent players per region at the daily low point. This is our own back-of-envelope estimate; no published figure exists.

### 2.7 PUBG Mobile — the polish benchmark (not a horror reference)
- **FACT:**
  - Supports 22K+ device models.
  - Graphics quality and **frame rate** are separate settings, with 90/120 fps on whitelisted devices.
  - Fully movable and resizable HUD; gyroscope controls.
  - Team voice plus **proximity voice** via Tencent GVoice/GME.
  - ACE anti-cheat plus device bans.
  - Store install of about 1 GB, with optional resource packs (about 500 MB low-spec or 1 GB HD) and a content manager where unused packs can be deleted.
  - An 8-week pass and a major version about every 2 months.
  - Built on **Unreal Engine 4**.
  - GDC 2023 talk on its performance principles: "loading less, drawing less, lightweight rendering, ticking smoothly", plus temperature monitoring.
- **FACT, its own failures:**
  - Crashes after updates, even on capable phones.
  - Mic bugs every update.
  - Account recovery problems.
  - Players dislike the hidden bots.
- **INFERENCE:** We should match its settings depth. We can beat it on regression QA after updates and on labelling bots honestly.

---

## 3. Cross-game synthesis

### 3.1 What players LOVE (FACT, consistent across sources)
1. **Being scared together on voice.** "Friends" is the #1 keyword in positive reviews for every co-op title studied, mobile and PC.
2. **Comedy from proximity voice and physics.** It drives virality (R.E.P.O., Lethal Company, Content Warning, Mimicry).
3. **Deduction and mastery depth** (Phasmophobia's evidence "iceberg", Shift At Midnight's ID checks).
4. **A fair, readable monster** ("Granny doesn't teleport").
5. **Atmosphere and audio** (Outlast, Death Park, Eyes).
6. **Low price, or free with fair monetisation.**
7. **Lore, collectibles and multiple endings** (Baby in Yellow, Eyes, Identity V).

### 3.2 What players HATE (FACT, ranked by how often it recurs)
1. **Bugs, desync, disconnects, and being unable to join friends.** This is the #1 negative theme on mobile and PC alike.
2. **Ads during a run**, especially ones that disconnect you (mobile only, very common).
3. **Repetition and content droughts** (gaps of 6–10 months are common).
4. **Solo play that doesn't work** (every PC co-op game).
5. **No tutorial or unclear objectives** (The Ghost, DEVOUR, Lethal Company, Escape the Backrooms).
6. **AI that feels omniscient, and instant deaths with no counterplay** (Labyrinthine, DEVOUR, Lethal Company, R.E.P.O.).
7. **Toxic public lobbies and cheaters.**
8. **Boredom after dying** (R.E.P.O., Cursed House, Escape the Backrooms).
9. **Updates that make the game worse** (Phasmophobia, PUBG Mobile, Outlast).
10. **Lost progress and failed account recovery** (mobile: Identity V, Horrorfield, Granny, PUBG Mobile).
11. **Pay-to-win and gacha pricing**, plus suspected AI-generated art or voices (Identity V, Ice Scream, Outlast).
12. **Clumsy touch controls** (DBD Mobile, Granny 3's joystick).

### 3.3 What players ASK developers to fix (FACT)
- Reliable invites and rooms, friend lists, and cross-region play with friends.
- No ads during a match, or none at all.
- Cloud save and account linking.
- More, and *distinct*, maps and monsters at a steady pace.
- Ways to counter the monster (stun, hide, distract, break free).
- Solo balancing or AI teammates.
- Tutorials and objective lists.
- Settings for FOV, frame-rate cap, joystick tuning, HUD layout and controller support.
- XP on a loss; PvE progression kept separate from PvP.
- Voice recognition that actually registers, with visible feedback.

### 3.4 What makes players RETURN (FACT where cited, otherwise INFERENCE)
- Content drops and seasonal events. Every spike in concurrent players lines up with one.
- A regular friend group on a nightly call.
- Mastery ladders: difficulty tiers, prestige, weekly challenges.
- Earned cosmetics (R.E.P.O.'s boxes found during runs).
- Deep discounts (Outlast).
- Crossplay bringing in new friends.

### 3.5 What makes players QUIT (INFERENCE grounded in the evidence)
- **A failed first co-op session.** This is the sharpest churn moment in The Ghost's reviews.
- An ad breaking a tense moment.
- Discovering that "multiplayer" means bots.
- Seeing everything there is to see (about 4–20 hours in friendslop games).
- A broken update.
- Unfair deaths repeating.
- Long idle time after dying.
- Overheating and very large installs.

### 3.6 Market structure (INFERENCE)
- **Mobile horror's volume** comes from cheap, single-player, ad-funded "escape the stalker" games, many of them aimed at children (Granny 500M+).
- **Mobile online co-op horror tops out around the 10M+ download band.** No 2025–26 mobile co-op horror hit above that band was found.
- **No leading PC co-op horror game has an official native mobile version.** Lethal Company's mobile listing was a scam clone. Mobile players currently get this genre through Roblox and small clones.
- This is a **real gap**: the demand is proven (10M+ downloads for The Ghost, 1M+ each for the clones, high ratings), and nobody serves it at a high level of quality.
- Gaps are not automatically opportunities, though. Reasons the gap may exist:
  1. Mobile ARPU for co-op horror is unproven outside China and Japan.
  2. Voice and audio are weaker on phones.
  3. Making horror work in short sessions is hard.
  4. The technical cost of real-time 3D co-op on fragmented Android hardware is high.

---

## 4. What we can do better (ranked by evidence strength)

| # | Opportunity | Evidence | Confidence |
|---|---|---|---|
| 1 | **Friends-first networking that works the first time**: one-tap invite links, party codes, a backend that survives the host leaving, reconnection | The Ghost's #1 complaint; Backrooms Co. "host leaves = room dead"; disconnects are the top theme on PC | High |
| 2 | **No ads during a run, ever.** Cosmetic and pass monetisation | Ad complaints in 8+ mobile titles; Baby in Yellow's sentiment improved when ads became optional | High |
| 3 | **Solo and duo as first-class modes** (scaling plus clearly labelled AI teammates) | Complaints in every PC co-op game; Horrorfield's hidden bots as the counter-example | High |
| 4 | **Dead players stay involved** (a ghost role that can still affect the match) | R.E.P.O., Cursed House, Escape the Backrooms complaints | High |
| 5 | **A monster that reads its environment and senses honestly, with counterplay** | "Granny doesn't teleport"; Labyrinthine "always knows"; Alien: Isolation | High |
| 6 | **Onboarding and objective clarity** | The Ghost, DEVOUR, Lethal Company, Escape the Backrooms | High |
| 7 | **Touch-first controls plus a PUBG-level settings menu** | DBD Mobile review; Granny 3 joystick; Poppy FOV requests | High |
| 8 | **Replay through deduction and systemic variety, not level count** | Phasmophobia's longevity; "copy-pasted" complaints about Escape the Backrooms | Medium-High |
| 9 | **A predictable content cadence** (roughly 8 weeks) | Every spike follows a content drop; 6–10 month droughts lose players | Medium-High |
| 10 | **Human-made art and voices, stated publicly** | Identity V boycott, Ice Scream and Outlast AI complaints | Medium |
| 11 | **Small install plus on-demand content packs** | Eyes 226 MB vs Identity V 20 GB+ complaints; PUBG's packs | Medium-High |
| 12 | **Cross-progression and account recovery from day one** | DBD Mobile migration; Identity V / PUBG recovery complaints | High |

---

## 5. Uncertainties carried forward
- No reliable revenue data for mobile co-op horror outside Identity V. **Monetisation potential is unproven.**
- How many mobile players actually use voice and headphones. The data conflicts: the Unity/Harris poll says 78% of mobile multiplayer gamers communicate; TapResearch says 91% play with the sound off.
- Whether the "fun with friends" appeal carries over to touch controls on small screens at PC-level quality. Only a prototype can answer this.
- Halloween: The Game (Sept 2026) adds offline bots and NPCs to the asymmetric formula. Its retention at 90 days (re-check around Dec 2026) is a useful data point.
