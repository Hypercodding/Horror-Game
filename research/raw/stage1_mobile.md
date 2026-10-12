# Stage 1 — Mobile Competitor Research (Horror + PUBG Mobile polish benchmark)

**Prepared:** 2026-10-06 | **Scope:** research only, for an original mobile-first 4–5 player co-op supernatural horror game.
**Labels used:** **FACT** (with source), **INFERENCE** (my reasoning from evidence), **Evidence insufficient**.

---

## 0. Method and data caveats

- **Google Play data** (rating, review count, download band, "Updated on" date, Contains ads / In-app purchases flags, visible "most relevant" reviews) were pulled directly from each Play listing (`hl=en_US&gl=US`) on **2026-10-06**. Play shows download *bands* (e.g. "10M+"), not exact counts.
- **App Store data** (average rating, rating count, version, version date, size, price) came from Apple's public iTunes Search API (`itunes.apple.com/search`) on 2026-10-06. Version history and IAP lists came from the public apps.apple.com listing.
- **Recent-review theme counts** come from Apple's public customer-review RSS feed (US store, newest first, up to 500 reviews per app). I counted reviews matching keyword groups (ads; lag/crash/bug; controls; servers/lobby/match; cheat/hack; pay-to-win/price; content/maps; voice/mic; battery/heat/fps; progress/save). **This is a keyword heuristic.** Read the counts as a rough signal (INFERENCE-grade), not exact measurement. Some reviews are jokes or trolling, and the feed mixes languages.
- **Sensor Tower** figures quoted are from Sensor Tower's own public blog posts (US Android only, weekly figures).
- **I did not invent any number.** Where I could not find a figure, it is marked Evidence insufficient.

---

## 1. Summary scoreboard (as of 2026-10-06)

