# Stage 1: Co-op Horror on PC and Console, Competitive Research

**Prepared:** 2026-10-06 (research only)
**Purpose:** Background for an original mobile-first (Android/iOS) co-op supernatural horror game for 4–5 players.
**Evidence labels:** **FACT** means a cited source supports it (URL given inline or in §Sources). **INFERENCE** means analyst reasoning from facts. **Evidence insufficient** means no reliable public source was found.

---

## 0. Method, data snapshot and caveats

- **Steam review totals** (all languages, all purchase types) were pulled from the official Steam endpoint `store.steampowered.com/appreviews/{appid}?json=1&language=all` on **2026-10-06, about 11:30 UTC**. Steam store pages show smaller, language-filtered counts. Example: the DEVOUR store page showed "90% of 20,735" while the API returned 88,335 reviews across all languages. Both numbers are correct; they measure different things.
- **List prices** (USD) come from `store.steampowered.com/api/appdetails?cc=us`. A **Steam Autumn Sale was running** on 2026-10-06, so sale prices are given only where they matter. One WebFetch pass returned regional USD prices that differ from US prices; this document uses the `cc=us` values.
- **CCU data** comes from SteamCharts (`steamcharts.com/app/{id}`), fetched 2026-10-06, plus Steam's `GetNumberOfCurrentPlayers` API. SteamDB returned HTTP 403 to automated fetches, so SteamCharts is the CCU source throughout. SteamCharts only covers periods it tracked. Its all-time peaks sometimes disagree with press numbers, and those disagreements are flagged.
- **Review-theme counts.** For each game, the 300 most recent English negative reviews and 300 most recent English positive reviews were downloaded and tagged by keyword regex (for example "bug|glitch|broken|crash"). This is a **crude directional signal, not a sentiment model**. One review can match several themes. "Most recent 300" can span weeks or years depending on review volume.
- **Reddit could not be accessed.** Both the search tool and direct fetch were blocked. Community sentiment therefore comes from Steam reviews (a primary player voice), Steam announcements and press.
- **Sales figures.** Most are developer statements or third-party estimates. Each is labelled as one or the other.

---

## 1. Summary table (FACT unless noted; snapshot 2026-10-06)

| Game | Dev | Release (Steam) | Players | US list price | Steam reviews (all langs) | All-time peak CCU (SteamCharts) | Last-30-day avg CCU | Platforms beyond PC |
|---|---|---|---|---|---|---|---|---|
| Phasmophobia | Kinetic Games | EA 2020-09-18 (still EA) | 1–4 | $19.99 | 94.4% of 840,516 (Very Positive) | 112,241 (Oct 2020)* | 8,692 | PS5, Xbox Series, PS VR2 (Oct 29 2024); Switch 2 planned for H2 2027 |
| DEVOUR | Straight Back Games | 2021-01-28 | 1–4 | $9.99 | 90.5% of 88,335 (Very Positive) | 12,145 (Sep 2024) | 671 | macOS, PC VR. Cloud via GeForce NOW (incl. iOS/Android) since Dec 2025. **No native console or mobile port found** |
| Lethal Company | Zeekerss (solo) | EA 2023-10-23 | 1–4 (mods allow more) | $9.99 | 97.0% of 511,216 (Overwhelmingly Positive) | 239,369 (Dec 2023) | ~2,654 (Sep 2026) | None (PC only) |
| R.E.P.O. | semiwork | EA 2025-02-26 | 1–6 | $9.99 | 96.0% of 427,321 (Overwhelmingly Positive) | 266,908 (Mar 2025) | 16,867 | None yet; console "the current plan" |
| Content Warning | Landfall / Skog et al. | 2024-04-01 | 1–4 | $7.99 | 93.8% of 163,747 (Very Positive) | 63,320 (Apr 2024)* | 697 | PS5, Xbox One/Series, Switch 1 & 2 with crossplay (Apr 1 2026) |
| The Outlast Trials | Red Barrels | EA 2023-05-18; 1.0 2024-03-05 | 1–4 (+ PvP Invasion) | $39.99 | 92.3% of 115,173 (Very Positive) | 94,282 (Oct 2026, during first 90%-off sale) | 8,228 | PS4/PS5, Xbox One/Series |
| Demonologist | Clock Wizard Games | 2023 (Steam lists 2023-09-25) | 1–4 | $19.99 | 85.2% of 24,304 (Very Positive) | 8,693 (Apr 2023) | 308 | Evidence insufficient |
| Ghost Exorcism INC. | StudioGoupil | EA 2021-07-15 | 1–6 | $11.99 | 75.7% of 5,441 (Mostly Positive) | 3,765 (Jul 2021) | 13 | Evidence insufficient |
| Labyrinthine | Valko Game Studios | 2023-08-18 (1.0) | 1–8 (8-player lobbies since Feb 2025) | $9.99 | 84.3% of 17,506 (Very Positive) | 2,537 (Aug 2023) | 82 | PS5, Xbox Series with crossplay incl. VR (Console Edition Sep 18 2025) |
| Pacify | Hitchcock Games (Shawn Hitchcock) | 2019-02-22 | 1–4 co-op + PvP | $4.99 | 86.0% of 42,822 (Very Positive) | 3,086 (Jun 2021) | 102 | macOS. Consoles ("final console port" finished Oct 2025 per dev) |
| In Silence | Ravenhood Games | EA 2020-10; "1.0" 2021-10-29 | 2–6ish asymmetric + solo | $9.99 | 74.4% of 11,956 (Mostly Positive) | 2,327 (Oct 2020) | 4 | macOS |
| FOREWARNED | Dreambyte Games | EA 2021-09; 1.0 2024-04-25 | 1–4 | $12.99 | 90.2% of 6,670 (Very Positive) | 2,061 (Sep 2021) | 15 | PC VR |
| Escape the Backrooms | Fancy Games + Blackbird Interactive / Secret Mode | EA 2022-08; 1.0 2025-10-23 | 1–4 | $9.99 | 89.7% of 167,532 (Very Positive) | 48,097 (Oct 2025) | 4,408 | PS5, Xbox Series (May 28 2026), Switch 2 (Jul 2026), Game Pass; EOS crossplay |
| **2025–26 breakouts (verified)** | | | | | | | | |
| Shift At Midnight | Bun Muen | 2026-07-22 | designed for 3; up to 6 allowed by patch | $9.99 | 87.8% of 12,853 (Very Positive) | 37,590 (Jul 2026) | 2,777 | Xbox mentioned in press (unverified) |
| MIMESIS | ReLU Games / KRAFTON | EA 2025-10-27 | 4 (mic required) | $9.99 | 84.4% of 10,531 (Very Positive) | 8,254 (Nov 2025) | 373 | – |
| YAPYAP | Maison Bap | 2026-02-03 | 1–6 | $9.99 | 83.6% of 10,165 (Very Positive) | 14,719 (Feb 2026) | 319 | macOS |
| PEAK (friendslop, not horror) | Team PEAK / Aggro Crab + Landfall | 2025-06-16 | 1–4 | $7.99 | 94.4% of 377,669 | 169,910 (Aug 2025) | 18,924 | – |

\* Discrepancies. Wikipedia says Phasmophobia peaked above 86,000 in mid-October 2020; SteamCharts records 112,241 for that month. Wikipedia says Content Warning passed "200 thousand concurrent players in less than 24 hours" during its free-claim window; SteamCharts' all-time peak is 63,320. Treat press CCU claims as approximate.