| Game | Developer | Mode | Google Play (rating / reviews / downloads / last update) | App Store US (rating / #ratings / last version date) | Monetization |
|---|---|---|---|---|---|
| **The Ghost – Multiplayer Horror** | Gameplier Ltd | Online co-op up to 5, PvE + PvPvE | 3.9 / 154K / **10M+** / Aug 19 2026 | 3.91 / 4,429 / v1.78 Aug 21 2026 | Ads + IAP ($0.99–$4.99 XP/skins/offers) |
| Horrorfield | Skytec Games (Play seller now "CHEELY APPS (CHILI APPS), TOO") | 1 killer vs survivors (heavy bot use reported) | 4.1 / 716K / **10M+** / Apr 8 2026 | 4.36 / 9,675 / v1.9.1 Jan 28 2026 | Ads + IAP (gold up to $49.99, Premium) |
| Eyes – The Horror Game | Fearless Games | Solo/offline + online co-op + Versus | 4.5 / 895K / **100M+** / Oct 2 2026 | 4.61 / 14,792 / v8.1.0 Oct 4 2026 | Ads + IAP (maps/monsters $1.49, remove ads $2.99, keys) |
| Granny | DVloper | Solo | 4.3 / 4.37M / **500M+** / Jun 6 2026 | 4.35 / 101,352 / v1.8.4 May 1 2026 | Ads + IAP |
| Granny 3 | DVloper | Solo | 4.2 / 628K / **100M+** / Aug 9 2026 | Evidence insufficient (not surfaced by API search) | Ads |
| Evil Nun | Keplerians | Solo | 4.3 / 624K / **50M+** / Nov 18 2025 | 4.45 / 15,089 / v1.9.1 Mar 19 2025 | Ads + IAP |
| Ice Scream 1 | Keplerians | Solo | 4.4 / 432K / **100M+** / Oct 1 2026 | 4.55 / 90,413 / Oct 1 2026 | Ads + IAP |
| Specimen Zero – Online horror | Café Studio Games (solo indie dev) | Solo + online co-op | 4.1 / 405K / **50M+** / Mar 10 2026 | 4.08 / 137 (paid $1.99 on iOS) / Aug 5 2024 | Ads + IAP (Android) |
| Death Park | Euphoria Horror Games (Anton Nazarov) | Solo | 4.6 / 251K / **10M+** / Sep 1 2026 | 4.56 / 16,580 / Jul 10 2026 | Ads + IAP |
| Mimicry: Online Horror Action | Euphoria Horror Games | 8 survivors vs 1 shapeshifter, voice chat | 4.4 / 255K / **10M+** / Sep 2 2026 | 4.53 / 6,537 / Jun 4 2026 | Ads + IAP + $2.49 subscription |
| The Baby In Yellow | Team Terrible | Solo | 4.3 / 683K / **100M+** / Jul 1 2026 | 4.33 / 49,370 / Jul 2 2026 | Optional ads + IAP |
| Identity V | NetEase | 1 hunter vs 4 survivors | **2.7** / 807K / 10M+ (global Play listing only) / Sep 8 2026 | 4.65 lifetime / 132,759, but recent reviews average ~1.85 | Gacha + IAP (Echoes up to $99.99) |
| Cursed House Multiplayer (GMM) | "SUSSY BAKA DEV" | Granny-style online co-op/PvP | 4.3 / 65.5K / **10M+** / Apr 2 2026 | 4.03 / 1,021 | Ads + IAP |
| Escape from Mental Hospital | Peaksel Games | Solo puzzle-escape | 4.6 / 95.3K / **10M+** / Sep 29 2026 | — | Ads + IAP |
| Poppy Playtime Ch.1 / 2 / 3 / 4 | Mob Entertainment | Solo, **paid** | 4.3 (1M+) / 4.0 (500K+) / 4.4 (100K+) / 4.2 (100K+) | Ch1 $2.99, Ch3–4 $4.99, 1.4–2.4 GB | Premium, no ads |
| Super Dark Deception | Glowstick Entertainment | Solo, paid | 3.9 / 1.1K / 10K+ | — | Premium |
| Dark Deception: Monsters & Mortals | Glowstick | Multiplayer | **Not on mobile** (PC/Xbox only) | — | — |
| Dead by Daylight Mobile | NetEase / Behaviour | 1v4 | **Shut down 2025-03-20** | — | — |
| Mortal Company: Co-op Horror (Lethal Company-like) | AlexKos Dev | 1–6 co-op | 4.5 / 29.7K / 1M+ / last update Dec 31 2025 | — | Ads + IAP |
| Backrooms Company Multiplayer | Sushi Studios | Solo/co-op | 4.7 / 24.5K / 1M+ / Jul 12 2026 | — | Ads + IAP |
| The Boiled One: Horror Game | Sushi Studios (iOS seller: Pedro Crispim) | Solo | 4.5 / 20.3K / 1M+ | 4.5 / 19,570 / Oct 3 2026 | Ads |
| Horror Playtime: Multiplayer | Notang (iOS: ARDA SAYIR) | Up to 6 online | 4.0 / 5.64K / 1M+ / Oct 3 2026 | 4.13 / 230 / released Mar 23 2026 | Ads + IAP |
| **PUBG MOBILE** | Level Infinite / Tencent (LightSpeed) | Battle royale | 4.3 / **48.7M** / **1B+** / Sep 18 2026 | 4.32 / 1,609,552 / v4.6.0 Sep 9 2026, 3.96 GB | Passes, cosmetics, Prime subscriptions |

Sources: Google Play listings and iTunes API (URLs in §7). All values are **FACT** as displayed on 2026-10-06.

**Headline INFERENCE:** On mobile, the biggest horror numbers come from **cheap, ad-funded, solo, single-house "escape the stalker" games** (Granny 500M+, Ice Scream/Eyes/Baby in Yellow 100M+). **Online co-op horror tops out around the 10M+ band** (The Ghost, Mimicry, Horrorfield, Cursed House Multiplayer). Nobody owns a polished, PUBG-quality co-op horror experience on mobile. This is an open gap.

---

## 2. Per-game deep dives

### 2.1 The Ghost – Multiplayer Horror (Gameplier Ltd) — closest direct competitor

**Identity and status**
- FACT: Developer is **Gameplier Ltd** (Play package `com.Gameplier.TheGhost`, iOS id 1557035248). It runs on Android and iOS. It launched on iOS on **2021-05-22**. Website theghostgame.com, plus a Discord. Sources: [Play](https://play.google.com/store/apps/details?id=com.Gameplier.TheGhost&hl=en_US), [App Store](https://apps.apple.com/us/app/the-ghost-multiplayer-horror/id1557035248).
- FACT: The task brief said "Ghost Studio / similar". That is wrong. The developer is Gameplier Ltd. I found no native Steam/PC version, only Android emulation via BlueStacks ([BlueStacks](https://www.bluestacks.com/campaign/com.Gameplier.TheGhost/en)). v1.72 (2025-12-12) did add "controller and mouse support".
- FACT (2026-10-06): Play 3.9★, 154K reviews, **10M+ downloads**, updated Aug 19 2026, Teen rating, contains ads and IAP. App Store 3.91★ from 4,429 ratings, v1.78 dated 2026-08-21, **1.2 GB** install, iOS 13+.
- FACT: Update cadence was frequent through 2025: about 25 builds between Jan 2025 and Jan 2026. Then **no build from v1.76 (Jan 23 2026) to v1.77 (Aug 11 2026), a gap of about 6.5 months** (App Store version history).

**Core loop and content** (FACT, from the store description and patch notes)
- **Players:** up to 5. You play as a survivor (find parts, solve puzzles, escape) **or as the ghost** (a player-controlled antagonist who "devours souls").
- **Maps:**
  - **New Wishlie Hospital**: escape through the garage door.
  - **High School**: rescue trapped students.
  - **Cursed Apartments**: an elevator descent where you spot anomalies. If you miss one, the elevator sends you back to the top floor. There is an explicit **"Exit 8" guessing mode**, borrowed from the viral *The Exit 8* anomaly-spotting genre.
  - **Slaughterhouse** (released June 2025): Phasmophobia-style evidence. You "locate ghost room with thermometer", a "candle" acts as evidence, and there are EMF Reader and "ghost reader" perks.
- **Systems:**
  - A **perk tree** with premium perks (EMF Reader, Healer, Security Camera, Graspmaster) and event-only "special perks" (Cursed Doll, Ghost Path, Wildcard, Mind Control, Premonition, Ghost Cage, Adrenaline Shot).
  - Leagues ("bronze league").
  - A **competitive ladder**. In Oct 2025 it was changed from PvE to **PvPvE with 1v1 to 5v5 competitive modes**.
  - **Replays**, speedrun events, quests, clans, skins with "1 in X" rarity, and an XP exchange.
  - Report option and **trust-factor system** (added Jan 2025).
  - **Easy (no ghosts) difficulty** (added Jan 2025).
  - **Revive:** "up to 3 teammates can be revived, reviving a dead teammate will sacrifice you" (Dec 2025).
  - Hiding spots, including toilets (Jan 2026).
  - Item **outline hints** replaced the earlier item hints (Jul 2025).
- **Voice chat:** yes. There was a fix for voice chat breaking when a player re-enters a match (Jun 2025). Reviews mention microphone echo.
- **Monetization:** ads (including interstitials), XP packs, "Gold XP" (premium XP), skins, personal offers, limited-time deals ($0.99–$4.99 on iOS). Dec 2025 note: "Reduced optional ads for a skin".
- **Network infrastructure:** several patch notes mention reachability. Examples: "Added fallback API for better reachability", "API reachability improvements, added an extra API fallback", "Lobby connection improvements", "Credentials expiration, connection improvements", and an IPv6 profile-load fix. **INFERENCE:** they run a backend API plus room-based sessions (probably Photon-style or similar; architecture Evidence insufficient). Connectivity in some regions has been a recurring problem.

**What players LOVE** (FACT: review quotes)
- Playing scared with friends over voice. Example: "I play this game w my pookie every day when we call…" (5★, 2026-07-23). Another: "played it with my boyfriend who was like 5 hours away" (5★, 2026-08-19).
- Realistic graphics. One player said "the graphics is so realistic that it almost feels like if you're really there" (Play, 3★, 2025-09-11).
- Phasmophobia-like vibe on a phone: "this game just gives me phasmophobia vibes" (Play, 2021).
- Jumpscares that are funny in a group.

**What players HATE**
- **Joining friends / room creation fails.** This is the biggest pain point in negative iOS reviews (21 of 160 negative reviews hit server/lobby keywords). Examples:
  - "impossible to access private servers and visit friends at all" (1★, 2026-06-11).
  - "we spend 2 hours on trying to figure it out… decided to delete it" (2026-06-01).
  - "server unreachable with the correct ips" (1★, 2024-10-08).
  - "Постоянно не дает создать комнату" ("constantly won't let me create a room", 2★, 2026-09-21).
  - Chinese review: "server is unreachable… not my network" (1★, 2025-06-14).
  - "paste my friend's ID, it pasted mine" (2★, 2026-07-31).
- **Ads during play and in the lobby.** Examples:
  - "ad break during game play?… ad pops up and automatically disconnects me from the room" (1★, 2025-10-28).
  - A Russian review counted 3 ads in the lobby on first launch, then 2 more mid-run (1★, 2026-07-30).
- **Repetition / too few maps.** "add more maps i get bored of playing the same maps" (3★, 2026-04-11). Many "more maps" requests.
- **XP for failed runs.** "making it far in the game should reward SOME xp instead of basically 0" (Play, 2022).
- **Unclear objectives for new players.** "There is no way to know where to actually find the items needed" (1★, 2026-08-17). A Turkish review says you may not understand the goal on first entry and must watch internet videos.
- **Anomaly logic feels unfair** (Apartments): reviewers complain the elevator resets them even after they saw the anomaly (Spanish and Turkish 1★ reviews, Aug–Sep 2026).
- **Ranked moved to PvP.** Chinese reviews ask to "change ranked back to PvE" (1★, 2026-08-06; 5★ "能不能回调pve", 2026-08-09).
- Glitches and desync: "end up somewhere I wasn't even at" (1★, 2026-08-29).
- No cloud save via Google Play Games (Play 3★, 2025-09-11).
- Mic not working (2026-04-21). "Game has no sound" (2026-02-21).

**What players ask the devs to fix:** reliable friend invites and rooms; fewer or no forced ads; more maps and monsters; account linking / cloud save; XP on loss; better onboarding; a PvE ranked option.

**What makes them RETURN (INFERENCE from reviews and patch notes):** a regular friend group on a call; events with exclusive perks (New Year, Halloween, Clan Anniversary); a new map drop (patch notes show a "New Map release countdown" was used); the ranked ladder.

**What makes them QUIT:** failing to get into a room with a friend in the first session; ads breaking a run; the same 4–5 maps.

**What a new game can do better:**
1. A one-tap invite / deep link / party code that just works. Join-in-progress, with host migration.
2. **No forced ads inside a run.** Sell cosmetics instead.
3. Teach the objectives inside the game.
4. Keep PvE progression separate from PvP ranking.
5. Ship more maps, plus run variety (procedural objectives and monster rotation).
6. Partial XP for failed runs.
7. Cross-device account linking from day one.

---

### 2.2 Horrorfield (Skytec Games)

- FACT: 4 survivors vs 1 "psycho" in the original pitch ([App Store](https://apps.apple.com/us/app/-/id1351585483)). The current Play description says "Join the camp of 7 survivors" with role classes: Basketball player (fast), Doctor (heals), Engineer (repairs and crafts), Thief (stealth), Mercenary, Scientist, and more. Generators unlock the exit. There is crafting at workshops and leveling. Released on iOS **2019-04-29**. Play 4.1★, 716K reviews, **10M+**, last updated Apr 8 2026. iOS 4.36★ from 9,675 ratings, 431 MB. IAP gold packs from $0.99 to $49.99, plus "Premium".
- FACT: The App Store version notes from 2024 to 2026 are all the same generic text ("We fixed minor bugs…"). There is no visible content cadence.
- **Players HATE:**
  - **"It's all bots."** Examples:
    - "full of bots and there's not a lot of players" (3★, 2026-08-16).
    - "we need to play online with our friends or match with random real players not some bots who knows our exact location" (4★, 2026-07-14).
    - "your team doesn't heal you or save you from the cages" (2★, 2026-07-04).
    - TapTap community comments describe the game as mostly bots, with "no microphone, and no events" ([TapTap](https://www.taptap.io/app/161587)).
  - **Unfinished progression:** "you can't even pass chapter 7 and unlock clans" (2026-09-09). "where is charlie? where is the machete? finish game" (2026-08-11). "it's been years now" (2026-06-24).
  - **Ads during active matches:** "full screen ads while playing the game at least don't put ads in game during a active match" (1★, 2026-06-13).
  - **Purchases not delivered:** "$1.99 package… I haven't seen anything yet" (Play, 2026-05-25).
  - **Account / login loss** (16 negative iOS hits for progress/save).
- **Players LOVE:** character stories and role variety. "they gave everyone stories, amazing designs, mechanics that actually work" (Play, 2026-09-15). Players also like a long progression ("a game of progression not a game of getting everything").
- **Players ASK:** a way to fight back or break free; hiding places; leaderboards; friends lists; real online matchmaking; team chat.
- **INFERENCE / lesson:** Horrorfield shows what happens when an online horror game can't fill lobbies. Bots replace humans, the community notices, and "multiplayer" becomes a trust problem. **Lesson:** design for small concurrency. Use region-flexible matchmaking, label bots honestly, and make good AI teammates as backfill, not as a hidden replacement.

---

### 2.3 Eyes – The Horror Game (Fearless Games) — longevity case study

- FACT: Released on iOS **2013-04-11**. Still updated weekly to monthly in 2026: v8.1.0 on Oct 4 2026, with v8.0.x builds in Feb, Mar, Jul, Aug, and Sep 2026. Play **100M+**, 4.5★, 895K reviews. iOS 4.61★ from 14,792 ratings, 226 MB install (small).
- FACT core loop: search rooms, collect bags of money, escape while a monster hunts you. A map is available, and **"Eye runes" let you see through the monster's eyes**. Solo/offline, **online co-op**, **Versus**, and Endless modes. Leaderboards, including "Fewest Steps" and "Door Limit". Daily challenges with shareable results. **Custom monster creator** (your own images and sounds). Monsters: Krasue, Charlie, Good Boy, Ursula. Maps: Mansion, Hospital (redesigned Feb 2026 for the 13th anniversary), School. ([Play](https://play.google.com/store/apps/details?id=com.eyesthegame.eyes&hl=en_US), [App Store](https://apps.apple.com/us/app/id631771776))
- FACT: 2026 patch notes added graphics settings, brightness control, controller and keyboard/mouse support, "Improved returning to gameplay after ads", and "Improved multiplayer connection checks".
- FACT monetization: individual maps and monsters for $1.49–$1.99, Remove ads $2.99, 1000 keys $1.49. One Play review (2023) complains that "multiplayer mode that costs keys, which you watch ads for or buy… throws people away".
- **Players HATE:** a recent Play review (2★, 2026-09-08) says "too simple… you cant even duck or jump… 5* reviews are very very similar and they are likely fake" (that is the reviewer's claim, unverified). Gating multiplayer behind ads/keys.
- **Players LOVE:** easy to learn and hard to master, growing lore, smooth performance, nostalgia.
- **INFERENCE / lesson:** A tiny-footprint, readable, replayable loop with leaderboards and shareable results can sustain a decade. Small install size is a feature.

---

### 2.4 Granny series (DVloper) — the mobile-horror mass-market benchmark

- FACT: Granny (Android 2017-11-24) has **500M+ Play downloads**, 4.3★ from **4.37M reviews**. Granny 3 (2021-06-03) has 100M+ and 4.2★. Granny Chapter Two on iOS has 4.35★ from 19,133 ratings. ([Play](https://play.google.com/store/apps/details?id=com.dvloper.granny&hl=en_US), [Wikipedia](https://en.wikipedia.org/wiki/Granny_(video_game_series)))
- FACT core loop: escape a house in 5 days. Granny "hears everything" (drop an item and she comes running). Hide in wardrobes or under beds. Multiple exits: front door, car, sewer. Several difficulties, including practice mode. Holiday themes.
- FACT (Sensor Tower, US Android, Q2 2025): Granny still peaked at about 19K weekly downloads and **about 188K active users** in late June 2025, eight years after launch ([Sensor Tower Q2 2025](https://sensortower.com/blog/2025-q2-android-top-5-horror%20games-units-us-60132088241bc16eb811cc28)).
- **Players LOVE:** "the house layout is so perfect… It never feels unfair, as granny doesn't teleport & is functionally very consistent" (Play, 2026-07-18). Endless replay through Easter eggs, themes, and difficulties.
- **Players HATE / ASK:** no auto-save. Granny 3: "the joystick feels pretty sluggish… I have to practically bring my thumb to nearly the top of the screen just to even go full speed… should be given a setting" (Play, 2026-09-16).
- **Demand signal for co-op Granny:** the fan-style **Cursed House Multiplayer (GMM)** has **10M+ downloads**, and its sequel has 5M+ (FACT, Play). Reviewers ask for an **offline LAN / hotspot mode** (Play, 2026-08-23) and complain about ads looping that force a room rejoin. They also note that "Multiplayer… does make the game a lot easier… easy to bore yourself if you're on spectate".
- **INFERENCE / lessons:**
  1. Consistent, readable AI rules (no teleporting, sound-driven hearing) make a monster feel fair.
  2. A single dense, replayable map works.
  3. Co-op makes stalker games easier, so monster pressure must scale with player count.
  4. Spectating after death is boring, so downed and dead players need something to do.

---

### 2.5 Keplerians (Evil Nun, Ice Scream) — the volume-publisher model

- FACT: Evil Nun 50M+ (4.3★, 624K reviews). Evil Nun 2 10M+. Ice Scream 1 **100M+** (4.4★). Ice Scream 8 10M+ (4.6★). Evil Nun Rush (a roguelite spin-off with randomly generated floors and power-ups) 1M+. (Play)
- **Players HATE (2026):**
  - Ice Scream 1 (Aug 2026): "The ads ruin the entire experience… fail to hit the little buttons ads make you press… causes the entire game to restart… in-app purchases right on the gameplay UI itself. The AI voices are the icing on the cake."
  - Another (Jun 2026): the remaster now **requires internet**, has AI voices instead of real voice acting, and an "item list" was replaced by "watch an ad to find them".
  - Evil Nun 2: "I paid for ad free twice and there are still ads. There's no option to save progress."
  - Evil Nun: you can't hear the nun over your own footsteps. This is an audio-mix fairness issue.
- **INFERENCE:** Aggressive ad and IAP layering on a beloved IP visibly hurts sentiment. AI-generated voices are a reputational risk (see also Identity V, §2.9).

---

### 2.6 Specimen Zero (Café Studio Games)

- FACT: Play **50M+**, 4.1★, 405K reviews, updated Mar 10 2026. On iOS it is a **paid $1.99** app with only 137 ratings, last updated Aug 2024. It is a solo indie developer ("I am an independent developer"). Big map (buildings, hospital, labs), puzzles, a stealth monster that **sees and hears**, and **online multiplayer** where friends must use "the same version… and selected the same Region" to connect. Headphones recommended.
- **Players HATE:** "Every time my friends and I try to play, it kicks one of us after about five to ten minutes" (Play, 2024-07-09). Doors stop working when the monster is near. Crucial items despawn.
- **Players ASK:** darker halls and a brighter flashlight, hide under benches, a kick-out timer on hiding spots, droppable inventory, throwable distractions.
- **INFERENCE:** Manual region selection and version matching cause co-op friction. Players want stealth tools: hiding, distractions, light management.

---

### 2.7 Death Park (Euphoria Horror Games)

- FACT: Play 10M+, 4.6★, 251K reviews. iOS 4.56★ from 16,580 ratings. A clown horror game in a carnival with puzzles, difficulty options, and strong audio.
- **Players LOVE:** "audio designs", "not just finding keys… there's puzzles". **Players HATE:** ads during gameplay, only two skins. Ads are the top negative theme on iOS (21 of 49 negative reviews).

### 2.8 Mimicry: Online Horror Action (Euphoria Horror Games)

- FACT: **8 survivors vs 1 shapeshifting monster** that "can transform into any player" (social deduction, *The Thing*-inspired). Real-time voice chat, avatar customization, 3 maps (Polar Base, School, Space Station), Deathmatch mode. Play 10M+, 4.4★. iOS 4.53★ from 6,537 ratings. $2.49 Premium subscription. Since 2025, patch notes are mostly "new items for upcoming seasons".
- **Players LOVE:** open-lobby voice chaos: "The absurd things people say… it's hilarious" (Play, 2022). Small storage size.
- **Players HATE:** ads that won't close and force a restart; you can't add friends by username; falling-through-map glitches; needing to buy gold for clothes.
- **INFERENCE:** Proximity/open voice is itself a content engine for horror comedy and streamer clips. Social deduction ("anyone could be the monster") is a proven mobile hook.

### 2.9 Identity V (NetEase) — the top-grossing mobile asymmetric horror, and a warning

- FACT (historic): 50M downloads in China in the first month, **100M downloads**, and **10M DAU** reported by July 2018 ([PocketGamer.biz interview, 2018-07-12](https://www.pocketgamer.biz/asia/interview/68562/asymmetrical-horror-neteases-sylar-pan-and-qi-chen-on-hitting-100m-downloads-and-identity-v/)). Japan was reported as about 80% of revenue in 2019 (Udonis/GameWorldObserver, secondary).
- FACT (2026-10-06): global Play listing **2.7★** (807K reviews). App Store lifetime 4.65★ from 132,759 ratings, but the **last 500 US reviews (2026-04-26 to 2026-10-04) average about 1.85★**. Install is about **3.7 GB on iOS**. Gacha ("randomized virtual items"). Echo packs up to $99.99.
- FACT: In **April 2026** players accused NetEase of using **generative-AI art** in promos and event art. The result was an organized April 23 boycott (uninstalls, a spending freeze) and a statement from the r/IdentityV mods ([Bittopup news summary](https://news.bittopup.com/news/identity-v-ai-backlash-2026-is-the-april-23-boycott-worth-it), secondary source).
- **Recent complaints** (iOS RSS, 2026): AI art (many 1★); **S-tier skins at about $50** being too pricey; **account recovery** failures ("lost my account and have 50+ receipts", 2026-10-04); ping; install size over 20 GB on Android ("way too big (20+ gb)… power creep, feature creep, too much monetization, too many events", Play 2026-09-06).
- **Players LOVE:** lore, gothic art, chase skill ("The thrill of pulling off a great kite"), a social and family game.
- **Lesson (INFERENCE):** Mobile asymmetric horror can be huge, but trust collapses through gacha pricing, AI-art backlash, bloat, and account recovery problems. Human-made art direction and fair cosmetics are selling points.

### 2.10 Dead by Daylight Mobile (NetEase / Behaviour) — shutdown history

- FACT timeline:
  - Launched April 2020. Reviewed by Pocket Tactics on 2020-04-25 (8/10).
  - Pulled and **relaunched by NetEase on 2022-04-28**, with more than 1M pre-registrations ([Famitsu](https://www.famitsu.com/news/202204/28259998.html), [MobileMatters](https://mobilematters.gg/gaming/dead-by-daylight-mobile-is-back-and-better-than-ever)). It had 28M+ downloads before the relaunch (MobileMatters).
  - Delisted from stores and IAP cut off on **2025-01-16**. **Servers shut down 2025-03-20.**
  - Official reason: "shifts in the company's development and operational strategies" ([Sportskeeda](https://sportskeeda.com/mobile-games/netease-shut-dead-daylight-mobile-operations-2025), [Siliconera, 2024-12-18](https://www.siliconera.com/dead-by-daylight-mobile-dies-in-march-2024-as-shutdown-announced/); that headline wrongly says 2024, the body says 2025).
  - Progress migrated to PC/console via a "Welcome Package" that scaled with spending. **No refunds in the US.**
  - Banned in India along with other NetEase titles (Sportskeeda).
- FACT (Pocket Tactics review): "iffy touch controls". Button presses didn't register on the first try. **Skill checks required tapping a "tiny portion of the screen"**. Visuals like "an upscaled PS2 game". "Insanely long loading times". On the positive side, it was "butter smooth", battery-friendly, and "one of the least greedy free-to-play games" ([Pocket Tactics](https://www.pockettactics.com/dead-by-daylight-mobile/review)).
- **INFERENCE / lessons:**
  1. A direct PC port of an asymmetric horror game with small touch targets and long loads underperformed even with a giant IP.
  2. Publisher-strategy risk is real. Players lost their mobile purchases.
  3. Design touch-first: large tap areas, forgiving timing windows, short load times. Build cross-progression in from day one.

### 2.11 Poppy Playtime mobile (Mob Entertainment)

- FACT: Each chapter is a separate **paid** app. iOS: Ch1 $2.99 (1.4 GB), Ch3 $4.99 (2.4 GB), Ch4 $4.99 (2.3 GB). Play downloads: Ch1 1M+, Ch2 500K+, Ch3 100K+, Ch4 100K+, with steep chapter-to-chapter falloff. Play ratings 4.0–4.4.
- **Players HATE:** being sold separate chapters ("could've just made chapter 1 cost more… and had it come with all chapters"); thin content in Ch1; lighting artifacts and laggy fog on mobile; crashes at fixed story points; **missing FOV and frame-rate cap settings** (Ch3 review, 2025-07-21).
- **Players LOVE:** GrabPack mechanic, lore, near-PC fidelity, controller (Backbone) support.
- **INFERENCE:** A huge PC/YouTube IP translated to only about 1M paid mobile installs. Premium episodic sales on mobile are a weak model compared with F2P. The mobile audience expects FOV, frame-rate, and controller options.

### 2.12 Dark Deception: Monsters & Mortals

- FACT: **Not released on mobile.** It is on PC (Steam/Epic) and Xbox only ([Steam](https://store.steampowered.com/app/1266690/), [Xbox](https://www.xbox.com/games/store/-/9PJLNQFN8835)). Glowstick's mobile presence is **Super Dark Deception**, a paid retro take with 10K+ downloads and 3.9★ on Play. Reviews cite out-of-map respawns, doors that won't open, and teleport clipping.

### 2.13 The Baby In Yellow (Team Terrible)

- FACT: Play **100M+**, 4.3★, 683K reviews. iOS 4.33★ from 49,370. Sensor Tower: about 69K weekly US Android downloads at an early-May 2025 peak.
- **Players LOVE:** story, multiple endings, collectibles (tapes, storybooks), replay goals. A reviewer says the game now has "NO ads, except for optional ones for getting outfits" (2026-02-13). **Players HATE:** controls under pressure ("running into walls and dropping things"); progress lost on a device change.
- **INFERENCE:** Moving to optional (rewarded) ads only improved sentiment.

### 2.14 2025–2026 breakouts and emerging mobile horror (evidence-checked)

- FACT, Sensor Tower US Android top horror:
  - **Q2 2025:** Sprunki Beat (peak 78K weekly downloads), Meme Bots Brainrot Chase Rooms, The Baby In Yellow, Nightmare Puzzles: The Unknown (peak 83K active users), Granny (188K active users).
  - **Q3 2025:** Sprunki Beat, Escape from Mental Hospital (Peaksel; peak revenue about $5.8K/week), Monster Shooter: Survival FPS (peak 347.6K active users), Monster Studio, Sprunki Monster Music Beats.
  - Sources: [Q2](https://sensortower.com/blog/2025-q2-android-top-5-horror%20games-units-us-60132088241bc16eb811cc28), [Q3](https://sensortower.com/blog/2025-q3-android-top-5-horror%20games-units-us-60132088241bc16eb811cc28).
- **INFERENCE:** The "horror" chart on mobile is dominated by kid-skewing, meme-driven, ad-monetized titles (Sprunki, brainrot) with small revenue. No premium co-op horror broke out in 2025–26 at scale. I found **no evidence of a 2025–2026 mobile co-op horror breakout above the 10M+ band.**
- FACT, newer mobile co-op entrants (small but rated well):
  - **Horror Playtime: Multiplayer**: iOS release 2026-03-23, up to 6 players, Play 1M+, 4.0★. Reviewers ask for account save and report odd joins into "offline" sessions.
  - **Backrooms Company Multiplayer**: 1M+, 4.7★. "When the host leaves mid game the room is no longer playable"; ads after every solo run; restart after an ad.
  - **Mortal Company**: a Lethal Company-like, 1M+, 4.5★. "devs have abandoned this game. no update in about 5 months".
  - **The Boiled One** (based on an internet ARG): 1M+ on Play, 19.6K iOS ratings. Ads are the top negative theme (51 of 112 negative iOS reviews).
- **INFERENCE:** PC co-op horror hits (Lethal Company, R.E.P.O., Phasmophobia, Content Warning) are being cloned on mobile by tiny teams. The clones show demand (1M+ each with high ratings) but suffer from host-leave failures, ad overload, and abandonment. **The space is open for a well-funded, well-supported original.**

---

## 3. Cross-game "Mobile Horror Lessons"

### 3.1 What players LOVE (consistent across titles)
1. **Being scared together on voice.** This is the #1 positive in The Ghost and Mimicry, and among Cursed House Multiplayer players ("ability of voice chat and joining your friends game"). FACT, from reviews.
2. **Fair, readable monsters with consistent rules.** Granny "doesn't teleport". Monsters hear noise (Granny, Specimen Zero). FACT.
3. **Dense, replayable maps with multiple exits and secrets** (Granny, Eyes, Death Park). FACT.
4. **Lore and collectibles** (Baby in Yellow, Poppy, Eyes, Identity V). FACT.
5. **Strong audio design** (Death Park, Eyes). FACT.
6. **Character roles with abilities** (Horrorfield classes, Identity V). FACT.

### 3.2 What players HATE (ranked by recurrence in evidence)
1. **Ads, especially interstitials during a run, ads that disconnect you from a room, or ads that restart the game.** Seen in The Ghost, Horrorfield, Ice Scream, Death Park, Mimicry, Backrooms Company, Cursed House Multiplayer 2, and The Boiled One. FACT.
2. **Can't play with friends.** Room creation fails, IDs don't work, host-leave kills the room, region/version mismatch. Seen in The Ghost, Specimen Zero, Backrooms Company, Mimicry ("can't add friends by username"). FACT.
3. **Bots disguised as players / empty lobbies** (Horrorfield). FACT.
4. **Lost progress / no cloud save / account recovery failures.** Seen in Granny, Evil Nun 2, Baby in Yellow, Horrorfield, Identity V, Horror Playtime, and PUBGM. FACT.
5. **Sluggish or imprecise touch controls**: Granny 3 joystick, DBD Mobile tiny skill-check tap zone, Hello Neighbor misclicks, Garten of Banban camera. FACT.
6. **Content drought / repetition / abandonment**: The Ghost (more maps), Horrorfield (unfinished chapters), Mortal Company (no updates). FACT.
7. **Price and gacha pressure, AI art/voices**: Identity V, Ice Scream. FACT.
8. **Purchases not delivered** (Horrorfield, Escape from Mental Hospital). FACT.

### 3.3 What players ask devs to fix
- Reliable invites and rooms, friend lists, username search, and play with friends via links.
- Remove forced ads, or at least no ads mid-match. Honor "remove ads" purchases.
- Cloud save and account linking (Google Play Games / Game Center / email).
- More maps, monsters, and modes, at a steady cadence.
- Ways to fight back or hide (break-free, stuns, hiding spots, distractions).
- Control settings: joystick size and sensitivity, button layout, FOV, frame-rate cap, controller support.
- XP on loss. PvE progression separate from PvP ranked.

### 3.4 What makes players RETURN (INFERENCE from evidence)
- A friend group that plays together nightly on voice.
- Time-limited events with exclusive perks or skins (The Ghost's New Year, Halloween, Clan events; PUBGM themed modes).
- New maps, announced in advance (The Ghost used countdowns).
- Daily challenges, leaderboards, and shareable results (Eyes, 2026).
- Lore drip and endings to discover.

### 3.5 What makes players QUIT
- A failed first co-op session (can't join a friend). This is the most acute churn moment in The Ghost reviews.
- An ad interrupting a tense moment or disconnecting a run.
- Discovering "multiplayer" is bots.
- Losing progress or account.
- Same maps for months, or no updates.
- Overheating, crashes after updates, and huge installs (Identity V at 20 GB+ on Android; PUBGM crash reviews in Sep 2026).

### 3.6 What a new game can do better (our opportunity map, INFERENCE)
1. **Friends-first networking:**
   - Party codes plus share links (deep links into a lobby).
   - Platform friend graph.
   - Host migration or dedicated/relay servers so a host leaving never kills a run.
   - Reconnect to a match after a crash or call.
   - Auto-region with cross-region play for friends.
2. **Honest backfill:** clearly labelled AI teammates for 1–3 player parties, so a 4–5 player design still works when fewer players are available.
3. **Monetization players respect:** cosmetics and a season pass, no ads during a run, optional rewarded ads only in menus. If ads are used at all, put them in menus only and never let them break network state.
4. **Touch-first horror controls:**
   - Big contextual interact button.
   - Forgiving QTEs and skill checks (tap anywhere, adjustable timing windows for accessibility).
   - Customizable HUD, gyro aim for flashlight.
   - Controller support.
5. **Monster that scales with party size**, has readable sound-driven senses, and has counterplay (stun, hide, distract).
6. **Downed/revive and dead-player roles** that stay engaging: ghost spectator mini-interactions, ping/clue tools. This fixes the boring-spectate complaint.
7. **Onboarding:** an in-world tutorial run plus objective markers on a first-time difficulty (The Ghost's players resort to YouTube).
8. **Small base install plus on-demand content packs.** Benchmarks: Eyes is 226 MB, The Ghost 1.2 GB, Identity V 3.7 GB on iOS, PUBGM about 4 GB.
9. **Content cadence promise** (e.g. a new map or monster every ~8 weeks, matching PUBGM's two-month version rhythm). Avoid six-month silences like The Ghost's 2026 gap.
10. **Human-crafted art and voice, stated publicly.** This is a trust differentiator after the Identity V and Ice Scream backlash.
11. **Cross-save from day one.** DBD Mobile and Identity V account horror stories show the cost of skipping it.

---

## 4. PUBG Mobile — "polish benchmarks we should match"

### 4.1 Status and scale
- FACT: Play **1B+ downloads**, 4.3★ from **48.7M reviews**, updated 2026-09-18. iOS 4.32★ from 1.61M ratings, **v4.6.0 (2026-09-09)**, **3.96 GB** installed ([Play](https://play.google.com/store/apps/details?id=com.tencent.ig&hl=en_US), [App Store](https://apps.apple.com/us/app/id1330123889)).
- FACT: Co-developed by **LightSpeed & Quantum Studio** (Tencent) with PUBG Studios. **Unreal Engine 4.** Launched 2018-03-19. Cumulative revenue over $9B by Dec 2022 ([Wikipedia](https://en.wikipedia.org/wiki/PUBG_Mobile)).
- FACT: The recent US iOS reviews (350, 2026-09-09 to 2026-10-04) average only **2.65★**. The top complaints after the 4.6 update are crashes and lag (including on Snapdragon 870 and a phone that "supports 90 frames per second"), cheaters, account recovery, mic glitches "with each update", bots, and requests for controller support. **INFERENCE:** even the polish leader takes a sentiment hit with every large update. Update regression testing across devices is critical.

### 4.2 Benchmarks

| Area | PUBG Mobile reference (evidence) | Our minimum target (INFERENCE) |
|---|---|---|
| **Device range** | Supports phones "from ten years ago to the most current". More than 22,000 device models, with low-end devices over 55% of the market. "Multi-level performance optimization strategy". Four pillars: *loading less and smoothly, drawing less, lightweight rendering, ticking smoothly*. In-house monitoring of GPU, CPU, and **temperature** (FACT: [GDC 2023 talk](https://gdcvault.com/play/1028709/LIGHTSPEED-STUDIOS-Developer-Summit-PUBG), [PocketGamer.biz 2023-04-05](http://www.pocketgamer.biz/pubg-mobile-co-developer-discusses-optimising-unreal-for-thousands-of-phone-types/)). Min spec cited: Android 5.1.1+, 2 GB RAM; iPhone 6s+ / iOS 12+ (FACT, secondary: [Bittopup 4.0 guide](https://bittopup.com/ms/article/PUBG-Mobile-40-Update-Guide-New-Weapons-Meta-Changes)). | 3–4 device tiers auto-detected on first launch. Thermal telemetry. Target 3–4 GB RAM Android as the floor (a horror game needs darkness, lighting, and audio budget). |
| **Graphics presets** | Smooth → Balanced → HD → HDR → Ultra HD/Extreme graphics. Separate frame-rate tiers: Medium 30, High 40, Ultra ~40–45, Extreme 60, **Extreme+ 90**, **Ultra Extreme 120 fps** (120 only on the Smooth preset and on whitelisted devices such as iPhone 13 Pro–17 Pro, Galaxy S23–S25, iPad Pro 2020+). 120 fps arrived in v3.2 (FACT, secondary: [esports.net](https://www.esports.net/wiki/guides/pubg-mobile-120-fps/), [esports.net news](https://www.esports.net/news/mobile-games/pubg-mobile-120-fps-version-3-2/)). | Separate **graphics quality** and **frame-rate cap** controls. 30/45/60 baseline, 90/120 on whitelisted devices. Battery-saver mode. Add FOV, brightness, and gamma (Poppy and Eyes reviews ask for these). |
| **Controls / HUD** | Every button movable and resizable, including map/HUD elements. Multiple layouts. Peek and gyroscope options (always-on or scope-only, invertible). Separate camera, ADS, and gyro sensitivities. Hold-and-release fire options (FACT, secondary: [Android Central](https://www.androidcentral.com/best-advanced-touchscreen-controls-pubg-mobile), [jeu.video](https://jeu.video/en/guide/pubg-mobile-best-sensitivity-gyroscope-graphics-settings)). Players still request controller support and hold-to-crouch (iOS reviews, Sep 2026). | Full HUD editor (move, resize, opacity) with saved layouts. Gyro look/flashlight. Joystick size, dead-zone, and sprint threshold (fixes the Granny 3 complaint). Tap vs hold toggles. **MFi/Backbone controller support at launch.** Left-handed preset. |
| **Voice chat** | Uses Tencent **GVoice/GME**: team voice, **range (proximity) voice**, 3D voice, howling/echo suppression (FACT: [Tencent Cloud GME docs](https://intl.cloud.tencent.com/document/product/607/50220), [Tencent GDC 2026 PR](https://www.bolsamania.com/nota-de-prensa/mercados/tencent-cloud-unveils-ai-powered-gaming-solutions-at-gdc-2026-transforming-connection-creation-and-security-for-the-future-of-games--21984110.html)). Still has recurring "mic glitch" complaints per update (iOS review 2026-09-30). | Team voice plus **proximity voice** (horror gold: monsters hearing you, muffled through walls). Echo cancellation. Push-to-talk/open mic toggle. Per-player mute. Voice auto-reconnect on re-join (The Ghost had this bug). Text quick-chat/pings for no-mic players. |
| **Matchmaking / squads** | Squad lobby, invites, and recruitment. **Bots fill early matches for new players**, and their ratio drops as you improve (FACT: [MobileSyrup 2018](https://mobilesyrup.com/2018/03/22/pubg-mobile-bots/), [Techaeris 2018](https://techaeris.com/2018/03/23/pubg-mobile-will-start-you-out-playing-against-bots/)). Players still complain about "wayyyy too much bots" and SBMM (iOS 2026-09). | Party-first. Quick match with optional fill. Honest AI teammate backfill, labelled as AI. Reconnect. Region auto-select with friends overriding region. |
| **Anti-cheat** | Tencent **ACE (Anti-Cheat Expert)**. Tencent claims a "90% reduction in cheating" after ACE (vendor claim). Weekly **#BanPan** reports, e.g. 284,986 accounts and 9,204 devices banned (Mar 27–Apr 5 2026). **Device bans** in addition to account bans (FACT: [ACE](https://intl.anticheatexpert.com/resource-center/content-111.html), [VPEsports](https://vpesports.com/games/pubg/pubg-mobile-banpan-report-284986-accounts-banned)). Cheats remain a top complaint. | Server-authoritative state for monster/objective logic. Client hardening (commercial mobile anti-cheat SDK). Report plus trust factor (The Ghost already has one). Co-op PvE lowers cheat pressure, but the PvP/monster-player modes need it. |
| **Download size / streaming** | Base install of about 1 GB from stores. First-launch **resource pack choice**: low-spec (~500 MB) or HD (~1 GB). Optional **map and mode packs** managed in a **Resource Management Center** where you can delete unused content (FACT: [esports.net 2023-07-11](https://www.esports.net/news/mobile-games/pubg-mobile-downloadable-content/)). A "lightweight installation" once cut the Android install to about 610 MB (Sportskeeda/TechRadar headline). Update downloads about 1.1–1.2 GB Android / 1 GB iOS for 4.0. | Store install under 200–300 MB (Google Play Asset Delivery / iOS On-Demand Resources). Per-map packs downloaded in the background while in the lobby. Low/HD texture choice. In-game storage manager. |
| **Monetization** | Royale Pass in **~8-week cycles, 100 levels**. Elite Pass 600–720 UC, Elite Plus 1,800–1,920 UC (FACT, secondary: [Bittopup](https://bittopup.com/article/PUBG-Mobile-UC-Prices-2026-Complete-v36-Budget-Guide)). UC packs $0.99 (60 UC) to $99.99 (6,000 + bonus). **PUBGM Prime $0.99/mo, Prime Plus $9.99/mo** (FACT: App Store IAP list). Cosmetic-centric. Mega IP collabs (NARUTO, Spider-Man in v4.5). | Free base game. **Cosmetic-only** season pass on an ~8-week cycle aligned with content drops. Small monthly sub (daily currency). No pay-to-win perks. Note that The Ghost sells premium perks and Horrorfield sells progression; both draw P2W complaints. |
| **Live-ops cadence** | **Major version roughly every 2 months**: v4.0 2025-09-04 ("Spooky Soirée" Halloween mode with Ghosty companion, Magic Broom), …, v4.5 2026-07-09 (NARUTO/Spider-Man), **v4.6 2026-09-09 "Midnight Hunters", an asymmetric Hunters-vs-Vampires mode with PvE enemies**. Limited-time returns of old themed modes (Ocean Odyssey). UGC "World of Wonder" creation mode (FACT: App Store version notes; [industry.co.id](https://www.industry.co.id/read/156183/pubg-mobile-update-46-midnight-hunters-mode-vampir-baru-senjata-meta-dan-tips-wwcd-september-2026)). | Major content drop every 8 weeks (map or monster or mode). Weekly events. Seasonal horror holidays. Rotate returning "classic" modes to fill gaps. **Note:** PUBGM itself now ships horror-themed asymmetric modes every Halloween season. It is an indirect competitor for horror-curious squads. |
| **Onboarding** | Tutorial plus training ground. **Bot-heavy early matches** guarantee early wins (FACT, 2018 press). | First-session "guided haunt" with AI partners. Friends invited from the end-of-tutorial screen. First-week quests. |
| **Account / security** | Social logins. Account recovery is a top 1★ theme (Sep 2026 iOS reviews). | Mandatory account link prompt after the first session. Robust recovery flow (Identity V and PUBGM both fail here). |

### 4.3 Where PUBG Mobile itself falls short (and we can beat it, INFERENCE)
- Regressions after updates (crashes on capable phones), mic and speaker bugs each update, account recovery friction, and hidden bots. Matching PUBGM's settings depth **plus** better update QA and honest bot labelling is a credible "polish" position for a smaller team.

---

## 5. Evidence gaps (Evidence insufficient)
- Exact download counts, revenue, DAU/CCU for The Ghost, Horrorfield, Mimicry, and Specimen Zero (only Play bands are public). Sensor Tower or AppMagic paid data would be needed.
- The Ghost's network stack (Photon / Unity Netcode / custom), server regions, match duration, and team size. There are no public developer interviews. Match duration is not stated anywhere I could find.
- Horrorfield's actual human vs bot ratio. Only player claims exist; developer statements were not found.
- Granny 3 and some iOS listings were not surfaced by the iTunes API search, so iOS stats are partly missing.
- A first-party PUBG Mobile spec sheet for graphics tiers and 120 fps device lists. The figures above come from reputable secondary guides; Tencent's official support pages were not retrievable.
- Dead by Daylight Mobile's internal performance or KPIs at shutdown. Only the official "strategy shift" statement exists.

---

## 6. Quick-reference quotes worth keeping (verbatim, dated)
- The Ghost: "it was hard to friend ppl and hard to make a room and play we spend 2 hours… decided to delete it" (iOS, 2026-06-01).
- The Ghost: "ad pops up and automatically disconnects me from the room. waste time, no xp whatsoever" (iOS, 2025-10-28).
- Horrorfield: "we need to play online with our friends or match with random real players not some bots" (iOS, 2026-07-14).
- Granny: "It never feels unfair, as granny doesn't teleport & is functionally very consistent" (Play, 2026-07-18).
- Granny 3: "the joystick feels pretty sluggish… should either be changed or be given a setting" (Play, 2026-09-16).
- Cursed House MP: "easy to bore yourself if you're on spectate" (Play, 2026-07-18).
- Backrooms Company: "When the host leaves mid game the room is no longer playable" (Play, 2025-01-07).
- Identity V: "way too big (20+ gb), AI art, unbalanced gameplay, power creep… too much monetization" (Play, 2026-09-06).
- PUBGM: "My phone runs on a Snapdragon 870… This isn't a hardware limitation, it is a serious optimization flaw introduced in the new patch" (Play, 2026-09-12).

---

## 7. Sources

**Store listings (primary, accessed 2026-10-06)**
- The Ghost – Play: https://play.google.com/store/apps/details?id=com.Gameplier.TheGhost&hl=en_US
- The Ghost – App Store: https://apps.apple.com/us/app/the-ghost-multiplayer-horror/id1557035248
- Horrorfield – Play: https://play.google.com/store/apps/details?id=com.skytecgames.survival&hl=en_US ; App Store: https://apps.apple.com/us/app/id1351585483
- Eyes – Play: https://play.google.com/store/apps/details?id=com.eyesthegame.eyes&hl=en_US ; App Store: https://apps.apple.com/us/app/id631771776
- Granny – Play: https://play.google.com/store/apps/details?id=com.dvloper.granny&hl=en_US ; Granny 3: https://play.google.com/store/apps/details?id=com.DVloper.Granny3&hl=en_US
- Evil Nun: https://play.google.com/store/apps/details?id=com.keplerians.evilnun ; Evil Nun 2: https://play.google.com/store/apps/details?id=com.keplerians.evilnun2 ; Evil Nun Rush: https://play.google.com/store/apps/details?id=com.keplerians.evilnunrush
- Ice Scream 1: https://play.google.com/store/apps/details?id=com.keplerians.icescream ; Ice Scream 8: https://play.google.com/store/apps/details?id=com.keplerians.icescream8
- Specimen Zero: https://play.google.com/store/apps/details?id=com.specimen.zero.horror.survival
- Death Park: https://play.google.com/store/apps/details?id=com.eg.deathpark
- Mimicry – Play: https://play.google.com/store/apps/details?id=com.eg.mimicry.horror.online ; App Store: https://apps.apple.com/us/app/id1591389424
- The Baby In Yellow: https://play.google.com/store/apps/details?id=com.TeamTerrible.BabyInYellow
- Identity V – Play: https://play.google.com/store/apps/details?id=com.netease.idv.googleplay ; App Store: https://apps.apple.com/us/app/id1347780764
- Poppy Playtime Ch1–4: https://play.google.com/store/apps/details?id=com.MOBGames.PoppyMobileChap1 , https://play.google.com/store/apps/details?id=com.MOBGames.PoppyMobileChap2 , https://play.google.com/store/apps/details?id=com.MobEntertainment.PoppyPlaytimeChapter3 , https://play.google.com/store/apps/details?id=com.mobentertainment.PoppyPlaytimeChapter4
- Super Dark Deception: https://play.google.com/store/apps/details?id=com.GlowstickEntertainment.SuperDD ; App Store: https://apps.apple.com/us/app/super-dark-deception/id1659946589
- Dark Deception: Monsters & Mortals (PC/Xbox): https://store.steampowered.com/app/1266690/ ; https://www.xbox.com/games/store/-/9PJLNQFN8835
- Cursed House Multiplayer (GMM): https://play.google.com/store/apps/details?id=com.UnityUserco.EscapeHauntedHouseOnline ; CHM2: https://play.google.com/store/apps/details?id=com.UnityUserCo.CursedHouseMultiplayer2
- Horror Playtime: https://play.google.com/store/apps/details?id=com.Notang.HorrorPlaytime
- Backrooms Company Multiplayer: https://play.google.com/store/apps/details?id=com.SushiStudios.BackroomsCompany
- The Boiled One: https://play.google.com/store/apps/details?id=com.SushiStudios.BoiledOne
- Mortal Company: https://play.google.com/store/apps/details?id=com.AlexKosDev.lethal.company.mobile
- Escape from Mental Hospital: https://play.google.com/store/apps/details?id=com.hundreddoorsgame.escapefrommentalhospital
- Scary Teacher 3D: https://play.google.com/store/apps/details?id=com.zakg.scaryteacher.hellgame
- Hello Neighbor: https://play.google.com/store/apps/details?id=com.tinybuildgames.helloneighbor
- Garten of Banban: https://play.google.com/store/apps/details?id=com.euphoricbrothersgames.gartenofbanban
- Five Nights at Freddy's: https://play.google.com/store/apps/details?id=com.scottgames.fivenightsatfreddys
- PUBG MOBILE – Play: https://play.google.com/store/apps/details?id=com.tencent.ig&hl=en_US ; App Store: https://apps.apple.com/us/app/id1330123889
- Apple APIs used: https://itunes.apple.com/search (stats) and https://itunes.apple.com/us/rss/customerreviews/id={id}/sortby=mostrecent/json (recent reviews)

**Market data**
- Sensor Tower – Top 5 Horror Games Android US Q2 2025: https://sensortower.com/blog/2025-q2-android-top-5-horror%20games-units-us-60132088241bc16eb811cc28
- Sensor Tower – Top 5 Horror Games Android US Q3 2025: https://sensortower.com/blog/2025-q3-android-top-5-horror%20games-units-us-60132088241bc16eb811cc28
- Granny series (Wikipedia): https://en.wikipedia.org/wiki/Granny_(video_game_series)
- PUBG Mobile (Wikipedia): https://en.wikipedia.org/wiki/PUBG_Mobile
- Identity V 100M downloads interview (2018-07-12): https://www.pocketgamer.biz/asia/interview/68562/asymmetrical-horror-neteases-sylar-pan-and-qi-chen-on-hitting-100m-downloads-and-identity-v/
- Identity V 100M downloads news: https://www.pocketgamer.biz/neteases-identity-v-racks-up-100-million-downloads

**Dead by Daylight Mobile**
- Siliconera (2024-12-18): https://www.siliconera.com/dead-by-daylight-mobile-dies-in-march-2024-as-shutdown-announced/
- Sportskeeda shutdown: https://sportskeeda.com/mobile-games/netease-shut-dead-daylight-mobile-operations-2025
- Stevivor (blocked 403, headline only): https://stevivor.com/news/dead-by-daylight-mobile-shutting-down-in-march-2025/
- Pocket Tactics review (2020-04-25): https://www.pockettactics.com/dead-by-daylight-mobile/review
- MobileMatters relaunch: https://mobilematters.gg/gaming/dead-by-daylight-mobile-is-back-and-better-than-ever
- Famitsu relaunch 2022-04-28: https://www.famitsu.com/news/202204/28259998.html
- India ban: https://sportskeeda.com/esports/news-dead-daylight-mobile-banned-government-india-confirms-official-twitter-account

**Identity V AI controversy**
- https://news.bittopup.com/news/identity-v-ai-backlash-2026-is-the-april-23-boycott-worth-it
- https://news.bittopup.com/news/identity-v-ai-boycott-2026-has-netease-fixed-the-issues-and-is-it-worth-e7d6e937

**Horrorfield community**
- TapTap page/community: https://www.taptap.io/app/161587

**PUBG Mobile tech and ops**
- GDC Vault 2023, Fan Zhang "PUBG MOBILE: Performance Optimization on Mobile Platform": https://gdcvault.com/play/1028709/LIGHTSPEED-STUDIOS-Developer-Summit-PUBG
- PocketGamer.biz interview (2023-04-05): http://www.pocketgamer.biz/pubg-mobile-co-developer-discusses-optimising-unreal-for-thousands-of-phone-types/
- 120 FPS devices/settings: https://www.esports.net/wiki/guides/pubg-mobile-120-fps/ ; https://www.esports.net/news/mobile-games/pubg-mobile-120-fps-version-3-2/
- Resource packs: https://www.esports.net/news/mobile-games/pubg-mobile-downloadable-content/
- Lightweight install (headline): https://www.techradar.com/news/pubg-mobile-installation-size-has-been-dropped-to-610mb-for-android ; https://www.sportskeeda.com/esports/what-lightweight-installation-function-pubg-mobile-decreased-game-s-size-610-mb
- 4.0 release/size: https://bittopup.com/ms/article/PUBG-Mobile-40-Update-Guide-New-Weapons-Meta-Changes ; https://community.iqoo.com/in/thread/104015
- 4.6 Midnight Hunters: https://www.industry.co.id/read/156183/pubg-mobile-update-46-midnight-hunters-mode-vampir-baru-senjata-meta-dan-tips-wwcd-september-2026 ; https://topuplist.com/blogs/detail/pubg-mobile-4-6-update
- Royale Pass/UC pricing: https://bittopup.com/article/PUBG-Mobile-UC-Prices-2026-Complete-v36-Budget-Guide ; https://news.bittopup.com/news/pubg-mobile-uc-prices-march-2026-royale-pass-cost
- Controls/HUD: https://www.androidcentral.com/best-advanced-touchscreen-controls-pubg-mobile ; https://jeu.video/en/guide/pubg-mobile-best-sensitivity-gyroscope-graphics-settings
- Voice (Tencent GME/GVoice): https://intl.cloud.tencent.com/document/product/607/50220 ; https://www.bolsamania.com/nota-de-prensa/mercados/tencent-cloud-unveils-ai-powered-gaming-solutions-at-gdc-2026-transforming-connection-creation-and-security-for-the-future-of-games--21984110.html ; https://www.pocketgamer.biz/how-using-tencents-technology-can-take-games-to-the-next-level
- Anti-cheat ACE: https://intl.anticheatexpert.com/resource-center/content-111.html ; https://intl.cloud.tencent.com/document/product/1018/30302
- BanPan reports: https://vpesports.com/games/pubg/pubg-mobile-banpan-report-284986-accounts-banned ; https://www.talkesport.com/news/pubg-mobile-bans-2-million-accounts-in-a-week-for-cheating/
- Bots for new players: https://mobilesyrup.com/2018/03/22/pubg-mobile-bots/ ; https://techaeris.com/2018/03/23/pubg-mobile-will-start-you-out-playing-against-bots/
- Performance complaints overview: https://topuplist.com/blogs/detail/pubg-mobile-lag-fps-drop-fix-guide