**Snapshot CCU at about 11:26 UTC on 2026-10-06** (`GetNumberOfCurrentPlayers`, FACT): Outlast Trials 44,916 · PEAK 10,481 · R.E.P.O. 9,297 · Phasmophobia 5,057 · Escape the Backrooms 3,837 · Lethal Company 1,130 · DEVOUR 547 · Content Warning 354 · Demonologist 161 · Pacify 103 · Labyrinthine 44 · Forewarned 9 · In Silence 0 · Ghost Exorcism INC. 0. The time of day (Europe midday, Americas night) suppresses these numbers.

**Other candidates checked; none qualify as a 2025–26 co-op horror breakout** (all-time SteamCharts peak, FACT): The Headliners (2025, 1–8 players) 6,220 · PANICORE (2024, 1–5) 3,491 · LOCKDOWN Protocol (social deduction) 9,318 · Ghost Watchers 4,357 · Dark Hours 1,836 · Murky Divers 1,338. **"Machine Party"** was reported by GameRant at about 6,000 CCU, but its Steam store API returned 404, so it is **not verified**. Abiotic Factor (29,195) and RV There Yet? (56,960) are co-op hits but not horror-first.

---

## 2. PHASMOPHOBIA (Kinetic Games)

### Status, platforms, business
- **FACT.** Steam Early Access since 2020-09-18. US list price is now **$19.99**. Kinetic raised it from $13.99 alongside the console launch, saying "due to the amount of content and playtime added since the start of early access we feel this is a fair increase" (PCGamesN). Built in **Unity**; uses speech recognition (Wikipedia).
- **FACT.** Consoles: PS5, Xbox Series X|S and PS VR2 launched **2024-10-29**. An office fire delayed this from August 2024. Cross-play spans all platforms including VR (Wikipedia; PCGamesN). Over **3 million console copies** by April 2025 (Shacknews/PureXbox). About 22M total copies by December 2024 and **25M+** later, per a developer-reported milestone (Kitguru headline). No plans for Game Pass (PCGamesN).
- **FACT, 1.0 status.** In early 2026 Kinetic committed to 1.0 at the end of 2026. On **2026-06-24** ("Phasmophobia 2026 and Beyond", Steam) they moved **1.0, the next new map and Switch 2 to H2 2027**. Revised 2026 plan: 13 Willow Street rework plus QoL #1 (shipped 2026-07-21, v0.18), QoL #2 (shipped 2026-08-25, v0.19), **Unity 6 upgrade plus new lighting in October 2026**, Player Character update #2 in November, and a 42 Edgefield Road rework. The Crimson Eye event returns (announced 2026-10-01), then Winter's Jest "sans leaderboards". One more update will change Weekly Challenges and add "new Voice Recognition features". For 1.0 they have announced remodelled ghosts, "Conduits" (per-ghost lore collectibles replacing the Bone) and a "Horror 2.0" rework (Escapist).
- **FACT, the 2026 trust crisis.** The **Player Character Update** (v0.17.0.0, 2026-05-05) added new models, animations and customisation. It triggered "rampant reports of UI and gameplay bugs", review-bombing, and May Steam reviews of roughly **25% positive** (Shacknews; press roundup). Kinetic apologised: "Your feedback and reviews on our Player Character Update were justified" (2026-05-11 blog via Shacknews).
- **FACT, CCU trend.** 2026 monthly average fell from about 13–14k (Jan–May) to **8.4–9.8k (Jun–Sep)**. Last-30-day average is 8,692 with a peak of 17,994. Compare January 2025 at 22,225 average and 46,841 peak (SteamCharts). **INFERENCE.** The post-May drop matches the update backlash. Players are leaving after a broken update, not because the core loop wore out.

### Core loop and systems (FACT unless noted; community wiki at phasmophobia.fandom.com, fetched via its API)
- **Contract loop.** The host picks a difficulty and players vote on the map in the lobby. The team drives in a truck, places equipment, collects **evidence** and marks the ghost type in a journal. Optional objectives and photos earn money and XP. Players return to the truck and leave. Leaving early gives no rewards.
- **Evidence system.** There are **7 evidence types**: EMF Level 5, D.O.T.S. Projector, Ultraviolet (fingerprints), Freezing Temperatures, Ghost Orb, Ghost Writing and Spirit Box. Each ghost has a unique trio. The community wiki currently lists **30 ghost types**, including Aswang, Deildegast, Kormos, Moroi, The Mimic, The Twins and Thaye. Nightmare gives only 2 evidence; Insanity is harder still. Ghost behaviour runs as a state machine (Idle, Roaming, Favourite Room, Interaction, Ability, Hunt), with states lasting up to 30 seconds.
- **Difficulty.** Five tiers (Amateur, Intermediate, Professional, Nightmare, Insanity) plus **custom difficulty**. As of QoL 2026 the ghost type itself can be chosen as a custom option. Tiers change setup time, sanity drain, how many hiding spots are blocked, and the 0–50% item-loss refund. Weekly challenges exist (Steam store).
- **Maps.** **17 maps**: 9 small, 6 medium, 2 large. Several are "Restricted" variants of larger maps; Asylum was removed. There are per-map light limits and randomised weather. **Map reworks**, not new maps, have been the main content in 2025–26.
- **Progression.** Levels unlock difficulties (Intermediate at level 10, Professional 20, Nightmare 30) and maps. A prestige system exists; the Deogen ghost is locked below Prestige 0 Level 3. There is a customisation shop and Twitch-drop cosmetics (6th Anniversary Twitch Drop, 2026-09-18). **INFERENCE.** All monetisation is the box price; no paid cosmetic store was found.
- **Match duration.** No official figure, so evidence is insufficient. INFERENCE: setup times of 5 minutes (Amateur), 2 minutes (Intermediate) and 0 minutes (higher tiers) suggest contracts of about 10–30 minutes.

### Voice: Phasmophobia's signature (FACT)
- **Proximity voice.** Implemented with **Vivox**; it migrated from Photon Voice, which press tied to console readiness. **Local chat** carries about 20 m, with falloff and muffling across floors and between inside and outside. Push-to-talk, open mic and toggle are all supported. **Global chat** goes through the walkie-talkie: push-to-talk only, muffled like a radio. Dead players can hear the living, but the living cannot hear the dead.
- **Voice as a mechanic.** During a hunt, any loud enough mic noise attracts the ghost within 9 m (2.5 m for a Yokai). Using the radio near a ghost also attracts it. **Voice recognition** drives the Spirit Box, Ouija Board, Monkey Paw and saying the ghost's name. On PC it originally used Windows Speech Recognition (English, Windows-only). It now uses **VOSK**, an offline open-source recogniser, on PS5, PS VR2 and Xbox, at first in EN/FR/IT/DE/ES/PT-BR/JA. On Xbox it **falls back to text mode** if the mic disconnects (Kinetic blog v0.11.1.2).
- **INFERENCE.** VOSK is offline and lightweight, a strong precedent for **on-device mobile voice recognition**. Reviews show recognition failures cause real frustration; Demonologist reviewers report the same (§6).

### What players LOVE (FACT, Steam review sample, 300 recent positive)
- The "fun with friends" theme dominates (55 of 300 mention friends). Recurring phrases include the addictive deduction loop, "deep iceberg" mechanics, atmosphere, and "scary alone, fun with friends". Some say it is "even relaxing", like a night-time ritual game.
- **Return drivers** (INFERENCE from reviews and roadmap): mastery of ghost tells, harder difficulties, custom difficulty, weekly challenges, seasonal events (Crimson Eye, Winter's Jest, Cursed Hollow), Twitch drops and prestige.

### What players HATE / ask to fix (FACT, 300 recent negative)
- Theme hits: **content/updates/early access 80**, **bugs 71**, **connection/lobby/server 59**, repetitive 33, price 31, performance 20.
- Representative complaints: "1.0 has been pushed back years and years"; "Every time I start the game something glitches or doesn't connect properly"; VR "completely broken" with body and belt clipping and wrong height; "evidence won't show up after 40m–1hr"; "recycling events, rarely… adding new maps or mechanics"; "6 years [in] early access". Reviewers also dislike being kicked from public lobbies by strangers.
- **Quit triggers** (INFERENCE): regressions from updates (character models, animation lock, removed collision), crashes and disconnects mid-contract, repetition once ghost tells are memorised, and a toxic public-lobby culture.

---

## 3. DEVOUR (Straight Back Games)

- **FACT.** A two-person studio (Joe Fender and Luke Fanning), released 2021-01-28, US list price $9.99. Runs on Windows and macOS with full PC VR at no extra cost. Positional voice chat. Single-player is billed as "for hardcore players only". A session lasts "up to an hour" (Steam store).
- **Ports.** FACT: no native console or mobile release was found on the official site, Wikipedia or Steam. The **GeForce NOW** listing (Steam announcement, 2025-12-17) makes it streamable on iOS, Android, macOS and Windows. Searches for an official Devour mobile port returned nothing. **Evidence insufficient** for any planned port.
- **Maps** (FACT, devourgame.com and Steam). Farmhouse (2021), Asylum (Apr 2021), Inn (Sep 2021), Town, Slaughterhouse, Manor, **Carnival** (Oct 2025, demonic clown Kai with monkey minions). **The Apartments** is next, set in Brooklyn with mob boss Frank as antagonist, and is "estimated for 2027". That is roughly **one new map per year** recently. Annual Halloween and Christmas events offer robe and outfit unlocks and 1.5x XP (Steam announcements 2025-12-03 and 2026-10-04).
- **Core loop** (FACT, Wikipedia and store). Find and burn **10 ritual items** (goats, rats, eggs and so on) while a possessed cultist hunts the team. The cultist's speed and rage escalate with each item, and so do spawning fiends. Defence is a **UV flashlight** (a finite, recharging stun). Players are downed and revived by teammates. Locked doors, ritual objects and item spawns are randomised. If everyone is downed at once, the team loses. Perks and XP progression, Ritual Tokens and robes/outfits. **Nightmare** difficulty.
- **Monetisation** (FACT). Box price plus a "Supporter Edition" DLC and a soundtrack DLC. One negative review complains about "paid skins".
- **Networking.** Evidence insufficient; no primary source names the stack.
- **CCU** (FACT). Peaked at 12,145 in September 2024. Nov 2025 averaged 1,440 with a 6,870 peak after Carnival plus Halloween. Since then it has run at about 600–770 average. **INFERENCE.** Each content drop or event produces a spike that decays within weeks.
- **LOVE** (FACT, reviews). Teamwork, chase tension, distinct map themes and soundtrack, well-balanced difficulty modes ("players of all skill levels can find a place"), and cheap value.
- **HATE / FIX** (FACT, 300 negative). **Repetitive 58**, need friends 35, **difficulty/unfair 33**, price 31, bugs 18. Quotes: "feels much more like a task-based challenge than a genuinely scary experience"; "There is no tutorial… no objective list or idea of where to go"; "not a very scary game, it's just a hard game… if we can't beat the map after 3+ tries I just don't find much enjoyment". Slaughterhouse's antagonist "runs around… at an incredible 100km/hr"; minor enemies are invisible to one client (desync); a player was killed "through a WALL". Solo: "Death and despair awaits those who play alone."
- **Lessons** (INFERENCE). The same 10-item loop on every map wears thin fast. A spike in late-game difficulty without readable feedback pushes players toward quitting rather than learning. The lack of onboarding hurts first sessions, which are exactly the sessions that decide word of mouth.

---

## 4. LETHAL COMPANY (Zeekerss)

- **FACT.** A solo developer working in Unity. Early Access since 2023-10-23 at $9.99 US (now). PC only. Up to 4 players in vanilla (Wikipedia, Steam). Won Steam Awards 2023 "Better With Friends", Golden Joystick Best Early Access 2024 and Streamer Awards Stream Game of the Year. A Fortnite cosmetic collaboration ran in June 2024.
- **Scale.** FACT: SteamCharts peak of **239,369 in December 2023**, January 2024 average 94,513. Sold "10+ million" by January 2024, a **third-party estimate** (Wikipedia; Push to Talk analysis). **Mobile:** FACT, an unofficial clone appeared on Google Play and the App Store (Dec 2023) and Zeekerss called it "likely a scam of some sort" (PocketGamer.biz). There is no official mobile version.
- **Core loop** (FACT, wiki). The crew lands on a moon at 8:00 and the ship auto-leaves at midnight. **A day lasts 700 seconds (11 min 40 s) of real time.** Players scavenge scrap from procedurally generated facilities, sell it to meet a **profit quota** every 3 days, and the run escalates until they fail. Each player has 4 inventory slots, now plus a utility slot from V80. Dead players spectate and can vote to leave early. There is a creature bestiary scanner, a ship shop, cosmetics (suits and furniture), and moons with different risk and reward.
- **Networking.** FACT (community and modding sources): **Unity Netcode for GameObjects**. Mod tooling such as Unity Netcode Weaver and LC_API targets NGO. **Steam lobby/P2P transport is INFERENCE** from modding docs; Zeekerss has not published it.
- **Voice.** FACT: **proximity voice chat is integral**. Walkie-talkies are a purchasable item. Dead players can hear each other (wiki/Wikipedia).
- **Content cadence** (FACT, wiki version history). V40 (Nov 2023), V45 (Dec 2023), V47 (Jan 2024), **V50 (Apr 13 2024)**, V55 (Jul 2024), **V60 (Aug 2024)**, V64–V69 (minor, Sep–Dec 2024), **V70 (May 31 2025)**, V72–V73 (minor), **V80 "Blooming" (Apr 5 2026)**. V80 added 3 new creatures plus the returning Kidnapper Fox, a utility slot, new facility rooms and a rework of March. That means **gaps of 9–10 months between major updates.**
- **CCU decay** (FACT). From a 239k peak down to about 2,654 average in September 2026. **INFERENCE.** Spikes come only from major updates. **Mods** (Thunderstore: bigger lobbies, new moons, models) keep a core community alive, and one reviewer calls it "the Gmod of the 'Friendslop' genre".
- **LOVE** (FACT). Friends (60 of 300 positive), emergent comedy, lore and atmosphere, the modding scene, and "laughs, screams and a few cries".
- **HATE / FIX** (FACT, 300 negative). Need friends 40, repetitive 32. Quotes: "you will simply die to [monsters] without an inherent way to counteract them"; "progress stagnates very early"; "You keep finishing quotas until you ultimately fail and die… I don't feel rewarded enough"; "very unfriendly towards solo players"; "none of us really understood what we were supposed to do". Public lobbies: "you either get kicked… no mic? leave… new to game? leave". Modded lobbies are mixed in with vanilla ones.
- **Lessons** (INFERENCE). The roguelite quota loop gives a session a clear arc, but **no meta progression across runs** makes long-term retention depend on content drops and mods. **Instant-death monsters with no counterplay** are funny with friends and frustrating alone.

---

## 5. R.E.P.O. (semiwork)

- **FACT.** Swedish studio. Early Access since 2025-02-26 at $9.99. PC only. **1–6 players** (Steam). Built in Unity. **Photon PUN + Photon Voice + Photon Cloud** (Photon blog case study: "Most things with Photon have been very quick to get set up"; physics synchronisation was "the primary challenge"; voice is tied to character animation). Golden Joystick Best Early Access 2025. Semibot skins appeared in Fortnite (Oct 2025). Merch via Youtooz.
- **Scale.** FACT: SteamCharts peak of **266,908 (Mar 2025)**; Wikipedia says 230k on the first weekend. Ranked #2 in Steam revenue for the week of March 11–18, 2025 (Wikipedia). "8.7 million copies sold in March alone (per Alinea Analytics)", a **third-party estimate** quoted on the Photon blog. AppMagic (via search snippet; the page itself could not be rendered) estimates **18.5M copies**, also third-party. Last-30-day average is 16,867, with **May 2026 +105%** after the Cosmetics update and later declines (SteamCharts).
- **Core loop** (FACT). Semibots are sent by "Taxman" to extract **physics-based fragile valuables** from procedurally generated haunted levels to meet a quota. Damage reduces an item's value. Players spend "SURPLUS" in shops between levels on upgrades and weapons. Stealth and silence matter. **Revive:** carry a dead teammate's **head** to the extraction point and they revive when it activates (GamesRadar/Dotesports guides). Release state: 4 levels and 29 enemies (Steam store at fetch). Also a "King of the Losers" minigame for the dead and a kart racing mode (v0.4.0).
- **Content cadence** (FACT, Steam news). v0.3.x (Nov 2025). **v0.4.0 "Cosmetic Update" (2026-05-07)**: cosmetic boxes are found during runs, extracted for Tax Tokens and redeemed at shop machines. Rarities run Common to Ultra Rare and every semibot part can be recoloured; **cosmetics are earned, not sold**. The update also added more shops, a revive bot, carts and vehicles, and localisation. A new level was teased 2026-06-05. A 1.0 date has not been announced. Achievements will come only with 1.0. Steam Workshop is "not currently planned". **Console is "the current plan"** but will not be tackled until close to 1.0 (2026-03-06 Q&A).
- **Voice.** FACT: **proximity voice chat is a headline feature**, and the semibot's mouth animates with your voice. INFERENCE: hearing your friends' voices pitch-shifted and travelling through physics comedy is the core of the "friendslop" appeal.
- **LOVE** (FACT). "PERFECT for late night comedy horror with friends!… Play it alone, and you have to buy a new pair of pants, but with friends, it just turns insanely funny." Friends theme 75 of 300 positive. Tiny install (less than 2 GB per a review).
- **HATE / FIX** (FACT, 300 negative). Need friends 35, connection 22, repetitive 22, price 22, solo 12. Quotes: playing safe means "quietly sitting under a table for 3 minutes till the enemy leaves"; **cheaters and modders in public lobbies** ("remote-killing everyone", "teleporting items"), with requests for mod and cheat detection; "kept getting little kids"; solo is "NOT balanced for a single player experience" with requests for half weight, cheaper shops and fewer monsters. AI targeting gets blamed on the wrong player in solo. "Monster idle audio has gotten so quiet they are imperceptible". Dead players get bored.
- **Lessons** (INFERENCE). Physics plus proximity voice gives the highest comedy ceiling in the genre. But the dead-player experience, solo balance and public-lobby moderation are the stated pain points, and all three are solvable by design.

---

## 6. CONTENT WARNING (Landfall)

- **FACT.** Made in a roughly two-month internal game jam. Launched **free for 24 hours on 2024-04-01**: about **6.2M claims**, then paid at $7.99, with 1M+ paid sales by mid-April 2024 (Wikipedia; Steam news). Consoles (PS5, Xbox One/Series, Switch 1/2) with **crossplay via friend codes** arrived **2026-04-01** (Steam news).
- **Networking.** FACT (community/mod sources): **Photon**. Landfall's Photon instances cap rooms at 4, and mods such as "Virality" swap the Photon AppID to raise the cap (Thunderstore). Lobby codes were added November 2025 (Steam news).
- **Core loop** (FACT). Dive into the "Old World" in a diving bell with limited **oxygen**, **film scary things with an in-game camera**, and upload to "SpöökTube". Views earn ad revenue to spend on gear. Hit view quotas over **3-day cycles**. There are 32+ monsters, sponsorships and ASCII-face customisation.
- **Cadence** (FACT). Big update May 2024 (new map, monsters, meta progression), kicking added May 2024, mod support December 2024, achievements and lobby codes November 2025, consoles April 2026. CCU: 63,320 peak (Apr 2024), now about 700 average.
- **LOVE.** Friends (77 of 300 positive) and hilarious footage. **INFERENCE.** The camera turns horror into shareable comedy: the game's output is a clip.
- **HATE / FIX** (FACT, 300 negative). Need friends 61, **bugs 58**, repetitive 51, price 40. Quotes: the camera "randomly breaks"; deaths out of bounds; sponsor progress resets; "no post launch support"; "easy… not that scary"; monster spawn RNG ruins quotas; dying on the last day voids the run.
- **Lessons** (INFERENCE). The free-launch virality and the "record and share" hook were brilliant. Long-term support, though, was a sequence of small patches while Landfall moved on to PEAK and HASTE. Players read that as abandonment.

---

## 7. THE OUTLAST TRIALS (Red Barrels)

- **FACT.** Unreal Engine 4. Early Access 2023-05-18, 1.0 2024-03-05. PC, PS4/PS5, Xbox One/Series. 1–4 players. **$39.99 list**, the premium outlier in this set. Uses Easy Anti-Cheat. 8 cosmetic DLC packs (Steam). Metacritic 69 (PC) to 75 (PS5) (Wikipedia).
- **CCU** (FACT). The first-ever **90% discount** ($3.99) in the Steam Autumn Sale drove a **record ~94.5k CCU on 2026-10-04**. The game ranked #4 in Steam's global best-sellers, with an estimated **3.4M units** (third-party estimate via Gamemeca/ixbt/getjumpscared). **INFERENCE.** A dormant premium co-op horror base can be reactivated by price. The pool of latent demand for co-op horror is very large.
- **Core loop** (FACT). Players are Cold War test subjects ("Reagents"). They run story **Trials** and **MK-Challenges** with stealth, hiding and evasion, no direct combat. Each run includes objectives, documents and puzzles. Between runs there is a hub ("Sleep Room") with cell decoration, cosmetics, perks/"Rigs", and prime assets. The game is built around **seasons**: Season 5 "Project Messiah" (Dec 2025), Season 6 "Project Judas" (Mar 2026), Season 7 "Project Boneyard" (Jul 2026), Season 7.1 (Sep 8 2026), plus limited-time events such as Chemical Leak and Prime Time. **Invasion PvP mode** (2025-10-21) lets players join as Imposters inside co-op Trials.
- **Controversy** (FACT). **Mod support ended 2026-09-08** "to maintain a fair and consistent experience" (tied to Invasion). Red Barrels added FOV, camera shake, motion blur, grain and HUD toggles in-game. Negative reviews cite the mod loss as an accessibility loss ("Emetophobia mods, flashing lights fixers"), **AI-generated imagery in-game**, **load times of 5–12 minutes**, enlarged hitboxes for Invasion, and disconnects. Negative theme counts: connection 35, price 28, repetitive 26.
- **LOVE** (FACT). "stunning audio design that keeps you terrified until the very end"; "So much replayability"; the brutal tone; that it is playable solo (it has the best solo viability among the PvE games here, INFERENCE from review mentions). Hub minigames (arm wrestling, chess) are well liked.
- **Lessons** (INFERENCE). Seasonal live-ops with narrative prime villains and limited events sustain a premium game. Adding PvP to a PvE horror game splits the community and creates balance fallout.

---

## 8. DEMONOLOGIST (Clock Wizard Games)

- **FACT.** Unreal Engine 5, upgraded from 5.3 to **5.6 with Lumen** in v2.0.0 (2026-01-22). 1–4 players. $19.99. Presents itself as having "the best graphics in the co-op horror genre". **Voice interaction**: "be careful what you speak… One word you say can open a secret door". Safe-house customisation, pets, daily and weekly tasks, and scripted "sequences" (v2.0 added Cursed Chapel with "190+ new sequences"). Recent updates: v2.1 (Jun 2026), v2.2 (Sep 2026).
- **CCU** (FACT). Peak 8,693 (April 2023), now about 300 average.
- **LOVE** (FACT). Scripted scares ("68 hours in and I'm still seeing scares I've never seen before"), atmosphere and visuals, and ghosts that hear your voice.
- **HATE** (FACT, negative 300). **Connection 78**, content/updates 72, bugs 48, price 44, performance 21. Reviews mention very high hardware demands (needing an i7/Ryzen 7 to boot; 16 GB RAM minimum), **voice commands not registering** ("no matter how loudly we screamed 'BANSHEE!'"), new maps added instead of polish, and the view that it is a Phasmophobia derivative.
- **Lessons** (INFERENCE). Fidelity sells trailers but hurts reach, which is critical on mobile. Voice recognition that fails silently destroys trust in the mechanic.

---

## 9. GHOST EXORCISM INC. (StudioGoupil)

- **FACT.** Early Access since 2021-07-15, formerly "Ghost Hunters Corp". **1–6 players with proximity voice**. $11.99. The loop is to identify the entity (randomised type, evidence and behaviour), then run an **exorcism protocol** (Neutron-Gun, holy water, incense, Tiger Eye) while the entity grows more aggressive "the closer you get to banishing them". Spectator mode was added in December 2023. After a long quiet period, an "I AM ALIVE" update arrived in September 2026, with a Halloween content update planned.
- **CCU** (FACT). Peak 3,765 (Jul 2021), about 13 average now. Mostly Positive (75.7%).
- **HATE** (FACT). Connection 113 of 300 negatives (also high in positives, so likely hosting and joining friction), bugs 85, price 63. Other complaints: a level reset and grind; losing purchased gear to bugs; nausea from screen effects, drag mechanics and loud heartbeats after an update; clunky door interaction; "just not scary".
- **Lesson** (INFERENCE). The **exorcism finale** (escalating pressure as you approach the win) is a good structural answer to Phasmophobia's "identify, then leave" anticlimax. Execution and network stability decided the outcome.

---

## 10. LABYRINTHINE (Valko Game Studios)

- **FACT.** 1.0 2023-08-18. $9.99. PC VR. **Story chapters** (following "Joan", 6+ chapters) plus **Case Files** (procedural mazes with levelling, unlocking monsters, maps and rare cosmetics). **8-player lobbies** (Feb 2025). **PS5/Xbox Console Edition with PC+console+VR crossplay** (Sep 18 2025). A CRYO update (Oct 2025) and a **paid DLC "Lost in the Sands"** (announced Sep 2026). Frequent cosmetic events (Valentine's, Easter, Summer, Halloween, Christmas).
- **CCU** (FACT). Peak 2,537, now about 82 average.
- **LOVE.** Puzzles, VR atmosphere, sound design, cheap price.
- **HATE** (FACT). Repetitive 60, price 38. Reviewers call it a "walking simulator with very basic 'puzzles'", repetitive jump scares, and say the **Miner enemy "will always know where you are"**, which reads as a cheating AI. Also crashes, a softlocked chapter progression, and a dispute over its "Steam Deck Verified" status.
- **Lesson** (INFERENCE). Puzzle co-op horror needs varied puzzle types. Omniscient-feeling AI is the most-cited rage-quit cause across the genre (Labyrinthine Miner, REPO, DEVOUR's Slaughterhouse).

---

## 11. PACIFY (Shawn Hitchcock, solo dev)

- **FACT.** Released 2019-02-22. $4.99. Windows and Mac. 1–4 co-op plus a PvP mode and cross-platform play. Mission-based maps (Dolls/house, Farm, Woods, Headquarters), each with its own story and monsters. The developer spent "over a year and a half porting Pacify to consoles" (finished October 2025).
- **Voice update** (FACT, 2026-05-02 "Voices in Darkness"). Added **in-game proximity voice with environmental and status-based voice effects**: the voice changes when a player is shrunk, slowed or in different environments, and mouths animate. The developer is building a **new map "designed around the new proximity voice chat. Be careful, the monsters can hear you now!"**
- **CCU.** Peak 3,086, about 102 average now. 86% positive from 42,822 reviews, high for a $5 game.
- **HATE** (FACT). Repetitive 35, bugs 34. The Farm level is called "a walking simulator", and reviewers mention motion blur, clunky controls and jump-scare reliance.
- **Lesson** (INFERENCE). Even 6-year-old games are retrofitting proximity voice plus voice-aware monsters. It is now baseline, not a differentiator.

---

## 12. IN SILENCE (Ravenhood Games)

- **FACT.** Early Access October 2020, final update 2021-10-29 ("Winterland"). There have been no updates since, and reviews call it abandoned. Asymmetric: one player is the **Rake, whose vision depends on sound**. Survivors use **proximity voice**, and noise (steps, broken vases, TVs, radios) reveals them. Survivors can escape by repairing a car, or **open an armory and hunt the monster**. Perks, roles, escape points and items are randomised. There is a solo mode against AI Rake.
- **CCU.** Peak 2,327, about 4 average now. Mostly Positive (74.4%).
- **LOVE / HATE** (FACT). The sound-as-sight concept is praised ("staying quiet is often the key"). Content/updates hits 110 of 300 negatives: abandonment, a single map, bugs, broken resources.
- **Lesson** (INFERENCE). **Noise and voice as the monster's sense** is a strong, readable mechanic that suits mobile mics. The game died from content abandonment and the population needs of an asymmetric mode, not because the idea failed.

---

## 13. FOREWARNED (Dreambyte Games)

- **FACT.** Early Access September 2021, **1.0 2024-04-25**. $12.99. PC VR. 1–4 players. Egyptian tombs with **procedurally generated layouts across 12 map types**. Identify the **Mejai** (mummy) by name from clues, enter the inner chamber, take the relic, survive its physical manifestation, and **banish it with a ritual** at the lowest level. Last content was Halloween 2024 plus a hotfix in January 2026. The developer said in October 2025 that new mechanics "began to feel like a different game entirely" and moved to a new game. GHOSTED (a 1–5 co-op horror-comedy) released September 2026.
- **CCU.** Peak 2,061, about 15 average now. 90.2% positive.
- **HATE** (FACT). Connection 42 ("Disconnect by Client Logic" on first load), no public lobbies to be found, level-gated kicking ("they always kick me off as I am a level 1"), rooms that look alike, and torches that are too weak.
- **Lesson** (INFERENCE). Investigation, then extraction, then a ritual finale is a satisfying three-act structure. Without matchmaking density, public play collapses.

---

## 14. ESCAPE THE BACKROOMS (Fancy Games / Blackbird Interactive; pub. Secret Mode)

- **FACT.** Early Access August 2022, **1.0 2025-10-23**. That launch drew about 36k CCU at first per press and 48,097 at peak per SteamCharts, nearly double its previous high (OpenCritic). $9.99. 1–4 players. **30+ levels** based on Backrooms lore. "every member of your team must reach the exit alive". Proximity voice, and "**Entities can also hear you**". Teammates can no-clip into other areas. Consoles PS5/Xbox (May 28 2026, Game Pass) and Switch 2 (July 2026). New level 421 (Aug 2026).
- **Networking** (FACT, Steam news 2026-05-15). Moved matchmaking to **Epic Online Services, P2P, with no Epic account needed**. Lobby codes for cross-platform play, plus a streamer toggle to hide codes. Quote: "This project was built on multiple different APIs, which meant creating custom implementations".
- **Roadmap** (FACT). In May 2026 the developers stopped publishing timelines ("a roadmap or timeline… will not be shared") after "unexpected technical challenges".
- **LOVE.** Crossplay, speedrunning, Backrooms lore.
- **HATE** (FACT). **Bugs 63**, price 35. Reviewers report: "Quantity Over Quality… most levels feel copy-pasted"; **unclear objectives** ("walking in circles for hours with no idea what you need to do"); losing all items on death; "with the ingame voice chat you rarely hear each other because the maps are huge… if… one of your friends dies, they are no longer part of the ingame voicechat"; poor optimisation.
- **Lesson** (INFERENCE). Level count does not equal replayability. Proximity voice on huge maps isolates players, and silencing dead players kills the social glue.

---

## 15. 2025–2026 BREAKOUTS (verified with Steam data)

### 15.1 Shift At Midnight (Bun Muen), the clearest 2026 co-op horror breakout
- **FACT.** Released 2026-07-22 at $9.99. It went viral after **CaseOh and Markiplier streamed the demo** (TechJuice, Dexerto). Peak **37,590 CCU (July 2026)**; about 2,777 last-30-day average. 87.8% of 12,853 reviews positive.
- **Loop** (FACT). Run a **1993 gas station**: stock shelves, take deliveries, serve customers, and **interrogate customers to spot doppelgangers** by checking ID, cross-checking the computer and watching behaviour. Execute suspects (and clean up), or face them returning as monsters, which forces barricades, traps and hiding. Shifts are randomly generated. Proximity chat. 13 nights plus an endless mode; reviewers report about 4–5 hours for the campaign.
- **Player count** (FACT). Designed for **3**, which **players hated** because the demo allowed 4. A day-one patch allowed up to 6 with a warning that the game "is designed and has always been marketed around a maximum of 3 players".
- **HATE** (FACT). Bugs 66, price/value 65, short 23, solo 24. "Enough content for about 4 hours… not challenging… cheese it by letting everyone through"; a flamethrower trivialises the boss; restocking crashes and softlocks.
- **Lesson** (INFERENCE). The breakout hook was a **social-deduction investigation inside a mundane job (Papers, Please meets FNAF)**, made for streamer reactions. Weak points: shallow replay and lobby size below the friend-group norm of 4–6.

### 15.2 MIMESIS (ReLU Games / KRAFTON)
- **FACT.** Early Access 2025-10-27. 4 players, **mic required**. "monsters imitate your friends": per Korean press, an AI monster learns from players' real-time voice and movement and uses reinforcement-learning-based AI to produce natural speech and behaviour. Players scavenge and return to a tram before midnight's contaminated rain. Sold 1M in 50 days and **2M+ by July 2026** (developer-reported via Inven Global and CogConnected). Steam peak only 8,254, now about 373 average.
- **INFERENCE.** "Is that really my friend?" voice paranoia sells copies (2M), but CCU retention is poor. Novelty decays faster than the loop.

### 15.3 YAPYAP (Maison Bap)
- **FACT.** 2026-02-03. Up to 6 players. **Voice-activated spells** ("enunciation matters"). Vandalise a wizard's tower to meet a destruction quota over 3 nights while monsters patrol. 500k+ copies in the first week (Wikipedia via search). Peak 14,719, now about 319 average.
- **INFERENCE.** Voice-as-input comedy is a proven 2026 hook, but these games retain poorly without content.

### 15.4 Escape the Backrooms 1.0 (Oct 2025): see §14.

### 15.5 Adjacent "friendslop" context (non-horror)
- **FACT.** PEAK (Jun 2025; 169,910 peak; 15.4M copies per AppMagic estimate) and RV There Yet? (Oct 2025; 56,960 peak). AppMagic counts REPO, PEAK, Schedule I and RV There Yet? among Steam's top-10 premium games of 2025 by copies sold (search snippet).

---

## 16. The "friendslop" / proximity-chat comedy phenomenon

- **FACT, definition.** "Friendslop" is a pejorative-turned-badge for low-barrier, low-fidelity, physics-heavy, **proximity-chat** co-op games, typically **under $20** and "generally unenjoyable when played solo" (Wikipedia "Friendslop"). The term gained traction with PEAK (2025). Aggro Crab and House House have embraced it. GamesRadar ran the headline "We proudly wear the friendslop badge" (PEAK studio studied REPO; article body not retrievable).
- **FACT, appeal.** Low friction, quick buy-in, "zero pressure to stay for months" (AppMagic snippet). Push to Talk's analysis of Lethal Company credits **proximity voice** and deliberate "retro jank" for emergent "scary-funny" play, plus influencer word of mouth.
- **INFERENCE, how horror becomes comedy.**
  1. Proximity falloff cuts off a friend's scream mid-word, which is terrifying in the moment and hilarious in retrospect.
  2. Physics ragdolls and fragile items (REPO), plus voice distortion (REPO, Pacify), turn deaths into slapstick.
  3. Spectating dead players become a comedy audience.
  4. More players means less fear: every review set says "scary alone, funny with friends". A **4–5 player target** will therefore drift toward comedy unless the design actively **separates players** (no-clip splits in EtB, Phasmophobia's radio being jammed by the ghost) and **punishes noise** (Phasmo hunts, EtB/Pacify/In Silence monsters that hear you).
- **INFERENCE, the commercial pattern.** Viral spike, then a 90–99% CCU decline within 6–18 months (LC 239k to about 2.7k; CW 63k to about 0.7k; YAPYAP 14.7k to about 0.3k; MIMESIS 8.3k to about 0.4k). Survivors anchor on **(a) a deep mastery loop** (Phasmophobia), **(b) steady live-ops** (Outlast Trials) or **(c) mods** (Lethal Company).

---

## 17. Cross-game lessons

### 17.1 What players LOVE (consistent across games, FACT from review samples)
1. **Shared fear with friends.** "Friends" is the #1 keyword in positive reviews for every title (for example REPO 75/300, CW 77/300, Labyrinthine 73/300).
2. **Emergent comedy from proximity voice and physics** (REPO, LC, CW, Shift).
3. **Mastery and deduction depth** (Phasmophobia's "iceberg", Shift's ID checks, Demonologist's rare scares).
4. **Atmosphere and audio** (Outlast's sound design, Demonologist, Labyrinthine in VR).
5. **Cheap price** ($5–10 is the sweet spot for viral co-op horror; Outlast's $40 performed best at $3.99).

### 17.2 What players HATE (FACT, aggregated theme counts)
1. **Bugs, desync and disconnects.** The top negative theme for Phasmophobia, CW, EtB, Shift, GEI and Demonologist, which together cover most of the sample.
2. **Repetition** (DEVOUR 58, Labyrinthine 60, CW 51).
3. **Content droughts and abandonment** (In Silence 110, Phasmophobia 80, Demonologist 72, Forewarned, CW).
4. **Needing friends / solo is unviable** (complained about in every title).
5. **Unclear objectives and no tutorial** (DEVOUR, LC, EtB).
6. **Unfair or omniscient AI and instant deaths** (Labyrinthine Miner, LC, REPO, DEVOUR).
7. **Public-lobby toxicity**: kicking newbies, no-mic players and low levels; cheaters and modders (LC, REPO, Forewarned, Phasmophobia).
8. **Dead-player boredom and isolation** (REPO, EtB).
9. **Updates that regress the game** (Phasmophobia PCU, GEI's post-update nausea, Outlast's mod removal).

### 17.3 What players ASK DEVS TO FIX (FACT)
- Solo balancing that scales item weight, prices and monster count (REPO).
- Mod and cheat detection, plus vanilla-only lobby filters (REPO, LC).
- Tutorials and objective lists (DEVOUR, EtB).
- Stable connections and faster load times (Outlast at 5–12 minutes, Forewarned, GEI).
- Accessibility toggles: motion blur, FOV, flashing, emetophobia (Outlast).
- More levels and maps, but *distinct* ones (EtB "copy-pasted").
- Bigger lobbies (Shift 3 to 6; Labyrinthine moved to 8; CW mods to 16).
- Voice recognition that actually registers (Demonologist).

### 17.4 What makes them RETURN (FACT where cited, otherwise INFERENCE)
- Major content drops and seasonal events. Every CCU spike lines up with one: DEVOUR Carnival plus Halloween (Nov 2025, 6,870 peak); REPO Cosmetic Update (+105% May 2026); LC V80; Outlast seasons.
- Deep sales (Outlast at 90% off reached a record 94.5k).
- Earned cosmetics and collectibles (REPO cosmetic boxes; DEVOUR robes; Labyrinthine events).
- Mastery ladders: difficulty tiers, prestige, weekly challenges (Phasmophobia).
- Mods (LC).
- New friends joining via crossplay or console launches (CW, EtB, Labyrinthine).

### 17.5 What makes them QUIT (INFERENCE grounded in the review evidence above)
- Running out of novelty: "seen it all" in about 4–20 hours for friendslop games.
- A broken update.
- A friend group that cannot coordinate a schedule (solo is not viable).
- Repeated unfair deaths with no counterplay.
- Toxic public lobbies.
- Long dead time after dying.
- Hardware and performance walls.

### 17.6 What a NEW (mobile-first, 4–5 player) game can do better (INFERENCE / recommendations)
1. **Solo and duo viability as a first-class mode.** Scale monster count, item weight and economy per player count. Use AI companions or a "partner bot" (REPO's "revive bot" hints at this). Mobile players often cannot assemble 4 friends on demand.
2. **Fix dead-player time.** A ghost/spectral role that can still help (sense the monster, ping items, possess objects to distract) or minigames (REPO's "King of the Losers"). Keep dead players in voice: EtB's choice to cut them off is a cited complaint, and Phasmophobia's one-way "dead hear living" is the minimum.
3. **Voice as a mechanic, designed for mobile.**
   - Proximity voice with occlusion (Phasmo/Vivox; REPO/Photon Voice).
   - **Monsters hear mic volume** (Phasmo, EtB, Pacify, In Silence).
   - **On-device voice recognition** for rituals and incantations (VOSK precedent; YAPYAP and Demonologist show the appeal).
   - **Always provide a text/button fallback** (Phasmo Xbox) and visible "heard you" feedback so failures are never silent (Demonologist complaint).
   - Radio/walkie channel that the monster jams.
4. **Preserve fear with 4–5 players.** Force separation through split objectives, teleports, locked wings and line-of-sight puzzles. Make noise costly. Escalate toward a finale (DEVOUR's scaling, GEI's exorcism pressure, Forewarned's ritual). The comedy can stay; it should be a by-product, not the whole experience.
5. **Readable, fair AI.** Telegraph hunts with audio and heartbeat cues (Phasmo heartbeat within 10 m), give counterplay (UV stun, hiding, distractions), and avoid omniscience.
6. **Onboarding.** An objective board and a short guided first run. DEVOUR, LC and EtB are criticised for having neither.
7. **Session length tuned for mobile.** INFERENCE: 10–20 minute matches. LC's 700-second day and Phasmo's short contracts are good references, versus DEVOUR's "up to an hour".
8. **Replayability through systemic variety, not level count.** Randomised ghost/monster identity plus evidence (Phasmo), procedural layouts (Forewarned, LC), and a social-deduction twist (Shift, MIMESIS). EtB shows that a large number of levels does not hold players.
9. **Earned cosmetics, a gentle live-ops cadence, no pay-to-win.** REPO's in-run cosmetic boxes are popular. Outlast-style seasonal events work. A content cadence of at least one meaningful drop per 2–3 months avoids LC-style 10-month droughts. Do not ship big regressions (Phasmo PCU): use beta branches.
10. **Matchmaking hygiene.** Lobby codes, cross-platform play, quick-play with level- and region-banded matchmaking, server-authoritative anti-cheat for public lobbies, and a "beginner-friendly" lobby tag. These address LC/Forewarned kicking and REPO cheating.
11. **Performance first.** Demonologist's hardware wall and EtB's optimisation complaints show that fidelity hurts reach. On mobile, a stylised lo-fi look (friendslop aesthetic) is both cheaper and culturally accepted.
12. **Networking precedents.**
    - Photon PUN/Voice (REPO, CW, early Phasmo) scales to hundreds of thousands of CCU.
    - Vivox for voice (Phasmo).
    - Unity NGO (LC).
    - EOS P2P with lobby codes for crossplay (EtB).
    - Note CW's Photon room cap (4) and REPO's physics-sync difficulty when choosing a stack for 4–5 player physics.

### 17.7 Mobile-specific observations
- **FACT.** None of the leading co-op horror titles has an official native mobile port as of 2026-10-06. DEVOUR is cloud-streamable (GeForce NOW). Lethal Company's mobile "version" was an unauthorized clone the developer called a likely scam. A Content Warning reviewer notes Roblox clones ("Scream Stream") serve mobile players.
- **INFERENCE.** This is a **white space**. Demand for these brands on phones is strong enough to attract fake listings, and mobile players currently get this genre through Roblox experiences. A polished, native, original 4–5 player co-op horror game with good voice support enters a market with no first-party competitor.

---

## 18. Gaps / evidence insufficient
- Exact networking stacks for DEVOUR, Outlast Trials, Demonologist, GEI, Labyrinthine, Shift At Midnight and Forewarned.
- Official match-duration data for most titles (only LC's 700 s day and DEVOUR's "up to an hour" are documented).
- Reddit sentiment (inaccessible); GDC talks specific to these games (none found).
- Sales for DEVOUR, Demonologist, Labyrinthine, Pacify and EtB.
- "Machine Party" CCU claim (store page not retrievable).

---

## 19. Sources

**Steam primary data (fetched 2026-10-06)**
- Steam store pages: https://store.steampowered.com/app/739630/Phasmophobia/ · https://store.steampowered.com/app/1274570/DEVOUR/ · https://store.steampowered.com/app/1966720/Lethal_Company/ · https://store.steampowered.com/app/3241660/REPO/ · https://store.steampowered.com/app/2881650/Content_Warning/ · https://store.steampowered.com/app/1304930/The_Outlast_Trials/
- Steam appdetails API (price, platforms, descriptions): https://store.steampowered.com/api/appdetails?appids={739630,1274570,1966720,3241660,2881650,1304930,1929610,1618540,1302240,967050,1361000,1562420,1943950,3527290,2827200,3834090,3722330,2208570,2963880,3059070,2695940,2780980,1850740,427410,3949040}&cc=us
- Steam review API (totals and review text): https://store.steampowered.com/appreviews/{appid}?json=1&language=all
- Steam current players API: https://api.steampowered.com/ISteamUserStats/GetNumberOfCurrentPlayers/v1/?appid={appid}
- Steam news API (announcements): https://api.steampowered.com/ISteamNews/GetNewsForApp/v2/?appid={appid}
- Key announcements: Phasmophobia "2026 and Beyond" (2026-06-24) https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1836506165546119 · REPO Q&A 2026 https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1826362059924100 · REPO "Content Situation" https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1825093633187731 · REPO Cosmetics https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1831432155571308 · Pacify "Voices in Darkness" https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1831432155573035 · Pacify voice effects https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1832065502822605 · EtB EOS crossplay https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1832700592791551 · EtB roadmap update https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1831432155579998 · Outlast Trials Roadmap & Season 7.1 https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1842846814447990 · Forewarned News & Future https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1813674388916102 · Shift At Midnight 6-player https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1839041357027013 · Demonologist v2.0.0 https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1822556746159220 · Labyrinthine Console Edition https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1805431065375894 · Labyrinthine Lost in the Sands https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1844751498225900 · GEI hotfix https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1845383656388695 · Content Warning Crossplay https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1828894815554934
- DEVOUR announcements: https://steamcommunity.com/app/1274570/announcements/?l=english · Carnival: https://store.steampowered.com/news/app/1274570/view/520851629825590633

**CCU**
- SteamCharts: https://steamcharts.com/app/739630 · /1274570 · /1966720 · /3241660 · /2881650 · /1304930 · /1929610 · /1618540 · /1302240 · /967050 · /1361000 · /1562420 · /1943950 · /3527290 · /2827200 · /3834090 · /3722330 · /2208570 · /2963880 · /3059070 · /2695940 · /2780980 · /1850740 · /427410 · /3949040
- SteamDB (403 to automated fetch): https://steamdb.info/app/739630/charts/

**Developer / official**
- Kinetic Games voice recognition (VOSK) blog: https://kineticgames.co.uk/blog/phasmophobia-voice-recognition-update
- DEVOUR official site: http://www.devourgame.com/
- Photon case study, R.E.P.O.: https://blog.photonengine.com/r-e-p-o-multiplayer-success-powered-by-photon/
- Photon Voice proximity docs: https://doc.photonengine.com/voice/v1/getting-started/voice-for-pun
- Secret Mode EtB console launch: https://wearesecretmode.com/news/escape-the-backrooms-console-launch

**Wikis (community-maintained, fetched via API)**
- Phasmophobia wiki, Ghost / Evidence / Map / Voice chat / Difficulty / Contract: https://phasmophobia.fandom.com/wiki/Ghost · https://phasmophobia.fandom.com/wiki/Evidence · https://phasmophobia.fandom.com/wiki/Map · https://phasmophobia.fandom.com/wiki/Voice_chat · https://phasmophobia.fandom.com/wiki/Difficulty · https://phasmophobia.fandom.com/wiki/Contract
- Lethal Company wiki, Version History / Time / V80: https://lethal-company.fandom.com/wiki/Version_History · https://lethal-company.fandom.com/wiki/Time · https://lethal-company.fandom.com/wiki/Version_80

**Wikipedia**
- https://en.wikipedia.org/wiki/Phasmophobia_(video_game) · https://en.wikipedia.org/wiki/Devour_(video_game) · https://en.wikipedia.org/wiki/Lethal_Company · https://en.wikipedia.org/wiki/R.E.P.O. · https://en.wikipedia.org/wiki/Content_Warning_(video_game) · https://en.wikipedia.org/wiki/The_Outlast_Trials · https://en.wikipedia.org/wiki/Friendslop · https://en.wikipedia.org/wiki/Yapyap · https://en.wikipedia.org/wiki/Escape_the_Backrooms

**Press / analysis**
- Escapist, Phasmophobia revised 2026 roadmap: https://www.escapistmagazine.com/news-kinetic-reveals-phasmophobia-2026-roadmap-features/
- GameWatcher roadmap: https://www.gamewatcher.com/phasmophobia-updated-2026-roadmap-reveals-13-willow-street-release-date-1-0-launch-delayed-to-2027
- Shacknews, PCU apology: https://www.shacknews.com/article/149107/phasmophobia-player-character-update-apology-patch
- Shacknews, 3M console sales: https://www.shacknews.com/article/144009/phasmophobia-3-million-units · PureXbox: https://www.purexbox.com/news/2025/04/phasmophobia-passes-3-million-console-sales-try-it-for-free-on-xbox
- PCGamesN, Phasmophobia price increase: https://www.pcgamesn.com/phasmophobia/price-increase
- Kitguru, 25M sales headline: https://www.kitguru.net/tech-news/mustafa-mahmoud/phasmophobia-hits-new-sales-milestone-with-over-25-million-copies-sold/
- GamesRadar, LC V80: https://www.gamesradar.com/games/horror/after-nearly-1-year-viral-steam-horror-hit-lethal-company-is-back-with-another-big-update-boasting-3-new-creatures-that-are-sure-to-leave-my-pals-and-me-screaming/
- GameRant, LC V70: https://gamerant.com/lethal-company-new-giant-sapsucker-creature-radar-rework/
- PocketGamer.biz, LC mobile scam: https://www.pocketgamer.biz/lethal-company-developer-deems-mobile-app-a-scam
- Push to Talk / Game Industry Library, LC analysis: https://gameindustrylibrary.com/documents/pushtotalk-how-lethal-company-sold-10-million-copies
- GamesRadar, REPO revive guide: https://gamesradar.com/games/horror/repo-revive
- Gamemeca, Outlast 90% discount: https://www.gamemeca.com/en/view.php?gid=1781318 · getjumpscared record: https://getjumpscared.com/news/the-outlast-trials-just-hit-its-highest-ever-player-count-thanks-to-huge-steam-sale/ · ixbt: https://ixbt.games/en/news/2026/10/05/440326-urok-dlia-izdatelei-the-outlast-trials-ustanovila-rekord-posle-bolsoi-skidki-v-steam.html
- GamingOnLinux, Outlast Invasion: https://gamingonlinux.com/2025/10/the-outlast-trials-is-getting-a-brutal-looking-pvp-invasion-mode
- OpenCritic, EtB 1.0 surge: https://opencritic.com/news/22545/co-op-horror-game-is-blowing-up-on-steam
- Gematsu, EtB console: https://www.gematsu.com/2026/05/escape-the-backrooms-for-ps5-xbox-series-now-available
- Shift At Midnight: OpenCritic https://opencritic.com/news/34984/new-co-op-horror-game-launches-to-strong-90-very-positive-reviews · TechJuice https://www.techjuice.pk/shift-at-midnight-the-viral-co-op-horror-game-taking-over-steam-xbox/ · Dexerto https://www.dexerto.com/gaming/new-viral-horror-game-has-you-serving-customers-while-working-out-if-theyre-human-or-not-3391448/
- GameRant, Machine Party (unverified): https://gamerant.com/new-co-op-steam-horror-party-game-machine-party-reviews/
- MIMESIS: Inven Global AI update https://www.invenglobal.com/articles/22813/relu-games-mimesis-receives-ai-enhancements-and-content-expansion · 2M sales https://www.invenglobal.com/articles/23724/relu-games-mimesis-surpasses-2-million-units-in-cumulative-sales · CogConnected https://cogconnected.com/2026/07/co-op-horror-game-mimesis-sold-over-2-million-copies-worldwide/ · Khan (1M in 50 days) https://sports.khan.co.kr/en/article/202512221416377
- AppMagic, friendslop 2025 (body JS-rendered; figures from search snippet): https://appmagic.rocks/blog/friendslop-steam-games-2025
- GamesRadar, "We proudly wear the friendslop badge" (body not retrievable): https://www.gamesradar.com/games/co-op/we-proudly-wear-the-friendslop-badge-peak-studio-unpacks-one-of-the-biggest-trends-on-steam-and-beyond-after-studying-games-like-repo-to-find-out-what-makes-them-fun/
- Content Warning Photon cap (mod docs): https://thunderstore.io/c/content-warning/p/cantaloops/Unserious/v/1.0.4/required
- Lethal Company NGO modding: https://thunderstore.io/c/lethal-company/p/DrFeederino/LC_API_V50/v/3.4.13/ · https://thunderstore.io/c/lethal-company/p/Saradora/UnityNetworkMessages/
- Phasmophobia voice chat (Photon to Vivox, PTT keys): https://progameguides.com/phasmophobia/how-to-talk-in-phasmophobia/
